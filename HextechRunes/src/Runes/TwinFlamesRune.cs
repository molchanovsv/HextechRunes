using MegaCrit.Sts2.Core.Helpers;

namespace HextechRunes;

public sealed class TwinFlamesRune : HextechRelicBase
{
	internal const int BaseMissiles = 2;
	private int _targetRollsThisCombat;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Missiles", BaseMissiles)];

	public override Task BeforeCombatStart()
	{
		_targetRollsThisCombat = 0;
		return Task.CompletedTask;
	}

	internal static int MissileCount(int energySpent) => BaseMissiles + Math.Max(0, energySpent);

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Creature.IsDead || !IsOwnedSkill(cardPlay.Card) || Owner.Creature.CombatState is not HextechCombatState combat)
		{
			return;
		}

		Creature source = Owner.Creature;
		int count = MissileCount(cardPlay.Resources.EnergySpent);
		string cardKey = HextechStableRandom.CardKey(cardPlay.Card);
		for (int shot = 0; shot < count && source.CombatState == combat; shot++)
		{
			int roll = ConsumeCombatProcOrdinal(ref _targetRollsThisCombat);
			Creature? target = HextechRuneTargeting.PickRandomHittableEnemy(Owner, combat, "twin-flames-target",
				combat.RoundNumber.ToString(System.Globalization.CultureInfo.InvariantCulture),
				roll.ToString(System.Globalization.CultureInfo.InvariantCulture), cardKey);
			if (target == null)
			{
				break;
			}
			if (shot == 0)
			{
				Flash([target]);
			}
			Creature[] targets = [target];
			_ = TaskHelper.RunSafely(HextechMissileVolley.PlayVfxAsync(source, targets, 1, HextechCombatVfx.PlayTwinFlamesMissile));
			await HextechMissileVolley.ResolveVolleyDamageInLockstepAsync(choiceContext, source, combat, targets, 1, _ => 1m);
		}
	}
}
