import type { Looks, Part } from '../../src/drawing/looks';
import { variationOf } from '../../src/drawing/variation';
import { oval } from '../landscape/specimen';
import { stroke } from '../landscape/ink';
import { flowerState } from './profiles';

type Pen=CanvasRenderingContext2D;
const {sin,cos,PI}=Math;
const palettes={
  red:['#841d21','#dd3926','#ff7951','#ffcb8d'],
  yellow:['#ac470e','#eb8a09','#ffca29','#fff499'],
  white:['#a88251','#efe1bd','#fffbea','#ffffff'],
};

function leaf(c:Pen,p:Part,length:number,angle:number,facing:number,age:number,detail:boolean){
  c.save(); c.rotate(angle); c.scale(length,facing*length);
  const cup=p.leafForm==='cupped';
  const w=cup ? .149 : .212;
  const shape=new Path2D();
  shape.moveTo(0,0);
  shape.bezierCurveTo(.24,-w*1.23,.58,-w*1.59,1,cup ? -.24 : .035);
  shape.bezierCurveTo(.81,w*.68,.36,w*1.69,0,0);
  const wash=c.createLinearGradient(.45,-w,.52,w);
  const old=age>.52;
  wash.addColorStop(0,old?'#f1be5b':cup?'#aac066':'#b3cb65');
  wash.addColorStop(.46,old?'#ae712f':cup?'#447542':'#558141');
  wash.addColorStop(.49,old?'#83522b':cup?'#294d36':'#315c41');
  wash.addColorStop(1,old?'#613821':'#183d31');
  c.fillStyle=wash;c.fill(shape);
  c.clip(shape);
  if(detail){
    for(let i=0;i<14;i++){
      const x=.05+i*.063, y=cup?-.24*x**4:.035*x*x;
      for(const side of [-1,1]){
        stroke(c,'#ebed9744',.009,x,y,x+.108,y+side*w*.37,x+.19,y+side*w*.87);
        for(let j=0;j<p.hairs*6;j++) {
          const h=side*w*(.34+j*.13);
          stroke(c,'#fffadb59',.008,x,h,x+.038,h-.01);
        }
      }
    }
  }
  c.beginPath();c.moveTo(0,0);c.bezierCurveTo(.43,0,.69,.017,1,cup?-.24:.035);
  c.strokeStyle='#d9dc8eca';c.lineWidth=.018;c.stroke();
  c.restore();
}

function head(c:Pen,l:Looks,i:number,detail:boolean){
  const state=flowerState(l,i);
  const [deep,base,light,tip]=palettes[l.plant.flowerColour??'red'] as [string,string,string,string];
  if(state==='pod'||state==='spent'){
    for(let j=-2;j<=2;j++){
      oval(c,j*3,0,2.3,10,'#8a572a',j*.62);
      if(state==='pod') oval(c,j*2.2,-10,4,13,j%2?'#92592d':'#ce9141',j*.32);
    }
    if(state==='pod') stroke(c,'#fae695',1.2,1,0,1,-20);
    return;
  }
  if(state==='bud'){
    oval(c,0,-7,7,13,base);
    oval(c,2,-13,3,5,light);
    for(let j=-1;j<2;j++) oval(c,j*4,0,4,10,j?'#385831':'#779037',j*.48);
    return;
  }
  const rings=l.plant.petalForm==='double'?3:1;
  for(let layer=0;layer<rings;layer++){
    const count=rings===1?7:13-layer*2;
    for(let j=0;j<count;j++){
      c.save();c.rotate(j*2*PI/count+layer*.29+.043*sin(i+j));
      const r=(1-layer*.21)*(.95+.07*sin(i*7+j*3));
      c.scale(r*(rings===1?1:.68),r);
      const wash=c.createLinearGradient(0,1,0,-33);
      wash.addColorStop(0,deep);wash.addColorStop(.48,base);wash.addColorStop(.86,light);wash.addColorStop(1,tip);
      c.fillStyle=wash;
      c.beginPath();c.moveTo(0,0);c.bezierCurveTo(-6,-4,-22,-27,-5,-32);
      c.quadraticCurveTo(-1,-33,1,-30);c.bezierCurveTo(13,-36,21,-18,0,0);c.fill();
      if(detail){
        for(let n=-3;n<=3;n++) stroke(c,n%2?'#ffffff43':'#69262126',.58,0,-3,n*2.5,-18,n*2.9,-27+Math.abs(n)*1.5);
        oval(c,-6,-25,1.4,4,'#fff7db66',-.39);
      }
      c.restore();
    }
  }
  oval(c,0,0,9,9,'#6a3916');
  for(let j=0;j<(detail?48:12);j++){
    const r=Math.sqrt(j/(detail?48:12))*9;
    oval(c,r*cos(j*2.4),r*sin(j*2.4),1.6,1.6,j%3?'#ffbd30':'#ffe59a');
  }
}

