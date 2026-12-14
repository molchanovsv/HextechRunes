using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class ShoppingSpreeRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(LordsParasol)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
