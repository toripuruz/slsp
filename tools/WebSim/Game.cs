using System.Text.Json.Nodes;
using TwinDragons.Rules;
using TwinDragons.Simulator;

namespace TwinDragons.Web;

/// <summary>
/// 1回の挑戦。連戦はカードを増やしながら5戦(戦闘の後は回復せず、休憩所で回復か強化を選ぶ)、練習は決まったデッキで1戦。
/// 同じ乱数の種と同じ操作からは必ず同じ結果になるので、画面側は操作だけを保存して続きから再開できる。
/// </summary>
public sealed class Game
{
    private static readonly EnemyPlan[] RunEnemies =
    [
        Scenarios.Mob,
        Scenarios.Mob with { Hp = 58, Attacks = [(5, 2), (12, 1), (0, 0)] },
        Scenarios.Elite,
        Scenarios.Mob with { Hp = 72, Attacks = [(4, 3), (13, 1), (9, 1)], Ramp = 1 },
        Scenarios.Boss,
    ];
    /// <summary>本編の休憩所と同じく、最大HPの30%。</summary>
    private const int RestHeal = Balance.StartingHp * 30 / 100;
    /// <summary>この番号の戦闘の前に休憩所がある。エリートとボスの直前。</summary>
    private static readonly int[] RestBefore = [2, 4];
    /// <summary>1勝ごとにカードを選ぶ回数。5戦でボス前のデッキに近づけるため、本編より多い。</summary>
    private const int PicksPerWin = 2;

    private readonly bool _isRun;
    private readonly EnemyPlan[] _enemies;
    private readonly List<SimCard> _deck;
    private readonly SimRandom _rng;
    private readonly Stack<Battle> _undo = new();
    private readonly List<string> _notes = [];
    private Battle _battle;
    private int _fight;
    private int _hp = Balance.StartingHp;
    private List<CardSpec> _rewards = [];
    private int _picksLeft;
    private string _phase = "battle"; // battle, reward, rest, won, lost

    public Game(string deck, string enemy, int seed)
    {
        _isRun = deck == "";
        _rng = new SimRandom((ulong)seed);
        var added = _isRun ? [] : Scenarios.Decks.First(d => d.Name == deck).Added;
        _deck = [.. Balance.StartingDeck.Concat(added).Select(s => new SimCard(s))];
        _enemies = _isRun ? RunEnemies : [Scenarios.Enemies.First(e => e.Name == enemy)];
        _battle = NewBattle();
    }

    private Battle NewBattle() => new(_enemies[_fight], _deck, _hp, Balance.PendantKi, _rng.Next(int.MaxValue));

    public void Play(int index)
    {
        if (_phase != "battle" || index < 0 || index >= _battle.Hand.Count || !_battle.CanPlay(_battle.Hand[index])) return;
        var before = _battle.Clone();
        _battle.Play(index);
        // 引いたカードを見た後は戻せない
        if (_battle.CardsDrawnByEffects > before.CardsDrawnByEffects) _undo.Clear();
        else _undo.Push(before);
        if (_battle.Won) FinishFight();
        else if (_battle.Lost) Lose(); // HPを失うカードで力尽きた時
    }

    public void EndTurn()
    {
        if (_phase != "battle") return;
        _undo.Clear(); // 次の手札を見た後は戻せない
        _battle.LastHits = [];
        _battle.EndTurn();
        if (_battle.Lost) Lose();
    }

    private void Lose()
    {
        _undo.Clear();
        Note("負け");
        _phase = "lost";
    }

    public void Undo()
    {
        if (_phase == "battle" && _undo.TryPop(out var previous)) _battle = previous;
    }

    private void FinishFight()
    {
        _undo.Clear();
        Note("勝ち");
        _hp = _battle.Hp;
        if (_fight == _enemies.Length - 1)
        {
            _phase = "won";
            return;
        }
        _picksLeft = PicksPerWin;
        _phase = "reward";
        OfferCards();
    }

    private void OfferCards() =>
        _rewards = [.. _rng.Shuffled(Balance.All.Where(s => s.Rarity != SpecRarity.Basic)).Take(3)];

    private void Note(string result) => _notes.Add(
        $"{_enemies[_fight].Name} {result} {_battle.Turn}ターン 残りHP{Math.Max(0, _battle.Hp)} "
        + $"当てた回数{_battle.HitTotal} 発勁{_battle.HakkeiCount} 交差{_battle.CrossTotal} 得た気{_battle.KiGained} 使った気{_battle.KiSpent}");

    /// <param name="index">もらうカード。-1なら何ももらわない。</param>
    public void TakeReward(int index)
    {
        if (_phase != "reward" || index >= _rewards.Count) return;
        if (index >= 0) _deck.Add(new SimCard(_rewards[index]));
        if (--_picksLeft > 0) OfferCards();
        else if (RestBefore.Contains(_fight + 1)) _phase = "rest";
        else NextFight();
    }

    public void Rest()
    {
        if (_phase != "rest") return;
        _notes.Add($"休憩所 回復 HP{_hp}→{Math.Min(Balance.StartingHp, _hp + RestHeal)}");
        _hp = Math.Min(Balance.StartingHp, _hp + RestHeal);
        NextFight();
    }

    public void UpgradeCard(int index)
    {
        if (_phase != "rest" || index < 0 || index >= _deck.Count || _deck[index].Upgraded) return;
        _notes.Add($"休憩所 {CardText.Name(_deck[index])}を強化 HP{_hp}");
        _deck[index] = _deck[index] with { Upgraded = true };
        NextFight();
    }

