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

    [Fact] public void Strike() => Check(Use(Balance.Strike), damage: 6);
    [Fact] public void Strike_upgraded() => Check(Use(Balance.Strike, upgraded: true), damage: 9);
    [Fact] public void Defend() => Check(Use(Balance.Defend), block: 5);

    [Fact] public void CrushingFist_with_hakkei() => Check(Use(Balance.CrushingFist, red: 2), damage: 21);
    [Fact] public void CrushingFist_keeps_ki_when_short() => Check(Use(Balance.CrushingFist, red: 1), damage: 12, red: 1);
    [Fact] public void Hakkei_ignores_the_other_color() => Check(Use(Balance.CrushingFist, blue: 6), damage: 12, blue: 6);
    [Fact] public void FlowingStrikes_plain() => Check(Use(Balance.FlowingStrikes), damage: 6);
    [Fact] public void FlowingStrikes_with_hakkei() => Check(Use(Balance.FlowingStrikes, blue: 3), damage: 15, blue: 1);

    [Fact] public void IronStance() => Check(Use(Balance.IronStance), block: 7, red: 2);
    [Fact] public void Skybreaker_spends_all_red() => Check(Use(Balance.RedDragonSkybreaker, red: 6), damage: 60);
    [Fact] public void Skybreaker_without_ki() => Check(Use(Balance.RedDragonSkybreaker), damage: 24);
    [Fact] public void SwallowTriple() => Check(Use(Balance.SwallowTriple), damage: 9);
    [Fact] public void FlowingParry() => Check(Use(Balance.FlowingParry), block: 6, blue: 2);
    [Fact] public void Flurry_spends_all_blue() => Check(Use(Balance.BlueDragonFlurry, blue: 4), damage: 30);

    [Fact] public void Palm_pays_both_and_gains_none() => Check(Use(Balance.TwinDragonPalm, 2, 1), damage: 18, red: 1);
    [Fact] public void Purple_is_unplayable_without_both() =>
        Assert.Throws<InvalidOperationException>(() => Use(Balance.TwinDragonPalm, red: 6));

    [Fact]
    public void Combo_refunds_ki_only_after_crossing()
    {
        Check(Use(Balance.CrimsonAzureCombo, 1, 1), damage: 18);
        Check(Use(Balance.CrimsonAzureCombo, 1, 1, setup: b =>
        {
            b.Cross.Record(b.Turn, Red);
            b.Cross.Record(b.Turn, Blue);
        }), damage: 18, red: 1, blue: 1);
    }

    [Fact] public void InSync() => Check(Use(Balance.InSync), block: 6, red: 1, blue: 1);
    [Fact] public void InSync_upgraded() => Check(Use(Balance.InSync, upgraded: true), block: 9, red: 1, blue: 1);
    [Fact] public void BackToBack() => Check(Use(Balance.BackToBack, red: 2), block: 8, red: 2, blue: 1);

    [Fact]
    public void CoiledPunch_grows_each_time_it_is_retained()
    {
        var b = Use(Balance.CoiledPunch, setup: b => { b.EndTurn(); b.EndTurn(); });
        Check(b, damage: 12 + 5 * 2);
    }

    [Fact]
    public void Ki_is_kept_between_turns()
    {
        var b = Use(Balance.IronStance);
        b.EndTurn();
        Assert.Equal(2, b.Red);
    }

    [Fact] public void BattleCry() => Assert.Equal((4, 1), (Force(Use(Balance.BattleCry)), Use(Balance.BattleCry).Red));
    private static int Force(Battle b) => b.Powers.FirstOrDefault(p => p.Spec == Balance.CoiledForce)?.Amount ?? 0;
    [Fact] public void PiercingForce_doubles_with_hakkei() => Check(Use(Balance.PiercingForce, red: 3), damage: 28);
    [Fact] public void PiercingForce_plain() => Check(Use(Balance.PiercingForce, red: 2), damage: 14, red: 2);
    [Fact] public void SpiralThrust() => Check(Use(Balance.SpiralThrust, 1, 1), damage: 12);
    [Fact] public void Ascension() => Check(Use(Balance.VioletDragonAscension, 3, 3), damage: 45, red: 1, blue: 1);

    [Fact]
    public void Purple_finishers_count_other_purple_cards_this_combat()
    {
        var b = new Battle(Dummy, [], 74, 6, 1) { Energy = 99 };
        b.Hand = [.. new[] { Balance.TwinDragonPalm, Balance.InStride, Balance.SpiralThrust, Balance.VioletDragonAscension }.Select(s => new SimCard(s))];
        for (var i = 0; i < 4; i++) b.Play(0);
        Assert.Equal(6 * 3 + (4 + 2) * 3 + (15 + 2 * 3) * 3, 200 - b.EnemyHp);
    }

    [Fact] public void InStride_returns_the_ki_when_even() => Check(Use(Balance.InStride, 2, 2), block: 7, red: 2, blue: 2);

    [Fact]
    public void DragonBlood_costs_hp_and_is_exhausted()
    {
        var b = Use(Balance.DragonBlood);
        Assert.Equal((71, 4, 4), (b.Hp, b.Red, b.Energy));
        Assert.Empty(b.Discard);
    }

    [Fact]
    public void Every_power_has_readable_text() => Assert.All(Balance.All.Where(c => c.Power != null), c =>
        Assert.Contains("7", CardText.PowerDescription(new SimPower(c.Power!, 7))));

    [Theory]
    [InlineData("StraightPunch", 10, 0)]
    [InlineData("RoundhouseKick", 7, 0)]
    [InlineData("LeapBack", 0, 4)]
    [InlineData("SelfDefense", 0, 16)]
    [InlineData("QuakeStomp", 9, 0)]
    [InlineData("IronShoulder", 12, 6)]
    [InlineData("LowSweep", 6, 0)]
    [InlineData("PressurePoints", 6, 0)]
    public void Generic_cards_need_no_ki(string name, int damage, int block) =>
        Check(Use(Balance.All.Single(c => c.Name == name)), damage, block);

    [Fact] public void IronWall() => Check(Use(Balance.IronWall, red: 1), block: 13, red: 1);
    [Fact] public void IronWall_with_hakkei() => Check(Use(Balance.IronWall, red: 2), block: 20);
    [Fact] public void DeflectingPalms() => Check(Use(Balance.DeflectingPalms), damage: 6, block: 6);
    [Fact] public void TwinDragonGuard() => Check(Use(Balance.TwinDragonGuard, 1, 1), block: 13);
    [Fact] public void ReadTheFlow() => Assert.Equal((5, 2), (Use(Balance.ReadTheFlow).Block, Use(Balance.ReadTheFlow).CardsDrawnByEffects));

    [Fact]
    public void Immovable_readies_the_next_red_attack()
    {
        var b = Use(Balance.Immovable);
        Assert.Equal((7, 3), (b.Block, Force(b)));
    }

    [Fact] public void GlidingStep_counts_other_attacks() => Assert.Equal(3 * 4, UseAll(Balance.Strike, Balance.Strike, Balance.GlidingStep).Block);
    [Fact] public void CircleWalk_counts_crossings() => Assert.Equal(5 + 6 + 4, UseAll(Balance.Strike, Balance.Defend, Balance.CircleWalk).Block);

    [Fact]
    public void Regroup_is_exhausted()
    {
        var b = Use(Balance.Regroup, red: 2);
        Check(b, red: 2, blue: 1);
        Assert.Equal(2, b.CardsDrawnByEffects);
        Assert.Empty(b.Discard);
    }

    [Fact]
    public void SecretPill_gives_energy_and_a_card()
    {
        var b = Use(Balance.SecretPill);
        Assert.Equal((5, 1), (b.Energy, b.CardsDrawnByEffects));
        Assert.Empty(b.Discard);
    }

    [Fact] public void DeepBreath() => Assert.Equal(3, Use(Balance.DeepBreath).CardsDrawnByEffects);

    [Fact]
    public void Vulnerable_multiplies_later_attacks_this_turn_and_wears_off()
    {
        var b = UseAll(Balance.QuakeStomp, Balance.Strike);
        Assert.Equal(9 + 9, 200 - b.EnemyHp);
        b.EndTurn();
        Assert.Equal(0, b.EnemyVulnerable);
    }

    [Fact]
    public void Weak_and_IronShirt_reduce_the_next_attack()
    {
        var b = new Battle(new("敵", 200, [(20, 1)]), [], 74, 0, 1) { Energy = 9 };
        b.Hand = [new SimCard(Balance.LowSweep), new SimCard(Balance.IronShirt)];
        b.Play(0);
        b.Play(0);
        b.EndTurn();
        Assert.Equal(74 - (15 - 3), b.Hp);
        Assert.Equal(20, b.IncomingDamage);
    }

    /// <summary>気が十分ある状態から、手札を左から順に使う。</summary>
    private static Battle UseAll(params CardSpec[] cards)
    {
        var b = new Battle(Dummy, [], 74, 6, 1) { Energy = 99 };
        b.Hand = [.. cards.Select(s => new SimCard(s))];
        for (var i = 0; i < cards.Length; i++) b.Play(0);
        return b;
    }

    [Fact]
    public void CoiledForce_waits_for_the_next_red_attack()
    {
        var b = UseAll(Balance.BattleCry, Balance.SwallowTriple, Balance.TwinDragonPalm, Balance.Strike, Balance.Strike);
        Assert.Equal(3 * 3 + 6 * 3 + (6 + 4) + 6, 200 - b.EnemyHp);
        Assert.Equal(0, Force(b));
    }

    [Fact]
    public void YinYangPalm_grows_with_crossings_of_the_whole_combat()
    {
        var b = UseAll(Balance.Strike, Balance.Defend);
        b.EndTurn();
        (b.Red, b.Blue) = (1, 1);
        b.Hand = [new SimCard(Balance.YinYangPalm)];
        b.Play(0);
        Assert.Equal(6 + 14 + 3, 200 - b.EnemyHp);
    }

    [Fact]
    public void Resonance_helps_at_once_and_grows_with_each_crossing()
    {
        var b = UseAll(Balance.Resonance, Balance.Strike, Balance.Defend, Balance.Strike, Balance.TwinDragonPalm);
        Assert.Equal(6 + 6 + (6 + 3 + 2) * 3, 200 - b.EnemyHp);
    }

    [Fact]
    public void OneBlowCreed_only_helps_heavy_red_attacks() =>
        Assert.Equal(12 + 5 + 6 + 9, 200 - UseAll(Balance.OneBlowCreed, Balance.CoiledPunch, Balance.Strike, Balance.SwallowTriple).EnemyHp);

    [Fact]
    public void BlueMastery_helps_each_blue_hit() =>
        Assert.Equal(5 * 3 + 6, 200 - UseAll(Balance.BlueMastery, Balance.SwallowTriple, Balance.Strike).EnemyHp);

    [Fact]
    public void Shadowless_counts_other_attacks() =>
        Assert.Equal(6 + 2 * 5, 200 - UseAll(Balance.Strike, Balance.Defend, Balance.BlueDragonShadowless).EnemyHp);

    [Fact] public void FlowingForm_blocks_per_hit() => Assert.Equal(3, UseAll(Balance.FlowingForm, Balance.SwallowTriple).Block);
    [Fact] public void Unyielding_reacts_to_heavy_cards() => Assert.Equal(7, UseAll(Balance.Unyielding, Balance.CoiledPunch, Balance.Strike).Block);

    [Fact]
    public void Powers_do_not_react_to_the_card_that_grants_them()
    {
        Assert.Equal(0, UseAll(Balance.VioletBreath).Block);
        Assert.Equal(4, UseAll(Balance.VioletBreath, Balance.VioletBreath).Block);
    }

    [Fact]
    public void EndlessCombo_fires_every_ten_hits()
    {
        var b = UseAll(Balance.EndlessCombo, Balance.SwallowTriple, Balance.SwallowTriple, Balance.SwallowTriple, Balance.SwallowTriple);
        Assert.Equal(12 * 3 + 12, 200 - b.EnemyHp);
    }

    [Fact]
    public void CrimsonAzureFlow_works_twice_a_turn()
    {
        // 双龍掌を3回使って3ずつ払い、戻るのは最初の2回だけ。次のターンはまた戻る
        var b = new Battle(Dummy, [], 74, 6, 1) { Energy = 99 };
        b.Hand = [.. new[] { Balance.CrimsonAzureFlow, Balance.TwinDragonPalm, Balance.TwinDragonPalm, Balance.TwinDragonPalm }.Select(s => new SimCard(s))];
        for (var i = 0; i < 4; i++) b.Play(0);
        Assert.Equal((6 - 1 - 3 + 2, 6 - 1 - 3 + 2), (b.Red, b.Blue));
        b.EndTurn();
        b.Play(0);
        Assert.Equal((4, 4), (b.Red, b.Blue));
    }

    [Fact]
    public void AUn_pays_once_a_turn()
    {
        var b = UseAll(Balance.AUn, Balance.Strike, Balance.Defend, Balance.Strike);
        Assert.Equal(99 - 2 - 3 + 1, b.Energy);
        Assert.Equal(1, b.CardsDrawnByEffects);
    }

    [Fact]
    public void MountainStance_needs_a_turn_without_attacks()
    {
        var calm = UseAll(Balance.MountainStance, Balance.Defend);
        calm.EndTurn();
        Assert.Equal(4, Force(calm));
        var busy = UseAll(Balance.MountainStance, Balance.Strike);
        busy.EndTurn();
        Assert.Equal(0, Force(busy));
    }

    [Fact]
    public void Sunset_gets_cheaper_when_retained()
    {
        var b = new Battle(Dummy, [new SimCard(Balance.RedDragonSunset)], 74, 0, 1);
        Assert.False(b.CanPlay(b.Hand[0]));
        b.EndTurn();
        Assert.Equal(3, b.Hand[0].Cost);
        b.Play(0);
        Check(b, damage: 38);
    }

    [Fact]
    public void Autoplayer_beats_a_weak_enemy()
    {
        var deck = Balance.StartingDeck.Select(s => new SimCard(s));
        Assert.True(AutoPlayer.Run(new Battle(new("弱い敵", 30, [(5, 1)]), deck, 74, 1, 1)).Won);
    }
}

