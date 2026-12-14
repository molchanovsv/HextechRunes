namespace HextechRunes;

public sealed class GrievousWoundsPower : HextechPowerBase
{
	private int _convertedBlock;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Single;

	internal int BlockPreservedAfterClear => Math.Min(Owner.Block, _convertedBlock);

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		Owner.BlockChanged += OnBlockChanged;
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		oldOwner.BlockChanged -= OnBlockChanged;
		_convertedBlock = 0;
		return Task.CompletedTask;
	}

	internal async Task ConvertHealing(decimal amount)
	{
		Creature owner = Owner;
		int before = owner.Block;
		decimal granted = await CreatureCmd.GainBlock(owner, amount, ValueProp.Unpowered, null);
		if (owner.GetPower<GrievousWoundsPower>() == this)
		{
			RememberConvertedBlock(before, granted);
		}
	}

	internal void RememberConvertedBlock(int before, decimal granted)
	{
		// 只记录本次实际保留的格挡,不记录其它格挡钩子额外提供的值。
		int converted = (int)Math.Min(Math.Max(0, Owner.Block - before), granted);
		_convertedBlock = Math.Min(Owner.Block, _convertedBlock + converted);
	}

	private void OnBlockChanged(int oldBlock, int newBlock) => _convertedBlock = Math.Min(_convertedBlock, newBlock);
}
