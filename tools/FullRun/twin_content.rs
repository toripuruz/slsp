//! 双龍のカードの効果。Balance.cs の各カードと同じ順番で書く。数値はすべて生成した表から読む。
use sts2_core::card_effects::{self, EffectResult, PlayCardFn};
use sts2_core::cards::CardId as C;
use sts2_core::twin::{self, Dragon, Pow, Var, TWIN_CARDS};
use sts2_core::{CombatState, CreatureUid, PowerKind};

pub use super::twin_specs_generated::*;

pub fn install_pool() {
    for c in &TWIN_CARDS {
        card_effects::register(c.id, play as PlayCardFn);
    }
}

fn spend(state: &mut CombatState, dragon: Dragon, amount: i32) -> bool {
    let (red, blue) = twin::ki(state);
    let have = if dragon == Dragon::Red { red } else { blue };
    if have < amount {
        return false;
    }
    gain(state, dragon, -amount);
    true
}

fn gain(state: &mut CombatState, dragon: Dragon, amount: i32) {
    let (red, blue) = if dragon == Dragon::Red { (amount, 0) } else { (0, amount) };
    twin::gain_ki(state, red, blue);
}

fn block(state: &mut CombatState, amount: i32) {
    let _ = card_effects::gain_block_player(state, amount);
}

fn draw(state: &mut CombatState, amount: i32) {
    let _ = sts2_core::cards::draw_via_state(state, amount);
}

