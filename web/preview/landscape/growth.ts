import { shrubFrame, habit } from './wood';
import { along,type Axis } from '../botany/architecture';
import { type Plant, type Point, random } from './garden';
import { tone, oval } from './specimen';
import type { Climate } from './weather';

type Brush = CanvasRenderingContext2D;
type Joint = { angle: number; rise: number; span: number; phase: number };
const { sin, cos } = Math;
const tau = 2 * Math.PI;
const petals = { white: 0xfffae7, yellow: 0xffbf22, red: 0xef4437 };

export function blossom(plant: Plant) {
  return petals[plant.looks?.plant.flowerColour ?? 'white'];
}

function texture(width: number, draw: (c: Brush) => void) {
  const sheet = document.createElement('canvas');
  sheet.width = sheet.height = width;
  const brush = sheet.getContext('2d')!;
  brush.translate(width / 2, width / 2);
  brush.scale(width / 2, width / 2);
  draw(brush);
  return sheet;
}

// Cache individual brush strokes, not entire plants. Each painted cluster travels
// with its own moving branch tip and can be viewed from either side of the tree.
const stamps = new Map<string, HTMLCanvasElement>();
function stamp(key: string, size: number, paint: (c: Brush) => void) {
  if (!stamps.has(key)) stamps.set(key, texture(size, paint));
  return stamps.get(key)!;
}

function crown(colour: number, seed: number) {
  return stamp('c'+colour+'-'+seed, 196, c => {
    const rand = random(34 + seed);
    const fill = c.createLinearGradient(0, -.8, 0, .8);
    fill.addColorStop(0, tone(colour, 1.29));
    fill.addColorStop(1, tone(colour, .61));
    c.fillStyle = fill;
    c.beginPath();
    c.arc(0, 0, .68, 0, tau);
    c.fill();
    for (let i = 0; i < 420; i++) {
      const a = rand()*tau, r = Math.sqrt(rand())*(.79 + .066*cos(7*a+seed));
      const x = r*cos(a), y = r*sin(a);
      const length = .029 + rand()*.105;
      const shade = .9 - .4*y + .15*x + rand()*.4 - .1;
      oval(c, x, y, length, length*.62, tone(colour, shade), a + .52);
      if (i%6 === 0) oval(c, x+.03, y-.025, length*.52, length*.23, tone(colour, shade*1.24), a);
    }
  });
}

function flower(colour: number) {
  return stamp('f'+colour, 78, c => {
    for (let j = 0; j < 7; j++) {
      const a = j*tau/7;
      oval(c, .53*cos(a), .51*sin(a), .47, .33, tone(colour, .98-.17*sin(a)), a);
      oval(c, .62*cos(a), .51*sin(a)-.12, .24, .07, '#fffbce50', a);
    }
    oval(c, 0, 0, .35, .31, '#bd6019');
    oval(c, .02, -.06, .29, .26, '#ffbe2a');
    oval(c, .09, -.13, .14, .11, '#fff3b5');
  });
}

function branch(c: Brush, x: number, y: number, midX: number, midY: number,
  tipX: number, tipY: number, width: number, woody: boolean) {
  c.fillStyle = woody ? '#684630' : '#436834';
  c.beginPath();
  c.moveTo(x-width, y);
  c.quadraticCurveTo(midX-width*.76, midY, tipX-width*.26, tipY);
  c.lineTo(tipX+width*.26, tipY);
  c.quadraticCurveTo(midX+width*.76, midY, x+width, y);
  c.fill();
  if (width > 1) {
    c.beginPath();
    c.moveTo(x+width*.56, y);
    c.quadraticCurveTo(midX+width*.48, midY, tipX, tipY);
    c.strokeStyle = woody ? '#c69760' : '#adbd65';
    c.lineWidth = width*.32;
    c.stroke();
  }
}

export class Growth {
  private readonly joints: Joint[];
  private readonly p: Plant;
  private readonly flowers: number;
  private readonly pigment: HTMLCanvasElement;

  constructor(p: Plant) {
    this.p = p;
    const rand = random(p.seed*891);
    const f = p.looks?.flowers;
    this.flowers = f ? Math.round(f.opened-f.spent) : 0;
    const count = p.kind==='Annual'?this.flowers:0;
    this.pigment = flower(blossom(p));
    this.joints = Array.from({length: count}, (_, i) => {
      const u = i/Math.max(1,count-1);
      return {
        angle: i*2.4 + p.seed + rand()*.24,
        rise: 1-.47*u,
        span:.35*u,
        phase: rand()*tau,
      };
    });
  }

