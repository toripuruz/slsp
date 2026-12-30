using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using TwinDragons.Rules;

namespace TwinDragonsMod.TwinDragonsModCode.Ki;

/// <summary>気と交差を、ゲームのプレイヤーに対して読み書きする。</summary>
public static class KiActions
{
    private static readonly SpireField<PlayerCombatState, CrossTracker> Trackers = new(() => new CrossTracker());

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

    public static bool RecordPlay(Player player, DragonType type, bool firstInSeries) =>
        player.PlayerCombatState is { } state && Trackers[state]!.Record(state.TurnNumber, type, firstInSeries);

    private static CustomResource? Resource(Player player, KiColor color)
    {
        if (player.PlayerCombatState is not { } state) return null;
        return color == KiColor.Red ? CustomResources<RedKi>.Get(state) : CustomResources<BlueKi>.Get(state);
    }
}
