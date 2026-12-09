using HarmonyLib;
using HextechRunesSponsorPack;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void BundledPlayerRunesUseNativeRegistrationAndPresentation()
	{
		PlayerRuneRegistration[] expected =
		[
			new(typeof(StarlightSparkleRune), HextechRarityTier.Gold),
			new(typeof(CosplayRune), HextechRarityTier.Prismatic),
			new(typeof(OtterAndFriendsRune), HextechRarityTier.Prismatic, TagKey: "MULTIPLAYER"),
			new(typeof(RegretRune), HextechRarityTier.Prismatic, TagKey: "SURVIVAL"),
			new(typeof(GastritisRune), HextechRarityTier.Prismatic, TagKey: "OUTPUT"),
			new(typeof(EnchantmentMasterRune), HextechRarityTier.Prismatic),
			new(typeof(DesperateFinaleRune), HextechRarityTier.Prismatic),
			new(typeof(AbyssalContractRune), HextechRarityTier.Prismatic),
			new(typeof(BelieverRune), HextechRarityTier.Prismatic)
		];

		HashSet<Type> expectedTypes = expected.Select(static entry => entry.Type).ToHashSet();
		SequenceEqual(expected, HextechPlayerRuneRegistry.Registrations.Where(entry => expectedTypes.Contains(entry.Type)),
			"all bundled player runes retain their common-pool metadata and order in the built-in registry");
		foreach (PlayerRuneRegistration entry in expected)
		{
			ModelId id = ModelDb.GetId(entry.Type);
			Expect(HextechCatalog.GetConfigurablePlayerRuneTypesForRarity(entry.Rarity).Contains(entry.Type),
				$"{entry.Type.Name} is in its ordinary configurable rarity pool");
			Expect(!HextechCatalog.GetDefaultDisabledPlayerRuneIds().Contains(id),
				$"{entry.Type.Name} stays enabled by default");
			Equal(null, HextechExternalContentRegistry.GetAssetModId(id), $"{entry.Type.Name} has no external source");
		}

		RelicModel rune = new RegretRune();
		Equal("GENERIC", HextechCatalog.GetPlayerRunePoolKey(rune), "bundled runes receive the common pool label");
		Equal("SURVIVAL", HextechCatalog.GetPlayerRuneTagKey(rune), "bundled runes retain their own tags");
		Equal("res://HextechRunes/images/relics/regretRune.png", HextechAssets.TryGetCustomRelicIconPath(rune),
			"bundled rune icon uses the built-in relic asset pipeline");

		var getSourceKey = AccessTools.DeclaredMethod(typeof(HextechRuneConfigMenuHooks), "GetConfigSourceKey");
		Equal(getSourceKey.Invoke(null, [ModelDb.GetId(typeof(SlapRune))]),
			getSourceKey.Invoke(null, [ModelDb.GetId(typeof(RegretRune))]),
			"bundled runes use the same configuration group as built-in runes");
	}
}
