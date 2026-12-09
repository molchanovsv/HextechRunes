using HextechRunesSponsorPack;

namespace HextechRunes;

internal static class HextechForgeShopPriceHelper
{
	public static int GetCurrentRandomForgeShopPrice()
	{
		// 同 HextechForgeGrantHelper:有本局快照时不回落本地配置。
		if (RunManager.Instance.DebugOnlyGetState() is RunState runState
			&& TryGetRandomForgeShopPrice(runState, out int price))
		{
			return price;
		}

		return HextechForgeGrantHelper.GetForgeConfigurationWithoutRun().RandomForgeShopPrice;
	}

	public static int GetRandomForgeShopPriceFor(RunState? runState)
	{
		RunState? state = runState ?? RunManager.Instance?.DebugOnlyGetState();
		if (!TryGetRandomForgeShopPrice(state, out int price))
		{
			price = GetCurrentRandomForgeShopPrice();
		}

		if (state != null)
		{
			price = BelieverRune.ApplyForgePriceDeltas(state, price);
		}

		return HextechRunesApi.ApplyForgeShopPriceModifiers(state, price);
	}

	public static int RefreshRandomForgeShopRelic(RandomForgeShopRelic shopRelic, RunState? runState = null)
	{
		int price = GetRandomForgeShopPriceFor(runState);
		shopRelic.SetDisplayedPrice(price);
		return price;
	}

	private static bool TryGetRandomForgeShopPrice(RunState? runState, out int price)
	{
		price = 0;
		HextechMayhemModifier? modifier = HextechMayhemModifier.FindIn(runState);
		if (modifier == null)
		{
			return false;
		}

		price = modifier.RandomForgeShopPrice;
		return true;
	}
}
