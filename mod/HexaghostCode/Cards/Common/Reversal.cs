using BaseLib.Utils;
using Hexaghost.HexaghostCode.Core;
using Hexaghost.HexaghostCode.CustomEnums;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Hexaghost.HexaghostCode.Cards.Uncommon;

[Pool(typeof(HexaghostCardPool))]
public class Reversal : HexaghostCardModel
{
    public Reversal() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithDamage(5, 1);
        WithTip(HexaghostTip.Ignite);
        WithTip(HexaghostTip.Extinguish);
        WithCalculatedHitCountVar("Hits", 1, 2, Calc);
    }

    private static decimal Calc(CardModel card, Creature? _)
    {
        return HexaghostCmd.IsIgnited(card.Owner, card) ? 1 : 0;
    }

    protected override bool ShouldGlowGoldInternal => HexaghostCmd.IsIgnited(Owner, this);


    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        // Read before Extinguish: the hits depend on the flame being ignited right now.
        var hits = (int)DynamicVars["Hits"].Calculate(cardPlay.Target);
        if (HexaghostCmd.IsIgnited(Owner, this))
        {
            // Here it's maybe relevant if the Extinguish happens between attack 1 and attacks 2 and 3
            // or if this is fine. Might be relevant for Vigor that its one attack.
            await HexaghostCmd.Extinguish(Owner);
        }

        await CommonActions.CardAttack(this, cardPlay, hits).Execute(ctx);
    }
}