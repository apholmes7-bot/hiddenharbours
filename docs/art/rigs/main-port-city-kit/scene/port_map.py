"""The joined waterfront as a map: read from plan-port.cjs and drawn at K map pixels to the metre. Used by the region chart (../chart.py)
and by the waterfront plan (harbour_chart.py), so both show what the pictures show. All numbers are metres on the waterfront's own ground."""
import json, math, re, subprocess
from pathlib import Path
from PIL import Image, ImageDraw
here = Path(__file__).parent
ink, cream, paper, sea, shelf, slate, channel = '#19262b', '#dedfd4', '#cfc3a2', '#516566', '#687d79', '#394f5a', '#293e48'
mid = '#4e656e'; grass, trees, field, stone, roof, brick, street, wood, gold = '#849071', '#4f5a47', '#9fab89', '#a09776', '#61686c', '#a05741', '#bfbfb2', '#8f7f6b', '#dcb94f'
LEN = dict(liner=(140, 19.6), tanker=(110, 17), yacht245=(74.7, 12.8), packet=(60, 10), yacht165=(50.3, 9.4), exp120=(36.75, 8), trawler=(38, 9), schooner=(38, 7), my84=(25.5, 6.2), sloop88=(27, 6.5), skybridge=(27.4, 7), carrier=(20, 6), convertible=(16.2, 5), tug=(22, 7), barge=(24, 8), landing=(18, 6), dragger=(25, 7), seiner=(24, 7), scalloper=(20, 6), cruiser=(10.2, 3.4), sloop=(9.4, 3), lobster=(12, 4), cape=(13, 4.2), lifeboat=(14.6, 4.6), skiff=(5.8, 2.2), dory=(4.5, 1.6), tender=(5.8, 2.2), punt=(4, 1.5), dinghy=(4, 1.6))
ANG = dict(e=0, se=45, s=90, sw=135, w=180, nw=225, n=270, ne=315)
FLOAT = dict(float_bar=(24, 12), float_lido=(26, 15), float_stage=(15, 11), float_fuel=(18, 5), float_chips=(10, 7), float_oysters=(10, 7), float_coffee=(10, 7), float_ices=(10, 7))
SHED = dict(terminal=(60, 15), portcontrol=(12, 9), shed=(26, 13), bonded=(26, 13), customs=(26, 13), coldstore=(34, 16), bunkers=(33, 15), lumber=(24, 26), school=(22, 13), industrialShed=(20, 14), railShed=(24, 12), gymHall=(16, 12), vehicleDealer=(16, 13), serviceStore=(18, 12), farTanks=(18, 12), cmbHall=(20, 11), cmbStore=(16, 11), cmbBarn2=(14, 12), fishhall=(45, 13), icehouse=(9.2, 9), yachtclub=(26, 12), marinaoffice=(13.6, 7), boatshed=(23, 16), hotel=(24, 14), exchange=(20, 12), chapel=(14, 22), canneryLofts=(31, 18))
SHOP = dict(latch=(10, 10), kettle=(9, 9), bolt=(8, 9), milliner=(7, 9))
QUAY, STEP, LOW = 66.4, 519, 80.4                                                  # the quay edge, where it steps out, and the deep quay's edge
TURN = (484, 246.2, 110)                                                          # the turning circle: 220 m across
MID = [(44, 60), (136, 60), (136, 130), (30, 130)]                                 # water left at the lowest tide: 2.5 m, 5.5 m, 8 m
SLATE = [(136, 60), (411, 60), (411, 65), (545, 65), (545, 144), (394, 184), (220, 206), (38, 206), (38, 130), (136, 130)]
CHANNEL = [[(519, 78), (754, 78), (754, 108), (624, 184), (564, 214), (484, 154)], [(40, 237), (364, 237), (394, 270), (40, 270)]]


def plan(name='port'): return json.loads(subprocess.check_output(['node', str(here / 'plan.cjs'), name]))


