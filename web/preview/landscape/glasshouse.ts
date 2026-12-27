import { ground, garden, random, containers, bedsUnderGlass } from './garden';
import { leaves, sheet, stroke, Tree } from './ink';
import { oval } from './specimen';
import { Climate } from './weather';
import { rain } from './atmosphere';
import type { Pond } from './pond';

type Pen=CanvasRenderingContext2D;
const {sin,cos}=Math;
function shape(c:Pen,fill:string|CanvasGradient,d:string){
  c.fillStyle=fill;c.fill(new Path2D(d));
}
function gradient(c:Pen,x:number,y:number,dx:number,dy:number,...colours:string[]){
  const g=c.createLinearGradient(x,y,x+dx,y+dy);
  colours.forEach((colour,i)=>g.addColorStop(i/(colours.length-1),colour));
  return g;
}

function frame(c:Pen,w:number,...points:number[]){
  stroke(c,'#263b33',w,...points);
  stroke(c,'#537363',w*.68,...points);
  stroke(c,'#adc09a',w*.12,...points.map((v,i)=>v-(i%2?w*.24:w*.21)));
}

function building(c:Pen){
  // Open south elevation. Roof bars converge on the recessed back gable.
  shape(c,gradient(c,0,120,0,590,'#c5e4cf70','#f7ffd379','#ffe7ad40'),
    'M102 825 V276 L900 69 1698 276 V825Z');
  for(const side of [-1,1]){
    c.save();c.translate(900,0);c.scale(side,1);
    shape(c,'#ffe7af35','M0 70L801 278 617 332 0 176Z');
    shape(c,'#17514a38','M620 330L790 277V849L620 670Z');
    for(let i=0;i<=5;i++){
      const x=i*125, y=173+i*31;
      frame(c,i===5?14:7,x,y,x,678);
      frame(c,9,x,y,x*1.29,66+i*42);
    }
    frame(c,13,0,174,625,328,801,276);
    frame(c,8,0,418,625,418,800,401);
    frame(c,10,0,592,625,592,800,646);
    frame(c,10,625,330,625,665);
    frame(c,7,704,305,704,769);
    shape(c,'#fffce62b','M0 186L130 213 -89 602 -236 602Z');
    shape(c,'#ffffff28','M146 214L180 223 -47 602 -74 602Z');
    shape(c,'#fffee52b','M509 297L583 319 427 661 355 661Z');
    c.restore();
  }
  shape(c,'#475142','M0 914L280 650H1520L1800 914V1000H0Z');
  const rand=random(424);
  for(let j=0;j<7;j++){
    const y=651+j*29+j*j*4.8, row=28+j*9.6;
    for(let i=-9;i<10;i++){
      const a=(i+(j%2)*.5);
      const x=900+a*(103+j*14);
      const width=101+j*14;
      const tone=['#b4a587','#bfae8c','#ad9d82','#d5c19b','#b9a67e'][Math.floor(rand()*5)]!;
      shape(c,tone,`M${x} ${y}h${width}l${(a+1)*14} ${row}h${-width-14}Z`);
    }
  }
  c.fillStyle=gradient(c,0,650,0,360,'#30291ea6','#f8d77e26','#25281f77');c.fillRect(0,650,1800,355);
  for(let i=0;i<6200;i++)oval(c,rand()*1800,650+rand()*350,rand()*5,rand()*2,i%2?'#35261520':'#ffefa221');
  for(let i=0;i<12;i++){
    const x=260+i*123;
    stroke(c,'#292d302e',12,x,654,x-240+i*9,1000);
  }
  for(const side of [-1,1]){
    c.save();c.translate(900,0);c.scale(side,1);
    frame(c,28,792,268,792,865);
    frame(c,14,792,401,684,305);
    frame(c,18,790,277,0,277);
    frame(c,14,0,76,0,280);
    frame(c,12,0,276,230,134);
    frame(c,30,-3,70,837,288);
    frame(c,9,-2,50,838,269);
    c.fillStyle='#9b693d';c.fillRect(770,773,46,100);
    c.fillStyle='#ddac65';c.fillRect(765,775,56,9);
    for(let i=0;i<3;i++)oval(c,791,292+i*20,4,4,'#d2ae73');
    c.restore();
  }
}

