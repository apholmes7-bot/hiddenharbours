  const HULL = ['#471a0d','#6a2610','#903414','#b8461a','#d75e26','#ee7c3e','#fb9d63'];  // GRP topsides
  const TUBE = ['#3f180d','#5f2412','#833218','#a8441f','#c65a2b','#dd7644','#ee9464'];  // collar fabric, matte
  const BOOT = ['#12161a','#1b2126','#262e34','#333d44','#434e56'];                      // bottom below the chine
  const RUB  = ['#0d1012','#161a1d','#212830','#2f383f'];                                // D-fender + wear patch
  const SOLEG= ['#2b3237','#3a4348','#4b565b','#5d6a70','#727e83','#8a959a'];            // grey non-skid sole
  const SILV = ['#6e7e85','#93a3a8','#b8c5c8','#dbe4e4','#f2f7f5'];                      // retroreflective tape
  const PAINT= ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // fleet white — radome, cowls
  const ALU  = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];            // arch tube, rails
  const MOTO = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // fleet dark gear
  const GLAS = ['#16333c','#24505a','#3a7680','#5fa3a6','#8fc9c4'];                      // windscreen
  const BLU  = ['#0b1c4a','#123078','#1c4fb4','#3d7ee6','#7db4ff'];                      // beacon lens, blue
  const NRED = ['#3e1610','#5a2218','#7a3022','#96402c','#bd5d45'];                      // port sidelight lens, unlit
  const NGRN = ['#12261a','#183524','#20472f','#2b5b3c','#4c8760'];                      // starboard sidelight lens, unlit
  const AMB  = ['#5a3103','#8f5406','#c8800f','#efb02c','#ffd870'];                      // beacon lens, amber
  const KEY  = '#101a19';

  // dith = ordered-dither weight (1 = full 4x4 Bayer, 0 = round to the nearest ramp step). Painted
  // GRP and the tube fabric are crisp; the non-skid sole keeps grain, where it reads as texture.
  const MATS = {
    hull:{ramp:HULL,off:0,dith:0},   tube:{ramp:TUBE,off:0,dith:0},
    tubed:{ramp:TUBE,off:-1,dith:0}, boot:{ramp:BOOT,off:0,dith:0},
    rub:{ramp:RUB,off:0,dith:0},     liner:{ramp:HULL,off:-1,dith:0},
    sole:{ramp:SOLEG,off:0,dith:0},silv:{ramp:SILV,off:0,dith:0},
    white:{ramp:PAINT,off:0,dith:0}, alu:{ramp:ALU,off:0,dith:0},
    moto:{ramp:MOTO,off:0,dith:0},   blk:{ramp:MOTO,off:-2,dith:0},
    glas:{ramp:GLAS,off:0,dith:0},   blu:{ramp:BLU,off:0,dith:0},
    blulit:{ramp:BLU,off:2,dith:0},  amb:{ramp:AMB,off:0,dith:0},
    amblit:{ramp:AMB,off:2,dith:0},  seat:{ramp:MOTO,off:-1,dith:0},
    navr:{ramp:NRED,off:0,dith:0},   navg:{ramp:NGRN,off:0,dith:0},
  };
