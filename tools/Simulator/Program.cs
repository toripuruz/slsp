using System.Text;
using TwinDragons.Rules;
using TwinDragons.Simulator;

Console.OutputEncoding = Encoding.UTF8;

// 最初に「型」か「気」と付けると、前に試した版で動かす。他の部品が読み込まれる前に決める
CardSet.Current = CardSet.Duo;
if (args.FirstOrDefault() is "型" or "気" or "兄妹")
{
    CardSet.Current = CardSet.Named(args[0] + "の版");
    args = args[1..];
}

var enemies = Scenarios.Enemies;
var decks = CardSet.Current.Decks;

int Number(int at, int or) => args.Length > at ? int.Parse(args[at]) : or;

switch (args.FirstOrDefault())
{
    case "play": Play(Pick(decks, 1, d => d.Name), Pick(enemies, 2, e => e.Name)); break;
    case "balance" or null: ShowBalance(Number(1, 1000)); break;
    case "cards": ShowCards(Number(1, 1000)); break;
    case "runs": ShowRuns(Number(1, 3000)); break;
    case "lean": ShowLean(Number(1, 1500)); break;
    case "rust": ExportRust(args[1]); break;
    case "scale": ShowScale(Number(1, 1500)); break;
    case "duel": ShowDuel(Number(1, 2000)); break;
    case "train": Trainer.LoadOrTrain(again: true); break;
    default:
        Console.WriteLine("""
            使い方(先頭に「型」か「気」を付けると、前に試した版になる。例: 型 runs):
              balance [戦闘数]   3つの軸のデッキを比べる
              cards [デッキ数]   カードごとの強さと、AIが選ぶ割合を比べる
              runs [回数]        連戦を通しで遊ばせる
              lean [戦闘数]      1つの軸に寄せるほど強くなるか確かめる
              scale [戦闘数]     ターンが進むほどダメージが伸びるか確かめる
              duel [戦闘数]      AIの強さと速さを確かめる
              rust [出力先]      本家を模した環境(tools/FullRun)で使う数値の表を書き出す
              train              AIを育て直す(カードの効果の書き方だけを変えた時に使う)
              play [初期|赤龍|青龍|紫龍] [雑魚|エリート|ボス]  自分で戦う
            """);
        return 1;
}
return 0;

T Pick<T>(T[] items, int arg, Func<T, string> name)
{
    if (args.Length <= arg) return items[0];
    var i = Array.FindIndex(items, x => name(x) == args[arg]);
    if (i >= 0) return items[i];
    Console.Error.WriteLine($"{args[arg]} はありません。選べるもの: {string.Join("、", items.Select(name))}");
    Environment.Exit(1);
    throw new InvalidOperationException();
}

Battle NewBattle(CardSpec[] added, EnemyPlan enemy, int seed, bool upgraded = false) => CardSet.Current.NewBattle(
    enemy, CardSet.Current.StartingDeck.Concat(added).Select(s => new SimCard(s, upgraded)), Balance.StartingHp, seed);

void ShowBalance(int fights)
{
    var net = Trainer.LoadOrTrain();
    Console.WriteLine($"各{fights}戦をAIが自動プレイ。初期デッキに、その軸のカードを8枚足した場合の比較です。");
    foreach (var upgraded in new[] { false, true })
    {
        Console.WriteLine();
        Console.WriteLine(upgraded ? "■ 全カード強化後" : "■ 強化なし");
        Console.WriteLine("敵\tデッキ\t勝率\t平均ターン\t平均で失うHP");
        foreach (var enemy in enemies)
        foreach (var (name, added) in decks)
        {
            // 同じ番号の戦闘は同じ乱数を使い、デッキ同士を公平に比べる
            var results = Fight(net, fights, seed => NewBattle(added, enemy, seed, upgraded));
            Console.WriteLine($"{enemy.Name}\t{name}\t{results.Average(r => r.Won ? 1 : 0):P0}\t"
                + $"{results.Average(r => r.Turns):F1}\t{results.Average(r => Balance.StartingHp - r.HpLeft):F1}");
        }
    }
}

(bool Won, int Turns, int HpLeft)[] Fight(ValueNet net, int fights, Func<int, Battle> battle)
{
    var results = new (bool, int, int)[fights];
    Parallel.For(0, fights, () => new Brain(net), (i, _, brain) => { results[i] = brain.Run(battle(i), i); return brain; }, _ => { });
    return results;
}

