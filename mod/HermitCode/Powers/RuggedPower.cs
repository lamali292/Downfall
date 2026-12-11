using Hermit.HermitCode.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Hermit.HermitCode.Powers;

public sealed class RuggedPower : HermitPowerModel
{
    public override decimal ModifyHpLostBeforeOsty(Creature target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m || !props.IsPoweredAttack())
            return amount;

        return Math.Min(amount, 2m);
    }

    public override Task AfterModifyingHpLostBeforeOsty()
    {
        PowerCmd.Decrement(this);
        return Task.CompletedTask;
    }
}