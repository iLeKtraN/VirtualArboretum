import { Pond } from '../landscape/pond';
import { Climate } from '../landscape/weather';
import { random, garden, ground } from '../landscape/garden';
import { leaves, sheet, stroke, Tree } from '../landscape/ink';
import { oval } from '../landscape/specimen';
import { sky } from '../landscape/atmosphere';

// A still view across E's pond, painted once behind the live foreground.
export function bank(){
  const pond=new Pond(), view=sheet(1800,1000), weather=new Climate();
  sky(view,1800,1000,weather);
  pond.draw(view,0,weather);
  for(const p of garden(false).filter(p=>p.kind==='Tree'&&ground(p).y<800).sort((a,b)=>ground(a).y-ground(b).y)){
    const {x,y,size}=ground(p);
    view.save();view.translate(x,y);new Tree(p).draw(view,p,size,weather);view.restore();
  }
  const scene=sheet(1800,1000);
  scene.filter='blur(6px) saturate(.68)';
  scene.drawImage(view.canvas,-18,-10,1836,1020);
  scene.filter='none';
  const wash=scene.createLinearGradient(0,0,0,830);
  wash.addColorStop(0,'#f8f6dba1');wash.addColorStop(.38,'#fff4d88f');
  wash.addColorStop(.75,'#f6edc254');wash.addColorStop(1,'#34523270');
  scene.fillStyle=wash;scene.fillRect(0,0,1800,1000);
  return scene.canvas;
}

export function paintBank(canvas:HTMLCanvasElement,view:HTMLCanvasElement,roots:number[],y:number){
  const w=canvas.clientWidth,h=canvas.clientHeight,d=Math.min(devicePixelRatio,1.6);
  canvas.width=w*d;canvas.height=h*d;
  const c=canvas.getContext('2d')!;
  c.scale(d,d);
  const width=Math.max(w,h*1.06);
  c.drawImage(view,(w-width)/2,0,width,y*1.07);
  const rand=random(25);
  c.fillStyle='#34482b';c.fillRect(0,y-14,w,h-y+14);
  for(let j=0;j<180;j++){
    const x=rand()*w;
    leaves(c,x,y-6+rand()*33,25+rand()*77,13+rand()*42,[0x425536,0x808c3e,0x596c36][j%3]!,j%3);
  }
  const grass=c.createLinearGradient(0,y-15,0,h);
  grass.addColorStop(0,'#97a354');grass.addColorStop(.44,'#677636');grass.addColorStop(1,'#213e2c');
  c.fillStyle=grass;c.beginPath();c.moveTo(0,h);
  for(let x=0;x<=w+6;x+=5)c.lineTo(x,y-7+3*Math.sin(x/28)+rand()*5);
  c.lineTo(w,h);c.fill();
  for(let j=0;j<w*4;j++){
    const x=rand()*w,v=y-4+rand()*(h-y+4),s=rand()*11;
    oval(c,x,v,rand()*23,rand()*4,j%2?'#dede751f':'#1528131f');
    stroke(c,j%3?'#24452b52':'#fff89866',1,x,v,x+s*.54,v-s);
    if(j%27===0)oval(c,x,v-s,2,1.5,'#f8cf69');
  }
  for(const x of roots){
    oval(c,x-23,y+2,78,9,'#19291843');oval(c,x,y,37,5,'#19291883');
  }
  for(const x of [0,w]) for(let i=0;i<18;i++){
    leaves(c,x+(x?-1:1)*rand()*w*.13,h-rand()*(h-y)*.6,40+rand()*84,26+rand()*37,i%2?0x355434:0x526635,i%4);
  }
}
