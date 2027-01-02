# 選択画面とアイコンの絵を差し替える

1920×1080の一枚絵から、選択画面の背景、選択ボタン、アイコン、マップの目印をまとめて作る(Pythonと Pillow が必要)。

```
python tools/Art/make_character_ui.py 一枚絵.png src/TwinDragonsMod/TwinDragonsMod/images/charui
```

二人の顔の位置が変わった時は、スクリプトの中の切り出し範囲も直す。

# 戦闘中の立ち絵を差し替える

背景が透明な絵を渡すと、ゲームに入れる大きさの絵と、髪や布の揺れる場所を示すマスクを作る(Pillow と NumPy が必要)。

```
python tools/Art/make_combat_art.py src/TwinDragonsMod/TwinDragonsMod/images/combat brother=兄.png sister=妹.png sister_strike=妹の突き.png brother_strike=兄の蹴り.png sister_skill=妹の震脚.png brother_skill=兄の円.png sister_hurt=妹の被弾.png brother_hurt=兄の被弾.png
```

ポーズが変わった時は、スクリプトの中の揺れる範囲と、`scenes/combat.tres` の足元の位置(`offset`)も直す。

# エネルギーの玉とアイコンの縁取りを作り直す

```
python tools/Art/make_energy_orb.py src/TwinDragonsMod/TwinDragonsMod/images/charui
```

休憩所と商人の兄妹は、`scenes/combat.tres` の絵をそのまま並べている。位置と大きさは `scenes/rest_site.tres` と `scenes/merchant.tres` で直す。

## レリックとポーションの仮のアイコン

`python3 tools/Art/make_item_icons.py` が `images/relics` と `images/potions` に描く(ChromiumとPillowが要る)。
本番の絵ができたら、同じ名前のpngを置き換える。レリックは94×94と `big/` の256×256、ポーションは94×94。`_outline` は輪郭用。
