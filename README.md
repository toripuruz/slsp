# 双龍 (The Twin Dragons) — Slay the Spire 2 キャラクターMOD

中国拳法を使う兄妹が、二人で一つのキャラクターとして戦うMODです。開発中です。

今入っているもの: 初期デッキ、初期レリックとその強化版、報酬カード51枚(うちレア9枚、パワー11枚。軸に関係ないカード13枚を含む)、赤の気と青の気(書かれたカードでだけ貯まる)、剛勁(次の赤龍のアタックだけを重くする)、発勁、調和、交差。絵はすべて仮のものです。

## 数値を変える

**`src/TwinDragons.Rules/Balance.cs`** だけを直します。`new(12, 15)` は「通常12、強化後15」です。
MODとシミュレーターが同じファイルを読むので、片方だけがずれることはありません。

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

もう1つの試作「兄妹の版」(同じ方のカードを続けて使うとたまり、交代した時に下がる方が放つ)は、先頭に `兄妹` を付けます。
カードは `tools/Simulator/DuoCards.cs`、説明文は `tools/Simulator/duo.json` です。`scale` では、1ターンの交代の回数と、放った時のためも出ます。

試作中の「型の版」(最後の型と色が次のターンに残る。赤龍は同じ型を重ねる、青龍は型の種類、紫龍は交差)は、どのコマンドも先頭に `型` を付けると動きます(例: `-- 型 runs`)。
カードは `tools/Simulator/KataCards.cs`、説明文は `tools/Simulator/kata.json` にあり、MODにはまだ入っていません。

スマホのブラウザで遊べる版: `tools/WebSim/build.sh 出力先` で作ります。

規則のテスト: `dotnet test tests/Rules.Tests`

### 2. ゲーム内テスト(ゲームが必要、画面は出ない)

[TestTheSpire](https://www.nuget.org/packages/TestTheSpire) で本物の戦闘を動かし、カードの結果を確かめます。先に下のビルドを済ませ、BaseLibを `mods` に入れておきます。

```
dotnet msbuild tests/GameTests/GameTests.csproj -restore -t:RunSts2Tests
```

まだ一度も実行していません。TestTheSpireの説明では、確認済みの環境はLinux(WSL2)だけです。

### 3. ゲーム本編(見た目と手触りの確認)

コンソール(`~` キー)でカードや戦闘を直接呼び出せるので、最初から遊び直す必要はありません。`help` で一覧、`help card` で使い方が出ます。

報酬カードは51枚で、本編のキャラクター(約90枚)よりまだ少ないです。本編ではまだ一度も動かしていません。

## ビルド

必要なもの: .NET SDK 9以降、Slay the Spire 2 (0.111以降)、[BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.10以降。Godotは不要です。

```
dotnet build src/TwinDragonsMod
```

ゲームが見つかれば `mods` フォルダへ自動でコピーします。場所が違う時は、`src/TwinDragonsMod/local.props.example` を `local.props` という名前でコピーして直します。ゲームが無いPCでも、ビルドが通るかの確認だけはできます。

このリポジトリは公開されています。`sts2.dll` や取り出した素材など、ゲーム本体のファイルは入れないでください。

## 使わせてもらっているもの

[BaseLib](https://github.com/Alchyr/BaseLib-StS2) と [ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2) (MIT)、[StS2PckPacker](https://github.com/BSchneppe/StS2PckPacker) (MIT)、TestTheSpire (LGPL-3.0、テストでだけ使用)。
