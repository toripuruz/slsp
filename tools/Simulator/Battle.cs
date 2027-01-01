using TwinDragons.Rules;

namespace TwinDragons.Simulator;

/// <summary>戦闘中のカード1枚。途中で変わる値だけを持つ。</summary>
public sealed record SimCard(CardSpec Spec, bool Upgraded = false, int Growth = 0, int Discount = 0)
{
    public int Cost => Math.Max(0, Spec.Cost + (Upgraded ? Spec.UpgradeCostBy : 0) - Discount);
    public int Var(string name) => Spec.Vars[name].For(Upgraded) + (name == V.Damage ? Growth : 0);

    // CardSpecは中身がすべて違うので、同じ物かどうかだけを見れば速く比べられる
    public bool Equals(SimCard? o) => o is not null && ReferenceEquals(Spec, o.Spec)
        && Upgraded == o.Upgraded && Growth == o.Growth && Discount == o.Discount;
    public override int GetHashCode() =>
        HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Spec), Upgraded, Growth, Discount);
}

/// <summary>付いているパワー。</summary>
public sealed record SimPower(PowerSpec Spec, int Amount, int Counter = 0);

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
    public int EnemyHp, Hp, Block, Energy, Red, Blue, Turn, AttacksThisTurn, EnemyVulnerable, EnemyWeak;
    /// <summary>破滅。敵のターンの終わりに、敵のHPが破滅以下なら倒れる。減らずに積み重なる。</summary>
    public int EnemyDoom;
    /// <summary>自分の破滅。自分のターンの終わりに、HPが破滅以下なら倒れる。戦闘が終わると消える。</summary>
    public int OwnDoom;
    /// <summary>このままターンを終えると、自分の破滅で倒れるか。</summary>
    public bool IsDoomed => OwnDoom >= Hp && !Powers.Any(p => p.Spec.KeepsAlive);
    public int CardsThisTurn;
    private bool _releasesBoth;
    public CrossTracker Cross = new();
    public List<SimCard> Hand = [], Draw = [], Discard = [];
    public List<SimPower> Powers = [];
    /// <summary>先読み用のコピーでは、引くカードを見せずに枚数だけ数える。</summary>
    public bool HidesDraws;
    public int CardsDrawnByEffects;
    /// <summary>最後に使ったカードが当てたダメージ。画面に出すために残す。</summary>
    public List<int> LastHits = [];
    /// <summary>上限を超えて失った気。気が余りすぎていないかの目安。</summary>
    public int WastedKi;
    /// <summary>「型の版」で、このターンに使った型ごとの枚数。1つの型に8ビットずつ使う。</summary>
    public int KataUsed;
    /// <summary>構え。最後に使った型と色が、次のターンに残る。</summary>
    public bool KeepsStance { get; }
    /// <summary>「兄妹の版」。使ったカードの持ち主が、効果の前に前へ出る。</summary>
    public bool HasFront { get; }
    public DragonType? Front => HasFront ? Cross.LastColor : null;
    /// <summary>ため。交代せずに、前にいる方のカードを使った枚数。交代で放つと0に戻り、ターンが終わっても残る。</summary>
    public int Charge;
    /// <summary>放った時のためを足したもの。どれだけためてから交代したかの目安。</summary>
    public int ReleasedCharge;
    /// <summary>引く札を隠している間に、ターンの始めのパワーで引いた枚数。</summary>
    public int PendingDraws;
    private int _energySpent;
    public Kata? LastKata;
    public DeckCounts DeckCounts { get; }

    private static DeckCounts Count(IReadOnlyList<SimCard> deck) => new(
        deck.Where(c => c.Spec.Kata != null).GroupBy(c => c.Spec.Kata).Select(g => g.Count()).DefaultIfEmpty().Max(),
        deck.Select(c => c.Spec).Distinct(ReferenceEqualityComparer.Instance).Count(),
        Math.Min(deck.Count(c => c.Spec.Type == DragonType.Red), deck.Count(c => c.Spec.Type == DragonType.Blue)),
        deck.Count(c => c.Spec.Type == DragonType.Red));
    public int RepeatCount, KindTotal;
    public int HakkeiCount, CrossTotal, HitTotal, KiGained, KiSpent;
    private SimRandom _rng;

    public Battle(EnemyPlan enemy, IEnumerable<SimCard> deck, int hp, int startKi, int seed, bool hidesDraws = false, SimPower[]? relic = null, bool keepsStance = false, bool hasFront = false)
    {
        HidesDraws = hidesDraws;
        Enemy = enemy;
        EnemyHp = enemy.Hp;
        Hp = hp;
        Red = Blue = KiRules.Clamp(startKi);
        KeepsStance = keepsStance;
        HasFront = hasFront;
        Cross = new() { KeepsColor = keepsStance, LastColor = hasFront ? DragonType.Red : null };
        Powers.AddRange(relic ?? []);
        _rng = new SimRandom((ulong)seed);
        SimCard[] cards = [.. deck];
        if (keepsStance) DeckCounts = Count(cards);
        Draw = _rng.Shuffled(cards);
        StartTurn();
    }

    private Battle(Battle b)
    {
        (Enemy, EnemyHp, Hp, Block, Energy, Red, Blue, Turn) =
            (b.Enemy, b.EnemyHp, b.Hp, b.Block, b.Energy, b.Red, b.Blue, b.Turn);
        (WastedKi, HakkeiCount, CrossTotal, HitTotal, KiGained, KiSpent) = (b.WastedKi, b.HakkeiCount, b.CrossTotal, b.HitTotal, b.KiGained, b.KiSpent);
        (AttacksThisTurn, HidesDraws, CardsDrawnByEffects) = (b.AttacksThisTurn, b.HidesDraws, b.CardsDrawnByEffects);
        (DeckCounts, HasFront, Charge, ReleasedCharge, PendingDraws, _energySpent) = (b.DeckCounts, b.HasFront, b.Charge, b.ReleasedCharge, b.PendingDraws, b._energySpent);
        (KataUsed, LastKata, KeepsStance, RepeatCount, KindTotal) = (b.KataUsed, b.LastKata, b.KeepsStance, b.RepeatCount, b.KindTotal);
        (EnemyVulnerable, EnemyWeak, EnemyDoom, OwnDoom, CardsThisTurn) = (b.EnemyVulnerable, b.EnemyWeak, b.EnemyDoom, b.OwnDoom, b.CardsThisTurn);
        Powers = [.. b.Powers];
        _rng = b._rng.Clone();
        LastHits = b.LastHits; // 書き換えずに毎回作り直すので、共有してよい
        Cross = b.Cross.Clone();
        Hand = [.. b.Hand];
        // 引く札を隠している間は山札が変わらない
        Draw = b.HidesDraws ? b.Draw : [.. b.Draw];
        Discard = [.. b.Discard];
    }

    public Battle Clone() => new(this);

    /// <summary>山札の並びを想像で決めたコピー。本当の並びは見ていない。</summary>
    public Battle Imagine(int seed)
    {
        var b = new Battle(this) { _rng = new SimRandom((ulong)seed), HidesDraws = false };
        b.Draw = b._rng.Shuffled(b.Draw.OrderBy(c => c.Spec.Name, StringComparer.Ordinal).ThenBy(c => c.Upgraded));
        return b;
    }

    public bool Won => EnemyHp <= 0;
    public bool Lost => Hp <= 0;
    /// <summary>このターンの敵の攻撃。脱力を反映する。</summary>
    public (int Damage, int Hits) EnemyAttack
    {
        get
        {
            var (damage, hits) = Enemy.On(Turn);
            return (EnemyWeak > 0 ? damage * 3 / 4 : damage, hits);
        }
    }
    public int IncomingDamage => EnemyAttack.Damage * EnemyAttack.Hits;

    public bool CanPlay(SimCard card) =>
        !Won && CostOf(card) <= Energy && card.Spec.RedCost <= Red && card.Spec.BlueCost <= Blue;

    /// <summary>今使う時のコスト。</summary>
    public int CostOf(SimCard card) => card.Spec.CostsAll ? Energy
        : card.Spec.CheaperPerSwitch ? Math.Max(0, card.Cost - Cross.CountOn(Turn))
        : card.Spec.CheaperPerCharge ? Math.Max(0, card.Cost - Charge) : card.Cost;

    /// <summary>パワーで変わった分も含めた、カードの色。</summary>
    public DragonType TypeOf(CardSpec spec)
    {
        if (!HasFront) return spec.Type;
        foreach (var p in Powers)
            if (p.Spec.Recolors?.Invoke(spec) is { } type) return type;
        return spec.Type;
    }

    /// <summary>発勁や交差の条件を満たしているか。</summary>
    public bool IsPrimed(SimCard card) => card.Spec.IsPrimed?.Invoke(new Context(this, card, WouldSwitch(card.Spec))) ?? false;

    /// <summary>今使うと、カードの数値に上乗せされる量。</summary>
    public int Extra(SimCard card) => card.Spec.Extra?.Invoke(new Context(this, card, WouldSwitch(card.Spec))) ?? 0;

    /// <summary>「兄妹の版」で、使うと先に交代するか。二人のカードは必ず交代する。</summary>
    public bool WouldSwitch(CardSpec spec) => HasFront && TypeOf(spec) is var type && type != DragonType.Neutral && type != Front;

    private bool RecordColor(CardSpec spec)
    {
        var crossed = Cross.Record(Turn, spec.Type);
        if (spec.AlwaysCrosses)
        {
            Cross.Force(Turn);
            crossed = true;
        }
        if (crossed) CrossTotal++;
        return crossed;
    }

    /// <summary>前にいる方が下がり、ためを放つ。</summary>
    private void SwitchFront(bool both = false)
    {
        _releasesBoth = both;
        foreach (var power in Powers.ToArray())
            power.Spec.SwitchOut?.Invoke(new PowerContext(this, power.Spec, power.Amount)).GetAwaiter().GetResult();
        _releasesBoth = false;
        ReleasedCharge += Charge;
        Charge = 0;
        Cross.Force(Turn);
        CrossTotal++;
    }

    /// <summary>今使った時に、パワーでアタック1発ごとに増えるダメージ。</summary>
    public int AttackBonus(SimCard card)
    {
        var b = Clone();
        b.HidesDraws = true;
        if (WouldSwitch(card.Spec)) b.SwitchFront(card.Spec.ReleasesBoth);
        return b.Powers.Sum(p => p.Spec.DamageBonus?.Invoke(p.Amount, new PlayedCard(TypeOf(card.Spec), true, card.Spec.Cost, false)) ?? 0);
    }

    public Kata? KataOf(SimCard card) => card.Spec.InheritsKata ? LastKata : card.Spec.Kata;
    public int KataCount(Kata kata) => KataUsed >> 8 * (int)kata & 255;
    public int KataKinds => Enum.GetValues<Kata>().Count(k => KataCount(k) > 0);

    public void Play(int handIndex)
    {
        var card = Hand[handIndex];
        if (!CanPlay(card)) throw new InvalidOperationException($"{card.Spec.Name} は使えない");
        Hand.RemoveAt(handIndex);
        LastHits = [];
        _energySpent = CostOf(card);
        Energy -= _energySpent;
        Red -= card.Spec.RedCost;
        Blue -= card.Spec.BlueCost;
        KiSpent += card.Spec.RedCost + card.Spec.BlueCost;

        var spec = card.Spec;
        var crossed = WouldSwitch(spec);
        if (crossed) SwitchFront(spec.ReleasesBoth);
        var charged = HasFront && !crossed && TypeOf(spec) == Front;
        if (charged) Charge += 1 + Powers.Where(p => p.Spec.AddsCharge).Sum(p => p.Amount);
        var powersBefore = Powers.ToArray();
        // シミュレーターの操作はすべて即座に終わるので、待たずに結果が出る
        spec.Play(new Context(this, card, crossed, playing: true)).GetAwaiter().GetResult();
        if (HasFront && powersBefore.FirstOrDefault(p => p.Spec.RepeatsNextCard) is { } repeat)
        {
            new PowerContext(this, repeat.Spec, repeat.Amount).Lose(1);
            if (!Won) spec.Play(new Context(this, card, crossed, playing: true)).GetAwaiter().GetResult();
        }
        if (!HasFront) crossed = RecordColor(spec);
        else if (spec.HandsOver) SwitchFront();

        CardsThisTurn++;
        if (spec.Kind == SpecKind.Attack) AttacksThisTurn++;
        var kata = KataOf(card);
        var repeats = kata is { } k && KataCount(k) > 0;
        if (kata != null)
        {
            if (repeats) RepeatCount++;
            KataUsed += 1 << 8 * (int)kata;
            LastKata = kata;
        }
        // パワーは場に残り、廃棄のカードは戻らない。どちらも捨て札には行かない
        if (spec.Kind != SpecKind.Power && !spec.Exhaust) Discard.Add(card);
        if (Won) return;

        var played = new PlayedCard(TypeOf(spec), spec.Kind == SpecKind.Attack, spec.Cost, crossed)
            { RepeatsKata = repeats, NewKata = kata != null && !repeats, Kata = kata, Charged = charged };
        foreach (var power in powersBefore)
            power.Spec.AfterCard?.Invoke(new PowerContext(this, power.Spec, power.Amount), played).GetAwaiter().GetResult();
    }

    public void EndTurn()
    {
        KindTotal += KataKinds;
        LastHits = [];
        foreach (var power in Powers.ToArray())
            power.Spec.TurnEnd?.Invoke(new PowerContext(this, power.Spec, power.Amount)).GetAwaiter().GetResult();
        if (Won) return;
        if (IsDoomed)
        {
            Hp = 0;
            return;
        }

        var (damage, hits) = EnemyAttack;
        for (var i = 0; i < hits; i++)
        {
            var blocked = Math.Min(Block, damage);
            Block -= blocked;
            LoseHp(damage - blocked);
        }
        if (Lost) return;
        if (EnemyDoom >= EnemyHp)
        {
            EnemyHp = 0;
            return;
        }
        EnemyVulnerable = Math.Max(0, EnemyVulnerable - 1);
        EnemyWeak = Math.Max(0, EnemyWeak - 1);

        var keepsHand = Powers.FirstOrDefault(p => p.Spec.KeepsHand);
        if (keepsHand != null) new PowerContext(this, keepsHand.Spec, keepsHand.Amount).Lose(keepsHand.Amount);
        bool Stays(SimCard c) => c.Spec.Retain || keepsHand != null;
        var kept = Hand.Where(Stays).ToList();
        Discard.AddRange(Hand.Where(c => !Stays(c)));
        Hand = [.. kept.Select(c => c with
        {
            Growth = c.Growth + (c.Spec.Vars.ContainsKey(V.RetainGrowth) ? c.Var(V.RetainGrowth) : 0),
            Discount = c.Discount + (c.Spec.Vars.ContainsKey(V.RetainDiscount) ? c.Var(V.RetainDiscount) : 0),
        })];
        StartTurn();
    }

    private void StartTurn()
    {
        Turn++;
        if (Powers.FirstOrDefault(p => p.Spec.KeepsBlock) is { } still) new PowerContext(this, still.Spec, still.Amount).Lose(1);
        else Block = 0;
        Powers.RemoveAll(p => p.Spec.KeepsAlive);
        Energy = EnergyPerTurn;
        AttacksThisTurn = CardsThisTurn = 0;
        KataUsed = KeepsStance && LastKata is { } kept ? 1 << 8 * (int)kept : 0;
        if (!HidesDraws) DrawCards(HandSize);
        if (!HasFront) return;
        // ターンの始めに引く分は、カードで引いた枚数に入れない
        var drawn = CardsDrawnByEffects;
        foreach (var power in Powers.ToArray())
            if (!Won) power.Spec.TurnStart?.Invoke(new PowerContext(this, power.Spec, power.Amount)).GetAwaiter().GetResult();
        PendingDraws = HidesDraws ? CardsDrawnByEffects - drawn : 0;
        CardsDrawnByEffects = drawn;
    }

    private void DrawCards(int count)
    {
        for (var i = 0; i < count && Hand.Count < MaxHand; i++)
        {
            if (Draw.Count == 0)
            {
                if (Discard.Count == 0) return;
                Draw = _rng.Shuffled(Discard);
                Discard = [];
            }
            Hand.Add(Draw[^1]);
            Draw.RemoveAt(Draw.Count - 1);
        }
    }

    private void GainKi(KiColor color, int amount)
    {
        var before = color == KiColor.Red ? Red : Blue;
        var after = KiRules.Clamp(before + amount);
        if (amount > 0) KiGained += amount;
        else KiSpent -= amount;
        WastedKi += before + amount - after;
        if (color == KiColor.Red) Red = after;
        else Blue = after;
    }

    private void LoseHp(int amount)
    {
        if (amount <= 0) return;
        Hp = Powers.Any(p => p.Spec.KeepsAlive) ? Math.Max(1, Hp - amount) : Hp - amount;
    }

    private void HitEnemy(int damage)
    {
        EnemyHp -= damage;
        LastHits.Add(damage);
    }

    private class Effects(Battle b) : IEffects
    {
        protected Battle B { get; } = b;
        public virtual int CrossingsThisTurn => B.Cross.CountOn(B.Turn);
        public int AttacksThisTurn => B.AttacksThisTurn;
        public Task GainBlock(int amount)
        {
            if (amount <= 0) return Task.CompletedTask;
            B.Block += amount;
            foreach (var p in B.Powers.ToArray())
                p.Spec.AfterBlock?.Invoke(new PowerContext(B, p.Spec, p.Amount)).GetAwaiter().GetResult();
            return Task.CompletedTask;
        }
        public Task GainKi(KiColor color, int amount) { B.GainKi(color, amount); return Task.CompletedTask; }
        public Task GainEnergy(int amount) { B.Energy += amount; return Task.CompletedTask; }
        public Task GainPower(PowerSpec power, int amount)
        {
            var i = B.Powers.FindIndex(p => p.Spec == power);
            if (i < 0) B.Powers.Add(new SimPower(power, amount));
            else B.Powers[i] = B.Powers[i] with { Amount = B.Powers[i].Amount + amount };
            return Task.CompletedTask;
        }
        public Task Draw(int amount)
        {
            B.CardsDrawnByEffects += amount;
            if (!B.HidesDraws) B.DrawCards(amount);
            return Task.CompletedTask;
        }
        public Task GainCharge(int amount) { B.Charge += amount; return Task.CompletedTask; }
        public Task DoomSelf(int amount)
        {
            B.OwnDoom += amount;
            foreach (var p in B.Powers.ToArray())
                p.Spec.AfterOwnDoom?.Invoke(new PowerContext(B, p.Spec, p.Amount)).GetAwaiter().GetResult();
            return Task.CompletedTask;
        }
    }

    private sealed class PowerContext(Battle b, PowerSpec spec, int amount) : Effects(b), IPowerContext
    {
        public int Amount => amount;
        public int KataKindsThisTurn => B.KataKinds;
        public DragonType? Front => B.Front;
        public int Charge => B.Charge;
        public Task Switch() { B.SwitchFront(); return Task.CompletedTask; }
        public Task DoomAllEnemies(int value) { B.EnemyDoom += value; return Task.CompletedTask; }
        public bool ReleasesBoth => B._releasesBoth;
        public bool Has(PowerSpec power) => B.Powers.Any(p => p.Spec == power);
        public int Counter
        {
            get => B.Powers.First(p => p.Spec == spec).Counter;
            set
            {
                var i = B.Powers.FindIndex(p => p.Spec == spec);
                B.Powers[i] = B.Powers[i] with { Counter = value };
            }
        }
        public Task Lose(int value)
        {
            var i = B.Powers.FindIndex(p => p.Spec == spec);
            B.Powers[i] = B.Powers[i] with { Amount = B.Powers[i].Amount - value };
            if (B.Powers[i].Amount <= 0) B.Powers.RemoveAt(i);
            return Task.CompletedTask;
        }
        public Task DamageAllEnemies(int damage) { B.HitEnemy(damage); return Task.CompletedTask; }
    }

    private sealed class Context(Battle b, SimCard card, bool switches, bool playing = false) : Effects(b), ICardContext
    {
        public int this[string var] => card.Var(var);
        public int Ki(KiColor color) => color == KiColor.Red ? B.Red : B.Blue;
        // 今のカードは、効果が終わるまで数に入らない。「兄妹の版」では先に前へ出るので、手札にあるうちから数に入れる
        public int CrossingsThisCombat => B.Cross.Total + (switches && !playing ? 1 : 0);
        public override int CrossingsThisTurn => B.Cross.CountOn(B.Turn) + (switches && !playing ? 1 : 0);
        public int Charge => playing ? B.Charge : switches ? 0 : B.Charge + (B.HasFront && B.TypeOf(card.Spec) == B.Front ? 1 : 0);
        public int EnergySpent => playing ? B._energySpent : B.Energy;
        public int OtherCardsInHand => B.Hand.Count - (playing ? 0 : 1);
        public int OtherCardsInHandOf(DragonType type) => B.Hand.Count(c => B.TypeOf(c.Spec) == type) - (!playing && B.TypeOf(card.Spec) == type ? 1 : 0);
        public bool EnemyWillAttack => B.IncomingDamage > 0;
        public int OtherCardsThisTurn => B.CardsThisTurn;
        public int EnemyDoom => B.EnemyDoom;
        public int EnemyHp => B.EnemyHp;
        public int OwnDoom => B.OwnDoom;
        public int Block => B.Block;
        public Task LoseCharge() { B.Charge = 0; return Task.CompletedTask; }
        public Task AddToHand(CardSpec spec, int count)
        {
            for (var i = 0; i < count && B.Hand.Count < MaxHand; i++) B.Hand.Add(new(spec, card.Upgraded));
            return Task.CompletedTask;
        }
        public Task LoseOwnDoom(int amount) { B.OwnDoom = Math.Max(0, B.OwnDoom - amount); return Task.CompletedTask; }
        public Task FinishDoomed()
        {
            if (B.EnemyDoom >= B.EnemyHp) B.EnemyHp = 0;
            return Task.CompletedTask;
        }
        public int AmountOf(PowerSpec power) => B.Powers.FirstOrDefault(p => p.Spec == power)?.Amount ?? 0;
        public int OtherPurplesThisCombat => B.Cross.Purples;
        public int OtherAttacksThisTurn => B.AttacksThisTurn;
        public DeckCounts Deck => B.DeckCounts;
        public int SameKataThisTurn => B.KataOf(card) is { } kata ? B.KataCount(kata) : 0;
        public int KataKindsThisTurn => B.KataKinds + (SameKataThisTurn == 0 && B.KataOf(card) != null ? 1 : 0);

        public Task Attack(int damage, int hits = 1)
        {
            var played = new PlayedCard(B.TypeOf(card.Spec), true, card.Spec.Cost, false) { RepeatsKata = SameKataThisTurn > 0, Kata = B.KataOf(card) };
            damage += B.Powers.Sum(p => p.Spec.DamageBonus?.Invoke(p.Amount, played) ?? 0);
            if (B.EnemyVulnerable > 0) damage = damage * 3 / 2;
            for (var i = 0; i < hits && !B.Won; i++)
            {
                B.HitEnemy(damage);
                B.HitTotal++;
                foreach (var power in B.Powers.ToArray())
                    power.Spec.AfterHit?.Invoke(new PowerContext(B, power.Spec, power.Amount)).GetAwaiter().GetResult();
            }
            return Task.CompletedTask;
        }

        public Task<bool> TrySpendKi(KiColor color, int amount)
        {
            if (Ki(color) < amount) return Task.FromResult(false);
            B.GainKi(color, -amount);
            if (card.Spec.Vars.ContainsKey(V.Hakkei)) B.HakkeiCount++;
            return Task.FromResult(true);
        }

        public Task ApplyVulnerable(int amount) { B.EnemyVulnerable += amount; return Task.CompletedTask; }
        public Task ApplyDoom(int amount) { B.EnemyDoom += amount; return Task.CompletedTask; }
        public Task ApplyWeak(int amount) { B.EnemyWeak += amount; return Task.CompletedTask; }
        public Task FetchFromDraw(string name)
        {
            // 山札に何が残っているかは見てよい情報なので、並びを隠している間も同じ動きをする
            var i = B.Draw.FindIndex(c => c.Spec.Name == name);
            if (i < 0 || B.Hand.Count >= MaxHand) return Task.CompletedTask;
            B.Hand.Add(B.Draw[i]);
            B.Draw = [.. B.Draw.Where((_, j) => j != i)]; // 山札は先読みのコピーと共有しているので、書き換えない
            return Task.CompletedTask;
        }
        public Task LoseHp(int amount) { B.LoseHp(amount); return Task.CompletedTask; }
        public Task DiscardHand()
        {
            B.Discard.AddRange(B.Hand);
            B.Hand = [];
            return Task.CompletedTask;
        }
    }
}
