function build(data){
 const table=new Map()
 function add(s,kind){
 for(let line of s.split(/\\n/)){
 let t=line.replace(/\{[^}]*\}/g,'').replace(/\s+/g,' ').trim()
 if(!t||t.length>400||/^(?:Allow Duplicate Variants|Has Alt Variant (?:Two|Three)|Selected Alt Variant(?: Two| Three)?|Version|Variant|Source|Implicits|Selected Variant|League|LevelReq|Requires|Quality|Sockets|Item Level|Armour|Evasion Rating|Energy Shield|Catalyst|Radius|Limited to|Tags|QualityVariant|Upgrade|Unique ID|DropLevel|Base|Has Alt Variant|Has Alt Artwork|Requires Level|Class|Talisman Tier|PoB|Corrupted|Relic|RequiresClass|Crafted|Prefix|Suffix|VariantAlt|Spec|RequiresDex|RequiresStr|RequiresInt|Unreleased|DropRestricted|Socketed Gems)(?:$|:)|^--|^\[|^#/i.test(t))continue
 t=t.replace(/\(([+-]?\d+(?:\.\d+)?)-([+-]?\d+(?:\.\d+)?)\)/g,(_,a,b)=>Math.max(+a,+b)).replace(/[–—]/g,'-').replace(/([+-]?)\d+(?:\.\d+)?/g,(_,sign)=>sign==='-'?'-#':'#').toLowerCase()
 if(!/[a-z]/.test(t)||t.includes('=')||t.includes('\t'))continue
 if(!table.has(t))table.set(t,new Set())
 table.get(t).add(kind)
 }}
 for(const [file,s] of Object.entries(data)){
 if(file.includes('ModCache'))continue
 if(file.includes('/Uniques/')){
 for(const m of s.matchAll(/\[\[([\s\S]*?)\]\]/g))for(const line of m[1].trim().split(/\r?\n/).slice(2))add(line,'unique')
 }else if(file.includes('/Bases/')){
 for(const m of s.matchAll(/\bimplicit = "([^"]+)"/g))add(m[1],'implicit')
 }else if(file.endsWith('ModRunes.lua')){
 for(const m of s.matchAll(/^\s*"([^"]+)",/gm))add(m[1],'rune')
 }else{
 let kind=file.split('/Mod')[1].split('.')[0].toLowerCase()
 for(const line of s.split('\n'))if(line.includes('statOrder =')){
 let body=line.split('statOrder =')[0].split(/affix = "[^"]*",/)[1]
 if(body)for(const m of body.matchAll(/"([^"]+)"/g))add(m[1],kind)
 }
 }}
 return [...table].sort(([a],[b])=>a<b?-1:1).map(([key,types])=>key+'\t'+[...types].sort().join(',')).join('\n')+'\n'
}
const fs=require('node:fs'),path=require('node:path');
const files=["src/Data/Bases/amulet.lua","src/Data/Bases/axe.lua","src/Data/Bases/belt.lua","src/Data/Bases/body.lua","src/Data/Bases/boots.lua","src/Data/Bases/bow.lua","src/Data/Bases/claw.lua","src/Data/Bases/coin.lua","src/Data/Bases/crossbow.lua","src/Data/Bases/dagger.lua","src/Data/Bases/fishing.lua","src/Data/Bases/flail.lua","src/Data/Bases/flask.lua","src/Data/Bases/focus.lua","src/Data/Bases/gloves.lua","src/Data/Bases/helmet.lua","src/Data/Bases/incursionlimb.lua","src/Data/Bases/jewel.lua","src/Data/Bases/mace.lua","src/Data/Bases/quiver.lua","src/Data/Bases/ring.lua","src/Data/Bases/sceptre.lua","src/Data/Bases/shield.lua","src/Data/Bases/spear.lua","src/Data/Bases/staff.lua","src/Data/Bases/sword.lua","src/Data/Bases/talisman.lua","src/Data/Bases/traptool.lua","src/Data/Bases/wand.lua","src/Data/ModAssassinCoin.lua","src/Data/ModCharm.lua","src/Data/ModCorrupted.lua","src/Data/ModFlask.lua","src/Data/ModIncursionLimb.lua","src/Data/ModItem.lua","src/Data/ModItemExclusive.lua","src/Data/ModJewel.lua","src/Data/ModRunes.lua","src/Data/ModVeiled.lua","src/Data/Uniques/amulet.lua","src/Data/Uniques/axe.lua","src/Data/Uniques/belt.lua","src/Data/Uniques/body.lua","src/Data/Uniques/boots.lua","src/Data/Uniques/bow.lua","src/Data/Uniques/claw.lua","src/Data/Uniques/coin.lua","src/Data/Uniques/crossbow.lua","src/Data/Uniques/dagger.lua","src/Data/Uniques/fishing.lua","src/Data/Uniques/flail.lua","src/Data/Uniques/flask.lua","src/Data/Uniques/focus.lua","src/Data/Uniques/gloves.lua","src/Data/Uniques/helmet.lua","src/Data/Uniques/incursionlimb.lua","src/Data/Uniques/jewel.lua","src/Data/Uniques/mace.lua","src/Data/Uniques/quiver.lua","src/Data/Uniques/ring.lua","src/Data/Uniques/sceptre.lua","src/Data/Uniques/shield.lua","src/Data/Uniques/soulcore.lua","src/Data/Uniques/spear.lua","src/Data/Uniques/Special/race.lua","src/Data/Uniques/staff.lua","src/Data/Uniques/sword.lua","src/Data/Uniques/talisman.lua","src/Data/Uniques/tincture.lua","src/Data/Uniques/traptool.lua","src/Data/Uniques/wand.lua"];
async function refresh(){
 const data={};const root="https://raw.githubusercontent.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/dev/";
 for(let i=0;i<files.length;i+=4){
   console.log('Fetching data',i+1,'of',files.length);
   let batch=await Promise.all(files.slice(i,i+4).map(async f=>{
    let r=await fetch(root+f,{signal:AbortSignal.timeout(25000),redirect:'error'});
    if(!r.ok)throw Error(f+' HTTP '+r.status);
    let t=await r.text();if(!t.includes('return')||t.length>16000000)throw Error('Unexpected data '+f);
    return [f,t];
   }));Object.assign(data,Object.fromEntries(batch));
 }
 const t=build(data),n=t.trim().split('\n').length;
 if(n<3500||n>40000||!t.includes('gain # life per enemy hit with attacks\t')||!t.includes('# to maximum life\t'))throw Error('Unexpected catalogue format');
 const dest=path.join(__dirname,'modifiers.update.tsv');
 fs.writeFileSync(dest+'.tmp',t);fs.renameSync(dest+'.tmp',dest);
 console.log('Updated',n,'patterns. Restart Forge.');
}
if(require.main===module)refresh().catch(e=>{console.error(e.message,'Prior catalogue kept.');process.exitCode=1;});
module.exports=build;
