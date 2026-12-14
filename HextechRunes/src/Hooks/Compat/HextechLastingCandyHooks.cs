using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

internal static class HextechLastingCandyHooks
{
	internal static bool CanRollRarity(CardRarity rarity) =>
		rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare;

	[HarmonyPatch(typeof(LastingCandy), "CardPoolFilter")]
	[HextechPatch("reward.lasting-candy-pool", "持久糖果的卡牌奖励池")]
	private static class CardPoolFilterPatch
	{
		[HarmonyPostfix]
		private static void Postfix(CardModel card, ref bool __result)
		{
			// Some character pools also contain Ancient Powers. They can block the
			// vanilla duplicate fallback even though combat rarity rolls cannot pick them.
			__result = __result && CanRollRarity(card.Rarity);
		}
	}
}
