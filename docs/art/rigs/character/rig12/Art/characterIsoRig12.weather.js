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
    wendell_arsenault: ['char','rust','cream',true]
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
  coat('parka',{coat:0.455});
  coat('floater',{coat:0.515,band:i=>i===2?'apron':'over'});
  // Extend the weighted rings in bind space, before the pose solver.
  function lined(B) {
    const faces = B.mesh.faces;
    const crown = Math.max(...faces.filter(f=>f.part==='hat').map(f=>Math.max(...f.v.map(p=>p[2]))));
    for (const f of faces) {
      if (f.part==='hat') {
        f.v=f.v.map(([x,y,z])=>[x*1.045,y*1.045,z+Math.max(0,z-crown+0.08)*0.65]);
        if (f.mat==='hatL') f.mat='apron';
      } else if (/^hand_/.test(f.part)) {
        const x0=B.sk.bones[f.bone[0][0][0]].p[0];
        f.v=f.v.map(([x,y,z])=>[x0+(x-x0)*1.26,y*1.24,z]);
        f.mat='hatD';
      } else if (/^boot_/.test(f.part)) {
        if (f.mat==='bootL') f.mat='apronD';
        f.v=f.v.map(([x,y,z])=>[x,y*1.12,z]);
      } else if (f.part==='collar') {
        f.v=f.v.map(([x,y,z])=>[x*1.25,y*1.14,z]);
      }
    }
  }
  // Long rubber bib and storm collar, with a high-contrast yoke. Keep a
  // workman's own colours at the cuffs and throat under the oilcloth.
  coat('slicker',{coat:0.49,collar:'stand',collarMat:'apron',band:i=>i===2?'apron':'over'});
  coat('mac',{coat:0.435,collar:'stand',collarMat:'apron'});
  const olive = ['hector_bernard','alban_doucet','marie_gallant','junior_poirier'];
  const sets = {
    rain(shell,knit,scarf,work,key) {
      const oil = olive.indexOf(key)>=0 ? 'drab' : 'oil';
      return { garment:work?'slicker':'mac',outfit:work?oil:shell,
        hat:work?'souwester':'hood', hatCol:trim('hatCol',P.HATCOLS,work?oil:knit),
        apronCol:trim('apronCol',P.APRONS,work?shell:scarf) };
    },
    winter(shell,knit,scarf,work) {
      return { garment:work?'floater':'parka', outfit:shell, hat:'watchcap',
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
})(CharacterIso12);