void ShowRuns(int count)
{
    var rs = Runs.PlayMany(Trainer.LoadOrTrain(), count);
    Console.WriteLine($"制覇 {rs.Average(r => r.Won ? 1.0 : 0):P1}  ボス到達 {rs.Average(r => r.Fights >= 4 ? 1.0 : 0):P1}");
    Console.WriteLine($"各戦闘後の平均HP {string.Join(" → ", Enumerable.Range(0, 5).Select(i => rs.Where(r => r.HpAfter.Count > i).Select(r => (double)r.HpAfter[i]).DefaultIfEmpty().Average().ToString("F0")))}");
    Console.WriteLine($"休憩所で強化を選んだ割合 {rs.Sum(r => (double)r.Smiths) / rs.Sum(r => r.Rests + r.Smiths):P0}  1回の挑戦で取ったカード {rs.Average(r => r.Picks.Count(p => p.Taken != null)):F1}枚");
    Console.WriteLine();
    Console.WriteLine("ボス前のデッキの軸(4枚以上ある型)\t回数\tボス勝率");
    var reached = rs.Where(r => r.Fights >= 4).ToArray();
    foreach (var group in reached.GroupBy(Axis).OrderBy(g => g.Key))
        Console.WriteLine($"{group.Key}\t{group.Count()}\t{group.Average(r => r.Won ? 1.0 : 0):P0}");

    static string Axis(Runs.Result r)
    {
        var top = r.Picks.Where(p => p.Taken != null).GroupBy(p => p.Taken!.Type).Where(g => g.Key != DragonType.Neutral)
            .OrderByDescending(g => g.Count()).FirstOrDefault();
        return top?.Count() >= 4 ? CardText.TypeName(top.Key) : "混ぜたデッキ";
    }
}

// AIが連戦で作ったデッキに1枚足して、同じボスともう一度戦わせる
void ShowCards(int count)
{
    var net = Trainer.LoadOrTrain();
    var rs = Runs.PlayMany(net, count * 4);
    var picks = rs.SelectMany(r => r.Picks).ToArray();
    var bases = rs.Where(r => r.HpAfter.Count >= 4).Take(count).ToArray();
    var boss = Scenarios.Boss with { Hp = Scenarios.Boss.Hp * 13 / 10 }; // 勝って当たり前だと差が出ないので、強くしておく
    (double Win, double Score) Measure(Func<int, Battle> battle)
    {
        var results = Fight(net, bases.Length, battle);
        return (results.Average(r => r.Won ? 1.0 : 0), results.Average(r => Brain.Outcome(r.Won, r.HpLeft)));
    }
    (double Win, double Score) InRuns(params CardSpec[] extra) => Measure(i => CardSet.Current.NewBattle(boss,
        [.. bases[i].Deck, .. extra.Select(c => new SimCard(c))],
        Math.Min(Balance.StartingHp, bases[i].HpAfter[3] + Runs.RestHeal), i));
    double InAxis(CardSpec[] axis, params CardSpec[] extra) => Measure(i => NewBattle([.. axis, .. extra], boss, i, false)).Score;
    static string Signed(double v) => Math.Round(100 * v, 1).ToString("+0.0;-0.0;0.0");

    var (win0, score0) = InRuns();
    var axes = decks.Skip(1).ToDictionary(d => d.Name, d => (Cards: d.Added, Base: InAxis(d.Added)));
    Console.WriteLine($"HPを3割増やしたボスとの戦闘で、1枚足した時の差。{bases.Length}戦ずつ。");
    Console.WriteLine($"「連戦」はAIが連戦で作ったデッキ(足す前の勝率{win0:P1})、「軸」はその型だけを8枚足したデッキに加えた場合です。");
    Console.WriteLine("敵が1体だけなので、全体攻撃は実際より低く出ます。");
    Console.WriteLine("カード\t型\tレア度\t連戦での点の差(100点満点)\t連戦での勝率の差\t軸での点の差\t出た時にAIが選んだ割合");
    foreach (var (card, (win, score)) in Runs.Rewards.Select(c => (c, InRuns(c))).OrderByDescending(x => x.Item2.Score))
    {
        var type = CardText.TypeName(card.Type);
        var inAxis = axes.TryGetValue(type, out var axis) ? Signed(InAxis(axis.Cards, card) - axis.Base) : "";
        Console.WriteLine($"{CardText.Name(new SimCard(card))}\t{type}\t{card.Rarity}\t{Signed(score - score0)}\t{Signed(win - win0)}\t{inAxis}\t"
            + $"{picks.Where(p => p.Offered.Contains(card)).Average(p => p.Taken == card ? 1.0 : 0):P0}");
    }
}

