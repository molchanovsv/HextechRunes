#if STS2_114_OR_NEWER
using System.Reflection;
using System.Reflection.Emit;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Models.Modifiers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;

namespace HextechRunes;

internal static class HextechAdventureRelicHooks
{
	private static readonly MethodInfo VanillaDequeMethod = AccessTools.DeclaredMethod(typeof(RelicGrabBag), "GetAvailableDeque");
	private static readonly Func<RelicGrabBag, RelicRarity, IRunState, Func<RelicModel, bool>, List<RelicModel>?> VanillaDeque =
		VanillaDequeMethod.CreateDelegate<Func<RelicGrabBag, RelicRarity, IRunState, Func<RelicModel, bool>, List<RelicModel>?>>();
	private static readonly Action<RelicGrabBag, IRunState> RemoveDisallowed =
		AccessTools.DeclaredMethod(typeof(RelicGrabBag), "RemoveDisallowedRelicsFromDeques")
			.CreateDelegate<Action<RelicGrabBag, IRunState>>();
	private static readonly AccessTools.FieldRef<RelicGrabBag, Dictionary<RelicRarity, List<RelicModel>>> Deques =
		AccessTools.FieldRefAccess<RelicGrabBag, Dictionary<RelicRarity, List<RelicModel>>>("_deques");
	private static readonly AccessTools.FieldRef<RelicGrabBag, List<RelicModel>> ChestFallback =
		AccessTools.FieldRefAccess<RelicGrabBag, List<RelicModel>>("_mpFallbackDequeue");

	internal static bool IsLoop(IRunState state) => state.CurrentActIndex >= HextechAdventureScaling.ActsPerCycle
		&& HextechAdventureScaling.IsActive(state);

	[HarmonyPatch]
	[HextechPatch("adventures.relic.draw", "冒险循环遗物")]
	private static class DrawFromAllRarities
	{
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			Type[] signature = [typeof(RelicRarity), typeof(Func<RelicModel, bool>), typeof(IRunState)];
			yield return AccessTools.DeclaredMethod(typeof(RelicGrabBag), nameof(RelicGrabBag.PullFromFront), signature);
			yield return AccessTools.DeclaredMethod(typeof(RelicGrabBag), nameof(RelicGrabBag.PullFromBack), signature);
		}

