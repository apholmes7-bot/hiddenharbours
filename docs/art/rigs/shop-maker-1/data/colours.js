/* The building maker's wall, trim, door and roof colours (pull request 2045, docs/art/rigs/building-maker-1/buildingMaker.js), copied by value and
   prefixed bm, so that a rented shop and a building of the player's own come out of one paint box. Roofs leave out its darkest step.
   Once that kit is on main this file may read them from there. */
(function (root) {
  'use strict';
  const q = (s) => s.split(',').map((c) => '#' + c), R = {
    bmWChalk: q('74756f,8a8b84,a09f98,b4b4ac,c6c6bd,d6d6cd'),
    bmWCream: q('78715d,8e866f,a49b82,b9b096,ccc3aa,dcd4bd'),
    bmClapY: q('7a6a3a,95824a,af9b5d,c7b373,dacb8e,e9dcaa'),
    bmClapR: q('3e1210,561915,6f221b,882d22,9e3b2d,b14c3b'),
    bmClapG: q('38463a,475848,586b58,6a7f69,7e937c,94a891'),
    bmClapB: q('2f3e4a,3c4f5d,4b6171,5c7586,708a9b,87a0b0'),
    bmClapT: q('163a3c,1f4c4e,2a6062,377577,478a8b,5b9f9f'),
    bmWBrown: q('3f3126,4f3e30,604c3b,715a47,826954,937962'),
    bmWSilver: q('4d4a43,5d5951,6e6960,7f7a6f,908a7e,a19b8e'),
    bmBrickD: q('3a1912,4c2218,5f2c1f,743828,894634,9c5642'),
    bmStoneL: q('6d6150,857761,9d8e74,b4a589,c8ba9e,d9cdb3'),
    bmTrimW: q('7f8689,9aa1a3,b4babb,cdd1d0,e2e4e1,f1f1ec'),
    bmTrimC: q('857a5e,9c9072,b2a687,c6ba9c,d6ccb0,e4dbc3'),
    bmTrimO: q('7c7a72,918f86,a6a49a,b9b7ad,cac8be,d8d6cd'),
    bmRed: q('4a0f10,6b1618,8f2022,b02b2c,c9403d,dc5c55'),
    bmNavy: q('121c33,182644,1f3156,283e6a,334d7f,425f95'),
    bmAqua: q('173f4a,1f5462,28697a,348092,4596a8,5cadbd'),
    bmSignG: q('0e3a24,134a2e,195b39,216d45,2b7f52,378f5f'),
    bmButter: q('8f7f45,aa9856,c4b168,d9c77f,e8d999,f3e7b5'),
    bmRfAsphK: q('2b2f33,363a3f,41464b,4c5257,585e63,646a6f'),
    bmRfAsphB: q('3d3531,4a413c,574d47,645952,72665e,80736a'),
    bmRfAsphG: q('333c38,3e4844,4a5550,56625c,636f68,707c75'),
    bmRfCedar: q('4b4945,5a5752,69665f,78746c,87837a,969188'),
    bmRfSeamG: q('273a33,31473f,3c554b,476358,547165,617f73'),
    bmRfTin: q('52595b,61696b,70797a,80888a,90989a,a0a8a9'),
    bmRfSlate: q('2d3540,38414d,434d5a,4f5967,5b6674,687381'),
    bmRfTar: q('282b2c,333637,3e4142,494d4d,555959,626665'),
  };
  Object.assign(root.NmcStores.RAMP, R); root.BuildingColours = R;
})(typeof globalThis !== 'undefined' ? globalThis : this);
