# 双龍 (The Twin Dragons) — Slay the Spire 2 キャラクターMOD

中国拳法を使う兄妹が、二人で一つのキャラクターとして戦うMODです。開発中です。

同じ方のカードを続けて使うと「ため」が増え、交代する時に、下がる方がためを放ちます。妹の赤龍は重い一撃、兄の青龍は守りと破滅、二人の紫龍は交代の回数で強くなります。

今入っているもの: 初期デッキ、初期レリックとその強化版、カード91枚(赤龍34、青龍34、紫龍21、共通はストライクと防御だけ。エンシェント2枚、協力プレイ用5枚を含む)、前に立つ方とためを見せる二人の顔。戦闘中は兄妹が並んで立ち、交代すると前後が入れ替わります。カードの絵は仮のものです。

## 数値を変える

**`src/TwinDragons.Rules/DuoCards.cs`** だけを直します。`new(12, 16)` は「通常12、強化後16」です。
MODとシミュレーターが同じファイルを読むので、片方だけがずれることはありません。説明文は `src/TwinDragonsMod/TwinDragonsMod/localization` にあります。

### カード調整ツール

ゲームを起動したまま、ブラウザで数値、コスト、名前、説明文を直せます。ビルドは要りません。

1. ゲームを起動し、F8キーを押す(または `mods/TwinDragonsMod/card-editor.url` を開く)。
2. 直して「保存して反映」を押す。図鑑、これから出るカード、今のランのデッキと手札がすぐ変わる。「基本の数値」だけは、次に起動した時から変わる。

- 直した分は `mods/TwinDragonsMod/card-tuning.txt` に入り、起動のたびに読む。1つ前は `card-tuning.txt.bak`。消せば元に戻る。
- このファイルは手元だけの調整。決まったら `DuoCards.cs` と `localization`(英語も)に写し、ファイルを消す。
- 直せるのは日本語の文章だけ。カードの効果そのものは `DuoCards.cs` で直す。
- 協力プレイでは、全員が同じ `card-tuning.txt` を持つ。
- 編集画面は `card-editor.url` がある時だけ動き、このPCからしか開けない。人に配る時は、このファイルと `card-tuning.txt` を外す。
- ゲームなしで画面だけ動かす: `dotnet run --project tools/CardEditor -- 調整のファイル`

## 試す

### 1. シミュレーター(ゲーム不要)

```
dotnet run -c Release --project tools/Simulator -- balance        # 3つの軸のデッキを、自動で1000戦ずつ戦わせて比べる
dotnet run -c Release --project tools/Simulator -- play 紫龍 ボス  # 自分で戦う
dotnet run -c Release --project tools/Simulator -- cards           # カードごとの強さと、AIが選ぶ割合を比べる
dotnet run -c Release --project tools/Simulator -- runs            # 5戦の連戦を3000回、カード選びと休憩所も含めて遊ばせる
dotnet run -c Release --project tools/Simulator -- lean            # 1つの軸に寄せるほど強くなるか確かめる
dotnet run -c Release --project tools/Simulator -- scale           # ターンが進むほどダメージが伸びるか確かめる
dotnet run -c Release --project tools/Simulator -- duel            # AIの強さと速さを確かめる
```

敵のHPと攻撃は本編の1層(エリートはByrdonis、ボスはVantom)を目安にしています。固有の能力は入れていません。弱体と脱力のほかのバフ、デバフ、ポーションは扱いません。数値の大きなずれを見つけるために使い、最後は本編で確かめます。

自動プレイのAIは、15万回ほど自分で戦って「この局面からどれだけHPを残して勝てるか」を学び、1ターンの使い方をすべて調べて一番良いものを選びます。引く順番は見ません。カードや敵の数値を変えると、次に動かした時に自動で学び直します(4コアのPCで1分あまり)。効果の書き方だけを変えた時は気づけないので、`train` で学び直させてください。

「自分で戦って学ぶ」「引きを何通りか想像して選ぶ」という考え方は、[AlphaDefect](https://arxiv.org/html/2611.31076v1) と [spire-mentor](https://github.com/tfriedel/spire-mentor) を参考にしました。コードは使っていません。

前に試した「気の版」(赤と青の気をためて使う)と「型の版」(最後の型と色が次のターンに残る)は、先頭に `気` か `型` を付けると動きます(例: `-- 型 runs`)。
カードは `tools/Simulator/Balance.cs` と `tools/Simulator/KataCards.cs`、説明文は `ki.json` と `kata.json` です。MODには入りません。

スマホのブラウザで遊べる版: `tools/WebSim/build.sh 出力先` で作ります。

規則のテスト: `dotnet test tests/Rules.Tests`

### 2. ゲーム内テスト(ゲームが必要、画面は出ない)

[TestTheSpire](https://www.nuget.org/packages/TestTheSpire) で本物の戦闘を動かし、カードの結果を確かめます。先に下のビルドを済ませ、BaseLibを `mods` に入れておきます。

```
dotnet msbuild tests/GameTests/GameTests.csproj -restore -t:RunSts2Tests
```

まだ一度も実行していません。TestTheSpireの説明では、確認済みの環境はLinux(WSL2)だけです。

### 3. 戦闘中の動きのプレビュー(ゲーム不要、Godot 4.5.1の.NET版が必要)

兄妹の動きを順に見せます。先に下のビルドをして、できた `.pck` を渡します。動きは `DuoStage.cs`、揺れ方は `scenes/combat.tres` で直します。

```
dotnet build tools/CombatPreview
godot --path tools/CombatPreview -- TwinDragonsMod.pckの絶対パス
```

### 4. ゲーム本編(見た目と手触りの確認)

コンソール(`~` キー)でカードや戦闘を直接呼び出せるので、最初から遊び直す必要はありません。`help` で一覧、`help card` で使い方が出ます。

本体0.115.0で、起動して戦闘が動くことを確かめました(2027-01-02)。カード1枚ずつの確認はまだです。

## ビルド

必要なもの: .NET SDK 9以降、Slay the Spire 2 (0.115以降)、[BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.10以降。Godotは不要です。

```
dotnet build src/TwinDragonsMod
```

ゲームが見つかれば `mods` フォルダへ自動でコピーします。場所が違う時は、`src/TwinDragonsMod/local.props.example` を `local.props` という名前でコピーして直します。ゲームが無いPCでも、ビルドが通るかの確認だけはできます。

このリポジトリは公開されています。`sts2.dll` や取り出した素材など、ゲーム本体のファイルは入れないでください。

## 使わせてもらっているもの

[BaseLib](https://github.com/Alchyr/BaseLib-StS2) と [ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2) (MIT)、[StS2PckPacker](https://github.com/BSchneppe/StS2PckPacker) (MIT)、TestTheSpire (LGPL-3.0、テストでだけ使用)。
