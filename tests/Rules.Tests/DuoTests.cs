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

    private static int Amount(Battle b, PowerSpec power) => b.Powers.FirstOrDefault(p => p.Spec == power)?.Amount ?? 0;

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
    public void Charge_grows_only_with_cards_of_the_one_in_front()
    {
        Assert.Equal(2, UseAll(StepIn, Strike, LeapBack, StepIn).Charge);
        Assert.Equal(0, UseAll(StepIn, StepIn, Parry).Charge);
        Assert.Equal(1, UseAll(StepIn, StepIn, Parry, Parry).Charge);
        var b = UseAll(StepIn, StepIn);
        b.EndTurn();
        Assert.Equal(2, b.Charge);
        Assert.Equal(1000 - 10, b.EnemyHp); // 交代しなければ何も出ない
    }

    [Fact]
    public void The_sister_strikes_when_she_steps_back()
    {
        Damage(StartBlow, Parry);
        Damage(5 + 5 + 3 * StartBlow, StepIn, StepIn, Parry);
    }

    [Fact]
    public void The_brother_draws_and_makes_an_opening_when_he_steps_back()
    {
        var b = UseAll(Parry, Parry, Parry, Defend);
        Assert.Equal((2, 0), (b.Charge, b.CardsDrawnByEffects));
        b.Hand = [new(StepIn), new(StepIn)];
        Assert.Equal(3 * StartOpening, b.AttackBonus(b.Hand[0]));
        Assert.Equal(2, b.Charge); // 見積もっただけでは減らない
        b.Play(0);
        Assert.Equal(1, b.CardsDrawnByEffects);
        Assert.Equal(1000 - StartBlow - 5 - 3 * StartOpening, b.EnemyHp);
        b.Play(0);
        Assert.Equal(1000 - StartBlow - 5 - 3 * StartOpening - 5, b.EnemyHp); // 隙は1枚で使い切る
    }

    [Fact]
    public void An_opening_waits_for_an_attack_and_boosts_every_hit() =>
        Damage(StartBlow + StartBlow + 3 * (4 + StartOpening), Parry, QuickChange, Defend, LinkedPalms);

    [Fact]
    public void Cards_that_hand_over_switch_after_their_effect()
    {
        var b = UseAll(StepIn, YourTurn);
        Assert.Equal((DragonType.Blue, 1, 0), (b.Front, b.CrossTotal, b.Charge));
        Assert.Equal(1000 - 5 - 6 - 3 * StartBlow, b.EnemyHp);
        b = UseAll(PullingHand);
        Assert.Equal((DragonType.Red, 2), (b.Front, b.CrossTotal));
        Assert.Equal(StartOpening, Amount(b, Opening));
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
    public void Unison_releases_both()
    {
        var b = UseAll(Unison, Parry, StepIn); // 阿吽の呼吸で兄が前に出ている
        Assert.Equal(DragonType.Red, b.Front);
        Assert.Equal(1000 - StartBlow - 2 * StartBlow - 5 - 2 * StartOpening, b.EnemyHp);
    }

    [Fact] public void Stomp_grows_the_blow() => Damage(6 + 2 * (StartBlow + 1), Stomp, Parry);
    [Fact] public void AllOut_counts_its_own_charge() { Damage(5 + 10 + 2 * 4, StepIn, AllOut); Damage(StartBlow + 10 + StartOpening, Parry, AllOut); }
    [Fact] public void Undaunted_counts_charge() => Block(6 + 2 * 2, StepIn, Undaunted);
    [Fact] public void Sunset_keeps_the_charge() => Damage(5 + 12 + 3 * StartBlow + 3 * StartBlow, StepIn, Sunset, Parry);
    [Fact] public void Signature_counts_red_cards()
    {
        var b = CardSet.Duo.NewBattle(Dummy, [new(StepIn), new(Stomp), new(PalmStrike)], 74, 1);
        Assert.Equal(3 * 2, b.Extra(new(Signature)));
    }

    [Fact]
    public void SingleMind_grows_only_with_the_sister_in_front()
    {
        var b = UseAll(SingleMind);
        b.EndTurn();
        Assert.Equal(StartBlow + 2, Amount(b, SisterBlow));
        b.Hand = [new(Parry)];
        b.Play(0);
        b.EndTurn();
        Assert.Equal(StartBlow + 2, Amount(b, SisterBlow));
    }

    [Fact]
    public void ThousandArts_answers_every_card_and_grows_behind_the_brother()
    {
        var b = UseAll(ThousandArts, Strike, Defend);
        Assert.Equal(1000 - StartBlow - 6 - 2, b.EnemyHp);
        b.EndTurn();
        b.Hand = [new(Defend)];
        b.Play(0);
        Assert.Equal(1000 - StartBlow - 6 - 2 - 2, b.EnemyHp);
    }

    [Fact]
    public void Switch_cards_count_their_own_switch_in_hand_and_in_play()
    {
        var b = Start(TwinDragonPalm, CircleWalk);
        Assert.Equal(2, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - StartBlow - 5 - 2, b.EnemyHp);
        Assert.Equal(6, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(4 + 6, b.Block);
    }

    [Fact] public void YinYangPalm_counts_the_whole_combat() => Damage(StartBlow + 4 + 4 + StartOpening + StartBlow + 5 + 3, BackToBack, BackToBack, YinYangPalm);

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
        Assert.Equal(1000 - StartBlow - 2 - 6 - StartOpening, b.EnemyHp);
        b.EndTurn(); // 共鳴と早替わりで2回
        Assert.Equal(3, Amount(b, Resonance.Power!));
    }

    [Fact] public void MindsEye_grows_the_opening() => Assert.Equal(StartOpening + 1, Amount(UseAll(MindsEye), BrotherRead));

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
