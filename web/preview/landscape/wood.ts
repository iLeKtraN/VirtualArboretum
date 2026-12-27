import { variationOf } from '../../src/drawing/variation';
import { along,type Axis } from '../botany/architecture';
import type { Plant } from './garden';

export function habit(p:Plant) {
  const vary=variationOf('woody-'+p.seed);
  return {
    lean:vary('light')*.158,
    bend:vary('stem')*.22,
    width:1+.24*vary('reach'),
    lift:vary('elevation')*.098,
    roll:vary('roll')*.32,
    phase:vary('angle')*Math.PI,
  };
}

// Fixed branch attachments, evaluated again with the current load and wind.
// Coordinates are fractions of mature height, relative to the root.
export function shrubFrame(p:Plant,wind:number,water:number,time:number){
  const h=habit(p), vary=variationOf(String(p.seed));
  const count=Math.ceil(p.looks!.bush!.stems);
  const stems:Axis[]=[],twigs:Axis[]=[];
  for(let i=0;i<count;i++){
    const a=h.phase+i*2.4;
    const spread=Math.cos(a)*(.28+.17*vary('spread'+i))*h.width;
    const height=.86-.51*Math.abs(spread)+.11*vary('height'+i)+.058*Math.sin(a);
    const x=spread+h.lean*height+wind*.11*height**2;
    const y=-height+water*(.032+.09*Math.abs(spread));
    const foot=.061*Math.cos(a);
    const axis:Axis=[
      {x:foot,y:0},
      {x:foot+h.bend*.33,y:y*.36},
      {x:x*.94+.14*vary('bow'+i),y:y*.62},
      {x,y}
    ];
    stems.push(axis);
    for(const side of [-1,1]){
      const key=i+'/'+side;
      const joint=along(axis,.39+.18*vary('node'+key));
      const dx=side*(.15+.066*vary('fork'+key));
      const flutter=wind*.023*Math.sin(time*3.7+a+side);
      const end={x:x+dx+flutter,y:Math.min(joint.y-.064,y+.15+.13*vary('rise'+key)+side*h.lift+flutter)};
      twigs.push([joint,{x:joint.x+dx*.55,y:joint.y-.08},
        {x:end.x+.063*vary('hook'+key),y:end.y+Math.min(.115,(joint.y-end.y)*.51)},end]);
    }
  }
  return {stems,twigs};
}
