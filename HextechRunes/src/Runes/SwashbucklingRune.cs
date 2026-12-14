using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class SwashbucklingRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(CloakClasp), typeof(ParryingShield)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
