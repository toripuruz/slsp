//! 双龍の気、交差、パワー。カードの数値は `twin_cards_generated.rs`(Balance.csから生成)にある。
//!
//! パワーはエンジンの `PowerKind` には足さず、ここに量だけを持つ。
//! 双龍のパワーはどれもプレイヤーだけに付き、打ち消される相手もいないため。

use crate::cards::{CardId, CardType};
use crate::{card_effects, CardUid, CombatState, CreatureUid, RelicKind};

pub use crate::twin_cards_generated::*;

#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash)]
pub enum Dragon {
    Neutral,
    Red,
    Blue,
    Purple,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Var {
    Damage,
    Block,
    Hits,
    Hakkei,
    Bonus,
    PerKi,
    PerCross,
    PerPurple,
    RedKi,
    BlueKi,
    Energy,
    RetainGrowth,
    RetainDiscount,
    Cards,
    Force,
    Vulnerable,
    Weak,
    HpLoss,
    Power,
}

#[allow(missing_debug_implementations)]
pub struct TwinCard {
    pub id: CardId,
    pub dragon: Dragon,
    pub attack: bool,
    pub all: bool,
    pub cost: i32,
    pub red: i32,
    pub blue: i32,
    /// (名前, 通常, 強化後)
    pub vars: &'static [(Var, i32, i32)],
}

impl TwinCard {
    #[must_use]
    pub fn var(&self, name: Var, upgraded: bool) -> i32 {
        self.vars
            .iter()
            .find(|v| v.0 == name)
            .map_or(0, |v| if upgraded { v.2 } else { v.1 })
    }
}

/// 双龍のカードは `CardId` の中で連続しているので、番号の差で引ける。
#[must_use]
pub fn card(id: CardId) -> Option<&'static TwinCard> {
    let i = (id as usize).wrapping_sub(TWIN_CARDS[0].id as usize);
    TWIN_TABLE.get(i)
}