		[HarmonyPrefix]
		private static void Prefix(RelicGrabBag __instance, IRunState runState, ref Func<RelicModel, bool> filter)
		{
			if (!IsLoop(runState))
			{
				return;
			}

			HashSet<ModelId>? claimed = null;
			if (ReferenceEquals(__instance, runState.SharedRelicGrabBag))
			{
				foreach (Player player in runState.Players)
				{
					HashSet<ModelId> playerClaims = HextechAdventureRelicRules.GetClaimedRelicIds(player);
					if (claimed == null)
					{
						claimed = playerClaims;
					}
					else
					{
						claimed.IntersectWith(playerClaims);
					}
					if (claimed.Count == 0)
					{
						return;
					}
				}
			}
			else if (runState.Players.FirstOrDefault(player => ReferenceEquals(player.RelicGrabBag, __instance)) is { } owner)
			{
				claimed = HextechAdventureRelicRules.GetClaimedRelicIds(owner);
			}

			if (claimed is { Count: > 0 })
			{
				Func<RelicModel, bool> original = filter;
				filter = relic => original(relic) && HextechAdventureRelicRules.CanReceive(relic, claimed);
			}
		}

		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			CodeInstruction getDeque = code.Single(instruction => instruction.Calls(VanillaDequeMethod));
			getDeque.opcode = OpCodes.Call;
			getDeque.operand = AccessTools.DeclaredMethod(typeof(HextechAdventureRelicHooks), nameof(GetDequeForDraw));
			return code;
		}
	}

	private static List<RelicModel>? GetDequeForDraw(RelicGrabBag bag, RelicRarity rarity, IRunState state, Func<RelicModel, bool> filter)
	{
		if (!IsLoop(state) || rarity is not (RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare or RelicRarity.Shop))
		{
			return VanillaDeque(bag, rarity, state, filter);
		}

		Dictionary<RelicRarity, List<RelicModel>> deques = Deques(bag);
		RemoveDisallowed(bag, state);
		List<RelicModel>? available = FindEligibleDeque(deques, rarity, filter);
		if (available != null)
		{
			return available;
		}

		List<RelicModel> fallback = ChestFallback(bag);
		if (fallback.Any(filter))
		{
			return fallback;
		}

		bool shared = ReferenceEquals(bag, state.SharedRelicGrabBag);
		Player? owner = shared ? null : state.Players.FirstOrDefault(player => ReferenceEquals(player.RelicGrabBag, bag));
		if (!shared && owner == null)
		{
			return VanillaDeque(bag, rarity, state, filter);
		}

		IEnumerable<RelicModel> catalog = ModelDb.RelicPool<SharedRelicPool>().GetUnlockedRelics(owner?.UnlockState ?? state.UnlockState);
		if (owner != null)
		{
			catalog = catalog.Concat(owner.Character.RelicPool.GetUnlockedRelics(owner.UnlockState));
		}

		// 重建已耗尽的候选，不重新加入开局修饰器明确移除的护符。
		bool deadlyEvents = state.Modifiers.Any(static modifier => modifier is DeadlyEvents);
		var refill = catalog.Where(relic => (relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare
				|| rarity == RelicRarity.Shop && relic.Rarity == RelicRarity.Shop)
			&& (!deadlyEvents || relic is not JuzuBracelet) && relic.IsAllowed(state) && filter(relic))
			.DistinctBy(static relic => relic.Id)
			.OrderBy(static relic => relic.Id.Entry, StringComparer.Ordinal)
			.ToList();
		int playerSlot = owner == null ? -1 : state.GetPlayerSlotIndex(owner);
		Rng rng = new(state.Rng.Seed, FormattableString.Invariant(
			$"hextech-adventures-relic-refill-{state.CurrentActIndex}-{state.TotalFloor}-{playerSlot}"));
		refill.UnstableShuffle(rng);
		foreach (RelicModel relic in refill)
		{
			if (!deques.TryGetValue(relic.Rarity, out var deque))
			{
				deques[relic.Rarity] = deque = [];
			}
			deque.Add(relic);
		}

		return FindEligibleDeque(deques, rarity, filter);
	}

	private static List<RelicModel>? FindEligibleDeque(Dictionary<RelicRarity, List<RelicModel>> deques,
		RelicRarity rarity, Func<RelicModel, bool> filter)
	{
		ReadOnlySpan<RelicRarity> order = rarity switch
		{
			RelicRarity.Shop => [RelicRarity.Shop, RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare],
			RelicRarity.Uncommon => [RelicRarity.Uncommon, RelicRarity.Rare, RelicRarity.Common],
			RelicRarity.Rare => [RelicRarity.Rare, RelicRarity.Uncommon, RelicRarity.Common],
			_ => [RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare],
		};

		foreach (RelicRarity tier in order)
		{
			if (deques.TryGetValue(tier, out var deque) && deque.Any(filter))
			{
				return deque;
			}
		}
		return null;
	}

	// 原版首次铺货不传黑名单；循环中补池时逐格沿用已经上架的遗物 ID。
	[HarmonyPatch(typeof(MerchantInventory), "GetDefaultRelicEntries")]
	[HextechPatch("adventures.relic.merchant", "冒险循环遗物")]
	private static class StockDistinctRelics
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(Player player, ref List<MerchantRelicEntry> __result)
		{
			if (!IsLoop(player.RunState))
			{
				return true;
			}

			Rng rng = player.PlayerRng.Shops;
			RelicRarity[] rarities = [RelicFactory.RollRarity(rng), RelicFactory.RollRarity(rng), RelicRarity.Shop];
			HashSet<ModelId> stocked = new();
			__result = new List<MerchantRelicEntry>(rarities.Length);
			foreach (RelicRarity rarity in rarities)
			{
				RelicModel relic = RelicFactory.PullNextRelicFromBack(player, rarity,
					relic => relic.IsAllowedInShops && !stocked.Contains(relic.Id));
				if (stocked.Add(relic.Id))
				{
					__result.Add(new MerchantRelicEntry(relic.ToMutable(), player));
				}
			}

			return false;
		}
	}

	[HarmonyPatch(typeof(TreasureRoomRelicSynchronizer), nameof(TreasureRoomRelicSynchronizer.BeginRelicPicking))]
	[HextechPatch("adventures.relic.treasure", "冒险循环遗物")]
	private static class DrawDistinctChestRelics
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = instructions.ToList();
			var pull = AccessTools.DeclaredMethod(typeof(RelicGrabBag), nameof(RelicGrabBag.PullFromFront),
				[typeof(RelicRarity), typeof(IRunState)]);
			var replacement = AccessTools.DeclaredMethod(typeof(DrawDistinctChestRelics), nameof(Pull));
			var calls = code.Where(instruction => instruction.Calls(pull)).ToArray();
			if (calls.Length != 2)
			{
				throw new InvalidOperationException("Expected two native treasure relic draws.");
			}

			foreach (CodeInstruction call in calls)
			{
				var loadSynchronizer = new CodeInstruction(OpCodes.Ldarg_0);
				loadSynchronizer.labels.AddRange(call.labels);
				call.labels.Clear();
				code.Insert(code.IndexOf(call), loadSynchronizer);
				call.opcode = OpCodes.Call;
				call.operand = replacement;
			}
			return code;
		}

		private static RelicModel? Pull(RelicGrabBag bag, RelicRarity rarity, IRunState state, TreasureRoomRelicSynchronizer synchronizer)
			=> IsLoop(state)
				? bag.PullFromFront(rarity, relic => !synchronizer.CurrentRelics!.Any(shown => shown.Id == relic.Id), state)
				: bag.PullFromFront(rarity, state);
	}
}
#endif
