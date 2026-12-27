import { variationOf } from '../../src/drawing/variation';
import type { Looks } from '../../src/drawing/looks';

type Point={x:number;y:number};
export type Axis=[Point,Point,Point,Point];

// The renderer draws this same cubic. Sample it for every junction so the
// leaves, lateral shoots and secondary flower stalks stay on a bending stem.
export function along([a,b,c,d]:Axis,t:number):Point{
  const s=1-t;
  return {
    x:a.x*s**3+3*b.x*s*s*t+3*c.x*s*t*t+d.x*t**3,
    y:a.y*s**3+3*b.y*s*s*t+3*c.y*s*t*t+d.y*t**3,
  };
}

export function architecture(l:Looks,id:string,wind:number,wet:number){
  const vary=variationOf(id);
  const spread=vary('spread'),pitch=vary('pitch');
  const sway=wind*.138, sag=l.droop+wet*.22;
  const height=320*(1-sag*.41-sway*sway*.48);
  const top={x:vary('tilt')*47+sway*320,y:-height};
  const stem:Axis=[
    {x:0,y:0},
    {x:93*vary('base'),y:-height/3},
    {x:98*vary('turn')+sway*99,y:-height*2/3},
    top,
  ];
  // The orientation of each pair changes around the stem. Projection shortens
  // leaves pointing toward the viewer, and exposes the underside of others.
  const nodes=Array.from({length:Math.ceil(l.leafPairs)},(_,i)=>{
    const u=.143+(.63*i)/Math.max(1.6,Math.ceil(l.leafPairs)-1)+.032*vary('internode '+i);
    const rotation=vary('roll')*.77+i*(1.36+.22*vary('twist'))+.25*vary('turn '+i);
    const blades=[-1,1].map(side=>{
      const key='leaf '+i+' '+side;
      const depth=side*Math.sin(rotation);
      const elevation=.32+pitch*.21+u*.33+.34*vary(key+' angle')-.24*depth;
      const reach=(l.leafPairs<2?125:99)*(1+.18*vary(key+' length')+.12*spread-u*.18);
      const length=reach*(1-.39*depth**2)*Math.min(1,l.leafPairs-i);
      const angle=Math.min(.24*u+.11,-elevation+sag);
      const facing=.82+.25*vary(key+' roll')+.13*depth;
      const curl=.15*vary(key+' curl')+.1*depth;
      return {side,length,angle,facing,curl};
    });
    return {u,point:along(stem,u),blades};
  });
  const shoots=Array.from({length:Math.ceil(l.sideShoots)},(_,i)=>{
    const side=(i%2?1:-1)*(vary('branch side')<0?-1:1);
    const key='shoot'+i;
    const base=nodes[Math.min(nodes.length-1,i+1)]?.point??along(stem,.28);
    const reach=108+spread*16-18*Math.floor(i/2)+vary(key+' length')*13;
    const rise=[133,117,59,51,89][i]??65;
    const tip={
      x:top.x*.45+side*reach,
      y:Math.min(base.y-22,top.y+rise+vary(key)*31+side*vary('fork')*19+sag*46),
    };
    const dx=tip.x-base.x,dy=tip.y-base.y;
    const axis:Axis=[base,
      {x:base.x+dx*(.36+.24*vary(key+' fork')),y:base.y+dy*(.28+.2*vary(key+' rise'))},
      {x:tip.x+side*(4+23*vary(key+' bow')),y:tip.y-dy*.34},
      tip];
    return {axis,side};
  });
  return {stem,nodes,shoots,sag};
}
