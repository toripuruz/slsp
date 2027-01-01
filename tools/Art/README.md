# 選択画面とアイコンの絵を差し替える

1920×1080の一枚絵から、選択画面の背景、選択ボタン、アイコン、マップの目印をまとめて作る(Pythonと Pillow が必要)。

```
python tools/Art/make_character_ui.py 一枚絵.png src/TwinDragonsMod/TwinDragonsMod/images/charui
```

二人の顔の位置が変わった時は、スクリプトの中の切り出し範囲も直す。

# 戦闘中の立ち絵を差し替える

背景が透明な構えの絵を2枚渡すと、ゲームに入れる大きさの絵と、髪や布の揺れる場所を示すマスクを作る(Pillow と NumPy が必要)。

```
python tools/Art/make_combat_art.py 兄.png 妹.png src/TwinDragonsMod/TwinDragonsMod/images/combat
```

ポーズが変わった時は、スクリプトの中の揺れる範囲と、`scenes/combat.tres` の足元の位置(`offset`)も直す。
