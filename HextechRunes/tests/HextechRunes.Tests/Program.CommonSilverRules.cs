using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using NativeBurningBlood = MegaCrit.Sts2.Core.Models.Relics.BurningBlood;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void SharedSilverHasExactlyTheApprovedPoolAndRetiredModelsRemainReadable()
	{
		Type[] expected =
		[
			typeof(AdamantRune), typeof(AttackDefenseUnityRune), typeof(AutomationUpgradeRune), typeof(AwakenSoulRune),
			typeof(BackToBeginningsRune), typeof(BigStrengthRune), typeof(BingBongRune), typeof(BlackCandleRune),
			typeof(BrokenGoldenCrownRune), typeof(CampfireCookoutRune), typeof(CarefulSelectionRune), typeof(CollectorRune),
			typeof(CorrosionRune), typeof(CrossTrainingRune), typeof(DizzySpinningRune), typeof(FaustianDealsRune),
			typeof(FirstAidKitRune), typeof(GrievousWoundsRune), typeof(HiddenGemUpgradeRune), typeof(InvestmentsRune),
			typeof(JoyrideRune), typeof(MindToMatterRune), typeof(OverlordBloodArmorRune), typeof(OverthinkingItRune),
			typeof(PowerShieldRune), typeof(ProtectiveVeilRune), typeof(PuristRune), typeof(RebirthRune), typeof(RepulsorRune),
			typeof(ShoppingSpreeRune), typeof(SlapRune), typeof(StatsRune), typeof(StokeRune), typeof(SwashbucklingRune),
			typeof(ThornmailRune), typeof(TormentorRune), typeof(TransmuteGoldRune), typeof(TravelerRune), typeof(TwinFlamesRune)
		];
		PlayerRuneMetadataCatalog metadata = HextechContentRegistry.PlayerRuneMetadata;
		var commonSilver = metadata.Registrations.Where(row => row.Type.Assembly == typeof(HextechCatalog).Assembly
			&& row.CharacterPool == null && row.Rarity == HextechRarityTier.Silver);
		var actual = commonSilver.Where(row => metadata.IsConfigurable(row.Type)).Select(row => row.Type);
		SetEqual(expected, actual, "the entire shared Silver pool matches the reviewed rows");

		Type[] expectedRetired =
		[
			typeof(BadTasteRune), typeof(BadgeBrothersRune), typeof(BloodIdolRune), typeof(BloodthirstRune),
			typeof(BrutalForceRune), typeof(DexterityToStrengthRune), typeof(DiveBomberRune), typeof(EasyDoesItRune),
			typeof(EscapePlanRune), typeof(EternalArmorUpgradeRune), typeof(FrostWraithRune), typeof(GiantSerpentsFangRune),
			typeof(HeavyHitterRune), typeof(HextechDragonSoulRune), typeof(HomeguardRune), typeof(InfernalDragonSoulRune),
			typeof(KakaRune), typeof(LightEmUpRune), typeof(MentalShieldRune), typeof(MountainSoulRune), typeof(NimbleRune),
			typeof(NonupeipeGenerosityRune), typeof(OceanDragonSoulRune), typeof(RegenerationSuppressionRune), typeof(SacrificeRune),
			typeof(SoulCallingRune), typeof(SpeedDemonRune), typeof(StartupRoutineRune), typeof(StrengthToDexterityRune),
			typeof(SwiftAndSafeRune), typeof(UltimateUnstoppableRune), typeof(UniversalScopeRune), typeof(ZealotRune)
		];
		SetEqual(expectedRetired, commonSilver.Where(row => !metadata.IsConfigurable(row.Type)).Select(row => row.Type),
			"all excluded shared Silver models are exactly the reviewed 33 removals");
		using IDisposable models = InjectMissingModels(expectedRetired);
		var (_, player, _) = CreatePrismaticEnemyFixture();
		foreach (Type type in expectedRetired)
		{
			ModelId id = ModelDb.GetId(type);
			RelicModel model = ModelDb.GetById<RelicModel>(id);
			Expect(model is RetiredSilverRune retired && !retired.IsAvailableForPlayer(player) && !metadata.IsVisible(type),
				$"{id} resolves as an inert model for older saves, outside offers and collection");
			Expect(!HextechCatalog.GetConfigurablePlayerRuneTypesForRarity(HextechRarityTier.Silver).Contains(type),
				$"{id} cannot return through the configurable rarity pool");
		}
		Expect(metadata.IsConfigurable(typeof(VakuuMockeryRune)) && metadata.IsConfigurable(typeof(ViolenceRune))
			&& metadata.IsConfigurable(typeof(MoreUniversalScopeRune)) && metadata.IsConfigurable(typeof(MostUniversalScopeRune)),
			"future Gold and Prismatic work remains in their existing pools");
	}

	[HextechTest]
	private static void SharedSilverBackToBeginningsGrantsBothNativeRelicsAndAllowsDuplicates()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(NativeBurningBlood), typeof(RingOfTheSnake));
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(owner);
		for (int i = 0; i < 2; i++)
		{
			SharedSilverRune<BackToBeginningsRune>(owner).AfterObtained().GetAwaiter().GetResult();
		}
		SequenceEqual(new[] { typeof(NativeBurningBlood), typeof(RingOfTheSnake), typeof(NativeBurningBlood), typeof(RingOfTheSnake) },
			owner.Relics.Select(relic => relic.GetType()), "both native effects are granted in order, even on a second grant");
	}

	[HextechTest]
	private static void SharedSilverFaustianDealsGrantsFiddle()
	{
		AssertSharedSilverBundle<FaustianDealsRune>(typeof(Fiddle));
	}

	[HextechTest]
	private static void SharedSilverTravelerGrantsBothRoomHealingRelics()
	{
		AssertSharedSilverBundle<TravelerRune>(typeof(Planisphere), typeof(MealTicket));
	}

	[HextechTest]
	private static void SharedSilverShoppingSpreeGrantsTheNativeAutomaticMerchantRelic()
	{
		AssertSharedSilverBundle<ShoppingSpreeRune>(typeof(LordsParasol));
	}

	[HextechTest]
	private static void SharedSilverBingBongGrantsTheNativeCardDuplicationRelic()
	{
		AssertSharedSilverBundle<BingBongRune>(typeof(BingBong));
	}

	[HextechTest]
	private static void SharedSilverSwashbucklingGrantsBlockBeforeTheParryingShield()
	{
		AssertSharedSilverBundle<SwashbucklingRune>(typeof(CloakClasp), typeof(ParryingShield));
	}

	[HextechTest]
	private static void SharedSilverInvestmentsPays80AndGrantsMawBank()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(MawBank));
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(owner);
		SharedSilverRune<InvestmentsRune>(owner).AfterObtained().GetAwaiter().GetResult();
		SequenceEqual(new[] { (owner, 80m) }, commands.Gold, "80 immediate Gold belongs to the rune owner");
		Expect(owner.Relics.Single() is MawBank, "Maw Bank is the native relic");
		Equal(12m, owner.Relics.Single().DynamicVars.Gold.BaseValue, "native bank pays 12 per floor");
	}

	[HextechTest]
	private static void SharedSilverAwakenSoulUsesOnePermanentPickAndOmniMakesOnlyItsCopiesFree()
	{
		using SharedSilverTestCommands commands = new();
		commands.PatchDeckCommands();
		using IDisposable models = InjectMissingModels(typeof(OceanDragonSoulCard), typeof(InfernalDragonSoulCard),
			typeof(HextechDragonSoulCard), typeof(MountainDragonSoulCard), typeof(ChemtechDragonSoulCard), typeof(CloudDragonSoulCard));
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		AwakenSoulRune rune = SharedSilverRune<AwakenSoulRune>(owner);
		Expect(rune.HasUponPickupEffect, "selection begins at pickup");
		rune.AfterObtained().GetAwaiter().GetResult();
		CardModel[] cards = commands.Offered.ToArray();
		Equal(6, cards.Select(card => card.Id).Distinct().Count(), "the reward contains all six distinct souls");
		Equal(1, owner.Deck.Cards.Count, "only the selected soul enters the permanent deck");
		Expect(ReferenceEquals(cards[4], owner.Deck.Cards[0]), "the player's chosen Chemtech instance is granted");
		foreach (CardModel offered in cards)
		{
			CardModel canonical = ModelDb.GetById<CardModel>(offered.Id);
			CardModel regular = canonical.ToMutable();
			regular.Owner = owner;
			Equal(1, regular.EnergyCost.GetWithModifiers(CostModifiers.None), "the shared card costs one");
			CardModel omni = canonical.ToMutable();
			omni.Owner = owner;
			OmniDragonSoulRune.PrepareCombatCopy(omni);
			Expect(omni.Keywords.Contains(CardKeyword.Innate), "upgraded soul has Innate");
			Equal(0, omni.EnergyCost.GetWithModifiers(CostModifiers.Local), "Omni copy is free in combat");
			Equal(1, regular.EnergyCost.GetWithModifiers(CostModifiers.Local), "the normal copy is unchanged");
		}
	}

	[HextechTest]
	private static void SharedSilverOverthinkingItChecksDamageBetweenOwnTurns()
	{
		bool hadTurn = false;
		bool damaged = false;
		Expect(!OverthinkingItRune.BeginOwnerTurn(ref hadTurn, ref damaged), "no reward at the first turn");
		Expect(OverthinkingItRune.BeginOwnerTurn(ref hadTurn, ref damaged), "one clean turn qualifies");
		damaged = true;
		Expect(!OverthinkingItRune.BeginOwnerTurn(ref hadTurn, ref damaged), "actual damage disqualifies one turn");
		Expect(OverthinkingItRune.BeginOwnerTurn(ref hadTurn, ref damaged), "damage clears at the next start");
		using SharedSilverTestCommands commands = new();
		commands.PatchCombatCardCommands();
		using IDisposable models = InjectMissingModels(typeof(ThinkingAhead));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		var rune = SharedSilverRune<OverthinkingItRune>(owner);
		BlockingPlayerChoiceContext choice = new();
		rune.AfterPlayerTurnStartEarly(choice, owner).GetAwaiter().GetResult();
		Expect(owner.PlayerCombatState!.Hand.Cards.Count == 0, "the first owner turn creates nothing");
		DamageResult hit = new(owner.Creature, ValueProp.Unpowered) { UnblockedDamage = 1 };
		rune.AfterDamageReceived(choice, owner.Creature, hit, hit.Props, null, null).GetAwaiter().GetResult();
		rune.AfterPlayerTurnStartEarly(choice, partner).GetAwaiter().GetResult();
		rune.AfterPlayerTurnStartEarly(choice, owner).GetAwaiter().GetResult();
		Expect(owner.PlayerCombatState.Hand.Cards.Count == 0, "an intervening teammate turn does not hide HP damage");
		DamageResult blocked = new(owner.Creature, ValueProp.Move) { BlockedDamage = 1 };
		rune.AfterDamageReceived(choice, owner.Creature, blocked, blocked.Props, null, null).GetAwaiter().GetResult();
		rune.AfterPlayerTurnStartEarly(choice, owner).GetAwaiter().GetResult();
		Expect(owner.PlayerCombatState.Hand.Cards.Single() is ThinkingAhead card && card.Keywords.Contains(CardKeyword.Ethereal),
			"a clean owner turn generates one Ethereal Thinking Ahead into the owner's hand");
	}

	[HextechTest]
	private static void SharedSilverJoyrideCountsCompleteGroupsOf11DeckCards()
	{
		SequenceEqual(new[] { 0, 1, 1, 2, 3 },
			new[] { 10, 11, 21, 22, 33 }.Select(JoyrideRune.Count), "only full groups count");
#if STS2_113_OR_NEWER
		using SharedSilverTestCommands commands = new();
		commands.PatchCombatCardCommands();
		using IDisposable models = InjectMissingModels(typeof(Joy));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		for (int i = 0; i < 22; i++) AddSilverHealingCard(owner);
		SharedSilverRune<JoyrideRune>(owner).BeforeCombatStart().GetAwaiter().GetResult();
		Equal(2, owner.PlayerCombatState!.DiscardPile.Cards.OfType<Joy>().Count(), "two Joy enter the owner's combat discard");
		Equal(0, partner.PlayerCombatState!.DiscardPile.Cards.Count, "nothing is added for a teammate");
		Equal(22, owner.Deck.Cards.Count, "the permanent deck is unchanged");
#endif
	}

	[HextechTest]
	private static void SharedSilverOverlordBloodArmorUsesMissingHpAndExactThresholds()
	{
		Equal(0, OverlordBloodArmorRune.CalculateStrength(100, 86), "below the first threshold");
		Equal(1, OverlordBloodArmorRune.CalculateStrength(100, 85), "first threshold");
		Equal(4, OverlordBloodArmorRune.CalculateStrength(80, 31), "fractional health with a smaller maximum");
		Equal(6, OverlordBloodArmorRune.CalculateStrength(100, 0), "six complete thresholds");
	}

	[HextechTest]
	private static void SharedSilverPowerShieldUsesTheFirstCardTypeAndActualActNumber()
	{
		foreach (int act in new[] { 1, 3, 4, 5, 7 })
		{
			Equal((act, 0), PowerShieldRune.Benefits(CardType.Skill, act), "Skill gives temporary Strength");
			Equal((0, act), PowerShieldRune.Benefits(CardType.Attack, act), "Attack gives temporary Dexterity");
			Equal((1, 1), PowerShieldRune.Benefits(CardType.Power, act), "Power gives a fixed point of each");
			Equal((0, 0), PowerShieldRune.Benefits(CardType.Status, act), "first Status does not grant stats");
		}
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(HextechPowerShieldTemporaryStrengthPower), typeof(HextechPowerShieldTemporaryDexterityPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		AccessTools.Field(typeof(RunState), "_currentActIndex").SetValue(owner.RunState, 4);
		AccessTools.Field(typeof(Creature), "_powers").SetValue(owner.Creature, new List<PowerModel>());
		SetAutoProperty(owner.PlayerCombatState!, nameof(PlayerCombatState.TurnNumber), 1);
		var shield = SharedSilverRune<PowerShieldRune>(owner);
		var skill = AddSilverHealingCard(owner, PileType.Hand);
		var foreign = AddSilverHealingCard(partner, PileType.Hand);
		var attack = CreateMutableTestModel<StrikeIronclad>();
		attack.Owner = owner;
		shield.BeforeCardPlayed(CreateCardPlay(foreign)).GetAwaiter().GetResult();
		shield.BeforeCardPlayed(CreateCardPlay(skill)).GetAwaiter().GetResult();
		shield.BeforeCardPlayed(CreateCardPlay(attack)).GetAwaiter().GetResult();
		SetAutoProperty(owner.PlayerCombatState!, nameof(PlayerCombatState.TurnNumber), 2);
		shield.BeforeCardPlayed(CreateCardPlay(attack)).GetAwaiter().GetResult();
		SequenceEqual(new[] { (typeof(HextechPowerShieldTemporaryStrengthPower), owner.Creature, 5m),
			(typeof(HextechPowerShieldTemporaryDexterityPower), owner.Creature, 5m) }, commands.Powers,
			"only the first owned play per owner turn grants the unbounded act-V reward");
	}

	[HextechTest]
	private static void SharedSilverCrossTrainingRespondsOnlyToPositivePermanentStats()
	{
		Equal(CrossTrainingRune.TrainingStat.Dexterity, CrossTrainingRune.OppositeStat(true, false, 9m, false), "Strength gives one Dexterity proc");
		Equal(CrossTrainingRune.TrainingStat.Strength, CrossTrainingRune.OppositeStat(false, true, 1m, false), "Dexterity gives one Strength proc");
		Equal(CrossTrainingRune.TrainingStat.None, CrossTrainingRune.OppositeStat(true, false, 3m, true), "temporary gains cannot recurse");
		Equal(CrossTrainingRune.TrainingStat.None, CrossTrainingRune.OppositeStat(false, true, -2m, false), "stat loss gives nothing");
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(HextechCrossTrainingTemporaryStrengthPower), typeof(HextechCrossTrainingTemporaryDexterityPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		AccessTools.Field(typeof(Creature), "_powers").SetValue(owner.Creature, new List<PowerModel>());
		var rune = SharedSilverRune<CrossTrainingRune>(owner);
		var strength = UpgradeTestPower<StrengthPower>(owner.Creature, 8);
		var dexterity = UpgradeTestPower<DexterityPower>(owner.Creature, 1);
		var foreign = UpgradeTestPower<StrengthPower>(partner.Creature, 8);
		rune.AfterPowerAmountChanged(null!, strength, 8m, owner.Creature, null).GetAwaiter().GetResult();
		rune.AfterPowerAmountChanged(null!, dexterity, 1m, owner.Creature, null).GetAwaiter().GetResult();
		rune.AfterPowerAmountChanged(null!, foreign, 8m, partner.Creature, null).GetAwaiter().GetResult();
		SequenceEqual(new[] { (typeof(HextechCrossTrainingTemporaryDexterityPower), owner.Creature, 1m),
			(typeof(HextechCrossTrainingTemporaryStrengthPower), owner.Creature, 1m) }, commands.Powers,
			"one temporary opposite stat per owned permanent stat gain, regardless of the gained amount");
	}

	[HextechTest]
	private static void SharedSilverProtectiveVeilCountsActualDrawsAcrossTurns()
	{
		int drawn = 0;
		SequenceEqual(new[] { 12, 24 }, Enumerable.Range(1, 26).Where(_ => ProtectiveVeilRune.RecordDraw(ref drawn)),
			"only complete groups grant the extra Artifact");
		Equal(2, drawn, "the incomplete group carries over within the combat");
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(ArtifactPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		AccessTools.Field(typeof(Creature), "_powers").SetValue(owner.Creature, new List<PowerModel>());
		var veil = SharedSilverRune<ProtectiveVeilRune>(owner);
		var ownCard = AddSilverHealingCard(owner);
		var foreign = AddSilverHealingCard(partner);
		veil.BeforeCombatStart().GetAwaiter().GetResult();
		for (int i = 0; i < 11; i++)
		{
			veil.AfterCardDrawn(null!, ownCard, fromHandDraw: true).GetAwaiter().GetResult();
		}
		veil.AfterCardDrawn(null!, foreign, fromHandDraw: false).GetAwaiter().GetResult();
		Equal(1, commands.Powers.Count, "only the initial Artifact before the 12th owned draw");
		veil.AfterCardDrawn(null!, ownCard, fromHandDraw: false).GetAwaiter().GetResult();
		SequenceEqual(Enumerable.Repeat((typeof(ArtifactPower), owner.Creature, 1m), 2), commands.Powers,
			"starting and non-starting actual draws count together");
	}

	[HextechTest]
	private static void SharedSilverThornmailUsesTwiceTheActualActNumber()
	{
		SequenceEqual(new[] { 2m, 6m, 8m, 10m, 14m }, new[] { 0, 2, 3, 4, 6 }.Select(index => ThornmailRune.CalculateThorns(index)),
			"native zero-based act indexes continue beyond the first cycle");
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(ThornsPower));
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		AccessTools.Field(typeof(RunState), "_currentActIndex").SetValue(owner.RunState, 4);
		AccessTools.Field(typeof(Creature), "_powers").SetValue(owner.Creature, new List<PowerModel>());
		SharedSilverRune<ThornmailRune>(owner).BeforeCombatStart().GetAwaiter().GetResult();
		SequenceEqual(new[] { (typeof(ThornsPower), owner.Creature, 10m) }, commands.Powers, "act V applies ten Thorns at combat start");
	}

	[HextechTest]
	private static void SharedSilverChemtechPaysOneHpBeforeUpgradingTwoCombatCards()
	{
		using SharedSilverTestCommands commands = new();
		commands.PatchChemtechDamage();
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		SetAutoProperty(owner.Creature, nameof(Creature.Player), owner);
		var chemtech = UpgradeTestPower<HextechChemtechDragonSoulPower>(owner.Creature, 2);
		BlockingPlayerChoiceContext choice = new();
		chemtech.BeforeTurnEndForParticipants(choice, CombatSide.Player, [partner.Creature]).GetAwaiter().GetResult();
		Equal(0, commands.Damage.Count, "a partner-only extra turn does not run the effect");
		chemtech.BeforeTurnEndForParticipants(choice, CombatSide.Player, [owner.Creature]).GetAwaiter().GetResult();
		SequenceEqual(new[] { (owner.Creature, 1m) }, commands.Damage, "loses one even with an empty hand");
		CardModel[] cards = Enumerable.Range(0, 4).Select(_ => AddSilverHealingCard(owner, PileType.Hand)).ToArray();
		CardCmd.Upgrade(cards[0], CardPreviewStyle.None);
		CardModel deckCard = AddSilverHealingCard(owner);
		cards[1].DeckVersion = deckCard;
		chemtech.BeforeTurnEndForParticipants(choice, CombatSide.Player, [owner.Creature]).GetAwaiter().GetResult();
		Equal(2, commands.Damage.Count, "one additional HP loss on the next turn");
		Equal(2, cards.Skip(1).Count(card => card.IsUpgraded), "two different eligible hand cards are upgraded");
		Expect(!deckCard.IsUpgraded, "no permanent upgrade is applied to the deck");
	}

	[HextechTest]
	private static void SharedSilverBlackCandleBlocksOnlyTheOwnersCurses()
	{
		using SharedSilverTestCommands commands = new();
		commands.PatchDeckCommands();
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		BlackCandleRune rune = SharedSilverRune<BlackCandleRune>(owner);
		var ownedCurse = CreateMutableTestModel<Clumsy>();
		ownedCurse.Owner = owner;
		var partnerCurse = CreateMutableTestModel<Clumsy>();
		partnerCurse.Owner = partner;
		var strike = CreateMutableTestModel<StrikeIronclad>();
		strike.Owner = owner;
		Expect(rune.HasUponPickupEffect && !rune.ShouldAddToDeck(ownedCurse), "owner cannot add a Curse to the deck");
		Expect(rune.ShouldAddToDeck(partnerCurse) && rune.ShouldAddToDeck(strike), "partner's Curses and ordinary cards are unaffected");
		owner.Deck.AddInternal(ownedCurse, silent: true);
		owner.Deck.AddInternal(strike, silent: true);
		partner.Deck.AddInternal(partnerCurse, silent: true);
		rune.AfterObtained().GetAwaiter().GetResult();
		SequenceEqual(new[] { strike }, owner.Deck.Cards, "pickup removes existing Curses only");
		SequenceEqual(new[] { partnerCurse }, partner.Deck.Cards, "partner's deck is untouched");
	}

	[HextechTest]
	private static void SharedSilverBlackCandleFiltersOnlyTheEventOwnersTrashHeapRoll()
	{
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(owner);
		PrepareSilverHealingPlayer(partner);
		owner.AddRelicInternal(SharedSilverRune<BlackCandleRune>(owner), silent: true);
		RelicModel amulet = CreateMutableTestModel<DarkstonePeriapt>();
		RelicModel catcher = CreateMutableTestModel<DreamCatcher>();
		RelicModel boot = CreateMutableTestModel<TheBoot>();
		RelicModel[] pool = [catcher, amulet, boot];

		SequenceEqual(new[] { catcher, boot }, BlackCandleRune.GetTrashHeapRelicPool(pool, owner),
			"only Darkstone Periapt is excluded for the Candle owner");
		Expect(ReferenceEquals(pool, BlackCandleRune.GetTrashHeapRelicPool(pool, partner)),
			"a different player's Candle does not alter your roll");
		Expect(ReferenceEquals(pool, BlackCandleRune.GetTrashHeapRelicPool(pool, null)),
			"an ownerless event keeps the vanilla pool");
		SequenceEqual(new[] { catcher, amulet, boot }, pool, "the vanilla candidates are not modified");

		Type patch = AccessTools.Inner(typeof(BlackCandleRune), "TrashHeapRelicPoolPatch");
		var target = (MethodBase)AccessTools.DeclaredMethod(patch, "TargetMethod").Invoke(null, null)!;
		MethodInfo getPool = AccessTools.PropertyGetter(typeof(TrashHeap), "Relics");
		MethodInfo filter = AccessTools.DeclaredMethod(typeof(BlackCandleRune), nameof(BlackCandleRune.GetTrashHeapRelicPool));
		MethodInfo getOwner = AccessTools.PropertyGetter(typeof(EventModel), nameof(EventModel.Owner));
		var original = PatchProcessor.GetOriginalInstructions(target);
		var patched = (IEnumerable<CodeInstruction>)AccessTools.DeclaredMethod(patch, "Transpiler").Invoke(null, [original, target])!;
		CodeInstruction[] code = patched.ToArray();
		int poolLoad = Array.FindIndex(code, instruction => instruction.Calls(getPool));
		Expect(poolLoad >= 0 && code[poolLoad + 3].Calls(getOwner) && code[poolLoad + 4].Calls(filter),
			"the vanilla pool is filtered with the actual event owner");
		Equal("NextItem", (code[poolLoad + 5].operand as MethodInfo)?.Name,
			"the filtered pool goes straight into the event's single vanilla roll");
	}

	[HextechTest]
	private static void SharedSilverAttackDefenseUnityReplacesOnlyCompleteStarterPairs()
	{
		using SharedSilverTestCommands commands = new();
		commands.PatchDeckCommands();
		using IDisposable models = InjectMissingModels(typeof(IronWave));
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		foreach (int i in Enumerable.Range(0, 3))
		{
			StrikeIronclad strike = CreateMutableTestModel<StrikeIronclad>();
			strike.Owner = owner;
			owner.Deck.AddInternal(strike, silent: true);
		}
		AddSilverHealingCard(owner);
		AddSilverHealingCard(owner);
		SharedSilverRune<AttackDefenseUnityRune>(owner).AfterObtained().GetAwaiter().GetResult();
		Equal(2, owner.Deck.Cards.OfType<IronWave>().Count(), "one Iron Wave per full pair");
		Equal(1, owner.Deck.Cards.OfType<StrikeIronclad>().Count(), "the unmatched Strike remains");
		Equal(0, owner.Deck.Cards.OfType<DefendIronclad>().Count(), "both matching Defends are removed");
	}

	[HextechTest]
	private static void SharedSilverAutomationAddsTwoDrawsOnlyOnTheNativeThreshold()
	{
		Expect(!AutomationUpgradeRune.WillTrigger(2) && AutomationUpgradeRune.WillTrigger(1), "checks the pre-draw native progress");
		Equal(2, CreateMutableTestModel<AutomationUpgradeRune>().DynamicVars.Cards.IntValue, "one activation grants two additional draws");
	}

	[HextechTest]
	private static void SharedSilverDizzySpinningAddsTwoOnlyToTheOwnersStartingDraw()
	{
		using SharedSilverTestCommands commands = new();
		commands.PatchCombatCardCommands();
		using IDisposable models = InjectMissingModels(typeof(Dazed));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		DizzySpinningRune rune = SharedSilverRune<DizzySpinningRune>(owner);
		Equal(7m, rune.ModifyHandDraw(owner, 5m), "owner gets two additional cards");
		Equal(5m, rune.ModifyHandDraw(partner, 5m), "partner is unaffected");
		BlockingPlayerChoiceContext choice = new();
		rune.AfterShuffle(choice, partner).GetAwaiter().GetResult();
		Expect(owner.PlayerCombatState!.DrawPile.Cards.Count == 0, "partner shuffle does not add Dazed");
		rune.AfterShuffle(choice, owner).GetAwaiter().GetResult();
		Expect(owner.PlayerCombatState.DrawPile.Cards.Single() is Dazed, "one Dazed in the owner's draw pile");
	}

	[HextechTest]
	private static void SharedSilverBluntForceKeepsBroadTwentyPercentDamageBonus()
	{
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		Creature enemy = CreatePrismaticTestCreature(CombatSide.Enemy, (CombatState)owner.Creature.CombatState!);
		BigStrengthRune rune = SharedSilverRune<BigStrengthRune>(owner);
		Equal(1.2m, rune.ModifyDamageMultiplicativeCompat(enemy, 8m, ValueProp.Unpowered, owner.Creature, null),
			"the unchanged bonus includes non-attack damage");
		Equal(1m, rune.ModifyDamageMultiplicativeCompat(enemy, 8m, ValueProp.Move, partner.Creature, null),
			"the bonus is scoped to its owner");
	}

	[HextechTest]
	private static void SharedSilverBrokenGoldenCrownKeepsAtLeastOneEncounterReward()
	{
		using SharedSilverTestCommands commands = new();
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		BrokenGoldenCrownRune rune = SharedSilverRune<BrokenGoldenCrownRune>(owner);
		List<CardCreationResult> reward = Enumerable.Range(0, 2)
			.Select(_ => new CardCreationResult(CreateMutableTestModel<StrikeIronclad>())).ToList();
		CardCreationOptions encounter = new([], CardCreationSource.Encounter, CardRarityOddsType.Uniform);
		Expect(!rune.TryModifyCardRewardOptionsLate(partner, reward, encounter), "does not change the teammate's reward");
		Expect(rune.TryModifyCardRewardOptionsLate(owner, reward, encounter), "removes enemy reward choices");
		Equal(1, reward.Count, "never removes the last card choice");
		rune.AfterEnergyResetLate(partner).GetAwaiter().GetResult();
		rune.AfterEnergyResetLate(owner).GetAwaiter().GetResult();
		SequenceEqual(new[] { (owner, 1m) }, commands.Energy, "owner gets one energy whenever energy resets");
	}

	[HextechTest]
	private static void SharedSilverCarefulSelectionFillsAnEncounterRewardUpToFour()
	{
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		CarefulSelectionRune rune = SharedSilverRune<CarefulSelectionRune>(owner);
		Equal(4, rune.DynamicVars.Cards.IntValue, "reward size target is four");
		List<CardCreationResult> reward = Enumerable.Range(0, 4)
			.Select(_ => new CardCreationResult(CreateMutableTestModel<StrikeIronclad>())).ToList();
		CardCreationOptions encounter = new([], CardCreationSource.Encounter, CardRarityOddsType.Uniform);
		Expect(!rune.TryModifyCardRewardOptions(owner, reward, encounter), "no bonus choice above four");
		Expect(!rune.TryModifyCardRewardOptions(partner, reward, encounter), "teammate's rewards are not changed");
	}

	[HextechTest]
	private static void SharedSilverFirstAidKitGivesItsOwnerAQuarterMoreBlockAndHealing()
	{
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(owner);
		FirstAidKitRune rune = SharedSilverRune<FirstAidKitRune>(owner);
		owner.AddRelicInternal(rune, silent: true);
		Equal(1.25m, rune.ModifyBlockMultiplicative(owner.Creature, 8m, ValueProp.Move, null, null), "owner's Block increases by 25%");
		Equal(1m, rune.ModifyBlockMultiplicative(partner.Creature, 8m, ValueProp.Move, null, null), "teammate gets no Block bonus");
		Equal(1.25m, ((IHextechHealingMultiplierProvider)rune).ModifyHealingMultiplicative(owner, owner.Creature, 8m),
			"healing uses the same bonus");
	}

	[HextechTest]
	private static void SharedSilverMindToMatterRewardsPermanentDeckAddsOnly()
	{
		using SharedSilverTestCommands commands = new();
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		MindToMatterRune rune = SharedSilverRune<MindToMatterRune>(owner);
		CardModel ownedDeck = AddSilverHealingCard(owner);
		CardModel ownHand = AddSilverHealingCard(owner, PileType.Hand);
		CardModel teammateDeck = AddSilverHealingCard(partner);
		rune.AfterCardChangedPiles(ownHand, PileType.None, null).GetAwaiter().GetResult();
		rune.AfterCardChangedPiles(teammateDeck, PileType.None, null).GetAwaiter().GetResult();
		rune.AfterCardChangedPiles(ownedDeck, PileType.None, null).GetAwaiter().GetResult();
		SequenceEqual(new[] { (owner.Creature, 2m) }, commands.MaxHp, "only the owner gains two Max HP for the permanent addition");
	}

	[HextechTest]
	private static void SharedSilverPuristConvertsRequestedDrawOnlyDuringOwnTurn()
	{
		using SharedSilverTestCommands commands = new();
		commands.CombatInProgress = true;
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		var combat = (CombatState)owner.Creature.CombatState!;
		AccessTools.Property(typeof(CombatState), nameof(CombatState.CurrentSide)).SetValue(combat, CombatSide.Player);
		SetAutoProperty(((RunState)owner.RunState), nameof(RunState.Modifiers), new List<ModifierModel>());
		PuristRune rune = SharedSilverRune<PuristRune>(owner);
		HextechDrawRequest.Begin(owner, 3m);
		try
		{
			Expect(rune.ShouldDraw(owner, true), "regular starting draw remains");
			Expect(rune.ShouldDraw(partner, false), "partner's draw remains");
			Expect(!rune.ShouldDraw(owner, false), "requested bonus draw is converted");
			rune.AfterPreventingDraw().GetAwaiter().GetResult();
			rune.AfterPreventingDraw().GetAwaiter().GetResult();
			SequenceEqual(new[] { (owner, 3m) }, commands.Energy, "one energy per prevented requested card, only once");
		}
		finally
		{
			HextechDrawRequest.End();
		}
	}

	[HextechTest]
	private static void SharedSilverRepulsorArmsOncePerBattleOnTheOwnersFirstUnblockedHit()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(SlipperyPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		AccessTools.Field(typeof(Creature), "_powers").SetValue(owner.Creature, new List<PowerModel>());
		RepulsorRune rune = SharedSilverRune<RepulsorRune>(owner);
		DamageResult blocked = new(owner.Creature, ValueProp.Move) { BlockedDamage = 5 };
		DamageResult hit = new(owner.Creature, ValueProp.Move) { UnblockedDamage = 1 };
		rune.AfterDamageReceived(null!, owner.Creature, blocked, blocked.Props, null, null).GetAwaiter().GetResult();
		Expect(!rune.SavedPendingTrigger, "fully blocked hits do not arm it");
		rune.AfterDamageReceived(null!, owner.Creature, hit, hit.Props, null, null).GetAwaiter().GetResult();
		Expect(rune.SavedPendingTrigger, "first HP hit arms it");
		rune.AfterPlayerTurnStart(null!, partner).GetAwaiter().GetResult();
		Expect(rune.SavedPendingTrigger, "teammate's turn does not consume it");
		rune.AfterPlayerTurnStart(null!, owner).GetAwaiter().GetResult();
		rune.AfterDamageReceived(null!, owner.Creature, hit, hit.Props, null, null).GetAwaiter().GetResult();
		rune.AfterPlayerTurnStart(null!, owner).GetAwaiter().GetResult();
		SequenceEqual(new[] { (typeof(SlipperyPower), owner.Creature, 2m) }, commands.Powers, "only one award of two Slippery");
	}

	[HextechTest]
	private static void SharedSilverStatsGrantsTwoForgeSelectionsAndTransmuteGoldGrantsOneGoldRune()
	{
		var stats = CreateMutableTestModel<StatsRune>();
		Expect(stats.HasUponPickupEffect, "forge selection begins at pickup");
		Equal(2, stats.DynamicVars["ForgeCount"].IntValue, "Stats! opens two forge selections");
		var transmute = CreateMutableTestModel<TransmuteGoldRune>();
		Expect(transmute.HasUponPickupEffect, "transmute runs when obtained");
		var candidates = (IEnumerable<Type>)AccessTools.Property(typeof(TransmuteGoldRune), "CandidateTypes").GetValue(transmute)!;
		SetEqual(HextechCatalog.GetConfigurablePlayerRuneTypesForRarity(HextechRarityTier.Gold), candidates, "transmute choices come from the Gold pool");
		Equal(1, (int)AccessTools.Property(typeof(TransmuteRuneBase), "ObtainCount").GetValue(transmute)!, "the rune exchanges itself for one result");
	}

	[HextechTest]
	private static void SharedSilverStokeAddsOneRemovalOptionOnlyForTheOwner()
	{
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		StokeRune rune = SharedSilverRune<StokeRune>(owner);
		List<RestSiteOption> options = [];
		Expect(!rune.TryModifyRestSiteOptions(partner, options), "partner has no Stoke option");
		Expect(rune.TryModifyRestSiteOptions(owner, options), "owner gets Stoke");
		Expect(!rune.TryModifyRestSiteOptions(owner, options), "refreshing cannot duplicate the option");
		Expect(options.Single() is StokeRestSiteOption { IsEnabled: false }, "empty deck cannot be stoked");
		AddSilverHealingCard(owner);
		Expect(options.Single().IsEnabled, "a removable deck card enables Stoke");
	}

	[HextechTest]
	private static void SharedSilverSlapAdamantAndTormentorUseDifferentOwnerAndPowerRules()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(DexterityPower), typeof(HextechBurnPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		Creature enemy = CreatePrismaticTestCreature(CombatSide.Enemy, (CombatState)owner.Creature.CombatState!);
		foreach (Creature creature in new[] { owner.Creature, enemy })
		{
			AccessTools.Field(typeof(Creature), "_powers").SetValue(creature, new List<PowerModel>());
		}
		WeakPower selfDebuff = UpgradeTestPower<WeakPower>(owner.Creature, 1);
		WeakPower foeDebuff = UpgradeTestPower<WeakPower>(enemy, 1);
		StrengthPower buff = UpgradeTestPower<StrengthPower>(owner.Creature, 1);
		SlapRune slap = SharedSilverRune<SlapRune>(owner);
		slap.AfterPowerAmountChanged(null!, selfDebuff, 1m, owner.Creature, null).GetAwaiter().GetResult();
		slap.AfterPowerAmountChanged(null!, selfDebuff, 1m, enemy, null).GetAwaiter().GetResult();
		slap.AfterPowerAmountChanged(null!, foeDebuff, 1m, owner.Creature, null).GetAwaiter().GetResult();
		AdamantRune adamant = SharedSilverRune<AdamantRune>(owner);
		adamant.AfterPowerAmountChanged(null!, selfDebuff, 1m, owner.Creature, null).GetAwaiter().GetResult();
		adamant.AfterPowerAmountChanged(null!, buff, 1m, owner.Creature, null).GetAwaiter().GetResult();
		TormentorRune tormentor = SharedSilverRune<TormentorRune>(owner);
		tormentor.AfterPowerAmountChanged(null!, foeDebuff, 1m, partner.Creature, null).GetAwaiter().GetResult();
		tormentor.AfterPowerAmountChanged(null!, foeDebuff, 1m, owner.Creature, null).GetAwaiter().GetResult();
		SequenceEqual(new[] { (typeof(DexterityPower), owner.Creature, 1m), (typeof(DexterityPower), owner.Creature, 1m),
			(typeof(HextechBurnPower), enemy, 2m) }, commands.Powers,
			"Slap grants one Dexterity for either source of self-received debuff, Tormentor adds two Burn only for owner's enemy debuff");
		SequenceEqual(new[] { (owner.Creature, 4m) }, commands.Block, "Adamant grants four Block for a buff only");
	}

	[HextechTest]
	private static void SharedSilverCorrosionAddsFiveOnlyOnHitsAgainstSlowedEnemies()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(typeof(HextechTemporarySlowPower));
		var (_, owner, partner) = CreatePrismaticEnemyFixture();
		var combat = (CombatState)owner.Creature.CombatState!;
		Creature enemy = CreatePrismaticTestCreature(CombatSide.Enemy, combat);
		List<PowerModel> powers = [];
		AccessTools.Field(typeof(Creature), "_powers").SetValue(enemy, powers);
		CorrosionRune rune = SharedSilverRune<CorrosionRune>(owner);
		DamageResult hit = new(enemy, ValueProp.Move) { BlockedDamage = 1 };
		rune.AfterDamageGiven(null!, owner.Creature, hit, hit.Props, enemy, null).GetAwaiter().GetResult();
		Expect(commands.Powers.Count == 0, "an enemy with no Slow does not get the hit bonus");
		powers.Add(UpgradeTestPower<HextechTemporarySlowPower>(enemy, 5));
		rune.AfterDamageGiven(null!, partner.Creature, hit, hit.Props, enemy, null).GetAwaiter().GetResult();
		rune.AfterDamageGiven(null!, owner.Creature, hit, hit.Props, enemy, null).GetAwaiter().GetResult();
		rune.AfterDamageGiven(null!, owner.Creature, hit, hit.Props, enemy, null).GetAwaiter().GetResult();
		SequenceEqual(Enumerable.Repeat((typeof(HextechTemporarySlowPower), enemy, 5m), 2), commands.Powers,
			"each owned fully blocked hit independently adds five temporary Slow after damage");
	}

	private static void AssertSharedSilverBundle<TRune>(params Type[] expected) where TRune : HextechRelicBase, new()
	{
		using SharedSilverTestCommands commands = new();
		using IDisposable models = InjectMissingModels(expected);
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		PrepareSilverHealingPlayer(owner);
		SharedSilverRune<TRune>(owner).AfterObtained().GetAwaiter().GetResult();
		SequenceEqual(expected, owner.Relics.Select(relic => relic.GetType()), "pickup grants the native relic bundle in order");
	}

	private static TRune SharedSilverRune<TRune>(Player owner) where TRune : HextechRelicBase, new()
	{
		TRune rune = CreateMutableTestModel<TRune>();
		rune.Owner = owner;
		return rune;
	}

	private sealed class TestDexterityConverter : AttributeConversionRelicBase
	{
		protected override bool ShouldConvert(PowerModel power) => power is DexterityPower;
		protected override Task ApplyConvertedPower(Creature owner, decimal amount, Creature? applier, CardModel? cardSource) => Task.CompletedTask;
		protected override Task RevertOriginalPower(Creature owner, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource) => Task.CompletedTask;
	}

	private sealed class SharedSilverTestCommands : IDisposable
	{
		private readonly Harmony _harmony = new("HextechRunes.Tests.SharedSilverTestCommands");
		private readonly bool _wasTestMode = TestMode.IsOn;
		private readonly FieldInfo _saveMock = AccessTools.Field(typeof(SaveManager), "_mockInstance");
		private readonly object? _priorSave;
		private static SharedSilverTestCommands? _active;
		internal List<(Player Player, decimal Amount)> Gold { get; } = [];
		internal List<(Player Player, decimal Amount)> Energy { get; } = [];
		internal List<(Creature Target, decimal Amount)> MaxHp { get; } = [];
		internal List<(Type Power, Creature Target, decimal Amount)> Powers { get; } = [];
		internal List<(Creature Target, decimal Amount)> Block { get; } = [];
		internal List<(Creature Target, decimal Amount)> Damage { get; } = [];
		internal List<CardModel> Offered { get; } = [];
		internal bool CombatInProgress { get; set; }

		internal SharedSilverTestCommands()
		{
			_active = this;
			_priorSave = _saveMock.GetValue(null);
			try
			{
				TestMode.IsOn = true;
				SaveManager.MockInstanceForTesting((SaveManager)RuntimeHelpers.GetUninitializedObject(typeof(SaveManager)));
				Patch(AccessTools.Method(typeof(SaveManager), nameof(SaveManager.MarkRelicAsSeen)), nameof(Skip));
				Patch(AccessTools.Method(typeof(RelicModel), nameof(RelicModel.Flash), [typeof(IEnumerable<Creature>)]), nameof(Skip));
				Patch(AccessTools.Method(typeof(RelicCmd), nameof(RelicCmd.Obtain), [typeof(RelicModel), typeof(Player), typeof(int)]), nameof(Obtain));
				Patch(AccessTools.Method(typeof(PlayerCmd), nameof(PlayerCmd.GainGold)), nameof(GainGold));
				Patch(AccessTools.Method(typeof(PlayerCmd), nameof(PlayerCmd.GainEnergy)), nameof(GainEnergy));
				Patch(AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp)), nameof(GainMaxHp));
				Patch(AccessTools.PropertyGetter(typeof(CombatManager), nameof(CombatManager.IsInProgress)), nameof(IsInProgress));
				Patch(typeof(PowerCmd).GetMethods().Single(m => m.Name == nameof(PowerCmd.Apply) && !m.IsGenericMethodDefinition), nameof(ApplyPower));
				Patch(AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.GainBlock), [typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardPlay), typeof(bool)]), nameof(GainBlock));
			}
			catch
			{
				Dispose();
				throw;
			}
		}

		internal void PatchDeckCommands()
		{
			Patch(AccessTools.Method(typeof(CardPileCmd), nameof(CardPileCmd.RemoveFromDeck), [typeof(CardModel), typeof(bool)]), nameof(RemoveCard));
			Patch(AccessTools.Method(typeof(CardPileCmd), nameof(CardPileCmd.Add),
				[typeof(CardModel), typeof(PileType), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool)]), nameof(AddCard));
			Patch(AccessTools.Method(typeof(RunState), nameof(RunState.CreateCard), [typeof(CardModel), typeof(Player)]), nameof(CreateCard));
			Patch(AccessTools.Method(typeof(SaveManager), nameof(SaveManager.MarkCardAsSeen)), nameof(Skip));
			Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromSimpleGrid)), nameof(SelectCard));
		}

		internal void PatchCombatCardCommands()
		{
			Patch(AccessTools.Method(typeof(CombatState), nameof(CombatState.CreateCard), [typeof(CardModel), typeof(Player)]), nameof(CreateCard));
			Patch(AccessTools.Method(typeof(CardPileCmd), nameof(CardPileCmd.AddGeneratedCardsToCombat)), nameof(AddCombatCards));
			Patch(AccessTools.Method(typeof(SaveManager), nameof(SaveManager.MarkCardAsSeen)), nameof(Skip));
		}

		internal void PatchChemtechDamage() => Patch(AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
			[typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardModel), typeof(CardPlay)]), nameof(CaptureDamage));

		private void Patch(MethodBase target, string prefix) =>
			_harmony.Patch(target, prefix: new HarmonyMethod(typeof(SharedSilverTestCommands), prefix));

		public void Dispose()
		{
			_harmony.UnpatchAll(_harmony.Id);
			_saveMock.SetValue(null, _priorSave);
			TestMode.IsOn = _wasTestMode;
			_active = null;
		}

		private static bool Skip() => false;

		private static bool IsInProgress(ref bool __result)
		{
			__result = _active!.CombatInProgress;
			return false;
		}

		private static bool Obtain(RelicModel relic, Player player, int index, ref Task<RelicModel> __result)
		{
			player.AddRelicInternal(relic, index, silent: true);
			__result = Task.FromResult(relic);
			return false;
		}

		private static bool GainGold(Player player, decimal amount, ref Task __result)
		{
			_active!.Gold.Add((player, amount));
			__result = Task.CompletedTask;
			return false;
		}

		private static bool GainEnergy(Player player, decimal amount, ref Task __result)
		{
			_active!.Energy.Add((player, amount));
			__result = Task.CompletedTask;
			return false;
		}

		private static bool GainMaxHp(Creature creature, decimal amount, ref Task __result)
		{
			_active!.MaxHp.Add((creature, amount));
			__result = Task.CompletedTask;
			return false;
		}

		private static bool ApplyPower(PowerModel power, Creature target, decimal amount, ref Task __result)
		{
			_active!.Powers.Add((power.GetType(), target, amount));
			__result = Task.CompletedTask;
			return false;
		}

		private static bool GainBlock(Creature creature, decimal amount, ref Task<decimal> __result)
		{
			_active!.Block.Add((creature, amount));
			__result = Task.FromResult(amount);
			return false;
		}

		private static bool RemoveCard(CardModel card, ref Task __result)
		{
			card.Owner.Deck.RemoveInternal(card, silent: true);
			__result = Task.CompletedTask;
			return false;
		}

		private static bool AddCard(CardModel card, PileType newPileType, ref Task<CardPileAddResult> __result)
		{
			newPileType.GetPile(card.Owner).AddInternal(card, silent: true);
			__result = Task.FromResult(new CardPileAddResult { success = true, cardAdded = card });
			return false;
		}

		private static bool AddCombatCards(IEnumerable<CardModel> cards, PileType newPileType, ref Task<IReadOnlyList<CardPileAddResult>> __result)
		{
			foreach (CardModel card in cards) newPileType.GetPile(card.Owner).AddInternal(card, silent: true);
			__result = Task.FromResult<IReadOnlyList<CardPileAddResult>>([]);
			return false;
		}

		private static bool CaptureDamage(Creature target, decimal amount, ValueProp props, ref Task<IEnumerable<DamageResult>> __result)
		{
			Expect((props & ValueProp.Unblockable) != 0, "the one HP bypasses Block");
			_active!.Damage.Add((target, amount));
			__result = Task.FromResult<IEnumerable<DamageResult>>([]);
			return false;
		}

		private static bool CreateCard(CardModel canonicalCard, Player owner, ref CardModel __result)
		{
			__result = canonicalCard.ToMutable();
			__result.Owner = owner;
			return false;
		}

		private static bool SelectCard(IReadOnlyList<CardModel> cardsIn, CardSelectorPrefs prefs, ref Task<IEnumerable<CardModel>> __result)
		{
			_active!.Offered.AddRange(cardsIn);
			Expect(prefs.MaxSelect == 1 && !prefs.Cancelable, "one selection is required");
			__result = Task.FromResult<IEnumerable<CardModel>>([cardsIn[4]]);
			return false;
		}
	}
}
