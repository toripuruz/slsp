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
        var b = new Battle(Dummy, [], 74, 0, 1) { Energy = 99 };
        b.Hand = [.. cards.Select(s => new SimCard(s))];
        foreach (var _ in cards) b.Play(0);
        return b;
    }

    private static void Damage(int expected, params CardSpec[] cards) => Assert.Equal(expected, 1000 - UseAll(cards).EnemyHp);
    private static void Block(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).Block);
    private static void Draws(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).CardsDrawnByEffects);

    [Fact] public void Repeating_a_kata_powers_up_red() => Damage(8 + 16 + 14, Vanguard, CrushingFist);
    [Fact] public void Another_kata_does_not() => Damage(4 + 16, StepIn, CrushingFist);
    [Fact] public void Repeating_survives_other_cards_in_between() => Damage(8 + 7 + 2 * 2 + 16 + 14, Vanguard, PalmStrike, CrushingFist);
    [Fact] public void Strikes_have_no_kata_or_color()
    {
        Damage(6 + 16 + 7 + 2 * 2, Strike, CrushingFist, PalmStrike);
        Assert.Equal(0, UseAll(Vanguard, Defend, Strike).CrossTotal);
    }
    [Fact] public void AxeKick_grows_with_every_kick() => Damage(4 + 4 + 14 + 34, StepIn, StepIn, AxeKick);
    [Fact] public void StepIn_draws_only_when_repeated() { Draws(0, StepIn); Draws(1, StepIn, StepIn); }
    [Fact] public void DigIn_stacks_on_blue_steps() => Block(5 + 2 + 7 + 4, CircleStep, DigIn);
    [Fact] public void SingleMind_adds_to_repeated_attacks_of_any_color() => Damage(6 + 11 + 11 + 4, SingleMind, Strike, PalmStrike, PalmStrike);

    [Fact] public void PalmStrike_counts_its_own_kata() => Damage(7 + 2, PalmStrike);
    [Fact] public void PalmStrike_ignores_repeats() => Damage(8 + 8 + 7 + 4, Vanguard, Vanguard, PalmStrike);
    [Fact] public void CircleStep_counts_kinds() => Block(5 + 2 * 3, Vanguard, StepIn, CircleStep);
    [Fact] public void WhirlKick_needs_another_kata() { Draws(0, WhirlKick); Draws(0, StepIn, WhirlKick); Draws(1, Vanguard, WhirlKick); }
    [Fact] public void Demonstration_draws_more_with_three_kinds() { Draws(1, Vanguard, Demonstration); Draws(2, Vanguard, StepIn, Demonstration); }
    [Fact] public void SecretArt_doubles_with_three_kinds() { Damage(8 + 18, Vanguard, SecretArt); Damage(8 + 4 + 36, Vanguard, StepIn, SecretArt); }
    [Fact] public void EndlessForms_answers_only_new_katas() => Damage(8 + 2 + 8 + 6 + 4 + 2, EndlessForms, Vanguard, Vanguard, Strike, StepIn);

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
    public void A_new_turn_forgets_katas_but_not_the_combat_total()
    {
        var b = UseAll(Vanguard, CircleStep);
        b.EndTurn();
        b.Hand = [new(CrushingFist), new(YinYangPalm)];
        b.Play(0);
        b.Play(0);
        Assert.Equal(8 + 16 + 7 + 2, 1000 - b.EnemyHp);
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
            Assert.Equal(spec == Strike || spec == Defend, spec.Kata == null);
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