/// <summary>自動で戦うAIが、見えない情報を使わず、まともに学べているか。</summary>
public class BrainTests
{
    private static readonly EnemyPlan Weak = new("弱い敵", 30, [(5, 1)]);
    private static Battle NewBattle(int seed = 1) => new(Weak, Balance.StartingDeck.Select(s => new SimCard(s)), 74, 1, seed);

    [Fact]
    public void Imagining_reorders_the_draw_pile_without_changing_the_battle()
    {
        var b = NewBattle();
        var order = b.Draw.ToArray();
        var orders = Enumerable.Range(0, 20).Select(b.Imagine).ToArray();
        Assert.Equal(order, b.Draw);
        Assert.All(orders, o => Assert.Equal(order.Select(c => c.Spec.Name).Order(), o.Draw.Select(c => c.Spec.Name).Order()));
        Assert.Contains(orders, o => !o.Draw.Select(c => c.Spec).SequenceEqual(order.Select(c => c.Spec)));
    }

    [Fact]
    public void Decision_does_not_depend_on_the_hidden_draw_order()
    {
        var brain = new Brain(new ValueNet());
        var b = NewBattle();
        var line = brain.Decide(b, new Random(1));
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(line, brain.Decide(b.Imagine(seed), new Random(1)));
    }

    [Fact]
    public void A_little_training_is_enough_to_beat_a_weak_enemy()
    {
        var brain = new Brain(Trainer.Train(2, 400, _ => { }));
        Assert.All(Enumerable.Range(0, 20), i => Assert.True(brain.Run(NewBattle(i), i).Won));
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
        var loc = Load(lang, "cards");
        foreach (var spec in DuoCards.All)
        {
            var id = Id(spec.Name);
            var used = Regex.Matches(loc[$"{id}.description"], @"\{(\w+)").Select(m => m.Groups[1].Value).Where(v => v != "IfUpgraded").ToArray();
            // 今使った時の合計は、上乗せがあるカードにだけMODが付ける
            Assert.Equal(spec.Extra != null, used.Contains("ShowsTotal"));
            Assert.All(used.Except(["ShowsTotal", "Total"]), v => Assert.True(spec.Vars.ContainsKey(v), $"{id} に変数 {v} がない"));
        }
    }

