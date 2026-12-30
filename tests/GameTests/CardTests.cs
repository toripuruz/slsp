using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Monsters;
using TestTheSpire;
using TwinDragons.Rules;
using TwinDragonsMod.TwinDragonsModCode.Cards;
using TwinDragonsMod.TwinDragonsModCode.Ki;
using Xunit;

namespace TwinDragonsMod.GameTests;

/// <summary>本物のゲームの中で、気と主なカードが規則どおりに動くか確かめる。</summary>
public sealed class CardTests : CombatTestSuite
{
    protected override void ConfigureBattle(CombatTestBattleBuilder battle) => battle
        .Player<TwinDragonsModCode.Character.TwinDragons>()
        .AddEnemy<BigDummy>()
        .WithSeed("twin-dragons");

    private async Task<(int Damage, Player Player)> Hit<T>(int red = 0, int blue = 0) where T : DragonCard
    {
        var enemy = EnemyAt(0);
        var before = enemy.CurrentHp;
        var card = await AddToHand<T>();
        var player = card.Owner;
        KiActions.Gain(player, KiColor.Red, red);
        KiActions.Gain(player, KiColor.Blue, blue);
        await Play(card, enemy);
        return (before - enemy.CurrentHp, player);
    }

    private static (int, int) Ki(Player p) => (KiActions.Amount(p, KiColor.Red), KiActions.Amount(p, KiColor.Blue));

    [Fact]
    public async Task Strike_deals_damage_and_gains_red_ki()
    {
        var (damage, player) = await Hit<StrikeTwinDragons>();
        Assert.Equal(6, damage);
        Assert.Equal((1, 0), Ki(player));
    }

    [Fact]
    public async Task CrushingFist_spends_two_ki_for_hakkei()
    {
        var (damage, player) = await Hit<CrushingFist>(red: 2);
        Assert.Equal(18, damage);
        Assert.Equal((1, 0), Ki(player));
    }

    [Fact]
    public async Task CrushingFist_cannot_fund_its_own_hakkei()
    {
        var (damage, player) = await Hit<CrushingFist>(red: 1);
        Assert.Equal(12, damage);
        Assert.Equal((2, 0), Ki(player));
    }

    [Fact]
    public async Task TwinDragonPalm_pays_both_ki_and_gains_none()
    {
        var (damage, player) = await Hit<TwinDragonPalm>(red: 1, blue: 1);
        Assert.Equal(15, damage);
        Assert.Equal((0, 0), Ki(player));
    }

    [Fact]
    public async Task BlueDragonFlurry_hits_once_more_per_ki()
    {
        var (damage, player) = await Hit<BlueDragonFlurry>(blue: 3);
        Assert.Equal(20, damage);
        Assert.Equal((0, 1), Ki(player));
    }

    [Fact]
    public async Task Red_then_blue_crosses()
    {
        var (_, player) = await Hit<StrikeTwinDragons>();
        Assert.Equal(0, KiActions.CrossingsThisTurn(player));
        await Hit<SwallowTriple>();
        Assert.Equal(1, KiActions.CrossingsThisTurn(player));
    }
}
