"""専用レリックとポーションの仮のアイコンを描く。使い方: python3 tools/Art/make_item_icons.py
ChromiumとPillowが要る(場所は環境変数CHROMIUMで変えられる)。本番の絵ができたら、同じ名前のpngを置き換える。"""
import os
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageFilter

CHROMIUM = os.environ.get("CHROMIUM", "/opt/pw-browsers/chromium")
OUT = Path(__file__).resolve().parents[2] / "src/TwinDragonsMod/TwinDragonsMod/images"
RED, BLUE, GOLD, CREAM, DARK = "#a8423c", "#456a9c", "#c79a4b", "#e2d2b4", "#3a2f35"

RELICS = {
    "morning_sandbag": f"""
      <path d="M128 14v40" stroke="{DARK}" stroke-width="10"/><path d="M92 62l36-26 36 26" fill="none" stroke="#8b7a66" stroke-width="9"/>
      <rect x="76" y="58" width="104" height="176" rx="26" fill="#9c6b4a"/><path d="M146 58h8a26 26 0 0 1 26 26v124a26 26 0 0 1-26 26h-22c22-50 24-120 14-176z" fill="#784c38"/>
      <rect x="76" y="82" width="104" height="14" fill="{RED}"/><rect x="76" y="198" width="104" height="14" fill="{RED}"/>
      <path d="M98 126l34 34M104 148l12-12M116 160l12-12" stroke="{CREAM}" stroke-width="7" stroke-linecap="round"/>""",
    "midnight_porridge": f"""
      <path d="M96 84q-16-20 0-38t0-34M132 78q-16-20 0-38t0-34M166 84q-16-20 0-38t0-34" fill="none" stroke="#cfd6de" stroke-width="9" stroke-linecap="round"/>
      <ellipse cx="128" cy="124" rx="98" ry="30" fill="#33496b"/><ellipse cx="128" cy="122" rx="84" ry="21" fill="{CREAM}"/>
      <path d="M30 126c0 62 38 94 98 94s98-32 98-94c-20 30-176 30-196 0z" fill="{BLUE}"/><path d="M226 126c0 62-38 94-98 94 50-14 72-44 74-80 12-4 20-8 24-14z" fill="#33496b"/>
      <rect x="92" y="216" width="72" height="16" rx="5" fill="#33496b"/><path d="M104 118l16 7M140 116l14 8M122 130h12" stroke="#7f9a5c" stroke-width="8" stroke-linecap="round"/>""",
    "sleeve_darts": f"""
      <g id="d"><path d="M128 14l18 92-18 24-18-24z" fill="#b6bfca"/><path d="M128 14l18 92-18 24z" fill="#7c8796"/><rect x="120" y="126" width="16" height="66" rx="5" fill="{DARK}"/>
      <path d="M128 186l20 44-20-12-20 12z" fill="{BLUE}"/></g>
      <use href="#d" transform="rotate(-32 128 226)"/><use href="#d" transform="rotate(32 128 226)"/>""",
    "shared_bun": f"""
      <g transform="rotate(-9 90 130)"><path d="M118 52c-62 0-96 44-96 92 0 36 20 52 90 52l-10-34 16-24-14-28z" fill="{CREAM}"/><path d="M24 160c10 30 30 36 88 36l-8-26c-34 4-62 2-80-10z" fill="#bfa885"/>
      <path d="M118 52l-14 58 14 28-16 24 10 34c-24-8-34-26-34-70 0-40 14-66 40-74z" fill="#8f4a38"/></g>
      <g transform="rotate(9 166 130)"><path d="M138 52c62 0 96 44 96 92 0 36-20 52-90 52l10-34-16-24 14-28z" fill="{CREAM}"/><path d="M232 160c-10 30-30 36-88 36l8-26c34 4 62 2 80-10z" fill="#bfa885"/>
      <path d="M138 52l14 58-14 28 16 24-10 34c24-8 34-26 34-70 0-40-14-66-40-74z" fill="#8f4a38"/></g>""",
    "reverse_scale_shard": f"""
      <path d="M128 16c60 34 88 84 78 142l-44 26 6 30-40 28c-50-28-86-76-80-132 4-40 34-72 80-94z" fill="{RED}"/>
      <path d="M128 16c60 34 88 84 78 142l-44 26 6 30-40 28z" fill="#74292e"/><path d="M128 50c-34 20-52 44-54 72M128 84c-22 14-32 30-34 50M128 118c-12 8-16 18-16 30" fill="none" stroke="#dd8a5c" stroke-width="9" stroke-linecap="round"/>
      <path d="M150 74l-16 42 22 18-20 46" fill="none" stroke="#f0b072" stroke-width="7"/>""",
    "paired_bells": f"""
      <path d="M128 18c-26 20-52 40-56 74M128 18c26 20 52 40 56 74" fill="none" stroke="#7b5a86" stroke-width="10"/><circle cx="128" cy="22" r="14" fill="{GOLD}"/>
      <circle cx="74" cy="150" r="58" fill="{RED}"/><path d="M74 92a58 58 0 0 1 0 116c26-30 26-86 0-116z" fill="#7d2d30"/><path d="M20 150h108" stroke="{GOLD}" stroke-width="10"/><circle cx="74" cy="176" r="10" fill="{DARK}"/><path d="M74 176v32" stroke="{DARK}" stroke-width="8"/>
      <circle cx="184" cy="162" r="58" fill="{BLUE}"/><path d="M184 104a58 58 0 0 1 0 116c26-30 26-86 0-116z" fill="#2f4a74"/><path d="M130 162h108" stroke="{GOLD}" stroke-width="10"/><circle cx="184" cy="188" r="10" fill="{DARK}"/><path d="M184 188v32" stroke="{DARK}" stroke-width="8"/>""",
    "second_helping_bowl": f"""
      <path d="M48 120c-4-34 20-40 34-46 8-28 42-34 58-18 26-10 46 8 46 24 24 4 26 24 22 42z" fill="#eee6d6"/><path d="M140 56c26-10 46 8 46 24 24 4 26 24 22 42h-50c10-24 2-48-18-66z" fill="#c9bda8"/>
      <path d="M26 116h204c0 62-40 104-102 104s-102-42-102-104z" fill="{RED}"/><path d="M230 116c0 62-40 104-102 104 46-18 66-58 68-104z" fill="#7d2d30"/><rect x="88" y="214" width="80" height="20" rx="6" fill="#7d2d30"/>
      <path d="M34 142h188" stroke="{GOLD}" stroke-width="8"/><path d="M176 20l-44 92M204 30l-52 84" stroke="#6b4a36" stroke-width="10" stroke-linecap="round"/>""",
}

