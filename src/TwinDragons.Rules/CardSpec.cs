namespace TwinDragons.Rules;

/// <summary>通常時と強化後の数値。</summary>
public readonly record struct Num(int Base, int Upgraded)
{
    public int Delta => Upgraded - Base;
    public int For(bool upgraded) => upgraded ? Upgraded : Base;
    public static implicit operator Num(int value) => new(value, value);
}

public enum SpecKind { Attack, Skill }
public enum SpecRarity { Basic, Common, Uncommon, Rare }

/// <summary>
/// カード1枚の定義。数値と効果をここに1度だけ書き、MODとシミュレーターの両方で同じものを使う。
/// </summary>
public sealed record CardSpec(
    string Name,
    DragonType Type,
    SpecKind Kind,
    SpecRarity Rarity,
    int Cost,
    IReadOnlyDictionary<string, Num> Vars,
    Func<ICardContext, Task> Play)
{
    /// <summary>紫龍の気コスト。使う時に払う。</summary>
    public int RedCost { get; init; }
    public int BlueCost { get; init; }
    public bool Retain { get; init; }

    /// <summary>条件が満たされていて、手札で光らせたい時にtrue。</summary>
    public Func<ICardState, bool>? IsPrimed { get; init; }
}

/// <summary>Varsで使う名前。ローカライズの {Damage:diff()} などと対応する。</summary>
public static class V
{
    public const string Damage = "Damage";
    public const string Block = "Block";
    public const string Hits = "Hits";
    /// <summary>発勁に必要な気の数。</summary>
    public const string Hakkei = "Hakkei";
    /// <summary>発勁や条件達成で増える量。</summary>
    public const string Bonus = "Bonus";
    public const string PerKi = "PerKi";
    public const string RedKi = "RedKi";
    public const string BlueKi = "BlueKi";
    public const string Energy = "Energy";
    /// <summary>保留するたびに増えるダメージ。</summary>
    public const string RetainGrowth = "RetainGrowth";
}

/// <summary>見るだけの戦闘状態。</summary>
public interface ICardState
{
    /// <summary>強化や戦闘中の変化を反映した、カードの現在の数値。</summary>
    int this[string var] { get; }
    int Ki(KiColor color);
    int CrossingsThisTurn { get; }
}

/// <summary>カードの効果から呼べる操作。MODではゲーム本体、シミュレーターでは簡易戦闘が実行する。</summary>
public interface ICardContext : ICardState
{
    Task Attack(int damage, int hits = 1);
    Task GainBlock(int amount);
    Task GainKi(KiColor color, int amount);
    /// <summary>気がamount以上ある時だけ消費する。足りなければ何も減らさずfalse。</summary>
    Task<bool> TrySpendKi(KiColor color, int amount);
    Task GainEnergy(int amount);
}

public static class CardContextExtensions
{
    public static async Task<int> SpendAllKi(this ICardContext c, KiColor color)
    {
        var amount = c.Ki(color);
        if (amount > 0) await c.TrySpendKi(color, amount);
        return amount;
    }

    public static async Task Harmony(this ICardContext c)
    {
        var (red, blue) = KiRules.Harmony(c.Ki(KiColor.Red), c.Ki(KiColor.Blue));
        if (red > 0) await c.GainKi(KiColor.Red, red);
        if (blue > 0) await c.GainKi(KiColor.Blue, blue);
    }
}
