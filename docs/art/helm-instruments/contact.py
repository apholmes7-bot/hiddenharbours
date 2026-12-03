"""Contact sheets for the helm instruments: run after make_helm_instruments.py.

    python -I docs/art/helm-instruments/contact.py

Writes contact/:
    pieces_states_1x.png / _4x.png     every piece composed in its four states (day, night, off, broken)
    class_<n>_<name>_1x.png / _4x.png  each boat class's whole helm, day row over night row, the existing
                                       finished pieces (wheel, lever, compass, tiller, wind dial) beside
                                       the new ones
    sounder_bottoms_4x.png             the three bottom types side by side at three depths
    beside_existing_4x.png             new pieces next to the finished rig renders, for the match check

Composition here is ONLY for looking: it reads each piece's JSON and stacks body, parts and overlay the
way the JSON says, with demo values. Every pixel is copied, never scaled except by whole-number
nearest-neighbour for the 4x sheets.
"""
import json
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from helmpx import PLATE, Canvas  # noqa: E402

OUT = os.path.join(HERE, 'contact')
REF = os.path.join(HERE, 'reference')
H = 144
STATES = ('day', 'night', 'off', 'broken')
_cache = {}


def load(path):
    if path not in _cache:
        _cache[path] = Image.open(os.path.join(HERE, path)).convert('RGBA')
    return _cache[path]


def piece(key):
    with open(os.path.join(HERE, 'pieces', key + '.json')) as f:
        return json.load(f)


def cell(img, i, cw, ch, row=0):
    return img.crop((i * cw, row * ch, (i + 1) * cw, (row + 1) * ch))


def paste(dst, src, x, y):
    dst.alpha_composite(src, (int(x), int(y)))


