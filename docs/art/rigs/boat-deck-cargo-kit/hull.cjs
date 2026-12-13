const fs=require('fs'),vm=require('vm'),crypto=require('crypto')
const rows=require('./files.cjs')
function hull({d,id,rig}){
 const bytes=fs.readFileSync('../'+rig)
 const hash=crypto.createHash('sha256').update(bytes).digest('hex')
 const g={};g.window=g
 // Expose private rest faces on the isolated copy only.
 const code=bytes.toString().replace(/root\.(PuntIso|ConsoleIso|SportSkiffMk2Iso|ZodiacIso)\s*=\s*\{/,(_,k)=>
  'root.'+k+' = {staticFaces:'+(k==='ZodiacIso'?'facesOf(buildOf({build:"'+d.variant.hull+'"})).F':'F')+',')
 const source=id==='oyster_skiff'?code.replace('for (const c of CRATES){ const zf=', 'for (const c of []){ const zf=').replace("SEC='bucket';","SEC='bucket'; if(false)"):code
 vm.runInNewContext(source,g,{filename:rig})
 const api=g[d.exportSymbol]||Object.values(g)[1],b=d.walk?api.byId(d.hull):api
 const faces=b.staticFaces||b.faceList?.({motor:id==='dory_outboard'})||b.faces(d.variant)
 return {b,hash,faces}
}
module.exports=hull
if(require.main===module)for(const row of rows){
 let {d,id}=row
 try{
 const {b,hash,faces}=hull(row)
 if(!d.walk&&!d.hull?.key||!row.def||hash!==d.derivedFromRigSha256||!faces[0].v||!row.length)
 console.log(id,row.length,row.def?'':'noDef',hash===d.derivedFromRigSha256?'':'hash',faces.length,faces[0].mat,JSON.stringify(b.HELM),JSON.stringify(b.HAULER),b.TUBS?.length,JSON.stringify(b.DOOR)?.slice(0,70))
 }catch(e){console.log(id,e.message)}
}
