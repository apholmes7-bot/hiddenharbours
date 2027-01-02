/* WHAT A SHOP CAN SELL (globalThis.ShopGoods). The rule: only things a player uses. Seven groups; nothing outside them is offered by the editor.
   GROUPS: group -> its kinds of goods. SETS: kind -> the little pictures it is laid out from, [picture, colours] or a piece of home-furniture-1
   { hf, way, w, h } with its size in pixels. ASIDE: kinds drawn before the rule that are not on the list. They are kept and can still be drawn. */
(function (root) {
  'use strict';
  const D = root.ShopFittings.stampDef;
  const GROUPS = {
    food: { name: 'Food', kinds: { bread: 'bread and buns', dry: 'tins, oatcakes, flour, salt', fresh: 'potatoes and fruit', cold: 'milk and butter' } },
    kitchen: { name: 'Kitchen', kinds: { kitchen: 'bowls of chowder, plates, mugs' } },
    fishing: { name: 'Fishing', kinds: { tackle: 'pails of bait, rope, twine, buoys', bait: 'a tub of bait', ice: 'ice', rods: 'rods', pots: 'pots', rope: 'rope', buoys: 'buoys' } },
    hardware: { name: 'Hardware', kinds: { hardware: 'nails, hinges, tools, paint tins', planks: 'planks', glass: 'panes of glass' } },
    home: { name: 'Home', kinds: { furniture: 'furniture', lamps: 'lamps', rugs: 'rugs, rolled', pictures: 'pictures' } },
    clothes: { name: 'Clothes', kinds: { hangers: 'clothes on hangers', folded: 'clothes on a shelf', boots: 'boots on the floor' } },
    second: { name: 'Second-hand', kinds: { finds: 'beach finds', old: 'old furniture' } },
  };
  D('oatcakes', 'sfCrust tvPaper', '.444444./33333333/bcddddcb/23333332/.222222.');
  D('saltBox', 'sfBlue tvWhite', '.44444./3333333/3ddddd3/3d222d3/3ddddd3/3333333/2222222');
  D('milk', 'tvWhite sfBlue', '.cdc./.bcb./.343./34443/34443/34443/34442/23332/.111.');
  D('butter', 'sfYel tvPaper', '..444444./.4444443./444444332/333333322/bcccccccb');
  D('potatoBasket', 'tvOak sfRope', '...cdd..cdd.../..cddddcddddc./.ddddccddddcdd/44444444444444/33233323332333/44444444444444/22222222222222');
  D('appleBasket', 'tvOak sfRed sfYel', '...cdd..CDD.../..cddddCDDDDc./.DDdccddDDccdd/44444444444444/33233323332333/44444444444444/22222222222222');
  D('spuds', 'sfRope', '..344..344../.344443444 3./334433344433/223332233322'.replace(' ', '4'));
  D('apples', 'sfRed', '..34..34..34/.3444344434 4/33433343334 3/22.222.222.2'.replace(/ /g, '4'));
  D('plates', 'tvWhite sfBlue', '.3444444443./c4555555554c/.3333333333./c44444444 44c/..22222222..'.replace(' ', ''));
  D('baitPail', 'sfBlue sfFish', '..cde..de.../.cdddecddde./444444444444/.3333333333./.3344443333./.2222222222./..22222222..');
  D('nailBox', 'sfKraft sfSteel', '.e..e.ee.e./deedeedeede/44444444444/33333333333/33322222333/33333333333/22222222222');
  D('hinges', 'tvBrass tvPaper', 'eeeeeeeeeee/e333353333e/e313353133e/e333353333e/edddddddddе/e333353333e/e313353133e/ddddddddddd'.replace('е', 'e'));
  D('hammer', 'tvOak sfSteel', '..........cee./4444444444ddd./3333333333dccb/..........bb..');
  D('handsaw', 'tvOak sfSteel', '.44............../4444eeeeeeeeee.../4..4dddddddddddd./3443ccccccccccccc/.33.b.b.b.b.b.b.b');
  D('shell', 'sfFlesh sfCream', '...444.../.4e4e4e4./4e44e44e4/34e4e4e43/.344e443./...333...');
  D('driftwood', 'hfDrift', '...........44.../.44....33344444./4443344433333343/.333333322222333/...222......22..');
  D('glassFloat', 'tvGlassG', '..3444../.344554./33445543/23344433/22333332/.222222./..1111..');
  D('seaGlass', 'tvWhite sfGreen sfSkyW', '.444444./.3dddd3./3DDDddd3/3DDDccc3/3cccDDD3/3cddDDC3/.222222.');
  const lamp = (hf, way) => ({ hf, way, w: hf === 'oilLamp' ? 8 : 11, h: hf === 'oilLamp' ? 9 : 12 });
  const SETS = {
    bread: { gap: 0, of: [['loaf'], ['bun'], ['boule'], ['baguettes'], ['bun'], ['loaf']] }, dry: { gap: 1, of: [['tin', ['sfGreen']], ['flour'], ['oatcakes'], ['saltBox'], ['tin', ['sfRed']], ['oatcakes']] },
    fresh: { gap: 1, of: [['potatoBasket'], ['appleBasket'], ['appleBasket', ['tvOak', 'sfYel', 'sfRed']]] }, cold: { gap: 1, of: [['milk'], ['butter']] },
    kitchen: { gap: 1, of: [['chowder', ['sfBlue']], ['plates'], ['mug', ['sfRed']], ['mug', ['sfTeal']], ['chowder'], ['mug']] },
    tackle: { gap: 1, of: [['baitPail'], ['coil'], ['buoyMini'], ['twine'], ['coil', ['sfBlue']], ['buoyMini', ['sfRed']]] },
    hardware: { gap: 1, of: [['paintCan', ['sfRed']], ['nailBox'], ['hammer'], ['hinges'], ['paintCan', ['sfBlue']], ['handsaw'], ['paintCan', ['sfGreen']]] },
    lamps: { gap: 4, deep: 0.34, of: [lamp('oilLamp', 'blue'), lamp('tableLamp', 'cream'), lamp('oilLamp', 'red'), lamp('tableLamp', 'rose')] },
    folded: { gap: 1, of: [['foldPile'], ['foldPile', ['sfTeal', 'sfCream', 'sfNavy']], ['hatA'], ['foldPile', ['sfYel', 'sfBlue', 'sfGreen']], ['hatA', ['sfRed']]] },
    finds: { gap: 1, of: [['shell'], ['glassFloat'], ['seaGlass'], ['driftwood'], ['glassFloat', ['tvGlassC']], ['brassLamp'], ['compass']] },
  };
  const ASIDE = { fish: { name: 'fresh fish', gap: -4, of: [['fishA'], ['mussels'], ['fishB'], ['crabF'], ['fishA'], ['lobF']] }, jars: { name: 'sweets, preserves and bottles', gap: 1, of: [['jar'], ['tin'], ['flour'], ['jar'], ['bottle'], ['sweetJar']] }, mixed: { name: 'tools, lanterns and floats together', gap: 1, of: [['paintCan', ['sfRed']], ['coil'], ['lantern'], ['twine'], ['paintCan', ['sfBlue']], ['tacklebox'], ['float']] } };
  const groupOf = (kind) => Object.keys(GROUPS).find((g) => GROUPS[g].kinds[kind]) || null;
  root.ShopGoods = { GROUPS, SETS, ASIDE, groupOf };
})(typeof globalThis !== 'undefined' ? globalThis : this);
