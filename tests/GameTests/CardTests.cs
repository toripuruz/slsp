using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using TestTheSpire;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Duo;
using TwinDragonsMod.TwinDragonsModCode.Powers;
using Xunit;

namespace TwinDragonsMod.GameTests;

/// <summary>本物のゲームの中で、前に立つ方、ため、交代、破滅と、主なカードが規則どおりに動くか確かめる。</summary>
public sealed class CardTests : CombatTestSuite
{
    protected override void ConfigureBattle(CombatTestBattleBuilder battle) => battle
        .Player<TwinDragonsModCode.Character.TwinDragons>()
        .AddEnemy<BigDummy>()
        .WithSeed("twin-dragons");

    /// <returns>敵が受けたダメージと、カードの持ち主。</returns>
    private async Task<(int Damage, Player Player)> Use<T>() where T : DragonCard
    {
        var enemy = EnemyAt(0);
        var before = enemy.CurrentHp;
        var card = await AddToHand<T>();
        await Play(card, card.Spec.AimsAtEnemy ? enemy : null);
        return (before - enemy.CurrentHp, card.Owner);
    }

    private static (DragonType, int) Stance(Player p) => (DuoActions.Front(p), DuoActions.Charge(p));
    private int EnemyDoom => EnemyAt(0).GetPowerAmount<DoomPower>();

    [Fact]
    public async Task Strike_moves_no_one()
    {
        var (damage, player) = await Use<DuoStrike>();
        Assert.Equal(6, damage);
        Assert.Equal((DragonType.Red, 0), Stance(player));
        Assert.Equal(0, DuoActions.SwitchesThisTurn(player));
    }

    [Fact]
    public async Task Cards_of_the_one_in_front_build_charge()
    {
        await Use<DuoStepIn>();
        var (_, player) = await Use<DuoStepIn>();
        Assert.Equal((DragonType.Red, 2), Stance(player));
    }

    [Fact]
    public async Task Switching_releases_the_charge_before_the_card()
    {
        await Use<DuoStepIn>();
        var (damage, player) = await Use<DuoLeapBack>();
        Assert.Equal(DuoCards.StartBlow * 2, damage);
        Assert.Equal(4, player.Creature.Block);
        Assert.Equal((DragonType.Blue, 0), Stance(player));
        Assert.Equal(1, DuoActions.SwitchesThisTurn(player));
    }

    [Fact]
    public async Task Full_guard_also_dooms()
    {
        await Use<DuoLeapBack>();
        for (var i = 0; i < 3; i++) await Use<DuoLeapBack>();
        var (_, player) = await Use<DuoStepIn>();
        Assert.Equal(DuoCards.StartGuard * 4, EnemyDoom);
        Assert.Equal(4 * 4 + DuoCards.StartGuard * 4, player.Creature.Block);
    }

    [Fact]
    public async Task Purple_cards_always_switch()
    {
        var (_, player) = await Use<DuoQuickChange>();
        Assert.Equal(DragonType.Blue, DuoActions.Front(player));
        await Use<DuoQuickChange>();
        Assert.Equal(DragonType.Red, DuoActions.Front(player));
    }

    [Fact]
    public async Task Twice_played_cards_switch_only_once()
    {
        await Use<DuoStrikeFirst>();
        var (_, player) = await Use<DuoQuickChange>();
        Assert.Equal(2, DuoActions.SwitchesThisTurn(player)); // 先の先で1回、早替わりで1回
        Assert.Equal(DuoCards.StartGuard + 3 * 2, player.Creature.Block);
    }

    [Fact]
    public async Task Recklessness_dooms_herself_and_a_scolding_turns_it_into_block()
    {
        var (_, player) = await Use<DuoDrivingPunch>();
        Assert.Equal(4, player.Creature.GetPowerAmount<DoomPower>());
        await Use<DuoScolding>();
        Assert.Equal(0, player.Creature.GetPowerAmount<DoomPower>());
        Assert.Equal(6 + 4, player.Creature.Block);
    }

    [Fact]
    public async Task Stomp_raises_the_sisters_blow()
    {
        var (_, player) = await Use<DuoStomp>();
        Assert.Equal(DuoCards.StartBlow + 1, DragonPowers.AmountOn(player.Creature, DuoCards.SisterBlow));
    }

    [Fact]
    public async Task Hundred_paces_costs_less_per_charge()
    {
        var card = await AddToHand<DuoHundredPaces>();
        DuoActions.GainCharge(card.Owner, 3);
        Assert.Equal(2, card.EnergyCost.GetAmountToSpend());
    }

    [Fact]
    public async Task Sibling_practice_gives_strikes_to_the_sister()
    {
        await Use<DuoSiblingPractice>();
        var (_, player) = await Use<DuoStrike>();
        Assert.Equal(DragonType.Red, DuoActions.Front(player));
    }

    [Fact]
    public async Task Starting_relic_gives_both_powers()
    {
        var self = (await AddToHand<DuoStrike>()).Owner.Creature;
        Assert.Equal(DuoCards.StartBlow, DragonPowers.AmountOn(self, DuoCards.SisterBlow));
        Assert.Equal(DuoCards.StartGuard, DragonPowers.AmountOn(self, DuoCards.BrotherGuard));
    }
}
