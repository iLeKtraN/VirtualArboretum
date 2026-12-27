import { Tree,sheet } from './ink';
import { Growth } from './growth';
import { Climate } from './weather';
import { profiles, stages } from '../botany/profiles';
import { drawPressed } from '../../src/drawing/plant';
import { garden, shelter, type Plant } from './garden';
import { rainfall } from './weather';
import { Landscape } from './scene';
import { specimen } from './specimen';

const get = <T extends HTMLElement=HTMLElement>(selector:string) => document.querySelector<T>(selector)!;
const canvas=get<HTMLCanvasElement>('canvas');
const landscape=new Landscape(canvas);
const query=new URLSearchParams(location.search);
const requested=Number(query.get('stage')??4);
const stage=stages[requested]?requested:4;
const outdoors=garden(false,stage), greenhouse=garden(true);
get<HTMLAnchorElement>('#botany').href='../botany/?stage='+stage;
landscape.plants=outdoors;
const index=get<HTMLDialogElement>('#index'), plate=get<HTMLDialogElement>('#plate');
const output=get('output');
let selected:Plant | undefined;
let notice=0;
function say(message:string) {
  output.textContent=message;
  output.hidden=false;
  clearTimeout(notice);
  notice=window.setTimeout(()=>{output.hidden=true},1800);
}

function options(selector:string,choose:(i:number)=>void){
  const buttons=get(selector).querySelectorAll('button');
  buttons.forEach((b,i)=>b.onclick=()=>{
    if(b.ariaPressed==='true') return;
    buttons.forEach(item=>item.ariaPressed=String(item===b));
    choose(i);
  });
}

const climate=landscape.climate;
const pause=get('#pause');
const gust=get<HTMLButtonElement>('#gust');
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
let paused=reduced.matches;
function setMotion(value:boolean){
  paused=value;
  landscape.pause(value);
  pause.ariaLabel=pause.title=value?'Play motion':'Pause motion';
  pause.querySelector('path')!.setAttribute('d',value?'M6 4L20 12L6 20Z':'M8 5v14M16 5v14');
  gust.disabled=value || landscape.inside;
}
setMotion(paused);
pause.onclick=()=>setMotion(!paused);
reduced.onchange=()=>setMotion(reduced.matches);
const observer=new MutationObserver(()=>landscape.block(index.open||plate.open));
for(const dialog of [index,plate]) observer.observe(dialog,{attributeFilter:['open']});

options('#area',i=>{
  landscape.inside=i===1;
  if(landscape.inside)query.set('area','greenhouse');
  else query.delete('area');
  const suffix=query.toString();
  history.replaceState(null,'',location.pathname+(suffix?'?'+suffix:''));
  get('h1').textContent=i?'Greenhouse':'Autumn pond';
  get('#canopy').hidden=landscape.inside;
  landscape.plants=landscape.inside?greenhouse:outdoors;
  gust.disabled=paused||landscape.inside;
  for(const key of ['litter','wildlife']) get<HTMLInputElement>('#'+key).disabled=landscape.inside;
  reset();
});
options('#light',i=>{
  climate.light=(['Day','Dusk','Night'] as const)[i]!;
  document.body.classList.toggle('night',i===2);
  landscape.refresh();
});
options('#rain',i=>{
  climate.rain=rainfall[i]!;
  landscape.refresh();
});
for(const key of ['wind','clouds'] as const){
  const input=get<HTMLInputElement>('#'+key);
  input.oninput=()=>{
    climate[key]=input.valueAsNumber/100;
    landscape.refresh();
  };
}
for(const key of ['wildlife','litter','shelter'] as const){
  const input=get<HTMLInputElement>('#'+key);
  input.onchange=()=>{
    climate[key]=input.checked;
    landscape.refresh();
  };
}
get('#reverse').onclick=()=>{
  climate.direction*=-1;
  get('#reverse').textContent=climate.direction===1?'Wind →':'Wind ←';
  landscape.refresh();
};
gust.onclick=()=>climate.gust();

function reset(){
  landscape.reset();
}
get('#rotate button').onclick=()=>landscape.look(-1);
get('#rotate button:last-child').onclick=()=>landscape.look(1);
get('#zoom button').onclick=()=>landscape.magnify(.8);
get('#zoom button:last-child').onclick=()=>landscape.magnify(1.25);
get('#reset').onclick=()=>{
  landscape.overview();
};

function protection(plant:Plant){
  if(landscape.inside) return plant.kind==='Shrub'?'Pot':plant.seed<50?'Rear bed':'Front bed';
  if(plant.kind==='Tree') return 'Canopy';
  if(!climate.shelter) return 'Shelter off';
  const {wind,rain}=shelter(plant,outdoors,climate.direction);
  if(rain<.92) return 'Under canopy';
  return wind<.92?'Windbreak':'Open ground';
}

