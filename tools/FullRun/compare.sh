#!/usr/bin/env bash
# 双龍と本家のキャラを、同じ条件のAIで比べる。
# 使い方: compare.sh <run_arena> <空の出力先> [回数] [キャラ...]
#
# spire-mentor は、本家の5キャラだけに人のプレイなどから学んだ補助を使う。そのまま比べると双龍だけ不利になり、
# 被ダメージが2倍近くに見える。ここでは全員の補助を切り、同じ決まりで読ませる。
set -euo pipefail
arena=$(realpath "$1") out=$(realpath -m "$2") runs=${3:-48}
shift $(($# > 3 ? 3 : $#))
[ $# -gt 0 ] || set -- twin ironclad silent defect regent necrobinder
here=$(cd "$(dirname "$0")" && pwd)
mkdir -p "$out"
python3 -I - "$out/plain_net.json" <<'P'
import json, sys
zeros = lambda rows, cols: [[0.0] * cols for _ in range(rows)]
lin = [0.0] * 24
lin[21] = 1.0  # 元からある決まりの点数だけを見る
json.dump({"state_dim": 32, "action_dim": 24, "hidden": 2, "emb_dim": 2, "temperature": 1.0,
           "keys": ["<unk>", "end_turn"], "w1": zeros(2, 32), "b1": [0.0] * 2, "w2": zeros(2, 2), "b2": [0.0] * 2,
           "emb": zeros(2, 2), "bias": [0.0] * 2, "proj": zeros(2, 24), "lin": lin}, open(sys.argv[1], "w"))
P
export STS2_ROLLOUT_NET=$out/plain_net.json STS2_RUNAI_PRIOR_NET=off
export STS2_RUNAI_MCTS_OVERRIDES=removed_counts_forms=0,endturn_widening_c=5.787,draw_widening_c=2.0
for c in "$@"; do
  mkdir -p "$out/$c"
  # 途中で打ち切ると、早く終わる負けた回ばかりが残って比べられなくなる
  "$arena" sweep --seeds "$runs" --act1 overgrowth --character "$c" --policy heuristic \
    --combat eval-cheap --sims 200 --boss-sims 200 --game-version v0.111.0 \
    --record-runs "$out/$c" --out "$out/$c.jsonl" > "$out/$c.log" 2>&1
done
python3 -I "$here/fights.py" "$out"
