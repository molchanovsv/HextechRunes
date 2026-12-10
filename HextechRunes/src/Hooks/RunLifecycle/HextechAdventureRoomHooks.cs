#if STS2_114_OR_NEWER
using System.Reflection.Emit;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace HextechRunes;

internal static class HextechAdventureRoomHooks
{
	private static bool IsLoopAct(IRunState state) =>
		state.CurrentActIndex >= HextechAdventureScaling.ActsPerCycle && HextechAdventureScaling.IsActive(state);

	[HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
	[HextechPatch("adventures.rest-site.animation", "冒险循环地图")]
	private static class RestSiteAnimation
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			MethodInfo getter = AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.CurrentActIndex));
			CodeInstruction read = code.Single(instruction => instruction.Calls(getter));
			read.opcode = OpCodes.Call;
			read.operand = AccessTools.DeclaredMethod(typeof(RestSiteAnimation), nameof(AnimationActIndex));
			return code;
		}

		private static int AnimationActIndex(IRunState state) =>
			IsLoopAct(state) ? HextechAdventureScaling.ActSlot(state.CurrentActIndex) : state.CurrentActIndex;
	}

	[HarmonyPatch(typeof(ActModel), nameof(ActModel.PullNextEvent))]
	[HextechPatch("adventures.events.eligible-fallback", "冒险循环地图")]
	private static class SelectEligibleEvent
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			MethodInfo ensure = AccessTools.DeclaredMethod(typeof(RoomSet), nameof(RoomSet.EnsureNextEventIsValid));
			CodeInstruction call = code.Single(instruction => instruction.Calls(ensure));
			call.opcode = OpCodes.Call;
			call.operand = AccessTools.DeclaredMethod(typeof(SelectEligibleEvent), nameof(EnsureEligible));
			return code;
		}

		private static void EnsureEligible(RoomSet rooms, RunState state)
		{
			if (!IsLoopAct(state))
			{
				rooms.EnsureNextEventIsValid(state);
				return;
			}

			int count = rooms.events.Count;
			int firstAllowedOffset = -1;
			for (int offset = 0; offset < count; offset++)
			{
				EventModel candidate = rooms.events[(rooms.eventsVisited + offset) % count];
				if (!candidate.IsAllowed(state))
				{
					continue;
				}
				if (!state.VisitedEventIds.Contains(candidate.Id))
				{
					rooms.eventsVisited += offset;
					return;
				}
				if (firstAllowedOffset < 0)
				{
					firstAllowedOffset = offset;
				}
			}

			if (firstAllowedOffset >= 0)
			{
				rooms.eventsVisited += firstAllowedOffset;
				return;
			}

			// 共享事件无幕或联机限制；没有可选牌时也提供离开选项。
			rooms.events.Add(ModelDb.Event<SelfHelpBook>());
			int newCount = rooms.events.Count;
			rooms.eventsVisited += (count - rooms.eventsVisited % newCount + newCount) % newCount;
		}
	}
}
#endif
