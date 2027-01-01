# 本家を模した通しプレイ

敵、イベント、ポーション、レリック、マップのある流れの中で双龍を試すためのもの。本家の中身を再現した [spire-mentor](https://github.com/tfriedel/spire-mentor)(MITライセンス、Copyright は同リポジトリの LICENSE を参照)を取得し、双龍を足してビルドする。spire-mentor のコードも本家のデータも、このリポジトリには入れない。

```sh
tools/FullRun/setup.sh /tmp/fullrun
tools/FullRun/compare.sh /tmp/fullrun/spire-mentor/sts2-rs/target/release/run_arena /tmp/fullrun/result
```

`compare.sh` は双龍と本家の5キャラを48回ずつ遊ばせ、1戦ごとの被ダメージと進んだ所を表にする。**`run_arena` をそのまま使って比べてはいけない。** 本家の5キャラだけが学習済みの補助を使うので、双龍が実際よりずっと弱く見える。

| ファイル | 中身 |
| --- | --- |
| `setup.sh` | 取得、双龍の追加、確かめ、ビルドをまとめて行う |
| `port.py` | spire-mentor の決まった版に双龍を足す |
| `twin_core.rs` / `twin_content.rs` | 気、交差、パワー / カードの効果 |
| `twin_rules.rs` | C#のシミュレーターが書き出した3000通りの手順で、同じ動きをするか確かめる |
| `compare.sh` / `fights.py` | 同じ条件で通しプレイを回す / 記録から表を作る |

数値は `Balance.cs` から生成するので、二重に直す必要はない。カードの**効果**を変えた時は `twin_content.rs` も直す(直し忘れると `twin_rules.rs` が落ちる)。

## 本家と違う所

- 双龍専用のレリックとポーションはまだないので、共通のものだけが出る。
- 双龍のパワーはエンジンのパワーの一覧に入れていない。パワーの数を数えるレリックなどには反応しない。
- 初期レリックは、別のキャラの枠を借りている。
- AIは人より弱い所も強い所もある。クリア率そのものではなく、同じAIで遊ばせた本家のキャラとの差を見る。