    private void NextFight()
    {
        _fight++;
        _phase = "battle";
        _battle = NewBattle();
    }

    public string ToJson()
    {
        var b = _battle;
        var (damage, hits) = b.EnemyAttack;
        return new JsonObject
        {
            ["phase"] = _phase,
            ["isRun"] = _isRun,
            ["picksLeft"] = _picksLeft,
            ["restHeal"] = Math.Min(RestHeal, Balance.StartingHp - _hp),
            ["fight"] = _fight,
            ["fights"] = _enemies.Length,
            ["turn"] = b.Turn,
            ["maxHp"] = Balance.StartingHp,
            ["hp"] = Math.Max(0, _phase is "reward" or "rest" ? _hp : b.Hp),
            ["block"] = b.Block,
            ["energy"] = b.Energy,
            ["maxEnergy"] = Battle.EnergyPerTurn,
            ["red"] = b.Red,
            ["blue"] = b.Blue,
            ["kiCap"] = Balance.KiCap,
            ["powers"] = Array([
                .. Debuff("敵の弱体", b.EnemyVulnerable, "敵が受けるアタックのダメージが1.5倍になる。数字は残りターン。"),
                .. Debuff("敵の脱力", b.EnemyWeak, "敵のアタックのダメージが0.75倍になる。数字は残りターン。"),
                .. b.Powers.Select(Power)]),
            ["crossings"] = b.Cross.CountOn(b.Turn),
            ["draw"] = b.Draw.Count,
            ["discard"] = b.Discard.Count,
            ["hits"] = Array(b.LastHits.Select(h => (JsonNode)h)),
            ["canUndo"] = _undo.Count > 0,
            ["enemy"] = new JsonObject
            {
                ["name"] = b.Enemy.Name,
                ["hp"] = Math.Max(0, b.EnemyHp),
                ["maxHp"] = b.Enemy.Hp,
                ["damage"] = damage,
                ["hits"] = hits,
            },
            ["hand"] = Array(b.Hand.Select(c => Card(c, b))),
            ["deck"] = Array(_deck.Select(c => Card(c))),
            ["rewards"] = Array(_rewards.Select(s => Card(new SimCard(s)))),
            ["notes"] = Array(_notes.Select(n => (JsonNode)n)),
        }.ToJsonString();
    }

    private static JsonArray Array(IEnumerable<JsonNode> items) => new([.. items]);

    private static JsonNode[] Debuff(string name, int amount, string text) => amount == 0 ? [] :
        [new JsonObject { ["name"] = name, ["type"] = "neutral", ["amount"] = amount, ["text"] = text }];

    private static JsonNode Power(SimPower p)
    {
        var card = Balance.All.FirstOrDefault(c => c.Power == p.Spec);
        var text = CardText.PowerDescription(p);
        if (card == Balance.EndlessCombo) text += $"（今{p.Counter}回）";
        return new JsonObject
        {
            ["name"] = CardText.PowerName(p),
            ["type"] = (card?.Type ?? (p.Spec == Balance.RisingViolet ? DragonType.Purple : DragonType.Red)).ToString().ToLowerInvariant(),
            ["amount"] = p.Amount,
            ["text"] = text,
        };
    }

    private static JsonNode Card(SimCard c, Battle? b = null) => new JsonObject
    {
        ["name"] = CardText.Name(c),
        ["type"] = c.Spec.Type.ToString().ToLowerInvariant(),
        ["typeName"] = CardText.TypeName(c.Spec.Type),
        ["attack"] = c.Spec.Kind == SpecKind.Attack,
        ["cost"] = c.Cost,
        ["redCost"] = c.Spec.RedCost,
        ["blueCost"] = c.Spec.BlueCost,
        ["text"] = CardText.Description(c)
            + (b != null && c.Spec.Vars.ContainsKey(V.PerCross) ? $"（今+{c.Var(V.PerCross) * b.Cross.Total}）" : ""),
        ["tags"] = (c.Spec.Kind == SpecKind.Power ? " ・ パワー" : "") + (c.Spec.Retain ? " ・ 保留" : "") + (c.Spec.Exhaust ? " ・ 廃棄" : ""),
        ["rare"] = c.Spec.Rarity.ToString().ToLowerInvariant(),
        ["upgraded"] = c.Upgraded,
        ["upgradedText"] = c.Upgraded ? null : CardText.Description(c with { Upgraded = true }),
        ["summary"] = Summary(c),
        ["canPlay"] = b?.CanPlay(c) ?? false,
        ["primed"] = b != null && b.IsPrimed(c),
    };

    /// <summary>手札の小さな札に出す、一番大事な数字。</summary>
    private static string Summary(SimCard c)
    {
        var has = c.Spec.Vars.ContainsKey;
        if (has(V.Damage)) return c.Var(V.Damage) + (has(V.Hits) ? $"×{c.Var(V.Hits)}" : "");
        if (has(V.Block) && c.Var(V.Block) > 0) return "盾" + c.Var(V.Block) + (has(V.Hits) ? $"×{c.Var(V.Hits)}" : "");
        if (has(V.Force)) return "剛勁" + c.Var(V.Force);
        if (c.Spec.Kind == SpecKind.Power) return "パワー";
        if (has(V.Energy)) return $"力+{c.Var(V.Energy)}";
        if (has(V.Draw)) return $"{c.Var(V.Draw)}枚引く";
        return has(V.RedKi) ? "気" : "";
    }
}