// Turned clay and glazed vessels, with a differently lit lip and foot.
function vessel(c:Pen,x:number,y:number,r:number,teal:boolean){
  c.save();c.translate(x,y);c.scale(r,r);
  const colours=teal?['#203f3b','#3a6d61','#88ae8d','#528071','#24463c']:
    ['#62372a','#a65231','#e79a63','#ba6846','#67352c'];
  const glaze=gradient(c,-1,0,2,0,...colours);
  oval(c,-.31,1.23,1.46,.23,'#2b241d69');
  oval(c,0,1.24,.73,.12,colours[0]!);
  shape(c,glaze,teal?'M-.83 .02Q-1.14 .65 -.62 1.22Q0 1.39 .62 1.22Q1.14 .65 .83 .02Z':
    'M-.91 .02L-.64 1.21Q0 1.37 .64 1.21L.91 .02Z');
  for(const i of [.38,.43,1.08]){
    c.beginPath();c.moveTo(-.89+i*.18,i);c.quadraticCurveTo(0,i+.21,.89-i*.18,i);
    c.strokeStyle=teal?'#e6be79':'#67382285';c.lineWidth=.023;c.stroke();
  }
  shape(c,glaze,'M-1 0Q0 .2 1 0V.2Q0 .47 -1 .2Z');
  oval(c,0,0,1,.18,colours[2]!);
  oval(c,0,0,.91,.132,'#35271e');
  for(let j=0;j<50;j++) oval(c,.82*cos(j*24),.063*sin(j*19),.022,.012,'#b69056aa');
  c.restore();
}

function bed(c:Pen,x:number,y:number,width:number){
  const rand=random(x);
  c.save();c.translate(x,y);
  oval(c,width*.44,157,width*.64,29,'#26191666');
  for(const u of [24,width-56]){
    c.fillStyle='#473828';c.fillRect(u,82,30,86);
    c.fillStyle='#90623c';c.fillRect(u,82,19,86);
  }
  shape(c,'#815233',`M0 20L32 -36H${width-32}L${width} 20Z`);
  shape(c,'#483021',`M10 20L38 -28H${width-38}L${width-10} 20Z`);
  for(let i=0;i<680;i++){
    const u=39+rand()*(width-78),v=rand()*43-26;
    oval(c,u,v,1+rand()*7,1+rand()*2,i%2?'#94674688':'#27180caa');
    if(i%23===0) leaves(c,u,v,11,6,0x677337,i%3);
  }
  for(let i=0;i<3;i++){
    const top=20+i*34;
    c.fillStyle=gradient(c,0,top,0,34,'#e5ab68','#b57745','#95502f','#4c3328');
    c.fillRect(0,top,width,35);
    for(let j=0;j<68;j++){
      const u=rand()*width,v=top+rand()*32;
      stroke(c,j%2?'#54241053':'#fff5af35',rand()*2,u,v,Math.min(width,u+rand()*168),v+rand()*2);
    }
  }
  c.fillStyle='#e6b174';c.fillRect(-6,18,width+12,10);
  for(const u of [7,width*.5,width-24]){
    c.fillStyle='#374940';c.fillRect(u,27,17,95);
    for(const v of [36,76,114])oval(c,u+8,v,3,3,'#e7c283');
  }
  // Moss catches in the wet corners. Trailing growth spills over the lip.
  for(const left of [true,false]){
    for(let i=0;i<13;i++){
      const u=left?rand()*63:width-rand()*63;
      leaves(c,u,17,12+rand()*19,8+rand()*8,[0x405f39,0x769133,0x8ca34a][i%3]!,i%4);
    }
    for(let i=0;i<6;i++){
      let u=left?rand()*48:width-rand()*48;
      const count=5+rand()*14;
      for(let j=0;j<count;j++){
        const side=j%2?1:-1;
        const y=16+j*5;
        u+=1.9*sin(j*.42+i);
        oval(c,u+side*4,y,8-j*.18,3.6,['#2d532d','#537739','#7d9527','#a9b242'][(j+i)%4]!,side*.71);
      }
    }
  }
  c.restore();
}

function hanging(c:Pen,x:number,y:number,r:number){
  const rand=random(x);
  for(const side of [-1,0,1])stroke(c,'#524a36',2,x,271,x+r*side*.86,y);
  vessel(c,x,y,r,false);
  for(let j=0;j<26;j++){
    const side=j%2?1:-1;
    const dx=side*(r*.5+rand()*r*1.48),dy=rand()*r*2.5;
    for(let i=0;i<18;i++){
      const t=i/18, u=x+dx*t,v=y+dy*t*t-r*3.6*t*(1-t);
      const a=Math.atan2(2*dy*t-r*3.6*(1-2*t),dx);
      oval(c,u,v,r*(.27-.13*t),r*.074,['#264834','#40672e','#839e39','#bbbd48'][j%4]!,a+(i%2?1:-1)*.58);
    }
  }
}

