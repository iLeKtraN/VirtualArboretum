import type { Looks, Part } from '../../src/drawing/looks';
import { variationOf } from '../../src/drawing/variation';
import { oval } from '../landscape/specimen';
import { stroke } from '../landscape/ink';
import { along, architecture, type Axis } from './architecture';
import { flowerState } from './profiles';

type Pen=CanvasRenderingContext2D;
const {sin,cos,PI}=Math;
const palettes={
  red:['#841d21','#dd3926','#ff7951','#ffcb8d'],
  yellow:['#ac470e','#eb8a09','#ffca29','#fff499'],
  white:['#a88251','#efe1bd','#fffbea','#ffffff'],
};

function leaf(c:Pen,p:Part,length:number,angle:number,facing:number,age:number,detail:boolean,curl=0){
  c.save(); c.rotate(angle); c.scale(length,facing*length);
  const cup=p.leafForm==='cupped';
  const w=cup ? .149 : .212;
  const tip=(cup ? -.24 : .035)+curl;
  const shape=new Path2D();
  shape.moveTo(0,0);
  shape.bezierCurveTo(.24,-w*1.23,.58,-w*1.59+curl*.55,1,tip);
  shape.bezierCurveTo(.81,w*.68+curl*.78,.36,w*1.69,0,0);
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
      const x=.05+i*.063, y=tip*x**3;
      for(const side of [-1,1]){
        stroke(c,'#ebed9744',.009,x,y,x+.108,y+side*w*.37,x+.19,y+side*w*.87);
        for(let j=0;j<p.hairs*6;j++) {
          const h=side*w*(.34+j*.13);
          stroke(c,'#fffadb59',.008,x,h,x+.038,h-.01);
        }
      }
    }
  }
  c.beginPath();c.moveTo(0,0);c.bezierCurveTo(.43,0,.69,.017,1,tip);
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
  const {stem,nodes,shoots,sag}=architecture(l,id,wind,wet);
  const branch=([a,b,d,e]:Axis,width:number)=>{
    for(const [shift,r,ink] of [[0,1,'#35452b'],[.07,.7,l.browning>.4?'#976037':'#668039'],[.22,.18,'#e5cf79']] as const){
      const off=shift*width;
      c.beginPath();c.moveTo(a.x+off,a.y);c.bezierCurveTo(b.x+off,b.y,d.x+off,d.y,e.x+off,e.y);
      c.lineWidth=width*r;c.strokeStyle=ink;c.stroke();
    }
  };
  c.save();c.scale(scale,scale);c.lineCap='round';
  const top=stem[3];
  branch(stem,juvenile?14:7);
  const pairCount=Math.ceil(l.leafPairs);
  if(!pairCount){
    for(const side of [-1,1]){
      c.save();c.translate(top.x,top.y);c.scale(side,1);c.rotate(-.49+vary('cotyledon'+side)*.24);
      const wash=c.createLinearGradient(0,-56,0,56);
      wash.addColorStop(0,'#bace69');wash.addColorStop(.5,'#89a950');wash.addColorStop(1,'#416c3b');
      c.fillStyle=wash;c.beginPath();c.ellipse(79,0,81,49,0,0,2*PI);c.fill();
      stroke(c,'#46642d',4,0,0,127,0);c.restore();
    }
  }
  for(let i=0;i<pairCount;i++){
    if(i<l.fallenLeafPairs) continue;
    const {u,point,blades}=nodes[i]!;
    for(const {side,length,angle,facing,curl} of blades){
      const flutter=wind*sin(time*4+i+side)*.11;
      c.save();c.translate(point.x,point.y);c.scale(side,1);
      leaf(c,l.plant,length,angle+flutter,facing,l.browning*(1.62-u),detail,curl);
      c.restore();
    }
  }
  if(pairCount && !l.flowers.buds){
    for(const side of [-1,1]){
      c.save();c.translate(top.x,top.y);c.scale(side,1);
      leaf(c,l.plant,(juvenile?51:34)*(1+vary('terminal'+side)*.23),-.88+side*.24+vary('tip')*.21,1,0,detail);c.restore();
    }
  }
  const axes=[stem];
  for(const [i,{axis,side}] of shoots.entries()){
    branch(axis,4.2);
    axes.push(axis);
    for(const sign of [-1,1]){
      const key='lateral '+i+' '+sign;
      const {x,y}=along(axis,.54+.19*vary(key+' node'));
      c.save();c.translate(x,y);c.scale(sign,1);
      const length=(sign===side?36:46)+vary(key+' length')*11;
      leaf(c,l.plant,length,-.68+vary(key+' angle')*.44+sag,.87+.24*vary(key+' roll'),l.browning,detail,.14*vary(key+' curl'));
      c.restore();
    }
    if(!l.flowers.buds){
      // Unopened shoot tips carry two unequal, still unfolding blades.
      const tip=axis[3], neck=along(axis,.82);
      const tilt=Math.atan2(tip.x-neck.x,neck.y-tip.y)*.56;
      c.save();c.translate(tip.x,tip.y);c.rotate(tilt);
      for(const sign of [-1,1]){
        c.save();c.scale(sign,1);
        leaf(c,l.plant,25+10*vary('tip length '+i+sign),-.87+.26*vary('tip angle '+i+sign),.86,0,detail);
        c.restore();
      }
      c.restore();
    }
  }
  const blooms:{x:number;y:number}[]=[];
  const heads:{x:number;y:number}[]=[];
  for(let i=0;i<l.flowers.buds;i++){
    const axis=axes[i%axes.length]!;
    let {x,y}=axis[3];
    if(i>=axes.length){
      const leader=i%axes.length===0;
      const tx=leader ? x-Math.sign(vary('tilt'))*39 : x-(shoots[i%axes.length-1]?.side??1)*54;
      const ty=y+(leader?56:47);
      const base=along(axis,leader ? .62 : .24);
      const lift=Math.min(29,Math.abs(ty-base.y)*.42);
      branch([base,{x:base.x+(tx-base.x)*.6,y:base.y-lift*.42},{x:tx,y:ty+lift},{x:tx,y:ty}],3.5);
      x=tx;y=ty;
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
