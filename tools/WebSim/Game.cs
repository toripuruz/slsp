using System.Text.Json.Nodes;
using TwinDragons.Rules;
using TwinDragons.Simulator;

namespace TwinDragons.Web;

/// <summary>
/// 1回の挑戦。ブリッツは Blitz.cs。連戦はカードを増やしながら5戦(戦闘の後は回復せず、休憩所で回復か強化を選ぶ)、練習は決まったデッキで1戦。
/// 同じ乱数の種と同じ操作からは必ず同じ結果になるので、画面側は操作だけを保存して続きから再開できる。
/// </summary>
public sealed partial class Game
{
    private readonly CardSet _set;
    private readonly string _mode; // run, blitz, practice
    private bool IsBlitz => _mode == "blitz";
    private readonly EnemyPlan[] _enemies;
    private readonly List<SimCard> _deck;
    private readonly SimRandom _rng;
    private readonly Stack<Battle> _undo = new();
    private readonly List<string> _notes = [];
    private Battle _battle;
    private int _fight;
    private int _hp = Balance.StartingHp;
    private List<SimCard> _rewards = [];
    private int _picksLeft;
    private string _phase = "battle"; // battle, reward, rest, won, lost。ブリッツでは draft, shop, pickDeck も

    public Game(CardSet set, string deck, string enemy, int seed)
    {
        _set = set;
        _mode = deck switch { "" => "run", "blitz" => "blitz", _ => "practice" };
        _rng = new SimRandom((ulong)seed);
        var added = _mode != "practice" ? [] : set.Decks.First(d => d.Name == deck).Added;
        _deck = [.. set.StartingDeck.Concat(added).Select(s => new SimCard(s))];
        _enemies = IsBlitz ? BlitzFights : _mode == "run" ? Scenarios.Run : [Scenarios.Enemies.First(e => e.Name == enemy)];
        _battle = NewBattle();
        if (IsBlitz) StartDraft();
    }

    private bool IsKata => _set == CardSet.Kata;
    private bool IsDuo => _set == CardSet.Duo;

