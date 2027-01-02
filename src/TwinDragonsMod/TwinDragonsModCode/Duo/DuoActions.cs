using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Powers;
using TwinDragonsMod.TwinDragonsModCode.Relics;

namespace TwinDragonsMod.TwinDragonsModCode.Duo;

/// <summary>1人のプレイヤーの、この戦闘での兄妹の様子。</summary>
internal sealed class DuoState
{
    /// <summary>交代の回数と、前に立つ方(LastColor)。妹が前に立って始まる。</summary>
    public CrossTracker Switches { get; } = new() { KeepsColor = true, LastColor = DragonType.Red };
    public int Charge { get; set; }
    /// <summary>最後に使い始めたカードで、ためが増えたか。</summary>
    public bool LastCardCharged { get; set; }
    /// <summary>今の交代で、二人ともためを放つか。</summary>
    public bool ReleasesBoth { get; set; }
    /// <summary>今の交代を起こしたカードの対象。</summary>
    public Creature? SwitchTarget { get; set; }
}

/// <summary>前に立つ方、ため、交代、自分の破滅を、ゲームのプレイヤーに対して読み書きする。</summary>
public static class DuoActions
{
    private static readonly SpireField<PlayerCombatState, DuoState> States = new(() => new DuoState());

    internal static DuoState? State(Player player) =>
        player.PlayerCombatState is { } state ? States[state] : null;

    public static DragonType Front(Player player) => State(player)?.Switches.LastColor ?? DragonType.Red;
    public static int Charge(Player player) => State(player)?.Charge ?? 0;
    public static int SwitchesThisTurn(Player player) =>
        State(player)?.Switches.CountOn(player.PlayerCombatState!.TurnNumber) ?? 0;
    public static int SwitchesThisCombat(Player player) => State(player)?.Switches.Total ?? 0;

    private static DragonRelic[] Relics(Player player) => [.. player.Relics.OfType<DragonRelic>().Where(r => !r.IsMelted)];

    /// <summary>今交代したら、残るため。ふつうは残らない。</summary>
    public static int ChargeAfterSwitch(Player player) =>
        Relics(player).Select(r => r.KeepCharge(Charge(player))).DefaultIfEmpty(0).Max();

    /// <summary>パワーで変わった分も含めた、カードの色。双龍のカードでなければ共通として扱う。</summary>
    public static DragonType TypeOf(CardModel card)
    {
        if (card is not DragonCard dragon) return DragonType.Neutral;
        // 図鑑などの元のカードには、持ち主がいない
        if (!card.IsInCombat) return dragon.Spec.Type;
        foreach (var power in card.Owner.Creature.Powers.OfType<DragonPower>())
            if (power.Spec.Recolors?.Invoke(dragon.Spec) is { } type) return type;
        return dragon.Spec.Type;
    }

    /// <summary>このカードを使うと、先に交代するか。紫龍は必ず交代する。</summary>
    public static bool WouldSwitch(CardModel card) =>
        TypeOf(card) is var type && type != DragonType.Neutral && type != Front(card.Owner);

    /// <summary>カードの効果の前に、持ち主が前に出る。もう前にいれば、ためが増える。</summary>
    internal static async Task StepForward(PlayerChoiceContext choice, DragonCard card, Creature? target)
    {
        if (State(card.Owner) is not { } state) return;
        state.LastCardCharged = false;
        if (WouldSwitch(card))
        {
            await Switch(choice, card.Owner, target, card.Spec.ReleasesBoth);
        }
        else if (TypeOf(card) == Front(card.Owner))
        {
            state.LastCardCharged = true;
            await GainCharge(card.Owner, 1 + card.Owner.Creature.Powers.OfType<DragonPower>()
                .Where(p => p.Spec.AddsCharge).Sum(p => p.Amount));
        }
    }

    /// <summary>前にいる方が下がり、ためを放つ。</summary>
    public static async Task Switch(PlayerChoiceContext choice, Player player, Creature? target = null, bool both = false)
    {
        if (State(player) is not { } state) return;
        var stepsBack = Front(player);
        await ShowRelease(player);
        (state.ReleasesBoth, state.SwitchTarget) = (both, target);
        foreach (var power in player.Creature.Powers.OfType<DragonPower>().ToArray())
            await power.SwitchOut(choice);
        (state.ReleasesBoth, state.SwitchTarget) = (false, null);
        state.Charge = ChargeAfterSwitch(player);
        state.Switches.Force(player.PlayerCombatState!.TurnNumber);
        Refresh(player);
        foreach (var relic in Relics(player)) await relic.AfterSwitch(choice, stepsBack);
    }

    /// <summary>下がる方が、ためを放つ動きを見せる。妹は打ち、兄は構える。</summary>
    private static async Task ShowRelease(Player player)
    {
        var self = player.Creature;
        bool Has(PowerSpec spec) => self.Powers.OfType<DragonPower>().Any(p => p.Spec == spec);
        if (Front(player) == DragonType.Blue)
        {
            if (Has(DuoCards.BrotherGuard)) DuoStages.Of(self)?.Play("Cast");
        }
        else if (Has(DuoCards.SisterBlow) && self.CombatState?.HittableEnemies.Count > 0)
            await CreatureCmd.TriggerAnim(self, "Attack", player.Character.AttackAnimDelay);
    }

    public static async Task GainCharge(Player player, int amount)
    {
        if (State(player) is not { } state) return;
        var before = state.Charge;
        state.Charge += amount;
        Refresh(player);
        foreach (var relic in Relics(player)) await relic.AfterChargeGained(before, state.Charge);
    }

    public static void LoseCharge(Player player)
    {
        if (State(player) is not { } state) return;
        state.Charge = 0;
        Refresh(player);
    }

    /// <summary>自分に破滅を与える。自分のターンの終わりに、HPが破滅以下なら倒れる。</summary>
    public static async Task DoomSelf(PlayerChoiceContext choice, Player player, int amount, CardModel? source)
    {
        var self = player.Creature;
        await PowerCmd.Apply<DoomPower>(choice, self, amount, self, source);
        foreach (var power in self.Powers.OfType<DragonPower>().ToArray())
            await power.OwnDoomed(choice);
        foreach (var relic in Relics(player)) await relic.AfterOwnDoom(choice, amount);
    }

    /// <summary>エナジーの近くの表示と立ち絵に、前に立つ方とためを映す。</summary>
    internal static void Refresh(Player player)
    {
        if (player.PlayerCombatState is not { } state) return;
        DuoStages.Of(player.Creature)?.SetFront(sister: Front(player) == DragonType.Red);
        if (CustomResources<SisterCharge>.Get(state) is { } sister) sister.Show(Front(player) == DragonType.Red, Charge(player));
        if (CustomResources<BrotherCharge>.Get(state) is { } brother) brother.Show(Front(player) == DragonType.Blue, Charge(player));
    }
}
