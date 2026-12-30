"""spire-mentor に双龍を足す。

使い方: python3 -I port.py <spire-mentorのフォルダ> <Simulatorの rust コマンドの出力先>

対応する版: https://github.com/tfriedel/spire-mentor の 5ef4abfb6173f089ced47fa24728682773070fe8
書き換える場所が見つからない時は、何も書かずに止まる。
"""
import pathlib
import re
import sys

root = pathlib.Path(sys.argv[1]) / "sts2-rs/crates"
gen = pathlib.Path(sys.argv[2])
here = pathlib.Path(__file__).resolve().parent
files = {}


def text(path):
    if path not in files:
        files[path] = (root / path).read_text(encoding="utf-8")
    return files[path]


def edit(path, *pairs):
    t = text(path)
    for old, new in pairs:
        if t.count(old) != 1:
            sys.exit(f"{path}: 書き換える場所が{t.count(old)}か所あります: {old!r}")
        t = t.replace(old, new)
    files[path] = t


def add_before(path, marker, new):
    edit(path, (marker, new + marker))


if (root / "sts2-core/src/twin.rs").exists():
    sys.exit("もう足してあります。取得し直したフォルダに使ってください。")

ids = [line.split() for line in (gen / "ids.txt").read_text().splitlines()]
C, T = "sts2-core/src/", "sts2-content/src/"

# ---- カードの番号 ----
p = C + "card_ids_generated.rs"
t = text(p)
start = t.index("pub enum CardId {")
end = t.index("\n}\n", start)
t = t[:end] + "\n    // 双龍。Balance.csと同じ順番\n" + "".join(f"    {i},\n" for i, _ in ids).rstrip("\n") + t[end:]
start = t.index("match self {", t.index("fn to_python_name"))
end = start + re.search(r"\n        \}\n", t[start:]).start()
t = t[:end] + "".join(f'\n            Self::{i} => "{n}",' for i, n in ids) + t[end:]
files[p] = t
edit(p, ("V0114_ONLY: [CardId; 2] = [Self::Optimism, Self::TwinShot]",
         f"V0114_ONLY: [CardId; {2 + len(ids)}] = [Self::Optimism, Self::TwinShot, " + ", ".join(f"Self::{i}" for i, _ in ids) + "]"))

# ---- キャラクター ----
edit(C + "potions.rs", ("    Fool,\n}", "    Fool,\n    /// 双龍(このMODのキャラクター)\n    Twin,\n}"))
edit(C + "characters.rs", ("            starter_relic: RelicId::SongBow,\n            heal_after_combat: 0,\n        },\n",
     "            starter_relic: RelicId::SongBow,\n            heal_after_combat: 0,\n        },\n"
     "        CharacterId::Twin => CharacterStarter {\n            hp: crate::twin::STARTING_HP,\n            gold: crate::twin::STARTING_GOLD,\n"
     "            starter_relic: RelicId::SongBow,\n            heal_after_combat: 0,\n        },\n"))

# ---- 戦闘 ----
edit(C + "lib.rs",
     ("pub mod fool;\n", "pub mod fool;\npub mod twin;\npub mod twin_cards_generated;\n"),
     ("    pub fool: Option<Box<crate::fool::FoolState>>,\n", "    pub fool: Option<Box<crate::fool::FoolState>>,\n    pub twin: Option<Box<crate::twin::TwinState>>,\n"),
     ("            vigor_latch_card,\n            fool,\n", "            vigor_latch_card,\n            fool,\n            twin,\n"),
     ("            fool: fool.clone(),\n", "            fool: fool.clone(),\n            twin: twin.clone(),\n"),
     ("            if matches!(id, CardId::Clash | CardId::GrandFinale | CardId::HighFive) {\n",
      "            if twin::costs_ki(id)\n                || matches!(id, CardId::Clash | CardId::GrandFinale | CardId::HighFive)\n            {\n"),
     ("            if slow\n                && card.card_id == cards::CardId::Clash\n",
      "            if slow && !twin::can_pay(state, card.card_id) {\n                continue;\n            }\n            if slow\n                && card.card_id == cards::CardId::Clash\n"))
