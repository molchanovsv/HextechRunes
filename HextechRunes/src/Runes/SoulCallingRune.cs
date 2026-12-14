namespace HextechRunes;

public sealed class SoulCallingRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedAddedThisCombat { get => default; set { } }
}
