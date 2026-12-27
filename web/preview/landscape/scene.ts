import { drawAnnual } from '../botany/annual';
import { profiles } from '../botany/profiles';
import { type Plant, random, ground, shelter } from './garden';
import { tone, oval } from './specimen';

import { Pond } from './pond';
import { Tree } from './ink';
import { Growth, blossom } from './growth';
import { Climate } from './weather';
import { sky, illumination, rain, visitors, type Perch } from './atmosphere';

type Source = Perch & {plant:Plant;floor:number};
type Location = [number,number];
const {sin,cos} = Math;
const tau=2*Math.PI;

export class Landscape {
  private readonly c: CanvasRenderingContext2D;
  private readonly cache=new Map<Plant,Growth>();
  readonly climate=new Climate();
  private readonly backdrop=document.createElement('canvas');
  private readonly pond=new Pond();
  private readonly trees=new Map<Plant,Tree>();
  private drift:(Source & {start:number;phase:number;air:number;landed?:number})[]=[];
  private nextFall=0;
  private dirty=true;
  private previous=0;
  private blocked=false;
  private paused=false;
  private hits:{x:number;y:number;r:number;plant:Plant}[]=[];
  private w=0;
  private h=0;
  private scale=1;
  private offset:Location=[0,0];
  private horizonY=0;
  private frame=0;
  private zoom=1;
  private fit=false;
  private yaw=0;
  get inside(){return this.climate.inside}
  set inside(v:boolean){
    this.climate.inside=v;
  }
  plants:Plant[]=[];
  focus?:Plant;

  constructor(canvas:HTMLCanvasElement) {
    this.c=canvas.getContext('2d')!;
    new ResizeObserver(()=>{
      this.w=canvas.clientWidth; this.h=canvas.clientHeight;
      const ratio=Math.min(devicePixelRatio,1.65);
      canvas.width=this.w*ratio; canvas.height=this.h*ratio;
      this.c.setTransform(ratio,0,0,ratio,0,0);
      if(this.fit) this.fitOverview();
      this.invalidate();
    }).observe(canvas);
    document.addEventListener('visibilitychange',()=>{
      this.previous=0;
      if(!document.hidden) this.schedule();
    });
  }

  pause(value:boolean) {
    this.paused=value;
    this.previous=0;
    this.schedule();
  }

  block(value:boolean) {
    this.blocked=value;
    this.previous=0;
    this.schedule();
  }

  refresh() {
    if(this.paused) this.climate.advance(0,true);
    if(!this.climate.litter) this.drift=[];
    this.previous=0;
    this.schedule();
  }

  invalidate() {
    this.dirty=true;
    this.drift=[];
    this.schedule();
  }

  private schedule() {
    if(this.frame || this.blocked || document.hidden) return;
    this.frame=requestAnimationFrame(now=>{
      this.frame=0;
      if(this.blocked || document.hidden) return;
      const elapsed=this.previous?now-this.previous:0;
      if(this.dirty || !this.previous || elapsed>=32) {
        this.previous=now;
        if(!this.paused) this.climate.advance(Math.min(.1,elapsed/1000));
        this.paint();
        this.dirty=false;
      }
      if(!this.paused) this.schedule();
    });
  }

  reset() {
    this.fit=false;
    this.offset=[0,0]; this.zoom=1;
    this.focus=undefined;
    this.yaw=0;
    this.invalidate();
  }

  overview() {
    this.reset();
    this.fit=true;
    this.fitOverview();
  }

  private fitOverview() {
    if(!this.w || !this.h) return;
    this.zoom=this.inside?Math.min(1,this.w/8.5/this.baseScale()):1;
  }

  private baseScale() {
    return Math.min(this.w/(this.inside ? 7 : 9),this.h/(this.inside ? 9 : 14));
  }

  rotate(angle:number) {
    if(!this.inside && angle){
      this.zoom=Math.max(this.zoom,1.38);
      this.pan(-Math.sign(angle)*this.w*.35,0);
      return;
    }
    this.yaw+=angle;
    if(this.focus) this.locate(this.focus);
    this.invalidate();
  }

  pan(x:number,y:number) {
    this.fit=false;
    this.focus=undefined;
    this.offset[0]+=x;
    this.offset[1]+=y;
    this.invalidate();
  }

  magnify(by:number, x=this.w/2, y=this.h/2) {
    this.fit=false;
    const next=Math.min(this.inside?5:12,Math.max(this.inside ? .36 : 1,this.zoom*by));
    const factor=1-next/this.zoom;
    this.pan((x-this.w/2-this.offset[0])*factor,(y-this.h*(this.inside ? .62 : .5)-this.offset[1])*factor);
    this.zoom=next;
  }

