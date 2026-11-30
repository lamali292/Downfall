using BaseLib.Utils;
using Champ.ChampCode.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace Champ.ChampCode.Cards.Rare;

[Pool(typeof(ChampCardPool))]
public class CheapShot : ChampCardModel
{
    public CheapShot() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
        WithDamage(5);
        WithKeywords(CardKeyword.Exhaust);
        WithTip(StaticHoverTip.Stun);
        WithCostUpgradeBy(-1);
        WithCalculatedHitCountVar("Hits", 1, 2, Calc);
        //Todo: New card?
    }

    /// <summary>
    ///     The game has no per-enemy boss flag, so a Boss is any enemy in a boss room that isn't one of its minions
    ///     (<see cref="MinionPower" />). Without a target (previewing in hand) the room alone decides.
    /// </summary>
    private static bool IsBoss(CardModel card, Creature? target)
    {
        return card.CombatState?.Encounter?.RoomType == RoomType.Boss && target?.HasPower<MinionPower>() != true;
    }

    private static decimal Calc(CardModel card, Creature? target)
    {
        return IsBoss(card, target) ? 1 : 0;
    }

    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        if (CombatState?.Encounter == null || cardPlay.Target == null) return;
        var hits = (int)DynamicVars["Hits"].Calculate(cardPlay.Target);
        await CommonActions.CardAttack(this, cardPlay, hits).Execute(ctx);
        if (!IsBoss(this, cardPlay.Target)) await CreatureCmd.Stun(cardPlay.Target);
    }
}