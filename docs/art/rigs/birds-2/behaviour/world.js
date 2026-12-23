'use strict';
/* A STAND-IN WORLD for the tests: the tide exactly as TideModel.cs writes it (amplitude 2.2, phase 1 h, neaps 0.45), and made-up
   weather with calm, rain, fog and gales. In the game these come from its own services, as functions of time. */
const C=require('./core.js'); const { HOUR, unit, id, smooth, lerp, clamp01, seasonOf }=C;
const T={ amplitude:2.2, mean:0, phaseHours:1, periodHours:12.4206, lunarDays:28, neap:0.45 };
function tide(t){ const h=t/HOUR, carrier=Math.sin(Math.PI*2*(h+T.phaseHours)/T.periodHours), env=0.5+0.5*Math.cos(Math.PI*2*h/(T.lunarDays*24/2)); return T.mean+T.amplitude*(T.neap+(1-T.neap)*env)*carrier; }
/* weather: one draw every 6 hours, eased across the last hour. o.calm = always fine; o.wind = a fixed wind [x, y] m/s */
function make(seed,o){ o=o||{}; const P=id('weather'), cell=(t,tag,n)=>unit(seed,P,0,n,0,tag), at=(t,tag,f)=>{ const L=6*HOUR, n=Math.floor(t/L), u=(t-n*L)/L; const a=f(cell(t,tag,n),t), b=f(cell(t,tag,n+1),t+L); return lerp(a,b,smooth((u-0.83)/0.17)); };
  const winter=(t)=>seasonOf(t)===3?0.10:seasonOf(t)===2?0.06:0, storm=(t)=>o.calm?0.1:at(t,1,(u,q)=>u>0.93-winter(q)?0.85:u>0.80-winter(q)?0.5:0.12+u*0.2), fog=(t)=>o.calm?0:at(t,2,u=>u>0.92?1:u>0.86?0.5:0), rain=(t)=>o.calm?0:(cell(t,3,Math.floor(t/(3*HOUR)))>0.80?1:0);
  const wind=(t)=>o.wind?o.wind:(()=>{ const n=Math.floor(t/(6*HOUR)), d=C.DIR[Math.floor(cell(t,4,n)*8)], w=2+storm(t)*14; return [d[0]*w,d[1]*w]; })();
  return { tide, storm, fog, rain, wind, ice:(t)=>seasonOf(t)===3?1:0 }; }
module.exports={ make, tide, T };