  locate(plant:Plant) {
    this.fit=false;
    const height=plant.height+(this.inside ? .29 : 0);
    this.zoom=Math.min(5,Math.min(this.h*.46,this.w*.76)/(this.baseScale()*height));
    if(!this.inside){
      this.zoom=Math.max(1,Math.min(12,Math.min(this.h*.56,this.w*.74)/(ground(plant).size*this.unit())));
    }
    this.focus=plant;
    this.invalidate();
  }

  hit(x:number,y:number) {
    // Nearby small plants win over the edges of large crowns.
    return this.hits.filter(h=>Math.hypot(x-h.x,y-h.y)<h.r)
      .sort((a,b)=>Number(b.plant===this.focus)-Number(a.plant===this.focus)||a.r-b.r)[0]?.plant;
  }

  private unit(){
    return Math.max(this.w/1800,this.h/1000);
  }

  private gardenView(){
    const {w,h,c,climate,focus}=this;
    const k=this.unit()*this.zoom;
    this.scale=k*90;
    const tx=w/2-900*k,ty=h/2-500*k;
    if(focus){
      const {x,y,size}=ground(focus);
      this.offset=[(900-x)*k,(500-y+size*.48)*k];
    }
    const x=Math.max(2*tx,Math.min(0,tx+this.offset[0]));
    const y=Math.max(2*ty,Math.min(0,ty+this.offset[1]));
    this.offset=[x-tx,y-ty];
    this.horizonY=Math.min(h,Math.max(0,y+k*540));
    c.save();c.translate(x,y);c.scale(k,k);
    this.pond.draw(c,-.34*this.offset[0]/k,climate);
    // Reeds share the same wind field as the plants at the shoreline.
    for(const [u,v] of [[519,765],[645,849],[987,825],[1210,774]] as const){
      const breeze=climate.flow((u-900)/80,(v-700)/40);
      for(let i=0;i<32;i++){
        const ax=u+sin(i*7)*33;
        const length=24+19*cos(i*17);
        c.lineWidth=2.3;
        c.strokeStyle=['#435332','#929e43','#c6b754'][i%3]!;
        c.beginPath();c.moveTo(ax,v);
        c.quadraticCurveTo(ax,v-length*.86,ax+cos(i)*12+length*breeze*.5,v-length);c.stroke();
      }
    }
    c.restore();
    return this.plants.map(plant=>{
      const root=ground(plant);
      return {plant,x:x+k*root.x,y:y+k*root.y,size:k*root.size};
    });
  }

  private point(x:number,z:number):Location {
    return [this.w/2+this.offset[0]+this.scale*(x*cos(this.yaw)-z*sin(this.yaw)),
      this.h*.62+this.offset[1]+this.scale*.52*(x*sin(this.yaw)+z*cos(this.yaw))];
  }

  private background() {
    const {w,h,backdrop}=this;
    backdrop.width=this.c.canvas.width;
    backdrop.height=this.c.canvas.height;
    const c=backdrop.getContext('2d')!;
    c.scale(backdrop.width/w,backdrop.height/h);
    const rand=random(88);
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
    const {w,h}=this;
    const c=this.backdrop.getContext('2d')!;

    const edge=this.horizonY;
    c.save();
    c.beginPath();c.rect(0,edge,w,h-edge);c.clip();
    const grass=c.createLinearGradient(0,edge,0,h);
    grass.addColorStop(0,'#c4ba94');
    grass.addColorStop(.55,'#e9dcb8');
    grass.addColorStop(1,'#958466');
    c.fillStyle=grass;c.fillRect(0,edge,w,h);
    {
      c.strokeStyle='#836b502b';c.lineWidth=1;
      for(let i=-26;i<=26;i++) {
        c.beginPath();c.moveTo(...this.point(-30,i));c.lineTo(...this.point(30,i));
        c.moveTo(...this.point(i,-30));c.lineTo(...this.point(i,30));c.stroke();
      }
    }
    c.restore();
  }

  private falling(sources:Source[]) {
    const {c,climate,scale}=this;
    if(this.inside || !climate.litter) return;
    const {time,air}=climate;
    if(sources.length && time>=this.nextFall && !this.paused){
      const rand=random(1+Math.floor(time*1000));
      const trees=sources.filter(s=>s.plant.kind==='Tree');
      const pool=trees.length && rand()<.48 ? trees : sources;
      const source=pool[Math.floor(rand()*pool.length)]!;
      this.drift.push({...source,start:time,phase:rand()*tau,air});
      this.nextFall=time+.45+rand();
    }
    this.drift=this.drift.filter(piece=>time-piece.start<5.6);
    for(const piece of this.drift){
      const age=time-piece.start;
      const f=Math.min(1,age/3.6);
      const a=piece.phase+f*14;
      const leaf=piece.plant.kind==='Tree';
      const r=Math.max(2,scale*(leaf ? .105 : .048));
      if(f===1) piece.landed??=air;
      const x=piece.x+scale*(((piece.landed??air)-piece.air)*.68+.21*f*sin(a));
      const y=piece.y+(piece.floor-piece.y)*f**1.17;
      c.globalAlpha=Math.min(1,(5.6-age)/2);
      oval(c,x,y,r,r*(.39+.22*cos(a)),leaf?'#ba742e':tone(blossom(piece.plant),1),a*.6);
    }
    c.globalAlpha=1;
  }

