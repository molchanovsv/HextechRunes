namespace HextechRunes;

// 这些白银符文明确只给一回合的加成。保留原版临时属性的应用和叠加，只给自己到期的减法建立作用域。
public abstract class HextechSilverTemporaryStrengthPower : TemporaryStrengthPower
{
	protected override bool IsVisibleInternal => false;

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner))
		{
			return Task.CompletedTask;
		}

		Flash();
		return HextechSilverTemporaryStatExpiry.RemoveAndExpire<StrengthPower>(this, choiceContext);
	}
}

public abstract class HextechSilverTemporaryDexterityPower : TemporaryDexterityPower
{
	protected override bool IsVisibleInternal => false;

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner))
		{
			return Task.CompletedTask;
		}

		Flash();
		return HextechSilverTemporaryStatExpiry.RemoveAndExpire<DexterityPower>(this, choiceContext);
	}
}

public sealed class HextechCrossTrainingTemporaryStrengthPower : HextechSilverTemporaryStrengthPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<CrossTrainingRune>();
}

public sealed class HextechCrossTrainingTemporaryDexterityPower : HextechSilverTemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<CrossTrainingRune>();
}

public sealed class HextechPowerShieldTemporaryDexterityPower : HextechSilverTemporaryDexterityPower
{
	public override AbstractModel OriginModel => ModelDb.Relic<PowerShieldRune>();
}

internal static class HextechSilverTemporaryStatExpiry
{
	private sealed record Expiry(PowerModel Source, Creature Target, Type StatType);
	private static readonly AsyncLocal<Expiry?> Current = new();

	internal static async Task RemoveAndExpire<TStat>(PowerModel source, PlayerChoiceContext choiceContext)
		where TStat : PowerModel
	{
		Creature target = source.Owner;
		int amount = source.Amount;
		await PowerCmd.Remove(source);
		await ApplyExpiry<TStat>(source, target,
			() => PowerCmd.Apply<TStat>(choiceContext, target, -amount, target, null));
	}

	internal static async Task ApplyExpiry<TStat>(PowerModel source, Creature target, Func<Task> apply)
		where TStat : PowerModel
	{
		Expiry? previous = Current.Value;
		Current.Value = new Expiry(source, target, typeof(TStat));
		try
		{
			await apply();
		}
		finally
		{
			Current.Value = previous;
		}
	}

	internal static bool Matches(PowerModel stat, Creature target, decimal amount, Creature? applier) =>
		amount < 0m
		&& applier == target
		&& Current.Value is { } expiry
		&& expiry.Target == target
		&& expiry.Source.Owner == target
		&& stat.GetType() == expiry.StatType
		&& (expiry.Source, stat) is (HextechSilverTemporaryStrengthPower, StrengthPower)
			or (HextechSilverTemporaryDexterityPower, DexterityPower);
}
