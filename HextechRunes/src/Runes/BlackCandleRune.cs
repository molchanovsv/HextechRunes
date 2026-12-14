using System.Reflection.Emit;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;

namespace HextechRunes;

public sealed class BlackCandleRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;

	public override async Task AfterObtained()
	{
		List<CardModel> curses = Owner.Deck.Cards
			.Where(static card => card.Type == CardType.Curse)
			.ToList();
		if (curses.Count == 0)
		{
			return;
		}

		Flash();
		foreach (CardModel curse in curses)
		{
			await CardPileCmd.RemoveFromDeck(curse, showPreview: false);
		}
	}

	public override bool ShouldAddToDeck(CardModel card)
	{
		return card.Owner != Owner || card.Type != CardType.Curse;
	}

	public override Task AfterAddToDeckPrevented(CardModel card)
	{
		if (card.Owner == Owner && card.Type == CardType.Curse)
		{
			Flash();
		}

		return Task.CompletedTask;
	}

	internal static RelicModel[] GetTrashHeapRelicPool(RelicModel[] relics, Player? owner)
	{
		return owner?.GetRelic<BlackCandleRune>() != null
			? relics.Where(static relic => relic is not DarkstonePeriapt).ToArray()
			: relics;
	}

	[HarmonyPatch]
	[HextechPatch("rune.black-candle.trash-heap", "黑蜡烛", Rune = typeof(BlackCandleRune))]
	private static class TrashHeapRelicPoolPatch
	{
		[HarmonyTargetMethod]
		private static MethodBase TargetMethod() =>
			AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(TrashHeap), "DiveIn"));

		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
		{
			MethodInfo getRelics = AccessTools.PropertyGetter(typeof(TrashHeap), "Relics");
			FieldInfo eventInstance = AccessTools.GetDeclaredFields(__originalMethod.DeclaringType)
				.Single(field => field.FieldType == typeof(TrashHeap));
			List<CodeInstruction> code = instructions.ToList();
			int poolCall = code.IndexOf(code.Single(instruction => instruction.Calls(getRelics)));

			// Filter the pool before the vanilla roll, using the player who owns this event.
			code.InsertRange(poolCall + 1,
			[
				new(OpCodes.Ldarg_0),
				new(OpCodes.Ldfld, eventInstance),
				new(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(EventModel), nameof(EventModel.Owner))),
				new(OpCodes.Call, AccessTools.DeclaredMethod(typeof(BlackCandleRune), nameof(GetTrashHeapRelicPool)))
			]);
			return code;
		}
	}
}
