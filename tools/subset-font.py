"""Subsets a CJK font to the characters the docs site actually renders.

The browser build cannot read OS fonts, so the site embeds one font. Noto Sans CJK SC is
SIL OFL 1.1, which allows redistribution of subsets as long as the license travels with it.

Usage: python tools/subset-font.py <source.otf> <chars.txt> <target.otf>
"""
import sys

from fontTools import subset
from fontTools.ttLib import TTFont

source, chars_file, target = sys.argv[1], sys.argv[2], sys.argv[3]
chars = open(chars_file, encoding="utf-8").read()

options = subset.Options()
options.layout_features = ["*"]
options.name_IDs = ["*"]
options.name_languages = ["*"]
options.notdef_outline = True
options.recalc_bounds = True

font = TTFont(source)
subsetter = subset.Subsetter(options)
subsetter.populate(text=chars)
subsetter.subset(font)
font.save(target)

family = font["name"].getDebugName(1)
print(f"family={family!r} glyphs={len(font.getGlyphOrder())} bytes={len(open(target,'rb').read())}")

# Keep the covered code points next to the subset so a test can fail when docs text outgrows it.
covered = sorted({chr(cp) for cp in font.getBestCmap()})
with open(target + ".coverage.txt", "w", encoding="utf-8") as handle:
    handle.write("".join(covered))
