#if STS2_114_OR_NEWER
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Random;

namespace HextechRunes;

internal static class HextechAdventureAncientHooks
{
	private const int RewardSlots = 3;
	private static readonly ConditionalWeakTable<AncientEventModel, Dictionary<ModelId, EventOption>> RewardCandidates = new();

	[HarmonyPatch(typeof(AncientEventModel), "AllowedOptions")]
	[HextechPatch("adventures.ancient.reward-pool", "冒险循环先古奖励")]
	private static class CaptureAllowedOptions
	{
		[HarmonyPostfix]
		private static void Postfix(AncientEventModel __instance, List<EventOption> __result)
		{
			if (RewardCandidates.TryGetValue(__instance, out var candidates))
			{
				CollectCandidates(candidates, __result);
			}
		}
	}

	[HarmonyPatch(typeof(AncientEventModel), "GenerateInitialOptionsWrapper")]
	[HextechPatch("adventures.ancient.reward-options", "冒险循环先古奖励")]
	private static class PreferUnclaimedOptions
	{
		[HarmonyPrefix]
		private static void Prefix(AncientEventModel __instance)
		{
			if (__instance.Owner is { } owner
				&& owner.RunState.CurrentActIndex >= HextechAdventureScaling.ActsPerCycle
				&& HextechAdventureScaling.IsActive(owner.RunState))
			{
				RewardCandidates.Add(__instance, new Dictionary<ModelId, EventOption>());
			}
		}

		[HarmonyPostfix]
		private static void Postfix(AncientEventModel __instance, IReadOnlyList<EventOption> __result)
		{
			if (__instance.Owner is { } owner && __result is List<EventOption> options
				&& RewardCandidates.TryGetValue(__instance, out var candidates))
			{
				CollectCandidates(candidates, options);
				FillRewardSlots(__instance.Id, owner, options, candidates);
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(AncientEventModel __instance)
		{
			RewardCandidates.Remove(__instance);
		}
	}

	private static void CollectCandidates(Dictionary<ModelId, EventOption> candidates, List<EventOption> options)
	{
		foreach (EventOption option in options)
		{
			if (!option.IsLocked && option.Relic is { } relic)
			{
				candidates.TryAdd(relic.Id, option);
			}
		}
	}

	private static void FillRewardSlots(ModelId ancientId, Player owner, List<EventOption> options,
		Dictionary<ModelId, EventOption> candidates)
	{
		HashSet<ModelId> claimed = HextechAdventureRelicRules.GetClaimedRelicIds(owner);
		HashSet<ModelId> shown = new();
		options.RemoveAll(option => option.Relic is { } relic
			&& (option.IsLocked || claimed.Contains(relic.Id) || !shown.Add(relic.Id)));

		int slotsLeft = RewardSlots - shown.Count;
		if (slotsLeft <= 0)
		{
			return;
		}

		var remaining = candidates.OrderBy(static entry => entry.Key.Entry, StringComparer.Ordinal)
			.Where(entry => !shown.Contains(entry.Key)).ToArray();
		Rng rng = new(owner.RunState.Rng.Seed, FormattableString.Invariant(
			$"hextech-adventures-relics-{owner.RunState.CurrentActIndex}-{ancientId.Entry}-{owner.RunState.GetPlayerSlotIndex(owner)}"));
		Fill(remaining.Where(entry => !claimed.Contains(entry.Key)).Select(static entry => entry.Value).ToList());
		if (slotsLeft > 0)
		{
			Fill(remaining.Where(entry => claimed.Contains(entry.Key)).Select(static entry => entry.Value).ToList());
		}

		void Fill(List<EventOption> pool)
		{
			while (slotsLeft > 0 && pool.Count > 0)
			{
				int index = rng.NextInt(pool.Count);
				options.Add(pool[index]);
				pool.RemoveAt(index);
				slotsLeft--;
			}
		}
	}

}
#endif
