//! 移した双龍のカードが、C#のシミュレーターと同じ動きをするか確かめる。
//! 手順と答えは Simulator の `rust` コマンドが cases.txt に書き出す。場所は TWIN_CASES で渡す。
use std::num::NonZeroU32;

use smallvec::SmallVec;
use sts2_core::cards::CardId;
use sts2_core::potions::CharacterId;
use sts2_core::{
    twin, CardUid, CombatPhase, CombatState, Creature, CreatureUid, GameVersion, IntentHistory,
    MonsterId, MonsterKind, PowerKind,
};

fn fresh() -> CombatState {
    sts2_content::cards::dispatch::ensure_installed();
    sts2_content::relics::dispatch::ensure_installed();
    let mut s = CombatState {
        game_version: GameVersion::V0_111_0,
        ..CombatState::default()
    };
    let id = NonZeroU32::new(1).unwrap();
    s.creatures.push(Creature {
        id,
        current_hp: 100_000,
        max_hp: 100_000,
        block: 0,
        powers: SmallVec::new(),
        species: Some(MonsterKind::Nibbit),
        intent: None,
        intent_history: IntentHistory::default(),
        monster_id: MonsterId("Nibbit"),
        ai: None,
    });
    s.enemy_uids.push(CreatureUid(id));
    s.player.current_hp = 90_000;
    s.player.max_hp = 90_000;
    s.player.energy = 99;
    s.player.max_energy = 3;
    s.player.character = Some(CharacterId::Twin);
    let _ = s.init_player_creature();
    s.phase = CombatPhase::PlayerPlayPhase;
    s
}

fn enemy_power(s: &CombatState, kind: PowerKind) -> i32 {
    s.creatures[0]
        .powers
        .iter()
        .filter_map(|p| s.powers.get_by_id(p.0))
        .filter(|p| p.kind == kind)
        .map(|p| p.amount)
        .sum()
}

#[test]
fn same_as_the_csharp_simulator() {
    let path = std::env::var("TWIN_CASES").expect("TWIN_CASES");
    let ids: Vec<(String, CardId)> = twin::TWIN_CARDS.iter().map(|c| (format!("{:?}", c.id), c.id)).collect();
    let mut wrong = std::collections::BTreeMap::<String, (usize, String)>::new();
    let mut plays = 0;
    for line in std::fs::read_to_string(path).unwrap().lines() {
        let mut steps = line.split(';');
        let start: Vec<i32> = steps.next().unwrap().split(' ').map(|v| v.parse().unwrap()).collect();
        let mut s = fresh();
        twin::twin_mut(&mut s).red = start[0];
        twin::twin_mut(&mut s).blue = start[1];
        let mut done = String::new();
        let mut drawn = 0;
        // 引いた枚数は、手札に来た数で確かめる
        for n in 1..=60 {
            let uid = CardUid::new(n).unwrap();
            let mut card = sts2_content::cards::v0111::card_pod_for(CardId::TdDefend, false, s.game_version).unwrap();
            card.uid = uid;
            s.cards.push(card);
            s.player.draw.push(uid);
        }
        for step in steps {
            let mut f = step.split(' ');
            let name = f.next().unwrap();
            let want: Vec<i32> = f.map(|v| v.parse().unwrap()).collect();
            if name == "END" {
                let before = s.player.block;
                twin::at_turn_end(&mut s);
                if s.player.block != want[0] {
                    let e = wrong.entry("END".into()).or_insert((0, format!("{done}| {before} -> {} != {}", s.player.block, want[0])));
                    e.0 += 1;
                }
                break;
            }
            let id = ids.iter().find(|i| i.0 == name).unwrap().1;
            let uid = CardUid::new(u32::try_from(s.cards.len() + 1).unwrap()).unwrap();
            let mut card = sts2_content::cards::v0111::card_pod_for(id, want[0] == 1, s.game_version).unwrap();
            card.uid = uid;
            let attack = twin::card(id).unwrap();
            let target = (attack.attack && !attack.all).then_some(0);
            s.cards.push(card);
            s.player.hand.clear();
            s.player.hand.push(uid);
            let i = 0;
            let _ = sts2_core::combat_loop::play_card(&mut s, i, target);
            plays += 1;
            drawn += i32::try_from(s.player.hand.len()).unwrap();
            let (red, blue) = twin::ki(&s);
            let got = [
                want[0],
                s.creatures[0].current_hp,
                s.player.current_hp,
                s.player.block,
                s.player.energy,
                red,
                blue,
                twin::crossings_this_turn(&s),
                enemy_power(&s, PowerKind::Vulnerable),
                enemy_power(&s, PowerKind::Weak),
                drawn,
            ];
            done += &format!("{name}{} ", if want[0] == 1 { "+" } else { "" });
            if got[..] != want[..] {
                let e = wrong.entry(name.into()).or_insert((0, format!("{done}| {got:?} != {want:?}")));
                e.0 += 1;
                break;
            }
        }
    }
    println!("{plays}回カードを使った");
    assert!(wrong.is_empty(), "{wrong:#?}");
}
