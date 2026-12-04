'use strict';
/* ids.cjs: the stable names and GUIDs of everything the kit writes. A GUID is the md5 of a fixed string per key, so the same
   key always gives the same asset GUID, on every machine and every re-run. */
const crypto = require('crypto');
const md5 = (s) => crypto.createHash('md5').update(s).digest('hex');
const FOLDER = 'Assets/_Project/Data/Characters/VillagerBuilds';
const FIXTURES = 'Assets/Tests/EditMode/Fixtures/DefIdentityAdditions';
const buildGuid = (key) => md5('villager-outfits-kit/build/' + key);
const fixtureMetaGuid = (key) => md5('villager-outfits-kit/fixture/' + key);
const FOLDER_GUID = md5('villager-outfits-kit/folder/VillagerBuilds');
/* the NPC assets' own spelling of the Scots and Acadian surnames (RoseMacIsaac.asset, MargueriteLeBlanc.asset ...) */
const SPELL = { macisaac: 'MacIsaac', leblanc: 'LeBlanc', macneil: 'MacNeil', macdonald: 'MacDonald' };
const pascal = (key) => key.split('_').map((w) => SPELL[w] || w[0].toUpperCase() + w.slice(1)).join('');
const buildId = (key) => 'char_build.' + key;
const buildAsset = (key) => FOLDER + '/' + pascal(key) + 'Build.asset';
module.exports = { md5, FOLDER, FIXTURES, FOLDER_GUID, buildGuid, fixtureMetaGuid, pascal, buildId, buildAsset };
