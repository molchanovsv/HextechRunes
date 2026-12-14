namespace HextechRunes;

public sealed class SwiftAndSafeRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedCardsDrawnThisCombat { get => default; set { } }
}
