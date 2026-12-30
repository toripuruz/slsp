# 双龍 (The Twin Dragons) — Slay the Spire 2 キャラクターMOD

中国拳法を使う兄妹が、二人で一つのキャラクターとして戦うMODです。開発中です。

今入っているもの: 初期デッキ、初期レリックとその強化版、報酬カード43枚(うちレア9枚、パワー11枚。軸に関係ないカード11枚を含む)、赤の気と青の気(書かれたカードでだけ貯まる)、剛勁(次の赤龍のアタックだけを重くする)、発勁、調和、交差。絵はすべて仮のものです。

## 数値を変える

**`src/TwinDragons.Rules/Balance.cs`** だけを直します。`new(12, 15)` は「通常12、強化後15」です。
MODとシミュレーターが同じファイルを読むので、片方だけがずれることはありません。

## 試す

### 1. シミュレーター(ゲーム不要、数秒)

```
dotnet run -c Release --project tools/Simulator -- balance        # 自動で1000戦ずつ戦わせて比べる
dotnet run -c Release --project tools/Simulator -- play 紫龍 ボス  # 自分で戦う
dotnet run -c Release --project tools/Simulator -- cards           # カードごとに2枚足した時の差を比べる
```

敵のHPと攻撃は本編の1層(エリートはByrdonis、ボスはVantom)を目安にしています。固有の能力は入れていません。弱体と脱力のほかのバフ、デバフ、ポーションは扱いません。数値の大きなずれを見つけるために使い、最後は本編で確かめます。

自動プレイは6通りの癖で戦い、一番良かった結果を出します。それでも人間より下手で、特にパワーや引く効果は弱めに出ます。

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

報酬カードは43枚で、本編のキャラクター(約90枚)よりまだ少ないです。本編ではまだ一度も動かしていません。

## ビルド

必要なもの: .NET SDK 9以降、Slay the Spire 2 (0.111以降)、[BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.10以降。Godotは不要です。

```
dotnet build src/TwinDragonsMod
```

ゲームが見つかれば `mods` フォルダへ自動でコピーします。場所が違う時は、`src/TwinDragonsMod/local.props.example` を `local.props` という名前でコピーして直します。ゲームが無いPCでも、ビルドが通るかの確認だけはできます。

このリポジトリは公開されています。`sts2.dll` や取り出した素材など、ゲーム本体のファイルは入れないでください。

## 使わせてもらっているもの

[BaseLib](https://github.com/Alchyr/BaseLib-StS2) と [ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2) (MIT)、[StS2PckPacker](https://github.com/BSchneppe/StS2PckPacker) (MIT)、TestTheSpire (LGPL-3.0、テストでだけ使用)。
