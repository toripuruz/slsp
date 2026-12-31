namespace TwinDragons.Rules;

/// <summary>使い終わったカード。双龍以外のカードはTypeがNeutralになる。</summary>
/// <param name="BaseCost">書かれている元のコスト。戦闘中の増減は含めない。</param>
/// <param name="Crossed">このカードで交差したか。</param>
public readonly record struct PlayedCard(DragonType Type, bool IsAttack, int BaseCost, bool Crossed)
{
    /// <summary>「型の版」だけで使う。同じ型をこのターンに先に使っていたか。</summary>
    public bool RepeatsKata { get; init; }
    /// <summary>「型の版」だけで使う。このターンに初めての型だったか。型のないカードはどちらもfalse。</summary>
    public bool NewKata { get; init; }
    /// <summary>「型の版」だけで使う。引き継いだ型も反映した、使った時の型。</summary>
    public Kata? Kata { get; init; }
}

/// <summary>
/// パワー1種の定義。カードと同じく、MODとシミュレーターの両方で同じものを使う。
/// カードを使う前から付いていた分だけが働き、自分を付けたカードには反応しない。
/// </summary>
public sealed record PowerSpec(string Name)
{
    /// <summary>自分のアタックの、1回ごとのダメージに足す量。</summary>
    public Func<int, PlayedCard, int>? DamageBonus { get; init; }
    public Func<IPowerContext, PlayedCard, Task>? AfterCard { get; init; }
    /// <summary>自分のアタックが1回当たるたび。</summary>
    public Func<IPowerContext, Task>? AfterHit { get; init; }
    public Func<IPowerContext, Task>? TurnEnd { get; init; }
    /// <summary>「兄妹の版」だけで使う。交代した時、カードの効果より先に働く。Frontは下がる方、Chargeはそれまでのため。</summary>
    public Func<IPowerContext, Task>? SwitchOut { get; init; }
}

public interface IPowerContext : IEffects
{
    /// <summary>「型の版」だけで使う。このターンに使った型の種類。</summary>
    int KataKindsThisTurn => 0;
    /// <summary>「兄妹の版」だけで使う。前に立っている方。</summary>
    DragonType? Front => null;
    int Charge => 0;
    bool Has(PowerSpec power) => false;
    int Amount { get; }
    /// <summary>このパワーだけの数え場所。戦闘が終わるまで残る。</summary>
    int Counter { get; set; }
    /// <summary>このパワーを減らす。0になると消える。</summary>
    Task Lose(int amount);
    /// <summary>敵全体に与える。アタックではないので、当てた回数には入らない。</summary>
    Task DamageAllEnemies(int amount);
}
