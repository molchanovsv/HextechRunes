using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class FaustianDealsRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(Fiddle)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
