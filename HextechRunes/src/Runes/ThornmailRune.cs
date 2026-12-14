namespace HextechRunes;

public sealed class ThornmailRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ThornsPower>(2m)];
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ThornsPower>()];

	public override Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead)
		{
			return Task.CompletedTask;
		}

		Flash();
		return PowerCmd.Apply<ThornsPower>(Owner.Creature,
			CalculateThorns(Owner.RunState.CurrentActIndex, DynamicVars["ThornsPower"].BaseValue), Owner.Creature, null);
	}

	internal static decimal CalculateThorns(int actIndex, decimal perAct = 2m) => (Math.Max(0, actIndex) + 1m) * perAct;
}
