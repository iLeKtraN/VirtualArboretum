import { Glasshouse } from './glasshouse';
import { drawAnnual } from '../botany/annual';
import { profiles } from '../botany/profiles';
import { type Plant, random, ground, shelter, underGlass, containers } from './garden';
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
  private glasshouse?:Glasshouse;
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
    this.offset=[0,0]; this.zoom=1;
    this.focus=undefined;

    this.invalidate();
  }

  overview() {
    this.reset();
  }

  look(direction:number) {
    if(this.w/this.unit()>1450)this.zoom=Math.max(this.zoom,1.38);
    this.pan(-direction*this.w*.35,0);
  }

  pan(x:number,y:number) {
    this.focus=undefined;
    this.offset[0]+=x;
    this.offset[1]+=y;
    this.invalidate();
  }

  magnify(by:number, x=this.w/2, y=this.h/2) {
    const next=Math.min(12,Math.max(1,this.zoom*by));
    const factor=1-next/this.zoom;
    this.pan((x-this.w/2-this.offset[0])*factor,(y-this.h*.5-this.offset[1])*factor);
    this.zoom=next;
  }

  locate(plant:Plant) {
    const {size}=this.inside?underGlass(plant):ground(plant);
    this.zoom=Math.max(1,Math.min(12,Math.min(this.h*.56,this.w*.74)/(size*this.unit())));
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
    const project=this.inside?underGlass:ground;
    const k=this.unit()*this.zoom;
    this.scale=k*90;
    const tx=w/2-900*k,ty=h/2-500*k;
    if(focus){
      const {x,y,size}=project(focus);
      this.offset=[(900-x)*k,(500-y+size*.48)*k];
    }
    const x=Math.max(2*tx,Math.min(0,tx+this.offset[0]));
    const y=Math.max(2*ty,Math.min(0,ty+this.offset[1]));
    this.offset=[x-tx,y-ty];
    this.horizonY=Math.min(h,Math.max(0,y+k*540));
    c.save();c.translate(x,y);c.scale(k,k);
    if(this.inside){
      this.glasshouse??=new Glasshouse(this.pond);
      this.glasshouse.draw(c,climate);
    }else this.outdoors(c,k);
    c.restore();
    return this.plants.map(plant=>{
      const root=project(plant);
      return {plant,x:x+k*root.x,y:y+k*root.y,size:k*root.size};
    });
  }

  private outdoors(c:CanvasRenderingContext2D,k:number){
    const {climate}=this;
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

  private paint() {
    const {w,h,c,inside,climate,focus}=this;
    if(!w||!h) return;
    sky(c,w,h,climate);
    const positions=this.gardenView();
    const targets:Perch[]=[], sources:Source[]=[];
    this.hits=[];
    const visible=positions.filter(({x,y,size})=>x+size>0&&x-size<w&&y+size*.24>0&&y-size*1.35<h)
      .sort((a,b)=>a.y-b.y);
    for(const {x,y,size,plant} of visible) {
      if(inside){
        oval(c,x,y,size*.18,size*.024,'#120e0666');
        continue;
      }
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
      c.translate(x,y);
      let tips:{x:number;y:number}[];
      if(plant.kind==='Tree'){
        if(!this.trees.has(plant)) this.trees.set(plant,new Tree(plant));
        tips=this.trees.get(plant)!.draw(c,plant,size,climate);
      } else {
        const exposure=climate.shelter ? shelter(plant,this.plants,Math.sign(climate.speed)||climate.direction) : {wind:1,rain:1};
        if(plant.kind==='Annual' && (inside || profiles.some(p=>p.id===plant.seed))){
          const breeze=climate.bend(plant.position[0],plant.position[2],plant.height,plant.seed);
          tips=drawAnnual(c,plant.looks!,String(plant.seed),size,climate.time,breeze*exposure.wind,climate.wet*exposure.rain);
        }else{
          if(!this.cache.has(plant)) this.cache.set(plant,new Growth(plant));
          tips=this.cache.get(plant)!.draw(c,size,0,climate,exposure);
        }
      }
      c.restore();
      const tip=tips.length ? tips[plant.seed%tips.length] : undefined;
      if(tip && !inside) {
        const perch={x:x+tip.x,y:y+tip.y,size};
        if(perch.x>0 && perch.x<w && perch.y>0 && perch.y<h) {
          if(plant.kind!=='Tree') targets.push(perch);
          sources.push({...perch,plant,floor:y});
        }
      }
      c.globalAlpha=1;
      const r=Math.max(20,size*(plant.kind==='Tree' ? .41 : .51));
      this.hits.push({x,y:y-size*.51,r,plant},{x,y:y,r:Math.max(18,r*.52),plant});
      if(inside&&plant.kind==='Shrub'){
        const radius=containers[plant.seed-40]![3]*this.scale/90;
        this.hits.push({x,y:y+radius*.65,r:radius*.74,plant});
      }
      if(plant.kind==='Tree') this.hits.push({x,y:y-size*.82,r:r*.65,plant});
    }
    this.falling(sources);
    visitors(c,targets,climate);
    illumination(c,w,h,climate);
    if(!inside) rain(c,w,h,climate,this.horizonY);
  }
}
