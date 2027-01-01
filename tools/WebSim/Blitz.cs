using System.Text.Json.Nodes;
using TwinDragons.Rules;
using TwinDragons.Simulator;

namespace TwinDragons.Web;

/// <summary>
/// 本編のブリッツモードを手本にした、短く終わる挑戦の流れ。1幕だけで、レリックとポーションと呪いは扱わない。
/// 10枚から3枚選ぶ → 雑魚 → 雑魚 → 商人(無料で3つ) → エリート → 休憩所 → ボス。
/// 報酬は雑魚がコモンだけ、エリートがアンコモンだけになる。
/// </summary>
public sealed partial class Game
{
    private const int DraftOffer = 10, DraftPicks = 3, Wares = 5, WarePicks = 3;

    private static readonly EnemyPlan[] BlitzFights = [Scenarios.Run[0], Scenarios.Run[1], Scenarios.Elite, Scenarios.Boss];

    private enum Ware { Upgrade, UpgradedCards, RandomUpgrades, Transform, Remove, TwoCards, RareCards, UpgradedRare }

    private sealed record Stall(Ware Ware, bool Used = false);

    private List<Stall> _stalls = [];
    private int _waresLeft;
    private Ware _ware;

    private static (string Name, string Text) Describe(Ware ware) => ware switch
    {
        Ware.Upgrade => ("鍛錬", "カードを1枚選んで強化する。"),
        Ware.UpgradedCards => ("磨いた技", "強化済みの3枚から1枚もらう。"),
        Ware.RandomUpgrades => ("荒稽古", "ランダムなカード2枚を強化する。"),
        Ware.Transform => ("変化", "カードを1枚選び、別のランダムなカードに変える。"),
        Ware.Remove => ("除去", "カードを1枚選び、デッキから取り除く。"),
        Ware.TwoCards => ("技の束", "3枚から1枚もらう。これを2回行う。"),
        Ware.RareCards => ("秘伝", "レアの中から1枚もらう。"),
        _ => ("秘伝の極み", "強化済みのランダムなレアを1枚もらう。"),
    };

    private void StartDraft()
    {
        _phase = "draft";
        _picksLeft = DraftPicks;
        _rewards = [.. Runs.Offer(_set.Rewards, _rng.Next, DraftOffer, rare: 5, uncommon: 40)
            .OrderBy(c => c.Rarity).Select(c => new SimCard(c))];
    }

    public void Draft(int index)
    {
        if (_phase != "draft" || index < 0 || index >= _rewards.Count) return;
        _deck.Add(_rewards[index]);
        _rewards.RemoveAt(index);
        if (--_picksLeft > 0) return;
        _notes.Add($"最初の3枚 {string.Join("、", _deck.TakeLast(DraftPicks).Select(CardText.Name))}");
        _phase = "battle";
        _battle = NewBattle();
    }

    /// <summary>1つのレア度だけから3枚。足りなければ、あるだけ出す。</summary>
    private List<SimCard> OfferOnly(SpecRarity rarity) =>
        [.. _rng.Shuffled(_set.Rewards.Where(c => c.Rarity == rarity)).Take(3).Select(c => new SimCard(c))];

    private void OpenShop()
    {
        _phase = "shop";
        _waresLeft = WarePicks;
        var left = Enum.GetValues<Ware>().ToList();
        _stalls = [];
        while (_stalls.Count < Wares)
        {
            // 本編と同じく、レアの品は半分の割合でしか並ばない
            var bag = left.SelectMany(w => Enumerable.Repeat(w, w is Ware.RareCards or Ware.UpgradedRare ? 1 : 2)).ToArray();
            var ware = bag[_rng.Next(bag.Length)];
            left.Remove(ware);
            _stalls.Add(new(ware));
        }
    }

    public void TakeWare(int index)
    {
        if (_phase != "shop" || index < 0 || index >= _stalls.Count || _stalls[index].Used) return;
        _ware = _stalls[index].Ware;
        if (_ware is Ware.Upgrade or Ware.Transform or Ware.Remove)
        {
            _phase = "pickDeck";
            return;
        }
        UseWare();
        switch (_ware)
        {
            case Ware.RandomUpgrades:
                foreach (var i in _rng.Shuffled(Enumerable.Range(0, _deck.Count).Where(i => !_deck[i].Upgraded)).Take(2)) Upgrade(i);
                break;
            case Ware.UpgradedRare:
                var rares = _set.Rewards.Where(c => c.Rarity == SpecRarity.Rare).ToArray();
                _deck.Add(new SimCard(rares[_rng.Next(rares.Length)], true));
                _notes.Add($"商人 {CardText.Name(_deck[^1])}をもらった");
                break;
            default:
                _phase = "reward";
                _picksLeft = _ware == Ware.TwoCards ? 2 : 1;
                OfferCards();
                return;
        }
        AfterWare();
    }

    private void UseWare()
    {
        _stalls[_stalls.FindIndex(s => s.Ware == _ware)] = new(_ware, true);
        _waresLeft--;
    }

    private void AfterWare()
    {
        if (_waresLeft > 0) _phase = "shop";
        else LeaveShop();
    }

    public void LeaveShop()
    {
        if (_phase is not ("shop" or "reward")) return;
        _stalls = [];
        NextFight();
    }

    /// <param name="index">デッキの中のカード。-1なら選ばずに商人へ戻る。</param>
    public void PickDeck(int index)
    {
        if (_phase != "pickDeck" || index >= _deck.Count) return;
        _phase = "shop";
        if (index < 0 || _ware == Ware.Upgrade && _deck[index].Upgraded) return;
        UseWare();
        var old = _deck[index];
        switch (_ware)
        {
            case Ware.Upgrade: Upgrade(index); break;
            case Ware.Remove:
                _deck.RemoveAt(index);
                _notes.Add($"商人 {CardText.Name(old)}を除去");
                break;
            case Ware.Transform:
                var others = _set.Rewards.Where(c => c != old.Spec).ToArray();
                _deck[index] = new SimCard(others[_rng.Next(others.Length)]);
                _notes.Add($"商人 {CardText.Name(old)}を{CardText.Name(_deck[index])}に変化");
                break;
        }
        AfterWare();
    }

    private void Upgrade(int index)
    {
        _notes.Add($"商人 {CardText.Name(_deck[index])}を強化");
        _deck[index] = _deck[index] with { Upgraded = true };
    }

    private JsonArray StallsJson() => Array(_stalls.Select(s => (JsonNode)new JsonObject
    {
        ["name"] = Describe(s.Ware).Name,
        ["text"] = Describe(s.Ware).Text,
        ["used"] = s.Used,
    }));
}
