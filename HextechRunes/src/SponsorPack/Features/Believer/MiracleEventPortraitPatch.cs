using Godot;
using HarmonyLib;
using HextechRunes;
using MegaCrit.Sts2.Core.Models;

namespace HextechRunesSponsorPack;

// 神迹事件立绘:游戏的 EventModel.CreateInitialPortrait() 按 events/{id.entry}.png 自动找图,
// 对自定义事件会解析到不存在的 res://images/events/miracle_event.png。该方法是 public 非 virtual,
// 因此用 Harmony postfix 仅为 MiracleEvent 复用原版 doors_of_light_and_dark 事件贴图。
[HextechPatch("believer.miracle-portrait", "信徒·神迹事件立绘", Optional = true)]
[HarmonyPatch(typeof(EventModel), nameof(EventModel.CreateInitialPortrait))]
internal static class MiracleEventPortraitPatch
{
	[HarmonyPostfix]
	private static void Postfix(EventModel __instance, ref Texture2D __result)
	{
		if (__instance is not MiracleEvent)
		{
			return;
		}

		Texture2D? doors = GD.Load<Texture2D>(MiracleEvent.PortraitPath);
		if (doors != null)
		{
			__result = doors;
		}
	}
}
