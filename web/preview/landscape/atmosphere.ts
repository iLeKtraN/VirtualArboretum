import { random } from './garden';
import { oval } from './specimen';
import type { Climate } from './weather';

type Pen = CanvasRenderingContext2D;
const { sin, cos, PI } = Math;
const mod = (a:number, b:number) => (a%b+b)%b;
const stars = random(101);
const scatter = Array.from({length:1200}, () => ({u:stars(), v:stars(), k:stars(), phase:stars()*6.28}));

function haze(c:Pen, x:number, y:number, radius:number, colour:string) {
  const g = c.createRadialGradient(x,y,0,x,y,radius);
  g.addColorStop(0,colour);
  g.addColorStop(1,colour.slice(0,7)+'00');
  c.fillStyle = g;
  c.fillRect(x-radius,y-radius,2*radius,2*radius);
}

function flock(c:Pen, x:number, y:number, t:number) {
  c.strokeStyle='#294b49';
  c.lineWidth=1.6;
  for(let i=0;i<5;i++){
    const u=x-i*22, v=y+(i%2 ? 1 : -1)*i*5+5*sin(t*1.3+i);
    const beat=6*sin(t*7+i*3);
    c.beginPath();
    c.moveTo(u-7,v+beat);
    c.quadraticCurveTo(u-2,v-4,u,v);
    c.quadraticCurveTo(u+2,v-4,u+7,v+beat);
    c.stroke();
  }
}

export function sky(c:Pen,w:number,h:number,climate:Climate) {
  const {time:t,air,cover,dark,amber,water,wildlife}=climate;
  const colour=c.createLinearGradient(0,0,0,.38*h);
  colour.addColorStop(0,'#7ebdce');
  colour.addColorStop(.67,'#faeac7');
  colour.addColorStop(1,'#fff0c3');
  c.fillStyle=colour;
  c.fillRect(0,0,w,h);
  c.fillStyle=`rgba(255,121,80,${amber*.67})`;
  c.fillRect(0,0,w,h);
  c.fillStyle=`rgba(24,46,82,${dark})`;
  c.fillRect(0,0,w,h);
  const sx=w*.73, sy=h*(.172+.052*amber);
  haze(c,sx,sy,h*.21,dark>.5?'#adcffe66':'#fffbd5df');
  oval(c,sx,sy,.033*h,.033*h,dark>.5?'#f4f4d8':'#fffbe0');
  c.save();
  c.globalAlpha=dark*(1-cover);
  for(const s of scatter.slice(0,130)){
    oval(c,s.u*w,s.v*h*.3,.5+s.k,.5+s.k,'#fffed9');
  }
  c.restore();

  // Different drift speeds for the high and low cloud layers.
  for (let i=0;i<14;i++) {
    const s=scatter[i]!;
    const radius=(.04+.07*s.k)*(1+cover)*h;
    const x=mod(s.u*(w+6*radius)+air*(5+12*s.k),w+6*radius)-3*radius;
    const y=(.03+s.v*.18)*h;
    c.save();
    c.globalAlpha=cover*(.42+.25*s.k);
    for(let j=0;j<9;j++){
      const part=scatter[200+i*9+j]!;
      oval(c,x+(part.u-.5)*radius*3,y-part.v*radius*.23,
        radius*(.46+.4*part.k),radius*(.09+part.k*.18),water>.45?'#7e96a4':'#fffff1');
    }
    c.restore();
  }
  if(wildlife && water<.34 && dark<.5) {
    const phase=mod(t+4,38)/15;
    if(phase<1) flock(c,phase*(w+180)-25,h*(.2-.07*phase),t);
  }
}

export function illumination(c:Pen,w:number,h:number,climate:Climate) {
  const {time:t,air,water,dark,amber,cover,inside}=climate;
  const sun=(1-cover)*(1-dark);
  c.save();
  c.globalAlpha=inside ? .32 : 1;
  // Narrow shafts are modulated independently as the cloud edge passes.
  c.globalCompositeOperation='screen';
  for(let i=0;i<8;i++){
    const s=scatter[i+41]!;
    const x=w*.73+(s.u-.5)*w*.16;
    const offset=(s.u-.68)*h*1.4 + .055*h*sin(air*.33);
    const beam=c.createLinearGradient(x,h*.16,x+offset,h*.88);
    const alpha=sun*(.07+.11*s.k)*(.61+.39*sin(air*.7+s.phase));
    beam.addColorStop(0,'#fffbd500');
    beam.addColorStop(.44,`rgba(255,234,155,${alpha})`);
    beam.addColorStop(1,'#fffbd500');
    c.fillStyle=beam;
    c.beginPath();
    c.moveTo(x,h*.15);c.lineTo(x+offset-h*.05,h*.92);
    c.lineTo(x+offset+h*(.03+s.v*.16),h*.92);c.closePath();c.fill();
  }
  c.restore();

  // Soft shadows drift with the low clouds across the whole planting.
  const strength=inside ? .32 : 1;
  if(cover>.01 && sun>.01) {
    c.save();
    c.scale(1,.38);
    c.globalAlpha=4*cover*sun*strength;
    for(let i=0;i<4;i++){
      const x=mod((i+.5)*w*.55+air*32,2.2*w)-.6*w;
      haze(c,x,h*(1.28+.27*i),w*.48,'#364e692e');
    }
    c.restore();
  }
  c.fillStyle=`rgba(255,130,43,${amber*.27*strength})`;
  c.fillRect(0,0,w,h);
  c.fillStyle=`rgba(35,67,88,${(.11*cover+.31*water)*strength})`;
  c.fillRect(0,0,w,h);
  const twilight=c.createLinearGradient(0,h*.18,0,h*.39);
  twilight.addColorStop(0,`rgba(7,24,58,${dark*(inside ? .21 : .32)})`);
  twilight.addColorStop(1,`rgba(7,24,58,${dark*(inside ? .39 : .65)})`);
  c.fillStyle=twilight;
  c.fillRect(0,0,w,h);
  if (dark>.1) {
    c.save();
    c.globalAlpha=dark;
    if(inside) {
      for(const a of [.22,.5,.78]) haze(c,w*a,h*.23,.23*h,'#ffe99e65');
    } else if(climate.wildlife && water<.35) {
      for(const s of scatter.slice(0,28)){
        const x=s.u*w+16*cos(t*.56+s.phase);
        const y=h*(.43+.48*s.v)+13*sin(t*.88+s.phase);
        c.globalAlpha=dark*Math.pow(.5+.5*sin(t*1.7+s.phase),2);
        haze(c,x,y,9,'#dfec7899');
        oval(c,x,y,1.5,1.5,'#fbff9a');
      }
    }
    c.restore();
  }
}

