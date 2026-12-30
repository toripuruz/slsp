using System.Text;
using TwinDragons.Rules;
using TwinDragons.Simulator;

Console.OutputEncoding = Encoding.UTF8;

var enemies = Scenarios.Enemies;
var decks = Scenarios.Decks;

int Number(int at, int or) => args.Length > at ? int.Parse(args[at]) : or;

switch (args.FirstOrDefault())
{
    case "play": Play(Pick(decks, 1, d => d.Name), Pick(enemies, 2, e => e.Name)); break;
    case "balance" or null: ShowBalance(Number(1, 1000)); break;
    case "cards": ShowCards(Number(1, 1000)); break;
    case "runs": ShowRuns(Number(1, 3000)); break;
    case "lean": ShowLean(Number(1, 1500)); break;
    case "duel": ShowDuel(Number(1, 2000)); break;
    case "train": Trainer.LoadOrTrain(again: true); break;
    default:
        Console.WriteLine("""
            使い方:
              balance [戦闘数]   3つの軸のデッキを比べる
              cards [デッキ数]   カードごとの強さと、AIが選ぶ割合を比べる
              runs [回数]        連戦を通しで遊ばせる
              lean [戦闘数]      1つの軸に寄せるほど強くなるか確かめる
              duel [戦闘数]      AIの強さと速さを確かめる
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

Battle NewBattle(CardSpec[] added, EnemyPlan enemy, int seed, bool upgraded = false) => new(
    enemy, Balance.StartingDeck.Concat(added).Select(s => new SimCard(s, upgraded)),
    Balance.StartingHp, Balance.PendantKi, seed);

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
    (double Win, double Score) InRuns(params CardSpec[] extra) => Measure(i => new Battle(boss,
        [.. bases[i].Deck, .. extra.Select(c => new SimCard(c))],
        Math.Min(Balance.StartingHp, bases[i].HpAfter[3] + Runs.RestHeal), Balance.PendantKi, i));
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