# the lean shed, sheds, garages, rails, wagons and farm gear that stand by a building and are not one
GEAR = re.compile(r'leanShed|race|rail(Track)|buffer|boxcar|lumber(Shed|Rack)|yard|service(Canopy|Pylon)|cmbGarage|farm(Gate|Mailbox|Stand)|hayBales|shedSmall|stoneWall|oilHouse')
def is_building(c): return c in ('library', 'lumber', 'school', 'clinic', 'terrace', 'walkup') or c.startswith('bw_') or c in SHED or c in SHOP or bool(re.match(r'[a-z]+[A-Z]', c)) and not GEAR.match(c)


def land(P):
    """The waterfront's edge from the deep quay's east end, west along the quays, round Battery Wood and out round the mole."""
    s = [tuple(p) for p in P['shore']['poly'][2:]]; m = P['lands'][2]; i = max(k for k, p in enumerate(s) if p[1] <= m[1] + 1.2)
    return [(P['w'], LOW), (STEP, LOW), (STEP, QUAY)] + s[:i + 1] + [(m[2], m[1]), (m[2], m[3])] + [p for p in s[i + 1:] if p[1] >= m[3] - .3]


class Map:
    def __init__(self, d, ox, oy, K): self.d, self.ox, self.oy, self.K = d, ox, oy, K
    def at(self, x, y): return ((x + self.ox) * self.K, (y + self.oy) * self.K)
    def poly(self, p, c, w=None, wc=None):
        q = [self.at(*a) for a in p]; self.d.polygon(q, fill=c)
        if w: self.d.line(q + [q[0]], fill=wc, width=w, joint='curve')
    def rect(self, x0, y0, x1, y1, c, **k): self.d.rectangle([self.at(x0, y0), self.at(x1, y1)], fill=c, **k)
    def line(self, p, c, w): self.d.line([self.at(*a) for a in p], fill=c, width=max(1, round(w * self.K)), joint='curve')
    def dashed(self, p, step=20, c=cream, w=2):
        for (x, y), (u, v) in zip(p, p[1:]):
            n = math.hypot(u - x, v - y)
            for i in range(0, int(n), step): a, b = i / n, min(1, (i + step / 2) / n); self.d.line([self.at(x + (u - x) * a, y + (v - y) * a), self.at(x + (u - x) * b, y + (v - y) * b)], fill=c, width=w)
    def hull(self, x, y, L, B, a, col):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); q = []
        for u, v in ((.5, 0), (.4, .28), (.22, .46), (-.1, .5), (-.42, .44), (-.5, .3), (-.5, -.3), (-.42, -.44), (-.1, -.5), (.22, -.46), (.4, -.28)): lx, ly = u * L, v * B; q.append((x + lx * ca - ly * sa, y + (lx * sa + ly * ca) * .643))
        self.poly(q, col, 1 if self.K > 1 or L > 20 else None, ink)
    def water(self):
        self.poly(MID, mid); self.poly(SLATE, slate)
        for c in CHANNEL: self.poly(c, channel)
        x, y, r = TURN; self.d.ellipse([self.at(x - r, y - r), self.at(x + r, y + r)], fill=channel)
    def streets(self, P):
        for r in P['routes']:
            if r['cls'] == 'lane' and (r.get('w') or 0) > 6 or r['id'].endswith(('crane_way', 'boat_yard', 'mole_apron')): self.line(r['pts'], stone, r['w'])
        for r in P['routes']:
            if r['id'].endswith(('promenade', 'landing', 'yacht_walk')) and r['cls'] == 'walk': self.line(r['pts'], stone, 7 if r['id'].endswith('promenade') else 3)
        for r in P['routes']:
            if r['id'].endswith(('square_axis', 'square_way', 'square_stand', 'fountain_court', 'forecourt_hotel', 'forecourt_exchange', 'forecourt_chapel')): self.line(r['pts'], paper, min(r['w'], 4))
        for r in P['routes']:
            if r['cls'] == 'town': self.line(r['pts'], street, 7)
            elif r['cls'] == 'lane' and (r.get('w') or 0) <= 6: self.line(r['pts'], street, r['w'])
            elif r['cls'] == 'boardwalk': self.line(r['pts'], paper, 2.4)
    def town(self, P):
        n = 0
        for i in sorted(P['items'], key=lambda i: i['y']):
            c, x, y = i['c'], i.get('x', 0), i['y']
            if is_building(c): n += 1; w, dp = SHED.get(c) or SHOP.get(c) or (9, 9); self.rect(x - w / 2, y - dp * .8, x + w / 2, y, roof if c in SHED else '#8a6256', outline=ink if self.K > 1 else None)
            elif c.startswith('box'): w = {'boxes_a': 19, 'boxes_b': 25, 'boxes_c': 12.5, 'boxes_d': 24.7}.get(c, 6); self.rect(x - w / 2, y - 2.6, x + w / 2, y, '#b0713f', outline=ink if self.K > 1 else None)
            elif c.startswith('y_') and '_st_' not in c and self.K > 1 or c.startswith('y_') and i['y'] > 0 and x < 66: r = 1.7; self.d.ellipse([self.at(x - r, y - r), self.at(x + r, y + r)], fill=trees)
        for i in P['items']:
            if i['c'].startswith(('tallcrane', 'crane')): self.rect(i['x'] - 6, i['y'] - 6, i['x'] + 6, i['y'] + 3, None, outline=gold, width=3 if self.K > 1 else 1)
        return n
    def afloat(self, P, moving=True):
        pos = {}
        for i in P['water']:
            n, on = i['c'], i.get('on')
            if on: a = pos[on]; x, y = a[0] + i['dx'] / 32, a[1] + i['dy'] / 32
            else: x, y = i['x'], i['y'] + (0 if 203 > i['y'] > 140 else 1.75)
            pos[i.get('id') or n] = (x, y)
            if n.startswith('pon_'):
                _, o, L, w = n.split('_'); L, w = float(L), int(''.join(q for q in w if q.isdigit())) / 10
                self.rect(*((x - L / 2, y - w * .32, x + L / 2, y + w * .32) if o == 'ew' else (x - w / 2, y, x + w / 2, y + L * .643)), wood)
            elif n.startswith('marina_float'): self.rect(x - 12, y + 4, x + 12, y + 6, wood); [self.rect(x + s - .6, y + 6, x + s + .6, y + 11, wood) for s in (-11.4, -5.7, 0, 5.7, 11.4)]
            elif n.startswith('jetty'): w = 6 if 'steel' in n else 4; self.rect(x - w / 2, y - 1.75, x + w / 2, y + 10, stone)
            elif n.startswith('brow'): self.rect(x - .8, y, x + .8, y + 6, paper)
            elif n in FLOAT: w, dp = FLOAT[n]; self.rect(x - w / 2, y - dp * .32, x + w / 2, y + dp * .32, brick if n != 'float_lido' else '#7fb3b3', outline=ink if self.K > 1 else None)
            elif n.startswith(('n_port', 'n_stbd')): q = self.at(x, y); r = 2 + self.K; self.d.ellipse((q[0] - r, q[1] - r, q[0] + r, q[1] + r), fill='#4b8963' if 'port' in n else '#b96b51', outline=cream)
            else:
                q = n.split('_'); b = q[0].rstrip('bc') if q[0] not in LEN else q[0]
                if b in LEN and (moving or not i.get('wake')) and (self.K > 1 or LEN[b][0] > 5): self.hull(x, y, *LEN[b], ANG.get(q[-1] if q[-1] in ANG else q[1], 0), cream if not i.get('wake') else paper)
    def circle(self): x, y, r = TURN; self.d.ellipse([self.at(x - r, y - r), self.at(x + r, y + r)], outline=cream, width=1)


if __name__ == '__main__':
    P = plan(); c = [i['c'] for i in P['items'] if is_building(i['c'])]; print(len(c), 'buildings,', len(set(c)), 'designs')
