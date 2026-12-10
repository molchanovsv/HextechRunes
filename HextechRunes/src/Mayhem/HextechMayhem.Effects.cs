namespace HextechRunes;

internal sealed partial class HextechMayhemModifier
{
	internal async Task TryApplyServantMasterIllusion(Creature creature, Creature? applier, CardModel? cardSource)
	{
		if (CombatTracking.HandlingServantMasterIllusion
			|| creature.Side != CombatSide.Enemy
			|| !creature.IsAlive
			|| creature.CombatState?.RunState != RunState
			|| !creature.HasPower<MinionPower>()
			|| creature.HasPower<IllusionPower>())
		{
			return;
		}

		try
		{
			CombatTracking.HandlingServantMasterIllusion = true;
			await PowerCmd.Apply<IllusionPower>(creature, 1m, applier ?? creature, cardSource);
		}
		finally
		{
			CombatTracking.HandlingServantMasterIllusion = false;
		}
	}

	private bool TrackPlayerAttackCardPlayedThisTurn(CardPlay cardPlay)
	{
		return HextechCombatProcTracker.TrackPlayerAttackCardPlayedThisTurn(CombatTracking, cardPlay);
	}

	internal void RefreshPlayerAttackCostDoublingPreviews(IEnumerable<Creature> playerCreatures)
	{
		if (!HextechEnemyHexEffects.HasActiveAttackCostPreviewEffect(this))
		{
			return;
		}

		foreach (Creature playerCreature in playerCreatures)
		{
			Player? player = playerCreature.Player;
			if (player == null
				|| playerCreature.CombatState?.RunState != RunState)
			{
				continue;
			}

			foreach (CardModel card in PileType.Hand.GetPile(player).Cards)
			{
				if (card.Type == CardType.Attack && !card.EnergyCost.CostsX)
				{
					HextechPresentation.TryRun("AttackCostPreview", $"Cost visual refresh failed for {card.Id}", card.InvokeEnergyCostChanged);
				}
			}
		}
	}

	internal int GetPlayerAttacksPlayedThisTurn(CardModel card)
	{
		return HextechCombatProcTracker.GetPlayerAttacksPlayedThisTurn(CombatTracking, card);
	}

	public decimal ModifyEnemyHealAmount(Creature creature, decimal amount)
	{
		if (creature.Side != CombatSide.Enemy)
		{
			return amount;
		}

		HextechEnemyHexContext context = new(this);
		HextechEnemyHexEffect[] orderedHealEffects = ActiveMonsterHexCache.GetHealEffects(
			this, ActState, GetCurrentStageIndex(), IsInCombatRoomForMonsterHexRecovery(), out HextechEnemyHexEffect[] activeEffects);
		bool adventure = HextechAdventureScaling.IsActive(RunState);
		decimal multiplier = adventure ? HextechAdventureScaling.EnemyCombatMultiplier(RunState.CurrentActIndex) : 1m;
		foreach (HextechEnemyHexEffect effect in activeEffects)
		{
			decimal contribution = effect.ModifyEnemyHealMultiplicative(context, creature, amount);
			multiplier = adventure ? HextechAdventureScaling.AddContribution(multiplier, contribution)
				: HextechEnemyCoefficientHelper.MultiplyDistinctHexMultiplier(multiplier, contribution);
		}

		amount *= adventure ? Math.Max(0m, multiplier) : multiplier;
		foreach (HextechEnemyHexEffect effect in orderedHealEffects)
		{
			amount = effect.ModifyEnemyHealAmount(context, creature, amount);
		}

		return amount;
	}
}