    private Battle NewBattle() => _set.NewBattle(_enemies[_fight], _deck, _hp, _rng.Next(int.MaxValue));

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
        _battle.EndTurn();
        if (_battle.Won) FinishFight(); // 妹の一撃で倒した時
        else if (_battle.Lost) Lose();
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
        _picksLeft = IsBlitz ? 1 : Runs.PicksPerWin;
        _phase = "reward";
        OfferCards();
    }

    private void OfferCards() =>
        _rewards = !IsBlitz ? [.. Runs.Offer(_set.Rewards, _rng.Next).Select(c => new SimCard(c))]
            : _stalls.Count == 0 ? OfferOnly(_fight == 2 ? SpecRarity.Uncommon : SpecRarity.Common)
            : _ware == Ware.RareCards ? OfferOnly(SpecRarity.Rare)
            : [.. Runs.Offer(_set.Rewards, _rng.Next, rare: 10, uncommon: 50).Select(c => new SimCard(c, _ware == Ware.UpgradedCards))];

    private void Note(string result) => _notes.Add(
        $"{_enemies[_fight].Name} {result} {_battle.Turn}ターン 残りHP{Math.Max(0, _battle.Hp)} "
        + (IsDuo ? $"交代{_battle.CrossTotal} 放った時のため平均{(double)_battle.ReleasedCharge / Math.Max(1, _battle.CrossTotal):F1} 妹の一撃{Amount(DuoCards.SisterBlow)} 兄の守り{Amount(DuoCards.BrotherGuard)} 破滅{_battle.EnemyDoom} 自分の破滅{_battle.OwnDoom}"
            : IsKata ? $"交差{_battle.CrossTotal} 重ね{_battle.RepeatCount} 型の種類は平均{(double)(_battle.KindTotal + (_battle.Lost ? 0 : _battle.KataKinds)) / _battle.Turn:F1}" :
            $"当てた回数{_battle.HitTotal} 発勁{_battle.HakkeiCount} 交差{_battle.CrossTotal} 得た気{_battle.KiGained} 使った気{_battle.KiSpent}"));

    private int Amount(PowerSpec power) => _battle.Powers.FirstOrDefault(p => p.Spec == power)?.Amount ?? 0;

    /// <param name="index">もらうカード。-1なら何ももらわない。</param>
    public void TakeReward(int index)
    {
        if (_phase != "reward" || index >= _rewards.Count) return;
        if (index >= 0) _deck.Add(_rewards[index]);
        if (--_picksLeft > 0) OfferCards();
        else if (_stalls.Count > 0) AfterWare();
        else if (IsBlitz && _fight == 1) OpenShop();
        else if (IsBlitz ? _fight == 2 : Runs.HasRestBefore(_fight + 1)) _phase = "rest";
        else NextFight();
    }

    public void Rest()
    {
        if (_phase != "rest") return;
        _notes.Add($"休憩所 回復 HP{_hp}→{Math.Min(Balance.StartingHp, _hp + Runs.RestHeal)}");
        _hp = Math.Min(Balance.StartingHp, _hp + Runs.RestHeal);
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
            ["set"] = _set.Name,
            ["lastColor"] = IsKata ? b.Cross.LastColor?.ToString().ToLowerInvariant() : null,
            ["front"] = b.Front?.ToString().ToLowerInvariant(),
            ["charge"] = b.Charge,
            ["blow"] = Amount(DuoCards.SisterBlow) * (1 + b.Charge),
            ["guard"] = Amount(DuoCards.BrotherGuard) * (1 + b.Charge),
            ["full"] = b.Charge >= DuoCards.FullCharge,
            ["guardDooms"] = b.Charge >= DuoCards.FullCharge || Amount(DuoCards.Clarity.Power!) > 0,
            ["both"] = Amount(DuoCards.Unison.Power!) > 0,
            ["mode"] = _mode,
            ["wares"] = StallsJson(),
            ["waresLeft"] = _waresLeft,
            ["wareName"] = Describe(_ware).Name,
            ["wareText"] = Describe(_ware).Text,
            ["wareUpgrades"] = _ware == Ware.Upgrade,
            ["kata"] = IsKata ? Array(Enum.GetValues<Kata>().Select(k => (JsonNode)new JsonObject { ["name"] = CardText.KataName(k), ["count"] = b.KataCount(k), ["stance"] = b.LastKata == k })) : null,
            ["picksLeft"] = _picksLeft,
            ["restHeal"] = Math.Min(Runs.RestHeal, Balance.StartingHp - _hp),
            ["fight"] = _fight,
            ["fights"] = _enemies.Length,
            ["turn"] = b.Turn,
            ["maxHp"] = Balance.StartingHp,
            ["hp"] = Math.Max(0, _phase is not ("battle" or "won" or "lost") ? _hp : b.Hp),
            ["block"] = b.Block,
            ["ownDoom"] = b.OwnDoom,
            ["doomed"] = b.IsDoomed,
            ["energy"] = b.Energy,
            ["maxEnergy"] = Battle.EnergyPerTurn,
            ["red"] = b.Red,
            ["blue"] = b.Blue,
            ["kiCap"] = Balance.KiCap,
            ["powers"] = Array([
                .. Debuff("自分の破滅", b.OwnDoom, "自分のターンの終わりに、自分のHPが破滅以下なら倒れる。戦闘が終わると消える。"),
                .. Debuff("敵の破滅", b.EnemyDoom, "敵のターンの終わりに、敵のHPが破滅以下なら倒れる。破滅は減らずに積み重なる。"),
                .. Debuff("敵の弱体", b.EnemyVulnerable, "敵が受けるアタックのダメージが1.5倍になる。数字は残りターン。"),
                .. Debuff("敵の脱力", b.EnemyWeak, "敵のアタックのダメージが0.75倍になる。数字は残りターン。"),
                .. b.Powers.Where(p => !CardSet.Duo.Relic.Any(r => r.Spec == p.Spec)).Select(p => Power(p, _set))]),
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
                ["doom"] = b.EnemyDoom,
                ["damage"] = damage,
                ["hits"] = hits,
            },
            ["hand"] = Array(b.Hand.Select(c => Card(c, b, IsDuo))),
            ["deck"] = Array(_deck.Select(c => Card(c, duo: IsDuo))),
            ["rewards"] = Array(_rewards.Select(c => Card(c, duo: IsDuo, deckExtra: DeckExtra(c)))),
            ["added"] = Names(_deck.Select(c => c.Spec), _set.StartingDeck),
            ["removed"] = Names(_set.StartingDeck, _deck.Select(c => c.Spec)),
            ["notes"] = Array(_notes.Select(n => (JsonNode)n)),
        }.ToJsonString();
    }

    /// <summary>allのうち、exceptにない分のカード名。同じカードは枚数で数える。</summary>
    private static JsonArray Names(IEnumerable<CardSpec> all, IEnumerable<CardSpec> except)
    {
        var rest = all.ToList();
        foreach (var spec in except) rest.Remove(spec);
        return Array(rest.Select(s => (JsonNode)CardText.Name(new SimCard(s))));
    }

    private static JsonArray Array(IEnumerable<JsonNode> items) => new([.. items]);

    private static JsonNode[] Debuff(string name, int amount, string text) => amount == 0 ? [] :
        [new JsonObject { ["name"] = name, ["type"] = "neutral", ["amount"] = amount, ["text"] = text }];

    private static JsonNode Power(SimPower p, CardSet set)
    {
        var card = set.All.FirstOrDefault(c => c.Power == p.Spec);
        var text = CardText.PowerDescription(p);
        if (card == Balance.EndlessCombo) text += $"（今{p.Counter}回）";
        return new JsonObject
        {
            ["name"] = CardText.PowerName(p),
            ["type"] = (card?.Type ?? (p.Spec == Balance.RisingViolet || p.Spec == KataCards.Pendant ? DragonType.Purple : DragonType.Red)).ToString().ToLowerInvariant(),
            ["amount"] = p.Amount,
            ["text"] = text,
        };
    }

    /// <summary>その版の全カード。カード一覧に使う。</summary>
    public static string CardsJson(CardSet set) => Array(set.All.Select(s => Card(new SimCard(s), duo: set == CardSet.Duo))).ToJsonString();

    /// <summary>デッキの中身で伸びるカードを、今もらった場合に上乗せされる量。</summary>
    private int DeckExtra(SimCard c) => !c.Spec.Vars.ContainsKey(V.PerDeck) ? 0
        : _set.NewBattle(Scenarios.Mob, [.. _deck, c], _hp, 0).Extra(c);

    private static JsonNode Card(SimCard c, Battle? b = null, bool duo = false, int deckExtra = 0) => new JsonObject
    {
        ["name"] = CardText.Name(c),
        ["type"] = c.Spec.Type.ToString().ToLowerInvariant(),
        ["owner"] = duo && c.Spec.Type != DragonType.Neutral ? CardText.OwnerName(c.Spec.Type) : null,
        ["typeName"] = CardText.TypeName(c.Spec.Type) + (duo && c.Spec.Type != DragonType.Neutral ? $" ・ {CardText.OwnerName(c.Spec.Type)}" : "") + (c.Spec.Kata is { } kata ? $" ・ {CardText.KataName(kata)}の型" : c.Spec.InheritsKata ? " ・ 直前の型" : ""),
        ["kata"] = (b?.KataOf(c) ?? c.Spec.Kata) is { } k ? CardText.KataName(k) : c.Spec.InheritsKata ? "継" : null,
        ["inherits"] = c.Spec.InheritsKata,
        ["attack"] = c.Spec.Kind == SpecKind.Attack,
        ["cost"] = c.Spec.CostsAll ? "X" : b?.CostOf(c) ?? c.Cost,
        ["redCost"] = c.Spec.RedCost,
        ["blueCost"] = c.Spec.BlueCost,
        ["line"] = CardText.Line(c),
        ["text"] = CardText.Description(c)
            + (b?.Extra(c) is > 0 and var extra ? $"（今+{extra}）" : "")
            + (deckExtra > 0 ? $"（今のデッキなら+{deckExtra}）" : "")
            + (b != null && c.Spec.Extra == null && c.Spec.Vars.ContainsKey(V.PerCross) ? $"（今+{c.Var(V.PerCross) * b.Cross.Total}）" : "")
            + (b != null && c.Spec.Vars.ContainsKey(V.PerPurple) ? $"（今+{c.Var(V.PerPurple) * b.Cross.Purples}）" : ""),
        ["tags"] = (c.Spec.Kind == SpecKind.Power ? " ・ パワー" : "") + (c.Spec.Retain ? " ・ 保留" : "") + (c.Spec.Exhaust ? " ・ 廃棄" : "") + (c.Spec.MultiplayerOnly ? " ・ 協力プレイ用" : ""),
        ["rare"] = c.Spec.Rarity.ToString().ToLowerInvariant(),
        ["multi"] = c.Spec.MultiplayerOnly,
        ["upgraded"] = c.Upgraded,
        ["upgradedText"] = c.Upgraded ? null : CardText.Description(c with { Upgraded = true }),
        ["upgradedCost"] = c.Spec.CostsAll ? "X" : (c with { Upgraded = true }).Cost,
        ["summary"] = Summary(c, (b?.Extra(c) ?? 0) + (duo && b != null && c.Spec.Kind == SpecKind.Attack ? b.AttackBonus(c) : 0), duo),
        ["canPlay"] = b?.CanPlay(c) ?? false,
        ["primed"] = b != null && b.IsPrimed(c),
    };

    /// <summary>手札の小さな札に出す、一番大事な数字。</summary>
    private static string Summary(SimCard c, int extra, bool duo)
    {
        var has = c.Spec.Vars.ContainsKey;
        if (c.Spec.CostsAll) return $"{c.Var(V.Damage) + extra}×X";
        if (has(V.Damage)) return c.Var(V.Damage) + extra + (has(V.Hits) ? $"×{c.Var(V.Hits)}" : "");
        if (has(V.Block) && c.Var(V.Block) > 0) return "盾" + (c.Var(V.Block) + extra) + (has(V.Hits) ? $"×{c.Var(V.Hits)}" : "");
        if (has(V.Force)) return (duo ? "活力" : "剛勁") + c.Var(V.Force);
        if (has(V.Doom) || c.Spec == DuoCards.HiddenPoint) return "滅" + ((has(V.Doom) ? c.Var(V.Doom) : 0) + extra);
        if (duo && c.Spec.Kind == SpecKind.Attack) return extra.ToString();
        if (has(V.Charge)) return "ため+" + c.Var(V.Charge);
        if (c.Spec.Kind == SpecKind.Power) return "パワー";
        if (has(V.Energy)) return $"力+{c.Var(V.Energy)}";
        if (has(V.Draw)) return $"{c.Var(V.Draw)}枚引く";
        return has(V.RedKi) ? "気" : "";
    }
}
