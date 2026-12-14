using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class RebirthRune : HextechRelicBase
{
	private LizardTail? _gift;
	private int _unboundTailOrdinal;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => BundledRelicHoverTips([typeof(LizardTail), typeof(BloodVial)]);

	// 原版蜥蜴尾巴没有实例 ID。保存时写下本次赠送实例在同类遗物中的序号，从 1 起算。
	// 读档或联机重建背包后立即恢复引用，之后再插入或移除其他副本，不会认错对象。
	[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
	public int SavedRebirthTailOrdinal
	{
		get
		{
			if (_gift == null)
			{
				return _unboundTailOrdinal;
			}

			int ordinal = 0;
			foreach (LizardTail tail in Owner.Relics.OfType<LizardTail>())
			{
				ordinal++;
				if (ReferenceEquals(tail, _gift))
				{
					return ordinal;
				}
			}
			return 0;
		}
		set
		{
			_gift = null;
			_unboundTailOrdinal = value;
		}
	}

	public override async Task AfterObtained()
	{
		_gift = await RelicCmd.Obtain<LizardTail>(Owner);
	}

	internal bool IsGift(LizardTail tail) => ReferenceEquals(_gift, tail);

	internal void BindSavedTail()
	{
		if (_unboundTailOrdinal > 0)
		{
			_gift = Owner.Relics.OfType<LizardTail>().ElementAtOrDefault(_unboundTailOrdinal - 1);
		}
		_unboundTailOrdinal = 0;
	}

	internal async Task ReplaceConsumedTail(Task original, LizardTail tail)
	{
		await original;
		if (!tail.WasUsed || !IsGift(tail) || !Owner.Relics.Contains(tail))
		{
			return;
		}

		_gift = null;
		Flash();
		await RelicCmd.Replace(tail, ModelDb.Relic<BloodVial>().ToMutable());
	}

	[HarmonyPatch(typeof(LizardTail), nameof(LizardTail.AfterPreventingDeath), typeof(Creature))]
	[HextechPatch("rune.rebirth.replace-tail", "重生", Rune = typeof(RebirthRune))]
	private static class ReplaceTailPatch
	{
		[HarmonyPostfix]
		private static void Postfix(LizardTail __instance, ref Task __result)
		{
			RebirthRune? rune = __instance.Owner.Relics.OfType<RebirthRune>().FirstOrDefault(candidate => candidate.IsGift(__instance));
			if (rune != null)
			{
				__result = rune.ReplaceConsumedTail(__result, __instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "PopulateRelics", typeof(IEnumerable<RelicModel>), typeof(bool))]
	[HextechPatch("rune.rebirth.restore-tail", "重生", Rune = typeof(RebirthRune))]
	private static class RestoreTailPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			foreach (RebirthRune rune in __instance.Relics.OfType<RebirthRune>())
			{
				rune.BindSavedTail();
			}
		}
	}
}
