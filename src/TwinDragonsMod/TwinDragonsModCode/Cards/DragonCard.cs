using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Ki;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

/// <summary>
/// 双龍のカードの土台。数値と効果は <see cref="Balance"/> の CardSpec から読み、ここではゲームにつなぐだけ。
/// </summary>
[Pool(typeof(TwinDragonsCardPool))]
public abstract class DragonCard : ConstructedCardModel
{
    public CardSpec Spec { get; }

    protected DragonCard(CardSpec spec) : base(
        spec.Cost,
        spec.Kind switch
        {
            SpecKind.Attack => CardType.Attack,
            SpecKind.Power => CardType.Power,
            _ => CardType.Skill,
        },
        spec.Rarity switch
        {
            SpecRarity.Basic => CardRarity.Basic,
            SpecRarity.Common => CardRarity.Common,
            SpecRarity.Uncommon => CardRarity.Uncommon,
            _ => CardRarity.Rare,
        },
        spec.Kind != SpecKind.Attack ? TargetType.Self : spec.TargetsAll ? TargetType.AllEnemies : TargetType.AnyEnemy)
    {
        Spec = spec;

        foreach (var (name, num) in spec.Vars)
        {
            if (name == V.Damage) WithDamage(num.Base, num.Delta);
            else if (name == V.Block) WithBlock(num.Base, num.Delta);
            else if (name == V.Energy) WithEnergy(num.Base, num.Delta);
            else if (name == V.Draw) WithCards(num.Base, num.Delta);
            else if (name == V.Force) WithPower<CoiledForcePower>(name, num.Base, num.Delta);
            else if (name == V.Vulnerable) WithPower<VulnerablePower>(name, num.Base, num.Delta);
            else if (name == V.Weak) WithPower<WeakPower>(name, num.Base, num.Delta);
            else WithVar(name, num.Base, num.Delta);
        }

        switch (spec.Type)
        {
            case DragonType.Red: WithKeyword(DragonKeywords.RedDragon); break;
            case DragonType.Blue: WithKeyword(DragonKeywords.BlueDragon); break;
            case DragonType.Purple: WithKeyword(DragonKeywords.PurpleDragon); break;
        }
        if (spec.Retain) WithKeyword(CardKeyword.Retain);
        if (spec.Exhaust) WithKeyword(CardKeyword.Exhaust);
        if (spec.UpgradeCostBy != 0) WithCostUpgradeBy(spec.UpgradeCostBy);
        if (spec.Vars.ContainsKey(V.Hakkei)) WithTip(DragonKeywords.Hakkei);

        if (spec.RedCost > 0) CustomResources<RedKi>.SetCanonicalCost(this, spec.RedCost);
        if (spec.BlueCost > 0) CustomResources<BlueKi>.SetCanonicalCost(this, spec.BlueCost);
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Spec.Play(new GameCardContext(this, choiceContext, cardPlay));
        KiActions.RecordPlay(cardPlay, Spec.Type);
    }

    /// <summary>保留されるたびに、この戦闘中だけダメージが増えるか、コストが減る。</summary>
    public override Task AfterFlush(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (!retainedCards.Contains(this)) return Task.CompletedTask;
        if (Spec.Vars.ContainsKey(V.RetainDiscount))
            EnergyCost.AddThisCombat(-DynamicVars[V.RetainDiscount].IntValue);
        if (Spec.Vars.ContainsKey(V.RetainGrowth))
            DynamicVars.Damage.BaseValue += DynamicVars[V.RetainGrowth].BaseValue;
        return Task.CompletedTask;
    }

    protected override bool ShouldGlowGoldInternal =>
        Spec.IsPrimed != null && IsInCombat && Spec.IsPrimed(new GameCardState(this));

    private string ImageFile => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
    protected override string PortraitPngPath => ImageFile.BigCardImagePath(Spec.Type);
    public override string PortraitPath => ImageFile.CardImagePath(Spec.Type);
    public override string BetaPortraitPath => PortraitPath;
}
