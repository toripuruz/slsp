using System.Text.Json;
using System.Text.RegularExpressions;
using TwinDragons.Rules;
using TwinDragons.Simulator;
using Xunit;
using static TwinDragons.Rules.DragonType;

namespace TwinDragons.Tests;

public class CrossTests
{
    private static int Count(params DragonType[] types)
    {
        var t = new CrossTracker();
        foreach (var type in types) t.Record(1, type);
        return t.CountOn(1);
    }

    [Fact] public void First_card_never_crosses() => Assert.Equal(0, Count(Red));
    [Fact] public void Same_color_does_not_cross() => Assert.Equal(0, Count(Red, Red));
    [Fact] public void Alternating_counts_each_switch() => Assert.Equal(3, Count(Red, Blue, Red, Blue));
    [Fact] public void Purple_and_neutral_do_not_break_the_chain() => Assert.Equal(1, Count(Red, Purple, Neutral, Blue));

    [Fact]
    public void New_turn_starts_over()
    {
        var t = new CrossTracker();
        t.Record(1, Red);
        t.Record(1, Blue);
        Assert.False(t.Record(2, Red));
        Assert.Equal(0, t.CountOn(2));
    }

    [Fact]
    public void Count_is_zero_on_a_new_turn_before_any_card()
    {
        var t = new CrossTracker();
        t.Record(1, Red);
        t.Record(1, Blue);
        Assert.Equal(0, t.CountOn(2));
    }

    [Fact]
    public void Replays_do_not_add()
    {
        var t = new CrossTracker();
        t.Record(1, Red);
        Assert.True(t.Record(1, Blue));
        Assert.False(t.Record(1, Blue, firstInSeries: false));
        Assert.Equal(1, t.CountOn(1));
    }
}

public class KiTests
{
    [Theory]
    [InlineData(2, 2, 1, 1)]
    [InlineData(1, 3, 1, 0)]
    [InlineData(3, 1, 0, 1)]
    public void Harmony_gives_the_lower_color(int red, int blue, int gainRed, int gainBlue) =>
        Assert.Equal((gainRed, gainBlue), KiRules.Harmony(red, blue));

    [Fact] public void Ki_is_capped_at_six() => Assert.Equal(6, KiRules.Clamp(9));
}

public class CardTests
{
    private static readonly EnemyPlan Dummy = new("的", 200, [(0, 0)]);

    /// <summary>手札をそのカードだけにして使い、使った後の状態を返す。</summary>
    private static Battle Use(CardSpec spec, int red = 0, int blue = 0, bool upgraded = false, Action<Battle>? setup = null)
    {
        var b = new Battle(Dummy, [new SimCard(spec, upgraded)], 74, 0, 1) { Red = red, Blue = blue };
        setup?.Invoke(b);
        b.Play(0);
        return b;
    }

    private static void Check(Battle b, int damage = 0, int block = 0, int red = 0, int blue = 0) =>
        Assert.Equal((damage, block, red, blue), (200 - b.EnemyHp, b.Block, b.Red, b.Blue));

    [Fact] public void Strike() => Check(Use(Balance.Strike), damage: 6, red: 1);
    [Fact] public void Strike_upgraded() => Check(Use(Balance.Strike, upgraded: true), damage: 9, red: 1);
    [Fact] public void Defend() => Check(Use(Balance.Defend), block: 5, blue: 1);

    [Fact] public void CrushingFist_with_hakkei() => Check(Use(Balance.CrushingFist, red: 2), damage: 18, red: 1);
    // 自分が生む気では発勁に届かない
    [Fact] public void CrushingFist_cannot_fund_itself() => Check(Use(Balance.CrushingFist, red: 1), damage: 12, red: 2);
    [Fact] public void Hakkei_ignores_the_other_color() => Check(Use(Balance.CrushingFist, blue: 6), damage: 12, red: 1, blue: 6);
    [Fact] public void FlowingStrikes_plain() => Check(Use(Balance.FlowingStrikes), damage: 6, blue: 1);
    [Fact] public void FlowingStrikes_with_hakkei() => Check(Use(Balance.FlowingStrikes, blue: 3), damage: 12, blue: 2);

