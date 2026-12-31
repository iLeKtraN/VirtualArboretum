// A trial for ADR 0039, not production code: ten plants drawn from genes and one set of formulas (contract/drafts/plant-language.md).
// Neither the genes nor the code say what kind of plant one is; the names are only for the captions.
//   node contract/drafts/plant-language-trial.mjs ten-plants.html
import {createHash} from 'node:crypto';
import {writeFileSync} from 'node:fs';
const rad=d=>d*Math.PI/180, clip=(x,a,b)=>Math.min(b,Math.max(a,x));
export const U=(id,part,purpose)=>createHash('sha256').update(JSON.stringify(['GL-1',id,part,purpose])).digest().readUInt32BE(0)/2**32;
const xi=(...a)=>2*U(...a)-1;
const add=(a,b,s=1)=>a.map((v,i)=>v+b[i]*s),dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),len=a=>Math.hypot(...a),unit=a=>{const l=len(a);return a.map(v=>v/l)},mul=(a,s)=>a.map(v=>v*s);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const perp=(v,t)=>add(v,t,-dot(v,t));
const side=t=>{const p=perp([1,0,0],t);return unit(len(p)<1e-9?perp([0,0,-1],t):p)};
// genes + state -> axes. No kind of plant is asked for anywhere.
export function build(id,g,s){
  const axes=[],leaves=[],flowers=[];
  const slots={alternate:1,opposite:2,whorl:3}[g.PHY];
  const azimuth=(j,k)=>rad(g.PHY==='alternate'?(j-1)*137.507764:g.PHY==='opposite'?(j-1)*90+k*180:(j-1)*60+k*120);
  const grow=(part,start,t,e,L,D,n,order)=>{
    const points=[start],dirs=[t],I=L/n;let x=start;
    const whole=Math.ceil(n-1e-9);
    for(let j=1;j<=whole;j++){
      if(j>1){const w=add(mul(perp([0,1,0],t),rad(12)*g.GRV),mul(e,rad(6)*xi(id,`${part}/${j}`,'turn')));const a=Math.min(len(w),rad(20));
        if(len(w)>1e-9){t=unit(add(mul(t,Math.cos(a)),unit(w),Math.sin(a)));e=unit(perp(e,t));}}
      x=add(x,t,I*Math.min(1,n-j+1));points.push(x);dirs.push(t);
      const f=cross(t,e),u=j/n;
      for(let k=0;k<slots;k++){
        const p=`${part}/${j}.${k+1}`,phi=azimuth(j,k),r=add(mul(e,Math.cos(phi)),f,Math.sin(phi));
        const isMain=order===0;
        const lateral=order<3&&j<whole&&(!isMain||j>=s.branchesFrom)&&U(id,p,'branch')<g.BRP;
        const go=a=>unit(add(mul(t,Math.cos(a)),r,Math.sin(a)));
        if(lateral){
          const l=L*g.BLR*(1-g.API*u)*clip((n-j)/3,0,1)*(1+.1*xi(id,p,'length'));
          const d=D*(1-2*u/3)*.5;
          const m=clip(n*l/L,1,24);
          if(l>=s.height*.03) grow(p,x,go(rad(clip(g.BRA+3*xi(id,p,'angle'),5,95))),unit(perp(r,go(rad(g.BRA)))),l,d,m,order+1);
        }
        const keep=j>n*(1-g.LVS);
        if(keep&&g.LFL>0&&!(isMain&&lateral)) leaves.push({x,d:go(rad(clip(g.LFP+5*xi(id,p,'leaf'),0,120))),size:g.LFL*clip((n-j+1)/3,.35,1)});
      }
    }
    axes.push({part,points,D,order});
    if(U(id,part,'flower')<g.FLN) flowers.push({x,t});
  };
  for(let b=1;b<=Math.ceil(s.stems);b++){
    const a=rad(360*b/Math.max(1,s.stems)+20*xi(id,`${b}`,'bearing')),lean=b===1?0:rad(g.LEN*(1+.4*xi(id,`${b}`,'lean')));
    const t=unit([Math.sin(lean)*Math.cos(a),Math.cos(lean),Math.sin(lean)*Math.sin(a)]);
    const h=s.height*(b===1?1:.9+.12*xi(id,`${b}`,'length'));
    grow(`${b}`,[Math.cos(a)*(b===1?0:s.height*g.THK),0,Math.sin(a)*(b===1?0:s.height*g.THK)],t,side(t),h,h*g.THK,s.nodes,0);
  }
  return {axes,leaves,flowers};
}
const base={BRA:40,BRP:.6,BLR:.4,API:.5,GRV:.25,PHY:'opposite',THK:.02,LVS:1,LFL:6,LFW:.45,LFT:0,LFN:1,LOB:0,LFP:60,LEN:20,FLN:.7,FLZ:3,col:'#4c7a45',bark:'#6f8a4a',flo:'#c8403a'};
export const plants={
 'Tall annual':[{...base,FLZ:5},{height:60,stems:1,nodes:6,branchesFrom:2}],
 'Winterwake':[{...base,BRA:35,BRP:.55,LFL:7,LEN:28,THK:.02,bark:'#7a5a40',flo:'#f3efe4',col:'#55804f'},{height:125,stems:9,nodes:12,branchesFrom:3}],
 'Broad tree':[{...base,PHY:'opposite',BRP:.75,BLR:.62,API:.45,BRA:50,THK:.045,LFL:55,LFW:.9,LOB:.8,LVS:.6,FLN:0,GRV:.5,bark:'#6b5644',col:'#5b8a3c'},{height:1500,stems:1,nodes:14,branchesFrom:4}],
 'Conifer':[{...base,PHY:'whorl',BRP:.95,BLR:.42,API:.95,BRA:85,GRV:.05,THK:.03,LFL:45,LFW:.1,LFP:50,FLN:0,bark:'#5f4a3a',col:'#2f5d48'},{height:1800,stems:1,nodes:22,branchesFrom:3}],
 'Palm':[{...base,PHY:'alternate',BRP:0,THK:.035,LFL:260,LFW:.4,LFN:21,LFP:72,LVS:.3,FLN:0,bark:'#8a7355',col:'#4f8a4a'},{height:800,stems:1,nodes:40,branchesFrom:99}],
 'Fern':[{...base,PHY:'alternate',BRP:0,THK:.08,LFL:60,LFW:.35,LFN:25,LFP:48,FLN:0,col:'#5c944f'},{height:9,stems:1,nodes:13,branchesFrom:99}],
 'Grass':[{...base,PHY:'alternate',BRP:0,THK:.006,LFL:38,LFW:.025,LFP:22,LVS:.6,LEN:16,FLN:.7,FLZ:3,flo:'#c9ad62',bark:'#93a457',col:'#7da04c'},{height:70,stems:26,nodes:5,branchesFrom:99}],
 'Cactus':[{...base,PHY:'alternate',BRP:.12,BLR:.55,API:.3,BRA:75,GRV:1.6,THK:.13,LFL:0,FLN:.8,FLZ:9,bark:'#4f7f57',flo:'#e58aa8'},{height:180,stems:1,nodes:12,branchesFrom:4}],
 'Weeping tree':[{...base,PHY:'alternate',BRP:.9,BLR:.75,API:.3,BRA:55,GRV:-1,THK:.045,LFL:35,LFW:.14,LFP:35,FLN:0,bark:'#6e5b45',col:'#86a354'},{height:700,stems:1,nodes:18,branchesFrom:7}],
 'Rosette':[{...base,PHY:'alternate',BRP:0,THK:.4,LFL:14,LFW:.35,LFT:.8,LFP:55,FLN:0,col:'#7fa58f'},{height:5,stems:1,nodes:26,branchesFrom:99}],
};
function leafPath(l,w){return `M0 0 Q ${l*.4} ${-w} ${l} 0 Q ${l*.4} ${w} 0 0Z`}
function draw(name,[g,s],ox){
  const o=build('00000000-0000-4000-8000-000000000001',g,s);const P=v=>[v[0]+v[2]*.35,-v[1]-v[2]*-.18];
  let items=[],ext=[];
  for(const a of o.axes){for(let i=1;i<a.points.length;i++){const p=P(a.points[i-1]),q=P(a.points[i]);ext.push(p,q);const u=i/a.points.length;items.push([a.points[i][2]-1e3*0,`<line x1="${p[0]}" y1="${p[1]}" x2="${q[0]}" y2="${q[1]}" stroke="${g.bark}" stroke-linecap="round" stroke-width="${Math.max(a.D*(1-2*u/3),s.height*.004)}"/>`]);}}
  for(const l of o.leaves){const p=P(l.x),q=P(add(l.x,l.d,l.size));ext.push(p,q);const L=Math.hypot(q[0]-p[0],q[1]-p[1]),A=Math.atan2(q[1]-p[1],q[0]-p[0])*180/Math.PI;const w=l.size*g.LFW*(1+g.LFT*.2);let d='';
    if(g.LFN>1){const n=(g.LFN-1)/2;d=`<path d="M0 0L${L} 0" stroke="${g.col}" stroke-width="${l.size*.012}"/>`;for(let i=1;i<=n;i++){const x=L*(i/(n+1)*.9+.1),ll=w*.9*Math.sin(Math.PI*(.12+.85*i/(n+1)));for(const z of[-1,1])d+=`<path transform="translate(${x} 0) rotate(${z*62})" d="${leafPath(ll,ll*.16)}"/>`}}
    else if(g.LOB>0){for(const z of[-62,-30,0,30,62])d+=`<path transform="translate(${L*.15} 0) rotate(${z})" d="${leafPath(L*(.9-Math.abs(z)/200),w*(1-g.LOB)+w*.22)}"/>`}
    else d=`<path d="${leafPath(L,w)}"/>`;
    items.push([l.x[2]+l.d[2]*l.size*.5,`<g fill="${g.col}" fill-opacity=".9" stroke="#20351f" stroke-opacity=".35" stroke-width="${s.height*.0015}" transform="translate(${p[0]} ${p[1]}) rotate(${A})">${d}</g>`]);}
  for(const f of o.flowers){const p=P(f.x);ext.push(p);items.push([f.x[2]+g.FLZ,`<circle cx="${p[0]}" cy="${p[1]}" r="${g.FLZ/2}" fill="${g.flo}" stroke="#40302a" stroke-opacity=".5" stroke-width="${s.height*.002}"/>`]);}
  items.sort((a,b)=>a[0]-b[0]);
  const xs=ext.map(e=>e[0]),ys=ext.map(e=>e[1]),W=Math.max(...xs)-Math.min(...xs),H=Math.max(0,...ys)-Math.min(...ys),k=Math.min(200/W,240/H);
  const cx=(Math.max(...xs)+Math.min(...xs))/2;
  return `<g transform="translate(${ox%5*230+120} ${Math.floor(ox/5)*320+270}) scale(${k}) translate(${-cx} ${-Math.max(0,...ys)})">${items.map(i=>i[1]).join('')}</g><text x="${ox%5*230+120}" y="${Math.floor(ox/5)*320+300}" text-anchor="middle" font-family="Georgia,serif" font-size="17" fill="#333">${name}</text>`;
}
if(process.argv[2]){const all=Object.entries(plants).map(([n,p],i)=>{const o=build('00000000-0000-4000-8000-000000000001',...p);console.log(n,o.axes.length,o.leaves.length,o.flowers.length);return draw(n,p,i)}).join('');
writeFileSync(process.argv[2],`<body style="margin:0;background:#f7f3e8"><svg xmlns="http://www.w3.org/2000/svg" width="1170" height="640">${all}</svg>`);}
