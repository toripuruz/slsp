using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Ki;

/// <summary>気と交差を、ゲームのプレイヤーに対して読み書きする。</summary>
public static class KiActions
{
    private static readonly SpireField<PlayerCombatState, CrossTracker> Trackers = new(() => new CrossTracker());

    private static readonly SpireField<CardPlay, bool> Crossed = new(() => false);

    public static int Amount(Player player, KiColor color) => Resource(player, color)?.Amount ?? 0;

    public static void Gain(Player player, KiColor color, int amount) =>
        Resource(player, color)?.ModifyAmount(amount);

    public static async Task<bool> TrySpend(Player player, KiColor color, int amount, AbstractModel spender)
    {
        var combat = player.Creature.CombatState;
        if (combat == null || Resource(player, color) is not { } ki) return false;
        return color == KiColor.Red
            ? await ki.Spend<RedKi>(combat, spender, amount, optional: true)
            : await ki.Spend<BlueKi>(combat, spender, amount, optional: true);
    }

    public static int CrossingsThisTurn(Player player) =>
        player.PlayerCombatState is { } state ? Trackers[state]!.CountOn(state.TurnNumber) : 0;

    public static int CrossingsThisCombat(Player player) =>
        player.PlayerCombatState is { } state ? Trackers[state]!.Total : 0;

    /// <summary>使っている途中のカードは、効果が終わってから数に入る。</summary>
    public static int PurplesThisCombat(Player player) =>
        player.PlayerCombatState is { } state ? Trackers[state]!.Purples : 0;

    public static void RecordPlay(CardPlay play, DragonType type)
    {
        if (play.Player.PlayerCombatState is { } state)
            Crossed[play] = Trackers[state]!.Record(state.TurnNumber, type, play.IsFirstInSeries);
    }

    /// <summary>このカードを使ったことで交差したか。</summary>
    public static bool DidCross(CardPlay play) => Crossed[play];

    /// <summary>このターンに使い始めたアタックの枚数。リプレイの2回目以降は数えない。</summary>
    public static int AttacksThisTurn(Player player, CardModel? except = null) =>
        CombatManager.Instance.History.CardPlaysStarted.Count(e =>
            e.CardPlay.Player == player && e.CardPlay.IsFirstInSeries && e.CardPlay.Card.Type == CardType.Attack
            && e.CardPlay.Card != except && e.HappenedThisTurn(player.Creature.CombatState));

    private static CustomResource? Resource(Player player, KiColor color)
    {
        if (player.PlayerCombatState is not { } state) return null;
        return color == KiColor.Red ? CustomResources<RedKi>.Get(state) : CustomResources<BlueKi>.Get(state);
    }
}
