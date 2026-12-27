import { random } from './garden';
import { leaves, sheet, stroke } from './ink';
import { oval } from './specimen';
import type { Climate } from './weather';

type Pen=CanvasRenderingContext2D;
const {cos,sin}=Math;
const moss=[0x697638,0x899343,0x3e5934,0x516938];
const colours=[0x294843,0x456349,0x59744a,0x284740,0x859042,0xaf5327,0xcd8a28];
function fill(c:Pen,colour:string,d:string){
  c.fillStyle=colour;
  c.fill(new Path2D(d));
}

function ridge(c:Pen) {
  const rand=random(340);
  for(let i=0;i<4;i++){
    c.beginPath();c.moveTo(-300,620);
    for(let x=-300;x<=2100;x+=3){
      const t=x/158+i*7;
      c.lineTo(x,254+44*i+36*sin(t)+17*sin(2*t)+10*cos(6*t)+2*cos(15*t)+4*rand());
    }
    c.lineTo(2100,620);
    c.fillStyle=['#c4cebb','#aabdb1','#89a599','#69877a'][i]!;
    c.fill();
  }
  for(let layer=0;layer<3;layer++){
    for(let j=0;j<125;j++){
      const x=-300+rand()*2400, y=474+layer*23+rand()*32;
      const size=(.55+rand()*.55)*(137+Math.abs(x-858)*.42+54*cos(x/87)-layer*15);
      const rgb=colours[Math.floor(rand()*(layer===2?7:4))]!;
      const w=size*(.14+.12*rand());
      stroke(c,'#323731',w*.112,x,y,x,y-size*.91);
      for(let k=0;k<12;k++){
        const f=(k+1)/13;
        leaves(c,x+(k%2?1:-1)*f*w*.33,y-size*(1-.86*f),w*(.09+f*1.15),size*(.08+f*.14),rgb,k%3);
      }
    }
    c.fillStyle=['#e0e5ce79','#d8d6af43','#d6c68e1d'][layer]!;
    c.save();c.globalCompositeOperation='source-atop';
    c.fillRect(-300,0,2400,630);c.restore();
  }
  for(let j=0;j<120;j++){
    const x=-120+rand()*2040, y=515+rand()*28;
    const h=30+rand()*73;
    const hue=colours[Math.floor(rand()*7)]!;
    for(let i=0;i<5;i++){
      leaves(c,x+cos(i*2.4)*h*.57,y-h*(.18+i*.14),h*.64,h*.42,hue,i%3);
    }
  }
}

function rock(c:Pen,x:number,y:number,r:number,k:number) {
  c.save();c.translate(x,y);c.scale(r,r*(.36+.35*sin(k)**2));
  oval(c,0,.02,1.18,.19,'#202c2c88');
  fill(c,'#474b43','M-1 0 L-.89 -.57 -.4 -1 .26 -.92 .73 -.65 1 0 .25 .13Z');
  fill(c,'#747262','M-.37 -.12 L-.06 -.75 .22 -.93 .76 -.62 1 0 .16 .07Z');
  fill(c,'#b3a682','M-.83 -.58 L-.39 -1 .25 -.97 .71 -.73 .09 -.65Z');
  if(k%3!==0) leaves(c,-.12,-.87,.72,.24,0x7b8839,k%3);
  c.restore();
}

function bridge(c:Pen){
  const height=(x:number)=>546+30*((x-872)/151)**2;
  c.lineCap='round';
  for(let side=0;side<2;side++){
    const v=side*13;
    if(side){
      for(let x=721;x<=1023;x+=3){
        const y=height(x);
        stroke(c,(x%5===0?'#77503a':'#996a45'),3.2,x,y,x,y+13);
      }
    }
    for(let x=721;x<=1023;x+=2){
      const y=height(x)+v;
      stroke(c,'#392f26',8,x,y,x+2,y);
      stroke(c,'#d59757',2,x,y-4,x+2,y-4);
      for(const n of [16,32]){
        stroke(c,'#652b1d',4,x,y-n,x+2,y-n);
        stroke(c,'#ef9753',1.5,x,y-n-2,x+2,y-n-2);
      }
    }
    for(let x=722;x<=1023;x+=30){
      const y=height(x)+v;
      stroke(c,'#492c20',5,x,y,x,y-37);
      stroke(c,'#c65a30',2,x+1,y,x+1,y-36);
      oval(c,x,y-37,4,2.7,'#34332c');
      if((x-722)%90===60) stroke(c,'#3a3029',9,x,y+2,x,606);
    }
  }
}

