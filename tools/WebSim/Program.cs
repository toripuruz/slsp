using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using TwinDragons.Simulator;
using TwinDragons.Web;

[assembly: SupportedOSPlatform("browser")]

return 0;

/// <summary>画面(JavaScript)から呼ぶ入口。どれも操作後の状態をJSONで返す。</summary>
public static partial class Api
{
    private static Game _game = new(CardSet.Ki, "", "", 1);

    /// <summary>数値を変えると変わる目印。保存した続きが、今の数値と合うか確かめるのに使う。</summary>
    [JSExport]
    internal static string Version()
    {
        var hash = 17;
        foreach (var spec in CardSet.Ki.All.Concat(CardSet.Kata.All))
        {
            foreach (var ch in spec.Name) hash = unchecked(hash * 31 + ch);
            hash = unchecked(hash * 31 + spec.Cost);
            foreach (var num in spec.Vars.Values) hash = unchecked((hash * 31 + num.Base) * 31 + num.Upgraded);
        }
        return $"r5-{CardSet.Ki.All.Count}-{CardSet.Kata.All.Count}-{hash}"; // 連戦の流れを変えたら r の数字を上げる
    }

    [JSExport]
    internal static string Start(string set, string deck, string enemy, int seed)
    {
        _game = new Game(set == CardSet.Kata.Name ? CardSet.Kata : CardSet.Ki, deck, enemy, seed);
        return _game.ToJson();
    }

    [JSExport]
    internal static string Cards(string set) => Game.CardsJson(set == CardSet.Kata.Name ? CardSet.Kata : CardSet.Ki);

    [JSExport]
    internal static string Act(string action, int index)
    {
        switch (action)
        {
            case "play": _game.Play(index); break;
            case "end": _game.EndTurn(); break;
            case "undo": _game.Undo(); break;
            case "take": _game.TakeReward(index); break;
            case "draft": _game.Draft(index); break;
            case "ware": _game.TakeWare(index); break;
            case "deck": _game.PickDeck(index); break;
            case "leave": _game.LeaveShop(); break;
            case "rest": _game.Rest(); break;
            case "upgrade": _game.UpgradeCard(index); break;
        }
        return _game.ToJson();
    }
}