// 報酬カードを8枚足したデッキで、そのうち何枚をその軸にするかだけを変える
void ShowLean(int fights)
{
    var net = Trainer.LoadOrTrain();
    var boss = Scenarios.Boss with { Hp = Scenarios.Boss.Hp * 13 / 10 };
    int[] counts = [0, 2, 4, 6, 8];
    Console.WriteLine($"適当に選んだ報酬カード8枚のうち、その軸の枚数ごとの点(100点満点)と勝率。HPを3割増やしたボスと{fights}戦ずつ。");
    Console.WriteLine("軸\t" + string.Join("\t", counts.Select(n => $"{n}枚")));
    foreach (var type in new[] { DragonType.Red, DragonType.Blue, DragonType.Purple })
    {
        var inside = Runs.Rewards.Where(c => c.Type == type).ToArray();
        var outside = Runs.Rewards.Where(c => c.Type != type).ToArray();
        Console.WriteLine(CardText.TypeName(type) + "\t" + string.Join("\t", counts.Select(n =>
        {
            var results = Fight(net, fights, i =>
            {
                var r = new Random(i);
                var added = Enumerable.Range(0, 8).Select(j => (j < n ? inside : outside) is var pool ? pool[r.Next(pool.Length)] : null!);
                return NewBattle([.. added], boss, i, false);
            });
            return $"{100 * results.Average(r => Brain.Outcome(r.Won, r.HpLeft)):F1} ({results.Average(r => r.Won ? 1.0 : 0):P0})";
        })));
    }
}

// 長い戦闘で、ターンごとに与えたダメージの平均。伸びるカードがあるデッキは右に行くほど大きくなる
void ShowScale(int fights)
{
    var net = Trainer.LoadOrTrain();
    var boss = Scenarios.Boss with { Hp = Scenarios.Boss.Hp * 3 / 2 };
    const int turns = 10;
    Console.WriteLine($"HPを1.5倍にしたボスとの戦闘で、ターンごとに与えたダメージの平均。初期デッキにその軸の8枚を足し、{fights}戦ずつ。最後のターンは含めない。");
    Console.WriteLine("デッキ\t" + string.Join("\t", Enumerable.Range(1, turns).Select(t => $"{t}")) + "\t後半/前半" + (CardSet.Current.HasFront ? "\t1ターンの交代\t放った時のため" : ""));
    foreach (var (name, added) in decks)
    {
        int ends = 0, switches = 0, charge = 0;
        var sums = new double[fights, turns];
        var reached = new int[fights];
        Parallel.For(0, fights, () => new Brain(net), (i, _, brain) =>
        {
            var hp = boss.Hp;
            var battle = NewBattle(added, boss, i, false);
            brain.Run(battle, i, leaf =>
            {
                var turn = leaf.Turn - 2; // 終えた後の局面なので、1つ先のターンになっている
                if (turn < turns) sums[i, turn] = hp - leaf.EnemyHp;
                hp = leaf.EnemyHp;
                reached[i] = Math.Min(turns, turn + 1);
            });
            Interlocked.Add(ref ends, battle.Turn);
            Interlocked.Add(ref switches, battle.CrossTotal);
            Interlocked.Add(ref charge, battle.ReleasedCharge);
            return brain;
        }, _ => { });
        double On(int turn) => Enumerable.Range(0, fights).Where(i => reached[i] > turn).Select(i => sums[i, turn]).DefaultIfEmpty(double.NaN).Average();
        var by = Enumerable.Range(0, turns).Select(On).ToArray();
        // 1ターン目は手札を整えるだけになりやすいので除く
        Console.WriteLine($"{name}\t{string.Join("\t", by.Select(v => v.ToString("F1")))}\t{by[5..9].Average() / by[1..5].Average():F2}{(CardSet.Current.HasFront ? $"\t{(double)switches / ends:F1}\t{(double)charge / Math.Max(1, switches):F1}" : "")}");
    }
}

