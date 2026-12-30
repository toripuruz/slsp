namespace TwinDragons.Rules;

public enum KiColor { Red, Blue }

/// <summary>カードの型。共通は気を生まず、交差にも関わらない。</summary>
public enum DragonType { Neutral, Red, Blue, Purple }

/// <summary>気の計算。ゲーム本体に依存しないので、MODとシミュレーターの両方から使う。</summary>
public static class KiRules
{
    public static int Clamp(int amount) => Math.Clamp(amount, 0, Balance.KiCap);

    /// <summary>調和: 少ない方の気を1得る。同じ数なら両方を1得る。</summary>
    public static (int Red, int Blue) Harmony(int red, int blue) =>
        red == blue ? (1, 1) : red < blue ? (1, 0) : (0, 1);

    /// <summary>カードを使い終わった時に得る気の色。紫龍と共通は何も得ない。</summary>
    public static KiColor? KiFrom(DragonType type) => type switch
    {
        DragonType.Red => KiColor.Red,
        DragonType.Blue => KiColor.Blue,
        _ => null,
    };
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

    public int CountOn(int turn) => turn == _turn ? _count : 0;

    /// <returns>今回のカードで交差したらtrue。リプレイの2回目以降はfirstInSeriesをfalseにする。</returns>
    public bool Record(int turn, DragonType type, bool firstInSeries = true)
    {
        if (turn != _turn)
        {
            _turn = turn;
            _last = null;
            _count = 0;
        }
        if (!firstInSeries || type is not (DragonType.Red or DragonType.Blue)) return false;

        var crossed = _last != null && _last != type;
        _last = type;
        if (crossed) _count++;
        return crossed;
    }

    public CrossTracker Clone() => (CrossTracker)MemberwiseClone();
}
