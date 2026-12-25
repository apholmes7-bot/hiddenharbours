'use strict';
/* Inside a sandbox every Math, Float32Array and the like is looked up by asking the outside, each time anew. This gives each sandbox its own fixed names for them when it is made. No drawing changes, only the waiting. */
const vm = require('vm'), was = vm.createContext;
const NAMES = ['Math', 'Object', 'Array', 'Number', 'String', 'Boolean', 'JSON', 'Map', 'Set', 'Uint8Array', 'Uint8ClampedArray', 'Int8Array', 'Uint16Array', 'Int16Array', 'Uint32Array', 'Int32Array', 'Float32Array', 'Float64Array', 'parseInt', 'parseFloat', 'isNaN', 'isFinite'];
if (!was.fast) { vm.createContext = function (o, ...a) { const c = was.call(vm, o, ...a); for (const n of NAMES) if (!(o && Object.prototype.hasOwnProperty.call(o, n) && n !== 'Math')) vm.runInContext(`const ${n} = globalThis.${n};`, c); return c; }; vm.createContext.fast = true; }
