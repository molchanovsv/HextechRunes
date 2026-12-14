using MegaCrit.Sts2.Core.Entities.Cards;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void CardRewardsUseTheNativeScrollingGridFromFiveChoices()
	{
		for (int count = 0; count <= 4; count++)
		{
			Expect(!HextechCardRewardGridHooks.UsesGrid(count), $"{count} choices keep the original reward row");
		}

		foreach (int count in new[] { 5, 8, 104 })
		{
			Expect(HextechCardRewardGridHooks.UsesGrid(count), $"{count} choices use the native scrolling grid");
		}
	}

	[HextechTest]
	private static void LastingCandyExcludesRaritiesThatWouldBlockItsDuplicateFallback()
	{
		foreach (CardRarity rarity in Enum.GetValues<CardRarity>())
		{
			Equal(rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare,
				HextechLastingCandyHooks.CanRollRarity(rarity), $"combat rarity roll eligibility for {rarity}");
		}
	}
}
