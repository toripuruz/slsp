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

    [Fact] public void Inheriting_needs_a_kata() => Damage(12, AllOut);
    [Fact] public void Inheriting_takes_the_last_kata() => Damage(7 +  12 + 8, PalmStrike, AllOut);
    [Fact] public void Inheriting_grows_with_every_repeat() => Damage(8 + 9 +  12 + 16, Vanguard, DrivingPunch, AllOut);
    [Fact] public void Inheriting_counts_as_the_kata_it_took() => Damage(5 + 12 + 8 + 12 + 16, StepIn, AllOut, AllOut);
    [Fact] public void Only_the_last_kata_is_inherited() => Damage(8 + 9 + 7 +  12 + 8, Vanguard, DrivingPunch, PalmStrike, AllOut);
    [Fact] public void Undaunted_inherits_too() => Block(8 + 5 + 3, Parry, Undaunted);
    [Fact] public void Strikes_have_no_kata_or_color()
    {
        Damage(8 + 6 + 12 + 8, Vanguard, Strike, AllOut);
        Assert.Equal(0, UseAll(Vanguard, Defend, Strike).CrossTotal);
    }
    [Fact] public void SingleMind_grows_the_repeated_kata_only() => Damage(6 + 7 + 7 + (7 + 2) + 9, SingleMind, Strike, PalmStrike, PalmStrike, PalmStrike, DrivingPunch);
    [Fact] public void SingleMind_also_counts_inherited_katas() => Damage(5 + 12 + 8 + (5 + 2), SingleMind, StepIn, AllOut, StepIn);

    [Fact] public void LinkedPalms_counts_its_own_kata() => Damage(6 + 3, LinkedPalms);
    [Fact] public void LinkedPalms_ignores_repeats() => Damage(8 + 8 + 6 + 6, Vanguard, Vanguard, LinkedPalms);
    [Fact] public void CircleStep_counts_kinds() => Block(5 + 2 * 3, Vanguard, StepIn, CircleStep);
    [Fact] public void Demonstration_draws_more_with_three_kinds() { Draws(1, Vanguard, Demonstration); Draws(2, Vanguard, StepIn, Demonstration); }
    [Fact] public void SecretArt_doubles_with_three_kinds() { Damage(8 + 18, Vanguard, SecretArt); Damage(8 + 5 + 36, Vanguard, StepIn, SecretArt); }
    [Fact] public void EndlessForms_answers_only_new_katas() => Damage(8 + 2 + 8 + 6 + 5 + 2, EndlessForms, Vanguard, Vanguard, Strike, StepIn);

    [Fact]
    public void EndlessForms_grows_after_a_turn_with_three_kinds()
    {
        var b = UseAll(EndlessForms, Vanguard, StepIn);
        b.EndTurn();
        Assert.Equal(3, b.Powers.Single().Amount);
        b.EndTurn(); // 構えの1種類だけのターンでは増えない
        Assert.Equal(3, b.Powers.Single().Amount);
    }

    /// <summary>コモンは、最初に取っても無駄にならないように、1枚だけで使っても決まった効果が出る。</summary>
    [Fact]
    public void Commons_do_not_need_a_combo() => Assert.All(CardSet.Kata.Rewards.Where(c => c.Rarity == SpecRarity.Common), c =>
    {
        Assert.True(c.Kata != null || c.InheritsKata, c.Name);
        Assert.True((c.Extra == null || c.Vars.ContainsKey(V.PerDeck)) && c.IsPrimed == null, c.Name);
    });

    [Fact]
    public void Deck_cards_grow_with_what_was_picked()
    {
        int Extra(CardSpec card, params CardSpec[] picked)
        {
            SimCard[] deck = [.. StartingDeck.Append(card).Concat(picked).Select(s => new SimCard(s))];
            var b = CardSet.Kata.NewBattle(Dummy, deck, 74, 1);
            return b.Extra(new(card));
        }
        // 最初のデッキの型は、先駆けの拳と後詰めの掌だけ。ストライクと防御は型を持たない
        Assert.Equal(3 * 1, Extra(Signature));
        Assert.Equal(3 * 3, Extra(Signature, DrivingPunch, CrushingFist, StepIn, AllOut));
        Assert.Equal(2 * 5, Extra(HundredFlowers));
        Assert.Equal(2 * 6, Extra(HundredFlowers, Parry, Parry));
        Assert.Equal(2 * 1, Extra(PairedWings, DrivingPunch, StepIn));
        Assert.Equal(2 * 3, Extra(PairedWings, DrivingPunch, StepIn, Parry, PalmStrike));
    }

    [Fact]
    public void Deck_counts_do_not_change_during_a_battle()
    {
        var b = CardSet.Kata.NewBattle(Dummy, StartingDeck.Append(PairedWings).Select(s => new SimCard(s)), 74, 1);
        var before = b.DeckCounts;
        b.EndTurn();
        Assert.Equal(before, b.Clone().DeckCounts);
    }

    [Fact]
    public void AxeKick_and_PalmStrike_apply_their_debuffs()
    {
        Assert.Equal(1, UseAll(AxeKick).EnemyVulnerable);
        Assert.Equal(1, UseAll(PalmStrike).EnemyWeak);
    }

    [Fact]
    public void Rewards_are_three_different_cards_mostly_common()
    {
        var rng = new SimRandom(1);
        var offers = Enumerable.Range(0, 2000).Select(_ => Runs.Offer(CardSet.Kata.Rewards, rng.Next)).ToArray();
        Assert.All(offers, o => Assert.Equal(3, o.Distinct().Count()));
        Assert.InRange(offers.SelectMany(o => o).Average(c => c.Rarity == SpecRarity.Common ? 1.0 : 0), 0.57, 0.63);
    }

    [Fact] public void Ascension_grows_with_crossings() => Damage(8 + 8 + 16 + 24, Vanguard, CircleStep, Vanguard, Ascension);
    [Fact]
    public void TwinDragonPalm_always_crosses_and_flips_the_next_color()
    {
        Assert.Equal(1, UseAll(TwinDragonPalm).CrossTotal);
        Assert.Equal(1, UseAll(TwinDragonPalm, Vanguard).CrossTotal);
        Assert.Equal(1, UseAll(Vanguard, TwinDragonPalm, CircleStep).CrossTotal);
        Assert.Equal(2, UseAll(Vanguard, TwinDragonPalm, Vanguard).CrossTotal);
        Damage(8 + 2, Resonance, TwinDragonPalm);
    }
    [Fact] public void Resonance_grows_with_each_crossing() => Damage(8 + 2 + 8 + 3, Resonance, Vanguard, CircleStep, Vanguard);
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
        b.Hand = [new(AllOut), new(CircleStep)];
        b.Play(0);
        Assert.Equal(12 + 8, before - b.EnemyHp);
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