// 数値を二重に管理しないよう、Rust版の表はBalance.csから作る
void ExportRust(string folder)
{
    static string Snake(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(?<!^)([A-Z])", "_$1");
    static string Id(CardSpec c) => "Td" + c.Name.Replace("TwinDragons", "");
    static string Upper(CardSpec c) => Snake(Id(c)).ToUpperInvariant();
    static string Change(CardSpec c, string v) => c.Vars.TryGetValue(v, out var n) && n.Delta != 0 ? $"Some({n.Upgraded})" : "None";

    var core = new System.Text.StringBuilder("// Balance.csから生成。直接書き換えない。\nuse crate::cards::CardId as C;\nuse crate::twin::{Dragon::*, TwinCard, Var::*};\n\n");
    foreach (var (name, value) in new[] { ("KI_CAP", Balance.KiCap), ("PENDANT_KI", Balance.PendantKi), ("PEARL_KI", Balance.PearlKi), ("HEAVY_COST", Balance.HeavyCost), ("ENDLESS_COMBO_HITS", Balance.EndlessComboHits), ("STARTING_HP", Balance.StartingHp), ("STARTING_GOLD", Balance.StartingGold) })
        core.Append($"pub const {name}: i32 = {value};\n");
    core.Append($"\npub static TWIN_TABLE: [TwinCard; {Balance.All.Count}] = TWIN_CARDS;\n#[rustfmt::skip]\npub const TWIN_CARDS: [TwinCard; {Balance.All.Count}] = [\n");
    var specs = new System.Text.StringBuilder("// Balance.csから生成。直接書き換えない。\nuse crate::cards::types::{CardKeywords, CardRarity, CardSpec, CardUpgradeDelta};\nuse sts2_core::cards::{CardId as C, CardType, TargetType};\n\n");
    var upgrades = new System.Text.StringBuilder();
    foreach (var c in Balance.All)
    {
        var vars = string.Join(", ", c.Vars.Select(v => $"({v.Key}, {v.Value.Base}, {v.Value.Upgraded})"));
        core.Append($"    TwinCard {{ id: C::{Id(c)}, dragon: {c.Type}, attack: {(c.Kind == SpecKind.Attack ? "true" : "false")}, all: {(c.TargetsAll ? "true" : "false")}, cost: {c.Cost}, red: {c.RedCost}, blue: {c.BlueCost}, vars: &[{vars}] }},\n");
        var target = c.Kind != SpecKind.Attack ? "Self_" : c.TargetsAll ? "AllEnemies" : "Enemy";
        var keywords = c.Retain ? "RETAIN" : c.Exhaust ? "EXHAUST" : "NONE";
        specs.Append($$"""
            pub const fn {{Snake(Id(c)).ToLowerInvariant()}}() -> CardSpec {
                CardSpec {
                    id: C::{{Id(c)}},
                    name: "{{Upper(c)}}",
                    cost: {{c.Cost}},
                    card_type: CardType::{{c.Kind}},
                    target_type: TargetType::{{target}},
                    rarity: CardRarity::{{c.Rarity}},
                    base_damage: {{(c.Vars.TryGetValue(V.Damage, out var d) ? d.Base : 0)}},
                    base_block: {{(c.Vars.TryGetValue(V.Block, out var b) ? b.Base : 0)}},
                    keywords: CardKeywords::{{keywords}},
                    ..CardSpec::base()
                }
            }


            """);
        upgrades.Append($"        C::{Id(c)} => Some(CardUpgradeDelta {{ cost: {(c.UpgradeCostBy != 0 ? $"Some({c.Cost + c.UpgradeCostBy})" : "None")}, base_damage: {Change(c, V.Damage)}, base_block: {Change(c, V.Block)}, keywords: None }}),\n");
    }
    core.Append("];\n");
    specs.Append($"pub const TWIN_SPECS: &[fn() -> CardSpec] = &[\n{string.Concat(Balance.All.Select(c => $"    {Snake(Id(c)).ToLowerInvariant()},\n"))}];\n\n"
        + $"pub const TWIN_POOL: [C; {Balance.All.Count}] = [\n{string.Concat(Balance.All.Select(c => $"    C::{Id(c)},\n"))}];\n\n"
        + $"#[must_use]\npub fn starter_deck() -> Vec<CardSpec> {{\n    vec![\n{string.Concat(Balance.StartingDeck.Select(c => $"        {Snake(Id(c)).ToLowerInvariant()}(),\n"))}    ]\n}}\n\n"
        + $"#[rustfmt::skip]\n#[must_use]\npub fn upgrade_delta(id: C) -> Option<CardUpgradeDelta> {{\n    match id {{\n{upgrades}        _ => None,\n    }}\n}}\n");
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(folder, "twin_cards_generated.rs"), core.ToString());
    File.WriteAllText(Path.Combine(folder, "twin_specs_generated.rs"), specs.ToString());
    File.WriteAllLines(Path.Combine(folder, "ids.txt"), Balance.All.Select(c => $"{Id(c)} {Upper(c)}"));

    // 移したカードがこちらのシミュレーターと同じ動きをするか、tools/FullRun/twin_rules.rs で確かめるための手順と答え
    var rng = new Random(1);
    var wall = new EnemyPlan("壁", 100000, [(1000, 1)]);
    File.WriteAllLines(Path.Combine(folder, "cases.txt"), Enumerable.Range(0, 3000).Select(_ =>
    {
        var b = new Battle(wall, [], 90000, 0, 0, hidesDraws: true) { Energy = 99, Red = rng.Next(Balance.KiCap + 1), Blue = rng.Next(Balance.KiCap + 1) };
        var line = new System.Text.StringBuilder($"{b.Red} {b.Blue}");
        for (var i = 0; i < 12; i++)
        {
            var card = new SimCard(Balance.All[rng.Next(Balance.All.Count)], rng.Next(2) == 1);
            if (!b.CanPlay(card)) continue;
            b.Hand.Add(card);
            b.Play(0);
            line.Append($";{Id(card.Spec)} {(card.Upgraded ? 1 : 0)} {b.EnemyHp} {b.Hp} {b.Block} {b.Energy} {b.Red} {b.Blue} {b.Cross.CountOn(1)} {b.EnemyVulnerable} {b.EnemyWeak} {b.CardsDrawnByEffects}");
        }
        var attack = b.IncomingDamage;
        var hp = b.Hp;
        b.EndTurn(); // 削られ方から、ターン終了時のブロックが分かる
        return line.Append($";END {attack - (hp - b.Hp)}").ToString();
    }));
}

