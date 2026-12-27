import { type Plant, random, path } from './garden';
import { specimen, oval } from './specimen';

type Location = [number,number];
const {sin,cos} = Math;
const tau=2*Math.PI;

export class Landscape {
  private readonly c: CanvasRenderingContext2D;
  private readonly cache=new Map<Plant,HTMLCanvasElement>();
  private hits:{x:number;y:number;r:number;plant:Plant}[]=[];
  private w=0;
  private h=0;
  private scale=1;
  private offset:Location=[0,0];
  private horizonY=0;
  private frame=0;
  private zoom=1;
  private yaw=0;
  solid=false;
  inside=false;
  weather=0;
  plants:Plant[]=[];
  focus?:Plant;

  constructor(canvas:HTMLCanvasElement) {
    this.c=canvas.getContext('2d')!;
    new ResizeObserver(()=>{
      this.w=canvas.clientWidth; this.h=canvas.clientHeight;
      const ratio=Math.min(devicePixelRatio,2);
      canvas.width=this.w*ratio; canvas.height=this.h*ratio;
      this.c.setTransform(ratio,0,0,ratio,0,0);
      this.invalidate();
    }).observe(canvas);
  }

  invalidate() {
    if(this.frame) return;
    this.frame=requestAnimationFrame(()=>{this.frame=0; this.paint()});
  }

  reset() {
    this.offset=[0,0]; this.zoom=1;
    this.focus=undefined;
    this.rotate(-this.yaw);
  }

  overview() {
    this.reset();
    this.zoom=Math.min(1,this.w/(this.inside ? 8.5 : 22)/this.baseScale());
  }

  private baseScale() {
    return Math.min(this.w/(this.inside ? 7 : 9),this.h/(this.inside ? 9 : 14));
  }

  rotate(angle:number) {
    this.yaw+=angle;
    this.cache.clear();
    if(this.focus) this.locate(this.focus);
    this.invalidate();
  }

  pan(x:number,y:number) {
    this.focus=undefined;
    this.offset[0]+=x;
    this.offset[1]+=y;
    this.invalidate();
  }

  magnify(by:number, x=this.w/2, y=this.h/2) {
    const next=Math.min(5,Math.max(.36,this.zoom*by));
    const factor=1-next/this.zoom;
    this.pan((x-this.w/2-this.offset[0])*factor,(y-this.h*.62-this.offset[1])*factor);
    this.zoom=next;
  }

  locate(plant:Plant) {
    const height=plant.height+(this.inside ? .29 : 0);
    this.zoom=Math.min(5,Math.min(this.h*.46,this.w*.76)/(this.baseScale()*height));
    this.focus=plant;
    this.invalidate();
  }

  hit(x:number,y:number) {
    // Nearby small plants win over the edges of large crowns.
    return this.hits.filter(h=>Math.hypot(x-h.x,y-h.y)<h.r)
      .sort((a,b)=>a.r-b.r)[0]?.plant;
  }

  private point(x:number,z:number):Location {
    return [this.w/2+this.offset[0]+this.scale*(x*cos(this.yaw)-z*sin(this.yaw)),
      this.h*.62+this.offset[1]+this.scale*.52*(x*sin(this.yaw)+z*cos(this.yaw))];
  }

