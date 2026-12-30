using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>戦闘中のカード1枚。途中で変わる値だけを持つ。</summary>
public sealed record SimCard(CardSpec Spec, bool Upgraded = false, int Growth = 0)
{
    public int Var(string name) => Spec.Vars[name].For(Upgraded) + (name == V.Damage ? Growth : 0);
}

/// <summary>敵の動き。Attacksを順に繰り返し、1周するごとにダメージがRampずつ増える。</summary>
public sealed record EnemyPlan(string Name, int Hp, (int Damage, int Hits)[] Attacks, int Ramp = 0)
{
    public (int Damage, int Hits) On(int turn)
    {
        var (damage, hits) = Attacks[(turn - 1) % Attacks.Length];
        return damage == 0 ? (0, 0) : (damage + Ramp * ((turn - 1) / Attacks.Length), hits);
    }
}

/// <summary>敵1体との簡易戦闘。バフ、デバフ、レリックの相互作用、ポーションは扱わない。</summary>
public sealed class Battle
{
    public const int HandSize = 5, MaxHand = 10, EnergyPerTurn = 3;

    public EnemyPlan Enemy { get; }
    public int EnemyHp, Hp, Block, Energy, Red, Blue, Turn;
    public CrossTracker Cross = new();
    public List<SimCard> Hand = [], Draw = [], Discard = [];
    private readonly Random _rng;

    public Battle(EnemyPlan enemy, IEnumerable<SimCard> deck, int hp, int startKi, int seed)
    {
        Enemy = enemy;
        EnemyHp = enemy.Hp;
        Hp = hp;
        Red = Blue = KiRules.Clamp(startKi);
        _rng = new Random(seed);
        Draw = Shuffled(deck);
        StartTurn();
    }

    private Battle(Battle b)
    {
        (Enemy, EnemyHp, Hp, Block, Energy, Red, Blue, Turn, _rng) =
            (b.Enemy, b.EnemyHp, b.Hp, b.Block, b.Energy, b.Red, b.Blue, b.Turn, b._rng);
        Cross = b.Cross.Clone();
        Hand = [.. b.Hand];
        // 1ターンの読み合いの間は山札と捨て札を読まないので、コピーしない
        Draw = b.Draw;
        Discard = [.. b.Discard];
    }

    /// <summary>手番の中で先読みするためのコピー。EndTurnは呼ばないこと。</summary>
    public Battle CloneForSearch() => new(this);

    public bool Won => EnemyHp <= 0;
    public bool Lost => Hp <= 0;
    public int IncomingDamage { get { var (d, h) = Enemy.On(Turn); return d * h; } }

    public bool CanPlay(SimCard card) =>
        !Won && card.Spec.Cost <= Energy && card.Spec.RedCost <= Red && card.Spec.BlueCost <= Blue;

    public void Play(int handIndex)
    {
        var card = Hand[handIndex];
        if (!CanPlay(card)) throw new InvalidOperationException($"{card.Spec.Name} は使えない");
        Hand.RemoveAt(handIndex);
        Energy -= card.Spec.Cost;
        Red -= card.Spec.RedCost;
        Blue -= card.Spec.BlueCost;

        // シミュレーターの操作はすべて即座に終わるので、待たずに結果が出る
        card.Spec.Play(new Context(this, card)).GetAwaiter().GetResult();

        if (KiRules.KiFrom(card.Spec.Type) is { } color) GainKi(color, 1);
        Cross.Record(Turn, card.Spec.Type);
        Discard.Add(card);
    }

    public void EndTurn()
    {
        var (damage, hits) = Enemy.On(Turn);
        for (var i = 0; i < hits; i++)
        {
            var blocked = Math.Min(Block, damage);
            Block -= blocked;
            Hp -= damage - blocked;
        }
        if (Lost) return;

        var kept = Hand.Where(c => c.Spec.Retain).ToList();
        Discard.AddRange(Hand.Where(c => !c.Spec.Retain));
        Hand = [.. kept.Select(c => c.Spec.Vars.ContainsKey(V.RetainGrowth)
            ? c with { Growth = c.Growth + c.Var(V.RetainGrowth) } : c)];
        StartTurn();
    }

    private void StartTurn()
    {
        Turn++;
        Block = 0;
        Energy = EnergyPerTurn;
        for (var i = 0; i < HandSize && Hand.Count < MaxHand; i++)
        {
            if (Draw.Count == 0)
            {
                if (Discard.Count == 0) return;
                Draw = Shuffled(Discard);
                Discard = [];
            }
            Hand.Add(Draw[^1]);
            Draw.RemoveAt(Draw.Count - 1);
        }
    }

    private List<SimCard> Shuffled(IEnumerable<SimCard> cards)
    {
        var a = cards.ToArray();
        _rng.Shuffle(a);
        return [.. a];
    }

    private void GainKi(KiColor color, int amount)
    {
        if (color == KiColor.Red) Red = KiRules.Clamp(Red + amount);
        else Blue = KiRules.Clamp(Blue + amount);
    }

    private sealed class Context(Battle b, SimCard card) : ICardContext
    {
        public int this[string var] => card.Var(var);
        public int Ki(KiColor color) => color == KiColor.Red ? b.Red : b.Blue;
        public int CrossingsThisTurn => b.Cross.CountOn(b.Turn);

        public Task Attack(int damage, int hits = 1) { b.EnemyHp -= damage * hits; return Task.CompletedTask; }
        public Task GainBlock(int amount) { b.Block += amount; return Task.CompletedTask; }
        public Task GainKi(KiColor color, int amount) { b.GainKi(color, amount); return Task.CompletedTask; }
        public Task GainEnergy(int amount) { b.Energy += amount; return Task.CompletedTask; }
        public Task<bool> TrySpendKi(KiColor color, int amount)
        {
            if (Ki(color) < amount) return Task.FromResult(false);
            b.GainKi(color, -amount);
            return Task.FromResult(true);
        }
    }
}
