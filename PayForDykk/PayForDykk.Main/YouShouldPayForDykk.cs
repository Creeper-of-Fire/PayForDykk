using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace PayForDykk.Main;

/// <inheritdoc />
[Pool(typeof(CurseCardPool))]
public class YouShouldPayForDykk() : CustomCardModel(
    baseCost: -1,
    type: CardType.Curse,
    rarity: CardRarity.Curse,
    target: TargetType.None,
    showInCardLibrary: true,
    autoAdd: true
)
{
    /// <inheritdoc />
    public override int MaxUpgradeLevel => 0;

    /// <inheritdoc />
    public override bool CanBeGeneratedByModifiers => false;

    /// <inheritdoc />
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Eternal,
        CardKeyword.Unplayable
    ];

    /// <summary>
    /// 卡牌的风味文本
    /// </summary>
    public LocString Flavor => new("cards", this.Id.Entry + ".flavor");

    /// <inheritdoc />
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        new HoverTip(
            this.Flavor
        ),
        ..base.ExtraHoverTips,
    ];

    /// <inheritdoc />
    /// <remarks>
    /// 截止 BaseLib0.2.1，这个属性依旧是没有任何作用的！请使用 <see cref="PortraitPath"/>
    /// </remarks>
    public override string CustomPortraitPath => $"res://{nameof(PayForDykk)}/images/{nameof(YouShouldPayForDykk)}.png";

    /// <inheritdoc />
    public override string PortraitPath => $"res://{nameof(PayForDykk)}/images/{nameof(YouShouldPayForDykk)}.png";

    /// <inheritdoc />
    public override bool HasTurnEndInHandEffect => true;

    /// <inheritdoc />
    public override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
    {
        Log.Info("Player is trying to end turn with Dykk's curse. Triggering PayWall.");
        await PayWallManager.ShowPayWall();
    }
}