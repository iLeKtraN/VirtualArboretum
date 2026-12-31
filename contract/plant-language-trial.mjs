// A trial for ADR 0039, not production code: ten plants drawn from genes and one set of formulas (contract/plant-language.md).
// Neither the genes nor the code say what kind of plant one is; the names are only for the captions.
//   node contract/plant-language-trial.mjs ten-plants.html
//   node contract/plant-language-examples.mjs writes the shared examples
import {createHash} from 'node:crypto';
import {writeFileSync} from 'node:fs';
const rad=d=>d*Math.PI/180, clip=(x,a,b)=>Math.min(b,Math.max(a,x));
export const U=(id,part,purpose)=>createHash('sha256').update(JSON.stringify(['GL-1',id,part,purpose])).digest().readUInt32BE(0)/2**32;
const xi=(...a)=>2*U(...a)-1;
const add=(a,b,s=1)=>a.map((v,i)=>v+b[i]*s),dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),len=a=>Math.hypot(...a),unit=a=>{const l=len(a);return a.map(v=>v/l)},mul=(a,s)=>a.map(v=>v*s);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const perp=(v,t)=>add(v,t,-dot(v,t));
const side=t=>{const p=perp([1,0,0],t);return unit(len(p)<1e-9?perp([0,0,-1],t):p)};
// Thickness at a share u of the way from foot to tip, against the shoot's thickness at its base.
export const thickness=(g,u)=>Math.max(.1,(1-2*u/3)*(1+(g.SWL??0)*Math.exp(-(((u-(g.SWP??0))/.2)**2))));
// genes + state -> shoots, leaves and tips that can bear a flower. No kind of plant is asked for anywhere.
// branch: null, or {path, size, genes} for the mutated branch, with genes null once it is cut.
export function build(id,genes,s,branch=null){
  const axes=[],leaves=[],flowers=[],stubs=[];
  const grow=(g,part,start,t,e,L,D,n,order,bears)=>{
    const slots={alternate:1,opposite:2,whorl:3}[g.PHY],turn={alternate:137.507764,opposite:90,whorl:60}[g.PHY];
    const points=[start],I=L/n,whole=Math.ceil(n-1e-9),keep=g.LVS*(1-(s.leavesFallen??0)),isMain=order===0;let x=start;
    for(let j=1;j<=whole;j++){
      if(j>1){const w=add(mul(perp([0,1,0],t),rad(12)*g.GRV),mul(e,rad(6)*xi(id,`${part}/${j}`,'turn')));const a=Math.min(len(w),rad(20));
        if(len(w)>1e-9){t=unit(add(mul(t,Math.cos(a)),unit(w),Math.sin(a)));e=unit(perp(e,t));}}
      const grown=Math.min(1,n-j+1),u=Math.min(1,j/n),f=cross(t,e);
      x=add(x,t,I*grown);points.push(x);
      const at=(place)=>{const phi=rad((j-1)*turn+(place===0?180/slots:(place-1)*360/slots));return add(mul(e,Math.cos(phi)),f,Math.sin(phi))};
      const shoot=(g,path,r,l)=>{const a=rad(clip(g.BRA+3*xi(id,path,'angle'),5,95));
        grow(g,path,x,add(mul(t,Math.cos(a)),r,Math.sin(a)),add(mul(r,Math.cos(a)),t,-Math.sin(a)),l,D*thickness(genesOf(part),u)/2,clip(n*l/L,1,24),order+1,bears);};
      if(branch?.path===`${part}/${j}.0`){
        if(branch.genes===null) stubs.push({path:branch.path,x}); else if(branch.size>0) shoot(branch.genes,branch.path,at(0),L*branch.genes.BLR*Math.max(.25,1-branch.genes.API*u)*branch.size);
      }
      for(let place=1;place<=slots;place++){
        const p=`${part}/${j}.${place}`,r=at(place);
        let hasShoot=false;
        if(order<3&&j<whole&&(!isMain||(s.branchesFrom!==null&&j>=s.branchesFrom))&&U(id,p,'branch')<g.BRP){
          const l=L*g.BLR*(1-g.API*u)*clip((n-j)/3,0,1)*(1+.1*xi(id,p,'length'));
          if(l>=s.heightCm*.03){hasShoot=true;shoot(g,p,r,l);}
        }
        const size=g.LFL*clip((n-j+1)/3,.35,1)*grown*(s.leafSize??1),a=rad(clip(g.LFP+5*xi(id,p,'leaf'),0,120));
        if(keep>0&&j>n*(1-keep)+1e-9&&size>0&&!(isMain&&hasShoot)) leaves.push({path:p,x,d:add(mul(t,Math.cos(a)),r,Math.sin(a)),size});
      }
    }
    axes.push({part,points,D,order});
    if(bears&&!isOnBranch(part)&&U(id,part,'flower')<g.FLN) flowers.push({path:part,x,t});
  };
  const floweringStems=s.floweringStems===undefined?s.stems:s.floweringStems??0; // null: no head, so no tip. Left out: a sketch in full flower
  const isOnBranch=part=>branch!==null&&(part+'/').startsWith(branch.path+'/'),genesOf=part=>isOnBranch(part)?branch.genes:genes;
  for(let b=1;b<=Math.ceil(s.stems);b++){
    const a=rad(137.507764*(b-2)+20*xi(id,`${b}`,'bearing')),lean=b===1?0:rad(clip(genes.LEN*(1+.4*xi(id,`${b}`,'lean')),0,85));
    const t=[Math.sin(lean)*Math.cos(a),Math.cos(lean),Math.sin(lean)*Math.sin(a)],grown=Math.min(1,s.stems-b+1);
    const h=s.heightCm*(b===1?1:.9+.12*xi(id,`${b}`,'length'))*grown,off=b===1?0:s.heightCm*genes.THK;
    const start=[Math.cos(a)*off,0,Math.sin(a)*off];
    if(s.nodes>0) grow(genes,`${b}`,start,t,side(t),h,h*genes.THK,s.nodes*grown,0,b<=floweringStems);
    else axes.push({part:`${b}`,points:[start,add(start,t,h)],D:h*genes.THK,order:0});
  }
  return {axes,leaves,flowers,stubs};
}
// Tips in the order in which they get their heads: those with the fewest steps from the ground first, then by number.
const steps=path=>path.split(/[/.]/).map(Number);
export const tipOrder=(a,b)=>{const [p,q]=[steps(a),steps(b)];if(p.length!==q.length)return p.length-q.length;const i=p.findIndex((v,k)=>v!==q[k]);return i<0?0:p[i]-q[i]};
// Where a head sits, by its number alone. With no tip that can flower, all sit on the first stem's.
export function siteOf(tips,head){const own=tips.map(t=>t.path).sort(tipOrder);if(own.length===0)own.push('1');return {path:own[head%own.length],stalk:Math.floor(head/own.length)+1}}
// The mutated branch's two heads always sit on its own tip.
export const branchSiteOf=(branch,head)=>({path:branch.path,stalk:head+1});
// The numbers of the heads still there, oldest first: a cut leaves those with a pod. count may have a fraction, for a head still growing.
export function headsLeft(count,pruned,pods=[]){
  const left=[];for(let head=0,cut=pruned;left.length<Math.ceil(count);head++){if(cut>0&&!pods.includes(head))cut--;else left.push(head)}return left}
