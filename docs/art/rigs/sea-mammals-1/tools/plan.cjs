'use strict';
/* What is baked, for every animal: which states share a sheet, which looks each sheet has, and the height scale. */
const ANIMALS = {
  greySeal: { rig: 'greySealRig.js', global: 'GreySealIso', stem: 'GreySeal', height: { zero: -1.0, range: 2.0 }, sheets: [
    { name: 'rock', anims: ['rest', 'alert', 'slide', 'haulout'], coats: { dry: 'pale_dry', wet: 'pale_wet' }, looks: ['above', 'height', 'under'], underCoat: 'pale_wet', underAnims: ['slide', 'haulout'] },
    { name: 'water', anims: ['swim', 'dive'], coats: { wet: 'pale_wet' }, looks: ['above', 'height', 'under'] },
    { name: 'coats', anims: ['rest', 'alert', 'slide', 'haulout'], coats: { brown_dry: 'brown_dry', brown_wet: 'brown_wet', dark_dry: 'dark_dry', dark_wet: 'dark_wet' }, looks: ['above'], sameCellAs: 'rock' },
    { name: 'coats_water', anims: ['swim', 'dive'], coats: { brown_wet: 'brown_wet', dark_wet: 'dark_wet' }, looks: ['above'], sameCellAs: 'water' }] },
  harbourPorpoise: { rig: 'harbourPorpoiseRig.js', global: 'HarbourPorpoiseIso', stem: 'HarbourPorpoise', height: { zero: -1.0, range: 1.6 }, sheets: [
    { name: 'surface', anims: ['roll', 'dive'], looks: ['above', 'height', 'under'] },
    { name: 'swim', anims: ['travel', 'veer_left', 'veer_right'], looks: ['under', 'deep'] }] },
  pilotWhale: { rig: 'pilotWhaleRig.js', global: 'PilotWhaleIso', stem: 'PilotWhale', height: { zero: -1.2, range: 3.0 }, drop: -1.0, underDrop: -3.4, sheets: [
    { name: 'roll', anims: ['roll'], looks: ['above', 'height', 'under'] }, { name: 'dive', anims: ['dive'], looks: ['above', 'height', 'under'] },
    { name: 'log', anims: ['log'], looks: ['above', 'height', 'under'] }, { name: 'spyhop', anims: ['spyhop'], looks: ['above', 'height', 'under'] },
    { name: 'swim', anims: ['travel', 'veer_left', 'veer_right'], looks: ['under', 'deep'] }] },
  minkeWhale: { rig: 'minkeWhaleRig.js', global: 'MinkeWhaleIso', stem: 'MinkeWhale', height: { zero: -1.2, range: 3.0 }, drop: -1.0, underDrop: -3.4, sheets: [
    { name: 'rise', anims: ['rise'], looks: ['above', 'height', 'under'] }, { name: 'roll', anims: ['roll'], looks: ['above', 'height', 'under'] }, { name: 'arch', anims: ['arch'], looks: ['above', 'height', 'under'] },
    { name: 'dive', anims: ['dive'], looks: ['under', 'deep'] }, { name: 'travel', anims: ['travel'], looks: ['under', 'deep'] }, { name: 'veer', anims: ['veer_left', 'veer_right'], looks: ['under', 'deep'] }] },
  humpbackWhale: { rig: 'humpbackWhaleRig.js', global: 'HumpbackWhaleIso', stem: 'HumpbackWhale', height: { zero: -1.2, range: 5.6 }, drop: -1.0, underDrop: -3.4, sheets: [
    { name: 'rise', anims: ['rise'], looks: ['above', 'height', 'under'] }, { name: 'roll', anims: ['roll'], looks: ['above', 'height', 'under'] }, { name: 'arch', anims: ['arch'], looks: ['above', 'height', 'under'] }, { name: 'tail_up', anims: ['tail_up'], looks: ['above', 'height', 'under'] },
    { name: 'dive', anims: ['dive'], looks: ['under', 'deep'] }, { name: 'travel', anims: ['travel'], looks: ['under', 'deep'] }, { name: 'veer', anims: ['veer_left', 'veer_right'], looks: ['under', 'deep'] }] },
};
const MAX_SIDE = 4096;
module.exports = { ANIMALS, MAX_SIDE };
