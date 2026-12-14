using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void ArtifactDoesNotBlockOnlyTheScopedExpiryOfSilverTemporaryStats()
	{
		(_, Player first, Player second) = CreatePrismaticEnemyFixture();
		Creature owner = first.Creature;
		Creature other = second.Creature;
		StrengthPower strength = CreateMutableTestModel<StrengthPower>();
		DexterityPower dexterity = CreateMutableTestModel<DexterityPower>();
		WeakPower weak = CreateMutableTestModel<WeakPower>();
		ArtifactPower artifact = CreateMutableTestModel<ArtifactPower>();
		SetOwner(artifact, owner);
		var shield = CreateMutableTestModel<HextechPowerShieldTemporaryStrengthPower>();
		var training = CreateMutableTestModel<HextechCrossTrainingTemporaryDexterityPower>();
		var tempo = CreateMutableTestModel<HextechLethalTempoTemporaryStrengthPower>();
		var vanilla = CreateMutableTestModel<FlexPotionPower>();
		foreach (PowerModel power in new PowerModel[] { shield, training, tempo, vanilla })
		{
			SetOwner(power, owner);
		}

		MethodInfo prefix = FindPatchMethod(typeof(HextechArtifactCompatibilityHooks), "TryModifyPatch", "Prefix")!;
		Expect(!Bypasses(strength, -1m, owner), "a normal self-applied Strength debuff still reaches vanilla Artifact");
		var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Task pending = HextechSilverTemporaryStatExpiry.ApplyExpiry<StrengthPower>(shield, owner, async () =>
		{
			await resume.Task;
			Expect(Bypasses(strength, -1m, owner), "Power Shield's exact self-expiry bypasses Artifact even after an await");
			Expect(!Bypasses(strength, -1m, other) && !Bypasses(dexterity, -1m, owner) && !Bypasses(strength, 1m, owner),
				"another applier, another stat and a positive application still go through vanilla");
			Expect(!Bypasses(weak, 2m, owner), "an unrelated genuine self-debuff still goes through Artifact");
			Expect(!HextechSilverTemporaryStatExpiry.Matches(strength, other, -1m, other), "a different target never inherits the exception");

			// A failing nested scope must restore the exact outer strength scope.
			try
			{
				await HextechSilverTemporaryStatExpiry.ApplyExpiry<DexterityPower>(training, owner, () =>
				{
					Expect(Bypasses(dexterity, -1m, owner) && !Bypasses(strength, -1m, owner),
						"Cross Training's temporary Dexterity has its own exact scope");
					return Task.FromException(new InvalidOperationException("test nested failure"));
				});
			}
			catch (InvalidOperationException failure) when (failure.Message == "test nested failure")
			{
			}
			Expect(Bypasses(strength, -1m, owner) && !Bypasses(dexterity, -1m, owner), "the previous scope is restored on failure");
		});
		Expect(!Bypasses(strength, -1m, owner), "a suspended expiry does not leak into its caller");
		resume.SetResult();
		pending.GetAwaiter().GetResult();
		Expect(!Bypasses(strength, -1m, owner), "the caller remains outside any expiry after completion");

		HextechSilverTemporaryStatExpiry.ApplyExpiry<StrengthPower>(tempo, owner, () =>
		{
			Expect(!Bypasses(strength, -1m, owner), "Lethal Tempo retains its separate expiry behavior");
			return Task.CompletedTask;
		}).GetAwaiter().GetResult();
		HextechSilverTemporaryStatExpiry.ApplyExpiry<StrengthPower>(vanilla, owner, () =>
		{
			Expect(!Bypasses(strength, -1m, owner), "vanilla Flex Potion never inherits the exception");
			return Task.CompletedTask;
		}).GetAwaiter().GetResult();

		bool Bypasses(PowerModel stat, decimal amount, Creature applier)
		{
			object?[] args = [artifact, stat, owner, amount, applier, -99m, true];
			bool runsOriginal = (bool)prefix.Invoke(null, args)!;
			return !runsOriginal && (decimal)args[5]! == amount && !(bool)args[6]!;
		}

		static void SetOwner(PowerModel power, Creature creature) =>
			AccessTools.Property(typeof(PowerModel), nameof(PowerModel.Owner)).SetValue(power, creature);
	}
}
