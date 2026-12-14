namespace HextechRunes.Loader;

// 加载器身份与发行包、变体清单保持一致。
public static partial class LoaderBootstrap
{
	internal const string ModId = "HextechRunes";
	internal const string VariantManifestName = "hextech-runes-variants.manifest";
	internal const string CompatTargetMetadataKey = "HextechCompatibilityTarget";

	// 加载失败弹窗用的模组名,与 assets/localization/*/main_menu_ui.json 的 HEXTECH_MOD_NAME 一致。
	internal static readonly Dictionary<string, string> ModDisplayNames = new(StringComparer.Ordinal)
	{
		["zhs"] = "海克斯大乱斗",
		["eng"] = "ARAM: Mayhem",
		["jpn"] = "ランダムミッド：メイヘム",
		["kor"] = "무작위 총력전: 아수라장",
		["spa"] = "ARAM: Caos",
		["esp"] = "ARAM: Caos",
		["ptb"] = "ARAM: Desordem",
		["rus"] = "ARAM: Mayhem",
		["tha"] = "ARAM: Mayhem",
		["fra"] = "ARAM: Mayhem",
		["ara"] = "ARAM: Mayhem",
	};
}
