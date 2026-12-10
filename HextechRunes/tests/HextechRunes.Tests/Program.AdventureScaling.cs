using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Rooms;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void AdventureLoopOptInSurvivesSaveAndHostSync()
	{
		using ModEnabledOverride loadedConfig = new();
		HextechRunConfigurationSnapshot defaults = HextechRuneConfiguration.GetDefaultSnapshot();
		Expect(!defaults.AdventureLoopsEnabled, "new runs default to the normal ending");
		HextechRunConfigurationSnapshot enabled = defaults with { AdventureLoopsEnabled = true };

		HextechMayhemModifier source = CreateMutableTestModel<HextechMayhemModifier>();
		source.SetRunConfigurationSnapshot(enabled, "loop settings test");
		HextechMayhemModifier loaded = CreateMutableTestModel<HextechMayhemModifier>();
		loaded.SavedHextechRunConfigurationSnapshotJson = source.SavedHextechRunConfigurationSnapshotJson;
		Expect(loaded.AdventureLoopsEnabled, "saved run holds its opt-in");
		source.SetRunConfigurationSnapshot(defaults, "legacy snapshot without opt-in");
		loaded.SavedHextechRunConfigurationSnapshotJson = source.SavedHextechRunConfigurationSnapshotJson;
		Expect(!loaded.AdventureLoopsEnabled, "saved run without the field defaults off");

		Expect(Decode(Encode(enabled)).AdventureLoopsEnabled, "client follows an enabled host");
		Expect(!Decode(Encode(defaults)).AdventureLoopsEnabled, "client treats a missing optional tail as off");
		Expect(!HextechConfigShareCodec.TryParse(HextechConfigShareCodec.Export(enabled))!.Snapshot.AdventureLoopsEnabled,
			"config share code does not change the loop setting");

		static PlayerChoiceResult Encode(HextechRunConfigurationSnapshot snapshot) =>
			HextechChoiceCodec.CreateActRoll(0, HextechRarityTier.Gold, null, false,
				snapshot.EnemyHexCountsByAct, snapshot.DisabledPlayerRuneIds, snapshot);

		static HextechRunConfigurationSnapshot Decode(PlayerChoiceResult roll)
		{
			Expect(HextechChoiceCodec.TryDecodeActRoll(roll, 0, out _, out _, out _, out _, out _, out HextechRunConfigurationSnapshot snapshot),
				"act roll decodes");
			return snapshot;
		}
	}

	[HextechTest]
	private static void AdventureStatsGrowLinearlyAtCycleBoundaries()
	{
		SequenceEqual(new[] { 0, 0, 0, 1, 1, 1, 2 }, Enumerable.Range(0, 7).Select(HextechAdventureScaling.CompletedCycles),
			"a cycle contains exactly three acts");
		Equal(0m, HextechAdventureScaling.EnemyHpBonus(2, RoomType.Boss), "no loop bonus on Act 3");
		Equal(2m, HextechAdventureScaling.EnemyHpBonus(3, RoomType.Monster), "normal encounter on Act 4");
		Equal(1.75m, HextechAdventureScaling.EnemyHpBonus(3, RoomType.Elite), "elite encounter on Act 4");
		Equal(1.5m, HextechAdventureScaling.EnemyHpBonus(5, RoomType.Boss), "boss encounter on Act 6");
		Equal(4m, HextechAdventureScaling.EnemyHpBonus(6, RoomType.Monster), "normal encounter on Act 7");
		Equal(1.30m, HextechAdventureScaling.EnemyCombatMultiplier(3), "first bonus to damage, block and healing");
		Equal(1.55m, HextechAdventureScaling.AddContribution(HextechAdventureScaling.EnemyCombatMultiplier(3), 1.25m),
			"combat hex and cycle contributions add");
		Equal(1.60m, HextechAdventureScaling.EnemyCombatMultiplier(6), "second combat bonus is linear");
		Equal(82, HextechAdventureScaling.CombatGold(75, 3), "the Poverty roll is rounded down after adding gold");
		Equal(120, HextechAdventureScaling.CombatGold(100, 6), "two loops add twenty percent");
	}

	[HextechTest]
	private static void AdventureActIndicesKeepCoopSlotsSeparateFromRewardTiers()
	{
		Equal(0, HextechAdventureScaling.ActSlot(3), "co-op treats Act 4 as the first position of a cycle");
		Equal(2, HextechAdventureScaling.ActTier(3), "reward chance stays at Act 3");
		Equal(2, HextechAdventureScaling.ActSlot(14), "co-op Act 15 uses the third position");
		Expect(HextechAdventureScaling.CanAddCycle(12, multiplayer: true), "co-op can enter cycle five");
		Expect(!HextechAdventureScaling.CanAddCycle(15, multiplayer: true), "another full cycle would exceed the four-bit network field");
		Expect(HextechAdventureScaling.CanAddCycle(15, multiplayer: false), "solo does not have the network limit");
	}
}
