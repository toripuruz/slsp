using System.Text.RegularExpressions;
using TwinDragons.Rules;
using TwinDragons.Simulator;
using Xunit;
using static TwinDragons.Simulator.KataCards;

namespace TwinDragons.Tests;

/// <summary>試作中の「型の版」のカードが、説明どおりに働くか。</summary>
public class KataTests
{
    private static readonly EnemyPlan Dummy = new("的", 1000, [(0, 0)]);

    private static Battle UseAll(params CardSpec[] cards)
    {
        var b = new Battle(Dummy, [], 74, 0, 1, keepsStance: true) { Energy = 99 };
        b.Hand = [.. cards.Select(s => new SimCard(s))];
        foreach (var _ in cards) b.Play(0);
        return b;
    }

    private static void Damage(int expected, params CardSpec[] cards) => Assert.Equal(expected, 1000 - UseAll(cards).EnemyHp);
    private static void Block(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).Block);
    private static void Draws(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).CardsDrawnByEffects);

    [Fact] public void Heavy_red_needs_a_kata_to_inherit() => Damage(10, CrushingFist);
    [Fact] public void Heavy_red_takes_the_last_kata() => Damage(7 + 2 + 10 + 8, PalmStrike, CrushingFist);
    [Fact] public void Heavy_red_grows_with_every_repeat() => Damage(8 + 9 + 10 + 16, Vanguard, DrivingPunch, CrushingFist);
    [Fact] public void Heavy_red_counts_as_the_kata_it_took() => Damage(5 + 10 + 8 + 10 + 16, StepIn, CrushingFist, CrushingFist);
    [Fact] public void Only_the_last_kata_is_inherited() => Damage(8 + 9 + 7 + 2 * 2 + 10 + 8, Vanguard, DrivingPunch, PalmStrike, CrushingFist);
    [Fact] public void Strikes_have_no_kata_or_color()
    {
        Damage(6 + 10 + 7 + 2, Strike, CrushingFist, PalmStrike);
        Damage(8 + 6 + 10 + 8, Vanguard, Strike, CrushingFist);
        Assert.Equal(0, UseAll(Vanguard, Defend, Strike).CrossTotal);
    }
    [Fact]
    public void AxeKick_applies_vulnerable_per_repeat_after_the_hit()
    {
        var b = UseAll(StepIn, StepIn, AxeKick);
        Assert.Equal((5 + 5 + 14, 2), (1000 - b.EnemyHp, b.EnemyVulnerable));
        Assert.Equal(0, UseAll(AxeKick).EnemyVulnerable);
    }
    [Fact] public void DigIn_stacks_on_blue_steps() => Block(5 + 2 + 5 + 3, CircleStep, DigIn);
    [Fact] public void SingleMind_adds_to_repeated_attacks_of_any_color() => Damage(6 + 11 + 11 + 4, SingleMind, Strike, PalmStrike, PalmStrike);

    [Fact] public void PalmStrike_counts_its_own_kata() => Damage(7 + 2, PalmStrike);
    [Fact] public void PalmStrike_ignores_repeats() => Damage(8 + 8 + 7 + 4, Vanguard, Vanguard, PalmStrike);
    [Fact] public void CircleStep_counts_kinds() => Block(5 + 2 * 3, Vanguard, StepIn, CircleStep);
    [Fact] public void WhirlKick_needs_another_kata() { Draws(0, WhirlKick); Draws(0, StepIn, WhirlKick); Draws(1, Vanguard, WhirlKick); }
    [Fact] public void Demonstration_draws_more_with_three_kinds() { Draws(1, Vanguard, Demonstration); Draws(2, Vanguard, StepIn, Demonstration); }
    [Fact] public void SecretArt_doubles_with_three_kinds() { Damage(8 + 18, Vanguard, SecretArt); Damage(8 + 5 + 36, Vanguard, StepIn, SecretArt); }
    [Fact] public void EndlessForms_answers_only_new_katas() => Damage(8 + 2 + 8 + 6 + 5 + 2, EndlessForms, Vanguard, Vanguard, Strike, StepIn);

    [Fact] public void Ascension_grows_with_crossings() => Damage(8 + 8 + 16 + 24, Vanguard, CircleStep, Vanguard, Ascension);
    [Fact]
    public void TwinDragonPalm_always_crosses_and_flips_the_next_color()
    {
        Assert.Equal(1, UseAll(TwinDragonPalm).CrossTotal);
        Assert.Equal(1, UseAll(TwinDragonPalm, Vanguard).CrossTotal);
        Assert.Equal(1, UseAll(Vanguard, TwinDragonPalm, CircleStep).CrossTotal);
        Assert.Equal(2, UseAll(Vanguard, TwinDragonPalm, Vanguard).CrossTotal);
        Damage(8 + 3, Resonance, TwinDragonPalm);
    }
    [Fact] public void Resonance_answers_each_crossing() => Damage(8 + 3 + 8 + 3, Resonance, Vanguard, CircleStep, Vanguard);
    [Fact] public void CrimsonAzureKick_refunds_after_a_crossing() => Assert.Equal(99 - 3 + 1, UseAll(Vanguard, CircleStep, CrimsonAzureKick).Energy);

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void The_siblings_call_each_other_from_the_draw_pile(bool sisterFirst, bool hidesDraws)
    {
        var (first, second) = sisterFirst ? (Vanguard, Rearguard) : (Rearguard, Vanguard);
        var b = new Battle(Dummy, [], 74, 0, 1, hidesDraws) { Hand = [new(first)], Draw = [new(Strike), new(second), new(Defend)] };
        var copy = b.Clone();
        copy.Play(0);
        Assert.Equal([second], copy.Hand.Select(c => c.Spec));
        Assert.Equal([Strike, Defend], copy.Draw.Select(c => c.Spec));
        copy.Play(0); // もう片方は捨て札にあるので、呼ばれない
        Assert.Empty(copy.Hand);
        Assert.Equal(1, copy.CrossTotal);
        Assert.Equal(3, b.Draw.Count); // コピー元の山札は変わらない
    }

    [Fact]
    public void The_stance_keeps_one_kata_and_the_color()
    {
        var b = UseAll(CircleStep, Vanguard, Vanguard, Strike);
        b.EndTurn();
        Assert.Equal((Kata.Fist, 1, 1, 0), (b.LastKata, b.KataCount(Kata.Fist), b.KataKinds, b.Cross.CountOn(b.Turn)));
        var before = b.EnemyHp;
        b.Hand = [new(CrushingFist), new(CircleStep)];
        b.Play(0);
        Assert.Equal(10 + 8, before - b.EnemyHp);
        b.Play(0);
        Assert.Equal(1, b.Cross.CountOn(b.Turn)); // 前のターンの赤龍と、今の青龍で交差
        Assert.Equal(5 + 2 * 2, b.Block);
    }

    [Fact]
    public void The_ki_version_has_no_stance()
    {
        var b = CardSet.Ki.NewBattle(Dummy, [], 74, 1);
        b.Hand = [new(Balance.Strike)];
        b.Play(0);
        b.EndTurn();
        b.Hand = [new(Balance.Defend)];
        b.Play(0);
        Assert.Equal(0, b.CrossTotal);
    }

    [Fact]
    public void Pendant_blocks_once_a_turn()
    {
        var b = CardSet.Kata.NewBattle(Dummy, [], 74, 1);
        b.Energy = 99;
        b.Hand = [.. new[] { Vanguard, Rearguard, Vanguard }.Select(s => new SimCard(s))];
        for (var i = 0; i < 3; i++) b.Play(0);
        Assert.Equal(7 + PendantBlock, b.Block);
    }

    [Fact]
    public void Every_card_has_a_kata_and_complete_text()
    {
        foreach (var spec in All)
        {
            Assert.Equal(spec == Strike || spec == Defend, spec.Kata == null && !spec.InheritsKata);
            foreach (var upgraded in new[] { false, true })
            {
                var text = CardText.Name(new(spec, upgraded)) + CardText.Description(new(spec, upgraded));
                Assert.DoesNotMatch(@"[{}]", text);
                // 数値がすべて説明文に出ているか
                foreach (var num in spec.Vars.Values) Assert.Matches($@"(?<!\d){num.For(upgraded)}(?!\d)", text);
            }
        }
        Assert.All(CardSet.Kata.Powers, p => Assert.Contains("7", CardText.PowerDescription(new SimPower(p, 7))));
    }
}
