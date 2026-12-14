namespace HextechRunes;

public sealed class CorrosionRune : HextechRelicBase
{
	internal const int TemporarySlowAmount = 5;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HextechPlayerSlowPower>("SlowPower", TemporarySlowAmount)];
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HextechPlayerSlowPower>()];

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combat)
		{
			return Task.CompletedTask;
		}

		Creature? target = HextechRuneTargeting.PickRandomHittableEnemy(Owner, combat, "corrosion-turn-start",
			Owner.PlayerCombatState!.TurnNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
		return target == null ? Task.CompletedTask : ApplySlow(target, null);
	}

	public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		return target.Side == CombatSide.Enemy && target.IsAlive && result.TotalDamage > 0
			&& IsDamageFromOwner(dealer, cardSource)
			&& target.Powers.Any(static power => power.Amount > 0 && power is HextechPlayerSlowPower or HextechTemporarySlowPower or SlowPower)
			? ApplySlow(target, cardSource)
			: Task.CompletedTask;
	}

	private Task ApplySlow(Creature target, CardModel? cardSource)
	{
		Flash([target]);
		return PowerCmd.Apply<HextechTemporarySlowPower>(target, DynamicVars["SlowPower"].BaseValue, Owner.Creature, cardSource);
	}
}
