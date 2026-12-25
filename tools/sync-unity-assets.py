"""ブラウザ版（web/）の画像・音・データを、Unity 版（unity/Assets/Resources/Sereness/）へ写す。

Unity は webp を読めないので、PNG（すきとおった絵）か JPG（すきとおらない絵）に変換する。
- 立ち絵（ex/*_full_*）は高さ800まで小さくする
- バストアップは戦闘用の軽い版（ex/rb/）を使い、ex/ には rb にない絵だけ入れる
- 設定資料（*_sheet）は入れない

使い方（リポジトリのいちばん上で）:  python3 tools/sync-unity-assets.py
"""
import os
import re
import shutil
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
W = os.path.join(ROOT, "web")
O = os.path.join(ROOT, "unity", "Assets", "Resources", "Sereness")


def has_alpha(im):
    return im.mode in ("RGBA", "LA") and im.getchannel("A").getextrema()[0] < 250


def main():
    rb = {f[:-5] for f in os.listdir(os.path.join(W, "ex", "rb"))}
    n = 0
    for d in ["ex", "ex/rb", "art", "rpg", "rpg/door", "pon"]:
        os.makedirs(os.path.join(O, d), exist_ok=True)
        for f in sorted(os.listdir(os.path.join(W, d))):
            if not f.endswith(".webp") or "sheet" in f:
                continue
            base = f[:-5]
            if d == "ex" and re.match(r"(.*_)?(bust|bb)_", f) and base in rb:
                continue
            im = Image.open(os.path.join(W, d, f))
            if d == "ex" and im.height > 800:
                im = im.resize((round(im.width * 800 / im.height), 800), Image.LANCZOS)
            if has_alpha(im):
                out = os.path.join(O, d, base + ".png")
                im.save(out, optimize=True)
            else:
                out = os.path.join(O, d, base + ".jpg")
                im.convert("RGB").save(out, quality=88)
            n += 1
    # 設定資料（大きいので高さ1400まで小さくして JPG）
    for f in sorted(os.listdir(os.path.join(W, "ex"))):
        if f.endswith("_sheet.webp"):
            im = Image.open(os.path.join(W, "ex", f))
            if im.height > 1400:
                im = im.resize((round(im.width * 1400 / im.height), 1400), Image.LANCZOS)
            im.convert("RGB").save(os.path.join(O, "ex", f[:-5] + ".jpg"), quality=85)
            n += 1
    for sub, src in [("bgm", os.path.join(W, "bgm")), ("data", os.path.join(ROOT, "data"))]:
        os.makedirs(os.path.join(O, sub), exist_ok=True)
        for f in os.listdir(src):
            shutil.copy(os.path.join(src, f), os.path.join(O, sub, f))
    print(f"画像 {n} 枚と、音・データを写しました", file=sys.stderr)


if __name__ == "__main__":
    main()
