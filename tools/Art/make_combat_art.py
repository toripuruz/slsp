"""戦闘中の立ち絵(透明な背景のPNG)から、ゲームに入れる大きさの絵と、揺れる場所を示すマスクを作る。

python tools/Art/make_combat_art.py 出力先 brother=兄.png sister=妹.png sister_strike=妹の突き.png brother_strike=兄の蹴り.png sister_skill=妹の震脚.png
渡した絵だけを作り直す。

マスク: 赤 = 髪、緑 = 布、青 = 呼吸で上下する上半身。濃いほど大きく動く。
場所の座標は、絵の高さを guide とした時のもの。height は出来上がりの高さで、二つの絵の体の大きさが揃うように決める。構えの絵を差し替えたら、ここも直す。
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

PAD = 28  # 髪や布が揺れた時に、絵の端で切れないための余白

HAIR, CLOTH = 0, 1
# (色, 囲む範囲, 付け根, 付け根から一番大きく動く所までの長さ)
BROTHER = dict(guide=950, height=640, breath=(420, 200), still=[], parts=[
    (HAIR, [(155, 255), (160, 305), (100, 395), (85, 525), (10, 525), (10, 415), (70, 305)], (160, 265), 260),
    (HAIR, [(305, -10), (355, -10), (355, 45), (320, 37)], (335, 40), 60),
    (CLOTH, [(215, 445), (220, 495), (100, 535), (85, 620), (35, 615), (35, 565), (150, 495)], (220, 460), 200),
    (CLOTH, [(340, 435), (365, 435), (355, 555), (335, 645), (280, 650), (290, 615)], (352, 437), 260),
    (CLOTH, [(190, 520), (190, 785), (60, 855), (-5, 775), (0, 715)], (220, 475), 400),
    (CLOTH, [(235, 615), (380, 615), (410, 815), (270, 865)], (300, 445), 480),
])
SISTER = dict(guide=950, height=640, breath=(460, 260), still=[((215, 440), 48)], parts=[
    (HAIR, [(230, 265), (255, 305), (230, 445), (185, 525), (80, 525), (-5, 455), (-5, 305), (70, 215), (180, 255)], (250, 195), 420),
    (HAIR, [(410, 225), (430, 305), (420, 395), (385, 400), (370, 345), (405, 275)], (410, 175), 300),
    (HAIR, [(140, 160), (210, 160), (205, 235), (140, 235)], (205, 135), 130),
    (HAIR, [(425, 145), (475, 145), (475, 230), (425, 230)], (415, 135), 130),
    (HAIR, [(285, -5), (360, -5), (360, 35), (310, 60), (285, 60)], (310, 57), 90),
    (CLOTH, [(230, 615), (370, 615), (300, 845), (135, 825)], (300, 495), 420),
    (CLOTH, [(125, 585), (180, 565), (100, 665), (55, 715), (25, 710), (32, 645)], (220, 535), 260),
    (CLOTH, [(400, 615), (395, 675), (345, 790), (310, 775), (350, 655)], (400, 535), 330),
])
SISTER_STRIKE = dict(guide=961, height=519, breath=(568, 348), still=[], parts=[
    (HAIR, [(592, 158), (592, 258), (372, 313), (112, 408), (-18, 388), (-18, 118), (282, 98), (512, 168)], (612, 178), 620),
    (HAIR, [(612, 218), (572, 338), (392, 448), (212, 548), (72, 528), (82, 308), (372, 298)], (622, 238), 560),
    (HAIR, [(682, -12), (797, -12), (797, 58), (727, 93), (687, 78)], (720, 90), 130),
    (CLOTH, [(512, 558), (512, 638), (152, 818), (82, 708), (112, 538), (282, 528)], (572, 588), 480),
    (CLOTH, [(572, 728), (672, 748), (612, 938), (362, 893)], (632, 608), 420),
])
SISTER_SKILL = dict(guide=1197, height=580, breath=(680, 400), still=[], parts=[
    (HAIR, [(479, 247), (469, 397), (344, 442), (244, 492), (124, 492), (-11, 407), (-11, 207), (34, 37), (114, -13), (304, -13), (304, 177), (404, 257)], (479, 287), 560),
    (HAIR, [(719, 267), (709, 397), (814, 437), (914, 487), (1034, 487), (1169, 387), (1169, 177), (1064, -13), (874, -13), (859, 227)], (714, 287), 560),
    (HAIR, [(544, 37), (674, 37), (674, 102), (614, 127), (544, 107)], (609, 137), 130),
    (CLOTH, [(374, 692), (204, 737), (176, 882), (-1, 862), (44, 767), (144, 637), (254, 657)], (484, 722), 480),
    (CLOTH, [(284, 857), (479, 862), (479, 962), (394, 992), (272, 917)], (484, 807), 330),
    (CLOTH, [(474, 837), (689, 837), (689, 1167), (474, 1167)], (584, 717), 520),
])
BROTHER_STRIKE = dict(guide=964, height=656, breath=(401, 211), still=[], parts=[
    (HAIR, [(431, 131), (441, 211), (231, 246), (-9, 281), (-19, 151), (231, 151)], (431, 171), 460),
    (HAIR, [(451, -19), (531, -19), (531, 26), (506, 43), (461, 31)], (509, 39), 90),
    (CLOTH, [(511, 421), (521, 461), (291, 581), (241, 541), (161, 521), (156, 421), (351, 421)], (521, 436), 380),
    (CLOTH, [(491, 481), (471, 601), (331, 671), (61, 681), (61, 501), (351, 501)], (531, 451), 480),
    (CLOTH, [(591, 451), (611, 541), (521, 781), (311, 756), (411, 621)], (611, 401), 440),
    (CLOTH, [(591, 431), (631, 431), (516, 606), (421, 606), (451, 551)], (621, 401), 330),
])
ARTS = dict(brother=BROTHER, brother_strike=BROTHER_STRIKE, sister=SISTER, sister_strike=SISTER_STRIKE, sister_skill=SISTER_SKILL)


def mask_for(size, art):
    scale = size[1] / art["guide"]
    ys, xs = np.mgrid[0:size[1], 0:size[0]] / scale
    out = np.zeros((size[1], size[0], 3))
    for channel, area, (ax, ay), length in art["parts"]:
        shape = Image.new("L", size)
        ImageDraw.Draw(shape).polygon([(x * scale, y * scale) for x, y in area], fill=255)
        # 絵の外まで広げて、ふちが切れないようにする
        shape = shape.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(9))
        far = np.clip(np.hypot(xs - ax, ys - ay) / length, 0, 1) ** 1.4
        out[..., channel] = np.maximum(out[..., channel], np.asarray(shape) / 255 * far)
    for (x, y), radius in art["still"]:
        out[..., :2] *= np.clip(np.hypot(xs - x, ys - y) / radius - 0.6, 0, 1)[..., None]
    hip, shoulder = art["breath"]
    t = np.clip((hip - ys) / (hip - shoulder), 0, 1)
    out[..., 2] = t * t * (3 - 2 * t)
    return Image.fromarray((out * 255).round().astype("uint8"))


def main(out, *pairs):
    for name, path in (pair.split("=", 1) for pair in pairs):
        art = ARTS[name]
        src = Image.open(path).convert("RGBA")
        size = (round(src.width * art["height"] / src.height), art["height"])
        # 透明な所の色がにじまないよう、透明度を掛けてから縮める
        small = src.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")
        mask = mask_for(size, art)
        small = ImageOps.expand(small, PAD, 0)
        # マスクは余白へ端の値を伸ばす。0にすると、跳ね上がった髪が絵の端で平らに切れる
        mask = Image.fromarray(np.pad(np.asarray(mask), ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge"))
        small.save(Path(out) / f"{name}.png", optimize=True)
        mask.save(Path(out) / f"{name}_sway.png", optimize=True)


if __name__ == "__main__":
    main(*sys.argv[1:])
