#if STS2_114_OR_NEWER
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace HextechRunes;

internal static class HextechAdventureCrossroadsHooks
{
	private static bool IsFinalBoss(IRunState state) =>
		state is RunState run
		&& run.CurrentRoom is CombatRoom { RoomType: RoomType.Boss, IsPreFinished: true }
		&& run.CurrentActIndex == run.Acts.Count - 1
		&& run.CurrentMapCoord is { } coord
		&& coord == (run.Map.SecondBossMapPoint ?? run.Map.BossMapPoint).coord
		&& HextechAdventureScaling.IsActive(run);

	[HarmonyPatch(typeof(ProgressSaveManager), "ObtainCharUnlockEpoch", [typeof(Player), typeof(int)])]
	[HextechPatch("adventures.progress.character-epoch", "冒险循环进度")]
	private static class CharacterUnlockEpoch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Player localPlayer, int act) =>
			act < HextechAdventureScaling.ActsPerCycle || !HextechAdventureScaling.IsActive(localPlayer.RunState);
	}

	[HarmonyPatch(typeof(NMapScreen), "RemoveAllMapPointsAndPaths")]
	[HextechPatch("adventures.map.second-boss-node", "冒险循环地图")]
	private static class SecondBossMapNode
	{
		[HarmonyPostfix]
		private static void Postfix(ref NBossMapPoint? ____secondBossPointNode)
		{
			if (____secondBossPointNode != null
				&& RunManager.Instance.DebugOnlyGetState() is { } state
				&& state.CurrentActIndex >= HextechAdventureScaling.ActsPerCycle
				&& HextechAdventureScaling.IsActive(state))
			{
				// 0.114 的原版清图释放第二首领节点，但仍保留引用供下一张地图的焦点导航读取。
				____secondBossPointNode = null;
			}
		}
	}

	[HarmonyPatch(typeof(RewardsSet), nameof(RewardsSet.WithRewardsFromRoom))]
	[HextechPatch("adventures.crossroads.boss-loot", "冒险分岔")]
	private static class BossLoot
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> code = instructions.ToList();
			MethodInfo getter = AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.CurrentActIndex));
			CodeInstruction read = code.Single(instruction => instruction.Calls(getter));
			read.opcode = OpCodes.Call;
			read.operand = AccessTools.DeclaredMethod(typeof(BossLoot), nameof(RewardActIndex));
			return code;
		}

		// 只解除首领奖励的末幕限制，保留原版生成规则及其他模组的奖励替换。
		private static int RewardActIndex(IRunState state) =>
			IsFinalBoss(state) ? state.CurrentActIndex - 1 : state.CurrentActIndex;
	}

	[HarmonyPatch]
	[HextechPatch("adventures.crossroads.enter", "冒险分岔")]
	private static class CrossroadsEntry
	{
		[HarmonyTargetMethod]
		private static MethodBase TargetMethod() =>
			AccessTools.AsyncMoveNext(AccessTools.Method(typeof(RunManager), nameof(RunManager.EnterNextAct)));

		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> code = instructions.ToList();
			MethodInfo architect = AccessTools.Method(typeof(ModelDb), nameof(ModelDb.Event), generics: [typeof(TheArchitect)]);
			code.Single(instruction => instruction.Calls(architect)).operand =
				AccessTools.DeclaredMethod(typeof(CrossroadsEntry), nameof(ResolveEvent));
			return code;
		}

		private static EventModel ResolveEvent() =>
			RunManager.Instance.DebugOnlyGetState() is { } state && IsFinalBoss(state)
				? ModelDb.Event<HextechAdventureCrossroads>()
				: ModelDb.Event<TheArchitect>();
	}

	[HarmonyPatch(typeof(NEventRoom), nameof(NEventRoom.Proceed))]
	[HextechPatch("adventures.crossroads.exit", "冒险分岔")]
	private static class CrossroadsExit
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(ref Task __result)
		{
			RunManager manager = RunManager.Instance;
			if (manager.DebugOnlyGetState()?.CurrentRoom is not EventRoom { CanonicalEvent: HextechAdventureCrossroads } room
				|| manager.EventSynchronizer.GetLocalEvent() is not HextechAdventureCrossroads crossroads)
			{
				return true;
			}

			__result = crossroads.Leave(manager, room);
			return false;
		}
	}

	[HarmonyPatch(typeof(EventModel), nameof(EventModel.CreateInitialPortrait))]
	[HextechPatch("adventures.crossroads.portrait", "冒险分岔")]
	private static class CrossroadsPortrait
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(EventModel __instance, ref Texture2D __result)
		{
			if (__instance is not HextechAdventureCrossroads)
			{
				return true;
			}

			__result = ModelDb.Event<DoorsOfLightAndDark>().CreateInitialPortrait();
			return false;
		}
	}
}
#endif
