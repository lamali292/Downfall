using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using SlimeBoss.SlimeBossCode.Core;

namespace SlimeBoss.SlimeBossCode.Powers;

public class ProtectTheBossPower : SlimeBossPowerModel
{
    public override decimal ModifyHpLostAfterOstyLate(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource, DamagePreviewTiming timing)
    {
        return target != Owner || Owner.Player == null || dealer == null || dealer.Side == Owner.Side ||
               !props.IsPoweredAttack() || SlimeQueue.GetCount(Owner.Player) == 0 ? amount : 0M;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (Owner.Player == null) return;
        var ctx = new BlockingPlayerChoiceContext();
        await PowerCmd.Decrement(this);
        await SlimeBossCmd.Absorb(ctx, Owner.Player);
    }
}