namespace HextechRunes;

public sealed class OverthinkingItRune : HextechRelicBase
{
	private bool _hadTurn;
	private bool _damaged;
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<ThinkingAhead>()];

	public override Task BeforeCombatStart()
	{
		_hadTurn = false;
		_damaged = false;
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == Owner.Creature && result.UnblockedDamage > 0)
		{
			_damaged = true;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
	{
		if (player != Owner || Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combat)
		{
			return;
		}
		bool grant = BeginOwnerTurn(ref _hadTurn, ref _damaged);
		if (grant)
		{
			Flash();
			CardModel card = combat.CreateCard<ThinkingAhead>(Owner);
			card.AddKeyword(CardKeyword.Ethereal);
			await HextechCardGeneration.AddGeneratedCardToCombat(card, PileType.Hand, addedByPlayer: true);
		}
	}

	internal static bool BeginOwnerTurn(ref bool hadTurn, ref bool damaged)
	{
		bool grant = hadTurn && !damaged;
		hadTurn = true;
		damaged = false;
		return grant;
	}
}
