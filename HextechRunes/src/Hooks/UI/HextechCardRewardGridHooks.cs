using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace HextechRunes;

internal static class HextechCardRewardGridHooks
{
	private const string RewardGridKey = "hextech_native_reward_grid";

	internal static bool UsesGrid(int optionCount) => optionCount >= 5;

	internal static bool IsRewardGrid(NSimpleCardSelectScreen grid) => grid.HasMeta(RewardGridKey);

	[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.RefreshOptions))]
	[HextechPatch("ui.card-reward-grid.row", "多选项卡牌奖励使用原版卡牌网格")]
	private static class RefreshOptionsPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref IReadOnlyList<CardCreationResult> __0, out IReadOnlyList<CardCreationResult>? __state)
		{
			__state = UsesGrid(__0.Count) ? __0 : null;
			if (__state != null)
			{
				__0 = [];
			}
		}

		[HarmonyPostfix]
		private static void Postfix(IReadOnlyList<CardCreationResult>? __state, ref IReadOnlyList<CardCreationResult> ____options,
			ref Tween? ____cardTween)
		{
			if (__state != null)
			{
				____options = __state;
				____cardTween?.Kill();
				____cardTween = null;
			}
		}
	}

	[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.DefaultFocusedControl), MethodType.Getter)]
	[HextechPatch("ui.card-reward-grid.focus", "卡牌网格底层奖励的焦点")]
	private static class DefaultFocusPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(NCardRewardSelectionScreen __instance, IReadOnlyList<CardCreationResult> ____options,
			Control ____rewardAlternativesContainer, ref Control __result)
		{
			if (!UsesGrid(____options.Count))
			{
				return true;
			}
			__result = ____rewardAlternativesContainer.GetChildren().OfType<NCardRewardAlternativeButton>()
				.FirstOrDefault(static button => !button.IsQueuedForDeletion()) ?? (Control)__instance;
			return false;
		}
	}

	[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.GetCardHolder))]
	[HextechPatch("ui.card-reward-grid.holder", "卡牌网格自行关闭并清理卡牌")]
	private static class RewardHolderPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(Priority.Low)]
		private static bool Prefix(IReadOnlyList<CardCreationResult> ____options, ref NCardHolder? __result)
		{
			if (!UsesGrid(____options.Count))
			{
				return true;
			}
			// CardReward already supports a missing fly-animation holder.
			__result = null;
			return false;
		}
	}

	[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.OptionSelected))]
	[HextechPatch("ui.card-reward-grid.choose", "原版卡牌网格选择奖励")]
	private static class OptionSelectedPatch
	{
		[HarmonyPostfix]
		private static void Postfix(NCardRewardSelectionScreen __instance, IReadOnlyList<CardCreationResult> ____options,
			IReadOnlyList<CardRewardAlternative> ____extraOptions, TaskCompletionSource<int?> ____completionSource, ref Task<int?> __result)
		{
			if (UsesGrid(____options.Count))
			{
				__result = ChooseFromGrid(__instance, ____options, ____extraOptions, ____completionSource, __result);
			}
		}
	}

	private static async Task<int?> ChooseFromGrid(NCardRewardSelectionScreen rewardScreen, IReadOnlyList<CardCreationResult> options,
		IReadOnlyList<CardRewardAlternative> alternatives, TaskCompletionSource<int?> rewardCompletion, Task<int?> rewardChoice)
	{
		NOverlayStack stack = NOverlayStack.Instance!;
		CardSelectorPrefs prefs = new(new LocString("gameplay_ui", "CHOOSE_CARD_HEADER"), 1);
		NSimpleCardSelectScreen grid = NSimpleCardSelectScreen.Create(options, prefs);
		grid.SetMeta(RewardGridKey, true);
		Task<IEnumerable<CardModel>> gridChoice = grid.CardsSelected();
		NRelicInventory? hiddenInventory = HideOverlappingRelicInventory(rewardScreen);

		try
		{
			AttachRewardAlternatives(grid, alternatives, rewardCompletion, options.Count);
			stack.Push(grid);
			if (alternatives.Count > 0)
			{
				NCardGrid cardGrid = grid.GetNode<NCardGrid>("%CardGrid");
				cardGrid.SetAnchorAndOffset(Side.Bottom, 1f, -185f);
				cardGrid.ClipContents = true;
			}

			if (await Task.WhenAny(gridChoice, rewardChoice) == rewardChoice)
			{
				return await rewardChoice;
			}

			CardModel? card = (await gridChoice).FirstOrDefault();
			// Let the native grid remove itself before the reward resumes (e.g. another pick).
			await rewardScreen.ToSignal(rewardScreen.GetTree(), SceneTree.SignalName.ProcessFrame);
			int index = options.FirstIndex(result => result.Card == card);
			rewardCompletion.TrySetResult(index >= 0 ? index : null);
			return await rewardChoice;
		}
		finally
		{
			if (!gridChoice.IsCompleted && stack.Peek() == grid)
			{
				stack.Remove(grid);
			}
			if (GodotObject.IsInstanceValid(hiddenInventory))
			{
				hiddenInventory!.Show();
			}
		}
	}

	private static void AttachRewardAlternatives(NSimpleCardSelectScreen grid, IReadOnlyList<CardRewardAlternative> alternatives,
		TaskCompletionSource<int?> completion, int optionCount)
	{
		if (alternatives.Count == 0)
		{
			return;
		}

		HBoxContainer buttons = new() { Name = "CardRewardAlternatives", Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore };
		buttons.AddThemeConstantOverride("separation", 16);
		grid.AddChild(buttons);
		buttons.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
		buttons.OffsetLeft = -380f;
		buttons.OffsetRight = 380f;
		buttons.OffsetTop = -180f;
		buttons.OffsetBottom = -105f;
		for (int index = 0; index < alternatives.Count; index++)
		{
			int choice = optionCount + index;
			CardRewardAlternative alternative = alternatives[index];
			NCardRewardAlternativeButton button = NCardRewardAlternativeButton.Create(alternative.Title.GetFormattedText(), alternative.Hotkeys);
			button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => completion.TrySetResult(choice)));
			buttons.AddChild(button);
		}
	}

	private static NRelicInventory? HideOverlappingRelicInventory(Control screen)
	{
		NRelicInventory? inventory = NRun.Instance?.GlobalUi.RelicInventory;
		if (inventory is { Visible: true } && inventory.RelicNodes.LastOrDefault() is { } last
			&& last.GetGlobalRect().End.Y > screen.GetViewportRect().Size.Y * 0.15f)
		{
			inventory.Hide();
			return inventory;
		}
		return null;
	}
}