const base={BRA:40,BRP:.6,BLR:.4,API:.5,GRV:.25,PHY:'opposite',THK:.02,LVS:1,LFL:6,LFW:.45,LFT:0,LFN:1,LOB:0,LFP:60,LEN:20,FLN:.7,FLZ:3,col:'#4c7a45',bark:'#6f8a4a',flo:'#c8403a'};
export const plants={
 'Tall annual':[{...base,FLZ:5},{heightCm:60,nodes:6,stems:1,branchesFrom:2,leafSize:1,leavesFallen:0}],
 'Winterwake':[{...base,BRA:35,BRP:.55,LFL:7,LEN:28,THK:.02,bark:'#7a5a40',flo:'#f3efe4',col:'#55804f'},{heightCm:125,nodes:12,stems:9,branchesFrom:3,leafSize:1,leavesFallen:0}],
 'Broad tree':[{...base,PHY:'opposite',BRP:.75,BLR:.62,API:.45,BRA:50,THK:.045,LFL:55,LFW:.9,LOB:.8,LVS:.6,FLN:0,GRV:.5,bark:'#6b5644',col:'#5b8a3c'},{heightCm:1500,nodes:14,stems:1,branchesFrom:4,leafSize:1,leavesFallen:0}],
 'Conifer':[{...base,PHY:'whorl',BRP:.95,BLR:.42,API:.95,BRA:85,GRV:.05,THK:.03,LFL:45,LFW:.1,LFP:50,FLN:0,bark:'#5f4a3a',col:'#2f5d48'},{heightCm:1800,nodes:22,stems:1,branchesFrom:3,leafSize:1,leavesFallen:0}],
 'Palm':[{...base,PHY:'alternate',BRP:0,THK:.035,LFL:260,LFW:.4,LFN:21,LFP:72,LVS:.3,FLN:0,bark:'#8a7355',col:'#4f8a4a'},{heightCm:800,nodes:40,stems:1,branchesFrom:99,leafSize:1,leavesFallen:0}],
 'Fern':[{...base,PHY:'alternate',BRP:0,THK:.08,LFL:60,LFW:.35,LFN:25,LFP:48,FLN:0,col:'#5c944f'},{heightCm:9,nodes:13,stems:1,branchesFrom:99,leafSize:1,leavesFallen:0}],
 'Grass':[{...base,PHY:'alternate',BRP:0,THK:.006,LFL:38,LFW:.025,LFP:22,LVS:.6,LEN:16,FLN:.7,FLZ:3,flo:'#c9ad62',bark:'#93a457',col:'#7da04c'},{heightCm:70,nodes:5,stems:26,branchesFrom:99,leafSize:1,leavesFallen:0}],
 'Cactus':[{...base,PHY:'alternate',BRP:.12,BLR:.55,API:.3,BRA:75,GRV:1.6,THK:.13,LFL:0,FLN:.8,FLZ:9,bark:'#4f7f57',flo:'#e58aa8'},{heightCm:180,nodes:12,stems:1,branchesFrom:4,leafSize:1,leavesFallen:0}],
 'Weeping tree':[{...base,PHY:'alternate',BRP:.9,BLR:.75,API:.3,BRA:55,GRV:-1,THK:.045,LFL:35,LFW:.14,LFP:35,FLN:0,bark:'#6e5b45',col:'#86a354'},{heightCm:700,nodes:18,stems:1,branchesFrom:7,leafSize:1,leavesFallen:0}],
 'Rosette':[{...base,PHY:'alternate',BRP:0,THK:.4,LFL:14,LFW:.35,LFT:.8,LFP:55,FLN:0,col:'#7fa58f'},{heightCm:5,nodes:26,stems:1,branchesFrom:99,leafSize:1,leavesFallen:0}],
};
function leafPath(l,w){return `M0 0 Q ${l*.4} ${-w} ${l} 0 Q ${l*.4} ${w} 0 0Z`}
function draw(name,[g,s],ox){
  const o=build('00000000-0000-4000-8000-000000000001',g,s);const P=v=>[v[0]+v[2]*.35,-v[1]-v[2]*-.18];
  let items=[],ext=[];
  for(const a of o.axes){for(let i=1;i<a.points.length;i++){const p=P(a.points[i-1]),q=P(a.points[i]);ext.push(p,q);const u=i/a.points.length;items.push([a.points[i][2]-1e3*0,`<line x1="${p[0]}" y1="${p[1]}" x2="${q[0]}" y2="${q[1]}" stroke="${g.bark}" stroke-linecap="round" stroke-width="${Math.max(a.D*thickness(g,u),s.heightCm*.004)}"/>`]);}}
  for(const l of o.leaves){const p=P(l.x),q=P(add(l.x,l.d,l.size));ext.push(p,q);const L=Math.hypot(q[0]-p[0],q[1]-p[1]),A=Math.atan2(q[1]-p[1],q[0]-p[0])*180/Math.PI;const w=l.size*g.LFW*(1+g.LFT*.2);let d='';
    if(g.LFN>1){const n=(g.LFN-1)/2;d=`<path d="M0 0L${L} 0" stroke="${g.col}" stroke-width="${l.size*.012}"/>`;for(let i=1;i<=n;i++){const x=L*(i/(n+1)*.9+.1),ll=w*.9*Math.sin(Math.PI*(.12+.85*i/(n+1)));for(const z of[-1,1])d+=`<path transform="translate(${x} 0) rotate(${z*62})" d="${leafPath(ll,ll*.16)}"/>`}}
    else if(g.LOB>0){for(const z of[-62,-30,0,30,62])d+=`<path transform="translate(${L*.15} 0) rotate(${z})" d="${leafPath(L*(.9-Math.abs(z)/200),w*(1-g.LOB)+w*.22)}"/>`}
    else d=`<path d="${leafPath(L,w)}"/>`;
    items.push([l.x[2]+l.d[2]*l.size*.5,`<g fill="${g.col}" fill-opacity=".9" stroke="#20351f" stroke-opacity=".35" stroke-width="${s.heightCm*.0015}" transform="translate(${p[0]} ${p[1]}) rotate(${A})">${d}</g>`]);}
  for(const f of o.flowers){const p=P(f.x);ext.push(p);items.push([f.x[2]+g.FLZ,`<circle cx="${p[0]}" cy="${p[1]}" r="${g.FLZ/2}" fill="${g.flo}" stroke="#40302a" stroke-opacity=".5" stroke-width="${s.heightCm*.002}"/>`]);}
  items.sort((a,b)=>a[0]-b[0]);
  const xs=ext.map(e=>e[0]),ys=ext.map(e=>e[1]),W=Math.max(...xs)-Math.min(...xs),H=Math.max(0,...ys)-Math.min(...ys),k=Math.min(200/W,240/H);
  const cx=(Math.max(...xs)+Math.min(...xs))/2;
  return `<g transform="translate(${ox%5*230+120} ${Math.floor(ox/5)*320+270}) scale(${k}) translate(${-cx} ${-Math.max(0,...ys)})">${items.map(i=>i[1]).join('')}</g><text x="${ox%5*230+120}" y="${Math.floor(ox/5)*320+300}" text-anchor="middle" font-family="Georgia,serif" font-size="17" fill="#333">${name}</text>`;
}
if(process.argv[2]){const all=Object.entries(plants).map(([n,p],i)=>{const o=build('00000000-0000-4000-8000-000000000001',...p);console.log(n,o.axes.length,o.leaves.length,o.flowers.length);return draw(n,p,i)}).join('');
writeFileSync(process.argv[2],`<body style="margin:0;background:#f7f3e8"><svg xmlns="http://www.w3.org/2000/svg" width="1170" height="640">${all}</svg>`);}
