namespace HextechRunes;

public sealed class ProtectiveVeilRune : HextechRelicBase
{
	private int _drawn;

	// 保留旧字段的身份；读到旧版的回合数不当作本版抽牌数。
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedTurnsThisCombat { get => 0; set { } }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedVeilCardsDrawn
	{
		get => _drawn;
		set => _drawn = Math.Max(0, value) % CardsPerArtifact;
	}

	internal const int CardsPerArtifact = 12;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ArtifactPower>(1m), new CardsVar(CardsPerArtifact)];
	protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ArtifactPower>()];

	public override Task BeforeCombatStart()
	{
		_drawn = 0;
		return Owner.Creature.IsDead ? Task.CompletedTask : GainArtifact();
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_drawn = 0;
		return Task.CompletedTask;
	}

	public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card.Owner != Owner || Owner.Creature.IsDead || !RecordDraw(ref _drawn))
		{
			return Task.CompletedTask;
		}
		return GainArtifact();
	}

	internal static bool RecordDraw(ref int drawn)
	{
		if (++drawn < CardsPerArtifact)
		{
			return false;
		}
		drawn = 0;
		return true;
	}

	private Task GainArtifact()
	{
		Flash();
		return PowerCmd.Apply<ArtifactPower>(Owner.Creature, DynamicVars["ArtifactPower"].BaseValue, Owner.Creature, null);
	}
}