function border(c:Pen){
  const rand=random(123);
  for(const side of [-1,1]){
    c.save();c.translate(side<0?0:1800,0);c.scale(-side,1);
    for(let i=0;i<60;i++){
      const x=rand()*115,y=250+rand()*640;
      leaves(c,x,y,36+rand()*60,25+rand()*45,[0x2f5735,0x567542,0x8d962e][i%3]!,i%4);
    }
    for(let i=0;i<100;i++){
      const x=rand()*663,y=855+x*.24+rand()*90;
      leaves(c,x,y,48+rand()*52,35+rand()*39,[0x284840,0x789136,0x43542c][i%3]!,i%4);
      if(i%4===0)for(let j=0;j<7;j++)oval(c,x+rand()*56,y-40+rand()*17,5,4,j%2?'#f7cc73':'#e78651',j);
    }
    for(let i=0;i<40;i++){
      const x=rand()*406,y=268-.26*x+rand()*45;
      leaves(c,x,y,41,24,[0x4d6b35,0x688534,0x354f2a][i%3]!,i%4);
    }
    c.restore();
  }
  hanging(c,464,360,45);
  hanging(c,1365,353,42);
}

const lights=[624,900,1176];
export class Glasshouse{
  private readonly background=sheet(1800,1000);
  private readonly structure=sheet(1800,1000);
  constructor(pond:Pond){
    const scene=sheet(1800,1000), clear=new Climate();
    pond.draw(scene,0,clear);
    for(const p of garden(false).filter(p=>p.kind==='Tree'&&ground(p).y<800).sort((a,b)=>ground(a).y-ground(b).y)){
      const {x,y,size}=ground(p);
      scene.save();scene.translate(x,y);new Tree(p).draw(scene,p,size,clear);scene.restore();
    }
    const b=this.background;
    b.filter='blur(3px)';b.drawImage(scene.canvas,-5,-10,1810,813);
    const c=this.structure;
    building(c);
    const rear=containers[2];
    vessel(c,rear[0],rear[1],rear[3],true);
    for(const [x,y,width] of bedsUnderGlass) bed(c,x,y,width);
    containers.forEach(([x,y,,r],i)=>{if(i!==2)vessel(c,x,y,r,i===1);});
    border(c);
    for(const x of lights){
      const y=x===900?363:333;
      stroke(c,'#303829',3,x,274,x,y);
      oval(c,x,y+6,13,16,'#fff7cd');
      shape(c,'#30534a',`M${x-37} ${y}l28 -20h18l28 20Z`);
      stroke(c,'#bf9455',4,x-37,y,x+37,y);
    }
    const paper=c.getImageData(0,0,1800,1000), rand=random(291);
    for(let i=0;i<paper.data.length;i+=4){
      const grain=14*(rand()-.5);
      for(let j=i;j<i+3;j++)paper.data[j]=paper.data[j]!+grain;
    }
    c.putImageData(paper,0,0);
  }

  draw(c:Pen,climate:Climate){
    c.drawImage(this.background.canvas,0,0);
    c.fillStyle='rgba(10,29,53,'+(.63*climate.dark+.31*climate.water)+')';
    c.fillRect(0,0,1800,1000);
    rain(c,1800,1000,climate,670);
    c.drawImage(this.structure.canvas,0,0);
    c.save();
    c.globalAlpha=.14+.84*Math.max(climate.dark,climate.amber);
    for(const [x,y,w] of bedsUnderGlass){
      const glow=c.createRadialGradient(x+w*.5,y-80,12,x+w*.5,y-80,w*.62);
      glow.addColorStop(0,'#ffd98d60');glow.addColorStop(1,'#ffce7600');
      c.fillStyle=glow;c.fillRect(x-90,y-470,w+180,780);
    }
    for(const x of lights){
      const y=x===900?370:340;
      const g=c.createRadialGradient(x,y,0,x,y,173);
      g.addColorStop(0,'#fffde2');g.addColorStop(.16,'#ffcd61a6');g.addColorStop(1,'#f39f3a00');
      c.fillStyle=g;c.fillRect(x-173,y-173,346,346);
    }
    c.restore();
  }
}
