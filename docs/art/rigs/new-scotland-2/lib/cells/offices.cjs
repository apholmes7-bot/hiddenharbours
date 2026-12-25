'use strict';
/* The cells of office street: seven fronts above the harbour, the time ball at rest, on its way and at the top, and the street's small boards. */
const { piece } = require('../build.cjs');
/* a light's own name says how it burns: win:7 full, dim:7 low, win:off7 not at all */
const glass = (nm) => /off/.test(nm) ? 'off' : /^dim/.test(nm) ? 'dim' : 'on';
const mk = (kind, opts, storeys, o) => (name) => piece(name, kind, opts || {}, Object.assign({ storeys: storeys || [], glass, lampKind: 'wall lamp' }, o));
/* the ball is hauled up every day: no snow stays on it */ const BARE = { keepBare: /roof\.glass|^ball\./ };
const LIST = {
  n2_customs: mk('n2_customs', {}, [5, 5.2]),
  n2_ship_office_a: mk('n2_ship_office', {}, [4.25, 3.1, 2.8]),
  n2_ship_office_a_late: mk('n2_ship_office', { late: 1 }, [4.25, 3.1, 2.8]),
  n2_charts: mk('n2_charts', {}, [4.5, 2.7]),
  n2_ship_office_b: mk('n2_ship_corner', {}, [4.4, 2.7, 2.7]),
  n2_telegraph: mk('n2_telegraph', {}, [4.6, 2.3]),
  n2_seamens_bank: mk('n2_seamens_bank', {}, [4.6, 2.4]),
  n2_time_ball: mk('n2_time_tower', { up: 0 }, [4.1, 3.1, 3], BARE),
  n2_time_ball_down: mk('n2_time_tower', { up: 0 }, [4.1, 3.1, 3], BARE),
  n2_time_ball_half: mk('n2_time_tower', { up: .5 }, [4.1, 3.1, 3], BARE),
  n2_time_ball_up: mk('n2_time_tower', { up: 1 }, [4.1, 3.1, 3], BARE),
  n2_brass_board: mk('n2_brass_board'), n2_barometer: mk('n2_barometer'), n2_tide_board: mk('n2_tide_board'),
};
module.exports = { list: () => Object.keys(LIST), make: (name) => LIST[name](name) };
