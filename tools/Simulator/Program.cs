using System.Text;
using TwinDragons.Rules;
using TwinDragons.Simulator;

Console.OutputEncoding = Encoding.UTF8;

var enemies = Scenarios.Enemies;
var decks = Scenarios.Decks;

switch (args.FirstOrDefault())
{
    case "play": Play(Pick(decks, 1, d => d.Name), Pick(enemies, 2, e => e.Name)); break;
    case "balance" or null: ShowBalance(args.Length > 1 ? int.Parse(args[1]) : 1000); break;
    case "cards": ShowCards(args.Length > 1 ? int.Parse(args[1]) : 300); break;
    default:
        Console.WriteLine("使い方: balance [戦闘数]  |  cards [戦闘数]  |  play [初期|赤龍|青龍|紫龍] [雑魚|エリート|ボス]");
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
    Console.WriteLine($"各{fights}戦を自動プレイ。初期デッキに、その軸のカードを8枚足した場合の比較です。");
    foreach (var upgraded in new[] { false, true })
    {
        Console.WriteLine();
        Console.WriteLine(upgraded ? "■ 全カード強化後" : "■ 強化なし");
        Console.WriteLine("敵\tデッキ\t勝率\t平均ターン\t平均で失うHP");
        foreach (var enemy in enemies)
        foreach (var (name, added) in decks)
        {
            // 同じ番号の戦闘は同じ乱数を使い、デッキ同士を公平に比べる
            var results = AutoPlayer.RunBest(seed => NewBattle(added, enemy, seed, upgraded), fights);
            Console.WriteLine($"{enemy.Name}\t{name}\t{results.Average(r => r.Won ? 1 : 0):P0}\t"
                + $"{results.Average(r => r.Turns):F1}\t{results.Average(r => Balance.StartingHp - r.HpLeft):F1}");
        }
    }
}

// 各カードを2枚ずつ足した時に、失うHPがどれだけ減るか。軸のカードは、その軸のデッキに足して測る
void ShowCards(int fights)
{
    Console.WriteLine("カード\t型\tレア度\t減ったHP損失(エリート)\t縮んだターン(ボス)\tボス勝率の変化");
    var baseline = decks.ToDictionary(d => d.Name, d => (Measure(d.Added, Scenarios.Elite), Measure(d.Added, Scenarios.Boss)));
    var rows = Balance.All.Where(c => c.Rarity != SpecRarity.Basic).Select(card =>
    {
        // 共通は3つの軸の平均
        var homes = decks.Skip(1).Where(d => card.Type == DragonType.Neutral || d.Name == CardText.TypeName(card.Type));
        var gains = homes.Select(d =>
        {
            var (elite, boss) = (Measure([.. d.Added, card, card], Scenarios.Elite), Measure([.. d.Added, card, card], Scenarios.Boss));
            var (elite0, boss0) = baseline[d.Name];
            return (Hp: elite0.Lost - elite.Lost, Turns: boss0.Turns - boss.Turns, Win: boss.Win - boss0.Win);
        }).ToArray();
        return (card, Hp: gains.Average(g => g.Hp), Turns: gains.Average(g => g.Turns), Win: gains.Average(g => g.Win));
    });
    foreach (var (card, hp, turns, win) in rows.OrderByDescending(r => r.Hp))
        Console.WriteLine($"{CardText.Name(new SimCard(card))}\t{CardText.TypeName(card.Type)}\t{card.Rarity}\t{hp:+0.0;-0.0}\t{turns:+0.0;-0.0}\t{win:+0%;-0%}");

    (double Win, double Turns, double Lost) Measure(CardSpec[] added, EnemyPlan enemy)
    {
        var r = AutoPlayer.RunBest(seed => NewBattle(added, enemy, seed), fights);
        return (r.Average(x => x.Won ? 1.0 : 0), r.Average(x => (double)x.Turns), r.Average(x => (double)Balance.StartingHp - x.HpLeft));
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
