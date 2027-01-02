using TwinDragons.Rules;
using TwinDragons.Simulator;
using Xunit;
using static TwinDragons.Rules.DuoCards;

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
    private static void Draws(int expected, Battle b)
    {
        b.Play(0);
        Assert.Equal(expected, b.CardsDrawnByEffects);
    }
    private static void Block(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).Block);

    private static int Amount(Battle b, PowerSpec power) => b.Powers.FirstOrDefault(p => p.Spec == power)?.Amount ?? 0;

    [Fact]
    public void Only_strike_and_defend_have_no_owner() =>
        Assert.Equal([Strike, Defend], All.Where(c => c.Type == DragonType.Neutral));

    [Fact]
    public void The_owner_of_the_last_card_stands_in_front()
    {
        Assert.Equal(DragonType.Red, UseAll().Front);
        Assert.Equal(DragonType.Blue, UseAll(PalmStrike).Front);
        Assert.Equal(DragonType.Blue, UseAll(PalmStrike, Strike, Defend).Front);
        Assert.Equal(DragonType.Red, UseAll(PalmStrike, StepIn).Front);
        Assert.Equal(DragonType.Blue, UseAll(QuickChange).Front);
        Assert.Equal(DragonType.Red, UseAll(QuickChange, QuickChange).Front);
    }

    [Fact]
    public void Only_a_change_of_front_counts() => Assert.Equal(3, UseAll(StepIn, PalmStrike, PalmStrike, Strike, StepIn, QuickChange).CrossTotal);

    [Fact]
    public void Charge_grows_only_with_cards_of_the_one_in_front()
    {
        Assert.Equal(2, UseAll(StepIn, Strike, Defend, StepIn).Charge);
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
    public void The_brother_blocks_when_he_steps_back()
    {
        var b = UseAll(CraneStance, CraneStance, StepIn); // ため1
        Assert.Equal((2 * Gap, 0, 0), (b.Block, b.EnemyDoom, b.Charge));
    }

    [Fact]
    public void With_three_charge_the_brother_also_dooms()
    {
        var b = UseAll(CraneStance, CraneStance, CraneStance, CraneStance, StepIn); // ため3
        Assert.Equal((4 * Gap, 4 * Gap), (b.Block, b.EnemyDoom));
    }

    [Fact]
    public void Doom_kills_at_the_end_of_the_enemys_turn()
    {
        var b = CardSet.Duo.NewBattle(new("的", 20, [(7, 1)]), [], 74, 1);
        b.EnemyDoom = 19;
        b.EndTurn();
        Assert.False(b.Won); // 減らずに残る
        b.EnemyDoom++;
        b.EndTurn();
        Assert.Equal((true, 74 - 14), (b.Won, b.Hp)); // 敵の攻撃を受けた後に倒れる
        b = CardSet.Duo.NewBattle(new("的", 20, [(99, 1)]), [], 74, 1);
        b.EnemyDoom = 20;
        b.EndTurn();
        Assert.Equal((false, true), (b.Won, b.Lost));
    }

    [Fact]
    public void Cards_that_hand_over_switch_after_their_effect()
    {
        var b = UseAll(StepIn, YourTurn);
        Assert.Equal((DragonType.Blue, 1, 0), (b.Front, b.CrossTotal, b.Charge));
        Assert.Equal(1000 - 5 - 6 - 3 * StartBlow, b.EnemyHp);
        b = UseAll(PullingHand);
        Assert.Equal((DragonType.Red, 2), (b.Front, b.CrossTotal));
        Assert.Equal(6 + StartGuard, b.Block);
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
        Assert.Equal(1000 - StartBlow - 2 * StartBlow - 5, b.EnemyHp);
        Assert.Equal(6 + 2 * StartGuard, b.Block);
    }

    [Fact]
    public void Unison_draught_releases_both_for_one_turn()
    {
        var b = Start(Parry, StepIn);
        b.Powers.Add(new SimPower(UnisonDraught, 1));
        b.Play(0);
        Assert.Equal((1000 - StartBlow, 6 + StartGuard), (b.EnemyHp, b.Block));
        b.EndTurn();
        Assert.Equal(0, Amount(b, UnisonDraught));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(5, 2)]
    public void Shared_bun_keeps_half(int charge, int kept) => Assert.Equal(kept, DuoItems.HalfKept(charge));

    [Fact]
    public void Paired_bells_ring_every_sixth_switch() =>
        Assert.Equal([6, 12], Enumerable.Range(0, 15).Where(DuoItems.BellRings));

    [Theory]
    [InlineData(2, 3, true)]
    [InlineData(1, 5, true)]
    [InlineData(1, 2, false)]
    [InlineData(3, 4, false)]
    public void Bowl_fills_only_when_charge_reaches_three(int before, int after, bool fills) =>
        Assert.Equal(fills, DuoItems.BowlFills(before, after));

    [Fact] public void Stomp_grows_the_blow() => Damage(6 + 2 * (StartBlow + 1), Stomp, Parry);
    [Fact]
    public void AllOut_turns_own_doom_into_damage()
    {
        var b = UseAll(AllOut, AllOut);
        Assert.Equal((1000 - 16 - 16 - 6, 12, 74), (b.EnemyHp, b.OwnDoom, b.Hp));
    }

    [Fact]
    public void Own_doom_kills_at_the_end_of_the_own_turn_unless_Guts_helps()
    {
        var b = CardSet.Duo.NewBattle(Dummy, [], 9, 1);
        b.Energy = 99;
        b.Hand = [new(DrivingPunch), new(DrivingPunch), new(DrivingPunch)];
        b.Play(0);
        b.Play(0);
        Assert.False(b.IsDoomed);
        b.Play(0);
        Assert.True(b.IsDoomed);
        var guarded = b.Clone();
        guarded.Hand = [new(Guts)];
        guarded.Play(0);
        guarded.EndTurn();
        Assert.False(guarded.Lost);
        Assert.True(guarded.IsDoomed); // 次のターンには守りが切れる
        b.EndTurn();
        Assert.True(b.Lost);
    }

    [Fact]
    public void Winning_comes_before_own_doom()
    {
        var b = CardSet.Duo.NewBattle(new("的", 12, [(0, 0)]), [], 4, 1);
        b.Hand = [new(DrivingPunch)];
        b.Play(0);
        Assert.Equal((true, false), (b.Won, b.Lost));
    }

    [Fact]
    public void Rampage_rests_while_the_brother_is_in_front()
    {
        var b = UseAll(Rampage);
        b.EndTurn();
        Assert.Equal((1 + 3, 5), (b.Charge, b.OwnDoom));
        b.Hand = [new(Parry)];
        b.Play(0);
        b.EndTurn();
        Assert.Equal((0, 5), (b.Charge, b.OwnDoom));
    }

    [Fact]
    public void Scolding_turns_own_doom_into_block()
    {
        var b = UseAll(AllOut, Scolding);
        Assert.Equal((6 + 6, 0), (b.Block, b.OwnDoom));
    }

    [Fact] public void DeepBreath_calms_her_down() => Assert.Equal((1, 0), (UseAll(AllOut, DeepBreath).OwnDoom, UseAll(DeepBreath).OwnDoom));

    [Fact]
    public void HomeCooking_helps_only_the_next_turn()
    {
        var b = CardSet.Duo.NewBattle(Dummy, [.. Enumerable.Repeat(new SimCard(Strike), 30)], 74, 1);
        b.Hand = [new(HomeCooking)];
        b.Play(0);
        b.EndTurn();
        Assert.Equal((6, 4), (b.Hand.Count, b.Energy));
        b.EndTurn();
        Assert.Equal((5, 3), (b.Hand.Count, b.Energy));
    }

    [Fact]
    public void OldTrade_finishes_at_once()
    {
        var b = UseAll(OldTrade);
        Assert.False(b.Won);
        b.EnemyDoom = b.EnemyHp - 14;
        b.Hand = [new(OldTrade)];
        b.Play(0);
        Assert.True(b.Won);
    }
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
        Assert.Equal(2, b.EnemyDoom);
        b.EndTurn();
        b.Hand = [new(Defend)];
        b.Play(0);
        Assert.Equal(2 + 2, b.EnemyDoom);
    }

    [Fact]
    public void Switch_cards_count_their_own_switch_in_hand_and_in_play()
    {
        var b = Start(TwinDragonPalm, TwinDragonPalm);
        Assert.Equal(2, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - StartBlow - 5 - 2, b.EnemyHp);
        Assert.Equal(4, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - StartBlow - 5 - 2 - 5 - 4, b.EnemyHp);
    }

    [Fact] public void YinYangPalm_counts_the_whole_combat() => Damage(StartBlow + StartBlow + 5 + 3, QuickChange, QuickChange, YinYangPalm);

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
        Assert.Equal(1000 - StartBlow - 2 - 6, b.EnemyHp);
        b.EndTurn(); // 共鳴と早替わりで2回
        Assert.Equal(3, Amount(b, Resonance.Power!));
    }

    [Fact] public void MindsEye_grows_the_guard() => Assert.Equal(StartGuard + 2, Amount(UseAll(MindsEye), BrotherGuard));

    [Fact]
    public void The_pool_is_as_big_as_a_base_characters()
    {
        int Of(SpecRarity r) => All.Count(c => c.Rarity == r && !c.MultiplayerOnly);
        Assert.Equal((4, 20, 35, 25, 2, 5), (Of(SpecRarity.Basic), Of(SpecRarity.Common), Of(SpecRarity.Uncommon), Of(SpecRarity.Rare), Of(SpecRarity.Ancient), All.Count(c => c.MultiplayerOnly)));
        Assert.Equal(80, CardSet.Duo.Rewards.Length);
        Assert.Equal(CardSet.Duo.Powers.Length, CardSet.Duo.Powers.Distinct().Count());
    }

    private static readonly int Blow = StartBlow, Gap = StartGuard;

    [Fact] public void Flex_adds_charge_on_top_of_its_own() => Assert.Equal(2, UseAll(Flex).Charge);
    [Fact] public void ExplosiveForce_spends_the_charge()
    {
        var b = UseAll(StepIn, ExplosiveForce);
        Assert.Equal((1000 - 5 - 4 - 2 * 6, 0, DragonType.Red), (b.EnemyHp, b.Charge, b.Front));
    }
    [Fact] public void FierceTiger_answers_charge() => Damage(5 + 3 + 6, FierceTiger, StepIn, Strike);
    [Fact] public void OnceMore_uses_the_blow_and_keeps_the_charge() => Assert.Equal((1000 - 5 - 3 * Blow, 2), (UseAll(StepIn, OnceMore).EnemyHp, UseAll(StepIn, OnceMore).Charge));
    [Fact] public void Headlong_doubles_the_charge_from_cards() => Assert.Equal(1 + 2 + 2, UseAll(Headlong, StepIn, StepIn).Charge);
    [Fact] public void SkyShaker_doubles_the_charge() => Assert.Equal(4, UseAll(StepIn, SkyShaker).Charge);
    [Fact] public void AllHands_counts_other_red_cards_in_hand()
    {
        var b = Start(AllHands, StepIn, Parry, StepIn);
        Assert.Equal(16, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal(1000 - 10 - 16, b.EnemyHp);
    }
    [Fact]
    public void FlameDance_spends_all_energy()
    {
        var b = Start(FlameDance);
        b.Energy = 3;
        b.Play(0);
        Assert.Equal((1000 - 27, 0), (b.EnemyHp, b.Energy));
    }
    [Fact]
    public void CraneStance_looks_at_the_front_at_the_start_of_the_turn()
    {
        var b = CardSet.Duo.NewBattle(Dummy, Enumerable.Repeat(new SimCard(Strike), 20), 74, 1);
        b.Hand[0] = new(CraneStance);
        b.Play(0);
        b.EndTurn();
        Assert.Equal((6, 0), (b.Hand.Count, b.CardsDrawnByEffects));
    }

    private static readonly EnemyPlan Striker = new("的", 1000, [(50, 2)]);

    [Fact]
    public void SoreLoser_grows_only_with_own_doom()
    {
        var b = UseAll(SoreLoser, DrivingPunch, DrivingPunch);
        Assert.Equal((2, 1000 - 12 - 13), (Amount(b, Strength), b.EnemyHp));
        b = CardSet.Duo.NewBattle(Dummy with { Attacks = [(5, 3)] }, [], 74, 1);
        b.Hand = [new(SoreLoser)];
        b.Play(0);
        b.EndTurn();
        Assert.Equal(0, Amount(b, Strength));
    }
    [Fact]
    public void Guts_keeps_one_hp_for_one_turn()
    {
        var b = CardSet.Duo.NewBattle(Striker, [], 74, 1);
        b.Hand = [new(Guts)];
        b.Play(0);
        b.EndTurn();
        Assert.Equal((1, false), (b.Hp, b.Lost));
        b.EndTurn();
        Assert.True(b.Lost);
    }
    [Fact]
    public void Reckless_throws_the_whole_hand()
    {
        var b = Start(Reckless, Strike, Defend, Parry);
        Assert.Equal(18, b.Extra(b.Hand[0]));
        b.Play(0);
        Assert.Equal((1000 - 18, 0, 4), (b.EnemyHp, b.Hand.Count, b.Discard.Count));
    }
    [Fact]
    public void HundredPaces_gets_cheaper_with_charge_and_spends_it()
    {
        var b = Start(StepIn, StepIn, HundredPaces);
        b.Play(0);
        b.Play(0);
        Assert.Equal(3, b.CostOf(b.Hand[0]));
        b.Play(0);
        Assert.Equal((99 - 3, 0, 1000 - 10 - 32), (b.Energy, b.Charge, b.EnemyHp));
    }
    [Fact]
    public void PressurePoint_dooms_three_turns_later()
    {
        var b = UseAll(PressurePoint);
        b.EndTurn();
        b.EndTurn();
        Assert.Equal(0, b.EnemyDoom);
        b.EndTurn();
        Assert.Equal(30, b.EnemyDoom);
        b.EndTurn();
        Assert.Equal(30, b.EnemyDoom);
    }
    [Fact]
    public void OneMove_doubles_only_as_the_first_card()
    {
        Doom(36, OneMove);
        Doom(18, Strike, OneMove);
    }

    private static void Doom(int expected, params CardSpec[] cards) => Assert.Equal(expected, UseAll(cards).EnemyDoom);

    [Fact] public void Parry_blocks_and_dooms() => Assert.Equal((6, 4), (UseAll(Parry).Block, UseAll(Parry).EnemyDoom));
    [Fact] public void Rally_gives_vigor_to_one_attack() => Damage(3 * (4 + 6) + 2 * Blow + 6, Rally, LinkedPalms, Strike);
    [Fact] public void HundredFlowers_counts_names()
    {
        var b = CardSet.Duo.NewBattle(Dummy, [new(Strike), new(Strike), new(Parry)], 74, 1);
        b.Hand = [new(HundredFlowers)];
        b.Play(0);
        Assert.Equal(8 + 2 * 2, b.EnemyDoom);
    }
    [Fact] public void Clarity_dooms_without_charge() => Doom(Gap, Clarity, QuickChange);
    [Fact] public void ShadowlessKick_hits_once_more_through_doom()
    {
        Damage(Blow + 2 * 7, ShadowlessKick);
        Damage(Blow + 3 * 7, Parry, ShadowlessKick);
    }
    [Fact] public void Neutralize_looks_at_the_enemy()
    {
        Doom(0, Neutralize);
        var b = CardSet.Duo.NewBattle(new("的", 1000, [(5, 1)]), [], 74, 1);
        b.Hand = [new(Neutralize)];
        b.Play(0);
        Assert.Equal(8, b.EnemyDoom);
    }
    [Fact] public void FlowingWater_dooms_for_every_gain_of_block() => Doom(4 * 2, FlowingWater, Defend, Defend, QuickChange, StepIn);
    [Fact] public void ThousandHands_turns_all_block_into_doom() => Doom(5 + 10, Defend, ThousandHands);
    [Fact] public void HiddenPoint_doubles_the_doom() => Doom(2 * 8, Parry, Parry, HiddenPoint);
    [Fact] public void StrikeFirst_repeats_only_the_next_card() => Damage(Blow + 14 + 7, StrikeFirst, PalmStrike, PalmStrike);
    [Fact] public void Clairvoyance_fills_the_hand() => Draws(7 - 2, Start(Clairvoyance, Strike, Strike));
    [Fact]
    public void WaterMirror_keeps_block_for_one_turn()
    {
        var b = UseAll(WaterMirror);
        b.EndTurn();
        Assert.Equal(14, b.Block);
        b.EndTurn();
        Assert.Equal(0, b.Block);
    }

    [Fact]
    public void ThreeLegged_switches_twice_and_draws()
    {
        var b = UseAll(ThreeLegged);
        Assert.Equal((DragonType.Red, 2, 3 + Gap, 1), (b.Front, b.CrossTotal, b.Block, b.CardsDrawnByEffects));
    }
    [Fact] public void Telepathy_draws_on_the_second_switch() => Assert.Equal(2, UseAll(Telepathy, QuickChange, QuickChange).CardsDrawnByEffects);
    [Fact] public void CoverEachOther_blocks_on_switches() => Block(2 + Gap + 3, CoverEachOther, QuickChange);
    [Fact] public void WildDance_gains_strength_on_switches() => Assert.Equal(2, Amount(UseAll(WildDance, QuickChange, QuickChange), Strength));
    [Fact] public void Combination_releases_both()
    {
        var b = UseAll(StepIn, StepIn, StepIn, Combination, StepIn); // 次の交代は、いつもどおり兄だけ
        Assert.Equal((1000 - 15 - 4 * Blow - 12 - 5, 4 * Gap + Gap, 4 * Gap), (b.EnemyHp, b.Block, b.EnemyDoom));
    }
    [Fact]
    public void Doubles_adds_cards_that_vanish()
    {
        var b = UseAll(Doubles);
        Assert.Equal([ShadowFist, ShadowFist], b.Hand.Select(c => c.Spec));
        b.Play(0);
        Assert.Equal((2, 0), (b.CrossTotal, b.Discard.Concat(b.Draw).Count(c => c.Spec == ShadowFist)));
    }
    [Fact] public void DragonTruth_needs_three_switches()
    {
        Assert.Equal(99, UseAll(QuickChange, DragonTruth).Energy);
        Assert.Equal(101, UseAll(QuickChange, QuickChange, DragonTruth).Energy);
    }
    [Fact]
    public void Quarrel_switches_at_the_start_of_the_turn()
    {
        var b = UseAll(Quarrel);
        b.EndTurn();
        Assert.Equal((DragonType.Red, 1), (b.Front, b.Cross.CountOn(b.Turn)));
    }

    [Fact]
    public void FullStomach_pays_once_next_turn()
    {
        var b = UseAll(FullStomach);
        Assert.Equal(2, b.Charge);
        b.EndTurn();
        Assert.Equal(4, b.Energy);
        b.EndTurn();
        Assert.Equal(3, b.Energy);
    }
    [Fact]
    public void Composure_keeps_the_hand_once()
    {
        var b = CardSet.Duo.NewBattle(Dummy, Enumerable.Repeat(new SimCard(Strike), 20), 74, 1);
        b.Hand[0] = new(Composure);
        b.Play(0);
        b.EndTurn();
        Assert.Equal(4 + 5, b.Hand.Count);
        b.EndTurn();
        Assert.Equal(5, b.Hand.Count);
    }
    [Fact]
    public void SiblingPractice_gives_strikes_and_defends_an_owner()
    {
        var b = UseAll(SiblingPractice, Strike, Strike);
        Assert.Equal((DragonType.Red, 1), (b.Front, b.Charge));
        b.Hand = [new(Defend)];
        b.Play(0);
        Assert.Equal((DragonType.Blue, 1000 - 12 - 3 * Blow), (b.Front, b.EnemyHp));
    }
    [Fact] public void GroundStomp_hits_first_and_then_charges() => Assert.Equal((1000 - 7, 2), (UseAll(GroundStomp).EnemyHp, UseAll(GroundStomp).Charge));
    [Fact]
    public void SwallowReturn_gets_cheaper_with_switches()
    {
        var b = Start(PalmStrike, StepIn, SwallowReturn);
        Assert.Equal(2, b.CostOf(b.Hand[2]));
        b.Play(0);
        b.Play(0);
        Assert.Equal(0, b.CostOf(b.Hand.Single(c => c.Spec == SwallowReturn)));
    }
    [Fact]
    public void FlowingForms_pays_every_five_cards_across_turns()
    {
        var b = UseAll(FlowingForms, Strike, Strike, Strike, Strike);
        b.EndTurn();
        var (energy, hand) = (b.Energy, b.Hand.Count);
        b.Hand[0] = new(Strike);
        b.Play(0);
        Assert.Equal((energy - 1 + 1, hand), (b.Energy, b.Hand.Count));
    }

    [Fact]
    public void Every_card_can_be_played_in_any_front()
    {
        foreach (var spec in All)
            foreach (var upgraded in new[] { false, true })
                foreach (var first in new[] { StepIn, Parry })
                {
                    var b = CardSet.Duo.NewBattle(Dummy with { Attacks = [(5, 1)] }, CardSet.Duo.StartingDeck.Select(c => new SimCard(c)), 74, 1);
                    b.Hand = [new(first), new(spec, upgraded), new(Strike)];
                    b.Energy = 99;
                    b.Play(0);
                    b.Extra(b.Hand[0]);
                    b.Play(0);
                    b.EndTurn();
                    Assert.False(b.Lost);
                }
    }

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
        PowerSpec?[] fixedPowers = [Unison.Power, Clarity.Power, Quarrel.Power, SiblingPractice.Power, Guts.Power, Lingering];
        Assert.All(CardSet.Duo.Powers.Except(fixedPowers), p => Assert.Contains("7", CardText.PowerDescription(new SimPower(p!, 7))));
        Assert.Equal(All.Count, All.Select(c => CardText.Name(new(c))).Distinct().Count());
    }
}
