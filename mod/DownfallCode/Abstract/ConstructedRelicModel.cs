using Downfall.DownfallCode.Compatibility;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Downfall.DownfallCode.Abstract;

public abstract class ConstructedRelicModel(RelicRarity rarity, bool autoAdd = true) : CustomRelicModel(autoAdd)
{
    private readonly List<AbstractTooltipSource<RelicModel>> _hoverTips = [];
    private readonly List<Func<RelicModel, IEnumerable<IHoverTip>>> _multiHoverTips = [];

    private readonly List<DynamicVar> _newDynamicVars = [];
    protected sealed override IEnumerable<DynamicVar> CanonicalVars => _newDynamicVars;

    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips => _hoverTips.Select(tip => tip.Tip(this))
        .Concat(_multiHoverTips.SelectMany<Func<RelicModel, IEnumerable<IHoverTip>>, IHoverTip>(mt => mt(this)));

    public override RelicRarity Rarity => rarity;

    protected ConstructedRelicModel WithVars(params DynamicVar[] vars)
    {
        foreach (var dynVar in vars)
        {
            _newDynamicVars.Add(dynVar);
            var type = dynVar.GetType();
            if (!type.IsGenericType) continue;

            foreach (var arg in type.GetGenericArguments())
            {
                if (!arg.IsAssignableTo(typeof(PowerModel))) continue;
                WithTip(arg);
            }
        }

        return this;
    }

    protected ConstructedRelicModel WithDamage(int i)
    {
        WithVars(new DamageVar(i, DamageProps.nonCardUnpowered));
        return this;
    }

    protected ConstructedRelicModel WithCards(int i)
    {
        WithVars(new CardsVar(i));
        return this;
    }
    
    protected ConstructedRelicModel WithHpLoss(int i)
    {
        WithVars(new HpLossVar(i));
        return this;
    }


    protected ConstructedRelicModel WithBlock(int i)
    {
        WithTip(StaticHoverTip.Block);
        WithVars(new BlockVar(i, BlockProps.nonCardUnpowered));
        return this;
    }

    protected ConstructedRelicModel WithEnergy(int i)
    {
        return WithVars(new EnergyVar(i));
    }

    protected ConstructedRelicModel WithPower<T>(int i, bool showTooltip = true) where T : PowerModel
    {
        if (showTooltip) WithTip<T>();
        _newDynamicVars.Add(new PowerVar<T>(i));
        return this;
    }
    

    protected ConstructedRelicModel WithVar(string name, int baseVal)
    {
        _newDynamicVars.Add(new DynamicVar(name, baseVal));
        return this;
    }

    protected ConstructedRelicModel WithTip(AbstractTooltipSource<RelicModel> tipSource)
    {
        _hoverTips.Add(tipSource);
        return this;
    }

    protected ConstructedRelicModel WithCardTip<T>(Action<T, RelicModel>? modifyTipCard = null)
        where T : CardModel
    {
        return WithTips(relic =>
        {
            var mutable = ModelDb.Card<T>().ToMutable();
            if (mutable is T obj2) modifyTipCard?.Invoke(obj2, relic);
            return [HoverTipFactory.FromCard(mutable), ..mutable.HoverTips];
        });
    }
    
    protected ConstructedRelicModel WithUpgradedCardTip<T>(
        Action<T, RelicModel>? modifyTipCard = null)
        where T : CardModel
    {
        return WithCardTip<T>((hoverCard, relic) =>
        {
            hoverCard.UpgradeInternalCompat();
            modifyTipCard?.Invoke(hoverCard, relic);
        });
    }

    protected ConstructedRelicModel WithTips(
        Func<RelicModel, IEnumerable<IHoverTip>> multiTipSource)
    {
        _multiHoverTips.Add(multiTipSource);
        return this;
    }

    protected ConstructedRelicModel WithTip<T>() where T : AbstractModel
    {
        return WithTip(typeof(T));
    }

    protected ConstructedRelicModel WithEnergyTip()
    {
        _hoverTips.Add(new RelicTooltipSource(HoverTipFactory.ForEnergy));
        return this;
    }

    protected ConstructedRelicModel WithHeal(int baseVal)
    {
        WithVars(new HealVar(baseVal));
        return this;
    }

    protected ConstructedRelicModel WithGold(int baseVal)
    {
        WithVars(new GoldVar(baseVal));
        return this;
    }
}