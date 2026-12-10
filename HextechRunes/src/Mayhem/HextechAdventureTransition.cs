#if STS2_114_OR_NEWER
using System.Globalization;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Saves;

namespace HextechRunes;

internal static class HextechAdventureTransition
{
	private static readonly Action<RunState, IReadOnlyList<ActModel>> SetActs =
		AccessTools.PropertySetter(typeof(RunState), nameof(RunState.Acts))
			.CreateDelegate<Action<RunState, IReadOnlyList<ActModel>>>();

	internal static bool CanContinue(IRunState state) =>
		state is RunState run && HextechAdventureScaling.CanAddCycle(
			run.Acts.Count, state.Players.Count > 1 || HextechPlayerContextHelper.IsNetworkMultiplayerRun());

	internal static async Task EnterNextCycle(RunManager manager, RunState state)
	{
		int nextActIndex = state.CurrentActIndex + 1;
		if (nextActIndex == state.Acts.Count)
		{
			if (!CanContinue(state))
			{
				throw new InvalidOperationException("The next Adventure cycle does not fit in the multiplayer act index.");
			}

			AppendCycle(state);
			manager.WinTime = 0;
		}

		bool savedNewAct = false;
		bool AtNewMap() => !manager.IsCleaningUp
			&& ReferenceEquals(manager.DebugOnlyGetState(), state)
			&& state.CurrentActIndex == nextActIndex
			&& state.CurrentRoom is MapRoom
			&& state.VisitedMapCoords.Count == 0;
		void OnSaved() => savedNewAct |= AtNewMap();

		SaveManager saveManager = SaveManager.Instance;
		saveManager.Saved += OnSaved;
		try
		{
			await manager.EnterNextAct();
		}
		finally
		{
			saveManager.Saved -= OnSaved;
		}

		// 常规海克斯选择已负责存档；只有跳过选择时补存新地图。
		if (manager.ShouldSave && !HextechPlayerContextHelper.IsClientRun() && AtNewMap() && !savedNewAct)
		{
			await saveManager.SaveRun(null, saveProgress: false);
		}
	}

	private static void AppendCycle(RunState state)
	{
		const int length = HextechAdventureScaling.ActsPerCycle;
		List<ActModel> acts = new(state.Acts.Count + length);
		acts.AddRange(state.Acts);
		bool doubleBoss = acts[length - 1].SecondBossEncounter != null;
		AncientEventModel[] ancients = ModelDb.AllAncients
			.Where(static ancient => ancient is not Neow)
			.OrderBy(static ancient => ancient.Id.Entry, StringComparer.Ordinal)
			.ToArray();
		List<AncientEventModel> remainingAncients = new(ancients);
		foreach (ActModel previous in state.Acts)
		{
			if (previous.GetRoomsDebug().HasAncient)
			{
				ModelId previousId = previous.Ancient.Id;
				remainingAncients.RemoveAll(ancient => ancient.Id == previousId);
				RefillAncients();
			}
		}

		for (int slot = 0; slot < length; slot++)
		{
			ActModel act = SelectBiome(state, acts, slot).ToMutable();
			string actKey = acts.Count.ToString(CultureInfo.InvariantCulture);
			Rng rng = new(state.Rng.Seed, "hextech-adventures-rooms-" + actKey);
			act.GenerateRooms(rng, state.UnlockState, state.Players.Count > 1);
			Rng ancientRng = new(state.Rng.Seed, "hextech-adventures-ancient-" + actKey);
			int ancientIndex = ancientRng.NextInt(remainingAncients.Count);
			act.GetRoomsDebug().Ancient = remainingAncients[ancientIndex];
			remainingAncients.RemoveAt(ancientIndex);
			RefillAncients();
			Rng bossRng = new(state.Rng.Seed, "hextech-adventures-bosses-" + actKey);
			SelectBosses(acts, act, bossRng, doubleBoss && slot == length - 1);
			acts.Add(act);
		}

		SetActs(state, acts);

		void RefillAncients()
		{
			if (remainingAncients.Count == 0)
			{
				remainingAncients.AddRange(ancients);
			}
		}
	}

	private static ActModel SelectBiome(RunState state, List<ActModel> acts, int slot) =>
		ModelDb.ActsByIndex[slot]
			.Where(candidate => candidate.IsUnlocked(state.UnlockState))
			.OrderBy(candidate => acts.FindLastIndex(previous => previous.Id == candidate.Id))
			.ThenBy(static candidate => candidate.Id.Entry, StringComparer.Ordinal)
			.FirstOrDefault() ?? state.Acts[slot].CanonicalInstance;

	private static void SelectBosses(List<ActModel> acts, ActModel act, Rng rng, bool doubleBoss)
	{
		Dictionary<ModelId, int> lastEncounter = new();
		for (int i = 0; i < acts.Count; i++)
		{
			ActModel previous = acts[i];
			if (previous.Id != act.Id)
			{
				continue;
			}

			lastEncounter[previous.BossEncounter.Id] = i * 2;
			if (previous.SecondBossEncounter is { } second)
			{
				lastEncounter[second.Id] = i * 2 + 1;
			}
		}

		EncounterModel[] bosses = act.AllBossEncounters.OrderBy(static boss => boss.Id.Entry, StringComparer.Ordinal).ToArray();
		RoomSet rooms = act.GetRoomsDebug();
		rooms.Boss = Pick(bosses);
		if (doubleBoss)
		{
			act.SetSecondBossEncounter(Pick(bosses.Where(boss => boss.Id != rooms.Boss.Id).ToArray()));
		}

		EncounterModel Pick(EncounterModel[] candidates)
		{
			int LastSeen(EncounterModel boss) => lastEncounter.GetValueOrDefault(boss.Id, -1);
			int oldest = candidates.Min(LastSeen);
			return rng.NextItem(candidates.Where(boss => LastSeen(boss) == oldest))!;
		}
	}
}
#endif
