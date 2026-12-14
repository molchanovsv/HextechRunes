using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void SilverHealingRebirthReplacesOnlyItsOwnTailAfterSaveAndInventoryChanges()
	{
		using SilverHealingCommandScope commands = new();
		using IDisposable models = InjectMissingModels(typeof(RebirthRune), typeof(LizardTail), typeof(BloodVial));
		commands.PatchRelicPath();
		(_, Player beforeLoad, Player afterLoad) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(beforeLoad);
		PrepareSilverHealingPlayer(afterLoad);
		LizardTail ordinary = RelicCmd.Obtain<LizardTail>(beforeLoad).GetAwaiter().GetResult();
		RebirthRune original = (RebirthRune)ModelDb.Relic<RebirthRune>().ToMutable();
		beforeLoad.AddRelicInternal(original, silent: true);
		original.AfterObtained().GetAwaiter().GetResult();
		LizardTail granted = beforeLoad.Relics.OfType<LizardTail>().Last();
		Expect(!original.IsGift(ordinary) && original.IsGift(granted), "the exact instance returned by the native grant is tracked");
		Equal(2, original.SavedRebirthTailOrdinal, "the native gift is the second tail before saving");

		SerializableRelic[] save = SaveSilverHealingRelics(beforeLoad);
		MethodBase restore = ResolveDeclaredPatchTarget(typeof(RebirthRune), "RestoreTailPatch");
		restore.Invoke(afterLoad, [save.Select(RelicModel.FromSerializable), true]);
		RebirthRune restored = afterLoad.GetRelic<RebirthRune>()!;
		LizardTail[] restoredTails = afterLoad.Relics.OfType<LizardTail>().ToArray();
		LizardTail restoredGift = restoredTails[1];
		Expect(!restored.IsGift(restoredTails[0]) && restored.IsGift(restoredGift), "native inventory hydration rebinds the right restored instance");

		LizardTail inserted = (LizardTail)ModelDb.Relic<LizardTail>().ToMutable();
		afterLoad.AddRelicInternal(inserted, index: 0, silent: true);
		Equal(3, restored.SavedRebirthTailOrdinal, "an earlier insertion changes the serialized ordinal without changing the tracked reference");
		afterLoad.RemoveRelicInternal(restoredTails[0], silent: true);
		Equal(2, restored.SavedRebirthTailOrdinal, "removal compacts the saved ordinal safely");
		inserted.AfterPreventingDeath(afterLoad.Creature).GetAwaiter().GetResult();
		Expect(inserted.WasUsed && afterLoad.GetRelic<BloodVial>() == null && restored.IsGift(restoredGift),
			"consuming the other Lizard Tail leaves the gift and does not add a Blood Vial");

		restoredGift.AfterPreventingDeath(afterLoad.Creature).GetAwaiter().GetResult();
		Expect(restoredGift.WasUsed && !afterLoad.Relics.Contains(restoredGift) && afterLoad.GetRelic<BloodVial>() != null,
			"consuming the exact gift replaces it with Blood Vial");
		Expect(afterLoad.Relics.Contains(inserted), "the unrelated tail survives replacement");
		Equal(0, restored.SavedRebirthTailOrdinal, "the saved marker is cleared after replacement");
		SequenceEqual(new[] { 40m, 40m }, commands.Heals.Select(static call => call.Amount), "both tails still use the native 50 percent revive");
		restored.ReplaceConsumedTail(Task.CompletedTask, restoredGift).GetAwaiter().GetResult();
		Equal(1, afterLoad.Relics.OfType<BloodVial>().Count(), "replaying a consumed gift does not duplicate Blood Vial");
	}

	[HextechTest]
	private static void SilverHealingCampfireOnlyEnchantSuccessfulSelectedSmithCards()
	{
		using IDisposable models = InjectMissingModels(typeof(Nourishing), typeof(UniversalSpiral));
		(_, Player holder, Player teammate) = CreatePrismaticEnemyFixture();
		CampfireCookoutRune rune = CreateMutableTestModel<CampfireCookoutRune>();
		rune.Owner = holder;
		CardModel selected = AddSilverHealingCard(holder);
		CardModel unchanged = AddSilverHealingCard(holder);
		CardModel existing = AddSilverHealingCard(holder);
		CardModel foreign = AddSilverHealingCard(teammate);
		CardCmd.Enchant<UniversalSpiral>(existing, 1m);
		SmithRestSiteOption smith = new(holder);
		AccessTools.Field(typeof(SmithRestSiteOption), "_selection").SetValue(smith, new[] { selected, existing, foreign });
		Expect(!rune.ApplyNourishingAfterSmith(Task.FromResult(false), smith).GetAwaiter().GetResult()
			&& selected.Enchantment == null, "cancelling Smith leaves the deck untouched");

		CardCmd.Upgrade(selected, CardPreviewStyle.None);
		Expect(rune.ApplyNourishingAfterSmith(Task.FromResult(true), smith).GetAwaiter().GetResult(), "the successful native Smith result is preserved");
		Expect(selected.Enchantment is Nourishing { Amount: 2 } && selected.CurrentUpgradeLevel == 1,
			"the upgraded selected card receives Nourishing 2");
		Expect(unchanged.Enchantment == null && foreign.Enchantment == null && existing.Enchantment is UniversalSpiral,
			"unselected cards, teammate cards and occupied enchantment slots are unchanged");
		rune.ApplyNourishingAfterSmith(Task.FromResult(true), smith).GetAwaiter().GetResult();
		Expect(selected.Enchantment is Nourishing { Amount: 2 }, "a repeated or replayed Smith result does not stack Nourishing");
	}

	[HextechTest]
	private static void SilverHealingNourishingHealsOncePerCardAndResetsForACombatCopy()
	{
		using SilverHealingCommandScope commands = new();
		using IDisposable models = InjectMissingModels(typeof(Nourishing));
		(_, Player holder, Player teammate) = CreatePrismaticEnemyFixture();
		CardModel one = AddSilverHealingCard(holder, PileType.Hand);
		CardModel two = AddSilverHealingCard(teammate, PileType.Hand);
		Nourishing first = CardCmd.Enchant<Nourishing>(one, 2m)!;
		Nourishing second = CardCmd.Enchant<Nourishing>(two, 2m)!;
		BlockingPlayerChoiceContext choice = new();
		first.OnPlay(choice, null).GetAwaiter().GetResult();
		first.OnPlay(choice, null).GetAwaiter().GetResult();
		second.OnPlay(choice, null).GetAwaiter().GetResult();
		Expect(first.Status == EnchantmentStatus.Disabled && second.Status == EnchantmentStatus.Disabled,
			"both the first play and the UI marker are per enchantment instance");
		SequenceEqual(new[] { (holder.Creature, 2m), (teammate.Creature, 2m) }, commands.Heals,
			"each card heals its own owner once");

		var clone = (Nourishing)AccessTools.Method(typeof(AbstractModel), "MutableClone").Invoke(first, null)!;
		CardModel clonedCard = AddSilverHealingCard(holder, PileType.Hand);
		clonedCard.EnchantInternal(clone, first.Amount);
		Expect(clone.Status == EnchantmentStatus.Normal, "a fresh native clone has an unused first play");
		clone.OnPlay(choice, null).GetAwaiter().GetResult();
		Expect(commands.Heals.Last() == (holder.Creature, 2m) && commands.Heals.Count == 3,
			"the cloned enchantment gets its own single heal");
	}

	private static CardModel AddSilverHealingCard(Player owner, PileType pile = PileType.Deck)
	{
		DefendIronclad card = CreateMutableTestModel<DefendIronclad>();
		card.Owner = owner;
		pile.GetPile(owner).AddInternal(card, silent: true);
		return card;
	}

	private static SerializableRelic[] SaveSilverHealingRelics(Player player)
	{
		// CLI tests skip the full native ModelDb and wire-layout initialization. Populate just the
		// per-type JSON cache that the game normally builds to exercise the real relic save roundtrip.
		var cache = (Dictionary<Type, List<PropertyInfo>>)AccessTools.Field(typeof(ModelIdSerializationCache), "_savedPropertyCache").GetValue(null)!;
		Type type = typeof(RebirthRune);
		cache.TryGetValue(type, out List<PropertyInfo>? prior);
		try
		{
			cache[type] = [AccessTools.Property(type, nameof(RebirthRune.SavedRebirthTailOrdinal))];
			return player.Relics.Select(static relic => relic.ToSerializable()).ToArray();
		}
		finally
		{
			if (prior == null)
			{
				cache.Remove(type);
			}
			else
			{
				cache[type] = prior;
			}
		}
	}

	private static void PrepareSilverHealingPlayer(Player player)
	{
		AccessTools.Field(typeof(Player), "_relics").SetValue(player, new List<RelicModel>());
		AccessTools.Field(typeof(Creature), "_maxHp").SetValue(player.Creature, 80);
	}

	private sealed class SilverHealingCommandScope : IDisposable
	{
		private static SilverHealingCommandScope? _current;
		private readonly Harmony _harmony = new("Natsuki.HextechRunes.Tests.SilverHealingCommands");
		private readonly bool _oldTestMode = TestMode.IsOn;

		internal List<(Creature Creature, decimal Amount)> Heals { get; } = [];

		internal SilverHealingCommandScope()
		{
			_current = this;
			TestMode.IsOn = true;
			try
			{
				Patch(typeof(CreatureCmd), nameof(CreatureCmd.Heal), [typeof(Creature), typeof(decimal), typeof(bool)], nameof(CaptureHeal));
			}
			catch
			{
				Dispose();
				throw;
			}
		}

		internal void PatchRelicPath()
		{
			Patch(typeof(RelicCmd), nameof(RelicCmd.Obtain), [typeof(RelicModel), typeof(Player), typeof(int)], nameof(CaptureObtain));
			Patch(typeof(RelicCmd), nameof(RelicCmd.Remove), [typeof(RelicModel)], nameof(CaptureRemove));
			Patch(typeof(RelicModel), nameof(RelicModel.Flash), [typeof(IEnumerable<Creature>)], nameof(SkipFlash));
			PatchPostfix(typeof(RebirthRune), "ReplaceTailPatch");
			PatchPostfix(typeof(RebirthRune), "RestoreTailPatch");
		}

		private void Patch(Type type, string method, Type[] args, string prefix) =>
			_harmony.Patch(AccessTools.Method(type, method, args), prefix: new HarmonyMethod(typeof(SilverHealingCommandScope), prefix));

		private void PatchPostfix(Type type, string nestedName)
		{
			MethodBase target = ResolveDeclaredPatchTarget(type, nestedName);
			Type patchType = type.GetNestedType(nestedName, BindingFlags.NonPublic)!;
			_harmony.Patch(target, postfix: new HarmonyMethod(patchType, "Postfix"));
		}

		public void Dispose()
		{
			_harmony.UnpatchAll(_harmony.Id);
			_current = null;
			TestMode.IsOn = _oldTestMode;
		}

		private static bool CaptureHeal(Creature creature, decimal amount, ref Task __result)
		{
			_current!.Heals.Add((creature, amount));
			__result = Task.CompletedTask;
			return false;
		}

		private static bool CaptureObtain(RelicModel relic, Player player, int index, ref Task<RelicModel> __result)
		{
			player.AddRelicInternal(relic, index, silent: true);
			__result = Task.FromResult(relic);
			return false;
		}

		private static bool CaptureRemove(RelicModel relic, ref Task __result)
		{
			relic.Owner.RemoveRelicInternal(relic, silent: true);
			__result = Task.CompletedTask;
			return false;
		}

		private static bool SkipFlash() => false;
	}
}
