using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using FormVfxKind = HextechRunes.HextechFormVfxSafetyHooks.FormVfxKind;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using System.Text.Json;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void MagicMissileUsesThreeThreePercentHits()
	{
		MethodInfo? afterCardPlayed = typeof(MagicMissileRune).GetMethod(
			nameof(MagicMissileRune.AfterCardPlayed),
			BindingFlags.Instance | BindingFlags.Public);
		Equal<AsyncStateMachineAttribute?>(
			null,
			afterCardPlayed?.GetCustomAttribute<AsyncStateMachineAttribute>(),
			"Magic Missile should not hold the card-play hook open while projectiles resolve");
		Equal(1, MagicMissileRune.CalculateMissileDamage(1), "Magic Missile should deal at least one damage");
		Equal(3, MagicMissileRune.CalculateMissileDamage(100), "Magic Missile should deal three percent of 100 max HP");
		Equal(5, MagicMissileRune.CalculateMissileDamage(199), "Magic Missile should round max-HP damage down");
	}

	[HextechTest]
	private static void TwinFlamesUsesTwoMissilesPlusActuallySpentEnergy()
	{
		Equal(2, TwinFlamesRune.MissileCount(-1), "negative or unknown spend does not reduce the base volley");
		Equal(2, TwinFlamesRune.MissileCount(0), "free Skills still fire two missiles");
		Equal(3, TwinFlamesRune.MissileCount(1), "one paid Energy adds one missile");
		Equal(4, TwinFlamesRune.MissileCount(2), "two paid Energy add two missiles");
	}

	[HextechTest]
	private static void ProjectileRunesKeepMultiplayerDamageInsideCardAction()
	{
		foreach (Type runeType in new[] { typeof(MagicMissileRune), typeof(TwinFlamesRune) })
		{
			MethodInfo afterCardPlayed = runeType.GetMethod(
				nameof(HextechRelicBase.AfterCardPlayed),
				BindingFlags.Instance | BindingFlags.Public)
				?? throw new MissingMethodException(runeType.Name, nameof(HextechRelicBase.AfterCardPlayed));
			MethodBase damageBody = afterCardPlayed.GetCustomAttribute<AsyncStateMachineAttribute>() == null
				? afterCardPlayed
				: AccessTools.AsyncMoveNext(afterCardPlayed);
			MethodInfo[] calls = PatchProcessor.GetOriginalInstructions(damageBody)
				.Select(static instruction => instruction.operand)
				.OfType<MethodInfo>()
				.ToArray();
			// 伤害不能交给独立任务在牌结算后再改血量：单人与联机都在出牌动作里等待结算，弹道只做视觉。
			Expect(
				!calls.Any(static method => method.DeclaringType == typeof(HextechPlayerContextHelper) && method.Name == nameof(HextechPlayerContextHelper.IsNetworkMultiplayerRun)),
				$"{runeType.Name} should not branch its damage path on multiplayer");
			Expect(
				calls.Any(static method => method.Name == "ResolveVolleyDamageInLockstepAsync"),
				$"{runeType.Name} should return its damage task to the card action");
			if (runeType == typeof(TwinFlamesRune))
			{
				Expect(calls.Any(static method => method.Name == "PickRandomHittableEnemy"), "each missile rolls against the current surviving targets");
			}
		}
	}

	[HextechTest]
	private static void PiercingThreadSplitsOneDamageEventBeforeBlock()
	{
		Equal(0, PiercingThreadRune.CalculatePiercingDamage(1m), "one damage should round its piercing half down");
		Equal(2, PiercingThreadRune.CalculatePiercingDamage(5m), "odd piercing damage should round down");
		Equal(5, PiercingThreadRune.CalculatePiercingDamage(10m), "even piercing damage should split evenly");
		Expect(
			FindPatchMethod(typeof(HextechCombatHooks), "DamageBlockPatch", "Prefix") != null,
			"Piercing Thread should alter the blockable amount at the original block-consumption boundary");
	}
}
