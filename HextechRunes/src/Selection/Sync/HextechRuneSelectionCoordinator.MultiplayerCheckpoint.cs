using MegaCrit.Sts2.Core.Saves;
using static HextechRunes.HextechSelectionHelpers;

namespace HextechRunes;

internal static partial class HextechRuneSelectionCoordinator
{
	private static async Task SynchronizeRuneSelectionCheckpoint(
		RunState runState,
		PlayerChoiceSynchronizer synchronizer,
		int actIndex,
		int choiceOrdinal,
		CancellationToken cancellationToken)
	{
		RunManager runManager = RunManager.Instance;
		string context = $"rune-checkpoint act={actIndex} ordinal={choiceOrdinal}";
		Player authority = GetActRollAuthorityPlayer(runManager, runState)
			?? throw CreateProtocolFailure(context, "No checkpoint authority is available.");
		EnsureRuneCheckpointActive(runState, context, cancellationToken);
		uint choiceId = synchronizer.ReserveChoiceId(authority);

		// 只有房主写 current_run_mp.save；客户端在房主确认写入前不得发放符文。
		if (runManager.NetService.Type == NetGameType.Host)
		{
			await PersistRuneSelectionCheckpoint(runState, actIndex, choiceOrdinal, cancellationToken);
			EnsureRuneCheckpointActive(runState, context, cancellationToken);
			SyncLocalHextechChoice(
				synchronizer,
				authority,
				choiceId,
				HextechChoiceCodec.CreateActSelectionCheckpointSaved(actIndex, choiceOrdinal),
				context);
			return;
		}

		await WaitForRemoteHextechChoice(
			synchronizer,
			runState,
			authority,
			choiceId,
			result => HextechChoiceCodec.TryDecodeActSelectionCheckpointSaved(result, actIndex, choiceOrdinal),
			context,
			cancellationToken: cancellationToken);
		EnsureRuneCheckpointActive(runState, context, cancellationToken);
	}

	private static async Task PersistRuneSelectionCheckpoint(
		RunState runState,
		int actIndex,
		int choiceOrdinal,
		CancellationToken cancellationToken)
	{
		string context = $"rune-checkpoint act={actIndex} ordinal={choiceOrdinal}";
		SaveManager saveManager = SaveManager.Instance;
		try
		{
			EnsureRuneCheckpointActive(runState, context, cancellationToken);
			// SaveRun 会先等待 CurrentRunSaveTask；先等原版清空它，才能取得本次请求自己的写入 Task。
			while (saveManager.CurrentRunSaveTask is Task previousWrite)
			{
				await WaitForPreviousRunWrite(previousWrite, cancellationToken);
				if (ReferenceEquals(saveManager.CurrentRunSaveTask, previousWrite))
				{
					await WaitForProcessFrameOrDelayAsync(cancellationToken);
				}
				EnsureRuneCheckpointActive(runState, context, cancellationToken);
			}

			// 0.114 SaveManager.SaveRun 捕获写入异常；内层 CurrentRunSaveTask（RunSaveManager.SaveRun）保留失败。
			// 若写入在 SaveRun 返回前结束，只有本次请求同步触发的 Saved 事件能证明它没有跳过或失败。
			bool savedDuringRequest = false;
			void OnSaved() => savedDuringRequest = true;
			Task saveRequest;
			Task? writeTask;
			saveManager.Saved += OnSaved;
			try
			{
				saveRequest = saveManager.SaveRun(SelectPreFinishedRoomForSave(runState.CurrentRoom), saveProgress: false);
				writeTask = saveManager.CurrentRunSaveTask;
			}
			finally
			{
				saveManager.Saved -= OnSaved;
			}

			await RequireCheckpointWriteSuccess(saveRequest, writeTask, savedDuringRequest);
			HextechLog.Info("Mayhem", $"RuneChoice checkpoint saved: act={actIndex} ordinal={choiceOrdinal}");
		}
		catch (OperationCanceledException) when (!IsCurrentRunInProgress(runState) || !HextechPlayerContextHelper.IsMultiplayerConnected())
		{
			throw;
		}
		catch (HextechChoiceProtocolException)
		{
			throw;
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException($"RuneChoice checkpoint save failed before relic obtain: act={actIndex} ordinal={choiceOrdinal}", ex);
		}
	}

	internal static async Task WaitForPreviousRunWrite(Task previousWrite, CancellationToken cancellationToken)
	{
		try
		{
			await previousWrite.WaitAsync(cancellationToken);
		}
		catch (Exception) when (previousWrite.IsCompleted && !previousWrite.IsCompletedSuccessfully && !cancellationToken.IsCancellationRequested)
		{
			// 原版处理这笔旧写入的失败；本次检查点只等原版释放保存槽。
		}
		cancellationToken.ThrowIfCancellationRequested();
	}

	internal static async Task RequireCheckpointWriteSuccess(Task saveRequest, Task? writeTask, bool savedDuringRequest)
	{
		await saveRequest;
		if (writeTask != null)
		{
			await writeTask;
		}
		else if (!savedDuringRequest)
		{
			throw new InvalidOperationException("SaveRun returned without confirming a checkpoint write.");
		}
	}

	private static void EnsureRuneCheckpointActive(RunState runState, string context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (!IsCurrentRunInProgress(runState) || !HextechPlayerContextHelper.IsMultiplayerConnected())
		{
			throw new OperationCanceledException($"Multiplayer transaction became inactive: {context}");
		}
		RequireConnectedChoiceParticipants(runState, context);
	}
}
