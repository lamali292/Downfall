using Automaton.AutomatonCode.Core;
using BaseLib.Utils;
using Downfall.DownfallCode.Artists;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Automaton.AutomatonCode.Cards.Common;

[Pool(typeof(AutomatonCardPool))]
public class CleanUp : AutomatonCardModel
{
    public CleanUp() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithDamage(5, 2);
        WithTip(CardKeyword.Exhaust);
        WithCards(1);
        WithCalculatedHitCountVar("Hits", 1, Calc);
    }

    // The card exhausted is only chosen on play, so the preview assumes the best case: a Status/Curse in hand
    // that could be picked for the second hit.
    private static decimal Calc(CardModel card, Creature? _)
    {
        return card.Owner.Hand.Any(c => c != card && IsJunk(c)) ? 1 : 0;
    }

    private static bool IsJunk(CardModel card)
    {
        return card is { Type: CardType.Curse or CardType.Status };
    }

    protected override Artist Artist => Artist.Get<Opal>();


    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1);
        var card = (await CardSelectCmd.FromHand(ctx, Owner, prefs,
            null, this)).FirstOrDefault();
        var hitCount = 1;
        if (card != null)
        {
            await CardCmd.Exhaust(ctx, card);
            hitCount = IsJunk(card) ? 2 : 1;
        }

        await CommonActions.CardAttack(this, cardPlay, hitCount).Execute(ctx);
    }
}