edit(C + "hashing.rs", ("    if let Some(f) = p.fool.as_deref() {\n", "    if let Some(t) = p.twin.as_deref() {\n        t.hash(h);\n    }\n    if let Some(f) = p.fool.as_deref() {\n"))
edit(C + "combat_loop.rs",
     ("fn spend_card_stars(state: &mut CombatState, idx: usize) -> i32 {\n",
      "fn spend_card_stars(state: &mut CombatState, idx: usize) -> i32 {\n    crate::twin::pay(state, state.cards[idx].card_id);\n"),
     ("            state.player.cards_played_this_turn[idx].saturating_add(1);\n        crate::fool::note_play_finished(state, card_uid);\n    }\n    if card_is",
      "            state.player.cards_played_this_turn[idx].saturating_add(1);\n        crate::fool::note_play_finished(state, card_uid);\n        crate::twin::after_play(state, card_uid, false);\n    }\n    if card_is"),
     ("                        crate::fool::note_play_finished(state, card_uid);\n",
      "                        crate::fool::note_play_finished(state, card_uid);\n                        crate::twin::after_play(state, card_uid, true);\n"),
     ("        crate::fool::note_play_finished(state, uid);\n",
      "        crate::fool::note_play_finished(state, uid);\n        crate::twin::after_play(state, uid, true);\n"),
     ("    state.combat_log.hand_count_at_side_turn_end = Some(hand_count);\n",
      "    state.combat_log.hand_count_at_side_turn_end = Some(hand_count);\n    crate::twin::at_turn_end(state);\n"),
     ("        crate::relic_effects::bookmark::after_flush_bookmark(state);\n",
      "        crate::relic_effects::bookmark::after_flush_bookmark(state);\n        crate::twin::after_flush(state);\n"))
edit(C + "fool.rs", ("pub fn note_play_started(state: &mut CombatState, card: CardUid) {\n",
     "pub fn note_play_started(state: &mut CombatState, card: CardUid) {\n    crate::twin::before_play(state);\n"))

# ---- カード ----
edit(T + "cards/mod.rs", ("pub mod fool_pool;\n", "pub mod fool_pool;\npub mod twin;\npub mod twin_specs_generated;\n"))
edit(T + "cards/dispatch.rs", ("    super::fool::install_pool();\n", "    super::fool::install_pool();\n    super::twin::install_pool();\n"))
edit(T + "cards/card_upgrades_generated.rs", ("        _ => super::fool::specs::upgrade_delta(card_id),\n",
     "        _ => super::twin::upgrade_delta(card_id)\n            .or_else(|| super::fool::specs::upgrade_delta(card_id)),\n"))
specs = "".join(f"    crate::cards::twin::{n.lower()},\n" for _, n in ids)
edit(T + "cards/spec_index.rs",
     ("    fs::optimism,\n    fs::twin_shot,\n];\n", "    fs::optimism,\n    fs::twin_shot,\n" + specs + "];\n"),
     ("        CharacterId::Fool => super::fool_pool::FOOL_SPECS,\n", "        CharacterId::Fool => super::fool_pool::FOOL_SPECS,\n        CharacterId::Twin => super::twin::TWIN_SPECS,\n"),
     ("        CharacterId::Fool => super::fool_pool::basic_strike_defend(),\n",
      "        CharacterId::Fool => super::fool_pool::basic_strike_defend(),\n        CharacterId::Twin => Some([CardId::TdStrike, CardId::TdDefend]),\n"),
     ('        CharacterId::Fool => "FOOL_CARD_POOL",\n', '        CharacterId::Fool => "FOOL_CARD_POOL",\n        CharacterId::Twin => "TWIN_CARD_POOL",\n'),
     ("    if super::fool::FOOL_POOL_V0113.contains(&card_id)\n",
      "    if super::twin::TWIN_POOL.contains(&card_id) {\n        return Some(CharacterId::Twin);\n    }\n    if super::fool::FOOL_POOL_V0113.contains(&card_id)\n"))
edit(T + "cards/pool_order.rs", ("        Pool::Character(CharacterId::Fool) => super::fool_pool::generate_all_cards(version),\n",
     "        Pool::Character(CharacterId::Fool) => super::fool_pool::generate_all_cards(version),\n        Pool::Character(CharacterId::Twin) => &super::twin::TWIN_POOL,\n"))
edit(T + "cards/status/helpers.rs", ("        | I::StrikeFool\n", "        | I::StrikeFool\n        | I::TdStrike\n"))
edit(T + "starters.rs", ("        CharacterId::Fool => crate::cards::fool_pool::starter_deck(),\n",
     "        CharacterId::Fool => crate::cards::fool_pool::starter_deck(),\n        CharacterId::Twin => crate::cards::twin::starter_deck(),\n"))
# 専用のレリックはまだないので、共通のものだけが出る
edit(T + "relics/grab_bag.rs", ("        CharacterId::Fool => [FOOL_COMMON, FOOL_UNCOMMON, FOOL_RARE, FOOL_SHOP],\n",
     "        CharacterId::Fool => [FOOL_COMMON, FOOL_UNCOMMON, FOOL_RARE, FOOL_SHOP],\n        CharacterId::Twin => [&[], &[], &[], &[]],\n"))

# ---- キャラクターごとに分かれているほかの所 ----
def after_fool(path, old, new):
    edit(path, (old, old + new))


