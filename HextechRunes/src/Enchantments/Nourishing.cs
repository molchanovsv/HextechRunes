using MegaCrit.Sts2.Core.Entities.Enchantments;

namespace HextechRunes;

public sealed class Nourishing : EnchantmentModel
{
	public override bool ShowAmount => true;
	public override bool HasExtraCardText => true;

	protected override void DeepCloneFields()
	{
		base.DeepCloneFields();
		Status = EnchantmentStatus.Normal;
	}

	public override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
	{
		if (Status != EnchantmentStatus.Normal)
		{
			return Task.CompletedTask;
		}

		Status = EnchantmentStatus.Disabled;
		return CreatureCmd.Heal(Card.Owner.Creature, Amount);
	}
}
