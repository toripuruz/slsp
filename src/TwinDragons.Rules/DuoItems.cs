namespace TwinDragons.Rules;

/// <summary>双龍の専用レリックとポーションの数値と決まり。効果は MOD の Relics と Potions にある。</summary>
public static class DuoItems
{
    /// <summary>朝稽古の砂袋</summary>
    public const int SandbagCharge = 2;
    /// <summary>夜食の粥</summary>
    public const int PorridgeHeal = 5;
    /// <summary>袖の暗器</summary>
    public const int SleeveDoom = 3;
    /// <summary>対の鈴。何回目の交代ごとに鳴るか。</summary>
    public const int BellSwitches = 6;
    public const int BellDamage = 10, BellBlock = 10;
    /// <summary>おかわりの椀</summary>
    public const int BowlCharge = 3, BowlEnergy = 1;

    /// <summary>龍の息吹</summary>
    public const int BreathCharge = 3;
    /// <summary>鎮めの薬</summary>
    public const int SootheDoom = 20;

    /// <summary>半分この饅頭。交代した後に残るため。</summary>
    public static int HalfKept(int charge) => charge / 2;

    /// <summary>対の鈴が、この戦闘での今の交代で鳴るか。</summary>
    public static bool BellRings(int switchesThisCombat) => switchesThisCombat > 0 && switchesThisCombat % BellSwitches == 0;

    /// <summary>おかわりの椀。ためが増えて、3以上になったところか。もう3以上だった時は数えない。</summary>
    public static bool BowlFills(int before, int after) => before < BowlCharge && after >= BowlCharge;
}