after_fool(C + "event_log.rs", '        Some(CharacterId::Fool) => "FOOL",\n', '        Some(CharacterId::Twin) => "TWIN",\n')
after_fool("sts2-runai/src/arena.rs", '        CharacterId::Fool => "fool",\n', '        CharacterId::Twin => "twin",\n')
after_fool("sts2-runai/src/arena.rs", '        "necrobinder" => Ok(CharacterId::Necrobinder),\n', '        "twin" => Ok(CharacterId::Twin),\n')
after_fool("sts2-runai/src/ppo/net.rs", '        CharacterId::Fool => ("no_fool_champion.onnx", ""),\n', '        CharacterId::Twin => ("no_twin_champion.onnx", ""),\n')
after_fool("sts2-cli/src/cli/fuzz.rs", '        CharacterId::Fool => "fool",\n', '        CharacterId::Twin => "twin",\n')
after_fool("sts2-cli/src/bin/run_arena.rs", '        CharacterId::Fool => "Fool",\n', '        CharacterId::Twin => "Twin",\n')
after_fool("sts2-wire/src/state_dict.rs", '        "fool" => Some(CharacterId::Fool),\n', '        "twin" => Some(CharacterId::Twin),\n')
after_fool("sts2-wire/src/scenario.rs", '        "Fool" => sts2_core::CharacterId::Fool,\n', '        "Twin" => sts2_core::CharacterId::Twin,\n')
after_fool("sts2-wire/src/emit/combat.rs", '        Some(CharacterId::Fool) => "fool",\n', '        Some(CharacterId::Twin) => "twin",\n')
after_fool("sts2-wire/src/emit/names.rs", '        "Fool" | "fool" => Ok(CharacterId::Fool),\n', '        "Twin" | "twin" => Ok(CharacterId::Twin),\n')
after_fool("sts2-wire/src/emit/names.rs", '        CharacterId::Fool => "Fool",\n', '        CharacterId::Twin => "Twin",\n')
after_fool(T + "potions/all.rs", "        CharacterId::Fool => &PotionKind::V0113_ONLY,\n", "        CharacterId::Twin => &[],\n")
edit(T + "events/act3_glory.rs", ("C::Regent | C::Fool => 3", "C::Regent | C::Fool | C::Twin => 3"))
after_fool("sts2-cli/src/sim/scenario/starter.rs", "        fool: None,\n", "        twin: None,\n")
# カード報酬の下見に使う点数。ほかのキャラと同じくカードの表から出し、連撃の回数だけ足す
edit("sts2-runai/src/eval/card_stats.rs",
     ("            CharacterId::Necrobinder,\n        ]\n", "            CharacterId::Necrobinder,\n            CharacterId::Twin,\n        ]\n"),
     ("    match card_id {\n        // Multi-hit attacks", "    if let Some(c) = sts2_core::twin::card(card_id) {\n"
      "        o.hits = f64::from(c.var(sts2_core::twin::Var::Hits, upgraded).max(1));\n"
      "        o.draw = f64::from(c.var(sts2_core::twin::Var::Cards, upgraded));\n"
      "        o.energy = f64::from(c.var(sts2_core::twin::Var::Energy, upgraded));\n"
      "        o.scaling = c.var(sts2_core::twin::Var::Power, upgraded) > 0;\n    }\n"
      "    match card_id {\n        // Multi-hit attacks"))
h = T + "cards/colorless/helpers.rs"
after_fool(h, "        CharacterId::Fool => &POOLS[5],\n", "        CharacterId::Twin => &POOLS[6],\n")
after_fool(h, "        CharacterId::Fool => &pools[5],\n", "        CharacterId::Twin => &pools[6],\n")
edit(h,
     ("SmallVec<[CardSpec; 96]>>; 6] = [\n", "SmallVec<[CardSpec; 96]>>; 7] = [\n        OnceLock::new(),\n"),
     ("[[OnceLock<Vec<CardSpec>>; 6];", "[[OnceLock<Vec<CardSpec>>; 7];"),
     ("[const { OnceLock::new() }; 6]", "[const { OnceLock::new() }; 7]"),
     ("        CharacterId::Fool => crate::cards::fool_pool::FOOL_SPECS\n",
      "        CharacterId::Twin => crate::cards::twin::TWIN_SPECS\n            .iter()\n            .map(|f| f())\n"
      "            .filter(|s| s.rarity != crate::cards::types::CardRarity::Basic)\n            .collect(),\n"
      "        CharacterId::Fool => crate::cards::fool_pool::FOOL_SPECS\n"))
edit(T + "cards/colorless/jackpot.rs", ("        Some(c @ CharacterId::Fool) =>", "        Some(c @ (CharacterId::Fool | CharacterId::Twin)) =>"))

for path, t in files.items():
    (root / path).write_text(t, encoding="utf-8")
for src, dst in [(here / "twin_core.rs", C + "twin.rs"), (gen / "twin_cards_generated.rs", C + "twin_cards_generated.rs"),
                 (here / "twin_content.rs", T + "cards/twin.rs"), (here / "twin_rules.rs", "sts2-content/tests/twin_rules.rs"), (gen / "twin_specs_generated.rs", T + "cards/twin_specs_generated.rs")]:
    (root / dst).write_text(src.read_text(encoding="utf-8"), encoding="utf-8")
print(f"{len(ids)}枚を足しました。")
