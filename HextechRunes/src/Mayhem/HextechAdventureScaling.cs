namespace HextechRunes;

internal static class HextechAdventureScaling
{
	internal const int ActsPerCycle = 3;
	internal const int SerializedActSlots = 1 << 4;

	internal static int ActSlot(int actIndex) => actIndex % ActsPerCycle;

	internal static int CompletedCycles(int actIndex) => actIndex / ActsPerCycle;

	internal static int ActTier(int actIndex) => Math.Min(actIndex, ActsPerCycle - 1);

	internal static bool CanAddCycle(int actCount, bool multiplayer) =>
		!multiplayer || actCount <= SerializedActSlots - ActsPerCycle;

	internal static decimal EnemyHpBonus(int actIndex, RoomType roomType) =>
		CompletedCycles(actIndex) * (roomType switch
		{
			RoomType.Elite => 1.75m,
			RoomType.Boss => 1.50m,
			_ => 2m,
		});

	internal static decimal EnemyCombatMultiplier(int actIndex) => 1m + 0.30m * CompletedCycles(actIndex);

	internal static decimal AddContribution(decimal multiplier, decimal contribution) => multiplier + (contribution - 1m);

	internal static int CombatGold(int amount, int actIndex) =>
		(int)Math.Min(int.MaxValue, Math.Floor(amount * (1m + 0.10m * CompletedCycles(actIndex))));

	internal static bool IsActive(IRunState state)
	{
#if STS2_114_OR_NEWER
		return state is RunState { Acts: { Count: >= ActsPerCycle } acts, Modifiers: { } modifiers } run
			&& acts.Count % ActsPerCycle == 0
			&& HextechMayhemModifier.FindIn(run) is { IsModActiveForRun: true, IsEndlessLoopActive: false } modifier
			// 已进入循环的旧存档没有开关字段，仍需完整保留循环规则。
			&& (modifier.AdventureLoopsEnabled || HasLegacyCycle(acts))
			&& !HextechGodslayerTrial.IsTrialRun(modifier)
			&& !HasLimitlessModifier(modifiers);
#else
		return false;
#endif
	}

#if STS2_114_OR_NEWER
	private static bool HasLimitlessModifier(IReadOnlyList<ModifierModel> modifiers)
	{
		for (int i = 0; i < modifiers.Count; i++)
		{
			if (modifiers[i].GetType().FullName == "Limitless.LimitlessCode.Config.LimitlessModifier")
			{
				return true;
			}
		}

		return false;
	}

	private static bool HasLegacyCycle(IReadOnlyList<ActModel> acts)
	{
		if (acts.Count <= ActsPerCycle)
		{
			return false;
		}

		for (int slot = 0; slot < ActsPerCycle; slot++)
		{
			if (acts[slot].Id != acts[slot + ActsPerCycle].Id)
			{
				return false;
			}
		}

		return true;
	}
#endif
}
