// l and w are the body rails, excluding tongue, lamps and outboard wheels.
const {tow}=require('./sources.cjs'), {fit,cradle}=require('./cradle.cjs')
const pickup=['dually','m350','m3500','m2500'], local=[...pickup,'high','tractor']
const models={}
function model(family,label,draw,mates,rows){
  const specs={}
  for(const [name,l,w,deck,radius,n,tare,payload,extra={}] of rows){
    const semi=mates==='semi', key=family+'_'+name
    const s={family,label,id:'vehiclemesh.trailer_'+key,l,w,deck,radius,tare,payload,semi,...extra}
    s.pin=l/2+(semi?-.9:s.boat?1.72:family==='atv'?.88:1.38)
    s.under=s.boat?.495:deck-.12
    // Wide bodies carry their wheels between the outer rub rail and frame.
    if(!semi&&w+1.2*radius+.18>2.56)s.inboard=true
    s.tyre=radius*.6
    s.track=semi?.9:s.inboard?w/2-.19:w/2+s.tyre/2+.04
    const centre=semi?-l/2+(n===1?1.52:2.04):-.125*s.pin
    s.axles=Array.from({length:n},(_,i)=>centre+((n-1)/2-i)*(2*radius+.19))
    s.mates=(semi?['aero','classic']:mates).map(key=>{
      const {type,pos}=tow(key)
      return {key,type,z:pos[2]}
    })
    s.removable=!!s.boat||!!s.tank
    if(s.boat)s.cradle=fit(s)
    if(family==='trap'){
      const {recipe,stackHeight}=require('./pots.cjs')
      s.pots=recipe(n)
      s.clear=stackHeight(s.pots.high)+.04
    }
    const span=Math.ceil((Math.max(s.pin,l/2+2.7)+.8)*32/16)*16
    s.cell={W:2*span,H:Math.ceil((span*1.3+176)/16)*16,pivot:{x:span,y:Math.ceil(span*.65)+161},defaultElev:40}
    specs[key]=s
  }
  models[family]={label,draw,specs}
}
model('bunk','Bunk trailer',cradle,local,[
  ['dory',4.55,1.84,.76,.29,1,245,650,{boat:'dory'}],
  ['punt',5.24,1.88,.76,.30,1,315,900,{boat:'punt'}]
])
model('roller','Roller trailer',cradle,local,[
  ['oyster',5.56,2.22,.82,.32,1,390,900,{boat:'oyster'}],
  ['sport',7.42,2.44,.86,.34,2,525,1600,{boat:'sport'}]
])
model('tandem','Deep V tandem',cradle,pickup,[
  ['bowrider',5.76,2.44,.91,.36,2,535,1800,{boat:'bowrider'}],
  ['go_fast',11.98,2.42,.96,.40,2,1210,5100,{boat:'fast'}]
])
const light=require('./light.cjs')
model('utility','Drop side utility',light.utility,local,[
  ['short',2.84,1.68,.68,.285,1,295,750,{sideHeight:.455}],
  ['long',3.98,1.94,.72,.30,1,385,1220,{sideHeight:.51}]
])
model('hauler','Car hauler',light.hauler,pickup,[
  ['short',4.4,2.1,.765,.31,2,620,2140],
  ['long',5.42,2.28,.78,.32,2,780,2950]
])
model('enclosed','Enclosed cargo',light.enclosed,[...pickup,'high'],[
  ['short',4.12,2.15,.71,.285,2,880,1980,{cover:'enclosed',clear:2.02,job:'movers'}],
  ['long',5.36,2.31,.73,.295,2,1130,2520,{cover:'enclosed',clear:2.16,job:'movers'}]
])
model('dump','Tipper',light.dump,local,[
  ['short',2.85,1.91,.82,.31,1,720,1580,{sideHeight:.69}],
  ['long',3.95,2.15,.86,.33,2,1030,3130,{sideHeight:.79}]
])
model('trap','Lobster pot carrier',light.trap,local,[
  ['short',3.86,2.52,.91,.31,1,590,1420,{inboard:true,job:'fish'}],
  ['long',5.32,2.52,.96,.335,2,845,2240,{inboard:true,job:'fish'}]
])
const tank=require('./tanks.cjs')
model('tank','Service tank',tank,local,[
  ['750',2.96,1.66,.74,.31,1,430,975,{tank:750,R:.445,job:'fuel'}],
  ['1800',3.91,1.96,.82,.34,2,760,2120,{tank:1800,R:.56,job:'fuel'}]
])
const freight=require('./freight.cjs')
model('dry_van','Dry van',freight.van,'semi',[
  ['28',8.53,2.44,1.30,.5,1,4100,9500,{cover:'enclosed',clear:2.62,job:'movers'}],
  ['53',16.15,2.44,1.30,.5,2,6550,20800,{cover:'enclosed',clear:2.62,job:'movers'}]
])
model('reefer','Refrigerated van',freight.van,'semi',[
  ['36',10.97,2.44,1.34,.5,2,6450,16000,{cover:'refrigerated',clear:2.53,job:'fish'}],
  ['48',14.63,2.44,1.34,.5,2,7760,20900,{cover:'refrigerated',clear:2.53,job:'fish'}]
])
model('flatbed','Freight flatbed',freight.deck,'semi',[
  ['36',10.97,2.44,1.31,.5,2,4580,19000,{job:'supply'}],
  ['48',14.63,2.44,1.31,.5,2,5640,22800,{job:'supply'}]
])
model('step_deck','Step deck',freight.deck,'semi',[
  ['40',12.19,2.44,.995,.39,2,5500,19600,{step:3.48,job:'supply'}],
  ['48',14.63,2.44,.995,.39,2,6250,21800,{step:3.48,job:'supply'}]
])
model('curtain','Curtain side',freight.van,'semi',[
  ['36',10.97,2.44,1.3,.5,2,5290,17100,{cover:'enclosed',clear:2.62,job:'chandler'}],
  ['48',14.63,2.44,1.3,.5,2,6440,21200,{cover:'enclosed',clear:2.62,job:'chandler'}]
])
model('tanker','Bulk liquid tanker',tank,'semi',[
  ['16000',9.58,2.44,1.31,.50,2,5790,17000,{tank:16000,R:.89,job:'fuel'}],
  ['22000',12.18,2.44,1.31,.50,2,7020,23100,{tank:22000,R:.93,job:'fuel'}]
])
model('live_fish','Live fish and tote carrier',freight.deck,'semi',[
  ['28',8.53,2.44,1.31,.5,1,4350,9750,{job:'fish'}],
  ['40',12.19,2.44,1.31,.5,2,5920,18900,{job:'fish'}]
])
const yard=require('./yard.cjs')
model('wagon','Farm wagon',yard.wagon,['tractor'],[
  ['single',3.12,2.08,1.045,.39,1,670,1470,{inboard:true,sideHeight:1.09,job:'supply'}],
  ['tandem',4.36,2.34,1.08,.4,2,1090,3100,{inboard:true,sideHeight:1.09,job:'supply'}]
])
model('atv','Quad tub',yard.tub,['quad','tractor'],[
  ['short',1.58,1.26,.52,.216,1,93,225,{sideHeight:.345}],
  ['long',1.92,1.32,.57,.235,1,118,340,{sideHeight:.42}]
])
module.exports=models