export function rain(c:Pen,w:number,h:number,climate:Climate,horizon:number) {
  const {time:t,water,speed,inside}=climate;
  if(water<.015) return;
  c.save();
  if(inside){
    // The wet side of the glazing stops above the benches.
    c.beginPath();c.rect(0,0,w,horizon);c.clip();
  }
  const drops=Math.min(1080,Math.ceil(w*h/1090*(water+.05)));
  for(let layer=0;layer<3;layer++){
    c.strokeStyle=layer===2?'#ecfaff94':'#dcf4ff72';
    c.lineWidth=.68+layer*.36;
    c.beginPath();
    for(let i=layer;i<drops;i+=3) {
      const s=scatter[i]!;
      const y=mod(s.v*h+t*(430+layer*120+s.k*113),h+36)-18;
      const x=mod(w*s.u+y*speed*.32,w+12)-6;
      const len=6+layer*5+9*water;
      c.moveTo(x,y);c.lineTo(x+len*speed*.32,y+len);
    }
    c.stroke();
  }
  if(inside){
    for (const s of scatter.slice(0,Math.ceil(water*72))) {
      const y=mod(s.v*h+t*(9+s.k*19),horizon+25);
      c.fillStyle='#eefbff4d';c.fillRect(s.u*w,y-18,1,18);
      oval(c,s.u*w,y,1.5,3,'#ffffff7d');
    }
  } else {
    for(let i=0;i<drops/8;i++){
      const s=scatter[i]!;
      const age=mod(t*2+s.phase,1);
      c.strokeStyle=`rgba(232,248,255,${.56*(1-age)})`;
      c.lineWidth=.92;c.beginPath();
      c.ellipse(s.u*w,horizon+(h-horizon)*s.v,age*7,age*2,0,0,2*PI);c.stroke();
    }
  }
  c.restore();
}

// Follow a curved flight path between actual flower heads. Near the landing
// point the insect slows down, folds its wings and keeps pace with the stem.
export type Perch = { x:number; y:number; size:number };
export function visitors(c:Pen,targets:Perch[], climate:Climate) {
  if(!climate.wildlife || climate.inside || climate.dark>.4 || climate.water>.35 || targets.length<2) return;
  const t=climate.time;
  for(let i=0;i<Math.min(4,targets.length);i++) {
    const clock=t/(6+i)+i*4.4;
    const n=Math.floor(clock);
    const a=targets[n%targets.length]!, b=targets[(n+1)%targets.length]!;
    const f=Math.min(1,(clock-n)*1.46);
    const u=f*f*(3-2*f);
    const arc=sin(PI*u);
    const x=a.x+(b.x-a.x)*u+arc*13*sin(4*t+i);
    const y=a.y+(b.y-a.y)*u-arc*(52+12*sin(5*t+i));
    c.save();c.translate(x,y-4);
    const size=Math.min(1.7,Math.max(.6,a.size/70));
    c.scale(size,size);c.rotate(.22*sin(3*t));
    if(i%2===0) {
      const flap=.18+.82*Math.abs(sin(t*10+i));
      for(const side of [-1,1]){
        oval(c,side*5*flap,-1,4.8*flap,7,'#512f23',side*.43);
        oval(c,side*4.6*flap,-1,3.6*flap,5.3,i?'#9ce0ef':'#ffb439',side*.43);
        oval(c,side*3*flap,4,3.3*flap,3.8,i?'#559bc5':'#db661d');
        oval(c,side*6*flap,-5,1,1,'#fff7ce');
      }
      oval(c,0,1,1.2,5,'#30251e');
    } else {
      oval(c,0,0,4,2.6,'#33251c');
      oval(c,0,0,1.7,2.6,'#f9c648');
      oval(c,-1,-2,3.2,1+Math.abs(sin(t*31))*2,'#fafff9b8',-.5);
    }
    c.restore();
  }
}
