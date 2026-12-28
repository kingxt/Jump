"""Build static UI subsets from the Google Fonts OFL variable TTFs.

Usage: python3 Tools/build_locale_fonts.py <directory containing NotoSans.ttf,
NotoSansJP.ttf, NotoSansKR.ttf and NotoSansTC.ttf>. Requires fonttools.
BlazeHUD and BlazeDigits are maintained separately.
"""
import json
from pathlib import Path
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

RES = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources"
FAMILIES = {"BlazeWorld": "NotoSans", "BlazeJP": "NotoSansJP",
            "BlazeKR": "NotoSansKR", "BlazeTC": "NotoSansTC"}


def build(directory, name, source, labels):
    chars = set(range(32, 127)) | set(map(ord, "‹›…·×–—“”‘’"))
    for text in labels:
        if text["regularFont"] == name:
            assert text["boldFont"] == name + "Bold"
            chars.update(map(ord, "".join(text.values())))
    font = TTFont(directory / (source + ".ttf"), recalcTimestamp=False)
    available = set(font.getBestCmap())
    missing = chars - available
    if missing:
        raise ValueError(f"{name} missing {''.join(map(chr, sorted(missing)))}")
    if name == "BlazeWorld":
        # Accents, Vietnamese and Cyrillic for future copy and player names.
        for start, stop in [(160, 0x250), (0x400, 0x530), (0x1e00, 0x1f00)]:
            chars.update(available.intersection(range(start, stop)))
    options = subset.Options()
    options.layout_features = []
    options.name_IDs = ["*"]
    options.hinting = False
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=chars)
    subsetter.subset(font)
    for weight, suffix in [(500, ""), (700, "Bold")]:
        axes = {axis.axisTag: axis.defaultValue for axis in font["fvar"].axes}
        axes["wght"] = weight
        static = instantiateVariableFont(font, axes)
        full = name + suffix
        names = static["name"]
        names.names = [r for r in names.names if r.nameID not in (1, 2, 3, 4, 6, 16, 17, 25)]
        for key, value in [(1, full), (2, "Regular"), (3, full), (4, full), (6, full)]:
            names.setName(value, key, 3, 1, 1033)
        target = RES / (full + ".ttf")
        static.save(target)
        print(target.name, len(chars), "characters,", target.stat().st_size, "bytes")


if __name__ == "__main__":
    translations = [json.loads(p.read_text(encoding="utf-8")) for p in (RES / "Locales").glob("*.json")]
    for key, family in FAMILIES.items():
        build(Path(sys.argv[1]), key, family, translations)
