using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;

namespace HextechRunes;

public sealed class AwakenSoulRune : HextechRelicBase
{
	public override bool HasUponPickupEffect => true;
	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
		OmniDragonSoulRune.DragonSoulCards.Select(static model => HoverTipFactory.FromCard(model()));

	public override async Task AfterObtained()
	{
		CardModel[] options = OmniDragonSoulRune.DragonSoulCards.Select(model => Owner.RunState.CreateCard(model(), Owner)).ToArray();
		CardSelectorPrefs prefs = new(new LocString("cards", "awakenSoulRune.selectionScreenPrompt"), 1)
		{
			Cancelable = false
		};
		CardModel? choice = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), options, Owner, prefs)).FirstOrDefault();
		if (choice != null)
		{
			Flash();
			await CardPileCmd.Add(choice, PileType.Deck);
		}
	}
}
