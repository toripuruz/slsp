# 選択画面とアイコンの絵を差し替える

1920×1080の一枚絵から、選択画面の背景、選択ボタン、アイコン、マップの目印をまとめて作る(Pythonと Pillow が必要)。

```
python tools/Art/make_character_ui.py 一枚絵.png src/TwinDragonsMod/TwinDragonsMod/images/charui
```

二人の顔の位置が変わった時は、スクリプトの中の切り出し範囲も直す。