    [Fact] public void IronStance() => Check(Use(Balance.IronStance), block: 7, red: 2);
    [Fact] public void Skybreaker_spends_all_red() => Check(Use(Balance.RedDragonSkybreaker, red: 6), damage: 50, red: 1);
    [Fact] public void Skybreaker_without_ki() => Check(Use(Balance.RedDragonSkybreaker), damage: 20, red: 1);
    [Fact] public void SwallowTriple() => Check(Use(Balance.SwallowTriple), damage: 9, blue: 1);
    [Fact] public void FlowingParry() => Check(Use(Balance.FlowingParry), block: 8, blue: 1);
    [Fact] public void Flurry_spends_all_blue() => Check(Use(Balance.BlueDragonFlurry, blue: 4), damage: 24, blue: 1);

    [Fact] public void Palm_pays_both_and_gains_none() => Check(Use(Balance.TwinDragonPalm, 2, 1), damage: 15, red: 1);
    [Fact] public void Purple_is_unplayable_without_both() =>
        Assert.Throws<InvalidOperationException>(() => Use(Balance.TwinDragonPalm, red: 6));

    [Fact]
    public void Combo_refunds_energy_only_after_crossing()
    {
        Assert.Equal(2, Use(Balance.CrimsonAzureCombo, 1, 1).Energy);
        Assert.Equal(3, Use(Balance.CrimsonAzureCombo, 1, 1, setup: b =>
        {
            b.Cross.Record(b.Turn, Red);
            b.Cross.Record(b.Turn, Blue);
        }).Energy);
    }

    [Fact] public void InSync() => Check(Use(Balance.InSync), red: 1, blue: 1);
    [Fact] public void InSync_upgraded() => Check(Use(Balance.InSync, upgraded: true), block: 3, red: 1, blue: 1);
    [Fact] public void BackToBack() => Check(Use(Balance.BackToBack, red: 2), block: 8, red: 2, blue: 1);

    [Fact]
    public void CoiledPunch_grows_each_time_it_is_retained()
    {
        var b = Use(Balance.CoiledPunch, setup: b => { b.EndTurn(); b.EndTurn(); });
        Check(b, damage: 12 + 5 * 2, red: 1);
    }

    [Fact]
    public void Ki_is_kept_between_turns()
    {
        var b = Use(Balance.Strike);
        b.EndTurn();
        Assert.Equal(1, b.Red);
    }

    [Fact]
    public void Autoplayer_beats_a_weak_enemy()
    {
        var deck = Balance.StartingDeck.Select(s => new SimCard(s));
        Assert.True(AutoPlayer.Run(new Battle(new("弱い敵", 30, [(5, 1)]), deck, 74, 1, 1)).Won);
    }
}

/// <summary>カードの説明文が、存在しない変数を使っていないか調べる。ゲーム内では文字化けの原因になる。</summary>
public class LocalizationTests
{
    [Theory]
    [InlineData("jpn")]
    [InlineData("eng")]
    public void Descriptions_only_use_existing_vars(string lang)
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "src"))) dir = Path.GetDirectoryName(dir)!;
        var file = Path.Combine(dir, $"src/TwinDragonsMod/TwinDragonsMod/localization/{lang}/cards.json");
        var loc = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file))!;

        foreach (var spec in Balance.All)
        {
            var id = "TWINDRAGONSMOD-" + Regex.Replace(spec.Name, "(?<!^)([A-Z])", "_$1").ToUpperInvariant();
            var used = Regex.Matches(loc[$"{id}.description"], @"\{(\w+)").Select(m => m.Groups[1].Value).Where(v => v != "IfUpgraded");
            Assert.All(used, v => Assert.True(spec.Vars.ContainsKey(v), $"{id} に変数 {v} がない"));
        }
    }
}
