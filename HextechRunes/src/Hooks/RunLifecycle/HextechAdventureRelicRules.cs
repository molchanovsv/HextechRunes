#if STS2_114_OR_NEWER
using System.Reflection.Emit;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.TreasureRelicPicking;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;

namespace HextechRunes;

internal static class HextechAdventureRelicRules
{
	private static bool IsOncePerRun(RelicModel relic)
		=> relic is MembershipCard or TheCourier or BowlerHat or IceCream or JuzuBracelet or WhiteBeastStatue
			or MiniatureTent or SturdyClamp or FrozenEgg or MoltenEgg or ToxicEgg or DingyRug or BeatingRemnant or PotionBelt;

	internal static bool CanReceive(RelicModel relic, HashSet<ModelId> claimed)
		=> !IsOncePerRun(relic) || !claimed.Contains(relic.Id);

	private static bool CanReceive(RelicModel relic, Player player)
		=> !IsOncePerRun(relic) || !GetClaimedRelicIds(player).Contains(relic.Id);

	internal static HashSet<ModelId> GetClaimedRelicIds(Player owner)
	{
		HashSet<ModelId> claimed = owner.Relics.Select(static relic => relic.Id).ToHashSet();
		foreach (var act in owner.RunState.MapPointHistory)
		{
			foreach (var point in act)
			{
				foreach (var stats in point.PlayerStats)
				{
					if (stats.PlayerId != owner.NetId)
					{
						continue;
					}

					foreach (var choice in stats.RelicChoices)
					{
						if (choice.wasPicked)
						{
							claimed.Add(choice.choice);
						}
					}
					claimed.UnionWith(stats.RelicsRemoved);
				}
			}
		}

		return claimed;
	}

