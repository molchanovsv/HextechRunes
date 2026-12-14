using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class TravelerRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(Planisphere), typeof(MealTicket)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
