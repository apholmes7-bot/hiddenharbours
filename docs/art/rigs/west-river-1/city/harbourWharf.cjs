'use strict';
const fs=require('fs'),path=require('path'),vm=require('vm');const H=require('./harbourHull.cjs');
const {load,png}=require(path.join(H.RIGS,'nmc-buildings-bake/bake.cjs'));
let _c=null;function ctx(){if(_c)return _c;const c=load();for(const f of ['wharfRig2.geo','wharfRig2.fam','wharfRig2.verbs','wharfRig2','wharfRig2.kit'].map(s=>'nmc-shipyard-kit/'+s).concat(['marinaRig','marinaBoats','marinaKit','nmcWharf','marinaGangway'].map(s=>'nmc-marina-kit/'+s)))vm.runInContext(H.readRig(f+'.js'),c,{filename:f});
  c.NmcWharf.defineHarbours();return _c=c;}
module.exports={ctx,png};
