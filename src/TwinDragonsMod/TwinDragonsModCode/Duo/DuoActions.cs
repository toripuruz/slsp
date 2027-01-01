using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Powers;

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
    /// <summary>この戦闘でもう一言しゃべったカード。</summary>
    public HashSet<string> Spoken { get; } = [];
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
            GainCharge(card.Owner, 1 + card.Owner.Creature.Powers.OfType<DragonPower>()
                .Where(p => p.Spec.AddsCharge).Sum(p => p.Amount));
        }
    }

    /// <summary>前にいる方が下がり、ためを放つ。</summary>
    public static async Task Switch(PlayerChoiceContext choice, Player player, Creature? target = null, bool both = false)
    {
        if (State(player) is not { } state) return;
        (state.ReleasesBoth, state.SwitchTarget) = (both, target);
        foreach (var power in player.Creature.Powers.OfType<DragonPower>().ToArray())
            await power.SwitchOut(choice);
        (state.ReleasesBoth, state.SwitchTarget) = (false, null);
        state.Charge = 0;
        state.Switches.Force(player.PlayerCombatState!.TurnNumber);
        Refresh(player);
    }

    public static void GainCharge(Player player, int amount)
    {
        if (State(player) is not { } state) return;
        state.Charge += amount;
        Refresh(player);
    }

    public static void LoseCharge(Player player) => GainCharge(player, -Charge(player));

    /// <summary>自分に破滅を与える。自分のターンの終わりに、HPが破滅以下なら倒れる。</summary>
    public static async Task DoomSelf(PlayerChoiceContext choice, Player player, int amount, CardModel? source)
    {
        var self = player.Creature;
        await PowerCmd.Apply<DoomPower>(choice, self, amount, self, source);
        foreach (var power in self.Powers.OfType<DragonPower>().ToArray())
            await power.OwnDoomed(choice);
    }

    /// <summary>カードの一言を吹き出しで出す。同じカードは、1回の戦闘で最初の1回だけ。</summary>
    internal static void Say(DragonCard card)
    {
        if (State(card.Owner) is not { } state || !state.Spoken.Add(card.Spec.Name)) return;
        if (LocString.GetIfExists("cards", $"{card.Id.Entry}.line") is not { } line) return;
        TalkCmd.Play(line, card.Owner.Creature, card.Spec.Type switch
        {
            DragonType.Red => VfxColor.Red,
            DragonType.Blue => VfxColor.Blue,
            _ => VfxColor.Purple,
        }, VfxDuration.Standard);
    }

    /// <summary>エナジーの近くの表示に、前に立つ方とためを映す。</summary>
    internal static void Refresh(Player player)
    {
        if (player.PlayerCombatState is not { } state) return;
        if (CustomResources<SisterCharge>.Get(state) is { } sister) sister.Show(Front(player) == DragonType.Red, Charge(player));
        if (CustomResources<BrotherCharge>.Get(state) is { } brother) brother.Show(Front(player) == DragonType.Blue, Charge(player));
    }
}
