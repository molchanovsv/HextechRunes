namespace HextechRunesSponsorPack;

internal static class SponsorContentBootstrap
{
	private const string HarmonyId = "Natsuki.HextechRunesSponsorPack";
	private const string LogTag = "Init";

	internal static void Register()
	{
		int failures = SponsorCatalog.RegisterAll();
		if (failures > 0)
		{
			SponsorLog.Warn(LogTag, $"{failures} content registrations failed or were skipped; remaining content stays registered.");
		}
	}

	internal static void ApplyPatches()
	{
		Harmony harmony = new(HarmonyId);
		SponsorPatcher.ApplyAll(harmony, typeof(SponsorContentBootstrap).Assembly);
		SponsorPatcher.LogSummary();
		if (SponsorPatcher.RequiredFailureCount == 0)
		{
			Log.Info(SponsorLog.Format(LogTag, "Registered bundled sponsor content and applied its required patches."));
		}
		else
		{
			SponsorLog.Error(LogTag, "Bundled sponsor content is registered, but required patches did not all apply.");
		}
	}
}