// 同じ戦闘を違う自動プレイに戦わせ、強さと速さを比べる
void ShowDuel(int fights)
{
    var net = Trainer.LoadOrTrain();
    Fight(net, 500, i => Trainer.RandomBattle(i)); // 動き始めの遅さを測らないように、先に少し動かす
    Compare("計算式だけ", () => b => AutoPlayer.Run(b));
    Compare("AI", () => new Brain(net).Fight);
    Compare("AI+次のターンも読む", () => new Brain(net) { NextTurnLines = 4, NextTurnSamples = 6 }.Fight);

    void Compare(string name, Func<Func<Battle, (bool Won, int Turns, int HpLeft)>> make)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var results = new (bool Won, int Turns, int HpLeft)[fights];
        Parallel.For(0, fights, make, (i, _, play) => { results[i] = play(Trainer.RandomBattle(i)); return play; }, _ => { });
        Console.WriteLine($"{name}\t勝率{results.Average(r => r.Won ? 1.0 : 0):P1}\t平均残りHP{results.Average(r => (double)r.HpLeft):F1}\t1秒に{fights / clock.Elapsed.TotalSeconds:F0}戦");
    }
}

void Play((string Name, CardSpec[] Added) deck, EnemyPlan enemy)
{
    var b = NewBattle(deck.Added, enemy, Random.Shared.Next());
    while (!b.Won && !b.Lost)
    {
        var (damage, hits) = enemy.On(b.Turn);
        Console.WriteLine($"\n--- {b.Turn}ターン目 --- {enemy.Name} HP {b.EnemyHp}  予告 {(hits == 0 ? "様子見" : $"{damage}×{hits}")}");
        Console.WriteLine($"自分 HP {b.Hp}  ブロック {b.Block}  エナジー {b.Energy}  赤の気 {b.Red}  青の気 {b.Blue}  交差 {b.Cross.CountOn(b.Turn)}");
        for (var i = 0; i < b.Hand.Count; i++)
        {
            var c = b.Hand[i];
            var vars = string.Join(" ", c.Spec.Vars.Keys.Select(k => $"{k}={c.Var(k)}"));
            Console.WriteLine($" {(b.CanPlay(c) ? $"{i + 1}" : "-")}: [{CardText.TypeName(c.Spec.Type)}] {CardText.Name(c)} (コスト{c.Cost}) {vars}");
        }
        Console.Write("番号で使う、eでターン終了、qでやめる > ");
        var input = Console.ReadLine()?.Trim();
        if (input is null or "q") return;
        if (input == "e") b.EndTurn();
        else if (int.TryParse(input, out var n) && n >= 1 && n <= b.Hand.Count && b.CanPlay(b.Hand[n - 1])) b.Play(n - 1);
        else Console.WriteLine("それは使えません。");
    }
    Console.WriteLine(b.Won ? $"\n勝ち! {b.Turn}ターン、残りHP {b.Hp}" : "\n負け");
}
