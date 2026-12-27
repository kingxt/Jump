"""Build the original Blaze Digits TTF. Run with Python 3 and fonttools."""
from math import hypot
from pathlib import Path

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

OUTPUT = Path(__file__).resolve().parents[1] / 'Assets/_Game/Resources/BlazeDigits.ttf'
# Upright construction grid, y down. Counters wind in reverse.
HEIGHT = 760
ADVANCE = 554
SLANT = .20


def octagon(x, y, w, h, cut):
    r, b = x + w, y + h
    return [(x+cut,y), (r-cut,y), (r,y+cut), (r,b-cut),
            (r-cut,b), (x+cut,b), (x,b-cut), (x,y+cut)]


six = [
    [(116,0),(441,0),(379,132),(201,132),(151,182),(151,309),
     (210,266),(391,266),(484,359),(484,645),(369,760),
     (115,760),(0,645),(0,116)],
    octagon(151,396,182,232,34)[::-1],
]

digits = [
    [octagon(0,0,484,760,112), octagon(153,134,178,492,36)[::-1]],
    [[(24,117),(209,0),(355,0),(355,626),(461,626),(461,760),
      (39,760),(39,626),(195,626),(195,175),(24,274)]],
    [[(0,106),(106,0),(378,0),(484,106),(484,317),(151,568),(151,622),
      (484,622),(484,760),(0,760),(0,509),(331,258),(331,169),
      (298,136),(187,136),(153,170),(153,247),(0,247)]],
    [[(0,107),(107,0),(377,0),(484,107),(484,304),(412,373),
      (484,442),(484,651),(375,760),(109,760),(0,651),(0,526),
      (153,526),(153,590),(187,624),(296,624),(331,589),(331,475),
      (296,440),(139,440),(186,308),(299,308),(331,276),(331,169),
      (298,136),(186,136),(153,169),(153,224),(0,224)]],
    [[(-8,445),(180,0),(341,0),(151,441),(274,441),(274,267),
      (427,190),(427,441),(501,441),(501,576),(427,576),(427,760),
      (274,760),(274,576),(-8,576)]],
    [[(0,0),(484,0),(484,136),(149,136),(149,275),(204,240),
      (386,240),(484,338),(484,649),(373,760),(108,760),(0,652),
      (0,530),(153,530),(153,590),(187,624),(297,624),(331,590),
      (331,409),(296,374),(185,374),(149,410),(0,410)]],
    six,
    [[(0,0),(484,0),(484,130),(232,760),(60,760),(322,138),
      (144,138),(144,244),(0,244)]],
    [[(109,0),(375,0),(484,109),(484,300),(412,372),(484,444),
      (484,651),(375,760),(109,760),(0,651),(0,444),(72,372),
      (0,300),(0,109)],
     octagon(153,130,178,179,32)[::-1], octagon(153,436,178,194,32)[::-1]],
    [[(484-x,760-y) for x,y in path] for path in six],
]

# Units share the baseline. Keep punctuation clear even on the narrow fuel gauge.
symbols = {
    ' ': (180, []),
    'm': (660, [[(0,256),(128,256),(128,307),(181,256),(285,256),
                 (345,316),(406,256),(527,256),(594,323),(594,760),
                 (458,760),(458,392),(438,372),(389,372),(365,396),
                 (365,760),(229,760),(229,392),(209,372),(160,372),
                 (136,396),(136,760),(0,760)]]),
    's': (452, [[(0,339),(83,256),(384,256),(344,366),(150,366),
                 (132,384),(132,432),(150,450),(307,450),(384,527),
                 (384,678),(302,760),(0,760),(40,650),(234,650),
                 (252,632),(252,580),(234,562),(77,562),(0,485)]]),
    '.': (220, [octagon(0,609,150,151,18)]),
    '/': (394, [[(-45,788),(248,-20),(370,-20),(77,788)]]),
    '%': (704, [octagon(0,0,263,348,65), octagon(99,89,65,170,12)[::-1],
                [(19,760),(499,0),(613,0),(133,760)],
                octagon(369,412,263,348,65),octagon(468,501,65,170,12)[::-1]]),
    '#': (622, [[(69,760),(100,571),(0,571),(0,452),(119,452),
                 (142,308),(41,308),(41,189),(161,189),(192,0),(303,0),
                 (272,189),(378,189),(409,0),(520,0),(489,189),(574,189),
                 (574,308),(470,308),(447,452),(531,452),(531,571),
                 (428,571),(397,760),(286,760),(317,571),(211,571),(180,760)],
                [(230,452),(336,452),(359,308),(253,308)]]),
}


def glyph(contours, advance):
    pen = TTGlyphPen(None)
    for path in contours:
        def point(x, y):
            return round(x + 35 + SLANT*(HEIGHT/2-y)), HEIGHT-y

        # Ease sharp corners very slightly while retaining the large bevels.
        for i, (x,y) in enumerate(path):
            def toward(neighbor):
                dx, dy = neighbor[0]-x, neighbor[1]-y
                t = min(.25, 9/hypot(dx,dy))
                return point(x+dx*t, y+dy*t)
            (pen.lineTo if i else pen.moveTo)(toward(path[i-1]))
            pen.qCurveTo(point(x,y), toward(path[(i+1) % len(path)]))
        pen.closePath()
    result = pen.glyph()
    result.recalcBounds({})
    return result, (advance, result.xMin)


def build():
    charset = {str(i): (ADVANCE, paths) for i, paths in enumerate(digits)}
    charset.update(symbols)
    cmap = {ord(c): f'uni{ord(c):04X}' for c in charset}
    entries = {'.notdef': glyph([octagon(0,0,484,760,12),
                                 octagon(64,64,356,632,12)[::-1]], ADVANCE)}
    for c, (advance, contours) in charset.items():
        entries[cmap[ord(c)]] = glyph(contours, advance)
    fb = FontBuilder(1000, isTTF=True)
    fb.setupGlyphOrder(list(entries))
    fb.setupCharacterMap(cmap)
    fb.setupGlyf({k:g for k,(g,_) in entries.items()})
    fb.setupHorizontalMetrics({k:m for k,(_,m) in entries.items()})
    fb.setupHorizontalHeader(ascent=880, descent=-120, caretSlopeRise=1000, caretSlopeRun=200)
    fb.setupNameTable(dict(familyName='Blaze Digits', styleName='Regular',
                           fullName='Blaze Digits', psName='BlazeDigits',
                           uniqueFontIdentifier='BlazeDigits-1.0', version='Version 1.0'))
    fb.setupOS2(sTypoAscender=880, sTypoDescender=-120, usWinAscent=880, usWinDescent=120,
                sCapHeight=760, sxHeight=504, usWeightClass=800, fsType=0)
    fb.setupPost(italicAngle=-11.31)
    fb.font['head'].created = fb.font['head'].modified = 3800000000
    fb.font.recalcTimestamp = False
    fb.save(OUTPUT)


if __name__ == '__main__':
    build()
