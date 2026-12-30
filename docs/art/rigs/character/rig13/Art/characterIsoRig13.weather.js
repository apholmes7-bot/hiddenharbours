/* Optional rig 12 kit. Install only on a skin bake host after the cast ramps
   and builds. The skeleton, face groups, sockets and pose library stay put. */
(function (R) {
  const P = R.palettes;
  // Shell, folded toque, scarf, works on the water / in the open.
  const wool = {
    aunt_ginny: ['rust','navy','cream'], rose_macisaac: ['wine','cream','rose'],
    basil: ['navy','cream','rust',true], hubert: ['char','wine','cream'],
    hector_bernard: ['drab','char','oil',true], junior_poirier: ['khaki','char','rust',true],
    monique_landry: ['orange','teal','navy',true], eileen_doiron: ['moss','navy','cream'],
    odile_marchand: ['teal','cream','wine'], marguerite_leblanc: ['plum','cream','rose'],
    bernadette_pitre: ['denim','navy','sky'], alban_doucet: ['navy','black','oil',true],
    lionel_cormier: ['slate','rust','cream',true], leo_arsenault: ['navy','rust','sky',true],
    yvette_doiron: ['wine','navy','rust',true], marie_gallant: ['teal','char','cream',true],
    ross_macdonald: ['moss','oil','black',true], raymond_poirier: ['denim','teal','rust',true],
    wendell_arsenault: ['char','rust','cream',true],
    // 13.0: everyone rig 12 left out, in the colours they are known by.
    angus_gillis: ['denim','rust','cream',true], theresa_gillis: ['sky','cream','navy'],
    dougie_macneil: ['char','teal','rust',true], rene_chiasson: ['navy','char','cream',true],
    paul_landry: ['khaki','cream','sky'], claudette_boudreau: ['moss','teal','plum'],
    armand_chiasson: ['char','khaki','orange',true], celeste_bernard: ['khaki','cream','rust',true],
    alma_boudreau: ['char','navy','rust',true], dan_peters: ['slate','khaki','cream',true],
    fernand_comeau: ['char','navy','sky'], gisele_poirier: ['moss','rust','cream'],
    mara_fenwick: ['cream','moss','char'], tobin_rell: ['slate','navy','rust'],
    elsi_brindle: ['denim','cream','rose'], orrin_vale: ['navy','teal','cream'],
    nella_tarn: ['plum','navy','cream'], vey_corren: ['char','moss','khaki'],
    ione_merrow: ['orange','cream','rust'], pell_wickett: ['cream','navy','sky']
  };
  function option(field, table, name, value) {
    if (!value || table[name]) throw Error('Weather kit option: '+name);
    table[name] = value;
    R.OPTIONS[field].push(name);
  }
  function trim(field, table, colour) {
    const name = 'wool_'+colour;
    if (!table[name]) option(field,table,name,P.OUTFITS[colour]);
    return name;
  }
  function coat(name,changes) {
    option('garment',R.GARMENTS,name,Object.assign({},R.GARMENTS.greatcoat,
      { label:name, boot:0.245, cuffMat:'apronD' },changes));
  }
  // Keep the oilcloth and hood trims independent of the winter wool.
  // Shell, toque and scarf. Carry a familiar colour up to the face.
  const winterColours = {
    alban_doucet:['wine','black','oil'], junior_poirier:['denim','char','rust'],
    leo_arsenault:['moss','rust','cream'], lionel_cormier:['navy','rust','oil'],
    marguerite_leblanc:['rose','plum','cream'], marie_gallant:['wine','teal','cream'],
    bernadette_pitre:['denim','navy','oil'], monique_landry:['slate','teal','orange'],
    rose_macisaac:['wine','cream','oil'], ross_macdonald:['moss','oil','cream'],
    yvette_doiron:['wine','navy','sky']
  };
  coat('parka',{coat:0.355});
  coat('floater',{coat:0.395,band:i=>i===2?'overD':'over'});

  // The watchcap's top face carries the head weights. Sew a wool bobble
  // onto the crown with the same weights, leaving the face groups alone.
  function bobble(faces,top) {
    const z=top.v[0][2], r=0.062;
    const ring=Array.from({length:6},(_,i)=>[r*Math.cos(i*Math.PI/3),r*Math.sin(i*Math.PI/3),z+0.044]);
    const add=v=>faces.push(Object.assign({},top,{v,mat:'apron',bone:v.map(()=>top.bone[0])}));
    for (let i=0;i<ring.length;i++) {
      const a=ring[i], b=ring[(i+1)%ring.length];
      add([a,b,[0,0,z+0.106]]);
      add([b,a,[0,0,z-0.018]]);
    }
  }

  // Expand the garment in bind space. Scale the sleeves and mitts about
  // their own joints so the hands still meet the tools in the pose library.
  function lined(B) {
    const faces = B.mesh.faces;
    const top = faces.find(f=>f.part==='hat' && f.v.length===8);
    const crown = top.v[0][2];
    let end;
    for (const f of faces) {
      if (f.part==='hat') {
        const cuff=f.mat==='hatL' || f.mat==='hatD';
        const scale=cuff ? 1.14 : 1.055;
        f.v=f.v.map(([x,y,z])=>[x*scale,y*scale,z+Math.max(0,z-crown+0.09)*0.48]);
        if (cuff) f.mat='apron';
      } else if (/^(hand|upper|fore)_/.test(f.part)) {
        const [x0,,z0]=B.sk.bones[f.bone[0][0][0]].p;
        const mitt=f.part.startsWith('hand_');
        // Pad the outer edge of the mitten, keeping the grip side in place.
        const scale=mitt ? 1.72 : 1.5;
        const pad=mitt ? Math.sign(x0)*0.016 : 0;
        f.v=f.v.map(([x,y,z])=>[x0+(x-x0)*scale+pad,y*scale,mitt ? z0+(z-z0)*1.12 : z]);
        // 13.0: a padded sleeve is half as wide again but ended where the thin one did, so a bent arm showed the ground through
        // the back of the elbow. The upper sleeve reaches past the joint behind and outside, inside the lower one when straight.
        if (f.part.startsWith('upper_')) {
          const [,,elbow]=B.sk.bones[f.bone[0][0][0]+1].p;
          f.v=f.v.map(([x,y,z])=>[x,y,z>elbow+0.03 ? z : z-(y<-0.02 ? 0.05 : y>0.02 ? 0 : (x-x0)*x0>0 ? 0.05 : 0.02)]);
        }
        if (mitt || f.mat==='apronD') { f.mat='apron'; f.b=mitt ? 1 : 0; }
      } else if (f.part==='skirt') {
        // The greatcoat already flares below the waist. Leave room for
        // the hands at rest instead of carrying the shoulder padding down.
        f.v=f.v.map(([x,y,z])=>[x,y*1.08,z]);
      } else if (/^(torso|jacket|lapel)$/.test(f.part)) {
        f.v=f.v.map(([x,y,z])=>{
          const fill=Math.max(0,Math.min(1,(z-B.D.shZ+B.D.upper)/B.D.upper));
          return [x*(1.02+0.17*fill),y*(1.08+0.13*fill),z];
        });
      } else if (/^boot_/.test(f.part)) {
        if (f.mat==='bootL') f.mat='apronD';
        f.v=f.v.map(([x,y,z])=>[x,y*1.12,z]);
      } else if (f.part==='collar') {
        // The scarf has a full neck ring and two chest panels. Let one
        // matching tail hang over the shoulder blade, clear of the hair.
        if (f.db) {
          f.v=f.v.map(([x,y,z])=>[x*1.6,y*1.26,z]);
          if (f.v[0][0]>0) end=f;
        } else {
          f.v=f.v.map(([x,y,z])=>[x*1.68,y*1.66,z]);
        }
      }
    }
    const back=end.v.map(([x,,z])=>[x,-0.134*B.D.td,z]).reverse();
    const extra=[Object.assign({},end,{v:back,bone:end.bone.slice().reverse()})];
    bobble(extra,top);
    // Rig 12 keeps all expression faces contiguous at the end of the mesh.
    const groups=Object.values(B.mesh.groups);
    faces.splice(Math.min(...groups.map(g=>g[0])),0,...extra);
    for (const group of groups) group[0]+=extra.length;
  }
  // Long rubber bib and storm collar, with a high-contrast yoke. Keep a
  // workman's own colours at the cuffs and throat under the oilcloth.
  coat('slicker',{coat:0.49,collar:'stand',collarMat:'apron',band:i=>i===2?'apron':'over'});
  coat('mac',{coat:0.435,collar:'stand',collarMat:'apron'});
  // 13.0: eighteen people own the yellow slicker. From behind they were one person, so the slicker has four backs: a belt, a deep yoke,
  // crossed straps and a trimmed hem, dealt round so that no two people of one wharf share a back and a trim colour.
  const BACKS=[['belt','apron','brass'],['yoke','apron'],['cross','apron'],['vent','apron']];
  BACKS.forEach((k,i)=>coat('slicker_'+k[0],{coat:0.49,collar:'stand',collarMat:'apron',band:j=>j===(k[0]==='vent'?0:2)?'apron':'over',back:[k]}));
  const olive = ['hector_bernard','alban_doucet','marie_gallant','junior_poirier'];
  const workers = Object.keys(wool).filter(k=>wool[k][3]);
  const sets = {
    rain(shell,knit,scarf,work,key) {
      const oil = olive.indexOf(key)>=0 ? 'drab' : 'oil';
      return { garment:work?'slicker_'+BACKS[workers.indexOf(key)%4][0]:'mac', footwear:'rubber',outfit:work?oil:shell,
        hat:work?'souwester':'hood', hatCol:trim('hatCol',P.HATCOLS,work?oil:knit),
        apronCol:trim('apronCol',P.APRONS,work?shell:scarf) };
    },
    winter(shell,knit,scarf,work,key) {
      if (winterColours[key]) [shell,knit,scarf]=winterColours[key];
      return { garment:work?'floater':'parka', footwear:work?'rubber':'work', outfit:shell, hat:'watchcap',
        hatCol:trim('hatCol',P.HATCOLS,knit), apronCol:trim('apronCol',P.APRONS,scarf) };
    }
  };
  R.dressForWeather = function (key,weather) {
    const b=R.BUILDS[key];
    if (!wool[key] || !b) throw Error('No weather colours or build for '+key);
    Object.assign(b,sets[weather](wool[key][0],wool[key][1],wool[key][2],!!wool[key][3],key),{bottom:'trousers'});
    R.clearCache();
    const B=R.buildOf(key);
    if (B.b.garment!==b.garment) throw Error('Unrecognised garment '+b.garment);
    if (weather==='winter') lined(B);
  };
})(CharacterIso13);