// Coordinates are local to each root. Moving joints carry their leaves and
// flower heads. Named variations keep neighbouring stages in registration.
export function drawAnnual(c:Pen,l:Looks,id:string,size:number,time:number,wind:number,wet:number){
  const vary=variationOf(id), detail=size>98;
  const scale=size/320, juvenile=l.leafPairs<2;
  const lean=vary('lean')*.058, sway=wind*.138;
  const sag=l.droop+wet*.22;
  const spine=(u:number)=>({
    x:320*(lean*u+sway*u*u+.026*sin(5*u+PI*vary('wave'))*u),
    y:-320*u*(1-sag*.41-sway*sway*.48)
  });
  const branch=(x:number,y:number,mx:number,my:number,tx:number,ty:number,width:number)=>{
    for(const [shift,r,ink] of [[0,1,'#35452b'],[.07,.7,l.browning>.4?'#976037':'#668039'],[.22,.18,'#e5cf79']] as const){
      const off=shift*width;
      c.beginPath();c.moveTo(x+off,y);c.quadraticCurveTo(mx+off,my,tx+off,ty);
      c.lineWidth=width*r;c.strokeStyle=ink;c.stroke();
    }
  };
  c.save();c.scale(scale,scale);c.lineCap='round';
  const top=spine(1),middle=spine(.5);
  middle.x-=sway*84;
  const root=(u:number)=>({x:2*(1-u)*u*middle.x+u*u*top.x,y:u*top.y});
  branch(0,0,middle.x,middle.y,top.x,top.y,juvenile?14:7);
  const pairCount=Math.ceil(l.leafPairs);
  if(!pairCount){
    for(const side of [-1,1]){
      c.save();c.translate(top.x,top.y);c.scale(side,1);c.rotate(-.49+vary('cotyledon'+side)*.1);
      const wash=c.createLinearGradient(0,-56,0,56);
      wash.addColorStop(0,'#bace69');wash.addColorStop(.5,'#89a950');wash.addColorStop(1,'#416c3b');
      c.fillStyle=wash;c.beginPath();c.ellipse(79,0,81,49,0,0,2*PI);c.fill();
      stroke(c,'#46642d',4,0,0,127,0);c.restore();
    }
  }
  for(let i=0;i<pairCount;i++){
    if(i<l.fallenLeafPairs) continue;
    const u=.115+.68*i/Math.max(1.6,pairCount-1);
    const start=root(u);
    for(const side of [-1,1]){
      const v=vary('leaf '+i+' '+side+' angle');
      const flutter=wind*sin(time*4+i+side)*.11;
      const len=(juvenile?131:96)*(1+v*.15-u*.26)*(i%2 ? .78:1)*Math.min(1,l.leafPairs-i);
      c.save();c.translate(start.x,start.y);c.scale(side,1);
      leaf(c,l.plant,len,-.23-u*.45+v*.23+flutter+sag,1,l.browning*(1.62-u),detail);
      c.restore();
    }
  }
  if(pairCount && !l.flowers.buds){
    for(const side of [-1,1]){
      c.save();c.translate(top.x,top.y);c.scale(side,1);
      leaf(c,l.plant,juvenile?51:34,-.88+side*.14,1,0,detail);c.restore();
    }
  }
  const points=[top];
  for(let i=0;i<l.sideShoots;i++){
    const side=i%2?1:-1;
    const u=.21+i*.104;
    const base=root(u), v=vary('shoot'+i);
    const x=top.x*.75+side*(109-17*Math.floor(i/2)+v*7);
    const rise=[133,117,59,51,89][i]??65;
    const y=top.y+rise+v*8+sag*54;
    branch(base.x,base.y,x,base.y-38,x,y,4.2);
    points.push({x,y});
    for(const sign of [-1,1]){
      c.save();c.translate(x+(base.x-x)*.0625,y*.5625+(base.y-38)*.375+base.y*.0625);c.scale(sign,1);
      leaf(c,l.plant,43+v*6,-.62+v*.16+sag,1,l.browning,detail);c.restore();
    }
  }
  const blooms:{x:number;y:number}[]=[];
  const heads:{x:number;y:number}[]=[];
  for(let i=0;i<l.flowers.buds;i++){
    let {x,y}=points[i%points.length]!;
    if(i>=points.length){
      const tx=x+(x>top.x?-1:1)*(i===points.length?25:54),ty=y+55;
      branch(x,y+17,tx,y+33,tx,ty,3.5);x=tx;y=ty;
    }
    heads.push({x,y});
  }
  for(const [i,{x,y}] of heads.entries()){
    c.save();c.translate(x,y);c.rotate(vary('flower'+i)*.55+wind*.19);
    const radius=(l.flowers.buds>7 ? .82 : .94)+vary('r'+i)*.14;
    c.scale(radius,radius*(.79+vary('face'+i)*.15-wet*.17));head(c,l,i,detail);c.restore();
    if(flowerState(l,i)==='flower') blooms.push({x:x*scale,y:y*scale});
  }
  c.restore();
  return blooms;
}
