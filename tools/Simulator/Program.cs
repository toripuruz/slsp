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
    default:
        Console.WriteLine("使い方: balance [戦闘数]  |  play [初期|赤龍|青龍|紫龍] [雑魚|エリート|ボス]");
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
    Console.WriteLine($"各{fights}戦を自動プレイ。初期デッキに、その軸のカードを4枚足した場合の比較です。");
    foreach (var upgraded in new[] { false, true })
    {
        Console.WriteLine();
        Console.WriteLine(upgraded ? "■ 全カード強化後" : "■ 強化なし");
        Console.WriteLine("敵\tデッキ\t勝率\t平均ターン\t平均で失うHP");
        foreach (var enemy in enemies)
        foreach (var (name, added) in decks)
        {
            // 同じ番号の戦闘は同じ乱数を使い、デッキ同士を公平に比べる
            var results = Enumerable.Range(0, fights).AsParallel()
                .Select(seed => AutoPlayer.Run(NewBattle(added, enemy, seed, upgraded))).ToArray();
            Console.WriteLine($"{enemy.Name}\t{name}\t{results.Average(r => r.Won ? 1 : 0):P0}\t"
                + $"{results.Average(r => r.Turns):F1}\t{results.Average(r => Balance.StartingHp - r.HpLeft):F1}");
        }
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
            Console.WriteLine($" {(b.CanPlay(c) ? $"{i + 1}" : "-")}: [{CardText.TypeName(c.Spec.Type)}] {CardText.Name(c)} (コスト{c.Spec.Cost}) {vars}");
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