function openPlate(plant:Plant) {
  const {wind,rain}=shelter(plant,landscape.plants,climate.direction);
  get('#cover').textContent=landscape.inside||plant.kind==='Tree'||!climate.shelter?'':
    protection(plant)+' · Estimated exposure in this study is '+Math.round(wind*100)+'% of open wind and '+Math.round(rain*100)+'% of open rain.';
  selected=plant;
  get('#name').textContent=plant.name;
  const individual=!landscape.inside&&profiles.some(p=>p.id===plant.seed);
  const flowers=plant.looks?.flowers;
  const phase=individual?stages[stage]:flowers?(flowers.opened-flowers.spent)+' open flowers':'Illustrative canopy';
  get('#details').textContent=[plant.kind,plant.height.toFixed(2)+' m',phase].join(' · ');
  get('#woody').hidden=plant.kind==='Annual';
  get('#woody').querySelectorAll('button').forEach((b,i)=>b.ariaPressed=String(i===0));
  get('#locate').textContent=landscape.inside?'Find in greenhouse':'Find in garden';
  drawSpecimen(plant,plant.kind==='Annual'?2:0);
  plate.showModal();
  plate.scrollTop=0;
}

options('#woody',view=>{if(selected) drawSpecimen(selected,view);});
function drawSpecimen(plant:Plant,view:number){
  const drawing=get('#drawing');
  if(view!==2){
    const brush=sheet(840,640);
    brush.translate(420,586);
    const still=new Climate();
    still.wind=0;still.advance(0,true);
    if(plant.kind==='Tree')new Tree(plant).draw(brush,plant,449,still,view===1);
    else new Growth(plant).shrub(brush,449,0,0,0,view===1);
    brush.canvas.setAttribute('aria-label',plant.name+(view===1?' branches':' growth habit'));
    drawing.replaceChildren(brush.canvas);
  }else if(plant.looks){
    const {frame,shapes}=drawPressed(plant.looks,String(plant.seed));
    const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
    svg.setAttribute('viewBox',frame);
    svg.innerHTML=shapes;
    drawing.replaceChildren(svg);
  } else {
    const art=specimen(plant,false,0,320);
    art.setAttribute('aria-label',plant.name);
    drawing.replaceChildren(art);
  }
}

get('#locate').onclick=()=>{
  if(!selected) return;
  plate.close();
  index.close();
  landscape.locate(selected);
  say(selected.name);
};
get('#collection').onclick=()=>{
  get('#heading').textContent='Collection · '+landscape.plants.length;
  get('#hint').textContent=landscape.inside?'':!climate.shelter?'Tree shelter is off in Weather.':'Select a plant to see its estimated exposure to wind and rain in this study.';
  get('#entries').replaceChildren(...landscape.plants.map(p=>{
    const row=document.createElement('button');
    const kind=document.createElement('small');
    kind.textContent=protection(p);
    row.append(p.name,kind);
    row.onclick=()=>openPlate(p);
    return row;
  }));
  index.showModal();
  index.scrollTop=0;
};

if(query.get('area')==='greenhouse')get('#area button:last-child').click();

type Pointer={x:number;y:number};
const pointers=new Map<number,Pointer>();
let start:Pointer|undefined;
const distance=()=>{
  const [a,b]=Array.from(pointers.values());
  return a&&b ? Math.max(1,Math.hypot(a.x-b.x,a.y-b.y)) : 1;
};
canvas.onpointerdown=e=>{
  canvas.setPointerCapture(e.pointerId);
  const pt={x:e.clientX,y:e.clientY};
  pointers.set(e.pointerId,pt);
  start=pointers.size===1?pt:undefined;
};
canvas.onpointermove=e=>{
  const x=e.clientX,y=e.clientY;
  const prev=pointers.get(e.pointerId);
  if(!prev){
    const plant=landscape.hit(x,y);
    canvas.style.cursor=plant?'pointer':'grab';
    canvas.title=plant?.name??'';
    return;
  }
  const before=distance();
  pointers.set(e.pointerId,{x,y});
  if(start&&Math.hypot(x-start.x,y-start.y)<5) return;
  start=undefined;
  canvas.style.cursor='grabbing';
  if(pointers.size===2) {
    const [a,b]=Array.from(pointers.values());
    landscape.magnify(distance()/before,(a!.x+b!.x)/2,(a!.y+b!.y)/2);
  } else landscape.pan(x-prev.x,y-prev.y);
};
canvas.onpointerup=e=>{
  if(start) {
    const plant=landscape.hit(e.clientX,e.clientY);
    if(plant) openPlate(plant);
  }
  pointers.delete(e.pointerId);
  start=undefined;
};
canvas.onpointercancel=e=>{pointers.delete(e.pointerId);start=undefined};
canvas.addEventListener('wheel',e=>{
  if(e.ctrlKey) return;
  e.preventDefault();
  landscape.magnify(Math.exp(-e.deltaY*.0015),e.clientX,e.clientY);
},{passive:false});
canvas.onkeydown=e=>{
  switch(e.key) {
    case 'ArrowLeft':landscape.pan(60,0);break;
    case 'ArrowRight':landscape.pan(-60,0);break;
    case 'ArrowUp':landscape.pan(0,60);break;
    case 'ArrowDown':landscape.pan(0,-60);break;
    case '+':case '=':landscape.magnify(1.25);break;
    case '-':landscape.magnify(.8);break;
    case 'Home':landscape.overview();break;
    default:return;
  }
  e.preventDefault();
};
const individual=outdoors.find(p=>p.seed===Number(query.get('annual'))&&profiles.some(profile=>profile.id===p.seed));
if(individual&&!landscape.inside){
  get<HTMLAnchorElement>('#botany').href+='&annual='+individual.seed;
  const resize=new ResizeObserver(()=>{
    if(!canvas.clientWidth)return;
    resize.disconnect();
    landscape.locate(individual);
    say(individual.name+' · '+stages[stage]);
  });
  resize.observe(canvas);
}
