  const BUILDS = {
    hurricane: { id:'hurricane', name:'7.3 m Hurricane', L:7.00, kb:1.00, kz:1.00,
                 archZ:2.34, seats:4, engines:2, davit:false, loa:7.28,
                 note:'four jockey seats, full arch, twin outboards' },
    frc:       { id:'frc',       name:'6.5 m FRC',       L:6.40, kb:0.93, kz:0.96,
                 archZ:2.06, seats:0, engines:1, davit:true,  loa:6.66,
                 note:'bench, open aft deck for a casualty, davit lifting eye, single outboard' },
  };
  const DEFAULT_BUILD = 'hurricane';
  const buildOf = (o)=>BUILDS[(o&&o.build)||DEFAULT_BUILD] || BUILDS[DEFAULT_BUILD];

  // ---- offsets table: transom(0) -> stem(8). [sheerHalf, chineHalf, chineZ, sheerZ, keelZ] (m) ----
  // Warped deep-V: 18deg deadrise at the transom opening to 34deg forward, hard chine with a spray
  // rail all the way. Authored for the hurricane; kb/kz scale it for the FRC.
  const T = [
    [1.10, 1.06, 0.38, 0.72, 0.02],   // transom — sheerZ 0.72 IS skiffMotorRig's clamp height
    [1.14, 1.09, 0.42, 0.74, 0.00],
    [1.16, 1.10, 0.47, 0.76, 0.00],
    [1.15, 1.08, 0.53, 0.78, 0.00],
    [1.11, 1.01, 0.60, 0.81, 0.01],
    [1.03, 0.90, 0.68, 0.85, 0.05],
    [0.89, 0.73, 0.77, 0.90, 0.14],
    [0.64, 0.47, 0.88, 0.97, 0.32],
    [0.09, 0.05, 0.99, 1.06, 0.62],   // raked stem
  ];
