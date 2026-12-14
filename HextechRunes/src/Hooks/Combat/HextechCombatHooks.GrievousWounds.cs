using System.Reflection;
using System.Reflection.Emit;

namespace HextechRunes;

internal static partial class HextechCombatHooks
{
	[HarmonyPatch]
	[HextechPatch("combat.grievous-wounds.block-clear", "重伤保留格挡", Rune = typeof(GrievousWoundsRune))]
	private static class KeepWoundsBlockPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase TargetMethod() =>
			AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(Creature), "ClearBlock"));

		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo setter = AccessTools.PropertySetter(typeof(Creature), nameof(Creature.Block));
			List<CodeInstruction> code = instructions.ToList();
			int index = code.IndexOf(code.Single(instruction => instruction.Calls(setter)));
			if (index == 0 || code[index - 1].opcode != OpCodes.Ldc_I4_0)
			{
				throw new InvalidOperationException("The vanilla block-clear assignment changed.");
			}

			// 只替换原版决定清空时写入的 0。原版阻止清空的能力仍然按原顺序执行。
			code[index - 1].opcode = OpCodes.Dup;
			code.Insert(index, new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(KeepWoundsBlockPatch), nameof(BlockAfterClear))));
			return code;
		}

		private static int BlockAfterClear(Creature target) =>
			target.Side == CombatSide.Enemy ? target.GetPower<GrievousWoundsPower>()?.BlockPreservedAfterClear ?? 0 : 0;
	}
}
