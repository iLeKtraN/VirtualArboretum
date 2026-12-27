import { type Plant, type Point, random } from './garden';
import { tone, oval } from './specimen';
import type { Climate } from './weather';

type Brush = CanvasRenderingContext2D;
type Joint = { angle: number; rise: number; span: number; radius: number; phase: number };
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
  private readonly wood: boolean;
  private readonly tree: boolean;
  private readonly flowers: number;
  private readonly pigment: HTMLCanvasElement;

  constructor(p: Plant) {
    this.p = p;
    this.tree = p.kind === 'Tree';
    this.wood = p.kind !== 'Annual';
    const rand = random(p.seed*891);
    const f = p.looks?.flowers;
    this.flowers = f ? Math.round(f.opened-f.spent) : 0;
    const count = this.tree ? 17 : this.wood ? Math.round(p.looks!.bush!.stems*2) : this.flowers;
    this.pigment = flower(blossom(p));
    this.joints = Array.from({length: count}, (_, i) => {
      const u = i/Math.max(1,count-1);
      const width = this.tree ? .21 + rand()*.12 : .39;
      return {
        angle: i*2.4 + p.seed + rand()*.24,
        rise: this.wood ? .48 + .41*u + .06*rand() : 1 - .47*u,
        span: this.wood ? width*(1-.82*u) : .35*u,
        radius: this.tree ? .158 + rand()*.105 : .23 + rand()*.066,
        phase: rand()*tau,
      };
    });
  }

  // A rooted skeleton in local xyz coordinates. Bend is evaluated at the root,
  // elbow and tip; soft stems lean and lose more height than woody branches.
  draw(c: Brush, size: number, yaw: number, climate: Climate, exposure:{rain:number;wind:number}) {
    const { p, tree, wood } = this;
    const [u,,v] = p.position;
    const t = climate.time, wet = climate.wet*exposure.rain;
    const breeze = climate.bend(u, v, p.height, p.seed)*exposure.wind;
    const flexibility = tree ? .047 : wood ? .105 : .255;
    const bend = breeze*flexibility;
    const stem = tree ? .44 : wood ? .21 : .41;
    const lean = bend*stem*stem;
    const project = ([x,y,z]: Point) => ({
      x: (x*cos(yaw) - z*sin(yaw))*size,
      y: (-y + .27*(z*cos(yaw)+x*sin(yaw)))*size,
      depth: z*cos(yaw) + x*sin(yaw),
    });
    const trunk = project([lean, stem, 0]);
    branch(c, 0, 0, -.014*size, -.23*size, trunk.x, trunk.y, size*(tree ? .04 : .022), wood);

    const tips = this.joints.map(j => {
      const wave = Math.abs(breeze)*sin(t*(tree ? 2.8 : 5.1) + j.phase);
      const sag = wet*(tree ? .008 : wood ? .044 : .18)*(j.span+.38);
      const spread = j.span + sag*.68;
      const x = spread*cos(j.angle) + bend*j.rise**2 + wave*flexibility*.16;
      const z = spread*sin(j.angle) + wave*.019;
      const y = j.rise - sag - .5*bend*bend - wave*.012;
      const tip = project([x,y,z]);
      const elbow = project([x*.5 - bend*.22, (y+stem)*.5 + (wood ? -.046 : .1), z*.54]);
      return { ...tip, elbow, j, wave };
    }).sort((a,b) => a.depth-b.depth);

    for (const tip of tips) {
      const h = tree ? .54+tip.j.rise*.43 : .55;
      branch(c, trunk.x*h, trunk.y*h, tip.elbow.x, tip.elbow.y, tip.x, tip.y,
        size*(tree ? .015 : wood ? .011 : .009), wood);
    }

    if (!wood) {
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
    let heads = 0;
    for (const { x,y,j,wave } of tips) {
      if (wood) {
        const r = size*j.radius;
        const stamp = crown(p.foliage, Math.floor(j.phase));
        c.drawImage(stamp, x-r, y-r*.94, r*2, r*1.88);
        if (size > 55) {
          // Loose leaves around the canopy have a faster flutter than the branch.
          for (let i = 0; i < 7; i++) {
            const a = i*2.4+j.phase;
            oval(c,x+r*.81*cos(a),y+r*.75*sin(a),r*.094,r*.041,
              tone(p.foliage, 1.19-.34*sin(a)), a + wave*.95);
          }
        }
      }
      const count = wood ? Math.min(2, this.flowers-heads) : 1;
      for (let i = 0; i < count; i++) {
        const r = size*(wood ? .058 : .091);
        const fx = x + (wood ? (i-.5)*r*3.1 : 0);
        const fy = y + (wood ? sin(j.phase+i)*r : 0);
        const ry = r*(.93 - wet*.23 + wave*.06);
        c.drawImage(this.pigment, fx-r, fy-ry, 2*r, 2*ry);
        if (wet>.12 && size>46) {
          oval(c,fx+r*.54,fy+ry*.8,r*.15,r*.22,'#e4faffb0');
        }
        blooms.push({x:fx,y:fy});
        heads++;
      }
    }
    return tree ? tips : blooms;
  }
}
