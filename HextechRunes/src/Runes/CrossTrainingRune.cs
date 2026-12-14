namespace HextechRunes;

public sealed class CrossTrainingRune : HextechRelicBase
{
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	];

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		TrainingStat stat = OppositeStat(power is StrengthPower, power is DexterityPower, amount, TemporaryStatPatch.IsApplyingTemporaryStat);
		if (power.Owner != Owner.Creature || Owner.Creature.IsDead || stat == TrainingStat.None)
		{
			return Task.CompletedTask;
		}
		Flash();
		return stat == TrainingStat.Dexterity
			? PowerCmd.Apply<HextechCrossTrainingTemporaryDexterityPower>(Owner.Creature, 1m, Owner.Creature, cardSource)
			: PowerCmd.Apply<HextechCrossTrainingTemporaryStrengthPower>(Owner.Creature, 1m, Owner.Creature, cardSource);
	}

	internal enum TrainingStat { None, Strength, Dexterity }

	internal static TrainingStat OppositeStat(bool strength, bool dexterity, decimal amount, bool temporary)
	{
		if (temporary || amount <= 0m)
		{
			return TrainingStat.None;
		}
		return strength ? TrainingStat.Dexterity : dexterity ? TrainingStat.Strength : TrainingStat.None;
	}

	[HarmonyPatch]
	[HextechPatch("common.cross-training.temporary-stat", "交叉训练")]
	private static class TemporaryStatPatch
	{
		private static readonly AsyncLocal<bool> ApplyingTemporaryStat = new();
		internal static bool IsApplyingTemporaryStat => ApplyingTemporaryStat.Value;

		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods()
		{
			foreach (Type power in new[] { typeof(TemporaryStrengthPower), typeof(TemporaryDexterityPower) })
			{
				yield return AccessTools.DeclaredMethod(power, nameof(PowerModel.BeforeApplied));
				yield return AccessTools.DeclaredMethod(power, nameof(PowerModel.AfterPowerAmountChanged));
				yield return AccessTools.DeclaredMethod(power, nameof(PowerModel.AfterSideTurnEnd));
			}
		}

		[HarmonyPrefix]
		private static void Prefix(out bool __state)
		{
			__state = ApplyingTemporaryStat.Value;
			ApplyingTemporaryStat.Value = true;
		}

		// 异步回调继承作用域；立即复原发起命令的调用方，避免将其它加成当成临时属性。
		[HarmonyFinalizer]
		private static void Finalizer(bool __state) => ApplyingTemporaryStat.Value = __state;
	}
}
