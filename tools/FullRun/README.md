# 本家を模した通しプレイ

敵、イベント、ポーション、レリック、マップのある流れの中で双龍を試すためのもの。本家の中身を再現した [spire-mentor](https://github.com/tfriedel/spire-mentor)(MITライセンス、Copyright は同リポジトリの LICENSE を参照)を取得し、双龍を足してビルドする。spire-mentor のコードも本家のデータも、このリポジトリには入れない。

```sh
tools/FullRun/setup.sh /tmp/fullrun
/tmp/fullrun/spire-mentor/sts2-rs/target/release/run_arena sweep \
  --character twin --seeds 16 --game-version v0.111.0 \
  --policy heuristic --combat eval-cheap --sims 200 --boss-sims 800 \
  --record-runs /tmp/fullrun/runs --out /tmp/fullrun/report.jsonl
```

`--character` を `ironclad` や `silent` などに変えると、同じAIで本家のキャラと比べられる。`--policy tiered` は、カードを選ぶ時に模擬戦をして比べる(遅いが、選び方がうまい)。

| ファイル | 中身 |
| --- | --- |
| `setup.sh` | 取得、双龍の追加、確かめ、ビルドをまとめて行う |
| `port.py` | spire-mentor の決まった版に双龍を足す |
| `twin_core.rs` / `twin_content.rs` | 気、交差、パワー / カードの効果 |
| `twin_rules.rs` | C#のシミュレーターが書き出した3000通りの手順で、同じ動きをするか確かめる |
| `fights.py` | 記録した通しプレイから、戦闘ごとの被ダメージを出す |

数値は `Balance.cs` から生成するので、二重に直す必要はない。カードの**効果**を変えた時は `twin_content.rs` も直す(直し忘れると `twin_rules.rs` が落ちる)。

## 本家と違う所

- 双龍専用のレリックとポーションはまだないので、共通のものだけが出る。
- 双龍のパワーはエンジンのパワーの一覧に入れていない。パワーの数を数えるレリックなどには反応しない。
- 初期レリックは、別のキャラの枠を借りている。
- AIは人より弱い所も強い所もある。クリア率そのものではなく、同じAIで遊ばせた本家のキャラとの差を見る。
