namespace HextechRunes;

public sealed class GrievousWoundsRune : HextechRelicBase
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("BlockReductionPercent", 33m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<GrievousWoundsPower>()
	];

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (!Owner.Creature.IsAlive || target.Side != CombatSide.Enemy || !target.IsAlive
			|| result.TotalDamage <= 0 || !IsDamageFromOwner(dealer, cardSource))
		{
			return;
		}

		decimal blockLoss = BlockToRemove(target.Block, DynamicVars["BlockReductionPercent"].BaseValue);
		bool applyWound = result.UnblockedDamage > 0 && target.GetPower<GrievousWoundsPower>() == null;
		if (blockLoss == 0 && !applyWound)
		{
			return;
		}

		Flash([target]);
		if (blockLoss > 0)
		{
			await HextechRuneApiCompat.LoseBlock(choiceContext, target, blockLoss, Owner.Creature);
		}
		if (applyWound && target.IsAlive)
		{
			await PowerCmd.Apply<GrievousWoundsPower>(choiceContext, target, 1m, Owner.Creature, cardSource);
		}
	}

	// 由原版结算小数格挡损失，原版取整的是剩余格挡。
	internal static decimal BlockToRemove(int remainingBlock, decimal percent) => remainingBlock * percent / 100m;
}