POTIONS = {
    "dragons_breath": f"""
      <path d="M108 30h40v44c44 14 66 46 66 82 0 46-36 76-86 76s-86-30-86-76c0-36 22-68 66-82z" fill="#d9c9b2"/>
      <path d="M54 142c20-14 44 10 74 0s52-10 74 0c6 52-28 78-74 78s-80-26-74-78z" fill="#c4512f"/><path d="M128 210c-34-10-34-44-8-66 0 20 14 16 12-10 30 22 40 62-4 76z" fill="#f0ac54"/>
      <rect x="98" y="18" width="60" height="26" rx="7" fill="#7a5238"/><path d="M72 124q12-26 34-32" stroke="#fff6e6" stroke-width="9" fill="none" stroke-linecap="round"/>""",
    "unison_elixir": f"""
      <path d="M100 34h56v34l-16 30c0 12 70 30 70 82 0 34-32 54-82 54s-82-20-82-54c0-52 70-70 70-82l-16-30z" fill="#d9c9b2"/>
      <path d="M128 112c-10 20-70 26-70 68 0 26 28 42 70 42z" fill="{RED}"/><path d="M128 112c10 20 70 26 70 68 0 26-28 42-70 42z" fill="{BLUE}"/>
      <path d="M128 112c22 20 22 36 0 55s-22 36 0 55" fill="none" stroke="#8d6aa6" stroke-width="14"/><rect x="92" y="18" width="72" height="24" rx="7" fill="{GOLD}"/>""",
    "soothing_medicine": f"""
      <rect x="62" y="76" width="132" height="156" rx="24" fill="#5d7f78"/><path d="M150 76h20a24 24 0 0 1 24 24v108a24 24 0 0 1-24 24h-30c18-46 20-108 10-156z" fill="#40605c"/>
      <rect x="84" y="46" width="88" height="34" fill="#40605c"/><path d="M74 24h108l-10 34H84z" fill="{CREAM}"/><path d="M76 56h104" stroke="{RED}" stroke-width="10"/>
      <rect x="92" y="112" width="72" height="84" fill="{CREAM}"/><path d="M128 124c22 22 22 40 0 58-22-18-22-36 0-58z" fill="#7b5a86"/>""",
}


def outline(icon: Image.Image) -> Image.Image:
    """ゲームは輪郭の絵を後ろに敷く。形を少し太らせた白。"""
    alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(7))
    white = Image.new("RGBA", icon.size, (255, 255, 255, 0))
    white.putalpha(alpha)
    return white


def draw(body: str) -> Image.Image:
    with tempfile.TemporaryDirectory() as tmp:
        page, shot = Path(tmp, "icon.html"), Path(tmp, "icon.png")
        page.write_text(f'<body style="margin:0"><svg width="256" height="256" viewBox="-12 -12 280 280">{body}</svg>')
        subprocess.run([CHROMIUM, "--headless", "--no-sandbox", "--hide-scrollbars", "--window-size=256,256",
                        "--default-background-color=00000000", f"--screenshot={shot}", page.as_uri()],
                       check=True, capture_output=True, timeout=30)
        return Image.open(shot).convert("RGBA")


def main() -> None:
    (OUT / "potions").mkdir(exist_ok=True)
    for folder, icons in (("relics", RELICS), ("potions", POTIONS)):
        for name, body in icons.items():
            big = draw(body)
            small = big.resize((94, 94), Image.LANCZOS)
            if folder == "relics":
                big.save(OUT / "relics/big" / f"{name}.png")
            small.save(OUT / folder / f"{name}.png")
            outline(small).save(OUT / folder / f"{name}_outline.png")


if __name__ == "__main__":
    main()
