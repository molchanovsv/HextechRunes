namespace HextechRunes;

public sealed class OverlordBloodArmorRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("MissingHpPercent", 15m),
		new PowerVar<StrengthPower>(1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	public override Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		int strength = CalculateStrength(Owner.Creature.MaxHp, Owner.Creature.CurrentHp, DynamicVars["MissingHpPercent"].BaseValue);
		if (strength <= 0)
		{
			return Task.CompletedTask;
		}

		Flash();
		return PowerCmd.Apply<StrengthPower>(Owner.Creature, strength * DynamicVars.Strength.BaseValue, Owner.Creature, null);
	}

	internal static int CalculateStrength(decimal maximumHp, decimal currentHp, decimal thresholdPercent = 15m) =>
		maximumHp <= 0m ? 0 : FloorToInt(Math.Clamp(maximumHp - currentHp, 0m, maximumHp) * 100m / (maximumHp * thresholdPercent));
}
