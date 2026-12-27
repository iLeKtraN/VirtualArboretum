import { type Plant, type Point, random } from './garden';

const tau = 2*Math.PI;
const {sin,cos} = Math;
type Brush = CanvasRenderingContext2D;
export function tone(rgb: number, light: number) {
  const channel = (n:number) => Math.min(255,Math.floor(((rgb >> n)&255)*light));
  return `rgb(${channel(16)},${channel(8)},${channel(0)})`;
}

export function oval(c: Brush, x: number, y: number, w: number, h: number, colour: string, angle=0) {
  c.fillStyle=colour;
  c.beginPath();
  c.ellipse(x,y,w,h,angle,0,tau);
  c.fill();
}

type Face = {vertices:Point[]; colour:string; depth:number};

// Local coordinates are relative to the height of a plant. The 3D view uses
// rings of triangles around each crown, branch, leaf and flower head.
export function specimen(p: Plant, solid: boolean, yaw: number, resolution:number) {
  const canvas=document.createElement('canvas');
  canvas.width=resolution*2;
  canvas.height=Math.ceil(resolution*1.65);
  const c=canvas.getContext('2d')!;
  c.translate(resolution, resolution*1.36);
  c.scale(resolution,resolution);
  const rand=random(p.seed);
  const faces:Face[]=[];
  function project([x,y,z]:Point):Point {
    if (!solid) return [x,-y+z*.14,z];
    const d=x*sin(yaw)+z*cos(yaw);
    return [x*cos(yaw)-z*sin(yaw),d*.52-y*.854,d*.854+y*.52];
  }
  function triangle(a:Point,b:Point,d:Point,colour:string) {
    faces.push({vertices:[a,b,d],colour,depth:(a[2]+b[2]+d[2])/3});
  }
  function mass(centre:Point, size:Point, rgb:number, tilt=0, sides=6) {
    const [x,y,z]=centre;
    const [w,h,r]=size;
    const rings:Point[][]=[];
    for (let i=0;i<=4;i++) {
      const lat=Math.PI*(i/4-.5);
      const row:Point[]=[];
      for (let j=0;j<sides;j++) {
        const a=tau*j/sides;
        const dx=w*cos(a)*cos(lat), dy=h*sin(lat);
        row.push(project([x+dx*cos(tilt)-dy*sin(tilt),y+dx*sin(tilt)+dy*cos(tilt),z+r*sin(a)*cos(lat)]));
      }
      rings.push(row);
    }
    for (let i=0;i<4;i++) for(let j=0;j<sides;j++){
      const k=(j+1)%sides, low=rings[i]!, high=rings[i+1]!;
      const a=tau*(j+.5)/sides;
      const lat=Math.PI*((i+.5)/4-.5);
      const light=.98+.35*sin(lat)+.26*cos(lat)*cos(a+2.4);
      if(i!==0) triangle(low[j]!,low[k]!,high[k]!,tone(rgb,light));
      if(i!==3) triangle(low[j]!,high[k]!,high[j]!,tone(rgb,light+.04));
    }
  }

  function stem(start:Point,end:Point,r:number,colour:number) {
    const a=project(start), b=project(end);
    if(solid) {
      // Tapered branch, with the cross sections perpendicular to its axis.
      const dx=end[0]-start[0],dy=end[1]-start[1],dz=end[2]-start[2];
      const length=Math.hypot(dx,dy,dz), horizontal=Math.hypot(dx,dz);
      const ux=horizontal?dz/horizontal:1,uz=horizontal?-dx/horizontal:0;
      const ring=(point:Point,radius:number,t:number)=>project([
        point[0]+radius*(ux*cos(t)+dy*uz/length*sin(t)),
        point[1]+radius*(dz*ux-dx*uz)/length*sin(t),
        point[2]+radius*(uz*cos(t)-dy*ux/length*sin(t))]);
      for(let i=0;i<5;i++){
        const u=tau*i/5,v=tau*(i+1)/5;
        const col=tone(colour,1+.25*cos(u));
        triangle(ring(start,r,u),ring(start,r,v),ring(end,r*.62,v),col);
        triangle(ring(start,r,u),ring(end,r*.62,v),ring(end,r*.62,u),col);
      }
    } else {
      c.beginPath();
      c.moveTo(a[0]-r,a[1]);
      c.quadraticCurveTo(a[0]-r,(a[1]+b[1])/2,b[0]-r*.45,b[1]);
      c.lineTo(b[0]+r*.45,b[1]);
      c.quadraticCurveTo(a[0]+r,(a[1]+b[1])/2,a[0]+r,a[1]);
      c.fillStyle=tone(colour,1);c.fill();
      c.strokeStyle=tone(colour,1.4);c.lineWidth=r*.25;c.stroke();
    }
  }
  function foliage(pos:Point,radius:number,col:number) {
    const [x,y]=project(pos);
    if(solid) {
      mass(pos,[radius,radius*.9,radius],col,0,9);
      return;
    }
    const gradient=c.createLinearGradient(x,y-radius,x,y+radius);
    gradient.addColorStop(0,tone(col,1.35));
    gradient.addColorStop(1,tone(col,.65));
    c.fillStyle=gradient;c.beginPath();c.arc(x,y,radius*.88,0,tau);c.fill();
    for(let i=0;i<230;i++) {
      const a=rand()*tau,b=Math.sqrt(rand()),u=b*cos(a),v=b*sin(a);
      const length=radius*(.047+rand()*.13);
      const shade=1.01-.28*v-.13*u+rand()*.42-.18;
      oval(c,x+u*radius,y+v*radius,length,length*.58,tone(col,shade),a+.6);
    }
  }
  const tree=p.kind==='Tree', bush=p.kind==='Shrub';
  const pigment=({white:0xfff9db,red:0xe74b37,yellow:0xffb827})[p.looks?.plant.flowerColour??'white'];
  function bloom(pos:Point,r:number) {
    const [x,y]=project(pos);
    if(solid) {
      mass(pos,[r,r*.75,r],pigment);
      mass([pos[0],pos[1]+r*.56,pos[2]],[r*.47,r*.43,r*.47],0xffb02c,0,4);
    } else {
      for(let j=0;j<6;j++) {
        const a=j*tau/6;
        oval(c,x+cos(a)*r*.55,y+sin(a)*r*.48,r*.58,r*.42,tone(pigment,1-.18*sin(a)),a);
      }
      oval(c,x,y,r*.34,r*.3,'#ffca45');
      oval(c,x-r*.1,y-r*.09,r*.13,r*.12,'#fff2ab');
    }
  }
  if(tree||bush) {
    const trunk:Point=[.018,tree?.45:.15,0];
    stem([0,0,0],trunk,tree?.041:.025,0x694a32);
    const crowns:Point[]=[];
    const count=tree?12:Math.round(p.looks!.bush!.stems)*2;
    for(let i=0;i<count;i++){
      const t=i/count,az=i*2.4,reach=(1-t*.8)*(tree?.275:.43);
      const end:Point=[reach*cos(az),.5+.37*t+.04*rand(),reach*sin(az)];
      const from:Point=[.012,tree?.21+t*.28:.09,0];
      const elbow:Point=[end[0]*.73,(from[1]+end[1])*.44,end[2]*.73];
      stem(from,elbow,.017,0x6e4d32);
      stem(elbow,end,.011,0x695039);
      crowns.push(end);
    }
    crowns.sort((a,b)=>a[2]-b[2]);
    for(const centre of crowns) foliage(centre,tree?.186:.256,p.foliage);
    if(bush) for(let i=0;i<p.looks!.flowers.opened;i++) {
      const point=crowns[i%crowns.length]!;
      bloom([point[0]+.17*sin(i*8),point[1]+.11*cos(i),point[2]+.205],.053);
    }
  } else {
    const looks=p.looks!;
    const open=Math.round(looks.flowers.opened-looks.flowers.spent);
    const ends:Point[]=[];
    for(let i=0;i<open;i++){
      const a=i*2.4,t=i/open;
      const pos:Point=[.36*t*cos(a),1-.43*t,.36*t*sin(a)];
      stem([0,i===0?0:.18,0],pos,i===0?.023:.012,0x57733a);
      ends.push(pos);
    }
    for(let i=0;i<looks.leafPairs*2;i++){
      const a=i*2.4, h=.12+.047*i;
      const pos:Point=[.15*cos(a),h,.15*sin(a)];
      const [x,y]=project(pos);
      const tilt=cos(a)*.57;
      if(solid) mass(pos,[.186,.052,.085],p.foliage,tilt);
      else {
        oval(c,x,y,.177,.063,tone(p.foliage,.86+(i%4)*.16),-tilt);
        oval(c,x,y,.15,.006,tone(p.foliage,1.44),-tilt);
      }
    }
    ends.forEach(point=>bloom(point,.091));
  }
  faces.sort((a,b)=>a.depth-b.depth);
  for(const face of faces) {
    c.beginPath();
    for (const [x,y] of face.vertices) c.lineTo(x,y);
    c.closePath();
    c.fillStyle=face.colour;
    c.fill();
    c.lineWidth=.65/resolution;
    c.strokeStyle=face.colour;
    c.stroke();
  }
  return canvas;
}
