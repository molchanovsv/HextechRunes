using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunes;

public sealed class HextechAdventureCrossroads : EventModel
{
	private bool _leaving;
	private bool _continueCycle;

	public override bool IsShared => true;

	public override bool IsAllowed(IRunState runState) => false;

	public override IEnumerable<string> GetAssetPaths(IRunState runState) =>
		ModelDb.Event<DoorsOfLightAndDark>().GetAssetPaths(runState);

	public override LocString InitialDescription
	{
		get
		{
			ModelId? bossId = Owner?.RunState.CurrentMapPointHistoryEntry?.Rooms
				.LastOrDefault(room => room.RoomType == RoomType.Boss)?.ModelId;
			LocString bossName = (bossId == null ? null : ModelDb.GetByIdOrNull<EncounterModel>(bossId)?.Title)
				?? L10NLookup(Id.Entry + ".bossFallback");
			LocString description = base.InitialDescription;
			description.Add("BossName", bossName);
			return description;
		}
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		EventOption architect = new(this, () => Finish(continueCycle: false), InitialOptionKey("ARCHITECT"));
#if STS2_114_OR_NEWER
		if (HextechAdventureTransition.CanContinue(Owner!.RunState))
		{
			return [architect, new(this, () => Finish(continueCycle: true), InitialOptionKey("CONTINUE"))];
		}
#endif
		return [architect];
	}

	private Task Finish(bool continueCycle)
	{
		_continueCycle = continueCycle;
		string option = continueCycle ? "CONTINUE" : "ARCHITECT";
		SetEventFinished(L10NLookup(InitialOptionKey(option) + ".resolution"));
		RunManager manager = RunManager.Instance;
		if (Owner!.RunState.Players.Count > 1 && LocalContext.IsMe(Owner)
			&& manager.DebugOnlyGetState()?.CurrentRoom is EventRoom { CanonicalEvent: HextechAdventureCrossroads } room)
		{
			// 原版共享表决已经同步结果；在本地选项任务结束后各端一起换房。
			Callable.From(() =>
			{
				_ = TaskHelper.RunSafely(Leave(manager, room));
			}).CallDeferred();
		}
		return Task.CompletedTask;
	}

	internal async Task Leave(RunManager manager, EventRoom room)
	{
		if (!IsFinished || _leaving)
		{
			return;
		}

		_leaving = true;
		try
		{
			await manager.EventSynchronizer.AwaitPendingOptionTasks();
			if (!manager.IsCleaningUp && manager.DebugOnlyGetState() is { } state && ReferenceEquals(state.CurrentRoom, room))
			{
#if STS2_114_OR_NEWER
				if (_continueCycle)
				{
					await HextechAdventureTransition.EnterNextCycle(manager, state);
					return;
				}
#endif
				await manager.EnterNextAct();
			}
		}
		finally
		{
			_leaving = false;
		}
	}
}