  private horizon() {
    const {w,h,c}=this;
    const rand=random(88);
    const sky=c.createLinearGradient(0,0,0,h*.38);
    sky.addColorStop(0,'#93c9d2');sky.addColorStop(.75,'#f9e7bb');sky.addColorStop(1,'#fcf0ce');
    c.fillStyle=sky;c.fillRect(0,0,w,h);
    const sun=c.createRadialGradient(w*.72,h*.19,0,w*.72,h*.19,h*.22);
    sun.addColorStop(0,'#fff9d9');sun.addColorStop(1,'#fff2ba00');c.fillStyle=sun;c.fillRect(0,0,w,h);
    oval(c,w*.72,h*.19,h*.034,h*.034,'#ffffea');
    for(let layer=0;layer<3;layer++){
      c.fillStyle=['#b6c6b0','#88a999','#658e7b'][layer]!;
      c.beginPath(); c.moveTo(0,h);
      for(let x=0;x<w+5;x+=4){
        const u=x/h+layer*3-this.offset[0]*.00012;
        const y=h*(.245+.042*layer+.029*cos(9*u)+.019*sin(18*u)+.006*cos(35*u)+rand()*.003);
        c.lineTo(x,y);
      }
      c.lineTo(w,h);c.fill();
    }
    for(let i=0;i<Math.floor(w/3);i++){
      const x=rand()*w,y=h*(.395+.02*sin(x*.035));
      const size=h*(.025+rand()*.07+.018*sin(x*.045));
      c.fillStyle=['#4c806d','#608670','#6f9472'][i%3]!;
      for(let j=0;j<3;j++){
        c.beginPath();c.moveTo(x,y-size+j*size*.24);c.lineTo(x-size*.19,y-size*.42+j*size*.24);
        c.lineTo(x+size*.19,y-size*.42+j*size*.24);c.fill();
      }
    }
    if(this.inside){
      c.fillStyle='#f5f1d6aa';c.fillRect(0,0,w,h);
      c.strokeStyle='#386e601f';c.lineWidth=4;
      for(let i=0;i<=8;i++){
        const x=w*i/8;
        c.beginPath();c.moveTo(x,0);c.lineTo(x*.7+w*.15,h*.2);c.lineTo(x*.7+w*.15,h*.5);c.stroke();
      }
      c.fillStyle='#fffef24a';
      c.beginPath();c.moveTo(w*.47,0);c.lineTo(w*.65,0);c.lineTo(w*.28,h*.5);c.lineTo(0,h*.5);c.fill();
    }
  }

  private terrain() {
    const {c,w,h,scale,inside}=this;
    const rand=random(913);
    const edge=this.horizonY;
    c.save();
    c.beginPath();c.rect(0,edge,w,h-edge);c.clip();
    const grass=c.createLinearGradient(0,edge,0,h);
    grass.addColorStop(0,inside?'#c4ba94':'#a5ba79');
    grass.addColorStop(.55,inside?'#e9dcb8':'#bbca7d');
    grass.addColorStop(1,inside?'#958466':'#659450');
    c.fillStyle=grass;c.fillRect(0,edge,w,h);
    if(inside) {
      c.strokeStyle='#836b502b';c.lineWidth=1;
      for(let i=-26;i<=26;i++) {
        c.beginPath();c.moveTo(...this.point(-30,i));c.lineTo(...this.point(30,i));
        c.moveTo(...this.point(i,-30));c.lineTo(...this.point(i,30));c.stroke();
      }
    } else {
      for(let i=0;i<290;i++) {
        const [x,y]=this.point(rand()*34-17,rand()*32-16);
        oval(c,x,y,scale*(.3+rand()*2.4),scale*(.16+rand()*.56),i%2?'#edf39623':'#46754513');
      }
      // Banks of a single winding gravel path, shared by both cameras.
      for(const [width,colour] of [[1.03,'#a8a062'],[.94,'#dac388'],[.76,'#e7d49d']] as const){
        c.beginPath();
        for(const sign of [1,-1]) for(let i=-200;i<=200;i++){
          const z=sign*i/10;
          c.lineTo(...this.point(path(z)+sign*width*(1+.08*sin(z*3)),z));
        }
        c.fillStyle=colour;c.fill();
      }
      for(let i=0;i<6500;i++){
        const u=rand()*30-15,v=rand()*24-12;
        const [x,y]=this.point(u,v);
        if(x<0||x>w||y<edge||y>h) continue;
        const len=scale*(.02+rand()*.05);
        if(Math.abs(u-path(v))<.94){
          oval(c,x,y,len,len*.38,i%2?'#fff6d55c':'#8f703938');
        }else{
          c.strokeStyle=i%2?'#56874388':'#f3ee927d';
          c.lineWidth=Math.max(.8,len*.25);
          c.beginPath();c.moveTo(x-len*.7,y-len);c.lineTo(x,y);c.lineTo(x+len*.3,y-len*1.5);c.stroke();
          if(i%8===0) oval(c,x,y-len,len*.48,len*.4,i%16?'#fffbe0':'#ffe06a');
        }
      }
    }
    c.restore();
  }

