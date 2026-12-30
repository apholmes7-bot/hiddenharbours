  // ---- poses -----------------------------------------------------------------------------------
  // Wide tubes make her stiff in roll and light in pitch — the opposite of the dory's signature.
  const ROCK = { frames: 8, rollA: 2.4, pitchA: 2.6, heaveA: 1.5, period: 2.4 };
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2),
             heave: ROCK.heaveA*Math.sin(a), yaw: 0 };
  }
  // planing trim: bow climbs through the hump around t=0.45, then settles as she gets on top of it
  const PLANE = { frames: 6, humpAt: 0.45, humpPitch: 11.5, cruisePitch: 6.6, lift: 9 };
  function planeMotion(t){
    t = Math.max(0, Math.min(1, t));
    const hump = Math.sin(Math.PI*Math.min(1, t/PLANE.humpAt)) * (t<PLANE.humpAt ? 1 : Math.max(0,1-(t-PLANE.humpAt)/(1-PLANE.humpAt)));
    const pitch = PLANE.cruisePitch*t + (PLANE.humpPitch-PLANE.cruisePitch)*hump;
    return { roll: 0, pitch, heave: PLANE.lift*t*t - 3.2*t*(1-t), yaw: 0 };
  }
  // hard-over: she banks INTO the turn and the bow yaws inside the track — set-and-drift made visible
  const TURN = { maxRoll: 13.5, maxYaw: 8.5, pitch: 5.6, heave: 4 };
  function turnMotion(s){
    s = Math.max(-1, Math.min(1, s||0));
    return { roll: s*TURN.maxRoll, pitch: TURN.pitch, heave: TURN.heave, yaw: -s*TURN.maxYaw };
  }
  const posesAdd = (a,b)=>({ roll:(a.roll||0)+(b.roll||0), pitch:(a.pitch||0)+(b.pitch||0),
                             heave:(a.heave||0)+(b.heave||0), yaw:(a.yaw||0)+(b.yaw||0) });