	[HarmonyPatch(typeof(RunManager), "CreateRoom")]
	[HextechPatch("adventures.relic.treasure-room", "冒险循环遗物")]
	private static class CreateLoopTreasureRoom
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			ConstructorInfo constructor = AccessTools.DeclaredConstructor(typeof(TreasureRoom), [typeof(int)]);
			CodeInstruction create = code.Single(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, constructor));
			var loadManager = new CodeInstruction(OpCodes.Ldarg_0);
			loadManager.labels.AddRange(create.labels);
			create.labels.Clear();
			code.Insert(code.IndexOf(create), loadManager);
			create.opcode = OpCodes.Call;
			create.operand = AccessTools.DeclaredMethod(typeof(CreateLoopTreasureRoom), nameof(Create));
			return code;
		}

		private static TreasureRoom Create(int actIndex, RunManager manager)
			// 构造器只验证幕编号；房间仍从真实的 RunState 读取当前幕。
			=> new(actIndex >= HextechAdventureScaling.ActsPerCycle
				&& manager.DebugOnlyGetState() is { } state && HextechAdventureRelicHooks.IsLoop(state)
				? HextechAdventureScaling.ActSlot(actIndex)
				: actIndex);
	}

	[HarmonyPatch(typeof(NTreasureRoomRelicCollection), nameof(NTreasureRoomRelicCollection.InitializeRelics))]
	[HextechPatch("adventures.relic.treasure-layout", "冒险循环遗物")]
	private static class LimitInitialVotingOptions
	{
		[HarmonyPostfix]
		private static void Postfix(NTreasureRoomRelicCollection __instance, IRunState ____runState)
			=> DisableClaimedOptions(__instance, ____runState);
	}

	[HarmonyPatch(typeof(NTreasureRoomRelicCollection), nameof(NTreasureRoomRelicCollection.SetSelectionEnabled))]
	[HextechPatch("adventures.relic.treasure-selection", "冒险循环遗物")]
	private static class LimitVotingOptions
	{
		[HarmonyPostfix]
		private static void Postfix(NTreasureRoomRelicCollection __instance, IRunState ____runState, bool isEnabled)
		{
			if (isEnabled)
			{
				DisableClaimedOptions(__instance, ____runState);
			}
		}
	}

	private static void DisableClaimedOptions(NTreasureRoomRelicCollection collection, IRunState state)
	{
		if (!HextechAdventureRelicHooks.IsLoop(state) || LocalContext.GetMe(state) is not { } player
			|| RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics is not { } relics)
		{
			return;
		}

		foreach (NTreasureRoomRelicHolder holder in collection.HoldersInUse)
		{
			if ((uint)holder.Index < relics.Count && !CanReceive(relics[holder.Index], player))
			{
				holder.Disable();
			}
		}
	}

	[HarmonyPatch(typeof(TreasureRoomRelicSynchronizer), "AwardRelics")]
	[HextechPatch("adventures.relic.treasure-awards", "冒险循环遗物")]
	private static class LimitVoteAwards
	{
		[HarmonyPrefix]
		private static void Prefix(IRunState ____runState, List<TreasureRoomRelicSynchronizer.PlayerVote> ____votes,
			List<RelicModel> ____currentRelics)
		{
			if (!HextechAdventureRelicHooks.IsLoop(____runState))
			{
				return;
			}

			for (int slot = 0; slot < ____votes.Count; slot++)
			{
				TreasureRoomRelicSynchronizer.PlayerVote vote = ____votes[slot];
				if (vote.index is { } index && !CanReceive(____currentRelics[index], ____runState.Players[slot]))
				{
					vote.index = null;
				}
			}
		}

		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			MethodInfo invoke = AccessTools.DeclaredMethod(typeof(Action<List<RelicPickingResult>, bool>), "Invoke");
			CodeInstruction call = code.Single(instruction => instruction.Calls(invoke));
			var loadInstance = new CodeInstruction(OpCodes.Ldarg_0);
			loadInstance.labels.AddRange(call.labels);
			call.labels.Clear();
			code.InsertRange(code.IndexOf(call),
				[loadInstance, new CodeInstruction(OpCodes.Ldfld, AccessTools.DeclaredField(typeof(TreasureRoomRelicSynchronizer), "_runState"))]);
			call.opcode = OpCodes.Call;
			call.operand = AccessTools.DeclaredMethod(typeof(LimitVoteAwards), nameof(DispatchAwards));
			return code;
		}

		private static void DispatchAwards(Action<List<RelicPickingResult>, bool> handler,
			List<RelicPickingResult> results, bool finished, IRunState state)
		{
			if (HextechAdventureRelicHooks.IsLoop(state))
			{
				foreach (RelicPickingResult result in results)
				{
					if (result.type == RelicPickingResultType.ConsolationPrize && result.player is { } player
						&& !CanReceive(result.relic, player))
					{
						result.type = RelicPickingResultType.Skipped;
						result.player = null;
					}
				}
			}
			handler(results, finished);
		}
	}

	[HarmonyPatch(typeof(VulnerablePower), nameof(VulnerablePower.ModifyDamageMultiplicative))]
	[HextechPatch("adventures.relic.paper-phrog", "冒险循环遗物")]
	private static class StackPaperPhrog
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			=> ReplaceMultiplier(instructions, typeof(PaperPhrog), nameof(PaperPhrog.ModifyVulnerableMultiplier),
				AccessTools.DeclaredMethod(typeof(StackPaperPhrog), nameof(ApplyCopies)));

		private static decimal ApplyCopies(PaperPhrog first, Creature target, decimal amount, ValueProp props,
			Creature? dealer, CardModel? cardSource)
		{
			if (!HextechAdventureRelicHooks.IsLoop(first.Owner.RunState))
			{
				return first.ModifyVulnerableMultiplier(target, amount, props, dealer, cardSource);
			}

			foreach (RelicModel relic in first.Owner.Relics)
			{
				if (relic is PaperPhrog phrog && !phrog.IsMelted)
				{
					amount = phrog.ModifyVulnerableMultiplier(target, amount, props, dealer, cardSource);
				}
			}
			return amount;
		}
	}

	[HarmonyPatch(typeof(WeakPower), nameof(WeakPower.ModifyDamageMultiplicative))]
	[HextechPatch("adventures.relic.paper-krane", "冒险循环遗物")]
	private static class StackPaperKrane
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			=> ReplaceMultiplier(instructions, typeof(PaperKrane), nameof(PaperKrane.ModifyWeakMultiplier),
				AccessTools.DeclaredMethod(typeof(StackPaperKrane), nameof(ApplyCopies)));

		private static decimal ApplyCopies(PaperKrane first, Creature target, decimal amount, ValueProp props,
			Creature? dealer, CardModel? cardSource)
		{
			decimal singleCopy = first.ModifyWeakMultiplier(target, amount, props, dealer, cardSource);
			if (singleCopy == amount || !HextechAdventureRelicHooks.IsLoop(first.Owner.RunState))
			{
				return singleCopy;
			}

			decimal remaining = amount;
			bool appliedFirst = false;
			foreach (RelicModel relic in first.Owner.Relics)
			{
				if (relic is PaperKrane krane && !krane.IsMelted)
				{
					remaining = appliedFirst ? remaining * 0.85m : singleCopy;
					appliedFirst = true;
				}
			}
			return remaining;
		}

		[HarmonyPostfix]
		private static void Postfix(Creature? target, ref decimal __result)
		{
			if (__result < 0m && target?.Player is { } player && HextechAdventureRelicHooks.IsLoop(player.RunState)
				&& player.GetRelic<PaperKrane>() != null)
			{
				__result = 0m;
			}
		}
	}

	private static IEnumerable<CodeInstruction> ReplaceMultiplier(IEnumerable<CodeInstruction> instructions,
		Type relicType, string methodName, MethodInfo replacement)
	{
		var code = instructions.ToList();
		MethodInfo original = AccessTools.DeclaredMethod(relicType, methodName);
		CodeInstruction call = code.Single(instruction => instruction.Calls(original));
		call.opcode = OpCodes.Call;
		call.operand = replacement;
		return code;
	}
}
#endif
