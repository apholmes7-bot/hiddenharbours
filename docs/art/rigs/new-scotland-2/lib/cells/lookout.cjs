'use strict';
/* The look-out's own small piece. */
const { piece } = require('../build.cjs'), LIST = { n2_telescope: () => piece('n2_telescope', 'n2_telescope', {}, { storeys: [], keepBare: /^tube/ }) };
module.exports = { list: () => Object.keys(LIST), make: (name) => LIST[name]() };
