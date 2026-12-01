﻿using Downfall.DownfallCode.Commands;
using Hermit.HermitCode.Core;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Cards;

namespace Hermit.HermitCode.Powers;

/// <summary>
///     One stacking power, laid out like the base game's Ennui: <c>Amount</c> is the extra cards drawn on the
///     start-of-turn hand draw, the <c>Cards</c> var is the Injuries added to the hand before that draw.
///     Each play of the card adds to both (<see cref="IncrementInjuries"/>). Being a single power, nothing can strip
///     half of the effect.
/// </summary>
public sealed class FatalDesirePower : HermitPowerModel
{
    public FatalDesirePower()
    {
        WithCards(0);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player) return;
        Flash();
        await DownfallCardCmd.GiveCards<Injury>(Owner.Player, PileType.Hand, DynamicVars.Cards.BaseValue);
    }

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        return player == Owner.Player ? count + Amount : count;
    }

    public void IncrementInjuries(int injuries)
    {
        AssertMutable();
        DynamicVars.Cards.BaseValue += injuries;
        this.InvokeSilentDisplayAmountChanged();
    }
}
