using BaseLib.Abstracts;
using BaseLib.Cards.Variables;
using BaseLib.Extensions;
using BaseLib.Utils;
using Downfall.DownfallCode.Artists;
using Downfall.DownfallCode.DynamicVars;
using Downfall.DownfallCode.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Downfall.DownfallCode.Abstract;

public abstract class DownfallCardModel
    : ConstructedCardModel
{
    protected DownfallCardModel(
        int cost,
        CardType type,
        CardRarity rarity,
        TargetType targetType,
        bool showInCardLibrary = true,
        bool autoAdd = true) : base(cost, type, rarity, targetType, showInCardLibrary, autoAdd)
    {
        WithTips(e => e is DownfallCardModel { Artist: not null } card ? [card.Artist.GetHoverTip(card.IsBetaArt)] : []);
    }

    protected virtual Artist? Artist => null;
    protected virtual bool IsBetaArt => false;
    
    protected virtual Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        return Task.CompletedTask;
    }


    protected sealed override async Task OnPlay(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        // we could use OnPlay directly, but we might use the easy wrapper again sometimes
        await OnPlayInternal(ctx, cardPlay);
    }
    
    protected ConstructedCardModel WithPower<T>(int baseVal, int upgrade,
        bool showTooltip)
        where T : PowerModel
    {
        _constructedDynamicVars.Add(new PowerVar<T>(baseVal).WithUpgrade(upgrade));
        if (showTooltip)
            WithTips(e =>
            {
                var power = e.DynamicVars.Power<T>().IntValue;
                if (power == 0) return [];
                return [HoverTipFactory.FromPower<T>(power)];
            });
        return this;
    }

    protected ConstructedCardModel WithEnchantment<T>(int amount = 1, int upgradeVal = 0, bool showTooltip = true) where T : EnchantmentModel
    {
        _constructedDynamicVars.Add(new EnchantmentVar<T>(amount).WithUpgrade(upgradeVal));
        return showTooltip ? WithTips(e => HoverTipFactory.FromEnchantment<T>(e.DynamicVars.Enchantment<T>().IntValue)) : this;
    }


    protected ConstructedCardModel WithPower<T>(int baseVal, bool showTooltip)
        where T : PowerModel
    {
        return WithPower<T>(baseVal, 0, showTooltip);
    }

    protected ConstructedCardModel WithGold(int baseVal, int upgradeVal = 0)
    {
        return WithVar(new GoldVar(baseVal).WithUpgrade(upgradeVal));
    }

    protected ConstructedCardModel WithRepeat(int baseVal, int upgradeVal = 0)
    {
        return WithVar(new RepeatVar(baseVal).WithUpgrade(upgradeVal));
    }

    /// <summary>
    ///     Hit count = baseVal + bonus (like <c>WithCalculatedVar</c>), previewed through hit-count hooks such as
    ///     Thumbscrew. <paramref name="bonus"/> must be a static method.
    /// </summary>
    protected ConstructedCardModel WithCalculatedHitCountVar(string name, int baseVal,
        Func<CardModel, Creature?, decimal> bonus, int upgrade = 0, int bonusUpgrade = 0)
    {
        return WithCalculatedHitCountVar(name, baseVal, 1, bonus, upgrade, bonusUpgrade);
    }

    /// <summary>
    ///     Hit count = baseVal + (multVal * mult), like BaseLib's <c>WithCalculatedDamage(baseVal, multVal, mult)</c>.
    ///     <paramref name="multVal"/> is kept in the "&lt;name&gt;Extra" var (e.g. <c>{HitsExtra}</c>), so a card whose
    ///     condition adds a fixed number of hits has <paramref name="mult"/> return 1 or 0 and no extra var of its own.
    /// </summary>
    protected ConstructedCardModel WithCalculatedHitCountVar(string name, int baseVal, int multVal,
        Func<CardModel, Creature?, decimal> mult, int upgrade = 0, int bonusUpgrade = 0)
    {
        var hits = new DownfallCalculatedHitCountVar(name);
        hits.WithMultiplier(mult);
        return WithVars(
            new DynamicVar($"{name}Base", baseVal).WithUpgrade(upgrade),
            new DynamicVar($"{name}Extra", multVal).WithUpgrade(bonusUpgrade),
            hits);
    }

    /// <summary>
    ///     The attack's hit count ("HitCount"): the previewed value includes
    ///     hit-count modifiers such as Thumbscrew.
    ///     Pass <paramref name="name"/> to use a different variable name than "HitCount".
    /// </summary>
    protected ConstructedCardModel WithHitCount(int baseVal, int upgradeVal = 0, string name = HitCountVar.defaultName)
    {
        return WithVar(new HitCountVar(name, baseVal).WithUpgrade(upgradeVal));
    }

    protected ConstructedCardModel WithHpLoss(int baseVal, int upgrade = 0)
    {
        return WithVar(new HpLossVar(baseVal).WithUpgrade(upgrade));
    }

    protected ConstructedCardModel WithSelfDamage(int baseVal, int upgrade = 0)
    {
        return WithVar(new SelfDamageVar(baseVal, DamageProps.cardUnpowered).WithUpgrade(upgrade));
    }

    protected ConstructedCardModel WithEnemyDamage(int baseValue, int upgrade = 0)
    {
        return WithVars(new EnemyDamageVar(baseValue, DamageProps.monsterMove).WithUpgrade(upgrade));
    }

    
    protected ConstructedCardModel WithUpgradeChangingCardTip<T1, T2>(
        Action<T1, CardModel>? modifyBaseTipCard = null,
        Action<T2, CardModel>? modifyUpgradedTipCard = null)
        where T1 : CardModel
        where T2 : CardModel
    {
        return WithTip(new TooltipSource(card =>
        {
            if (card.IsUpgraded)
            {
                var mutable = ModelDb.Card<T2>().ToMutable();
                if (mutable is T2 obj) modifyUpgradedTipCard?.Invoke(obj, card);
                return HoverTipFactory.FromCard(mutable);
            }
            else
            {
                var mutable = ModelDb.Card<T1>().ToMutable();
                if (mutable is T1 obj) modifyBaseTipCard?.Invoke(obj, card);
                return HoverTipFactory.FromCard(mutable);
            }
        }));
    }

    /// <summary>
    ///     Adds a CardTip for a card that is shown upgraded once this card is upgraded. Replaces BaseLib's
    ///     <c>WithUpgradingCardTip</c> (non-virtual, hence <c>new</c>): BaseLib's calls <c>UpgradeInternal</c>
    ///     directly, whose signature differs between the main and beta game builds, so ours goes through
    ///     <see cref="CardModel.UpgradeInternal"/>.
    /// </summary>
    /// <param name="modifyTipCard">Receives the preview card and this card before the tip is generated.</param>
    protected new ConstructedCardModel WithUpgradingCardTip<T>(
        Action<T, CardModel>? modifyTipCard = null)
        where T : CardModel
    {
        return WithTip(new TooltipSource(card =>
        {
            var tipCard = ModelDb.Card<T>().ToMutable();
            if (card.IsUpgraded) tipCard.UpgradeInternal();
            if (tipCard is T preview) modifyTipCard?.Invoke(preview, card);
            return HoverTipFactory.FromCard(tipCard);
        }));
    }

    protected ConstructedCardModel WithUpgradedCardTip<T>(
        Action<T, CardModel>? modifyTipCard = null)
        where T : CardModel
    {
        return WithCardTip<T>((hoverCard, card) =>
        {
            hoverCard.UpgradeInternal();
            modifyTipCard?.Invoke(hoverCard, card);
        });
    }
    
    protected ConstructedCardModel WithCardTip<T>(
        Action<T, CardModel>? modifyTipCard = null)
        where T : CardModel
    {
        return WithTip(new TooltipSource(card =>
        {
            var mutable = ModelDb.Card<T>().ToMutable();
            if (mutable is T hoverCard) modifyTipCard?.Invoke(hoverCard, card);
            return HoverTipFactory.FromCard(mutable);
        }));
    }

    protected ConstructedCardModel WithTip(TooltipSource tooltipSource,
        UpgradeType upgradeType)
    {
        return upgradeType switch
        {
            UpgradeType.Add => WithTips(c => c.IsUpgraded ? [tooltipSource.Tip(c)] : []),
            UpgradeType.Remove => WithTips(c => !c.IsUpgraded ? [] : [tooltipSource.Tip(c)]),
            UpgradeType.None => WithTip(tooltipSource),
            _ => throw new ArgumentOutOfRangeException(nameof(upgradeType), upgradeType, null)
        };
    }

    protected ConstructedCardModel WithTip(TooltipSource tooltipSource, int baseVal,
        int upgrade)
    {
        if (baseVal == 0)
            return upgrade == 0 ? this : WithTip(tooltipSource, UpgradeType.Add);
        return WithTip(tooltipSource, baseVal + upgrade == 0 ? UpgradeType.Remove : UpgradeType.None);
    }

    protected ConstructedCardModel WithTip<T>() where T : AbstractModel
    {
        return WithTip(typeof(T));
    }

    protected ConstructedCardModel WithEnchantmentTip<T>(int amount = 1) where T : EnchantmentModel
    {
        return WithTips(e => HoverTipFactory.FromEnchantment<T>(amount));
    }


    protected ConstructedCardModel WithArtist<T>() where T : Artist, new()
    {
        return WithTips(_ => [Artist.Get<T>().GetHoverTip(IsBetaArt)]);
    }

    protected ConstructedCardModel WithScry(int baseValue, int upgrade = 0)
    {
        return WithVars(new ScryVar(baseValue).WithUpgrade(upgrade));
    }
}

public abstract class DownfallCardModel<T>(
    int cost,
    CardType type,
    CardRarity rarity,
    TargetType targetType,
    bool showInCardLibrary = true,
    bool autoAdd = true)
    : DownfallCardModel(cost, type, rarity, targetType, showInCardLibrary, autoAdd)
    where T : DownfallCharacterModel
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> PortraitPaths = new();

    public override string CustomPortraitPath =>
        PortraitPaths.GetOrAdd(Id.Entry, entry => $"{entry.RemovePrefix().ToLowerInvariant()}.tres".CardImageAtlasPath<T>());
}