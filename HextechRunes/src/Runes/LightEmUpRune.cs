namespace HextechRunes;

public sealed class LightEmUpRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedAttacksPlayedThisCombat { get => default; set { } }
}
