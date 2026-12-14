using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace HextechRunes.Tests;

internal static partial class Program
{
	[HextechTest]
	private static void GrievousWoundsRemovesOneThirdOfTheRemainingBlock()
	{
		Equal(0m, GrievousWoundsRune.BlockToRemove(0, 33m), "there is nothing to remove without Block");
		Equal(33m, GrievousWoundsRune.BlockToRemove(100, 33m), "uses the remaining Block at the listed rate");
		var (_, holder, _) = CreatePrismaticEnemyFixture();
		Creature enemy = CreatePrismaticTestCreature(CombatSide.Enemy, (CombatState)holder.Creature.CombatState!);
		enemy.GainBlockInternal(10m);
		enemy.LoseBlockInternal(GrievousWoundsRune.BlockToRemove(enemy.Block, 33m));
		Equal(6, enemy.Block, "vanilla rounds the remaining Block down");
		enemy.LoseBlockInternal(5m);
		enemy.LoseBlockInternal(GrievousWoundsRune.BlockToRemove(enemy.Block, 33m));
		Equal(0, enemy.Block, "a fractional loss breaks the last point of Block");
	}

	[HextechTest]
	private static void GrievousWoundsPreservesOnlyUnspentHealingBlock()
	{
		var (_, owner, _) = CreatePrismaticEnemyFixture();
		Creature foe = CreatePrismaticTestCreature(CombatSide.Enemy, (CombatState)owner.Creature.CombatState!);
		var wounds = UpgradeTestPower<GrievousWoundsPower>(foe, 1);
		wounds.AfterApplied(owner.Creature, null).GetAwaiter().GetResult();

		foe.GainBlockInternal(8m);
		Equal(0, wounds.BlockPreservedAfterClear, "ordinary Block still expires");
		foe.GainBlockInternal(12m);
		wounds.RememberConvertedBlock(before: 8, granted: 10m);
		Equal(10, wounds.BlockPreservedAfterClear, "extra Block from a different source does not become persistent");
		foe.LoseBlockInternal(14m);
		Equal(6, wounds.BlockPreservedAfterClear, "only the unspent portion survives a hit");
		foe.GainBlockInternal(9m);
		Equal(6, wounds.BlockPreservedAfterClear, "new ordinary Block does not restore lost protected Block");
		wounds.AfterRemoved(foe).GetAwaiter().GetResult();
		Equal(0, wounds.BlockPreservedAfterClear, "removing the power releases its remembered Block");
	}

	[HextechTest]
	private static void GrievousWoundsChangesTheNativeClearAssignmentAndKeepsPreventerHooks()
	{
		Type patch = AccessTools.Inner(typeof(HextechCombatHooks), "KeepWoundsBlockPatch");
		MethodBase target = (MethodBase)AccessTools.DeclaredMethod(patch, "TargetMethod").Invoke(null, null)!;
		var original = PatchProcessor.GetOriginalInstructions(target);
		MethodInfo setter = AccessTools.PropertySetter(typeof(Creature), nameof(Creature.Block));
		MethodInfo preserved = AccessTools.DeclaredMethod(patch, "BlockAfterClear");
		var instructions = (IEnumerable<CodeInstruction>)AccessTools.DeclaredMethod(patch, "Transpiler").Invoke(null, [original])!;
		CodeInstruction[] code = instructions.ToArray();
		int assignment = Array.FindIndex(code, instruction => instruction.Calls(setter));
		Expect(assignment >= 2 && code[assignment - 2].opcode == OpCodes.Dup && code[assignment - 1].Calls(preserved),
			"the vanilla cleared value comes from the actual wound power without clearing then adding again");
		foreach (string name in new[] { "ShouldClearBlock", "AfterPreventingBlockClear" })
		{
			Expect(code.Any(instruction => instruction.operand is MethodInfo method && method.Name == name),
				$"preserves the native {name} call");
		}
	}
}