    [Theory]
    [InlineData("cards")]
    [InlineData("powers")]
    [InlineData("card_keywords")]
    [InlineData("relics")]
    [InlineData("potions")]
    [InlineData("static_hover_tips")]
    public void Both_languages_have_the_same_entries(string file) =>
        Assert.Equal(Load("jpn", file).Keys, Load("eng", file).Keys);

    /// <summary>MOD側の書き忘れに、ゲームを起動せずに気づくため。</summary>
    [Fact]
    public void Every_card_and_power_has_a_class_in_the_mod()
    {
        var cards = File.ReadAllText(Path.Combine(Root, "src/TwinDragonsMod/TwinDragonsModCode/Cards/Cards.cs"));
        Assert.All(DuoCards.All, c => Assert.Contains($"public sealed class {c.Name}", cards));

        var powers = string.Concat(Directory.GetFiles(Path.Combine(Root, "src/TwinDragonsMod/TwinDragonsModCode/Powers")).Select(File.ReadAllText));
        var loc = Load("jpn", "powers");
        Assert.All(DuoCards.All.Where(c => c.Power != null).Select(c => c.Power!.Name), name =>
        {
            Assert.Contains($"public sealed class {name}()", powers);
            Assert.Contains($"Apply<{name}>", powers);
            Assert.True(loc.ContainsKey($"{Id(name)}.smartDescription"), name);
        });
    }