const waterline='M-10 638 Q291 524 632 594 Q721 604 764 566 Q868 551 971 571 Q1019 622 1149 619 Q1260 616 1340 698 Q1313 748 1156 763 C965 777 1106 900 771 876 Q658 871 589 813 Q477 742 321 748 Q107 763 -10 711Z';
const path='M1087 539 Q1571 513 1468 625 Q1437 656 1751 695 Q1882 735 1569 832 Q1320 924 1164 1090 L951 1090 Q1229 874 1494 797 Q1744 733 1683 713 Q1300 652 1411 606 Q1519 542 1087 549Z';

function bank(c:Pen) {
  const rand=random(917);
  const grass=c.createLinearGradient(0,490,0,1030);
  grass.addColorStop(0,'#849043');grass.addColorStop(.21,'#bdba52');
  grass.addColorStop(.54,'#798735');grass.addColorStop(1,'#334c30');
  c.fillStyle=grass;
  c.fill(new Path2D('M-10 460 Q420 464 844 533 Q1111 494 1810 451 L1810 1100 -10 1100Z'));
  for(let i=0;i<1300;i++){
    const x=rand()*1800,y=520+rand()*580;
    oval(c,x,y,12+rand()*89,2+rand()*15,i%2?'#26393414':'#ffe88019',sin(x/93)*.13);
  }
  fill(c,'#bda77d',path);
  c.save();c.clip(new Path2D(path));
  for(let j=0;j<4400;j++){
    const x=955+rand()*845,y=528+rand()*480;
    oval(c,x,y,1+rand()*10,rand()*2,j%2?'#fff4be62':'#65533955');
  }
  c.restore();
  for(let j=0;j<106;j++){
    const x=rand()*1800,y=503+rand()*31;
    const size=19+rand()*57;
    leaves(c,x,y,size,size*.44,moss[j%4]!,j%3);
  }
  for(let j=0;j<11000;j++){
    const x=rand()*1800, y=529+rand()*471, r=(y-448)/120;
    stroke(c,j%2?'#19302a38':'#ffe9705c',r*.46,x,y,x+rand()*r,y-r*1.65);
  }
}

function shoreline(c:Pen){
  const rand=random(947);
  for(const [x,y,w] of [[-10,583,637],[965,599,147],[1142,611,113],[319,751,185],[1013,807,177],[1165,768,181],[1280,700,244],[700,887,267]] as const){
    for(let i=0;i<23;i++){
      const u=x+rand()*w, v=y+rand()*11+sin(u*.033)*8;
      const r=(.37+rand())*(y-440)*.096;
      rock(c,u,v,r,i);
      if(i%2) leaves(c,u,v-r*.46,r*1.67,r*.81,moss[i%4]!,i%3);
    }
  }
  // Stepping stones and reeds at the near lip.
  for(let j=0;j<13;j++) rock(c,413+j*45,756+j*10+13*sin(j*.73),22+rand()*32,j);
  for(let i=0;i<75;i++){
    const x=rand()*1800,y=980+rand()*112;
    if(x>790&&x<1200) continue;
    leaves(c,x,y,50+rand()*95,39+rand()*39,moss[i%4]!,i%3);
  }
  for(const x of [375,542,620,702,983,1186,1304]){
    const y=x<950 ? 760+(x-375)*.36 : 826-(x-983)*.23;
    for(let j=0;j<53;j++){
      const dx=rand()*68-34;
      stroke(c,['#41592d','#a9a442','#6b782d'][j%3]!,2+rand()*3,x+dx,y,x+dx*1.4,y-rand()*39);
    }
  }
}

