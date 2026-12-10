using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Events;

namespace HextechRunes;

public sealed class HextechAdventureCrossroads : EventModel
{
	private bool _leaving;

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

	protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
	[
		new(this, () => Finish("ARCHITECT"), InitialOptionKey("ARCHITECT")),
		new(this, () => Finish("CONTINUE"), InitialOptionKey("CONTINUE"))
	];

	private Task Finish(string option)
	{
		SetEventFinished(L10NLookup(InitialOptionKey(option) + ".resolution"));
		return Task.CompletedTask;
	}

	internal async Task LeaveForArchitect(RunManager manager, EventRoom room)
	{
		if (!IsFinished || _leaving)
		{
			return;
		}

		_leaving = true;
		try
		{
			await manager.EventSynchronizer.AwaitPendingOptionTasks();
			if (!manager.IsCleaningUp && ReferenceEquals(manager.DebugOnlyGetState()?.CurrentRoom, room))
			{
				// 原型只展示分岔结果，两个选项随后都走原版结局。
				await manager.EnterNextAct();
			}
		}
		finally
		{
			_leaving = false;
		}
	}
}
