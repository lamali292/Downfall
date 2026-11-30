using Automaton.AutomatonCode.Cards.Status;
using Automaton.AutomatonCode.Core;
using BaseLib.Utils;
using Downfall.DownfallCode.Artists;
using Downfall.DownfallCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Automaton.AutomatonCode.Cards.Uncommon;

[Pool(typeof(AutomatonCardPool))]
public class BugBarrage : AutomatonCardModel
{
    public BugBarrage() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
        WithDamage(5, 2);
        WithTip<Error>();
        WithCards(2);
        WithCalculatedHitCountVar("Hits", 0, Calc);
    }

    // Like the base game's Flak Cannon / Fiend Fire, the preview counts the Statuses the attack will hit for from the
    // current state: the Statuses already in hand plus the Errors that will fit (a full hand sends the rest to the
    // discard pile). The played card itself is not in hand while it resolves.
    private static decimal Calc(CardModel card, Creature? _)
    {
        if (card.CombatState == null) return 0;
        var others = card.Owner.Hand.Where(c => c != card).ToList();
        var errors = Math.Min(card.DynamicVars.Cards.IntValue, Math.Max(0, CardPile.MaxCardsInHand - others.Count));
        return others.Count(c => c.Type == CardType.Status) + errors;
    }

    protected override Artist Artist => Artist.Get<Opal>();

    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        await DownfallCardCmd.GiveCards<Error>(Owner, PileType.Hand, DynamicVars.Cards.IntValue);
        var statuses = Owner.Hand.Where(c => c.Type == CardType.Status).ToList();
        var count = statuses.Count;
        await CardCmd.DiscardAndDraw(ctx, statuses, count);
        await CommonActions.CardAttack(this, cardPlay, count).Execute(ctx);
    }
}