namespace HextechRunes;

public sealed class JoyrideRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("CardsPerJoy", 11m)];
	internal static int Count(int deckSize) => deckSize / 11;

#if STS2_113_OR_NEWER
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<Joy>()];

	public override async Task BeforeCombatStart()
	{
		if (Owner.Creature.IsDead || Owner.Creature.CombatState is not HextechCombatState combat)
		{
			return;
		}
		int count = Count(Owner.Deck.Cards.Count);
		if (count > 0)
		{
			Flash();
			await HextechCardGeneration.AddGeneratedCardsToCombat(
				Enumerable.Range(0, count).Select(_ => (CardModel)combat.CreateCard<Joy>(Owner)).ToArray(),
				PileType.Discard, addedByPlayer: true);
		}
	}
#else
	public override bool IsAvailableForPlayer(Player player) => false;
#endif
}