def frame(p, part_name, i, state):
    part = next(x for x in p['parts'] if x['name'] == part_name)
    img = load(part['sheet'])
    cw, ch = part['cell']
    r = 1 if (state == 'night' and len(part['rows']) == 2) else 0
    cols, lines = part['columns'], part['lines_per_state']
    return cell(img, i % cols, cw, ch, r * lines + i // cols), part


# what each piece shows on the contact sheets: (part, frame, at or None) per state; 'night' defaults to 'day'
def demo(key):
    on_needle = {'tach': 26, 'fuel': 17, 'speed': 22, 'wind_speed': 14}
    D = {}
    if key in on_needle:
        lamp = [('lamp', 0, None)] if key == 'fuel' else []
        D = {'day': [('needle', on_needle[key], None)], 'off': [('needle', 0, None)], 'broken': []}
        if key == 'fuel':
            D['night'] = [('needle', 2, None)] + lamp
    elif key == 'tach_twin':
        D = {'day': [('needle_port', 18, None), ('needle_stbd', 17, None)],
             'off': [('needle_port', 0, None), ('needle_stbd', 0, None)], 'broken': [('needle_port', 0, None)]}
    elif key == 'temp_oil':
        D = {'day': [('needle_temp', 8, None), ('needle_oil', 11, None)],
             'off': [('needle_temp', 0, None), ('needle_oil', 0, None)], 'broken': [('needle_oil', 0, None)]}
    elif key == 'warn_lamps':
        D = {'day': [], 'night': [('lit', 3, (35, 63))], 'off': [], 'broken': []}
        D['day'] = [('lit', 5, (35, 101))]
    elif key == 'gear':
        D = {'day': [('lit', 0, (5, 31))], 'night': [('lit', 1, (5, 62))], 'off': [], 'broken': [('lit', 2, (5, 93))]}
    elif key == 'tanks':
        D = {'day': [('bar_0', 11, None), ('bar_1', 2, None), ('bar_2', 14, None)],
             'off': [], 'broken': [('bar_0', 6, None)]}
    elif key == 'switches':
        p = piece(key)
        rk = next(x for x in p['parts'] if x['name'] == 'rocker')
        names = rk['suggested']['pilot (Cape, Novi, wheelhouse)']
        on = {'nav', 'inst', 'bilge'}
        lst = []
        lst_off = []
        for (x, y), n in zip(rk['sockets'], names):
            lst.append(('rocker', rk['index'][f'{n}:{"on" if n in on else "off"}'], (x + 1, y + 1)))
            lst_off.append(('rocker', rk['index'][f'{n}:off'], (x + 1, y + 1)))
        D = {'day': lst, 'off': lst_off, 'broken': lst_off}
    elif key == 'sounder':
        D = {'day': [('screen', 1, None), ('range_knob', 1, None), ('range_lamp', 0, (91, 35))],
             'night': [('screen', 6, None), ('range_knob', 1, None), ('range_lamp', 0, (91, 35)),
                       ('alarm_lamp', 0, None)],
             'off': [('range_knob', 1, None)], 'broken': [('range_knob', 1, None)]}
    elif key == 'loran':
        D = {'day': [('steer_bar', 4, None), ('closing_bar', 5, None), ('memory_pip', 0, (22, 52)),
                     ('memory_pip', 0, (30, 52)), ('memory_pip', 1, (38, 52)), ('fix_lamp', 0, None),
                     ('power_lamp', 0, None)],
             'night': [('steer_bar', 6, None), ('closing_bar', 2, None), ('memory_pip', 1, (22, 52)),
                       ('memory_pip', 0, (30, 52)), ('fix_lamp', 1, None), ('power_lamp', 0, None)],
             'off': [], 'broken': [('power_lamp', 0, None)]}
    elif key == 'plotter':
        D = {'day': [('sample_chart', 0, None), ('range_pips', 3, None)],
             'off': [], 'broken': [('sample_chart', 0, None)]}
    elif key == 'radar':
        D = {'day': [('sweep', 6, None), ('echo', 0, (70, 30)), ('echo', 2, (36, 70)), ('echo', 1, (60, 46)),
                     ('range_knob', 2, None), ('power_lamp', 0, None)],
             'off': [('range_knob', 2, None)], 'broken': [('range_knob', 2, None)]}
    elif key in ('compass', 'compass_white'):
        D = {'day': [('card', 9, None)], 'night': [('card', 9, None)], 'off': [('card_unlit', 9, None)],
             'broken': [('card', 50, None)]}
    elif key == 'autopilot':
        D = {'day': [('rudder_needle', 9, None), ('course_knob', 4, None), ('mode_lever', 0, None),
                     ('mode_lamp', 0, None)],
             'night': [('rudder_needle', 5, None), ('course_knob', 4, None), ('mode_lever', 0, None),
                       ('mode_lamp', 1, None)],
             'off': [('rudder_needle', 7, None), ('course_knob', 4, None), ('mode_lever', 1, None)],
             'broken': [('course_knob', 4, None), ('mode_lever', 1, None)]}
    elif key == 'vhf':
        D = {'day': [('channel_knob', 9, None), ('mic', 0, None), ('lamps', 1, (67, 79)), ('lamps', 2, (93, 17))],
             'night': [('channel_knob', 3, None), ('mic', 1, None), ('lamps', 0, (55, 79)), ('lamps', 2, (93, 17))],
             'off': [('channel_knob', 9, None), ('mic', 0, None)], 'broken': [('channel_knob', 9, None), ('mic', 1, None)]}
    elif key in ('hauler', 'winch'):
        levers = ['lever'] if key == 'hauler' else ['lever_port', 'lever_stbd']
        D = {'day': [(lv, 0, None) for lv in levers] + [('needle', 13, None), ('pto_lamp', 0, None)],
             'off': [(lv, 1, None) for lv in levers] + [('needle', 0, None)],
             'broken': [(lv, 2, None) for lv in levers] + [('needle', 20, None)]}
    elif key == 'twin_levers':
        D = {'day': [('lever_port', 7, None), ('lever_stbd', 7, None), ('gear_lamp', 0, (41, 31)),
                     ('gear_lamp', 0, (95, 31))],
             'night': [('lever_port', 4, None), ('lever_stbd', 1, None), ('gear_lamp', 1, (41, 59)),
                       ('gear_lamp', 2, (95, 87))],
             'off': [('lever_port', 4, None), ('lever_stbd', 4, None)],
             'broken': [('lever_port', 4, None), ('lever_stbd', 8, None)]}
    elif key == 'telegraph':
        D = {'day': [('handle', 1, None), ('order_lamp', 1, (15, 35)), ('order_lamp', 1, (55, 35))],
             'night': [('handle', 3, None), ('order_lamp', 3, (15, 65)), ('order_lamp', 4, (55, 80))],
             'off': [('handle', 3, None)], 'broken': [('handle', 6, None)]}
    elif key == 'portable_tank':
        D = {'day': [('needle', 6, None)], 'off': [('needle', 6, None)], 'broken': [('needle', 0, None)]}
    elif key == 'punt_tiller':
        D = {'day': [('arm_half', 2, None)], 'night': [('arm_full', 4, None)], 'off': [('arm_idle', 4, None)],
             'broken': [('arm_broken', 6, None)]}
    else:
        D = {'day': []}
    D.setdefault('night', D['day'])
    D.setdefault('off', [])
    D.setdefault('broken', [])
    return D


def compose(key, state, D=None):
    p = piece(key)
    w, h = p['size']
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    paste(out, cell(load(p['body']['sheet']), STATES.index(state), w, h), 0, 0)
    for name, i, at in (D or demo(key))[state]:
        img, part = frame(p, name, i, state)
        x, y = at if at is not None else part['at']
        paste(out, img, x, y)
    paste(out, cell(load(p['overlay']['sheet']), STATES.index(state), w, h), 0, 0)
    return out


def x4(img, k=4):
    return img.resize((img.width * k, img.height * k), Image.NEAREST)


def panel(w, h, night):
    return Image.new('RGBA', (w, h), PLATE['panel_night' if night else 'panel_day'] + (255,))


# ---------------------------------------------------------------------------------------------
# existing finished pieces, from the reference renders of the rigs (reference/)
# ---------------------------------------------------------------------------------------------
def ref(name):
    p = os.path.join(REF, name)
    return Image.open(p).convert('RGBA') if os.path.exists(p) else None


def existing(kind, night):
    """A band-sized cell for an existing finished piece, cut the way HelmBandGeometry cuts it."""
    sfx = '_night' if night else ''
    if kind == 'wheel':
        img = ref(f'wheel{sfx}.png') or ref('wheel.png')
        cellw = Image.new('RGBA', (256, H), (0, 0, 0, 0))
        # the wheel cell's top half, hub on the band's bottom edge (WheelTopPad = 16)
        cellw.alpha_composite(img.crop((0, 0, 256, 128)), (0, 16))
        return cellw
    if kind == 'drive':
        img = ref(f'lever{sfx}.png') or ref('lever.png')
        cellw = Image.new('RGBA', (120, H), (0, 0, 0, 0))
        cellw.alpha_composite(img.crop((68, 118, 68 + 96, 118 + 144)), (0, 0))
        return cellw
    if kind == 'compass_ritchie':
        img = ref(f'compass_flush{sfx}.png') or ref('compass_flush.png')
        cellw = Image.new('RGBA', (112, H), (0, 0, 0, 0))
        if img is not None:
            sm = img
            # the flush unit is drawn into its own 80 px box in the band: the reference render is the rig's
            # full cell, so take its centred 80 x 80 (the band's FlushW/H) for the look check
            cx, cy = sm.width // 2, sm.height // 2
            cellw.alpha_composite(sm.crop((cx - 40, cy - 40, cx + 40, cy + 40)), (16, 32))
        return cellw
    if kind == 'wind':
        return ref(f'wind_piece_dial{sfx}.png') or ref('wind_piece_dial.png')
    if kind == 'tiller':
        return ref('tiller.png')
    raise KeyError(kind)


def gear_into_drive(night, frame_i):
    """The drive piece with the new gear lamps in its 24 px column (in place of the letter)."""
    d = existing('drive', night)
    g = compose('gear', 'night' if night else 'day',
                {'day': [('lit', frame_i, (5, [31, 62, 93][frame_i]))], 'night': [('lit', frame_i, (5, [31, 62, 93][frame_i]))]})
    d.alpha_composite(g, (96, 0))
    return d


# ---------------------------------------------------------------------------------------------
# the classes: what each one's whole helm holds, left to right (centre = wheel or tiller)
# ---------------------------------------------------------------------------------------------
CAP = ('cap', 16)
# (key, title, dash row, overhead row, note). The dash row is the band as it is today (at most 1280 px and
# HelmBandGeometry.MaxPieces = 11 pieces, caps included). The overhead row is a PROPOSAL: real wheelhouses hang
# the radar, the radio and the switch panel from the deckhead; the band has no such row yet (a ui-ux decision).
CLASSES = [
    ('1_dory', 'Dory (oars)', [], [], 'nothing on purpose: a rowed boat has no helm instruments'),
    ('2_outboard_tiller', 'Outboard tiller boats (dory outboard, punt, punt upgraded)',
     ['*tiller', 'gear', 'portable_tank'], [], 'no band: these hulls steer by the tiller card. The tiller leans with '
     'the helm, the gear lamps stand beside it, the portable tank sits on the boards with its cap gauge'),
    ('3_console_skiff', 'Outboard console skiffs and RIBs (console, sport, mk2, tender, Zodiac FRC)',
     [CAP, 'switches', 'tach', 'sounder', '*wheel', 'compass', 'fuel', '*drive', CAP], [],
     'the skiff band with every text plate replaced: rockers with symbols, the tach without numerals, the colour '
     'sounder, gear lamps in place of the gear letter. No autopilot: these hulls carry outboards'),
    ('3b_twin_skiff', 'Twin-outboard skiffs and RIBs (sport twin, Zodiac Hurricane)',
     [CAP, 'switches', 'tach_twin', 'sounder', '*wheel', 'compass', 'fuel', 'twin_levers', CAP], [],
     'tach_twin and the twin levers in place of the single tach and lever'),
    ('4_runabout', 'Sterndrive and jet runabouts (bowrider, go-fast, express cruiser)',
     [CAP, 'switches', 'tach', 'temp_oil', 'speed', '*wheel', 'compass', 'fuel', 'autopilot', '*drive', CAP], [],
     'inboard engines: temperature and oil, a speed log, the autopilot option (no outboard)'),
    ('5_novi', 'Novi lobster boats (19 hulls)',
     [CAP, 'switches', 'tach', 'temp_oil', 'sounder', '*wheel', 'compass_white', 'hauler', 'fuel', '*drive', CAP],
     ['radar', 'vhf', 'autopilot'],
     'the pilothouse: diesel gauges, the colour sounder (rock against mud is the whole game for lobster and crab), '
     'the hauler control; radar, radio and the autopilot option overhead'),
    ('6_cape', 'Cape Islander (1982 wheelhouse: the Loran hull)',
     [CAP, 'tach', 'temp_oil', 'sounder', 'loran', '*wheel', 'compass_white', 'hauler', 'fuel', '*drive', CAP],
     ['switches', 'radar', 'plotter', 'vhf', 'autopilot'],
     'the Loran beside the sounder; the switch panel, radar, plotter, radio and autopilot overhead'),
    ('7_sportfisher', 'Sport fishers and motor yacht 84 (twin diesels, flybridge)',
     [CAP, 'switches', 'tach_twin', 'temp_oil', 'sounder', '*wheel', 'compass', 'plotter', 'tanks', 'twin_levers', CAP],
     ['radar', 'autopilot', 'vhf'], 'twin diesels and split tanks'),
    ('8_dragger', 'Draggers and stern trawlers (wheelhouse)',
     [CAP, 'switches', 'warn_lamps', 'tach', 'temp_oil', 'sounder', '*wheel', 'compass_white', 'winch', '*drive', CAP],
     ['radar', 'paper_chart', 'autopilot', 'vhf'], 'the winch control for the warps; the chart on the overhead shelf'),
    ('9_ship', 'Ships (coastal packet, tanker, expedition yacht 120: the bridge)',
     [CAP, 'warn_lamps', 'temp_oil', 'sounder', 'radar', '*wheel', 'compass_white', 'plotter', 'autopilot', 'telegraph', CAP],
     ['vhf', 'tanks'], 'the engine order telegraph in place of a lever'),
    ('10_sloop', 'Sloops (sloop 30, sloop 88)',
     [CAP, 'switches', 'sounder', 'speed', 'wind_speed', '*wind', '*wheel', 'compass', 'autopilot', 'vhf', CAP], [],
     'sail: the wind dial (existing), wind speed and the speed log lead; the auxiliary engine is not drawn here'),
]


def cap_cell(night):
    c = Canvas(16, H)
    c.rrect(4, 8, 8, H - 16, 3, PLATE['rim_night' if night else 'rim_day'])
    c.rrect(5, 9, 6, H - 18, 2, PLATE['face_night' if night else 'face_day'])
    return c.image()


def band_cells(items, night):
    st = 'night' if night else 'day'
    cells = []
    for it in items:
        if isinstance(it, tuple):
            cells.append(('cap', cap_cell(night)))
        elif it.startswith('*'):
            kind = it[1:]
            if kind == 'drive':
                cells.append(('existing: lever (gear lamps new)', gear_into_drive(night, 0 if not night else 1)))
            elif kind == 'tiller':
                cells.append(('new: punt tiller', compose('punt_tiller', st)))
            else:
                cells.append(('existing: ' + kind, existing(kind, night)))
        else:
            cells.append(('new: ' + it, compose(it, st)))
    return cells


def band_row(items, night):
    cells = band_cells(items, night)
    w = sum(c.width for _, c in cells)
    h = max([H] + [c.height for _, c in cells])
    row = panel(max(w, 1), h, night)
    x = 0
    for _, c in cells:
        paste(row, c, x, h - c.height if c.height > H else 0)
        x += c.width
    return row, w


def class_sheet(key, dash, over):
    """Overhead row (if any) above the dash row, day block over night block."""
    if not dash:
        out = Image.new('RGBA', (320, 2 * H + 4), (0, 0, 0, 255))
        out.alpha_composite(panel(320, H, False), (0, 0))
        out.alpha_composite(panel(320, H, True), (0, H + 4))
        return out, 0, 0
    banded = isinstance(dash[0], tuple)
    blocks = []
    w_dash = w_over = 0
    for night in (False, True):
        rows = []
        if over:
            r, w_over = band_row(over, night)
            rows.append(r)
        r, w_dash = band_row(dash, night)
        rows.append(r)
        blocks.append(rows)
    W = (max(w_dash, w_over, 1280) + 8) if banded else w_dash
    Hh = sum(r.height for rows in blocks for r in rows) + 4 * (sum(len(r) for r in blocks) - 1) + 4
    out = Image.new('RGBA', (W, Hh), (0, 0, 0, 255))
    y = 0
    for bi, rows in enumerate(blocks):
        for r in rows:
            out.alpha_composite(r, (0, y))
            y += r.height + 4
        if bi == 0:
            if banded:      # the band's 1280 span as a 1 px guide in the gap between day and night
                for x in range(0, 1280):
                    out.putpixel((x, y - 2), (90, 100, 110, 255))
            y += 4
    if banded and w_dash > 1280:
        for yy in range(out.height):
            out.putpixel((1280, yy), (224, 85, 74, 255))
    return out, w_dash, w_over


def states_sheet(keys):
    rows = []
    for k in keys:
        cells = [compose(k, s) for s in STATES]
        cw, ch = cells[0].size
        row = Image.new('RGBA', (cw * 4 + 12, ch), (0, 0, 0, 0))
        for i, c in enumerate(cells):
            bg = panel(cw, ch, STATES[i] == 'night')
            bg.alpha_composite(c)
            row.alpha_composite(bg, (i * (cw + 4), 0))
        rows.append(row)
    W = max(r.width for r in rows)
    Hh = sum(r.height for r in rows) + 4 * (len(rows) - 1)
    out = Image.new('RGBA', (W, Hh), (0, 0, 0, 255))
    y = 0
    for r in rows:
        out.alpha_composite(r, (0, y))
        y += r.height + 4
    return out


def grid(imgs, cols, gap=4, bg=(0, 0, 0, 255)):
    cw = max(i.width for i in imgs)
    ch = max(i.height for i in imgs)
    rows = (len(imgs) + cols - 1) // cols
    out = Image.new('RGBA', (cols * cw + (cols - 1) * gap, rows * ch + (rows - 1) * gap), bg)
    for n, im in enumerate(imgs):
        out.alpha_composite(im, ((n % cols) * (cw + gap), (n // cols) * (ch + gap)))
    return out


def sounder_bottoms():
    p = piece('sounder')
    tiles = []
    for kind in ('rock', 'sand', 'mud'):
        for d in (12, 36, 60):
            i = next(x for x in p['parts'] if x['name'] == 'screen')['index'][f'{kind}:{d}']
            D = {'day': [('screen', i, None), ('range_knob', 1, None), ('range_lamp', 0, (91, 35))]}
            img = panel(112, H, False)
            img.alpha_composite(compose('sounder', 'day', D))
            tiles.append(img)
    return grid(tiles, 3)


def beside_existing():
    """Left: existing finished rig renders. Right: the new pieces they sit beside."""
    lefts = [existing('wind', False), existing('compass_ritchie', False), existing('drive', False)]
    rights = [compose('tach', 'day'), compose('compass_white', 'day'), compose('compass', 'day'),
              compose('twin_levers', 'day'),
              compose('fuel', 'day'), compose('autopilot', 'day')]
    tiles = []
    for im in lefts + rights:
        if im is None:
            continue
        bg = panel(im.width, H, False)
        bg.alpha_composite(im.crop((0, 0, im.width, H)))
        tiles.append(bg)
    return grid(tiles, len(tiles))


def main():
    os.makedirs(OUT, exist_ok=True)
    keys = sorted(f[:-5] for f in os.listdir(os.path.join(HERE, 'pieces')) if f.endswith('.json'))
    band_keys = [k for k in keys if piece(k)['size'][1] == H and k not in ('gear',)]
    halves = [band_keys[:len(band_keys) // 2], band_keys[len(band_keys) // 2:]]
    for n, ks in enumerate(halves):
        s = states_sheet(ks)
        s.save(os.path.join(OUT, f'pieces_states_{n + 1}_1x.png'), optimize=True)
        x4(s).save(os.path.join(OUT, f'pieces_states_{n + 1}_4x.png'), optimize=True)
    s = states_sheet(['punt_tiller'])
    s.save(os.path.join(OUT, 'punt_tiller_states_1x.png'), optimize=True)
    x4(s).save(os.path.join(OUT, 'punt_tiller_states_4x.png'), optimize=True)
    widths = {}
    for key, title, dash, over, note in CLASSES:
        sheet, wd, wo = class_sheet(key, dash, over)
        widths[key] = (wd, wo)
        sheet.save(os.path.join(OUT, f'class_{key}_1x.png'), optimize=True)
        if sheet.width > 700:          # 4x in two halves so a sheet stays viewable
            mid = sheet.width // 2
            x4(sheet.crop((0, 0, mid, sheet.height))).save(os.path.join(OUT, f'class_{key}_4x_a.png'), optimize=True)
            x4(sheet.crop((mid, 0, sheet.width, sheet.height))).save(os.path.join(OUT, f'class_{key}_4x_b.png'),
                                                                       optimize=True)
        else:
            x4(sheet).save(os.path.join(OUT, f'class_{key}_4x.png'), optimize=True)
    x4(sounder_bottoms()).save(os.path.join(OUT, 'sounder_bottoms_4x.png'), optimize=True)
    x4(beside_existing()).save(os.path.join(OUT, 'beside_existing_4x.png'), optimize=True)
    with open(os.path.join(OUT, 'classes.json'), 'w', newline='\n') as f:
        json.dump([{'class': k, 'title': t,
                    'dash': [i if isinstance(i, str) else 'cap' for i in d],
                    'overhead_proposal': list(o),
                    'dash_width': widths[k][0], 'dash_pieces': len(d),
                    'fits_band': widths[k][0] <= 1280 and len(d) <= 11,
                    'overhead_width': widths[k][1], 'note': n}
                   for k, t, d, o, n in CLASSES], f, indent=2)
        f.write('\n')
    for k, t, d, o, n in CLASSES:
        print(f'{k:20s} dash {widths[k][0]:5d} ({len(d)} pieces)  overhead {widths[k][1]:4d}')


if __name__ == '__main__':
    main()
