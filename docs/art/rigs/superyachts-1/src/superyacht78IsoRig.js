/* SUPERYACHT, 78 M: the soft one. A dark hull whose edge sweeps down to a low stern; three smooth pale shells of deck, each stepping back
   from the one below; teak everywhere; a tall mast raked aft; four terraces that fold out of her sides; the bar under the pool looks into it.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=78, UL=71, BEAM=13.0, DWL=3.80, ZT=10.7, PX=32, W=2720, H=1960, cx=1360, cy=1130;
  const Z_PLAT=4.30, Z_MAIN=6.80, Z_UP=9.70, Z_BR=12.60, Z_SUN=15.40, Z_TOP=17.95;
  // u, half breadth of the flat bottom, at the water, at the knuckle, at ZT, keel
  const TAB=[[0,3.0,5.35,5.55,5.35,2.4],[0.03,3.9,5.85,6.05,5.9,2.1],[0.10,4.6,6.15,6.35,6.22,1.5],[0.25,4.9,6.32,6.50,6.42,0.6],[0.45,5.0,6.36,6.50,6.48,0],[0.60,4.6,6.15,6.44,6.50,0],[0.72,3.5,5.35,5.98,6.40,0],[0.84,1.9,3.65,4.75,5.70,0],[0.93,0.7,1.85,3.05,4.35,0.1],[0.972,0.3,0.95,1.7,2.75,0.25],[1,0.05,0.10,0.14,0.26,0.5]];
  const KNUCK=[[0,5.2],[0.3,5.5],[0.6,6.2],[1,7.6]];
  const HULL={ stem:(z)=>7*Math.pow(clamp01((z-0.6)/(ZT+0.3-0.6)),0.85), stemFrom:0.60, b:0.35, up:0.30, p1:1.25, rows:[] };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-39,4.52],[-36.8,4.70],[-33.4,6.0],[-30.4,7.3],[-27,7.82],[-15,7.84],[-9.5,8.25],[-3.5,9.75],[2,10.5],[8,10.68],[24,10.72],[39,11.1]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'], IRONS=['#0e1114','#171b21','#232a32','#333c46','#4a555f'];
  const STONE=['#5d5b55','#79766e','#97938a','#b3aea3','#cbc6ba','#dfdacf','#f0ece2'], SAND=['#695b45','#887758','#a8946f','#c2ae88','#d6c5a3','#e6d9bd','#f3ead5'];
  const WEARS={
    'midnight-pearl':{ name:'Midnight and Pearl', hull:'#22365c', boot:'#7c2f28', line:PEARL, shell:PEARL, accent:'#c9b07a', crown:PEARL, teak:TEAKS, cush:'#d9d2c2', cush2:'#3f6480', padg:'#4a5a66', note:'a midnight hull, pearl decks, blue cushions' },
    'spruce-cream':{ name:'Spruce and Cream', hull:'#1f4a40', boot:'#5a3428', line:SAND, shell:SAND, accent:'#b88f45', crown:SAND, teak:TEAKS, cush:'#e4dcc8', cush2:'#8a5a34', padg:'#55605a', note:'a spruce hull, cream decks, leather-brown cushions' },
    'oxblood-ivory':{ name:'Oxblood and Ivory', hull:'#5e2430', boot:'#23303f', line:PEARL, shell:STONE, accent:'#c9b07a', crown:STONE, teak:TEAKS, cush:'#dcd5c6', cush2:'#7c3b42', padg:'#565a60', note:'an oxblood hull, ivory decks, wine cushions' },
    'fog-copper':{ name:'Fog and Copper', hull:'#93a5a9', boot:'#33424a', line:'#a9603a', shell:PEARL, accent:'#a9603a', crown:PEARL, teak:TEAKS, cush:'#cfd3cf', cush2:'#a9603a', padg:'#46545c', note:'a fog-grey hull with a copper line, pearl decks, copper cushions' },
    'white-seaglass':{ name:'White and Sea Glass', hull:'#dfe5e0', boot:'#2f7f80', line:'#5fa8a2', shell:PEARL, accent:'#5fa8a2', crown:PEARL, teak:TEAKS, cush:'#e2ddd0', cush2:'#5fa8a2', padg:'#4a6268', note:'white all over, with a sea-glass line and cushions' },
  };
  const EXTRA_MATS={};
  const ROCK_={ frames:12, rollA:1.1, pitchA:0.35, heaveA:1.2, period:8.5 };
  //@@YARD
  const _sheer=curve(sheerTab), floorAt=(y)=>y<-32.2?Z_PLAT:y<-4?Z_MAIN:Z_UP, S2=[-1,1];

  // ==== the hull: what opens in her sides first, then the shell ====
  shellDoor({ id:'tenderDoor', s:-1, y0:-20.6, y1:-10.8, z0:4.12, z1:6.52, hinge:'up', note:'the tender door, port side: hinged along its top' });
  for(const s of S2){ const q=s>0?'S':'P'; shellDoor({ id:'terraceAft'+q, s, y0:-29.8, y1:-25.0, z0:4.18, z1:6.45, hinge:'down', inner:'teak', group:'terraces', note:'a terrace off the beach club' }); const y0=s>0?-8.0:-6.2; shellDoor({ id:'terraceMid'+q, s, y0, y1:y0+4.6, z0:4.18, z1:6.45, hinge:'down', inner:'teak', group:'terraces', note:s>0?'a terrace off the gym':'a terrace off the sea room' }); railGate({ id:'gate'+q, s, y0:-13.6, y1:-12.4, z:Z_MAIN }); }
  buildHull({ sternTop:Z_PLAT, floor:floorAt, cap:'teak', capB:0.9, inMat:'shell', lines:[[(y)=>SHEER(y)-0.42,-31,35,1.6],[5.62,-22,33,-0.9]], butts:[] });
  at('hull','trim'); for(const s of S2){ add(alcove(s,-29.8,-25.0,4.18,6.45,1.1,{ back:'win' })); const y0=s>0?-8.0:-6.2; add(alcove(s,y0,y0+4.6,4.18,6.45,0.9,{ back:'win' })); }
  // the garage: a slot in the floor for the launch's keel, two chocks, two beams overhead that run out over the water
  add(alcove(-1,-20.6,-10.8,4.12,6.46,4.6,{ floor:'padg', back:'shell' })); { const x0=-5.6, x1=-1.9; add(box(x0,x1,-20.3,-11.1,4.12,4.16,'iron',{ bt:0.6 })); for(const y of [-18.2,-13.2]){ add(box(-4.85,-2.62,y-0.18,y+0.18,4.14,4.31,'cush',{ bt:0.4, bs:-0.6 })); add(box(-2.42,-2.28,y-0.14,y+0.14,4.14,5.10,'cush',{ bt:0.4, bs:-0.4 })); } }
  part({ id:'garageBeams', state:'tenderDoor', lv:'hull', ro:'part', pivot:[-3.7,-15.7,6.44], axis:[1,0,0], note:'the beams the launch hangs from run out as her door opens', build:(t)=>{ const f=[]; for(const y of [-18.0,-13.2]){ const out=lerp(-5.9,-9.3,clamp01((t-0.35)/0.65)); f.push(...box(out,-1.8,y-0.09,y+0.09,6.38,6.50,'steel',{ bot:1, bt:0.6 })); } return f; } });
  at('hull','trim'); for(const s of S2){ for(let i=0;i<10;i++){ const y=0.6+i*2.75; add(port(s,y,y+1.6,4.85,5.45,'win',0)); } for(const [a,b] of [[-2.2,7.0],[7.8,15.4],[16.2,21.6]]) add(port(s,a,b,7.55,8.95,'win',0,{ k:0.32 })); add(port(s,-23.8,-22.0,4.85,5.45,'win',0)); fairlead(s,-24.0); fairlead(s,-8.6); fairlead(s,30.5); fairlead(s,34.6); anchor(s,31.2,8.55); for(const y of [-10.0,-2.0,6.0,14.0,22.0]) add(onSkin(s,y-0.02,y+0.02,Z_LINE+0.05,5.55,0.01,'hull',HB-0.9,0.02)); }
  namePlate(-39.0,Z_PLAT-0.42,3.6,0.30,'hull','hull');

  // ==== the platform and the stern: stairs either side, glass between ====
  const H_PLAT=planOf((y)=>half(y,Z_PLAT)-(y<-37.6?0.02:0.26),-38.98,-32.2,14); deck('platform',{ lv:'hull', key:'platform', z:Z_PLAT, H:H_PLAT, inset:0.05, insetFwd:0, note:'the swim platform, half a metre over the water' }); at('hull','floor'); add(plate(H_PLAT,Z_PLAT));
  const hm=(y)=>half(y,Z_MAIN)-0.26; at('hull','wall'); add(pY([],-1,-32.2,-hm(-32.2),hm(-32.2),Z_PLAT,Z_MAIN,'hull',0.35)); add(glassWall(-32.22,2.9,Z_PLAT+0.04,Z_MAIN-0.2,0.06,2.10,'hull',0.4,'win',1.45));
  for(const s of S2) stair({ id:'stern_'+(s<0?'port':'star'), ax:'y', v0:s*3.55, v1:s*5.15, a:-35.9, b:-32.3, za:Z_PLAT, zb:Z_MAIN, lv:'hull', solid:1, rail:s<0?3:3, cutLo:'platform', cutHi:'deck', note:'the stern stairs, either side' });
  door({ id:'beach_door', name:'Beach club doors', lv:'hull', face:'aft', at:-32.24, a:-1.3, b:1.3, z0:Z_PLAT, leaves:2, cut:'below', room:'below' });
  for(const s of S2) ob('platform',s*5.15,s*7,-36.3,-32.1);
  put('platform','deckshower',2.6,3.2,-33.6,-32.9,'s'); put('platform','towels',-3.35,-2.15,-32.9,-32.5,'s');
  at('hull','fit'); for(const x of [-0.42,0.42]){ add(tube([x,-38.75,Z_PLAT],[x,-38.75,Z_PLAT+0.95],0.03,'steel',0.8)); add(tube([x,-38.75,Z_PLAT+0.95],[x,-39.08,Z_PLAT+0.75],0.03,'steel',0.8)); add(tube([x,-39.08,Z_PLAT+0.75],[x,-39.08,DWL-1.3],0.03,'steel',0.4)); } for(let k=0;k<6;k++) add(box(-0.42,0.42,-39.14,-39.0,DWL-1.2+k*0.3,DWL-1.15+k*0.3,'teak',{ bot:1, bt:0.4 }));

  // ==== main deck ====
  const H_MAIN=planOf(hm,-32.2,-4.0,16), PL={ x0:-2.0, x1:2.0, y0:-28.4, y1:-22.4 }; const D1=deck('main',{ lv:'main_deck', key:'deck', z:Z_MAIN, H:H_MAIN, inset:0.02, note:'the pool deck and the side decks' });
  // ==== the upper deck: the first shell, then the long clean foredeck ====
  const PROF=[[-0.6,-0.34,0],[-0.10,-0.34,0],[0.10,-0.16,0],[0.17,0.08,0.10],[0.12,0.10,0.55],[-0.02,0.06,0.90],[-0.16,0.06,1],[-0.34,0.04,0.98],[-0.38,0.0,0.3],[-0.38,0,0]];
  const SHM=[['shell',-0.6],['shell',-0.5],['shell',-0.2],['shell',0],['shell',0.1],['shell',0.3],['shell',0.7],['shell',-0.4],['shell',-0.6]];
  const H_UP=(()=>{ const a=plan({ y0:-22.4, y1:10, w:6.2, ra:5.5, rf:1, A:flatArc(0.42,8,2.3), B:[[0,0],[1,1]] }).filter(p=>p[1]<0); const n=22; for(let i=0;i<=n;i++){ const y=lerp(0,38.0,i/n); a.push([Math.max(0,half(y,Z_UP)-0.28),y]); } a.push([0,38.1]); return a; })();
  const H_BR=plan({ y0:-18.0, y1:15.2, w:5.75, ra:5.0, rf:6.5, A:flatArc(0.40,8,2.3), B:arc(9,2.1), mid:[[-6,5.75],[0,5.75],[5,5.75]] });
  const H_SUN=plan({ y0:-14.4, y1:11.6, w:4.95, ra:4.6, rf:6.0, A:flatArc(0.40,8,2.3), B:arc(9,2.1), mid:[[-4,4.95],[0,4.95],[4,4.95]] });
  const upH=(y)=>lerp(0.12,0.98,sm(-21,-13.5,y))*(1-0.4*sm(1,6,y)), brH=(y)=>lerp(0.12,0.95,sm(-16.6,-9.8,y))*lerp(1,0.10,sm(3,9.5,y)), suH=(y)=>lerp(0.12,0.92,sm(-13,-6.5,y))*lerp(1,0.12,sm(4.5,9,y));
  const D2=deck('upper',{ lv:'upper', key:'upper', z:Z_UP, H:H_UP, inset:0.40, note:'the upper terrace, the side decks and the foredeck' }), D3=deck('bridge',{ lv:'bridge', key:'bridge', z:Z_BR, H:H_BR, inset:0.40, insetFwd:6.6, note:'the bridge deck terrace and wings' }), D4=deck('sun',{ lv:'sun', key:'sun', z:Z_SUN, H:H_SUN, inset:0.40, insetFwd:5.4, note:'the sun deck' });

  // ---- stairs out of doors: port, starboard, port; each comes up through the floor above ----
  const stA=stair({ id:'out_main_upper', v0:-5.35, v1:-4.35, a:-15.2, b:-18.7, za:Z_MAIN, zb:Z_UP, lv:'main_deck', cutLo:'deck', cutHi:'upper', note:'the port stair to the upper terrace' });
  const stB=stair({ id:'out_upper_bridge', v0:3.45, v1:4.40, a:-11.9, b:-15.3, za:Z_UP, zb:Z_BR, lv:'upper', cutLo:'upper', cutHi:'bridge', note:'the starboard stair to the bridge deck' });
  const stC=stair({ id:'out_bridge_sun', v0:-3.30, v1:-2.35, a:-10.4, b:-13.5, za:Z_BR, zb:Z_SUN, lv:'bridge', cutLo:'bridge', cutHi:'sun', note:'the port stair to the sun deck' });
  // ---- and indoors: one lobby over another, port and starboard flights by turns; the crew's own stair forward ----
  const inner=(id,dk,up,za,zb,cutLo,cutHi,o)=>{ const f=flight(id,Object.assign({ ax:'x', za, zb, draw:[dk,up], cutLo, cutHi, note:'the inside stair', up, plan:1 },o)); return f; }, PF={ v0:-3.85, v1:-2.95, a:1.75, b:-1.55, open:'w' }, SF={ v0:0.95, v1:1.85, a:-1.75, b:1.55, open:'e' };
  const IN=[inner('in_below_main','below','house',Z_PLAT,Z_MAIN,'below','deck',PF),inner('in_main_upper','house','upper',Z_MAIN,Z_UP,'deck','upper',SF),inner('in_upper_bridge','upper','bridge',Z_UP,Z_BR,'upper','bridge',PF),inner('in_bridge_sun','bridge','sun',Z_BR,Z_SUN,'bridge','sun',Object.assign({},SF,{ b:0.95 })),inner('in_crew','below','house',Z_PLAT,Z_MAIN,'below','deck',{ ax:'y', v0:1.75, v1:2.65, a:13.6, b:10.2, open:'s', note:'the crew’s stair to the galley' })];
  D2.holes.push(stairWell(IN[1])); D3.holes.push(stairWell(IN[2])); D4.holes.push(stairWell(IN[3]));
  D2.holes.push(stairWell(stA)); D3.holes.push(stairWell(stB)); D4.holes.push(stairWell(stC)); D1.holes.push([PL.x0,PL.x1,PL.y0,PL.y1]);
  at('main_deck','floor'); add(plate(H_MAIN,Z_MAIN,{ holes:D1.holes }));
  at('upper','floor'); add(plate(H_UP,Z_UP,{ holes:D2.holes, mat:(y)=>y>35.0?['shell',0.4]:['teak',0], ys:[35.0] })); at('upper','roof'); add(moulding(H_UP,Z_UP,PROF,SHM,upH,{ skip:(hi)=>H_UP[hi][1]>6 }));
  at('bridge','floor'); add(plate(H_BR,Z_BR,{ holes:D3.holes, mat:(y)=>y>8.6?['shell',0.7]:['teak',0], ys:[8.6] })); at('bridge','roof'); add(moulding(H_BR,Z_BR,PROF,SHM,brH));
  at('sun','floor'); add(plate(H_SUN,Z_SUN,{ holes:D4.holes, mat:(y)=>y>6.2?['shell',0.7]:['teak',0], ys:[6.2] })); at('sun','roof'); add(moulding(H_SUN,Z_SUN,PROF,SHM,suH));
  // rails where a shell dips to let the view out aft, round the wells, and across the pool deck's after end
  for(const [H_,z,h,y,lv] of [[H_UP,Z_UP,upH,-15.0,'upper'],[H_BR,Z_BR,brH,-11.6,'bridge'],[H_SUN,Z_SUN,suH,-8.4,'sun']]){ at(lv,'trim'); add(rail(aftLine(offs(H_,-0.24),y,(q)=>z+h(q)*0.98),{ topZ:z+1.08, step:1.5, wires:2 })); }
  at('main_deck','trim'); add(rail([[-3.45,-32.06,Z_MAIN],[3.45,-32.06,Z_MAIN]],{ h:1.05 })); at('upper','fit'); add(wellRail(stairWell(stA),Z_UP,'s')); at('bridge','fit'); add(wellRail(stairWell(stB),Z_BR,'s')); at('sun','fit'); add(wellRail(stairWell(stC),Z_SUN,'s'));

  // ==== the houses: glass all round, raked in front ====
  const HF=flatArc(0.62,5,2.6), taper=(H_,back,inn,y0)=>H_.map(([x,y])=>{ const t=sm(y0,H_[H_.length-1][1],y); return [Math.max(0,x-inn*t*(x>0?1:0)),y-back*t]; });
  const HM=plan({ y0:-14.2, y1:-3.0, w:4.95, ra:2.2, rf:0.5, A:HF, B:[[0,0],[1,0],[1,1]], mid:[[-8,4.95],[-5,4.95]] }); storey({ id:'main', dk:'main', lv:'house', H:HM, z0:Z_MAIN, z1:Z_UP-0.34, sill:0.12, head:2.25 });
  const HU=plan({ y0:-10.8, y1:15.4, w:4.7, ra:2.2, rf:6.5, A:HF, B:arc(9,2.2), mid:[[-4,4.7],[2,4.7],[6,4.7]] }); storey({ id:'upper', dk:'upper', lv:'upper', H:HU, T:taper(HU,1.3,0.25,6), z0:Z_UP, z1:Z_BR-0.34, sill:0.14, head:2.25 });
  const HW=plan({ y0:-9.4, y1:12.3, w:4.15, ra:2.0, rf:4.6, A:HF, B:arc(9,2.2), mid:[[-2,4.15],[3,4.15]] }); storey({ id:'bridge', dk:'bridge', lv:'bridge', H:HW, T:taper(HW,1.5,0.3,6), z0:Z_BR, z1:Z_SUN-0.34, sill:0.14, head:2.15, glass:(y)=>'win' });
  const HS=plan({ y0:-4.4, y1:3.2, w:2.9, ra:1.4, rf:2.2, A:HF, B:arc(6,2.4), mid:[[-1,2.9]] }); storey({ id:'sun', dk:'sun', lv:'sun', H:HS, z0:Z_SUN, z1:Z_TOP-0.2, sill:0.12, head:2.05 });
  // the cross walls where the side decks end and she widens
  at('house','wall'); for(const s of S2) add(fc([],[[s*4.9,-4.0,Z_MAIN],[s*(half(-4,Z_MAIN)-0.2),-4.0,Z_MAIN],[s*(half(-4,Z_UP-0.3)-0.2),-4.0,Z_UP-0.34],[s*4.9,-4.0,Z_UP-0.34]],'shell',-0.3,0,[0,-1,0]));
  // doors
  door({ id:'saloon_doors', name:'Saloon doors', lv:'house', face:'aft', at:-14.24, a:-1.35, b:1.35, z0:Z_MAIN, leaves:2, cut:'deck', room:'house' });
  door({ id:'sky_doors', name:'Sky lounge doors', lv:'upper', face:'aft', at:-10.84, a:-1.35, b:1.35, z0:Z_UP, leaves:2, cut:'upper', room:'upper' });
  door({ id:'cinema_doors', name:'Bridge saloon doors', lv:'bridge', face:'aft', at:-9.44, a:-1.2, b:1.2, z0:Z_BR, leaves:2, cut:'bridge', room:'bridge' });
  door({ id:'sun_door', name:'Stair head door', lv:'sun', face:'aft', at:-4.44, a:0.55, b:1.55, z0:Z_SUN, leaves:1, to:'lo', cut:'sun', room:'sun' });
  for(const s of S2){ const f=s>0?'star':'port', n=s>0?'starboard':'port'; door({ id:'side_'+f, name:'Side door, '+n, lv:'house', face:'aft', at:-4.02, a:s>0?5.05:-5.95, b:s>0?5.95:-5.05, z0:Z_MAIN, to:'lo', cut:'deck', room:'house' }); door({ id:'upper_'+f, name:'Upper lobby door, '+n, lv:'upper', face:f, at:s*4.72, a:-1.6, b:-0.6, z0:Z_UP, cut:'upper', room:'upper' }); door({ id:'wing_'+f, name:'Wing door, '+n, lv:'bridge', face:f, at:s*4.14, a:6.0, b:6.95, z0:Z_BR, to:'lo', cut:'bridge', room:'bridge' }); }

  // ==== the hardtop, its fins, and the mast raked aft, her crown ====
  const H_HT=plan({ y0:-8.4, y1:6.4, w:3.75, ra:3.4, rf:3.4, A:flatArc(0.35,7,2.3), B:arc(8,2.2), mid:[[-3,3.75],[0,3.75]] }); at('top','roof'); add(loft([[-1.6,-0.22],[-0.5,-0.22],[0,-0.16],[0.12,0.0],[0,0.16]].map(([d,u])=>ringOf(offs(H_HT,d),Z_TOP+u)),[['shell',-0.8],['shell',-0.7],['shell',-0.2],['shell',0.4]])); add(lid(H_HT,Z_TOP+0.16,'shell',0.6,{ rise:0.34, n:3, to:0.62 }));
  at('top','trim'); for(const s of S2) for(const [y,l] of [[-7.0,-0.9],[4.6,0.7]]) add(beam([s*3.35,y+l,Z_SUN+0.02],[s*3.05,y,Z_TOP-0.2],0.10,0.62,'shell',-0.1,{ caps:0, h2:0.46 })); ob('sun',-5,-3.3,-14.0,-10.6); for(const s of S2) for(const [y,l] of [[-7.0,-0.9],[4.6,0.7]]) ob('sun',s>0?2.95:-3.7,s>0?3.7:-2.95,Math.min(y,y+l)-0.35,Math.max(y,y+l)+0.35);
  const fin=(z,y0,y1,w)=>[z,plan({ y0,y1,w,ra:(y1-y0)*0.55,rf:(y1-y0)*0.35,A:arc(4,1.8),B:arc(4,2.2) })];
  at('top','rig'); add(stack([fin(Z_TOP+0.30,-4.6,3.6,1.55),fin(Z_TOP+0.9,-4.6,2.5,1.02),fin(Z_TOP+2.0,-4.9,0.9,0.66),fin(Z_TOP+4.0,-5.7,-1.7,0.46),fin(Z_TOP+6.0,-6.7,-3.9,0.32),fin(Z_TOP+7.2,-7.4,-5.4,0.22)],[['crown',0],['crown',0.1],['crown',0.1],['crown',0.1],['crown',0.1]]));
  for(const [z,y,w,c] of [[3.3,-1.9,2.5,0.8],[5.3,-3.6,1.8,0.62]]) add(stack([[Z_TOP+z,plan({ y0:y-c/2, y1:y+c/2, w, ra:c*0.5, rf:c*0.5, A:[[0,0],[0.6,0.1],[1,1]], B:[[0,0],[0.6,0.2],[1,1]] })],[Z_TOP+z+0.13,plan({ y0:y-c/2, y1:y+c/2, w, ra:c*0.5, rf:c*0.5, A:[[0,0],[0.6,0.1],[1,1]], B:[[0,0],[0.6,0.2],[1,1]] })]],[['crown',-0.2]],{ tb:0.7 }));
  for(const s of S2){ add(ball([s*1.75,-1.9,Z_TOP+3.43],0.46,0.86,'shell',0.1)); add(cyl([s*0.62,-4.2,Z_TOP+0.4],[s*0.42,-7.9,Z_TOP+4.6],0.17,0.14,8,'iron',0.5,{ mc:'iron', bc:-1 })); add(cyl([s*0.95,-4.3,Z_TOP+0.4],[s*0.75,-7.6,Z_TOP+4.0],0.13,0.11,8,'iron',0.5,{ mc:'iron', bc:-1 })); add(tube([s*1.6,-3.6,Z_TOP+5.4],[s*1.6,-4.1,Z_TOP+8.6],0.02,'steel',0.6)); add(ball([s*2.35,3.4,Z_TOP+0.42],0.62,1.05,'shell',0.1,{ n:10, rows:5 })); add(cyl([s*2.35,3.4,Z_TOP+0.2],[s*2.35,3.4,Z_TOP+0.5],0.3,0.34,8,'shell',-0.4)); }
  part({ id:'radar', lv:'top', ro:'rig', pivot:[0,-0.5,Z_TOP+3.2], axis:[0,0,1], range:[0,360], note:'the radar scanner; it turns', build:(t)=>{ const f=cyl([0,-0.35,Z_TOP+2.7],[0,-0.35,Z_TOP+3.15],0.12,0.10,8,'steel',0); return f.concat(moved(cbox(-1.25,1.25,-0.45,-0.25,Z_TOP+3.15,Z_TOP+3.33,0.05,'shell',{ bot:1, bt:0.6 }),turnZ([0,-0.35],2*Math.PI*t))); } });

  // ==== the pool deck ====
  pool({ id:'pool', dk:'main', lv:'main_deck', x0:PL.x0,x1:PL.x1,y0:PL.y0,y1:PL.y1, z0:Z_MAIN, zt:Z_MAIN+0.50, zb:Z_MAIN-0.85, steps:'n' }); stair({ id:'pool_steps', v0:-1.3, v1:1.3, a:PL.y1+0.32+0.62, b:PL.y1+0.32, za:Z_MAIN, zb:Z_MAIN+0.50, lv:'main_deck', rail:0, solid:1, cutLo:'deck', cutHi:'deck', note:'two steps up to the pool edge' });
  EXTRA.push({ id:'pool_edge', cut:'deck', z:Z_MAIN+0.50, poly:rect(-1.9,PL.y1+0.06,1.9,PL.y1+0.30), note:'the edge of the pool, where one sits or gets in' });
  for(const s of S2) for(const y of [-30.6,-28.4,-26.2]) put('main','sunbed',s>0?3.05:-5.05,s>0?5.05:-3.05,y-0.38,y+0.38,s>0?'w':'e',{ towel:y===-28.4?'cush2':null });
  put('main','dining',-1.9,2.7,-19.7,-17.3,'n',{ seats:8 }); put('main','sofa',4.5,5.6,-21.4,-17.4,'w',{ p:'rm_blanket' }); put('main','coffee',3.4,4.0,-20.2,-18.6,'w'); put('main','plinth',-5.7,-5.2,-21.6,-20.2,'e');
  // ==== upper terrace: a fire, sofas round it, a bar in the shade; the foredeck: a lounge, then the pad, then the lines and the anchor ====
  put('upper','firebowl',-0.6,0.6,-19.3,-18.1,'n'); put('upper','sofa',-1.7,1.7,-21.7,-20.8,'n'); put('upper','sofa',-3.3,-2.4,-19.9,-17.5,'e'); put('upper','sofa',2.4,3.3,-19.9,-17.5,'w'); put('upper','bar',-4.2,-1.9,-14.4,-13.1,'s');
  put('upper','sofa',-2.1,2.1,16.1,17.0,'n'); put('upper','coffee',-0.7,0.7,17.6,18.3,'s'); for(const x of [-2.6,2.6]) put('upper','armchair',x-0.42,x+0.42,17.9,18.7,x<0?'e':'w',{ c:'rm_seat' });
  pad({ id:'pad', x:0, y:26.2, z:Z_UP, r:3.7, lv:'upper' }); for(const s of S2){ bitts(s*2.5,33.0,Z_UP,'upper',{ dk:'upper' }); capstan(s*1.0,32.2,Z_UP,'upper','upper'); bitts(s*5.55,21.0,Z_UP,'upper',{ dk:'upper' }); } at('upper','fit'); add(cbox(-0.6,0.6,33.6,34.8,Z_UP,Z_UP+0.28,0.1,'shell',{ bt:0.7 })); ob('upper',-0.6,0.6,33.6,34.8); for(const s of S2) add(beam([s*0.9,32.4,Z_UP+0.1],[s*1.5,34.4,Z_UP+0.08],0.12,0.12,'iron',1));
  // ==== bridge terrace: dinner; the sun deck: the hot tub, a bar under the hardtop, pads to lie on ====
  put('bridge','dining',-1.9,2.3,-15.3,-12.9,'n',{ seats:8 }); put('bridge','sofa',-1.9,1.9,-17.3,-16.4,'n'); for(const s of S2) put('bridge','wing',s*4.6-0.3,s*4.6+0.3,8.1,8.5,s>0?'w':'e');
  tub({ id:'hot_tub', dk:'sun', lv:'sun', x:0.2, y:-11.4, r:1.35, z0:Z_SUN, zt:Z_SUN+0.55, zb:Z_SUN-0.25 }); put('sun','sunpad',2.45,4.25,-12.0,-8.0,'n'); put('sun','sunpad',-4.25,-2.75,-10.6,-6.8,'n'); put('sun','bar',-1.6,1.6,-8.0,-6.7,'s',{ stools:4 }); put('sun','sofa',-1.7,1.7,3.6,4.5,'n');
  at('sun','fit'); add(box(-0.35,0.35,-9.78+0.0,-9.45,Z_SUN,Z_SUN+0.26,'teak',{ bt:0.3, bs:-0.6 }));
  for(const s of S2) for(const [x,y] of [[5.55,-29.6],[5.75,-20.0]]) bitts(s*x,y,Z_MAIN,'main_deck',{ dk:'main' });

  // ==== the rooms ====
  const leanOf=(back,inn,y0,y1)=>(x,y,t)=>{ const k=sm(y0,y1,y)*(t*1.12+0.07); return [x-Math.sign(x)*Math.min(Math.abs(x),inn*k),y-back*k]; };
  // the lowest floor: beach club, garage, engines, gym, four guest suites, the crew forward
  const HL=planOf((y)=>Math.min(half(y,4.32),half(y,6.4))-0.28,-31.95,26.4,30), PORTS=(y)=>y>0.6&&y<26.8&&((y-0.6)%2.75)<1.7||(y>-23.8&&y<-22.0)?[0.5,1.16]:(y>-29.8&&y<-25)?[0.1,2.0]:null;
  floorPlan('below',{ key:'below', hull:true, z0:Z_PLAT, zt:6.46, H:HL, win:PORTS });
  room('beach','Beach club',-9,9,-31.95,-24.0,{ floor:'rm_oak' }); room('sauna','Sauna',-9,-2.2,-24.0,-20.9,{ floor:'rm_pale' }); room('spa_lobby','Spa lobby',-2.2,2.2,-24.0,-20.9,{ floor:'rm_marble' }); room('showers','Showers',2.2,9,-24.0,-20.9,{ floor:'rm_tile' });
  room('garage','Tender garage',-9,-1.3,-20.9,-10.3,{ floor:'rm_steel' }); room('passage','Passage',-1.3,0,-20.9,-10.3,{ floor:'rm_marble' }); room('engines','Engine room',0,9,-20.9,-10.3,{ floor:'rm_steel' });
  room('sea_room','Sea room',-9,-2.7,-10.3,-1.0,{ floor:'rm_oak' }); room('lobby','Lower lobby',-2.7,2.7,-10.3,-1.0,{ floor:'rm_oak' }); room('gym','Gym',2.7,9,-10.3,-1.0,{ floor:'rm_rug' });
  for(const [i,y] of [[0,-1.0],[1,4.6]]) for(const s of S2){ const n=i*2+(s<0?1:2), q=(a,b)=>s<0?[-b,-a]:[a,b]; room('guest'+n,'Guest cabin '+n,...q(2.8,9),y,y+5.6,{ floor:'rm_rug2' }); room('hall'+n,'Dressing, cabin '+n,...q(0.7,2.8),y+2.3,y+5.6,{ floor:'rm_rug2' }); room('bath'+n,'Washroom, cabin '+n,...q(0.7,2.8),y,y+2.3,{ floor:'rm_tile' }); gapX('g'+n+'a',y+3.0,y+3.9,s*0.7); gapX('g'+n+'b',y+3.4,y+4.7,s*2.8); gapY('g'+n+'c',...q(1.0,1.8),y+2.3);
    fx('bed',...q(3.36,5.63),y+1.4,y+3.2,s<0?'e':'w',{ c:i?'rm_green':'rm_blanket', of:'guest'+n, label:'Guest bed '+n }); fx('sidetable',...q(5.05,5.55),y+0.7,y+1.2,s<0?'e':'w'); fx('sofa',...q(3.4,5.0),y+4.9,y+5.55,'s',{ c:'rm_seat2' }); fx('desk',...q(3.0,4.0),y+0.05,y+0.6,'n'); fx('locker',...q(0.9,2.6),y+5.05,y+5.55,'s'); fx('shower',...q(1.87,2.75),y+0.05,y+0.95,'n'); fx('basin',...q(2.3,2.75),y+1.2,y+2.2,s<0?'e':'w'); fx('wc',...q(0.8,1.35),y+0.1,y+0.75,'n'); }
  room('corridor','Guest passage',-0.7,0.7,-1.0,10.2,{ floor:'rm_rug2' });
  room('crew_mess','Crew mess',-9,-0.7,10.2,14.8,{ floor:'rm_oak' }); room('crew_hall','Crew passage',-0.7,2.9,10.2,14.8,{ floor:'rm_steel' }); room('laundry','Laundry',2.9,9,10.2,14.8,{ floor:'rm_tile' }); room('crew_way','Crew passage forward',-0.7,0.7,14.8,21.6,{ floor:'rm_steel' });
  for(const [i,y] of [[0,14.8],[1,18.2]]) for(const s of S2){ const n=i*2+(s<0?1:2), q=(a,b)=>s<0?[-b,-a]:[a,b]; room('crew'+n,'Crew cabin '+n,...q(0.7,9),y,y+3.4,{ floor:'rm_rug' }); gapX('c'+n,y+0.3,y+1.2,s*0.7); fx('bunk',...q(1.45,3.72),y+2.45,y+3.35,'s',{ two:1, head:s<0?'lo':'hi', of:'crew'+n, label:'Crew bunk '+n }); fx('locker',...q(1.6,2.7),y+0.05,y+0.5,'n'); }
  room('crew_wash','Crew washroom',-9,9,21.6,24.4,{ floor:'rm_tile' }); gapY('cw',-0.45,0.45,21.6); room('store','Bosun’s store',-9,9,24.4,26.4,{ floor:'rm_steel', walk:false });
  gapY('b1',-4.4,-3.5,-24.0); gapY('b2',3.5,4.4,-24.0); gapX('b3',-21.9,-21.1,-2.2); gapX('b4',-21.9,-21.1,2.2); gapY('b5',-1.1,-0.2,-20.9); gapX('b6',-12.2,-11.2,-1.3); gapX('b7',-12.2,-11.2,0); gapY('b8',-1.1,-0.2,-10.3); gapX('b9',-9.0,-8.0,-2.7); gapX('b10',-9.0,-8.0,2.7); gapY('b11',-0.5,0.5,-1.0); gapY('b12',-0.5,0.5,10.2); gapX('b13',11.0,12.0,-0.7); gapX('b14',13.75,14.65,2.9); gapY('b15',-0.5,0.5,14.8);
  // the bar stands under the pool, and its back is a pane into the water
  fx('trunk',-2.2,2.2,-28.6,-22.3,'s',{ act:0 }); fx('bar',-1.9,1.9,-30.1,-28.7,'s',{ stools:5 }); fx('sofa',-3.2,-2.3,-27.8,-25.4,'w'); fx('sofa',2.3,3.2,-27.8,-25.4,'e'); fx('coffee',-4.25,-3.65,-27.2,-26.0,'w'); fx('coffee',3.65,4.25,-27.2,-26.0,'e'); fx('towels',-5.5,-4.4,-31.8,-31.4,'n'); fx('boards',4.2,5.6,-31.9,-31.5,'n',{ n:5 });
  fx('sauna',-5.8,-4.9,-23.9,-21.0,'e'); fx('shower',4.9,5.8,-23.9,-22.9,'w'); fx('shower',4.9,5.8,-22.6,-21.6,'w'); fx('wc',2.4,2.95,-23.9,-23.2,'n'); fx('basin',4.3,4.8,-21.4,-20.95,'s',{ act:0 });
  fx('slot',-5.8,-2.2,-20.5,-11.0,'e',{ act:0 }); for(const x of [1.1,3.4]) fx('engine',x,x+1.35,-19.9,-15.1,'n',{ shaft:0.2 }); for(const x of [1.2,3.6]) fx('genset',x,x+1.2,-14.3,-12.6,'n'); fx('board',5.3,5.75,-14.6,-11.6,'w'); fx('workbench',2.0,3.8,-10.95,-10.4,'s');
  fx('toy',-5.4,-4.2,-9.9,-7.2,'e'); fx('toy',-4.0,-2.9,-4.6,-2.2,'e',{ c:'rm_blanket' }); fx('boards',-3.1,-2.75,-7.6,-6.1,'w',{ n:4 }); fx('locker',-4.7,-3.2,-1.5,-1.05,'s',{ label:'Diving kit' });
  fx('treadmill',4.6,5.5,-4.2,-2.4,'s'); fx('treadmill',3.4,4.3,-4.2,-2.4,'s'); fx('bike',3.0,3.6,-6.9,-5.7,'n'); fx('weights',3.0,5.4,-10.25,-9.7,'n'); fx('pressbench',4.4,5.6,-7.6,-5.8,'w'); fx('mat',3.1,4.3,-1.9,-1.2,'n',{ hole:false });
  fx('sofa',-2.6,-1.8,-7.4,-5.4,'e'); fx('plant',1.9,2.5,-9.9,-9.3,'n');
  fx('dining',-4.6,-1.6,11.0,13.4,'n',{ seats:8, t:'rm_pale' }); fx('counter',-3.4,-1.2,14.2,14.75,'s',{ sink:0.3, things:3 }); fx('fridge',-4.15,-3.45,14.1,14.75,'s',{ act:0 }); fx('washer',3.95,5.15,14.1,14.75,'s'); fx('counter',3.2,4.8,10.25,10.8,'n',{ things:2 }); fx('shelf',4.85,5.25,11.4,13.4,'w',{ stores:1 });
  fx('shower',2.4,3.3,23.4,24.35,'s'); fx('shower',-3.3,-2.4,23.4,24.35,'s'); fx('wc',1.2,1.75,23.6,24.3,'s'); fx('basin',-1.6,-0.7,23.85,24.35,'s'); fx('shelf',-1.4,1.4,25.9,26.3,'s',{ stores:1, act:0 });
  // main deck: saloon, lobby, study, dining room, galley, and the owner's rooms right across her forward
  const HMi=plan({ y0:-14.06, y1:-4.0, w:4.83, ra:2.2, rf:0.4, A:HF, B:[[0,0],[1,0],[1,1]], mid:[[-8,4.83]] }), HMf=[[0,-4.0]].concat(Array.from({ length:26 },(_,i)=>{ const y=lerp(-4.0,25.6,i/25); return [half(y,7.2)-0.3,y]; }),[[0,25.6]]);
  floorPlan('house',{ key:'deck', z0:Z_MAIN, zt:Z_UP-0.34, parts:[HMi,HMf], partHull:[false,true], win:(y)=>y<-4||(y>-2.2&&y<7)||(y>7.8&&y<15.4)||(y>16.2&&y<21.6)?(y<-4?true:[0.75,2.1]):null, cuts:[['y',-4,5.05,5.95],['y',-4,-5.95,-5.05]] });
  const F1={ part:1 }; room('saloon','Saloon',-9,9,-14.06,-4.0,{ floor:'rm_oak' }); room('study','Library',-9,-3.2,-4.0,2.2,{ floor:'rm_rug2', part:1 }); room('main_lobby','Lobby',-3.2,3.2,-4.0,2.2,{ floor:'rm_marble', part:1 }); room('foyer','Boarding hall',3.2,9,-4.0,2.2,{ floor:'rm_marble', part:1 });
  room('dining','Dining room',-9,1.4,2.2,8.6,{ floor:'rm_oak', part:1 }); room('galley','Galley',1.4,9,2.2,8.6,{ floor:'rm_tile', part:1 }); room('pantry','Cold store and crew stair',1.4,9,8.6,13.6,{ floor:'rm_steel', part:1 });
  room('owner_bath','Owner’s bathroom',-9,-2.2,8.6,13.6,{ floor:'rm_marble', part:1 }); room('owner_hall','Owner’s dressing room',-2.2,1.4,8.6,13.6,{ floor:'rm_rug2', part:1 }); room('owner','Owner’s cabin',-9,9,13.6,21.4,{ floor:'rm_rug2', part:1 }); room('owner_study','Owner’s study',-9,9,21.4,25.6,{ floor:'rm_oak', part:1 });
  gapY('m1',2.0,3.0,-4.0); gapX('m2',-1.2,-0.2,-3.2); gapX('m3',-1.2,-0.2,3.2); gapY('m4',-0.2-1.9,-1.2,2.2); gapX('m5',5.0,6.2,1.4); gapY('m6',4.6,5.6,8.6); gapY('m7',-0.9,0.1,8.6); gapX('m8',11.2,12.2,-2.2); gapY('m9',-0.9,0.1,13.6); gapY('m10',2.2,3.1,21.4); gapY('m11',2.0,3.0,2.2);
  fx('rug',-3.6,1.6,-12.6,-8.2,'n'); fx('sofa',-3.4,1.2,-13.2,-12.2,'n'); fx('sofa',-4.5,-3.5,-11.6,-8.6,'e'); fx('coffee',-2.4,0.0,-11.2,-9.6,'n'); fx('armchair',0.9,1.8,-11.2,-10.3,'w'); fx('armchair',0.9,1.8,-9.9,-9.0,'w'); fx('piano',2.6,4.3,-8.4,-6.4,'s'); fx('chair',3.2,3.7,-9.0,-8.5,'n',{ act:0 }); fx('bar',-4.3,-1.4,-6.6,-5.3,'s'); fx('lamp',-4.5,-4.1,-12.9,-12.5,'n'); fx('lamp',4.1,4.5,-12.4,-12.0,'n'); fx('tv',3.9,4.5,-11.6,-9.8,'w'); fx('plant',4.0,4.6,-4.8,-4.2,'s');
  fx('shelf',-5.9,-5.5,-2.6,1.6,'e'); fx('shelf',-5.0,-3.5,1.8,2.15,'s'); fx('armchair',-4.7,-3.9,-2.2,-1.4,'e'); fx('armchair',-4.7,-3.9,0.0,0.8,'e'); fx('sidetable',-4.6,-4.1,-1.0,-0.5,'e'); fx('locker',4.2,5.6,1.7,2.15,'s',{ label:'Coats and boots' }); fx('desk',4.6,5.7,-1.6,-1.0,'s'); fx('plant',-3.0,-2.5,-1.8+1.6,0.3,'n',{ hole:true });
  fx('rug',-5.0,0.6,3.2,7.8,'n'); fx('dining',-5.0,0.4,4.0,6.9,'n',{ seats:12, ends:1 }); fx('fire',-4.0,-2.0,8.15,8.55,'s'); fx('lamp',-5.7,-5.3,8.0,8.4,'s'); fx('lamp',0.7,1.1,7.9,8.3,'s'); fx('sidebar',-5.9,-5.45,3.6,6.6,'e',{ act:0 });
  fx('island',2.9,4.7,4.4,5.5,'s',{ things:3 }); fx('range',5.3,5.95,3.2,5.0,'w'); fx('counter',5.35,5.95,5.1,7.4,'w',{ sink:0.5 }); fx('fridge',1.5,2.1,6.6,8.2,'e'); fx('counter',3.4,5.9,2.3,2.85,'n',{ things:2 }); fx('shelf',4.0,5.8,13.15,13.55,'s',{ stores:1 }); fx('fridge',5.2,5.9,9.6,12.2,'w');
  fx('bath',-5.4,-3.6,12.3,13.4,'s'); fx('shower',-5.9,-4.9,8.7,9.8,'n'); fx('basin',-3.6,-2.4+0.1,8.65,9.15,'n'); fx('wc',-4.6,-4.05,8.7,9.4,'n'); fx('locker',-2.15,-1.65,8.8,11.0,'e'); fx('locker',0.9,1.35,8.8,13.4,'w'); 
  fx('rug',-2.6,2.6,14.6,18.0,'n'); fx('bed',-1.15,1.15,18.9,21.3,'s',{ of:'owner', label:'Owner’s bed', c:'rm_blanket' }); fx('sidetable',-1.8,-1.3,20.7,21.2,'s'); fx('sidetable',1.3,1.8,20.7,21.2,'s'); fx('sofa',-4.9,-4.0,15.2,18.2,'e'); fx('armchair',3.9,4.8,16.8,17.7,'w'); fx('armchair',3.9,4.8,15.2,16.1,'w'); fx('coffee',2.8,3.5,16.1,16.8,'w'); fx('tv',-1.9,-1.0-0.05,13.65,14.05,'n',{ act:0 }); fx('desk',-1.0,1.0,24.5,25.2,'s'); fx('chair',-0.25,0.25,23.8,24.3,'n',{ act:0 }); fx('shelf',-3.4,-2.2,21.5,21.85,'n'); fx('shelf',-0.9,0.9,21.5,21.85,'n');
  // upper deck: the sky lounge, the lobby, a games room, the pantry, and a lounge that looks out over the pad
  floorPlan('upper',{ key:'upper', z0:Z_UP, zt:Z_BR-0.34, H:offs(HU,-0.12), lean:leanOf(1.3,0.25,6,15.4) }); room('sky','Sky lounge',-9,9,-12,-4.0,{ floor:'rm_oak' }); room('up_lobby','Upper lobby',-9,9,-4.0,2.2,{ floor:'rm_marble' }); room('games','Games room',-9,0.6,2.2,7.4,{ floor:'rm_rug' }); room('up_pantry','Pantry',0.6,3.0,3.6,7.4,{ floor:'rm_tile' }); room('up_wc','Washroom',3.0,9,3.6,7.4,{ floor:'rm_tile' }); room('up_way','Passage',0.6,9,2.2,3.6,{ floor:'rm_marble' }); room('fore_lounge','Observation lounge',-9,9,7.4,16,{ floor:'rm_oak' });
  gapY('u1',2.2,3.2,-4.0); gapY('u2',2.2,3.2,2.2); gapY('u3',-2.8,-1.9,2.2); gapY('u4',1.3,2.1,3.6); gapY('u5',3.4,4.2,3.6); gapY('u6',-2.6,-1.2,7.4); gapY('u7',1.3,2.1,7.4);
  fx('rug',-3.4,0.6,-9.6,-6.0,'n'); fx('sofa',-4.4,-3.5,-9.0,-6.2,'e'); fx('sofa',-3.0,0.2,-5.2,-4.3,'s'); fx('coffee',-2.4,-0.6,-7.9,-6.7,'n'); fx('bar',2.6,4.4,-9.4,-6.4,'w',{ stools:4 }); fx('tv',-2.6,-1.6,-10.5,-10.0,'n'); fx('lamp',-4.2,-3.8,-5.0,-4.6,'n'); fx('plant',3.7,4.3,-4.8,-4.2,'s'); fx('sofa',3.6,4.5,-0.2,1.9,'w'); fx('locker',-4.5,-4.1,-3.8,-2.0,'e',{ act:0, h:1.0 });
  fx('games',-3.3,-1.2,3.9,5.6,'n'); fx('games',-4.4,-3.6,6.0,7.2,'e',{ c:'rm_red', act:0 }); fx('sofa',-0.4,0.5,3.6,6.2,'w'); fx('counter',0.7,1.2,4.0,6.4,'e',{ sink:0.5 }); fx('fridge',2.4,2.95,5.4,6.8,'w'); fx('wc',3.95,4.5,6.0,6.6,'w',{}); fx('basin',3.1,3.6,6.8,7.3,'s');
  fx('sofa',-3.4,-1.4+0.2,10.9,11.8,'n'); fx('sofa',1.2,3.4,10.9,11.8,'n'); fx('coffee',-2.8,-1.8,12.5,13.2,'n'); fx('coffee',1.8,2.8,12.5,13.2,'n'); fx('shelf',-4.4,-4.0,7.8,9.6,'e',{ h:1.3 }); fx('desk',-0.7,0.7,13.6,14.2,'s'); fx('plant',-0.35,0.35,11.0,11.7,'n'); fx('lamp',3.7,4.1,9.9,10.3,'n');
  // bridge deck: the cinema, the lobby, the captain, the ship's office, the wheelhouse
  floorPlan('bridge',{ key:'bridge', z0:Z_BR, zt:Z_SUN-0.34, H:offs(HW,-0.12), lean:leanOf(1.5,0.3,6,12.3), wheel:{ x:0, y:9.32, z:Z_BR+0.79 } }); room('cinema','Cinema lounge',-9,9,-10,-4.0,{ floor:'rm_rug' }); room('br_lobby','Bridge lobby',-9,9,-4.0,2.2,{ floor:'rm_marble' }); room('captain','Captain’s cabin',-9,-0.7,2.2,5.6,{ floor:'rm_rug2' }); room('office','Ship’s office',0.7,9,2.2,5.6,{ floor:'rm_oak' }); room('br_way','Passage',-0.7,0.7,2.2,5.6,{ floor:'rm_oak' }); room('wheelhouse','Wheelhouse',-9,9,5.6,13,{ floor:'rm_oak' });
  gapY('w1',2.0,3.0,-4.0); gapY('w2',-0.5,0.5,2.2); gapX('w3',3.0,3.9,-0.7); gapX('w4',3.0,3.9,0.7); gapY('w5',-0.5,0.5,5.6);
  fx('sofa',-2.0,1.2,-7.2,-6.3,'n'); fx('sofa',-2.0,1.2,-5.4+0.0,-4.55,'n',{ c:'rm_seat2' }); fx('tv',-3.9,-3.4,-7.6,-5.6,'e'); fx('coffee',2.4,3.2,-7.6,-6.4,'w'); fx('lamp',3.4,3.8,-5.0,-4.6,'n'); fx('sofa',3.1,3.95,-0.4,1.8,'w'); fx('plant',-3.9,-3.3,-3.8,-3.2,'n');
  fx('bed',-3.93,-1.66,4.4,5.5,'e',{ of:'captain', label:'Captain’s bed', c:'rm_green' }); fx('desk',-3.9,-2.8,2.3,2.9,'n'); fx('locker',-1.6,-0.85,5.05,5.5,'s'); fx('desk',2.2,3.8,4.9,5.5,'s'); fx('chart',2.0,3.4,2.3,3.0,'n'); fx('shelf',3.5,3.95,3.2,4.7,'w',{ h:1.4 });
  fx('console',-1.9,1.9,9.5,10.75,'s',{ n:6, pat:'sdsbsd' }); fx('helmchair',-0.3,0.3,8.62,9.18,'n',{ act:0 }); fx('helmchair',-1.7,-1.1,8.62,9.18,'n',{ act:0 }); fx('sofa',-3.4,-1.0,5.75,6.5,'n'); fx('chart',1.4,3.2,5.75,6.5,'n');
  // the sun deck's stair head
  floorPlan('sun',{ key:'sun', z0:Z_SUN, zt:Z_TOP-0.22, H:offs(HS,-0.12) }); room('stairhead','Stair head',-9,1.75,-4.4,3.2,{ floor:'rm_marble' }); room('dayhead','Sun deck washroom',1.75,9,-0.6,3.2,{ floor:'rm_tile' }); room('sunbar','Bar store',1.75,9,-4.4,-0.6,{ floor:'rm_tile', walk:false }); gapX('s1',-0.35+0.05,0.6,1.75); fx('wc',2.05,2.6,-0.55,0.15,'n'); fx('basin',2.1,2.55,0.9,1.6,'w'); fx('fridge',2.0,2.7,-3.6,-1.2,'w',{ act:0 });
  // the stairs inside come up through each floor
  for(const f of IN) well(f.up,Object.assign(stairWell(f),{ open:f.open }));
  // the terraces, where one stands once they are folded out
  for(const s of S2){ const q=s>0?'S':'P'; for(const [id,y0,rm] of [['terraceAft'+q,-29.8,'beach'],['terraceMid'+q,s>0?-8.0:-6.2,s>0?'gym':'sea room']]){ const y1=y0+(id.includes('Aft')?4.8:4.6), h=half((y0+y1)/2,4.3); EXTRA.push({ id, cut:'below', z:4.32, poly:s>0?rect(h-0.8,y0+0.3,h+2.0,y1-0.3):rect(-h-2.0,y0+0.3,-h+0.8,y1-0.3), when:{ state:'terraces', min:0.98 }, note:'a terrace folded out of her side, off the '+rm }); } }

  // ==== lamps ====
  // few lamps, broad pools: a 25 x 14 m window must need fewer than twenty (checks/night-check.mjs)
  for(const [lv,z,L_] of [['upper',Z_UP-0.38,[[0,-18.6,4.4],[5.4,-9.6],[-5.4,-9.6]]],['bridge',Z_BR-0.38,[[0,-14.6,4.4],[5.2,-3.0],[-5.2,-3.0]]],['sun',Z_SUN-0.38,[[0,-11.8,4.4],[4.5,1.0],[-4.5,1.0]]],['top',Z_TOP-0.27,[[0,-6.6,4]]]]) L_.forEach(([x,y,r],i)=>lamp(lv+'_down_'+(i+1),'down',[x,y,z],{ lv, reach:r||3.4 }));
  for(const s of S2){ lamp('stern_step_'+(s<0?'port':'star'),'step',[s*3.49,-34.0,5.0],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.5] }); lamp('fore_step_'+(s<0?'port':'star'),'step',[s*(half(22,Z_UP+0.35)-0.30),22,Z_UP+0.35],{ lv:'upper', n:[-s,0,0], dir:[-s,0,-0.5] }); lamp('pad_flood_'+(s<0?'port':'star'),'flood',[s*3.4,21.0,Z_UP+0.35],{ lv:'upper', dk:'upper', dir:[-s*0.4,1,-0.25] }); }
  for(const [i,y] of [[1,-27.2],[2,-23.8]]) lamp('pool_lamp_'+i,'pool',[PL.x0+0.01,y,Z_MAIN-0.2],{ lv:'main_deck', n:[1,0,0], dir:[1,0,0] }); lamp('tub_lamp','pool',[0.2,-10.45,Z_SUN-0.05],{ lv:'sun', n:[0,-1,0], dir:[0,-1,0], reach:1.6 });
  for(const s of S2) for(let i=0;i<6;i++){ const y=-32+i*11, p=skin(s,y,DWL-0.7,0.01); lamp('sea_'+(s<0?'port':'star')+'_'+(i+1),'under',p,{ lv:'hull', n:[s,0,-0.15], dir:[s,0,-0.2], reach:5.8 }); } for(const x of [-2.6,2.6]) lamp('sea_stern_'+(x<0?1:2),'under',[x,yAtU(0,DWL-0.7)-0.01,DWL-0.7],{ lv:'hull', n:[0,-1,-0.15], dir:[0,-1,-0.2] });
  lamp('nav_port','port',[-5.55,5.2,Z_BR+0.98],{ lv:'bridge', dir:[-1,0,0] }); lamp('nav_star','star',[5.55,5.2,Z_BR+0.98],{ lv:'bridge', dir:[1,0,0] }); lamp('nav_mast','mast',[0,-3.05,Z_TOP+5.5],{ lv:'top', dir:[0,1,0] }); lamp('nav_anchor','anchor',[0,-6.4,Z_TOP+7.32],{ lv:'top', dir:[0,0,1] }); lamp('nav_stern','stern',[0,-32.3,Z_MAIN+0.05],{ lv:'main_deck', dir:[0,-1,0] });
  // lines of light under the edges of the shells: a glow, not a lamp
  for(const [H_,z,y,lv] of [[H_UP,Z_UP,1,'upper'],[H_BR,Z_BR,4,'bridge'],[H_SUN,Z_SUN,4,'sun']]){ at(lv,'trim'); add(glowLine(aftLine(offs(H_,-0.06),y,z-0.345),0.05,1)); }

  // ==== what a player boards by ====
  for(const s of S2){ const q=s>0?'S':'P', n=s>0?'starboard':'port'; sideStair({ id:'sideStair'+q, s, y:-13.0, z:Z_MAIN }); gangway({ id:'gangway'+q, s, y:-13.0, z:Z_MAIN }); ACTS.push({ id:'board_'+n, action:'board', label:'Boarding gate, '+n, prompt:'Go ashore · let down the stair', at:[s*half(-13,Z_MAIN),-13.0,Z_MAIN+0.6], cand:[[s*5.7,-13.0],[s*5.5,-13.0]], z:Z_MAIN, more:{ gate:'gate'+q, stair:'sideStair'+q, gangway:'gangway'+q } }); }
  ACTS.push({ id:'swim_ladder', action:'board', label:'Swim ladder', prompt:'Climb down', at:[0,-39,Z_PLAT], cand:[[0,-38.4],[0,-38.2]], z:Z_PLAT }, { id:'tender', action:'launch', label:'Tender door', prompt:'Send out the tender', at:[-2.2,-15.7,Z_PLAT+1], cand:[[-1.75,-15.7],[-1.7,-14]], z:Z_PLAT, more:{ state:'tenderDoor' } });

  const META={ rig:'superyacht78IsoRig', sym:'Superyacht78Iso', hull:'superyacht_78', label:'Superyacht, 78 m', main:'main', spawn:[5.5,-13.0,Z_MAIN], helm:{ x:0, y:8.9, z:Z_BR+0.51 },
    spec:{ loa:78, beam:13.0, draught:3.8, airDraught:22.0, grossTons:1500, floors:6 },
    floors:[['platform','the swim platform',null,[]],['below','the lowest floor','below',['main_deck','house','upper','bridge','sun','top']],['deck','the main deck','house',['upper','bridge','sun','top']],['upper','the upper deck','upper',['bridge','sun','top']],['bridge','the bridge deck','bridge',['sun','top']],['sun','the sun deck','sun',['top']]],
    smoke:[[-0.42,-7.9,Z_TOP+4.6],[0.42,-7.9,Z_TOP+4.6],[-0.75,-7.6,Z_TOP+4.0],[0.75,-7.6,Z_TOP+4.0]], anchors:{ garage:{ tender:'tender_launch_88', door:'tenderDoor', beams:'garageBeams', stow:[-3.95,-15.7,4.33], out:[-8.7,-15.7,4.33], headingOffset:0, opening:{ y0:-20.6, y1:-10.8, z0:4.12, z1:6.52 }, note:'the keel amidships of the launch, heading as the yacht; from out she is let straight down until she floats' } } };
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
