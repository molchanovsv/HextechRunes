using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class InvestmentsRune : RelicBundleRuneBase
{
	internal const int InitialGold = 80;
	protected override IReadOnlyList<Type> BundledRelicTypes { get; } = [typeof(MawBank)];
	protected override IEnumerable<DynamicVar> CanonicalVars => [new GoldVar(InitialGold)];

	public override async Task AfterObtained()
	{
		await PlayerCmd.GainGold(DynamicVars.Gold.BaseValue, Owner);
		await base.AfterObtained();
	}
}
