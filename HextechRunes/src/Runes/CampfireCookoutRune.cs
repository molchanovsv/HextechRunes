using MegaCrit.Sts2.Core.Entities.RestSite;

namespace HextechRunes;

public sealed class CampfireCookoutRune : HextechRelicBase
{
	private static readonly AccessTools.FieldRef<SmithRestSiteOption, IEnumerable<CardModel>?> Selection =
		AccessTools.FieldRefAccess<SmithRestSiteOption, IEnumerable<CardModel>?>("_selection");

	protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Nourishing>();

	internal async Task<bool> ApplyNourishingAfterSmith(Task<bool> original, SmithRestSiteOption option)
	{
		if (!await original)
		{
			return false;
		}

		foreach (CardModel card in Selection(option) ?? [])
		{
			if (card.Owner == Owner && card.Pile?.Type == PileType.Deck && ModelDb.Enchantment<Nourishing>().CanEnchant(card))
			{
				CardCmd.Enchant<Nourishing>(card, 2m);
			}
		}
		return true;
	}

	// AfterRestSiteSmith 只传玩家；原版的打铁选项保留了本次成功升级的具体牌。
	[HarmonyPatch(typeof(SmithRestSiteOption), nameof(SmithRestSiteOption.OnSelect))]
	[HextechPatch("rune.campfire-cookout.smith", "篝火烹饪", Rune = typeof(CampfireCookoutRune))]
	private static class SmithPatch
	{
		private static readonly Func<RestSiteOption, Player> GetOwner = AccessTools.MethodDelegate<Func<RestSiteOption, Player>>(
			AccessTools.PropertyGetter(typeof(RestSiteOption), "Owner"));

		[HarmonyPostfix]
		private static void Postfix(SmithRestSiteOption __instance, ref Task<bool> __result)
		{
			if (GetOwner(__instance).GetRelic<CampfireCookoutRune>() is { } rune)
			{
				__result = rune.ApplyNourishingAfterSmith(__result, __instance);
			}
		}
	}
}
