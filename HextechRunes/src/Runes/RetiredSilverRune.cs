namespace HextechRunes;

// 退役符文保留原模型 ID 和旧存档字段。玩家池和图鉴由注册表排除，敌方图标仍可共用。
public abstract class RetiredSilverRune : HextechRelicBase
{
	public sealed override bool IsAvailableForPlayer(Player player) => false;
}