  // A rooted skeleton in local xyz coordinates. Bend is evaluated at the root,
  // elbow and tip; soft stems lean and lose more height than woody branches.
  draw(c: Brush, size: number, yaw: number, climate: Climate, exposure:{rain:number;wind:number}) {
    const {p}=this;
    const [u,,v] = p.position;
    const t = climate.time, wet = climate.wet*exposure.rain;
    const breeze = climate.bend(u, v, p.height, p.seed)*exposure.wind;
    if(p.kind==='Shrub') return this.shrub(c,size,t,breeze,wet);
    const flexibility=.255;
    const bend = breeze*flexibility;
    const stem=.41;
    const lean = bend*stem*stem;
    const project = ([x,y,z]: Point) => ({
      x: (x*cos(yaw) - z*sin(yaw))*size,
      y: (-y + .27*(z*cos(yaw)+x*sin(yaw)))*size,
      depth: z*cos(yaw) + x*sin(yaw),
    });
    const trunk = project([lean, stem, 0]);
    branch(c, 0, 0, -.014*size, -.23*size, trunk.x, trunk.y, size*.022,false);

    const tips = this.joints.map(j => {
      const wave = Math.abs(breeze)*sin(t*5.1 + j.phase);
      const sag = wet*.18*(j.span+.38);
      const spread = j.span + sag*.68;
      const x = spread*cos(j.angle) + bend*j.rise**2 + wave*flexibility*.16;
      const z = spread*sin(j.angle) + wave*.019;
      const y = j.rise - sag - .5*bend*bend - wave*.012;
      const tip = project([x,y,z]);
      const elbow = project([x*.5 - bend*.22, (y+stem)*.5 + .1, z*.54]);
      return { ...tip, elbow, j, wave };
    }).sort((a,b) => a.depth-b.depth);

    for (const tip of tips) {
      const h=.55;
      branch(c, trunk.x*h, trunk.y*h, tip.elbow.x, tip.elbow.y, tip.x, tip.y,
        size*.009,false);
    }

    {
      const pairs = p.looks!.leafPairs;
      for (let i = 0; i < pairs*2; i++) {
        const height = .13+.52*i/(pairs*2) + .018*sin(i*7+p.seed);
        const side = i%2 ? 1 : -1;
        const ripple = .17*breeze*sin(t*6+i+p.seed);
        const angle = side*(-.39-height*.54 + wet*.62 + ripple + .21*cos(i*4+p.seed));
        const length=.14+.038*cos(i*5+p.seed)+.025*sin(height*5);
        const x = size*(height*height*bend*cos(yaw) + length*.78*side*cos(angle));
        const y = size*(-height + .08*wet + length*.78*side*sin(angle));
        oval(c, x, y, size*length, size*.056, tone(p.foliage, .9+i%4*.13), angle);
        if (size > 26) oval(c, x, y, size*length*.88, size*.006, tone(p.foliage, 1.5), angle);
      }
    }

    const blooms:{x:number;y:number}[]=[];
    for(const {x,y,wave} of tips){
      const r=size*.091,ry=r*(.93-wet*.23+wave*.06);
      c.drawImage(this.pigment,x-r,y-ry,2*r,2*ry);
      if(wet>.12 && size>46)oval(c,x+r*.54,y+ry*.8,r*.15,r*.22,'#e4faffb0');
      blooms.push({x,y});
    }
    return blooms;
  }

  shrub(c:Brush,size:number,time:number,wind:number,wet:number,bare=false){
    const p=this.p, h=habit(p);
    const {stems,twigs}=shrubFrame(p,wind,wet,time);
    const limbs=[...twigs,...stems];
    c.save();c.scale(size,size);c.lineCap='round';
    function wood([a,b,d,e]:Axis,width:number){
      c.beginPath();c.moveTo(a.x,a.y);c.bezierCurveTo(b.x,b.y,d.x,d.y,e.x,e.y);
      c.lineWidth=width;c.strokeStyle='#493526';c.stroke();
      c.lineWidth=width*.34;c.strokeStyle='#ae7950';c.stroke();
    }
    for(const axis of stems) wood(axis,.021);
    for(const axis of twigs) wood(axis,.01);
    if(bare){c.restore();return [];}
    if(size>60){
      for(const [i,twig] of twigs.entries()){
        for(const side of [-1,1]){
          const a=h.phase+side*i*7;
          const joint=along(twig,.24+.2*sin(a));
          const angle=side*(-.66+.45*cos(a)+.16*wind*sin(a+time*3));
          const x=joint.x+side*.047*cos(angle),y=joint.y+side*.047*sin(angle);
          oval(c,x,y,.053,.016,tone(p.foliage,.94+.28*cos(a)),angle);
          oval(c,x,y,.049,.002,tone(p.foliage,1.6),angle);
        }
      }
    }
    for(const [i,axis] of limbs.entries()){
      const {x,y}=axis[3], phase=h.phase+i*2.4;
      const r=.182+.054*cos(phase);
      c.save();c.translate(x,y);c.rotate(h.roll+.34*sin(phase)+wind*.08);
      c.drawImage(crown(p.foliage,i%5),-r,-r*.83,r*2,r*1.66);
      if(size>55){
        for(let j=0;j<12;j++){
          const a=phase+j*2.4;
          oval(c,r*.78*cos(a),r*.65*sin(a),.033,.012,tone(p.foliage,1.14-.38*sin(a)),a+.45*sin(phase+j)+.28*wind*sin(time*6+a));
        }
      }
      c.restore();
    }
    const blooms=[];
    for(let i=0;i<this.flowers;i++){
      const tip=limbs[i%limbs.length]![3];
      const a=i*2.4+h.phase,r=.043+.012*sin(a*4);
      const x=tip.x+.083*cos(a),y=tip.y+.066*sin(a);
      c.save();c.translate(x,y);c.rotate(a*.31);
      c.drawImage(this.pigment,-r,-r*.86,2*r,r*1.72);c.restore();
      blooms.push({x:x*size,y:y*size});
    }
    c.restore();
    return blooms;
  }
}
