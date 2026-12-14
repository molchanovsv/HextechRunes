namespace HextechRunes;

public sealed class HomeguardRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedTookUnblockedDamageSinceLastTurn { get => default; set { } }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedHasPreviousTurn { get => default; set { } }
}
