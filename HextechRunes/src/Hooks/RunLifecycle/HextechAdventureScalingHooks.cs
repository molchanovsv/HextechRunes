#if STS2_114_OR_NEWER
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Random;

namespace HextechRunes;

internal static class HextechAdventureScalingHooks
{
	private sealed record CombatGold(int ActIndex);
	private static readonly ConditionalWeakTable<GoldReward, CombatGold> CombatGoldSources = new();

	[HarmonyPatch(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling))]
	[HextechPatch("adventures.scaling.coop", "冒险循环数值")]
	private static class MultiplayerActSlot
	{
		[HarmonyPrefix]
		private static void Prefix(ref int actIndex)
		{
			if (actIndex >= HextechAdventureScaling.ActsPerCycle
				&& RunManager.Instance.DebugOnlyGetState() is { } state && HextechAdventureScaling.IsActive(state))
			{
				actIndex = HextechAdventureScaling.ActSlot(actIndex);
			}
		}
	}

	[HarmonyPatch(typeof(RewardsSet), "GenerateRewardsFor")]
	[HextechPatch("adventures.scaling.gold-source", "冒险循环数值")]
	private static class CombatGoldSource
	{
		[HarmonyPostfix]
		private static void Postfix(Player player, AbstractRoom room, List<Reward> __result)
		{
			IRunState state = player.RunState;
			if (room is CombatRoom && HextechAdventureScaling.CompletedCycles(state.CurrentActIndex) > 0
				&& HextechAdventureScaling.IsActive(state))
			{
				foreach (GoldReward reward in __result.OfType<GoldReward>())
				{
					CombatGoldSources.Add(reward, new CombatGold(state.CurrentActIndex));
				}
			}
		}
	}

	[HarmonyPatch(typeof(GoldReward), nameof(GoldReward.Populate))]
	[HextechPatch("adventures.scaling.gold-amount", "冒险循环数值")]
	private static class CombatGoldAmount
	{
		private static readonly Action<GoldReward, int> SetAmount = AccessTools
			.PropertySetter(typeof(GoldReward), nameof(GoldReward.Amount)).CreateDelegate<Action<GoldReward, int>>();

		[HarmonyPostfix]
		private static void Postfix(GoldReward __instance)
		{
			if (CombatGoldSources.TryGetValue(__instance, out CombatGold? source))
			{
				SetAmount(__instance, HextechAdventureScaling.CombatGold(__instance.Amount, source.ActIndex));
			}
		}
	}

	[HarmonyPatch(typeof(CardFactory), "RollForUpgrade", [typeof(Player), typeof(CardModel), typeof(decimal), typeof(Rng)])]
	[HextechPatch("adventures.scaling.upgrade-tier", "冒险循环数值")]
	private static class CardUpgradeTier
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			var getter = AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.CurrentActIndex));
			CodeInstruction read = code.Single(instruction => instruction.Calls(getter));
			read.opcode = OpCodes.Call;
			read.operand = AccessTools.DeclaredMethod(typeof(CardUpgradeTier), nameof(UpgradeAct));
			return code;
		}

		private static int UpgradeAct(IRunState state) => HextechAdventureScaling.IsActive(state)
			? HextechAdventureScaling.ActTier(state.CurrentActIndex) : state.CurrentActIndex;
	}
}
#endif
