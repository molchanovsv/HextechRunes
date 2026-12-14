namespace HextechRunes;

public sealed class SpeedDemonRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedTriggeredThisTurn { get => default; set { } }
}
