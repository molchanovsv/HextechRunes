namespace HextechRunes;

public sealed class BadTasteRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedProcsThisTurn { get => default; set { } }
}