  private lighting() {
    const {c,w,h,weather,inside}=this;
    if(!weather) return;
    const rand=random(446);
    c.fillStyle=weather===2?(inside?'#13283780':'#081b3ebd'):(inside?'#546e831d':'#23495a59');
    c.fillRect(0,0,w,h);
    if(weather===1){
      c.strokeStyle='#e5f8ff80';c.lineWidth=1;c.beginPath();
      for(let i=0;i<w*.55;i++){
        const x=rand()*w,y=rand()*h*(inside?.35:1);
        c.moveTo(x,y);c.lineTo(x-2,y+rand()*13+3);
      }
      c.stroke();
    }else{
      for(let i=0;i<110;i++) oval(c,rand()*w,rand()*h*.23,.8,.8,'#fff8ceac');
      if(!inside) for(let i=0;i<34;i++){
        const x=rand()*w,y=h*(.46+.52*rand());
        const glow=c.createRadialGradient(x,y,0,x,y,9);
        glow.addColorStop(0,'#fef9a6');glow.addColorStop(.2,'#e5ee7855');glow.addColorStop(1,'#effc9a00');
        c.fillStyle=glow;c.fillRect(x-9,y-9,18,18);
      }
    }
  }

  private paint() {
    const {w,h,c,inside,solid,focus}=this;
    if(!w||!h) return;
    this.scale=this.zoom*this.baseScale();
    if(focus){
      this.offset=[0,0];
      const [x,y]=this.point(focus.position[0],focus.position[2]);
      this.offset=[w/2-x,h*.48-y+(focus.height+(inside ? .29 : 0))*this.scale*.46];
    } else {
      const limit=this.scale*(inside?5:11);
      this.offset=[Math.max(-limit,Math.min(limit,this.offset[0])),Math.max(-limit*.55,Math.min(limit*.55,this.offset[1]))];
    }
    const positions=this.plants.map(plant=>{
      const [x,y]=this.point(plant.position[0],plant.position[2]);
      return {plant,x,y,size:this.scale*plant.height};
    });
    // The ground must extend underneath distant specimens after camera rotation.
    this.horizonY=Math.max(0,Math.min(h*.36,...positions.map(p=>p.y-this.scale*.3)));
    this.horizon();
    this.terrain();
    this.hits=[];
    const visible=positions.filter(({x,y,size})=>x+size>0&&x-size<w&&y+size*.24>0&&y-size*1.35<h)
      .sort((a,b)=>a.y-b.y);
    for(const {x,y,size} of visible) {
      oval(c,x+size*.25,y+size*.036,size*.55,size*.11,'#243f2b2b',.12);
      oval(c,x,y,size*.38,size*.077,'#253d303d');
    }
    for(const {plant,x,y,size} of visible) {
      let image=this.cache.get(plant);
      if(!image) {
        image=specimen(plant,solid,this.yaw,plant.kind==='Tree'?330:180);
        this.cache.set(plant,image);
      }
      const pot=inside?this.scale*.29:0;
      if(pot){
        c.fillStyle='#aa6242';c.beginPath();c.moveTo(x-pot,y-pot);c.lineTo(x-pot*.7,y);c.lineTo(x+pot*.7,y);c.lineTo(x+pot,y-pot);c.fill();
        c.fillStyle='#d59266';c.fillRect(x-pot,y-pot,2*pot,pot*.21);
        oval(c,x,y-pot,pot,.17*pot,'#77492f');
      }
      if(focus===plant) {
        c.strokeStyle='#fff8cf';c.lineWidth=2;c.beginPath();c.ellipse(x,y,size*.51,size*.135,0,0,tau);c.stroke();
      }
      if(focus && focus!==plant && y>h*.5 && Math.abs(x-w/2)<size*.65+focus.height*this.scale*.4) {
        c.globalAlpha=.28;
      }
      c.drawImage(image,x-size,y-size*1.36-pot,size*2,size*1.65);
      c.globalAlpha=1;
      const r=Math.max(20,size*(plant.kind==='Tree' ? .41 : .51));
      this.hits.push({x,y:y-size*.51-pot,r,plant},{x,y:y-pot*.55,r:Math.max(18,r*.52),plant});
      if(plant.kind==='Tree') this.hits.push({x,y:y-size*.82,r:r*.65,plant});
    }
    this.lighting();
  }
}
