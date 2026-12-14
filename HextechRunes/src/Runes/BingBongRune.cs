using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class BingBongRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(BingBong)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
