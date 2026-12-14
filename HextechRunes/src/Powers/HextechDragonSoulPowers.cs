using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace HextechRunes;

public sealed class HextechOceanDragonSoulPower : HextechPowerBase
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Side || Amount <= 0m || !Owner.IsAlive)
		{
			return;
		}

		Flash();
		await CreatureCmd.Heal(Owner, Amount);
	}
}

public sealed class HextechInfernalDragonSoulPower : HextechPowerBase
{
	private bool _triggeredThisTurn;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override Task AfterSideTurnStart(CombatSide side, HextechCombatState combatState)
	{
		if (side == Owner.Side)
		{
			_triggeredThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_triggeredThisTurn
			|| Amount <= 0m
			|| !Owner.IsAlive
			|| !cardPlay.IsFirstInSeries
			|| cardPlay.IsAutoPlay
			|| cardPlay.Card.Owner?.Creature != Owner
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		List<Creature> targets = GetTargets(cardPlay).ToList();
		if (targets.Count == 0)
		{
			return;
		}

		if (!HextechCombatProcTracker.TryConsumeOwnerTurnProc(ref _triggeredThisTurn))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<HextechBurnPower>(targets, Amount, Owner, cardPlay.Card);
	}

	private IEnumerable<Creature> GetTargets(CardPlay cardPlay)
	{
		if (cardPlay.Target is { Side: CombatSide.Enemy, IsAlive: true } target)
		{
			yield return target;
			yield break;
		}

		if (cardPlay.Card.TargetType != TargetType.AllEnemies || Owner.CombatState == null)
		{
			yield break;
		}

		foreach (Creature enemy in Owner.CombatState.HittableEnemies)
		{
			yield return enemy;
		}
	}
}

public sealed class HextechDragonSoulPower : HextechPowerBase
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterEnergyResetLate(Player player)
	{
		if (player.Creature != Owner || Amount <= 0m || !Owner.IsAlive)
		{
			return;
		}

		await PlayerCmd.GainEnergy(Amount, player);
		Flash();
	}
}

public sealed class HextechMountainDragonSoulPower : HextechPowerBase
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnStart(CombatSide side, HextechCombatState combatState)
	{
		if (side != Owner.Side || Amount <= 0m || !Owner.IsAlive)
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<PlatingPower>(Owner, Amount, Owner, null);
	}
}

public sealed class HextechChemtechDragonSoulPower : HextechPowerBase
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
	{
		if (side != Owner.Side || Amount <= 0 || !Owner.IsAlive
			|| Owner.Player is not { PlayerCombatState: { } state } player)
		{
			return;
		}

		Flash();
		await CreatureCmd.Damage(choiceContext, Owner, 1m, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
		if (!Owner.IsAlive)
		{
			return;
		}
		List<CardModel> eligible = state.Hand.Cards.Where(static card => card.IsUpgradable && !card.IsUpgraded).ToList();
		for (int i = 0; i < (int)Amount && eligible.Count > 0; i++)
		{
			int chosen = player.RunState.Rng.CombatCardGeneration.NextInt(eligible.Count);
			CardModel card = eligible[chosen];
			eligible.RemoveAt(chosen);
			CardCmd.Upgrade(card, CardPreviewStyle.None);
		}
	}
}

public sealed class HextechCloudDragonSoulPower : HextechPowerBase
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		return player.Creature == Owner && Owner.IsAlive ? count + Amount : count;
	}
}
