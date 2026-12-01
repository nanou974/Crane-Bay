// Génère les icônes de la version web (écran d'accueil iPhone, manifeste PWA).
// Usage : node Tools/icon/export-web-icons.js Tools/icon Assets/WebGLTemplates/CraneBay/icons
// Carrés pleins sans transparence : iOS arrondit lui-même les coins.
const { chromium } = require('playwright'); const fs=require('fs');
const dir=process.argv[2], out=process.argv[3];
(async()=>{
 const b=await chromium.launch(); const p=await b.newPage({deviceScaleFactor:1});
 const src=f=>'data:image/svg+xml;base64,'+fs.readFileSync(f).toString('base64');
 // Même cadrage que l'icône Android : zone centrale 72/108 des couches adaptatives.
 const shot=async(name,S,zone)=>{const big=S*108/zone, off=-(big-S)/2;
   const img=f=>`<img src="${src(f)}" style="position:absolute;left:${off}px;top:${off}px;width:${big}px;height:${big}px">`;
   await p.setViewportSize({width:S,height:S});
   await p.setContent(`<html><body style="margin:0"><div style="position:relative;width:${S}px;height:${S}px;overflow:hidden">${img(`${dir}/background.svg`)+img(`${dir}/foreground.svg`)}</div></body></html>`);
   await p.waitForTimeout(150); await p.screenshot({path:`${out}/${name}`});};
 await shot('apple-touch-icon.png',180,72);
 await shot('icon-192.png',192,72);
 await shot('icon-512.png',512,72);
 // "maskable" : Android découpe un cercle, on garde de la marge (zone 86/108).
 await shot('icon-maskable-512.png',512,86);
 await b.close();})();
