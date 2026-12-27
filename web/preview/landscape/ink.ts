import { random, type Plant } from './garden';
import { oval } from './specimen';
import type { Climate } from './weather';

type Pen=CanvasRenderingContext2D;
const {cos,sin}=Math;

export function sheet(w:number,h:number) {
  const el=document.createElement('canvas');
  el.width=w; el.height=h;
  return el.getContext('2d')!;
}

export function stroke(c:Pen,ink:string,width:number, ...xy:number[]) {
  c.strokeStyle=ink;
  c.lineWidth=width;
  c.beginPath();
  for(let i=0;i<xy.length;i+=2) c.lineTo(xy[i]!,xy[i+1]!);
  c.stroke();
}

const brushes=new Map<string,HTMLCanvasElement>();
// Paint foliage in broken patches of pigment. The cool undersides and sunlit
// edges use different hues, including where a crown projects over the water.
export function leaves(c:Pen,x:number,y:number,w:number,h:number,colour:number,variant=0) {
  const key=colour+'-'+variant;
  let brush=brushes.get(key);
  if(!brush){
    const b=sheet(240,200), rand=random(120+variant*569);
    const red=colour>>16, green=colour>>8&255, blue=colour&255;
    const hue=(u:number)=> {
      const t=Math.max(0,u-1);
      return 'rgb('+[red*u+52*t+7,green*u+34*t+6,blue*(.66+u*.29)+9*t+4].map(Math.floor).join(',')+')';
    };
    for(let j=0;j<78;j++){
      const t=j*2.4, r=Math.sqrt(rand())*(.94+.08*sin(5*t+variant));
      const a=120+88*r*cos(t),d=100+73*r*sin(t);
      const size=12+rand()*14;
      const v=1.04-(d-80)*.005+(a-120)*.0013+rand()*.38-.23;
      oval(b,a,d,size,size*.79,hue(v*.83));
      for(let i=0;i<52;i++){
        const angle=i*2.4, length=rand()**.55*size;
        const u=a+cos(angle)*length,l=d+sin(angle)*length*.81;
        const s=1.3+rand()*4.8;
        oval(b,u,l,s,s*(.24+.49*rand()),hue(v*(.72+rand()*.55)+(d-l)*.012),-.65+rand()*1.4);
      }
    }
    brush=b.canvas;
    brushes.set(key,brush);
  }
  c.drawImage(brush,x-w,y-h,w*2,h*2);
}

// Asymmetric woody scaffold with separate terminal sprays on bending twigs.
export class Tree {
  private readonly limbs:{x:number;y:number;w:number;h:number;fork:number;phase:number}[]=[];
  constructor(p:Plant) {
    const rand=random(p.seed*351);
    const pine=p.form==='pine', narrow=p.form==='fan';
    const count=pine?20:49;
    for(let i=0;i<count;i++){
      const u=i/(count-1);
      const extent=(narrow ? .27:pine ? .53:.63)*(1-u**(pine?1.6:3)*.88);
      const x=extent*(i%2?1:-1)*(.1+rand()*.91)+.085*sin(p.seed+6*u);
      const y=.29+u*.67+rand()*.065+(pine?0:.1*(1-Math.abs(x)));
      const w=(pine ? .29:narrow ? .15:.224)*(.6+rand()*.46)*(1-.22*u);
      this.limbs.push({x,y,w,h:w*(pine ? .38:.72),fork:.16+u*.42,phase:rand()*6});
    }
  }
  draw(c:Pen,p:Plant,size:number,weather:Climate) {
    const wind=weather.bend(p.position[0],p.position[2],p.height,p.seed);
    const trunk=(u:number)=>.09*sin(9*u+p.seed)*Math.min(1,u*4)+wind*u*u*.05;
    c.save();c.scale(size,size);c.lineCap='round';c.lineJoin='round';
    const tips=this.limbs.map(l=>{
      const bend=wind*(.056*l.y+.016*sin(weather.time*2.8+l.phase));
      const x=l.x+bend, y=-l.y+wind*.008*cos(weather.time*3+l.phase);
      return {...l,x,y};
    });
    // Shared forks keep neighbouring sprays attached to the same bough.
    const limb=(ax:number,ay:number,bx:number,by:number,w:number,seed:number)=>{
      const dx=bx-ax,dy=by-ay, length=Math.hypot(dx,dy)||1;
      const nx=-dy/length,ny=dx/length;
      const bow=length*(.05+.13*sin(seed*17));
      const mx=ax+dx*.41+nx*bow,my=ay+dy*.41+ny*bow;
      c.fillStyle='#392f29';
      c.beginPath();c.moveTo(ax+nx*w,ay+ny*w);
      c.quadraticCurveTo(mx+nx*w*.55,my+ny*w*.55,bx+nx*w*.16,by+ny*w*.16);
      c.lineTo(bx-nx*w*.16,by-ny*w*.16);
      c.quadraticCurveTo(mx-nx*w*.55,my-ny*w*.55,ax-nx*w,ay-ny*w);
      c.fill();
      c.beginPath();c.moveTo(ax+nx*w*.52,ay+ny*w*.52);
      c.quadraticCurveTo(mx+nx*w*.28,my+ny*w*.28,bx,by);
      c.strokeStyle='#916740';c.lineWidth=w*.19;c.stroke();
    };
    const bark='#382d29';
    c.beginPath();c.moveTo(-.066,.006);c.quadraticCurveTo(0,-.063,.063,.005);c.fillStyle=bark;c.fill();
    for(let i=0;i<38;i++){
      const f=i*.02,g=f+.02,w=.053*(1-f)**1.5;
      stroke(c,bark,w,trunk(f),-f,trunk(g),-g);
    }
    for(let i=0;i<38;i++){
      const f=i*.02,g=f+.02,w=.053*(1-f)**1.5;
      stroke(c,'#775139',w*.19,trunk(f)+w*.28,-f,trunk(g)+w*.26,-g);
    }
    for(let i=0;i<tips.length;i+=8){
      for(const side of [-1,1]){
        const group=tips.slice(i,i+8).filter(t=>Math.sign(t.x)===side);
        if(!group.length) continue;
        const f=group[0]!.fork;
        const x=side*Math.max(...group.map(t=>Math.abs(t.x)))*.53;
        const y=group[0]!.y*.61-f*.39;
        limb(trunk(f),-f,x,y,.017*(1-f),i+side);
        for(const l of group){
          limb(x,y,l.x,l.y,.008,l.phase);
          limb(l.x,l.y,l.x+side*.08,l.y-.06,.004,l.phase+1);
        }
      }
    }
    for(const [i,l] of tips.entries()){
      leaves(c,l.x,l.y,l.w,l.h,p.foliage,i%4);
      const side=sin(i*34);
      leaves(c,l.x+side*l.w*.78,l.y+l.h*.23,l.w*.49,l.h*.55,p.foliage,(i+2)%4);
    }
    // Tufts interrupt the silhouette and soften the joins at the branch tips.
    for(const [i,l] of tips.entries()){
      for(let j=0;j<4;j++){
        const a=l.phase+j*2.4;
        const x=l.x+cos(a)*l.w*.74, y=l.y+sin(a)*l.h*.74;
        const r=l.w*(.109+.068*(1+cos(13*j+i)));
        leaves(c,x,y,r,r*(p.form==='pine' ? .42 : .72),p.foliage,i%4);
      }
    }
    c.restore();
    return tips.map(l=>({x:l.x*size,y:l.y*size}));
  }
}
