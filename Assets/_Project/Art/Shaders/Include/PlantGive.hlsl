#ifndef HH_PLANT_GIVE_INCLUDED
#define HH_PLANT_GIVE_INCLUDED

// How plants give way to whoever goes through them. PlantGiveRunner publishes who is near and the way they came;
// PlantField writes the three _Give rows per chunk from PlantGiveDef. PlantGiveMath.cs is the C# twin of every
// sum here: change one, change the other in the same commit. All zero (no PlantGiveDef) moves nothing.
#define MOVERS_N 8
#define WAY_N 24
#define SITE_HALF 2.0
#define SITE_DEPTH 0.8
#define SITE_RUNG 0.3
#define HEIGHT_UP 0.76604444
#define GROUND_DEPTH 0.64278761
#define GIVE_LIES 1
#define GIVE_STANDS 2

float4 _PlantMover[MOVERS_N];       // foot xy; z how far back the way reaches (under 0: nobody); w the Y it sorts at
float4 _PlantMoverBody[MOVERS_N];   // nose xy, half width, half length (0 on foot)
float4 _PlantMoverSplit[MOVERS_N];  // half picture, near edge below the foot, highest covered above it, press seconds
float4 _PlantWay[MOVERS_N * WAY_N]; // newest first: place xy, when passed, how hard
float4 _PlantTrod[MOVERS_N * WAY_N];// heading, when last trodden, how far down
float4 _PlantGiveClock;             // now, reach, reach at full swing, parting
float4 _PlantGiveLook;              // x: the ragged upper edge, world units; y: how many are near
float4 _GiveSwing;                  // tip metres, radians a second, 1 / settle seconds, nod
float4 _GivePress;                  // press share, press time share, patch middle up the screen, 1 / wind scale
float4 _GivePart;                   // 0 whole field, 1 behind a mover, 2 before him; y which mover

bool PlantShares(int m, float2 root)
{
    float4 mover = _PlantMover[m];
    float4 body = _PlantMoverSplit[m];
    return mover.z >= 0 && abs(root.x - mover.x) < body.x + SITE_HALF &&
           root.y < mover.w + SITE_RUNG && root.y > mover.y - body.y - SITE_DEPTH;
}

// Whether this plant belongs to the draw at hand: a standing plant somebody shares leaves the whole field, is
// drawn once behind the furthest of those who share it, and its nearer stalks once more before each of them.
bool PlantDrawnHere(float2 root, float stands)
{
    int part = (int)_GivePart.x;
    if (part == 2) return PlantShares((int)_GivePart.y, root);
    if (stands < GIVE_STANDS - 0.5) return part == 0;
    int owner = -1; float back = -1e9;
    int movers = min((int)_PlantGiveLook.y, MOVERS_N);
    [loop] for (int m = 0; m < movers; m++)
        if (PlantShares(m, root) && _PlantMover[m].w > back) { back = _PlantMover[m].w; owner = m; }
    return part == 0 ? owner < 0 : owner == (int)_GivePart.y;
}

void PlantSlab(float at, float step, float half_, out float enter, out float leave)
{
    if (abs(step) < 1e-4)
    {
        enter = abs(at) < half_ ? -1e5 : 1e5; leave = -enter;
        return;
    }
    float p = (-half_ - at) / step, q = (half_ - at) / step;
    enter = min(p, q); leave = max(p, q);
}

// 0 behind him, 1 nearer the viewer, 2 beneath his feet or wheels.
int PlantSide(int m, float2 ground)
{
    float2 d = ground - _PlantMover[m].xy;
    d.y /= GROUND_DEPTH;
    float4 body = _PlantMoverBody[m];
    if (body.w <= 0)
    {
        if (dot(d, d) < body.z * body.z) return 2;
        return d.y < 0 ? 1 : 0;
    }
    float2 right = float2(body.y, -body.x);
    float a0, a1, l0, l1;
    PlantSlab(dot(d, right), right.y, body.z, a0, a1);
    PlantSlab(dot(d, body.xy), body.y, body.w, l0, l1);
    float enter = max(a0, l0), leave = min(a1, l1);
    if (enter <= leave)
    {
        if (enter > 0) return 1;
        return leave >= 0 ? 2 : 0;
    }
    return d.y < 0 ? 1 : 0;
}

