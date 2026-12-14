namespace HextechRunes;

public sealed class EscapePlanRune : RetiredSilverRune
{
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedPendingTrigger { get => default; set { } }

	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public bool SavedTriggeredThisCombat { get => default; set { } }
}