    [Theory]
    [InlineData("relics", "Relics", "DragonRelic", "flavor")]
    [InlineData("potions", "Potions", "DragonPotion", "description")]
    public void Every_relic_and_potion_has_a_text_and_an_icon(string file, string folder, string parent, string last)
    {
        var code = string.Concat(Directory.GetFiles(Path.Combine(Root, "src/TwinDragonsMod/TwinDragonsModCode", folder)).Select(File.ReadAllText));
        var names = Regex.Matches(code, $@"public sealed class (\w+) : {parent}\b").Select(m => m.Groups[1].Value).ToArray();
        Assert.NotEmpty(names);
        var loc = Load("jpn", file);
        foreach (var name in names)
        {
            foreach (var part in new[] { "title", "description", last }) Assert.Contains($"{Id(name)}.{part}", loc.Keys);
            var image = Id(name)["TWINDRAGONSMOD-".Length..].ToLowerInvariant();
            foreach (var end in new[] { "", "_outline" })
                Assert.True(File.Exists(Path.Combine(Root, $"src/TwinDragonsMod/TwinDragonsMod/images/{file}/{image}{end}.png")), image + end);
        }
    }

    private static string Root
    {
        get
        {
            var dir = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(dir, "src"))) dir = Path.GetDirectoryName(dir)!;
            return dir;
        }
    }

    private static string Id(string name) => "TWINDRAGONSMOD-" + Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToUpperInvariant();

    private static Dictionary<string, string> Load(string lang, string file) => JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(Root, $"src/TwinDragonsMod/TwinDragonsMod/localization/{lang}/{file}.json")))!;
}
