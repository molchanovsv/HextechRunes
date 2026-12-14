using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class BackToBeginningsRune : RelicBundleRuneBase
{
	internal static IReadOnlyList<Type> Relics { get; } = [typeof(BurningBlood), typeof(RingOfTheSnake)];
	protected override IReadOnlyList<Type> BundledRelicTypes => Relics;
}
