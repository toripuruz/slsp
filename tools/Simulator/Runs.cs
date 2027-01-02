using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>5戦の連戦を、カードの選択と休憩所も含めて自動で通す。</summary>
public static class Runs
{
    /// <summary>本編の休憩所と同じく、最大HPの30%。</summary>
    public static int RestHeal => Balance.StartingHp * 30 / 100;
    /// <summary>1勝ごとにカードを選ぶ回数。5戦でボス前のデッキに近づけるため、本編より多い。</summary>
    public const int PicksPerWin = 2;
    public static readonly CardSpec[] Rewards = CardSet.Current.Rewards;

    /// <summary>この番号の戦闘の前に休憩所がある。エリートとボスの直前。</summary>
    public static bool HasRestBefore(int fight) => fight is 2 or 4;

    /// <summary>勝った時に並ぶカード。本編の通常の戦闘と同じ、コモン60%、アンコモン37%、レア3%の割合で選ぶ。</summary>
    public static CardSpec[] Offer(CardSpec[] pool, Func<int, int> next, int count = 3, int rare = 3, int uncommon = 37)
    {
        List<CardSpec> offered = [];
        while (offered.Count < count)
        {
            var roll = next(100);
            var rarity = roll < rare ? SpecRarity.Rare : roll < rare + uncommon ? SpecRarity.Uncommon : SpecRarity.Common;
            var left = pool.Where(c => c.Rarity == rarity && !offered.Contains(c)).ToArray();
            if (left.Length > 0) offered.Add(left[next(left.Length)]);
        }
        return [.. offered];
    }

    public sealed record Pick(CardSpec[] Offered, CardSpec? Taken);
    public sealed record Result(bool Won, int Fights, List<SimCard> Deck, List<Pick> Picks, List<int> HpAfter, int Rests, int Smiths);

    /// <summary>
    /// 残りの戦闘を平均どおりに進めたとして、最後のボスに勝てそうな度合いを見積もる。
    /// 今のデッキのままボスと戦う前提だと序盤はどれを選んでも負けになるので、この先に取りそうなカードも足して考える。
    /// </summary>
    /// <param name="picksNow">次の戦闘の前に、まだ選べるカードの数。</param>
    private static double Prospect(Brain brain, List<SimCard> deck, double startHp, int fight, bool restHere, CardSpec[][] futures, int picksNow = 0)
    {
        return futures.Average(One);

        double One(CardSpec[] future)
        {
            var hp = startHp;
            double value = 0;
            for (var i = fight; i < Scenarios.Run.Length; i++)
            {
                // 先の休憩所では、減っていれば回復する
                if (HasRestBefore(i) && (i > fight || restHere)) hp = Math.Min(Balance.StartingHp, hp + RestHeal);
                var added = future.Take(picksNow + PicksPerWin * (i - fight)).Select(c => new SimCard(c));
                value = brain.Foresee(Scenarios.Run[i], [.. deck, .. added], (int)hp);
                // 途中で負けそうなら、そこで大きく下げる
                if (value < 0.4) return 0.1 * value * (i + 1);
                hp = Math.Max(1, (value - 0.4) / 0.6 * Balance.StartingHp);
            }
            return value;
        }
    }

    /// <summary>この先に取りそうなカードを何通りか想像する。3枚から、ふだん役に立つ1枚を取るとみなす。</summary>
    private static CardSpec[][] Imagine(Dictionary<CardSpec, double> usefulness, Random random, int count = 6)
    {
        var most = PicksPerWin * Scenarios.Run.Length;
        return [.. Enumerable.Range(0, count).Select(_ => Enumerable.Range(0, most).Select(_ =>
            Offer(Rewards, random.Next).MaxBy(c => usefulness[c])!).ToArray())];
    }

    private static Dictionary<CardSpec, double> Usefulness(Brain brain)
    {
        var deck = CardSet.Current.StartingDeck.Select(s => new SimCard(s)).ToList();
        return Rewards.ToDictionary(c => c, c => new[] { 0.5, 0.65, 0.8 }.Average(size =>
            brain.Foresee(Scenarios.Boss with { Hp = (int)(Scenarios.Boss.Hp * size) }, [.. deck, new SimCard(c)], Balance.StartingHp)));
    }

    /// <param name="thoughtful">falseなら、カードと休憩所を適当に選ぶ。比べるために使う。</param>
    public static Result Play(Brain brain, int seed, bool thoughtful = true)
    {
        var rng = new SimRandom((ulong)seed);
        var other = new Random(seed);
        var usefulness = Usefulness(brain);
        var deck = CardSet.Current.StartingDeck.Select(s => new SimCard(s)).ToList();
        List<Pick> picks = [];
        List<int> hps = [];
        int hp = Balance.StartingHp, rests = 0, smiths = 0;
        for (var fight = 0; fight < Scenarios.Run.Length; fight++)
        {
            if (HasRestBefore(fight))
            {
                var futures = Imagine(usefulness, other);
                var best = thoughtful ? Prospect(brain, deck, hp, fight, true, futures) : other.NextDouble();
                var smith = -1;
                for (var i = 0; i < deck.Count; i++)
                {
                    if (deck[i].Upgraded || deck.IndexOf(deck[i]) < i) continue;
                    var value = thoughtful ? Prospect(brain, With(deck, i), hp, fight, false, futures) : other.NextDouble() / deck.Count;
                    if (value > best) (best, smith) = (value, i);
                }
                if (smith >= 0)
                {
                    deck = With(deck, smith);
                    smiths++;
                }
                else
                {
                    hp = Math.Min(Balance.StartingHp, hp + RestHeal);
                    rests++;
                }
            }

            var (won, _, left) = brain.Run(CardSet.Current.NewBattle(Scenarios.Run[fight], deck, hp, rng.Next(int.MaxValue)), seed);
            if (!won) return new(false, fight, deck, picks, hps, rests, smiths);
            hps.Add(hp = left);
            if (fight == Scenarios.Run.Length - 1) break;

            for (var n = 0; n < PicksPerWin; n++)
            {
                var offered = Offer(Rewards, rng.Next);
                CardSpec? taken = null;
                if (thoughtful)
                {
                    var futures = Imagine(usefulness, other);
                    var picksNow = PicksPerWin - 1 - n;
                    var best = Prospect(brain, deck, hp, fight + 1, true, futures, picksNow);
                    foreach (var card in offered)
                    {
                        var value = Prospect(brain, [.. deck, new SimCard(card)], hp, fight + 1, true, futures, picksNow);
                        if (value > best) (best, taken) = (value, card);
                    }
                }
                else taken = offered[0];
                if (taken != null) deck.Add(new SimCard(taken));
                picks.Add(new(offered, taken));
            }
        }
        return new(true, Scenarios.Run.Length, deck, picks, hps, rests, smiths);

        static List<SimCard> With(List<SimCard> deck, int upgraded) =>
            [.. deck.Select((c, i) => i == upgraded ? c with { Upgraded = true } : c)];
    }

    public static Result[] PlayMany(ValueNet net, int runs, bool thoughtful = true, int firstSeed = 0)
    {
        var results = new Result[runs];
        Parallel.For(0, runs, () => new Brain(net), (i, _, brain) => { results[i] = Play(brain, firstSeed + i, thoughtful); return brain; }, _ => { });
        return results;
    }
}
