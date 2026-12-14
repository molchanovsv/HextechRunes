namespace HextechRunes;

public sealed class PowerShieldRune : TurnScopedRelicBase
{
	private bool _triggeredThisTurn;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	];

	public override async Task BeforeCardPlayed(CardPlay cardPlay)
	{
		EnsureTurnScopedStateCurrent();
		if (cardPlay.Card.Owner != Owner || Owner.Creature.IsDead || !TryConsumeTurnProc(ref _triggeredThisTurn))
		{
			return;
		}

		var (strength, dexterity) = Benefits(cardPlay.Card.Type, Owner.RunState.CurrentActIndex + 1);
		if (strength == 0 && dexterity == 0)
		{
			return;
		}
		Flash();
		if (strength > 0)
		{
			await PowerCmd.Apply<HextechPowerShieldTemporaryStrengthPower>(Owner.Creature, strength, Owner.Creature, cardPlay.Card);
		}
		if (dexterity > 0)
		{
			await PowerCmd.Apply<HextechPowerShieldTemporaryDexterityPower>(Owner.Creature, dexterity, Owner.Creature, cardPlay.Card);
		}
	}

	internal static (int Strength, int Dexterity) Benefits(CardType type, int actNumber) => type switch
	{
		CardType.Skill => (actNumber, 0),
		CardType.Attack => (0, actNumber),
		CardType.Power => (1, 1),
		_ => (0, 0)
	};

	protected override void ResetTurnScopedState() => _triggeredThisTurn = false;
}