/// 気を払うカードか。使えるかどうかの表を作る時に使う。
#[must_use]
pub const fn costs_ki(id: CardId) -> bool {
    let i = (id as usize).wrapping_sub(TWIN_CARDS[0].id as usize);
    i < TWIN_CARDS.len() && (TWIN_CARDS[i].red > 0 || TWIN_CARDS[i].blue > 0)
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Pow {
    CoiledForce,
    RisingViolet,
    Resonance,
    MountainStance,
    OneBlowCreed,
    Unyielding,
    FlowingForm,
    BlueMastery,
    EndlessCombo,
    VioletBreath,
    CrimsonAzureFlow,
    AUn,
    IronShirt,
}
const POWERS: usize = 13;

#[derive(Clone, Debug, PartialEq, Eq, Hash)]
pub struct TwinState {
    pub red: i32,
    pub blue: i32,
    turn: u32,
    last: Option<Dragon>,
    crossings: i32,
    pub crossings_total: i32,
    pub purples: i32,
    powers: [i32; POWERS],
    /// 今のカードを使い始めた時の量。付けたカード自身には反応しないようにする。
    before: [i32; POWERS],
    endless_hits: i32,
    flow_used: i32,
}

fn is_twin(state: &CombatState) -> bool {
    state.player.character == Some(crate::potions::CharacterId::Twin)
}

fn fresh(state: &CombatState) -> TwinState {
    // 初期レリックの枠はフールのものを借りている(元の効果は、この版では働かない)
    let ki = if state.relics.owns(RelicKind::Storyteller) {
        PEARL_KI
    } else if state.relics.owns(RelicKind::SongBow) {
        PENDANT_KI
    } else {
        0
    };
    TwinState {
        red: ki,
        blue: ki,
        turn: 0,
        last: None,
        crossings: 0,
        crossings_total: 0,
        purples: 0,
        powers: [0; POWERS],
        before: [0; POWERS],
        endless_hits: 0,
        flow_used: 0,
    }
}

pub fn twin_mut(state: &mut CombatState) -> &mut TwinState {
    if state.player.twin.is_none() {
        state.player.twin = Some(Box::new(fresh(state)));
    }
    let turn = turn_of(state);
    let t = state.player.twin.as_deref_mut().expect("just set");
    if t.turn != turn {
        t.turn = turn;
        t.last = None;
        t.crossings = 0;
        t.flow_used = 0;
    }
    t
}

fn turn_of(state: &CombatState) -> u32 {
    u32::try_from(state.turn_number()).unwrap_or(0)
}

#[must_use]
pub fn ki(state: &CombatState) -> (i32, i32) {
    match state.player.twin.as_deref() {
        Some(t) => (t.red, t.blue),
        None => {
            let t = fresh(state);
            (t.red, t.blue)
        }
    }
}

pub fn gain_ki(state: &mut CombatState, red: i32, blue: i32) {
    let t = twin_mut(state);
    t.red = (t.red + red).clamp(0, KI_CAP);
    t.blue = (t.blue + blue).clamp(0, KI_CAP);
}

/// 調和
pub fn harmony(state: &mut CombatState) {
    let (red, blue) = ki(state);
    gain_ki(state, i32::from(red <= blue), i32::from(blue <= red));
}

#[must_use]
pub fn can_pay(state: &CombatState, id: CardId) -> bool {
    let Some(c) = card(id) else { return true };
    let (red, blue) = ki(state);
    c.red <= red && c.blue <= blue
}

pub fn pay(state: &mut CombatState, id: CardId) {
    if let Some(c) = card(id).filter(|c| c.red > 0 || c.blue > 0) {
        gain_ki(state, -c.red, -c.blue);
    }
}

pub fn gain_power(state: &mut CombatState, power: Pow, amount: i32) {
    twin_mut(state).powers[power as usize] += amount;
}

#[must_use]
pub fn power(state: &CombatState, power: Pow) -> i32 {
    state.player.twin.as_deref().map_or(0, |t| t.powers[power as usize])
}

#[must_use]
pub fn crossings_this_turn(state: &CombatState) -> i32 {
    let turn = turn_of(state);
    state.player.twin.as_deref().map_or(0, |t| if t.turn == turn { t.crossings } else { 0 })
}

/// 自分のアタックのダメージに足す量。筋力などはエンジンが後から足す。
#[must_use]
pub fn damage_bonus(state: &CombatState, c: &TwinCard) -> i32 {
    match c.dragon {
        Dragon::Red => {
            let heavy = if c.cost >= HEAVY_COST { power(state, Pow::OneBlowCreed) } else { 0 };
            power(state, Pow::CoiledForce) + heavy
        }
        Dragon::Blue => power(state, Pow::BlueMastery),
        Dragon::Purple => power(state, Pow::RisingViolet),
        Dragon::Neutral => 0,
    }
}

/// 双龍のカードのアタックが1回当たるたび。
pub fn after_hit(state: &mut CombatState) {
    let block = power(state, Pow::FlowingForm);
    if block > 0 {
        let _ = card_effects::gain_block_player_unpowered(state, block);
    }
    let combo = power(state, Pow::EndlessCombo);
    if combo > 0 {
        let t = twin_mut(state);
        t.endless_hits += 1;
        if t.endless_hits >= ENDLESS_COMBO_HITS {
            t.endless_hits = 0;
            let _ = card_effects::deal_damage_to_all_alive_enemies(
                state,
                combo,
                crate::hooks::ValueProps::UNPOWERED,
                None,
            );
        }
    }
}

pub fn before_play(state: &mut CombatState) {
    if is_twin(state) {
        let t = twin_mut(state);
        t.before = t.powers;
    }
}

/// カードを使い終わった時。`first` は、二度使う効果の1回目だけtrue。
pub fn after_play(state: &mut CombatState, uid: CardUid, first: bool) {
    if !is_twin(state) {
        return;
    }
    let Some((id, card_type)) = crate::card_by_uid(&state.cards, uid).map(|c| (c.card_id, c.card_type)) else {
        return;
    };
    let spec = card(id);
    let dragon = spec.map_or(Dragon::Neutral, |c| c.dragon);
    let cost = spec.map_or(0, |c| c.cost);
    let t = twin_mut(state);
    let before = t.before;
    let mut crossed = false;
    if first && dragon == Dragon::Purple {
        t.purples += 1;
    }
    if first && matches!(dragon, Dragon::Red | Dragon::Blue) {
        crossed = t.last.is_some_and(|l| l != dragon);
        t.last = Some(dragon);
        if crossed {
            t.crossings += 1;
            t.crossings_total += 1;
        }
    }
    let has = |p: Pow| before[p as usize];

    if dragon == Dragon::Red && card_type == CardType::Attack {
        t.powers[Pow::CoiledForce as usize] -= has(Pow::CoiledForce);
    }
    if crossed {
        t.powers[Pow::RisingViolet as usize] += has(Pow::Resonance);
    }
    if dragon == Dragon::Purple && t.flow_used < has(Pow::CrimsonAzureFlow) {
        t.flow_used += 1;
        gain_ki(state, 1, 1);
    }
    let mut block = 0;
    if cost >= HEAVY_COST {
        block += has(Pow::Unyielding);
    }
    if dragon == Dragon::Purple {
        block += has(Pow::VioletBreath);
    }
    if block > 0 {
        let _ = card_effects::gain_block_player_unpowered(state, block);
    }
    let aun = has(Pow::AUn);
    if crossed && aun > 0 && crossings_this_turn(state) == 1 {
        state.gain_energy(aun);
        let _ = crate::cards::draw_via_state(state, aun);
    }
}

pub fn at_turn_end(state: &mut CombatState) {
    if state.player.twin.is_none() {
        return;
    }
    let stance = power(state, Pow::MountainStance);
    let attacks = state.player.cards_played_this_turn[CardType::Attack.index()];
    let mut block = power(state, Pow::IronShirt);
    if stance > 0 && attacks == 0 {
        block += stance;
        gain_power(state, Pow::CoiledForce, stance);
    }
    if block > 0 {
        let _ = card_effects::gain_block_player_unpowered(state, block);
    }
}

/// 手札を捨てた後。残ったのは保留したカードだけ。
pub fn after_flush(state: &mut CombatState) {
    if !is_twin(state) {
        return;
    }
    for i in 0..state.player.hand.len() {
        let uid = state.player.hand[i];
        let Some(c) = crate::card_by_uid_mut(&mut state.cards, uid) else { continue };
        let Some(spec) = card(c.card_id) else { continue };
        let growth = spec.var(Var::RetainGrowth, c.upgraded);
        let discount = spec.var(Var::RetainDiscount, c.upgraded);
        c.base_damage += growth;
        if discount > 0 {
            c.cost.add_this_combat(-discount);
        }
    }
}

/// 双龍のカードのアタック。全体攻撃は敵の数だけ当たったと数える。
pub fn attack(state: &mut CombatState, target: Option<CreatureUid>, c: &TwinCard, damage: i32, hits: i32) {
    let damage = damage + damage_bonus(state, c);
    let hits = card_effects::resolving_card_attack_hits(state, hits);
    for _ in 0..hits {
        if crate::combat_loop::combat_is_ending(state) {
            break;
        }
        let landed = if c.all {
            let n = state.enemy_uids.len();
            let id = card_effects::originating_card_id(state);
            let _ = card_effects::deal_damage_to_all_alive_enemies(
                state,
                damage,
                crate::hooks::ValueProps::MOVE,
                id,
            );
            n
        } else {
            let t = target.expect("敵を選ぶアタック");
            if !state.enemy_uids.contains(&t) {
                break;
            }
            let _ = card_effects::deal_damage_player_to_enemy(state, t, damage);
            1
        };
        for _ in 0..landed {
            after_hit(state);
        }
    }
}