  private greenhouseView() {
    const {w,h,c,inside,climate,focus}=this;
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
    if(this.dirty){
      this.background();
      this.terrain();
    }
    c.drawImage(this.backdrop,0,0,w,h);
    rain(c,w,h,climate,this.horizonY);
    return positions;
  }

  private paint() {
    const {w,h,c,inside,climate,focus}=this;
    if(!w||!h) return;
    sky(c,w,h,climate);
    const positions=inside ? this.greenhouseView() : this.gardenView();
    const targets:Perch[]=[], sources:Source[]=[];
    this.hits=[];
    const visible=positions.filter(({x,y,size})=>x+size>0&&x-size<w&&y+size*.24>0&&y-size*1.35<h)
      .sort((a,b)=>a.y-b.y);
    for(const {x,y,size,plant} of visible) {
      c.globalAlpha=1-.6*climate.cover;
      const sway=climate.flow(plant.position[0],plant.position[2]);
      oval(c,x+size*(-.25+.09*sway-.22*climate.amber),y+size*.036,size*.55,size*.11,'#243f2b2b',.12);
      c.globalAlpha=1;
      oval(c,x,y,size*.38,size*.077,'#253d303d');
    }
    const selected=positions.find(p=>p.plant===focus);
    const focusX=selected?.x??0, focusY=selected?.y??0;
    // Keep the inspected specimen legible when a foreground plant overlaps it.
    if(selected) visible.sort((a,b)=>Number(a===selected)-Number(b===selected));
    for(const {plant,x,y,size} of visible) {
      const pot=inside?this.scale*.29:0;
      if(pot){
        c.fillStyle='#aa6242';c.beginPath();c.moveTo(x-pot,y-pot);c.lineTo(x-pot*.7,y);c.lineTo(x+pot*.7,y);c.lineTo(x+pot,y-pot);c.fill();
        c.fillStyle='#d59266';c.fillRect(x-pot,y-pot,2*pot,pot*.21);
        oval(c,x,y-pot,pot,.17*pot,'#77492f');
      }
      if(!inside){
        oval(c,x,y,size*.22,size*.033,'#18271662');
      }
      if(focus===plant) {
        c.strokeStyle='#fff8cf';c.lineWidth=2;c.beginPath();c.ellipse(x,y,size*.32,size*.074,0,0,tau);c.stroke();
      }
      if(selected && y>focusY && y-size*1.12<focusY && Math.abs(x-focusX)<size*.7+selected.size*.28) {
        c.globalAlpha=selected.plant.kind==='Annual' ? .10 : .28;
      }
      c.save();
      c.translate(x,y-pot);
      let tips:{x:number;y:number}[];
      if(plant.kind==='Tree'){
        if(!this.trees.has(plant)) this.trees.set(plant,new Tree(plant));
        tips=this.trees.get(plant)!.draw(c,plant,size,climate);
      } else {
        const exposure=climate.shelter ? shelter(plant,this.plants,Math.sign(climate.speed)||climate.direction) : {wind:1,rain:1};
        if(!inside && profiles.some(p=>p.id===plant.seed)){
          const breeze=climate.bend(plant.position[0],plant.position[2],plant.height,plant.seed);
          tips=drawAnnual(c,plant.looks!,String(plant.seed),size,climate.time,breeze*exposure.wind,climate.wet*exposure.rain);
        }else{
          if(!this.cache.has(plant)) this.cache.set(plant,new Growth(plant));
          tips=this.cache.get(plant)!.draw(c,size,this.yaw,climate,exposure);
        }
      }
      c.restore();
      const tip=tips.length ? tips[plant.seed%tips.length] : undefined;
      if(tip && !inside) {
        const perch={x:x+tip.x,y:y-pot+tip.y,size};
        if(perch.x>0 && perch.x<w && perch.y>0 && perch.y<h) {
          if(plant.kind!=='Tree') targets.push(perch);
          sources.push({...perch,plant,floor:y});
        }
      }
      c.globalAlpha=1;
      const r=Math.max(20,size*(plant.kind==='Tree' ? .41 : .51));
      this.hits.push({x,y:y-size*.51-pot,r,plant},{x,y:y-pot*.55,r:Math.max(18,r*.52),plant});
      if(plant.kind==='Tree') this.hits.push({x,y:y-size*.82,r:r*.65,plant});
    }
    this.falling(sources);
    visitors(c,targets,climate);
    illumination(c,w,h,climate);
    if(!inside) rain(c,w,h,climate,this.horizonY);
  }
}
