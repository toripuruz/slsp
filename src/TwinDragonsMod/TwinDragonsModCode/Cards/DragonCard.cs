using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Character;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Extensions;
using TwinDragonsMod.TwinDragonsModCode.Powers;

namespace TwinDragonsMod.TwinDragonsModCode.Cards;

/// <summary>
/// 双龍のカードの土台。数値と効果は <see cref="DuoCards"/> の CardSpec から読み、ここではゲームにつなぐだけ。
/// </summary>
[Pool(typeof(TwinDragonsCardPool))]
public abstract class DragonCard : ConstructedCardModel
{
    /// <summary>説明文の最後に出す、今使った時の合計。上乗せ(Extra)があるカードだけが持つ。</summary>
    private const string Total = "Total";

    public CardSpec Spec { get; }

    // 今この1枚に入っている数値。調整ツールが Spec を変えた後、差だけを足すために覚えておく
    private IReadOnlyDictionary<string, Num> _vars;
    private (int Base, int UpgradeBy) _cost;

    protected DragonCard(CardSpec spec, Tip tips = Tip.None) : base(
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
            SpecRarity.Rare => CardRarity.Rare,
            SpecRarity.Ancient => CardRarity.Ancient,
            _ => CardRarity.Token,
        },
        spec.TargetsAll ? TargetType.AllEnemies
        : spec.AimsAtEnemy ? TargetType.AnyEnemy
        : spec.AimsAtAlly ? TargetType.AnyAlly
        : TargetType.Self)
    {
        Spec = spec;
        _vars = spec.Vars;
        _cost = (spec.Cost, spec.UpgradeCostBy);

        foreach (var (name, num) in spec.Vars)
        {
            if (name == V.Damage) WithDamage(num.Base, num.Delta);
            else if (name == V.Block) WithBlock(num.Base, num.Delta);
            else if (name == V.Energy) WithEnergy(num.Base, num.Delta);
            else if (name == V.Draw) WithCards(num.Base, num.Delta);
            else if (name == V.Force) WithPower<VigorPower>(name, num.Base, num.Delta);
            else if (name == V.Vulnerable) WithPower<VulnerablePower>(name, num.Base, num.Delta);
            else if (name == V.Weak) WithPower<WeakPower>(name, num.Base, num.Delta);
            else WithVar(name, num.Base, num.Delta);
        }
        if (spec.Extra != null) AddTotal(spec);

        switch (spec.Type)
        {
            case DragonType.Red: WithKeyword(DragonKeywords.RedDragon); break;
            case DragonType.Blue: WithKeyword(DragonKeywords.BlueDragon); break;
            case DragonType.Purple: WithKeyword(DragonKeywords.PurpleDragon); break;
        }
        if (spec.Retain) WithKeyword(CardKeyword.Retain);
        if (spec.Exhaust) WithKeyword(CardKeyword.Exhaust);
        if (spec.UpgradeCostBy != 0) WithCostUpgradeBy(spec.UpgradeCostBy);

        if (tips.HasFlag(Tip.Switch)) WithTip(DragonKeywords.Switch);
        if (tips.HasFlag(Tip.Charge)) WithTip(DragonKeywords.Charge);
        if (tips.HasFlag(Tip.SisterBlow)) WithTip(typeof(DuoSisterBlow));
        if (tips.HasFlag(Tip.BrotherGuard)) WithTip(typeof(DuoBrotherGuard));
        if (tips.HasFlag(Tip.Doom)) WithTip(typeof(DoomPower));
        if (tips.HasFlag(Tip.Strength)) WithTip(typeof(StrengthPower));
    }

    private void AddTotal(CardSpec spec)
    {
        // 計算の関数は、別のカードにも使い回されるので、渡されたカードだけを見る
        static decimal Extra(CardModel card, Creature? target) =>
            card is DragonCard { IsInCombat: true } dragon ? dragon.Spec.Extra!(new GameCardState(dragon, target)) : 0;

        var from = TotalBase(spec);
        var start = spec.Vars.GetValueOrDefault(from);
        if (from == V.Damage) WithCalculatedDamage(Total, start.Base, Extra, ValueProp.Move, start.Delta);
        else if (from == V.Block) WithCalculatedBlock(Total, start.Base, Extra, ValueProp.Move, start.Delta);
        else WithCalculatedVar(Total, start.Base, Extra, start.Delta);
    }

    /// <summary>合計の元になる数値の名前。</summary>
    private static string TotalBase(CardSpec spec) =>
        spec.Kind == SpecKind.Attack ? V.Damage : spec.Vars.ContainsKey(V.Block) ? V.Block : V.Doom;

    protected override int CanonicalEnergyCost => Spec.Cost;

    /// <summary>
    /// 調整ツールが Spec の数値を変えた後に呼ぶ。この戦闘中に増えた分は残し、変わった差だけを足す。
    /// コストを変えた時だけ、「このターンだけ0」のような一時的な変化は消える。
    /// </summary>
    internal void TakeNewNumbers()
    {
        var (oldVars, oldCost) = (_vars, _cost);
        (_vars, _cost) = (Spec.Vars, (Spec.Cost, Spec.UpgradeCostBy));

        foreach (var (name, num) in Spec.Vars)
        {
            Change(name, oldVars[name], num);
            if (Spec.Extra != null && name == TotalBase(Spec)) Change(Total + "Base", oldVars[name], num);
        }
        DynamicVars.RecalculateForUpgradeOrEnchant();

        if (oldCost == _cost || Spec.CostsAll) return;
        WithCostUpgradeBy(Spec.UpgradeCostBy);
        MockSetEnergyCost(new CardEnergyCost(this, Spec.Cost, false));
        if (!IsMutable) return;
        if (IsUpgraded) EnergyCost.SetCustomBaseCost(Math.Max(0, Spec.Cost + Spec.UpgradeCostBy));
        else InvokeEnergyCostChanged();
    }

    private void Change(string name, Num from, Num to)
    {
        if (from == to) return;
        var shown = DynamicVars[name];
        shown.BaseValue += to.For(IsUpgraded) - from.For(IsUpgraded);
        DynamicVarExtensions.DynamicVarUpgrades[shown] = to.Delta == 0 ? null : to.Delta;
    }

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("ShowsTotal", Spec.Extra != null && IsInCombat);
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.IsFirstInSeries)
            await DuoActions.StepForward(choiceContext, this, cardPlay.Target);
        // 攻撃の動きはゲーム本体が呼ぶ。それ以外のカードの動きは、音も待ち時間も無しで付ける
        if (Spec.Kind != SpecKind.Attack) DuoStages.Of(Owner.Creature)?.Play("Cast");
        await Spec.Play(new GameCardContext(this, choiceContext, cardPlay));
        if (cardPlay.IsLastInSeries && Spec.HandsOver)
            await DuoActions.Switch(choiceContext, Owner, cardPlay.Target);
    }

    protected override bool HasEnergyCostX => Spec.CostsAll;

    public override CardMultiplayerConstraint MultiplayerConstraint =>
        Spec.MultiplayerOnly ? CardMultiplayerConstraint.MultiplayerOnly : CardMultiplayerConstraint.None;

    /// <summary>交代した回数や、ための数だけ、コストが下がる。</summary>
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || !IsInCombat) return false;
        var less = Spec.CheaperPerSwitch ? DuoActions.SwitchesThisTurn(Owner) : Spec.CheaperPerCharge ? DuoActions.Charge(Owner) : 0;
        if (less <= 0) return false;
        modifiedCost = Math.Max(0, originalCost - less);
        return true;
    }

    /// <summary>保留されるたびに、この戦闘中だけダメージが増える。</summary>
    public override Task AfterFlush(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (Spec.Vars.ContainsKey(V.RetainGrowth) && retainedCards.Contains(this))
            DynamicVars.Damage.BaseValue += DynamicVars[V.RetainGrowth].BaseValue;
        return Task.CompletedTask;
    }

    protected override bool ShouldGlowGoldInternal => Spec.IsPrimed != null && IsInCombat
        && CombatState!.HittableEnemies.Any(enemy => Spec.IsPrimed(new GameCardState(this, enemy)));

    /// <summary>
    /// 枠の色。赤龍は赤、青龍は青、ストライクと防御は灰色の、本編の枠をそのまま使う。紫龍はカードプールの紫。
    /// エンシェントのカードは枠が無いので、絵の色だけで見分ける。
    /// </summary>
    public override Material? CreateCustomFrameMaterial => Spec.Type switch
    {
        DragonType.Red => GameFrame("red"),
        DragonType.Blue => GameFrame("blue"),
        DragonType.Neutral => GameFrame("colorless"),
        _ => null,
    };

    private static readonly Dictionary<string, Material> Frames = [];

    /// <summary>ゲームは使っていない素材を片付けるので、写しを持っておく。</summary>
    private static Material GameFrame(string color)
    {
        if (!Frames.TryGetValue(color, out var frame))
            Frames[color] = frame = (Material)ResourceLoader.Load<Material>($"res://materials/cards/frames/card_frame_{color}_mat.tres").Duplicate();
        return frame;
    }

    private string ImageFile => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
    protected override string PortraitPngPath => ImageFile.BigCardImagePath(Spec.Type);
    public override string PortraitPath => ImageFile.CardImagePath(Spec.Type);
    public override string BetaPortraitPath => PortraitPath;
}
