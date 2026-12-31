using TwinDragons.Rules;
using TwinDragons.Simulator;
using Xunit;
using static TwinDragons.Simulator.DuoCards;

namespace TwinDragons.Tests;

/// <summary>試作中の「兄妹の版」のルールとカードが、説明どおりに働くか。</summary>
public class DuoTests
{
    private static readonly EnemyPlan Dummy = new("的", 1000, [(0, 0)]);

    private static Battle Start(params CardSpec[] cards)
    {
        var b = CardSet.Duo.NewBattle(Dummy, [], 74, 1);
        b.Energy = 99;
        b.Hand = [.. cards.Select(s => new SimCard(s))];
        return b;
    }

    private static Battle UseAll(params CardSpec[] cards)
    {
        var b = Start(cards);
        foreach (var _ in cards) b.Play(0);
        return b;
    }

    private static void Damage(int expected, params CardSpec[] cards) => Assert.Equal(expected, 1000 - UseAll(cards).EnemyHp);
    private static void Block(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).Block);

    private static int EndDamage(Battle b)
    {
        var before = b.EnemyHp;
        b.EndTurn();
        return before - b.EnemyHp;
    }

    [Fact]
    public void The_owner_of_the_last_card_stands_in_front()
    {
        Assert.Equal(DragonType.Red, UseAll().Front);
        Assert.Equal(DragonType.Blue, UseAll(PalmStrike).Front);
        Assert.Equal(DragonType.Blue, UseAll(PalmStrike, Strike, Defend, LeapBack).Front);
        Assert.Equal(DragonType.Red, UseAll(PalmStrike, StepIn).Front);
        Assert.Equal(DragonType.Blue, UseAll(BackToBack).Front);
        Assert.Equal(DragonType.Red, UseAll(BackToBack, BackToBack).Front);
    }

    [Fact]
    public void Only_a_change_of_front_counts() => Assert.Equal(3, UseAll(StepIn, PalmStrike, PalmStrike, Strike, StepIn, BackToBack).CrossTotal);

    [Fact]
    public void Sister_strikes_and_brother_draws_at_the_end_of_the_turn()
    {
        Assert.Equal(StartBlow, EndDamage(UseAll()));
        var b = CardSet.Duo.NewBattle(Dummy, Enumerable.Repeat(new SimCard(PalmStrike), 20), 74, 1);
        b.Play(0);
        Assert.Equal(0, EndDamage(b));
        Assert.Equal(6, b.Hand.Count);
        b.EndTurn(); // 使わなくても、前にいる方は変わらない
        Assert.Equal(6, b.Hand.Count);
        b.Hand[0] = new(StepIn);
        b.Play(0);
        b.EndTurn();
        Assert.Equal(5, b.Hand.Count);
    }

    [Fact]
    public void A_win_at_the_end_of_the_turn_stops_the_enemy()
    {
        var b = CardSet.Duo.NewBattle(new("的", StartBlow, [(99, 1)]), [], 74, 1);
        b.EndTurn();
        Assert.True(b.Won);
        Assert.Equal(74, b.Hp);
    }

    [Fact]
    public void Looking_ahead_does_not_change_the_real_battle()
    {
        var b = UseAll(StepIn);
        var hits = b.LastHits.ToArray();
        b.Clone().EndTurn();
        Assert.Equal(hits, b.LastHits);
    }

    [Fact]
    public void Unison_makes_both_act()
    {
        var b = CardSet.Duo.NewBattle(Dummy, Enumerable.Repeat(new SimCard(Strike), 20), 74, 1);
        b.Hand[0] = new(Unison);
        b.Play(0);
        Assert.Equal(StartBlow, EndDamage(b));
        Assert.Equal(6, b.Hand.Count);
    }

    [Fact] public void Stomp_grows_the_blow() => Assert.Equal(StartBlow + 4, EndDamage(UseAll(Stomp, Stomp)));
    [Fact] public void AllOut_adds_the_blow() => Damage(6 + 14 + StartBlow + 2, Stomp, AllOut);
    [Fact] public void Sunset_repeats_the_blow() => Damage(6 + 2 * (StartBlow + 2), Stomp, Sunset);
    [Fact] public void Undaunted_needs_the_sister_already_in_front() { Block(6 + 5, Undaunted); Block(7 + 6, Parry, Undaunted); }
    [Fact] public void Signature_counts_red_cards()
    {
        var b = CardSet.Duo.NewBattle(Dummy, [new(StepIn), new(Stomp), new(PalmStrike)], 74, 1);
        Assert.Equal(3 * 2, b.Extra(new(Signature)));
    }

    [Fact]
    public void SingleMind_grows_only_behind_the_sister()
    {
        var b = UseAll(SingleMind);
        Assert.Equal(StartBlow, EndDamage(b));
        Assert.Equal(StartBlow + 2, EndDamage(b));
        b = UseAll(SingleMind, PalmStrike);
        b.EndTurn();
        b.Hand = [new(StepIn)];
        b.Play(0);
        Assert.Equal(StartBlow, EndDamage(b));
    }

    [Fact]
    public void ThousandArts_answers_every_card_and_grows_behind_the_brother()
    {
        var b = UseAll(ThousandArts, Strike, Defend);
        Assert.Equal(1000 - 6 - 2, b.EnemyHp);
        b.EndTurn();
        b.Hand = [new(Defend)];
        b.Play(0);
        Assert.Equal(1000 - 6 - 2 - 2, b.EnemyHp);
    }

    [Fact]
    public void Hand_cards_do_not_count_themselves()
    {
        var b = Start(LinkedPalms, Strike, Strike);
        Assert.Equal(2 * 2, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - 5 - 2 * 2, b.EnemyHp);
    }

    [Fact]
    public void Switch_cards_count_their_own_switch_in_hand_and_in_play()
    {
        var b = Start(TwinDragonPalm, CircleWalk);
        Assert.Equal(3, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - 5 - 3, b.EnemyHp);
        Assert.Equal(6, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(4 + 6, b.Block);
    }

    [Fact] public void YinYangPalm_counts_the_whole_combat() => Damage(5 + 5 + 6 + 3, BackToBack, BackToBack, YinYangPalm);

    [Fact]
    public void CrimsonAzureKick_pays_back_from_the_second_switch()
    {
        Assert.Equal(99 - 1, UseAll(CrimsonAzureKick).Energy);
        Assert.Equal(99 - 1 - 1 + 1, UseAll(PalmStrike, CrimsonAzureKick).Energy);
    }

    [Fact]
    public void Resonance_answers_switches_and_grows_after_two()
    {
        var b = UseAll(Resonance, QuickChange, Strike);
        Assert.Equal(1000 - 2 - 6, b.EnemyHp);
        b.EndTurn(); // 共鳴と早替わりで2回
        Assert.Equal(3, b.Powers.First(p => p.Spec == Resonance.Power).Amount);
    }

    [Fact] public void Parry_draws_next_turn() => Assert.Equal(1, UseAll(Parry).ExtraDraw);
    [Fact] public void MindsEye_grows_the_read() => Assert.Equal(StartRead + 1, UseAll(MindsEye).Powers.First(p => p.Spec == BrotherRead).Amount);

    [Fact]
    public void Every_card_has_complete_text()
    {
        foreach (var spec in All)
            foreach (var upgraded in new[] { false, true })
            {
                var text = CardText.Name(new(spec, upgraded)) + CardText.Description(new(spec, upgraded));
                Assert.DoesNotMatch(@"[{}]", text);
                foreach (var num in spec.Vars.Values) Assert.Matches($@"(?<!\d){num.For(upgraded)}(?!\d)", text);
            }
        Assert.All(CardSet.Duo.Powers.Where(p => p != Unison.Power), p => Assert.Contains("7", CardText.PowerDescription(new SimPower(p, 7))));
    }
}
