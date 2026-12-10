#if STS2_114_OR_NEWER
using MegaCrit.Sts2.Core.Multiplayer.Replay;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

internal static class HextechAdventureReplayHooks
{
	// 只扩展本地战斗回放的末尾，原版存档与联机报文的幕号编码照旧。
	private const uint ActIndexTrailerTag = 0x31525848; // HXR1
	private const int ActIndexTrailerBits = 64;
	private const int ActSlots = HextechAdventureScaling.SerializedActSlots;

	[HarmonyPatch(typeof(CombatReplay), nameof(CombatReplay.Serialize))]
	[HextechPatch("adventures.replay.write-act", "冒险循环回放")]
	private static class WriteActIndex
	{
		[HarmonyPostfix]
		private static void Postfix(CombatReplay __instance, PacketWriter writer)
		{
			SerializableRun run = __instance.serializableRun;
			int actIndex = run.CurrentActIndex;
			if (actIndex >= ActSlots && actIndex < run.Acts.Count && IsHextechSoloRun(run))
			{
				writer.WriteUInt(ActIndexTrailerTag);
				writer.WriteInt(actIndex);
			}
		}
	}

	[HarmonyPatch(typeof(CombatReplay), nameof(CombatReplay.Deserialize))]
	[HextechPatch("adventures.replay.read-act", "冒险循环回放")]
	private static class ReadActIndex
	{
		[HarmonyPostfix]
		private static void Postfix(CombatReplay __instance, PacketReader reader)
		{
			SerializableRun run = __instance.serializableRun;
			int remainingBits = reader.Buffer.Length * 8 - reader.BitPosition;
			if (remainingBits < ActIndexTrailerBits || remainingBits >= ActIndexTrailerBits + 8
				|| run.Acts.Count <= ActSlots || !IsHextechSoloRun(run)
				|| reader.ReadUInt() != ActIndexTrailerTag)
			{
				return;
			}

			int actIndex = reader.ReadInt();
			if (actIndex >= ActSlots && actIndex < run.Acts.Count && actIndex % ActSlots == run.CurrentActIndex)
			{
				run.CurrentActIndex = actIndex;
			}
		}
	}

	private static bool IsHextechSoloRun(SerializableRun run) => run.Players.Count == 1
		&& run.Modifiers.Any(modifier => modifier.Id == ModelDb.GetId<HextechMayhemModifier>());
}
#endif