#[allow(clippy::too_many_lines)]
fn play(state: &mut CombatState, target: Option<CreatureUid>) -> EffectResult {
    let id = card_effects::originating_card_id(state).expect("使っているカード");
    let c = twin::card(id).expect("双龍のカード");
    let up = card_effects::resolving_card_upgraded(state);
    let v = |name| c.var(name, up);
    // 保留で増えた分も入った、今のダメージ
    let dmg = card_effects::resolving_card_base_damage(state);
    let blk = card_effects::resolving_card_base_block(state);

    let power = match id {
        C::TdOneBlowCreed => Some(Pow::OneBlowCreed),
        C::TdUnyielding => Some(Pow::Unyielding),
        C::TdMountainStance => Some(Pow::MountainStance),
        C::TdFlowingForm => Some(Pow::FlowingForm),
        C::TdBlueMastery => Some(Pow::BlueMastery),
        C::TdEndlessCombo => Some(Pow::EndlessCombo),
        C::TdVioletBreath => Some(Pow::VioletBreath),
        C::TdCrimsonAzureFlow => Some(Pow::CrimsonAzureFlow),
        C::TdAUn => Some(Pow::AUn),
        C::TdIronShirt => Some(Pow::IronShirt),
        _ => None,
    };
    if let Some(p) = power {
        twin::gain_power(state, p, v(Var::Power));
        return EffectResult::Resolved;
    }

    match id {
        C::TdCrushingFist => {
            let bonus = if spend(state, Dragon::Red, v(Var::Hakkei)) { v(Var::Bonus) } else { 0 };
            twin::attack(state, target, c, dmg + bonus, 1);
        }
        C::TdFlowingStrikes => {
            let bonus = if spend(state, Dragon::Blue, v(Var::Hakkei)) { v(Var::Bonus) } else { 0 };
            twin::attack(state, target, c, dmg, v(Var::Hits) + bonus);
        }
        C::TdRedDragonSkybreaker => {
            let spent = twin::ki(state).0;
            gain(state, Dragon::Red, -spent);
            twin::attack(state, target, c, dmg + v(Var::PerKi) * spent, 1);
        }
        C::TdBattleCry => {
            twin::gain_power(state, Pow::CoiledForce, v(Var::Force));
            twin::gain_ki(state, v(Var::RedKi), 0);
        }
        C::TdChargeUp => twin::gain_power(state, Pow::CoiledForce, v(Var::Force)),
        C::TdPiercingForce => {
            let times = if spend(state, Dragon::Red, v(Var::Hakkei)) { 2 } else { 1 };
            twin::attack(state, target, c, dmg * times, 1);
        }
        C::TdDragonBlood => {
            crate::cards::ironclad::helpers::self_hp_loss(state, v(Var::HpLoss));
            twin::gain_ki(state, v(Var::RedKi), 0);
            state.gain_energy(v(Var::Energy));
        }
        C::TdFlowingParry => {
            for _ in 0..v(Var::Hits) {
                block(state, blk);
            }
            twin::gain_ki(state, 0, v(Var::BlueKi));
        }
        C::TdBlueDragonFlurry => {
            let spent = twin::ki(state).1;
            gain(state, Dragon::Blue, -spent);
            twin::attack(state, target, c, dmg, v(Var::Hits) + spent);
        }
        C::TdDoublePalm => {
            twin::attack(state, target, c, dmg, v(Var::Hits));
            twin::gain_ki(state, 0, v(Var::BlueKi));
            draw(state, v(Var::Cards));
        }
        C::TdCalmMind => {
            block(state, blk);
            let bonus = if spend(state, Dragon::Blue, v(Var::Hakkei)) { v(Var::Bonus) } else { 0 };
            draw(state, v(Var::Cards) + bonus);
        }
        C::TdIronWall => {
            let bonus = if spend(state, Dragon::Red, v(Var::Hakkei)) { v(Var::Bonus) } else { 0 };
            block(state, blk + bonus);
        }
        C::TdImmovable => {
            block(state, blk);
            twin::gain_power(state, Pow::CoiledForce, v(Var::Force));
        }
        C::TdGlidingStep => {
            let attacks = sts2_core::cards::CardType::Attack.index();
            let others = i32::try_from(state.player.cards_played_this_turn[attacks]).unwrap_or(0);
            for _ in 0..v(Var::Hits) + v(Var::Bonus) * others {
                block(state, blk);
            }
        }
        C::TdCircleWalk => block(state, blk + v(Var::Bonus) * twin::crossings_this_turn(state)),
        C::TdTwinDragonGuard | C::TdReadTheFlow => {
            block(state, blk);
            draw(state, v(Var::Cards));
        }
        C::TdRegroup => {
            twin::harmony(state);
            draw(state, v(Var::Cards));
        }
        C::TdBlueDragonShadowless => {
            // 使い終わったアタックだけが数えられているので、今のカードは入らない
            let attacks = sts2_core::cards::CardType::Attack.index();
            let others = i32::try_from(state.player.cards_played_this_turn[attacks]).unwrap_or(0);
            twin::attack(state, target, c, dmg, v(Var::Hits) + v(Var::Bonus) * others);
        }
        C::TdCrimsonAzureCombo => {
            twin::attack(state, target, c, dmg, v(Var::Hits));
            if twin::crossings_this_turn(state) > 0 {
                twin::gain_ki(state, v(Var::RedKi), v(Var::BlueKi));
            }
        }
        C::TdInStride | C::TdBackToBack => {
            block(state, blk);
            twin::harmony(state);
        }
        C::TdSpiralThrust | C::TdVioletDragonAscension => {
            let purples = twin::twin_mut(state).purples;
            twin::attack(state, target, c, dmg + v(Var::PerPurple) * purples, v(Var::Hits));
        }
        C::TdYinYangPalm => {
            let total = twin::twin_mut(state).crossings_total;
            twin::attack(state, target, c, dmg + v(Var::PerCross) * total, 1);
        }
        C::TdResonance => {
            twin::gain_power(state, Pow::RisingViolet, v(Var::Bonus));
            twin::gain_power(state, Pow::Resonance, v(Var::Power));
        }
        C::TdSecretPill => {
            state.gain_energy(v(Var::Energy));
            draw(state, v(Var::Cards));
        }
        C::TdDeepBreath => draw(state, v(Var::Cards)),
        C::TdIronShoulder => {
            block(state, blk);
            twin::attack(state, target, c, dmg, 1);
        }
        C::TdQuakeStomp | C::TdLowSweep | C::TdPressurePoints => {
            twin::attack(state, target, c, dmg, v(Var::Hits).max(1));
            let targets: Vec<CreatureUid> = if c.all { state.enemy_uids.iter().copied().collect() } else { target.into_iter().collect() };
            for t in targets {
                for (kind, name) in [(PowerKind::Weak, Var::Weak), (PowerKind::Vulnerable, Var::Vulnerable)] {
                    if v(name) > 0 && state.enemy_uids.contains(&t) {
                        card_effects::apply_power_to_enemy(state, t, kind, v(name));
                    }
                }
            }
        }
        // ダメージかブロックだけのカード
        _ => {
            if blk > 0 {
                block(state, blk);
            }
            if c.attack {
                twin::attack(state, target, c, dmg, v(Var::Hits).max(1));
            }
            twin::gain_ki(state, v(Var::RedKi), v(Var::BlueKi));
        }
    }
    EffectResult::Resolved
}
