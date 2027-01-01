using System.Collections.Concurrent;
using System.Diagnostics;
using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>自分で何度も戦い、その結果から <see cref="ValueNet"/> を育てる。カードや数値を変えたらやり直す。</summary>
public static class Trainer
{
    private const int Rounds = 5, Battles = 30_000;

    /// <summary>育てたAIの置き場所。作り直せるので、リポジトリには入れない。</summary>
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "brains");

    /// <summary>今のカードと敵に合うAIを返す。数値が変わっていれば、1分ほどかけて育て直す。</summary>
    public static ValueNet LoadOrTrain(bool again = false)
    {
        var path = Path.Combine(Folder, $"{Fingerprint():x8}.bin");
        if (!again && ValueNet.Load(path) is { } known) return known;
        Console.Error.WriteLine("カードか敵が変わったので、AIを育てています(1〜2分)。");
        var net = Train(Rounds, Battles, Console.Error.WriteLine);
        Directory.CreateDirectory(Folder);
        net.Save(path);
        return net;
    }

    /// <summary>数値を変えると変わる目印。効果の書き方だけを変えた時は変わらない。</summary>
    private static uint Fingerprint()
    {
        var hash = 17u;
        var rules = CardSet.Current.HasFront ? 4 : 2; // 効果の書き方や、AIに見せる情報を変えたら上げる
        void Add(int v) => hash = unchecked((hash ^ (uint)v) * 16777619);
        Add(rules);
        foreach (var c in CardSet.Current.All)
        {
            foreach (var ch in c.Name) Add(ch);
            foreach (var v in new[] { c.Cost, c.RedCost, c.BlueCost, c.UpgradeCostBy, c.Retain ? 1 : 0, c.Exhaust ? 1 : 0, (int)c.Type, (int)c.Rarity }) Add(v);
            foreach (var num in c.Vars.Values) { Add(num.Base); Add(num.Upgraded); }
        }
        if (CardSet.Current.HasFront) foreach (var p in CardSet.Current.Relic) Add(p.Amount);
        foreach (var e in Scenarios.TrainingEnemies)
        {
            Add(e.Hp);
            Add(e.Ramp);
            foreach (var (damage, hits) in e.Attacks) { Add(damage); Add(hits); }
        }
        foreach (var v in new[] { Balance.KiCap, Balance.StartingHp, Balance.PendantKi, Balance.HeavyCost, Balance.EndlessComboHits }) Add(v);
        return hash;
    }

    /// <summary>いろいろなデッキ、敵、残りHPの戦闘。</summary>
    public static Battle RandomBattle(int seed, bool hidesDraws = false)
    {
        var r = new Random(seed);
        var deck = CardSet.Current.StartingDeck.ToList();
        for (var i = r.Next(3); i > 0; i--) deck.RemoveAt(r.Next(deck.Count));
        var count = r.Next(15);
        var axis = (DragonType)r.Next(4); // 半分は1つの軸に寄せる
        var focused = r.Next(2) == 0;
        for (var i = 0; i < count; i++)
        {
            CardSpec card;
            do card = Runs.Rewards[r.Next(Runs.Rewards.Length)];
            while (focused && card.Type != axis && r.Next(3) != 0);
            deck.Add(card);
        }
        var upgraded = r.Next(3) == 0 ? r.NextDouble() : r.NextDouble() * 0.3;
        var enemy = Scenarios.TrainingEnemies[r.Next(Scenarios.TrainingEnemies.Length)];
        enemy = enemy with { Hp = (int)(enemy.Hp * (0.7 + 0.7 * r.NextDouble())) };
        return CardSet.Current.NewBattle(enemy, deck.Select(c => new SimCard(c, r.NextDouble() < upgraded)).ToList(),
            r.Next(3) == 0 ? 74 : r.Next(12, 75), seed, hidesDraws);
    }

    private static Battle BattleWith(List<SimCard> deck, int seed, bool hidesDraws)
    {
        var r = new Random(seed);
        var enemy = Scenarios.TrainingEnemies[r.Next(Scenarios.TrainingEnemies.Length)];
        enemy = enemy with { Hp = (int)(enemy.Hp * (0.8 + 0.5 * r.NextDouble())) };
        // 途中までのデッキや、1枚多いデッキの良し悪しも比べられるようにする
        var cards = deck.Take(r.Next(CardSet.Current.StartingDeck.Count, deck.Count + 1)).ToList();
        if (r.Next(2) == 0) cards.Add(new SimCard(Runs.Rewards[r.Next(Runs.Rewards.Length)], r.Next(4) == 0));
        return CardSet.Current.NewBattle(enemy, cards, r.Next(20, 75), seed, hidesDraws);
    }

    public static ValueNet Train(int rounds, int battles, Action<string> log)
    {
        var net = new ValueNet();
        var clock = Stopwatch.StartNew();
        ValueNet.Sample[] previous = [];
        for (var round = 0; round < rounds; round++)
        {
            var samples = new ConcurrentBag<ValueNet.Sample[]>();
            var wins = 0;
            var current = net.Copy();
            var offset = 1_000_000 * (round + 1);
            // 後半は、今のAIが連戦で実際に作るデッキも戦わせる
            var built = round < 2 ? [] : Runs.PlayMany(current, 2000, firstSeed: offset).Select(r => r.Deck).ToArray();
            Battle Next(int i, bool hidesDraws) => built.Length > 0 && i % 2 == 0
                ? BattleWith(built[i / 2 % built.Length], offset + i, hidesDraws) : RandomBattle(offset + i, hidesDraws);
            Parallel.For(0, battles, () => new Brain(current) { DrawLines = 2, DrawSamples = 2 }, (i, _, brain) =>
            {
                var states = new List<Features.Buffer>();
                void Record(Battle b)
                {
                    var f = new Features.Buffer();
                    Features.Extract(b, f);
                    states.Add(f);
                }
                Record(Next(i, true));
                var battle = Next(i, false);
                // 最初の回だけ、計算式だけの自動プレイの戦いを手本にする
                var (won, _, hp) = round == 0
                    ? AutoPlayer.Run(battle, AutoPlayer.Tastes[i % AutoPlayer.Tastes.Length], onLeaf: Record)
                    : brain.Run(battle, i, Record, explore: 0.04);
                if (won) Interlocked.Increment(ref wins);
                var target = Brain.Outcome(won, hp);
                samples.Add([.. states.Select(f => new ValueNet.Sample(f.Index[..f.N], f.Value[..f.N], target))]);
                return brain;
            }, _ => { });
            var fresh = samples.SelectMany(s => s).ToArray();
            ValueNet.Sample[] data = [.. fresh, .. previous];
            previous = round == 0 ? [] : fresh;
            var error = net.Train(data, round == 0 ? 4 : 3, round < rounds - 1 ? 0.002f : 0.001f, round);
            log($"{round + 1}/{rounds}回目 勝率{(double)wins / battles:P1} 局面{data.Length} 誤差{error:F4} {clock.Elapsed.TotalSeconds:F0}秒");
        }
        return net;
    }
}