// How much higher than "never the face" a plant covers somebody, once he is out of its far side: it grows to its
// whole height just before the plant stops being shared, so nothing jumps when its own order takes over.
float PlantCoverRise(int m, float rootY, float heightM)
{
    float beyond = (_PlantMover[m].y - _PlantMoverSplit[m].y - rootY) / SITE_DEPTH;
    return smoothstep(0.75, 1, beyond) * heightM;
}

// How far this corner of a plant moves, world units. z: its height in the plant, 0 at the foot and 1 at the top.
// heightM: the whole plant's height, metres.
float2 PlantGive(float2 corner, float2 root, float z, float heightM)
{
    if (z <= 0 || (_GiveSwing.x <= 0 && _GivePress.x <= 0)) return float2(0, 0);
    float2 at = float2(corner.x, root.y + _GivePress.z);
    float now = _PlantGiveClock.x, reach = _PlantGiveClock.y, wide = _PlantGiveClock.z;
    float best = -1, force = 0, since = 0, press = 0;
    float2 way = float2(0, 0), aside = float2(0, 0), trodAside = float2(0, 0);
    int movers = min((int)_PlantGiveLook.y, MOVERS_N);
    [loop] for (int m = 0; m < movers; m++)
    {
        float4 mover = _PlantMover[m];
        float halfWidth = _PlantMoverBody[m].z;
        if (mover.z < 0 || distance(at, mover.xy) > mover.z + halfWidth + reach + wide * 1.5) continue;
        float seconds = max(_PlantMoverSplit[m].w * _GivePress.y, 0.05);
        [loop] for (int k = 0; k < WAY_N - 1; k++)
        {
            int i = m * WAY_N + k;
            float4 a = _PlantWay[i], b = _PlantWay[i + 1];
            float2 ab = (b.xy - a.xy) * float2(1, 1 / GROUND_DEPTH);
            float2 ap = (at - a.xy) * float2(1, 1 / GROUND_DEPTH);
            float t = saturate(dot(ap, ab) / max(dot(ab, ab), 1e-6));
            float2 off = ap - ab * t;
            float dist = length(off);
            float hard = lerp(a.w, b.w, t);
            float near = 1 - smoothstep(0, 1, saturate((dist - halfWidth) / max(reach + wide * hard, 1e-3)));
            float age = max(0, now - lerp(a.z, b.z, t));
            float2 side = off / max(dist, halfWidth + 0.3);
            // The moment it came closest counts, and a fresh passing over an old one.
            float score = near * min(1, hard * 4) - 0.15 * age;
            if (hard > 0.01 && near > 0 && score > best)
            {
                best = score; force = near * hard; since = age; aside = side;
                sincos(_PlantTrod[i].x, way.y, way.x);
            }
            float trod = 1 - smoothstep(0, 1, saturate((dist - halfWidth) / 0.3));
            float gone = max(0, now - lerp(_PlantTrod[i].y, _PlantTrod[i + 1].y, t)) / seconds;
            trod *= _PlantTrod[i].z * (1 - smoothstep(0, 1, saturate((gone - 0.25) / 0.75)));
            if (trod > press) { press = trod; trodAside = side; }
        }
    }
    float swing = _GiveSwing.x * min(force, 1.3) * exp(-since * _GiveSwing.z) * cos(_GiveSwing.y * since);
    float2 give = (way * 0.8 + aside * _PlantGiveClock.w) * swing;
    give.y = give.y * GROUND_DEPTH - _GiveSwing.w * abs(swing);
    give *= z * z;
    press *= _GivePress.x;
    give += trodAside * float2(1, GROUND_DEPTH) * (press * 0.3 * z * z * min(heightM, 1));
    give.y -= press * z * heightM * HEIGHT_UP;
    return give;
}

#endif
