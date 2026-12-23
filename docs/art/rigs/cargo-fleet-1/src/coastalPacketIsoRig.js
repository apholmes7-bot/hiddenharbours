/* coastalPacketIsoRig.js: Hidden Harbours COASTAL PACKET, 60 x 10.4 m, redrawn in the hull layout
   (docs/art/hull-layout-spec.md; ADR 0048 section 8). Procedural, no dependencies.

   The same ship as before: a low blue hull with a lime line, one long hold forward under mint covers, the white
   house aft with its bridge wings, a white foremast with a derrick, a blue crane at the house front. New: a fuller,
   rounded stern the house stands inside, side decks you can walk past the house, a funnel, a hold that opens (seven
   covers pulled forward and tipped on edge), a crane and a derrick that between them reach all of it, moorings,
   anchors, a lifeboat in davits, two masthead lights, level colour bands, rooms and ten bunks.

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.
   Built by checks/build.mjs from src/: the shipyard core below is the same text in every rig of this kit. */
(function (root) {
  const L = 60;
  const PX = 32, W = 2240, H = 2016, cx = 1120, cy = 1184;
  const UL = 60, BEAM = 10.4, DECK = 5.0, DWL = 1.90, BOWZ = 7.75, RAKE = 1.6, SRAKE = 0.55, FLARE = 1.1, LINE_H = 0.34, COLW = 2.9, BOWN = 15;
  const ROCK_ = { frames: 8, rollA: 1.3, pitchA: 0.65, heaveA: 1.2, period: 6.0 };
  // [u, half breadth at the rail, at the waterline, flat bottom, rail z, keel z]
  const TAB = [[0,4.00,3.30,0.6,5.98,1.50],[0.012,4.52,3.80,0.7,5.98,1.40],[0.035,4.86,4.20,0.9,5.98,1.15],[0.075,4.99,4.60,1.6,5.96,0.70],[0.12,5.05,4.85,2.8,5.92,0.30],[0.17,5.07,5.00,4.0,5.12,0.06],[0.30,5.07,5.07,4.8,5.10,0],
    [0.62,5.07,5.07,4.8,5.10,0],[0.70,5.05,4.95,4.4,5.12,0],[0.76,5.04,4.80,3.8,5.20,0],[0.825,4.94,4.30,2.8,7.16,0.02],[0.90,3.95,2.55,1.2,7.36,0.06],[0.96,2.35,1.05,0.4,7.58,0.20],[1,0.16,0.08,0.05,7.75,0.50]];
  const WEARS = { schemes: ['gulf-blue','moss-green','coal-black','ice-white','slate-ochre'], tired: { id: 'gulf-blue-tired', of: 'gulf-blue', patch: '#5d6f86' } };
//@@CORE
  // ---- the packet ---------------------------------------------------------------------------------------------
  const BRK=19.5, FZ=(y)=>6.30+0.40*clamp01((y-BRK)/11.4), deckZ=(y)=>y<BRK?DECK:FZ(y);
  GATES.push({ s:-1, y:-16.75, w:1.0 },{ s:1, y:-16.75, w:1.0 });
  buildHull({ seams:[0.30,0.62], butt:6.4, belts:[[(u)=>4.62,-29.2,18.5],[3.35,-27.5,14]], bulwarks:[[-30,-21.5],[17.6,32]], deckZ, bulb:[0.80,1.5,'line'],
    patches:[[-1,-11.4,-6.6,1],[1,3.0,8.6,1],[1,-22.4,-18.4,2],[-1,10.0,13.4,2]], ticks:[-27.4,0.6,24.6], board:[22.2,26.0,6.35], sternBoard:5.05, sternW:1.7, cap:'house', capB:-0.1 });
  // the decks
  const HL={ id:'hold_1', name:'the hold', hx:3.55, y0:-15.5, y1:18.5, zf:2.05, zc:6.10, dz:DECK, n:7, stow:'fwd', pad:2.5 };
  at('main_deck','floor'); deckPlate(-29.45,BRK+0.05,DECK,{ holes:[[-3.55,3.55,-15.5,18.5]], sx:[2.0,4.1], sy:3.1, fine:1 });
  at('foredeck','floor'); deckPlate(BRK,31.35,FZ,{ b:-0.2, sx:[1.6,3.0], sy:2.6, fine:1 });
  at('foredeck','wall'); { const w=half(BRK,DECK)-TH-0.02; add(pY([],-1,BRK,-w,w,DECK,6.32,'house',-0.2)); for(const x of [-3.6,-2.4,-1.2,1.2,2.4,3.6]) add(box(x-0.05,x+0.05,BRK-0.12,BRK,DECK,6.24,'house',{bs:-0.6})); add(box(-w,w,BRK-0.10,BRK+0.12,6.30,6.38,'house',{bt:0.6})); }
  hold(HL);
  // the stern deck: two mooring winches, bitts, guides
  at('main_deck','fit'); winch('main',-1.55,-28.2,DECK,{w:0.50}); winch('main',1.25,-28.2,DECK,{w:0.50}); for(const s of [-1,1]){ bitts('main',s*1.65,-29.28,DECK); fairlead(s,-28.2,DECK+0.55); chock(s,-26.9); }
  for(const x of [-0.55,0.55]) rollerGuide('main',x*0.7,-29.3,DECK); gooseneck('main',4.0,-27.2,DECK);
  // amidships: spring bollards, sounding pipes, fire boxes along the coaming
  for(const s of [-1,1]){ bitts('main',s*4.62,-13.0,DECK,1); bitts('main',s*4.62,9.4,DECK,1); chock(s,-13.0); chock(s,9.4); for(const y of [-8,-1.4,5.2,12.6]) gooseneck('main',s*4.70,y,DECK); for(const y of [-10.4,1.8,14.2]) add(box(s>0?3.56:-3.80,s>0?3.80:-3.56,y-0.28,y+0.28,5.28,5.78,'safe',{bot:1,bt:0.6})); }
  locker('main',-3.4,-2.2,-17.55,-16.95,DECK,0.9); vent('main',-2.55,-16.3,DECK,1.0);
  at('main_deck','rig'); hullRail(-1,-21.4,18.0,1.95); hullRail(1,-21.4,18.0,1.95);
  // the forecastle: windlass and chains, hatch, bollards, guides, a jackstaff
  at('foredeck','fit'); windlass('fore',24.6,FZ(24.6),{ w:1.05, run:2.5, hx:1.15, rise:0.09 }); smallHatch('fore',0,21.8,FZ(21.8),0.55); for(const s of [-1,1]){ bitts('fore',s*2.55,22.6,FZ(22.6),1); bitts('fore',s*1.0,28.65,FZ(28.65),1); fairlead(s,24.2,FZ(24.2)+0.42); chock(s,27.2); chock(s,21.4); vent('fore',s*3.3,20.5,FZ(20.5),0.9); rollerGuide('fore',s*1.55,20.75,FZ(20.75)); }
  locker('fore',-0.6,0.6,20.1,20.6,FZ(20.5),0.7); add(tube([0,30.6,FZ(30.6)],[0,30.75,9.4],0.045,'house',0.2)); anchor(-1,25.6,4.95,0.95); anchor(1,25.6,4.95,0.95);
  at('main_deck','fit'); stairY('fore_stair',-4.50,-3.86,17.75,DECK,BRK,6.30,{ dk:'main', note:'six treads from the port side deck to the forecastle' }); railLine([-3.85,BRK+0.16],[4.3,BRK+0.16],6.38,0.95,'house',{step:1.6});
  // ---- the house: three storeys, the middle one closed ----
  const H1={ id:'h1', lv:'house', room:'house', hx:3.75, y0:-26.6, y1:-17.8, z0:DECK, z1:7.60 }, H2={ id:'h2', lv:'bridge', hx:2.90, y0:-25.9, y1:-18.7, z0:7.60, z1:10.0 }, WH={ id:'wh', lv:'bridge', room:'bridge', hx:3.25, y0:-24.9, y1:-19.8, z0:10.0, z1:12.50, lean:0.30 };
  door({ id:'house_door', name:'The house door', blk:'h1', lv:'house', room:'house', face:'fwd', at:-17.8, a:-1.65, b:-0.85, z:DECK, h:1.98, maxDeg:110 });
  door({ id:'stern_door', name:'The stern door', blk:'h1', lv:'house', room:'house', face:'aft', at:-26.6, a:-0.42, b:0.42, z:DECK, hinge:'hi' });
  door({ id:'wing_door_port', name:'The port wing door', blk:'wh', lv:'bridge', room:'bridge', face:'port', at:-3.25, a:-21.95, b:-21.13, z:10.0, h:1.96, maxDeg:95 });
  door({ id:'wing_door_star', name:'The starboard wing door', blk:'wh', lv:'bridge', room:'bridge', face:'star', at:3.25, a:-21.95, b:-21.13, z:10.0, h:1.96, maxDeg:95 });
  H1.win={ side:[-25.6,-24.2,-22.8,-20.2,-18.9].map(y=>[y,6.45,'o',0.24]), aft:[-2.5,2.5,1.4].map(x=>[x,6.45,'o',0.24]), fwd:[[0.2,1.0,6.15,6.85],[1.6,2.4,6.15,6.85],[-3.0,-2.3,6.15,6.85]] }; block(H1);
  H2.win={ side:[-24.9,-23.5,-22.1,-20.7,-19.5].map(y=>[y-0.34,y+0.34,8.45,9.15]), aft:[[-1.9,-1.2,8.45,9.15],[1.2,1.9,8.45,9.15]], fwd:[[-2.3,-1.5,8.45,9.2],[-0.5,0.5,8.45,9.2],[1.5,2.3,8.45,9.2]] }; block(H2);
  WH.win={ side:[[-24.5,-23.6,11.05,11.95],[-23.3,-22.3,11.05,11.95],[-20.9,-20.15,11.05,11.95]], fwd:[-2.44,-1.22,0,1.22,2.44].map(x=>[x-0.52,x+0.52,11.0,12.05,0.5]), aft:[[-2.7,-1.4,11.1,11.9],[1.4,2.7,11.1,11.9]] }; block(WH);
  ob('main',-3.75,3.75,-26.6,-17.8);
  roof('bridge',3.90,-26.75,-17.65,7.62); at('bridge','fit'); roof('bridge',3.05,-26.05,-18.55,10.01); roof('top',3.45,-25.05,-19.25,12.62,{ top:'house' });
  // boat deck: rails, the lifeboat to starboard, rafts, lockers, the stairs
  at('bridge','trim'); const z1=7.62; railLine([-3.8,-17.75],[3.8,-17.75],z1,1.0); railLine([-3.8,-17.75],[-3.8,-26.65],z1,1.0); railLine([-2.8,-26.65],[3.8,-26.65],z1,1.0); railLine([3.8,-17.75],[3.8,-19.4],z1,1.0); railLine([3.8,-24.9],[3.8,-26.65],z1,1.0);
  at('bridge','fit'); raft('boat',-3.40,-18.6,z1,'y'); raft('boat',3.35,-18.4,z1,'y'); ob('boat',-2.9,2.9,-25.9,-18.7); ob('boat',2.9,3.9,-25,-19.3);
  lifeboat('davit',1,3.98,-22.1,z1,5.2,2.9);
  at('main_deck','fit'); stairY('boat_deck_stair',-3.65,-2.95,-28.75,DECK,-26.72,z1,{ dk:'main', note:'eleven treads from the stern deck to the boat deck' });
  at('bridge','fit'); stairY('bridge_stair',-3.72,-3.05,-25.75,z1,-23.35,10.02,{ dk:'boat', note:'ten treads from the boat deck to the port bridge wing' });
  // the bridge wings: full breadth, with a plated front, a repeater stand and a searchable locker
  for(const s of [-1,1]){ const a=s<0?-5.0:3.07, b=s<0?-3.07:5.0; at('bridge','part'); add(box(a,b,-23.3,-19.8,9.88,10.02,'house',{bt:0.4,bs:-0.2,bot:1})); at('bridge','floor'); add(pZ([],1,10.03,a+0.1,b-0.1,-23.2,-19.9,'deck',0.1,0.01)); for(const y of [-22.2,-21.0]) add(pZ([],1,10.036,a+0.1,b-0.1,y-0.035,y+0.035,'deck',-0.9,0.02));
    at('bridge','trim'); const x=s*5.0; add(box(Math.min(x,x-s*0.07),Math.max(x,x-s*0.07),-22.2,-19.8,10.02,11.06,'house',{bt:0.7})); add(box(s<0?-5.0:3.60,s<0?-3.60:5.0,-19.87,-19.8,10.02,11.06,'house',{bt:0.7})); add(box(Math.min(x,x-s*0.12)-0.02,Math.max(x,x-s*0.12)+0.02,-22.2,-19.78,11.06,11.12,'band',{bt:0.6})); railLine([x-s*0.13,-23.25],[x-s*0.13,-22.3],10.02,1.0,'house',{step:1}); if(s>0) railLine([4.95,-23.25],[3.1,-23.25],10.02,1.0);
    else railLine([-4.95,-23.25],[-3.80,-23.25],10.02,1.0,'house',{step:1.2}); add(beam([s*4.7,-20.4,9.88],[s*3.0,-20.4,8.0],0.14,0.14,'house',-0.4)); add(beam([s*4.7,-22.6,9.88],[s*3.0,-22.6,8.0],0.14,0.14,'house',-0.4));
    at('bridge','fit'); add(cyl([s*4.55,-20.35,10.02],[s*4.55,-20.35,10.98],0.13,0.11,8,'steel',0)); add(cyl([s*4.55,-20.35,10.98],[s*4.55,-20.35,11.20],0.19,0.19,8,'gear',0.4,{mc:'glas'})); ob('bridge',s*4.35,s*4.75,-20.55,-20.15); buoy([s*5.03,-21.4,10.55],[s,0,0]); }
  lamp('port','side',[-5.32,-19.80,10.75],[0,1,0]); lamp('star','side',[5.32,-19.80,10.75],[0,1,0]);
  // the funnel: blue with a mint band, behind the wheelhouse
  at('bridge','tall'); funnel(null,0,-25.62,10.02,13.35,0.95,0.52,{ rake:-0.45, pipes:[[-0.4,0.1,0.15],[0.4,0.1,0.15]] }); railLine([-2.95,-25.95],[-1.2,-25.95],10.02,0.95); railLine([1.2,-25.95],[2.95,-25.95],10.02,0.95);
  // the wheelhouse top: radar mast, aerials, horn, the after masthead light
  at('top','rig'); const rz=12.62; mastTube(0,-22.6,rz,17.3,0.16,0.10); add(beam([-0.9,-22.6,15.0],[0.9,-22.6,15.0],0.12,0.14,'house',0.3)); radar(0,-22.25,14.0,1.7); add(beam([0,-22.6,14.0],[0,-22.05,14.0],0.30,0.10,'house',0)); for(const s of [-1,1]){ add(tube([s*0.85,-22.6,15.0],[s*0.1,-22.6,16.4],0.03,'steel',0)); whip(s*0.8,-22.6,15.05,1.8); add(tube([0,-22.6,15.9],[s*1.5,-24.6,rz],0.028,'steel',0)); }
  lamp('mast_aft','mast',[0,-22.30,16.75],[0,1,0]); lamp('anchor','anchor',[0,-22.6,17.55],[0,0,1],{k:0.8}); dome(-2.1,-21.2,rz,0.34); add(cyl([1.9,-20.4,rz+0.25],[1.9,-19.9,rz+0.25],0.08,0.20,8,'gear',0.4)); add(box(1.82,1.98,-20.5,-20.3,rz,rz+0.25,'iron')); railLine([-3.3,-24.95],[3.3,-24.95],rz,0.8,'house',{step:1.6}); railLine([-3.3,-24.95],[-3.3,-20.2],rz,0.8); railLine([3.3,-24.95],[3.3,-20.2],rz,0.8); vent('bridge',2.2,-24.0,rz,0.7);
  // deck floods on the house front and the foremast; one over each outside door
  at('bridge','fit'); for(const s of [-1,1]){ lamp('flood_front_'+(s<0?'port':'star'),'flood',[s*2.4,-18.32,9.72],[s*0.25,1,-0.9]); } lamp('flood_stern','flood',[0,-26.98,7.30],[0,-1,-1]); buoy([-3.0,-17.76,5.95],[0,1,0]); buoy([3.0,-17.76,5.95],[0,1,0]); buoy([-2.6,-26.64,8.1],[0,-1,0]); add(cyl([0,-29.95,5.45],[0,-29.95,5.45],0.01,0.01,3,'iron',0,{caps:0}).slice(0,0));
  at('hull','fit'); lamp('stern','stern',[0,-30.18,6.34],[0,-1,0]); add(box(-0.10,0.10,-29.98,-29.84,6.0,6.40,'iron',{bt:0.5}));
  // the front handrail, pipes and a ladder on the walls
  at('house','fit'); ladderV(-2.75,-17.8,DECK+0.1,z1-0.1,[0,1]); for(const s of [-1,1]){ for(const [a,b] of [[-25.9,-22.0],[-21.6,-18.2]]){ add(tube([s*3.84,a,5.95],[s*3.84,b,5.95],0.03,'steel',0.3)); for(const y of [a+0.1,(a+b)/2,b-0.1]) add(tube([s*3.75,y,5.95],[s*3.84,y,5.95],0.025,'steel',0)); } add(box(s>0?3.75:-3.95,s>0?3.95:-3.75,-21.75,-21.25,6.15,6.95,'safe',{bot:1,bt:0.6})); add(cyl([s*3.86,-26.2,DECK],[s*3.86,-26.2,7.4],0.07,0.07,6,'house',-0.5,{caps:0})); }
  // ---- cargo gear: the blue crane at the house front, the derrick on the foremast ----
  at('rigging','rig'); pedestal('main',1.2,-16.2,DECK,8.45,0.46); 
  gear({ id:'crane', style:'crane', x:1.2, y:-16.2, z:9.15, heel:0.55, len:18.4, w:0.62, cab:[0.75,0.85,0.70], stow:[8.6,-5.0], lift:34, work:[78,46], hook:4.2, stowDrop:0.9, lmin:3, lmax:82, serves:['hold_1'], note:'the blue deck crane: stowed forward along the starboard coaming, working out over the starboard side. She must be lifted before the after covers move under her' });
  crutch(null,3.72,-0.9,DECK,7.38); const MY=19.0; at('rigging','rig'); mastTube(0,MY,DECK,14.6,0.26,0.20); mastTube(0,MY,14.6,19.0,0.18,0.09); ob('main',-0.3,0.3,MY-0.3,MY+0.3); add(beam([-1.9,MY,16.6],[1.9,MY,16.6],0.14,0.18,'house',0.3)); add(box(-0.42,0.42,MY-0.55,MY+0.35,10.1,10.4,'gear',{bt:0.6,bot:1})); add(box(-0.7,0.7,MY-0.1,MY+0.65,13.7,13.82,'house',{bt:0.6,bot:1})); ladderV(0.24,MY,6.6,16.4,[1,0]);
  for(const s of [-1,1]){ add(tube([s*1.8,MY,16.6],[s*4.45,20.6,7.3],0.028,'steel',0.2)); add(tube([s*0.1,MY,17.9],[s*4.2,23.4,7.35],0.028,'steel',0)); add(tube([s*1.8,MY,16.6],[s*0.1,MY,18.5],0.024,'steel',0)); } add(tube([0,MY+0.1,18.5],[0,30.5,7.0],0.03,'steel',0.2));
  at('main_deck','fit'); winch('main',-1.65,18.95,DECK,{ w:0.34, r:0.26 }); locker('main',-3.75,-2.75,18.76,19.32,DECK,0.8); at('rigging','rig');
  gear({ id:'derrick', style:'derrick', x:0, y:MY-0.35, z:10.55, heel:0.45, len:18.3, w:0.42, stow:[191.8,-9.2], lift:34, work:[258,44], hook:4.5, stowDrop:0.4, lmin:4, lmax:80, serves:['hold_1'], top:[[0,MY-0.05,18.3]], note:'the foremast derrick: stowed aft along the port coaming, working out over the port side. The covers stand on edge under its heel when the hold is open' });
  crutch(null,-3.72,1.6,DECK,7.55);
  lamp('mast','mast',[0,MY+0.55,14.15],[0,1,0]); lamp('flood_hold','flood',[0,MY-0.55,13.2],[0,-1,-0.8]); add(beam([0,MY,13.35],[0,MY-0.3,13.3],0.12,0.12,'iron',0)); add(beam([0,MY,14.1],[0,MY+0.3,14.12],0.12,0.12,'iron',0));
  gangway('gangway',1,-15.6,DECK,6.4);
  boarding('boarding_port',-1,-16.75,DECK,'main'); boarding('boarding_star',1,-16.75,DECK,'main'); pushPad(-1,-22,-19); pushPad(1,-22,-19); pushPad(-1,13,16); pushPad(1,13,16);
  // ---- the rooms ----
  level('below',{ z0:2.35, zt:4.80, of:'the deck plate under the house: the crew’s cabins and the engine room' });
  room('passage','the cabin passage',-0.50,0.50,-20.90,-16.10); room('stair_lobby','the stair lobby',-0.50,1.70,-24.20,-21.00); gapY('lobby_way',-0.42,0.42,-20.95);
  [[-20.90+0,-18.55],[-18.45,-16.10]].forEach(([a,b],i)=>{ for(const s of [-1,1]){ const id=(s<0?'cabin_port_':'cabin_star_')+(i+1); room(id,'a cabin for two',s<0?-3.90:0.60,s<0?-0.60:3.90,a,b,{ floor:'rm_carpet' }); gapX(id+'_way',(a+b)/2-0.40,(a+b)/2+0.40,s*0.55); const x0=s<0?-3.88:1.64, x1=s<0?-1.64:3.88; fx('bunk',x0,x1,a+0.02,a+0.78,'n'); fx('bunk',x0,x1,b-0.78,b-0.02,'s',{ q:'rm_seat' }); for(const [p,q,f] of [[a+0.02,a+0.52,'n'],[b-0.52,b-0.02,'s']]) fx('locker',s<0?-1.58:1.04,s<0?-1.04:1.58,p,q,f,{act:0}); } });
  room('cabin_port_3','a cabin for two',-3.90,-0.60,-24.20,-21.00,{ floor:'rm_carpet' }); gapX('cabin_port_3_way',-23.0,-22.2,-0.55); fx('bunk',-3.88,-1.64,-24.18,-23.42,'n'); fx('bunk',-3.88,-1.64,-21.78,-21.02,'s',{ q:'rm_seat' }); fx('desk',-3.88,-3.38,-23.1,-22.1,'e'); fx('locker',-1.58,-1.04,-24.18,-23.68,'n',{act:0}); fx('locker',-1.58,-1.04,-21.52,-21.02,'s',{act:0});
  room('laundry','the laundry',1.80,3.90,-24.20,-21.00,{ floor:'rm_tile' }); gapX('laundry_way',-21.75,-21.05,1.75); fx('washer',2.05,2.65,-24.18,-23.56,'n'); fx('washer',2.70,3.30,-24.18,-23.56,'n'); fx('shelf',3.55,3.88,-23.1,-22.0,'w'); fx('counter',1.82,2.35,-23.3,-22.3,'e',{sink:1});
  room('engine_room','the engine room',-3.70,3.70,-28.00,-24.30,{ floor:'rm_steel' }); gapY('engine_way',-0.40,0.40,-24.25); fx('engine',-0.80,0.80,-27.70,-25.05,'e',{ up:2.4, shaft:0.25 }); fx('genset',2.35,3.35,-27.6,-25.6,'w'); fx('board',-3.68,-3.33,-26.9,-24.9,'e'); fx('workbench',-3.0,-1.7,-27.98,-27.4,'n'); fx('tank',1.75,2.35,-24.95,-24.35,'s',{act:0});
  level('house',{ z0:5.02, zt:7.45, of:'the closed storey over the house' });
  room('hall','the stair hall',-1.75,1.75,-26.52,-21.00); room('entry','the entry from the deck',-1.80,-0.70,-20.90,-17.88); room('office','the cargo office',-3.67,-1.90,-20.90,-17.88,{ floor:'rm_carpet' }); room('mess','the mess',-0.60,3.67,-20.90,-17.88); room('galley','the galley',-3.67,-1.85,-23.95,-21.00,{ floor:'rm_tile' }); room('stores','the cold and dry stores',-3.67,-1.85,-26.52,-24.05,{ floor:'rm_tile' }); room('wash_1','the forward washroom',1.85,3.67,-23.70,-21.00,{ floor:'rm_tile' }); room('wash_2','the after washroom',1.85,3.67,-26.52,-23.80,{ floor:'rm_tile' });
  gapY('entry_way',-1.65,-0.85,-20.95); gapX('office_way',-19.9,-19.1,-1.85); gapX('mess_way',-20.75,-19.95,-0.65); gapX('galley_way',-21.85,-21.05,-1.80); gapX('stores_way',-25.7,-24.9,-1.80); gapX('wash_1_way',-21.85,-21.05,1.80); gapX('wash_2_way',-25.7,-24.9,1.80); gapY('galley_stores',-2.75,-1.97,-24.0);
  fx('table',0.35,3.20,-19.45,-18.65,'s',{ seats:10 }); fx('bench',0.35,3.20,-18.36,-17.90,'s'); fx('bench',0.35,3.20,-20.02,-19.60,'n'); fx('desk',-3.65,-3.05,-19.6,-18.3,'e'); fx('chair',-2.95,-2.55,-19.15,-18.75,'w'); fx('locker',-3.65,-3.05,-20.88,-20.2,'n',{act:0});
  fx('range',-3.65,-2.95,-22.9,-22.0,'e'); fx('counter',-3.65,-3.05,-23.9,-22.95,'e',{sink:1}); fx('counter',-3.65,-3.05,-21.95,-21.02,'e',{micro:1}); fx('fridge',-3.65,-2.95,-26.5,-25.8,'e'); fx('shelf',-3.65,-3.25,-25.6,-24.1,'e');
  for(const [a,b] of [[-23.70,-21.00],[-26.52,-23.80]]){ fx('shower',2.78,3.65,a+0.02,a+0.92,'w'); fx('wc',3.05,3.65,b-1.55,b-0.95,'w'); fx('basin',3.15,3.65,b-0.60,b-0.10,'w'); }
  level('bridge',{ z0:10.03, zt:12.40, wheel:{ x:0.30, y:-20.52, z:10.82 }, of:'the wheelhouse top' });
  room('wheelhouse','the bridge',-3.17,3.17,-24.82,-19.88,{ floor:'rm_carpet' }); fx('helmchair',0.05,0.55,-21.24,-20.72,'w',{ sy:-20.94, act:0 }); fx('console',-1.55,2.15,-20.42,-19.90,'s',{act:0}); fx('chart',1.95,3.15,-23.6,-22.6,'w'); fx('rods',-3.15,-2.95,-20.9,-20.1,'e'); fx('sofa',-3.15,-2.55,-24.75,-23.1,'e'); fx('locker',1.8,3.15,-24.8,-24.35,'n',{act:0}); fx('shelf',2.95,3.15,-20.9,-20.0,'w',{label:'Signal locker'});
  flight('stair_below',0.72,1.62,-24.0,5.02,-21.7,2.35,{ lo:'below', hi:'house', draw:['house','below'], note:'down to the cabins' }); well('house',0.72,1.62,-24.0,-21.7);
  flight('stair_up_1',-1.62,-0.72,-21.7,5.02,-24.0,7.52,{ lo:'house', hi:'house', draw:['house'], note:'up to the half landing in the closed storey' }); LANDS.push({ id:'stair_landing', x0:-1.72, x1:0.42, y0:-24.95, y1:-23.95, z:7.52, draw:['house','bridge'] }); flight('stair_up_2',-0.62,0.28,-24.0,7.52,-21.7,10.03,{ lo:'house', hi:'bridge', draw:['bridge'], note:'from the half landing to the bridge' }); well('bridge',-0.62,0.28,-24.0,-21.7);
  // ---- floors for the walk ----
  const inset=(y,z)=>half(y,z)-TH-R_-(y>-21.5?0.10:0.36); deckArea('main_deck','main',-29.35,BRK-0.12-R_,DECK,(y)=>inset(y,DECK),{ note:'the main deck: the stern deck, the side decks past the house and along the hold' });
  deckArea('focsle_head','fore',BRK+R_+0.02,28.9,{ a0:BRK, a1:30.9, z0:6.30, z1:6.70 },(y)=>half(y,FZ(y))-TH-R_-0.08,{ note:'the forecastle head inside its bulwark' });
  deckArea('boat_deck','boat',-26.65+R_,-25.35,z1,(y)=>3.8-R_-0.05,{ note:'the after end of the boat deck, from the stair to the lifeboat' }); EXCL.push({ id:'boat_deck_sides', of:'area', z:z1, reason:'the boat deck beside and before the closed storey: the bridge stair fills it to port, the lifeboat and its davits to starboard, the liferafts forward.' }); for(const s of [-1,1]) deckArea(s<0?'wing_port':'wing_star','bridge',0,0,10.02,null,{ poly:s<0?rect(-4.93+R_,-23.2+R_,-3.25-R_,-19.87-R_):rect(3.25+R_,-23.2+R_,4.93-R_,-19.87-R_), note:'the bridge wing' });
  ACTS.push({ id:'windlass', action:'anchor', label:'Windlass', prompt:'Let go · weigh', at:[0,24.6,FZ(24.6)+0.6], cand:[[0,23.6],[0.9,23.6]], z:FZ(23.6) },{ id:'hold_1_covers', action:'open_close', label:'Hatch covers', prompt:'Open · shut the hold', at:[0,0,6.4], cand:[[4.2,-14.6],[4.2,-12]], z:DECK, more:{ state:'hold_1' } },{ id:'crane', action:'work', label:'Deck crane', prompt:'Work the crane', at:[1.2,-16.2,8], cand:[[0.1,-16.3],[0.0,-16.6]], z:DECK, more:{ state:'crane' } },{ id:'derrick', action:'work', label:'Derrick winch', prompt:'Work the derrick', at:[-1.65,18.95,5.6], cand:[[0.75,18.94],[1.2,18.94]], z:DECK, more:{ state:'derrick' } },{ id:'gangway', action:'open_close', label:'Gangway', prompt:'Lower · stow', at:[5,-15.6,6], cand:[[4.4,-15.6]], z:DECK, more:{ state:'gangway' } },{ id:'lifeboat', action:'use', label:'Lifeboat', prompt:'Swing out', at:[3.98,-22.1,8.6], cand:[[3.4,-25.7],[3.4,-26.2],[2.5,-26.3]], z:z1, more:{ state:'davit' } });
  const META={ rig:'coastalPacketIsoRig.js', sym:'CoastalPacketIso', hull:'coastal_packet', label:'Coastal packet · 60 m', topZ:12.62, fore:{ z:6.30 }, helm:{ x:0.30, y:-20.94, z:10.54 }, spec:{ gameDraught:5.0, crew:10 },
    cargo:[{ id:'hold_1_aft', kind:'hold', x0:-3.3, x1:3.3, y0:-13.4, y1:0.4, z:2.05, stand:{ x:4.2, y:-7, z:DECK } },{ id:'hold_1_fwd', kind:'hold', x0:-3.3, x1:3.3, y0:0.8, y1:14.6, z:2.05, stand:{ x:4.2, y:7, z:DECK } },{ id:'covers', kind:'deck', x0:-3.3, x1:3.3, y0:-13.2, y1:14.4, z:6.62, stand:{ x:-4.2, y:0, z:DECK } }],
    anchors:{ crane:[{ x:1.2, y:-16.2, z:9.15 }], hold:{ x:0, y:0.5, z:6.62 }, tubs:[{x:-4.25,y:-6,z:DECK},{x:4.25,y:-6,z:DECK},{x:-4.25,y:8,z:DECK},{x:4.25,y:8,z:DECK},{x:-1.5,y:-16.6,z:DECK}], funnel:{ x:0, y:-26.07, z:13.9 } }, named:[{ id:'wing_port', x0:-5.4, x1:-2.9, y0:-23.4, y1:-19 },{ id:'wing_star', x0:2.9, x1:5.4, y0:-23.4, y1:-19 }] };
  const CRANE_=()=>{ const g=PARTS.find(p=>p.id==='crane'); return [{ x:1.2, y:-16.2, z:9.15 },(([x,y,z])=>({ x, y, z }))(g.tip(g.stow[0],g.stow[1]))]; }, pts=(d,o,l)=>l.map(p=>scr(d,o,[p.x,p.y,p.z]));
  finish({ CRANE:CRANE_(), craneMounts:(d,o)=>pts(d,o,CRANE_()), HOLD:META.anchors.hold, hatchMount:(d,o)=>pts(d,o,[META.anchors.hold])[0], TUBS:META.anchors.tubs, tubMounts:(d,o)=>pts(d,o,META.anchors.tubs) });
})(typeof window !== 'undefined' ? window : globalThis);
