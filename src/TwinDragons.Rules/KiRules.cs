namespace TwinDragons.Rules;

public enum KiColor { Red, Blue }

/// <summary>カードの型。共通は交差に関わらない。</summary>
public enum DragonType { Neutral, Red, Blue, Purple }

/// <summary>「気の版」だけで使う、気の計算。今のMODでは使わない。</summary>
public static class KiRules
{
    public const int KiCap = 6;

    public static int Clamp(int amount) => Math.Clamp(amount, 0, KiCap);

    /// <summary>調和: 少ない方の気を1得る。同じ数なら両方を1得る。</summary>
    public static (int Red, int Blue) Harmony(int red, int blue) =>
        red == blue ? (1, 1) : red < blue ? (1, 0) : (0, 1);
}

/// <summary>
/// 交差の判定。赤龍の次に青龍、または青龍の次に赤龍を使うと1回と数える。
/// ターンが変わると最初からになり、紫龍と共通が間に入っても途切れない。
/// </summary>
public sealed class CrossTracker
{
    private int _turn = -1;
    private DragonType? _last;
    private int _count;

    /// <summary>「型の版」だけで使う。最後に使った色を次のターンに残す。</summary>
    public bool KeepsColor { get; init; }
    /// <summary>「兄妹の版」では、最後に使った色が、前に立っている方を表す。</summary>
    public DragonType? LastColor { get => _last; init => _last = value; }

    /// <summary>この戦闘で交差した回数。</summary>
    public int Total { get; private set; }

    /// <summary>この戦闘で使った紫龍のカードの枚数。</summary>
    public int Purples { get; private set; }

    public int CountOn(int turn) => turn == _turn ? _count : 0;

    /// <returns>今回のカードで交差したらtrue。リプレイの2回目以降はfirstInSeriesをfalseにする。</returns>
    public bool Record(int turn, DragonType type, bool firstInSeries = true)
    {
        if (turn != _turn)
        {
            _turn = turn;
            if (!KeepsColor) _last = null;
            _count = 0;
        }
        if (firstInSeries && type == DragonType.Purple) Purples++;
        if (!firstInSeries || type is not (DragonType.Red or DragonType.Blue)) return false;

        var crossed = _last != null && _last != type;
        _last = type;
        if (crossed)
        {
            _count++;
            Total++;
        }
        return crossed;
    }

    /// <summary>「型の版」だけで使う。色に関係なく1回交差させる。次に交差する色も入れ替わる。</summary>
    public void Force(int turn)
    {
        Record(turn, DragonType.Neutral);
        _count++;
        Total++;
        _last = _last switch { DragonType.Red => DragonType.Blue, DragonType.Blue => DragonType.Red, _ => null };
    }

    /// <summary>この後の戦闘に影響する状態を1つの数にまとめたもの。</summary>
    public int GetState() => HashCode.Combine(_last, _count, Total, Purples);

    public CrossTracker Clone() => (CrossTracker)MemberwiseClone();
}
