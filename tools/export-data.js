const {chromium}=require('playwright');const fs=require('fs');(async()=>{const b=await chromium.launch();const p=await b.newPage();const errs=[];p.on('pageerror',e=>errs.push(e.message));
await p.goto('file://'+require('path').resolve(__dirname,'../web/index.html'));await p.waitForTimeout(3000);
const d=await p.evaluate(()=>{const j=o=>JSON.parse(JSON.stringify(o));return {
 cards:j(C), rpg_characters:j(RPG_CH), rpg_skills:j(RPG_SKILLS), passives:{def:j(PAS_DEF),cost:j(PAS_COST),byChar:j(RPG_PAS),levels:j(PAS_LV),levelsByChar:j(PAS_LVS),names:j(PAS_NM)},
 areas:j(RPG_AREAS), world_spots:j(RPG_WSPOT), towns:j(Object.fromEntries(Object.entries(RPG_TOWNS).map(([k,v])=>[k,{nm:v.nm,tabs:v.tabs}]))), difficulty:j(DG_DIFF), floors_by_tier:j(DG_TIER), doors:j(DG_DOOR), door_cards:j(DG_CARD), chest_ranks:j(DG_CRANK),
 equipment:j(Object.fromEntries(Object.entries(RPG_EQ).filter(([k,v])=>!v.rar))), gear_rarity:j(GEAR_RAR), talks:j(RPG_TALKS), banter:j(RPG_BANTER), config:j(RPG_CFG), character_images:j(CX), aptitude:j(RPG_APT), tournament_chars:j(TN_RAW), profiles:j(TN_PROFILE), battle_faces:j(RB_FACE)}});
for(const [k,v] of Object.entries(d)) fs.writeFileSync(require('path').resolve(__dirname,'../data')+'/'+k+'.json',JSON.stringify(v,null,1));
console.log(Object.keys(d).length,Object.keys(d.cards).length,Object.keys(d.rpg_skills).map(k=>k+':'+d.rpg_skills[k].length).join(' '),d.areas.length,errs.slice(0,3));await b.close()})();
