using System.Runtime.CompilerServices;
using HarmonyLib;
using HextechRunesSponsorPack;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void MayhemClonesAndOlderSavesGetIndependentRunState()
	{
		using IDisposable models = InjectMissingModels(typeof(HextechMayhemModifier));
		HextechMayhemModifier canonical = ModelDb.Modifier<HextechMayhemModifier>();
		HextechMayhemModifier first = (HextechMayhemModifier)canonical.ToMutable();
		first.SetMonsterHexesForAct(0, [MonsterHexKind.MikaelsBlessing]);
		first.SetStageResolved(0, true);
		first.SavedActSelectionIndexOffset = 4;
		first.CombatTracking.MikaelsBlessingTriggers[1] = 2;

		HextechMayhemModifier second = (HextechMayhemModifier)canonical.ToMutable();
		HextechMayhemModifier loaded = (HextechMayhemModifier)ModifierModel.FromSerializable(new SerializableModifier { Id = canonical.Id });
		foreach (HextechMayhemModifier independent in new[] { second, loaded })
		{
			Equal(0, independent.GetMonsterHexesForAct(0).Count, "a missing saved hex row starts empty");
			Expect(!independent.IsStageResolved(0), "the previous run's resolved stage does not carry over");
			Equal(0, independent.SavedActSelectionIndexOffset, "a missing saved loop offset starts at zero");
			Equal(0, independent.CombatTracking.MikaelsBlessingTriggers.Count, "combat counters are local to the run");
		}

		loaded.SetMonsterHexesForAct(0, [MonsterHexKind.FirstAidKit]);
		SequenceEqual(new[] { MonsterHexKind.MikaelsBlessing }, first.GetMonsterHexesForAct(0), "loading another run does not replace the first run's hexes");
		Equal(2, first.CombatTracking.MikaelsBlessingTriggers[1], "the first run retains its own combat counters");
		Equal(0, second.GetMonsterHexesForAct(0).Count, "the fresh run does not inherit the restored run's changes");
	}

	[HextechTest]
	private static void OtterAndFriendsCopiesTrackRoundRecipientsIndependently()
	{
		using IDisposable models = InjectMissingModels(typeof(OtterAndFriendsRune));
		OtterAndFriendsRune canonical = ModelDb.Relic<OtterAndFriendsRune>();
		RelicModel first = canonical.ToMutable();
		RelicModel second = canonical.ToMutable();
		var recipients = AccessTools.Field(typeof(OtterAndFriendsRune), "_buffedPlayersThisRound");
		HashSet<ulong> firstRound = (HashSet<ulong>)recipients.GetValue(first)!;
		HashSet<ulong> secondRound = (HashSet<ulong>)recipients.GetValue(second)!;

		Expect(firstRound.Add(42), "the first owner's copy can select this recipient");
		Expect(secondRound.Add(42), "another owner's copy can select the same recipient");
		Expect(!firstRound.Add(42) && !secondRound.Add(42), "both copies still deduplicate their own recipients");
		secondRound.Clear();
		Expect(firstRound.Contains(42), "round cleanup in one copy leaves the other's recipients intact");
	}

	[HextechTest]
	private static void EnemyThresholdDedupUsesDamageResultIdentityAndResetsBetweenCombats()
	{
		Creature enemy = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
		DamageResult first = new(enemy, ValueProp.Move) { UnblockedDamage = 25 };
		DamageResult second = new(enemy, ValueProp.Move) { UnblockedDamage = 25 };
		HextechMayhemCombatTrackingState tracking = new();

		Expect(tracking.TryRecordEnemyThresholdDamage(first), "the first hit can trigger Mikael's Blessing");
		Expect(!tracking.TryRecordEnemyThresholdDamage(first), "a repeated callback for the same hit is ignored");
		Expect(tracking.TryRecordEnemyThresholdDamage(second), "a distinct hit with identical values can trigger again");
		Expect(!tracking.TryRecordEnemyThresholdDamage(first), "an earlier hit remains deduplicated after another hit");
		HextechMayhemCombatTrackingSerializer.Clear(tracking);
		Expect(tracking.TryRecordEnemyThresholdDamage(first), "combat tracking reset clears transient hit identities");
	}

	[HextechTest]
	private static void EnemyHealOptimizationPreservesDecimalAndRefreshesEffectOrder()
	{
		(HextechEnemyHexContext context, Player player, _) = CreatePrismaticEnemyFixture();
		PrepareEnemyHexActivationForTest(context);
		Creature enemy = CreatePrismaticTestCreature(CombatSide.Enemy, (CombatState)player.Creature.CombatState!);
		AccessTools.Field(typeof(Creature), "_maxHp").SetValue(enemy, 100);
		HextechMayhemModifier modifier = context.Modifier;
		modifier.SetStageResolved(0, true);
		modifier.SetMonsterHexesForAct(0, [MonsterHexKind.GlassCannon, MonsterHexKind.FirstAidKit, MonsterHexKind.GoldenSpatula]);
		HextechEnemyHexEffect[] registered = modifier.GetActiveEnemyHexEffects(out _);
		Equal(3, registered.Length, "the fixture exercises two heal multipliers and the Glass Cannon cap");

		foreach (decimal amount in new[] { 9.125000m, 90m })
		{
			decimal expected = amount * HextechEnemyCoefficientHelper.CombineMultipliersByHex(
				registered.Select(effect => (effect.Kind, effect.ModifyEnemyHealMultiplicative(context, enemy, amount))));
			foreach (HextechEnemyHexEffect effect in registered.OrderBy(static effect => effect.EnemyHealOrder))
			{
				expected = effect.ModifyEnemyHealAmount(context, enemy, expected);
			}

			SequenceEqual(decimal.GetBits(expected), decimal.GetBits(modifier.ModifyEnemyHealAmount(enemy, amount)),
				"healing retains the old calculation, including decimal scale");
		}
		Equal(20m, modifier.ModifyEnemyHealAmount(enemy, 90m), "the heal is capped after multiplying");

		modifier.SetMonsterHexesForAct(0, []);
		SequenceEqual(decimal.GetBits(90m), decimal.GetBits(modifier.ModifyEnemyHealAmount(enemy, 90m)),
			"changing the active effects invalidates the cached heal order");
	}

	[HextechTest]
	private static void MonsterUpgradeMoveCollectsFirstIntentOfEachType()
	{
		Creature owner = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
		CeremonialBeastStrengthIntent strength = new(owner, 1);
		ThievingHopperTheftIntent theft = new(owner);
		ChomperDazedIntent dazed = new(owner, 1);
		PunchConstructArtifactIntent artifact = new(owner, 1);
		MechaKnightBurnIntent burn = new(owner, 1);
		AttackDefenseUnityBlockIntent block = new(owner, [new SingleAttackIntent(7)]);
		HextechCombatHooks.MonsterUpgradeMoveIntents upgrades = HextechCombatHooks.CollectMonsterUpgradeMoveIntents(
			[new BuffIntent(), block, burn, strength, artifact, dazed, theft, new MechaKnightBurnIntent(owner, 2),
				new CeremonialBeastStrengthIntent(owner, 3)]);

		Expect(upgrades.HasAny, "the move has Hextech upgrades");
		Expect(ReferenceEquals(strength, upgrades.Strength) && ReferenceEquals(burn, upgrades.Burn), "the first duplicate of each intent type wins");
		Expect(ReferenceEquals(theft, upgrades.Theft) && ReferenceEquals(dazed, upgrades.Dazed)
			&& ReferenceEquals(artifact, upgrades.Artifact) && ReferenceEquals(block, upgrades.Block),
			"the other types retain their original intent instances");
		Expect(!HextechCombatHooks.CollectMonsterUpgradeMoveIntents([new SingleAttackIntent(7), new DefendIntent()]).HasAny,
			"an ordinary move keeps the original task path");
	}
}