export class Pond {
  private readonly woods=sheet(2400,670);
  private readonly land=sheet(1800,1040);
  private readonly water=new Path2D(waterline);
  constructor(){
    this.woods.translate(300,0);
    ridge(this.woods);
    const c=this.land;
    bank(c);
    c.save();
    c.clip(this.water);
    const tint=c.createLinearGradient(0,550,0,890);
    tint.addColorStop(0,'#374b3b');tint.addColorStop(.48,'#608a82');
    tint.addColorStop(.78,'#96b5a1');tint.addColorStop(1,'#405947');
    c.fillStyle=tint;c.fillRect(0,550,1800,360);
    c.translate(0,1090);c.scale(1,-.94);
    c.globalAlpha=.36;
    c.drawImage(this.woods.canvas,-300,0);
    c.restore();
    c.save();c.clip(this.water);
    c.translate(0,1186);c.scale(1,-1);c.globalAlpha=.38;
    bridge(c);c.restore();
    const rand=random(477);
    for(let i=0;i<72;i++){
      const x=rand()*1800;
      if(x>690&&x<1063) continue;
      const y=x<690?555+rand()*41:572+rand()*42;
      leaves(c,x,y,24+rand()*64,16+rand()*25,moss[i%4]!,i%3);
    }
    for(const x of [714,1028]){
      oval(c,x,594,57,17,'#424432');
      oval(c,x,588,59,14,'#99a143');
      for(let j=0;j<7;j++) rock(c,x+rand()*70-35,599+rand()*9,10+rand()*17,j);
    }
    bridge(c);
    shoreline(c);
    // Two mossy banks extend beneath the planting on the far shore.
    for(const [x,y,r] of [[411,621,328],[1213,648,202],[1436,712,168]] as const){
      oval(c,x,y,r,38,'#28382b');
      oval(c,x,y-8,r,38,'#727835');
      for(let i=0;i<42;i++){
        const a=rand()*Math.PI;
        const u=x+r*cos(a),v=y-6+38*sin(a);
        rock(c,u,v,6+rand()*16,i);
        leaves(c,u,v-11,28,16,moss[i%4]!,i%3);
      }
    }
    // Lily pads break the reflection in the shallows.
    for(const [x,y] of [[581,696],[681,727],[938,750]] as const){
      for(let j=0;j<16;j++){
        const u=x+rand()*115-57,v=y+rand()*38-19,r=5+rand()*13;
        oval(c,u,v+2,r,r*.28,'#2e4c3d');
        oval(c,u,v,r,r*.28,j%2?'#789442':'#97aa60');
        stroke(c,'#e9d582',.9,u,v,u+r*.83,v-1);
        if(j%9===0) for(let n=-2;n<=2;n++) oval(c,u+n*2.1,v-4,2.2,5,'#ffe2c0',n*.48);
      }
    }
    c.save();c.clip(this.water);
    for(let i=0;i<2900;i++){
      const x=rand()*1350,y=572+rand()*310;
      oval(c,x,y,1+rand()*23,.19+rand()*.98,i%3?'#16343529':'#ffeeac38');
    }
    c.restore();
    // Fine paper tooth, generated once and shared by terrain and distant trees.
    for(const b of [c,this.woods]){
      const paper=b.getImageData(0,0,b.canvas.width,b.canvas.height);
      const data=paper.data;
      for(let i=0;i<data.length;i+=4){
        const grain=(rand()-.5)*14;
        for(let j=i;j<i+3;j++) data[j]=data[j]!+grain;
      }
      b.putImageData(paper,0,0);
    }
  }

  draw(c:Pen,dx:number,weather:Climate) {
    c.drawImage(this.woods.canvas,-300+dx,0);
    c.drawImage(this.land.canvas,0,0);
    const rand=random(211);
    c.save();c.clip(this.water);
    // Exclude the raised bank and stones from surface motion.
    c.clip(new Path2D('M0 673 L710 666 766 609 978 609 1030 696 1276 705 986 789 747 858 412 741 0 715Z'));
    for(let i=0;i<220;i++){
      const x=398+rand()*910,y=590+rand()*290;
      const t=weather.time*(.45+rand())+x;
      c.globalAlpha=.16*(1+sin(t*2));
      oval(c,x+12*sin(t),y,2+rand()*16,.87,'#fff4c0');
      if(i<145*weather.water){
        const age=(weather.time*1.23+i*.137)%1;
        c.globalAlpha=.68*(1-age);
        c.strokeStyle='#d4ece6';
        c.lineWidth=.95;c.beginPath();c.ellipse(x,y,age*16,age*5,0,0,Math.PI*2);c.stroke();
      }
    }
    c.restore();
  }
}
