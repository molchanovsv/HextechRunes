namespace HextechRunes;

public sealed class SacrificeRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedCountThisCombat { get => default; set { } }
}
