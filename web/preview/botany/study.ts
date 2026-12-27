import { drawPressed } from '../../src/drawing/plant';
import { profiles, snapshot, stages, type Profile } from './profiles';
import { drawAnnual } from './annual';
import { bank, paintBank } from './bank';

const get=<T extends HTMLElement=HTMLElement>(selector:string)=>document.querySelector<T>(selector)!;
const strip=get('#plants'), modal=get<HTMLDialogElement>('dialog');
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
const query=new URLSearchParams(location.search);
const requested=Number(query.get('stage')??4);
let mode=0,stage=stages[requested]?requested:4,selected=0,paused=reduced.matches,clock=0,previous=0;
const backdrop=bank();
const plots=profiles.map((p,i)=>{
  const article=document.createElement('article');
  const art=document.createElement('div');
  art.className='art';
  const label=document.createElement('button');
  label.className='label';
  art.onclick=label.onclick=()=>{selected=i;modal.showModal();details();};
  const summary=document.createElement('p');
  summary.className='summary';
  article.append(art,label,summary);strip.append(article);
  const tab=document.createElement('button');
  tab.textContent=p.name;
  tab.onclick=()=>{strip.scrollTo({left:i*strip.clientWidth,behavior:reduced.matches?'instant':'smooth'});};
  get('nav').append(tab);
  return {art,label,tab,summary};
});
function mark(){
  plots.forEach(({tab},i)=>tab.ariaPressed=String(i===Math.round(strip.scrollLeft/strip.clientWidth)));
}
strip.onscroll=mark;

let live:(()=>void)[]=[];
function render(el:HTMLElement,p:Profile,view:number,inspect=false){
  const l=snapshot(p,stage);
  el.replaceChildren();
  const width=el.clientWidth/(view===1?2:1),height=el.clientHeight;
  const ratio=inspect||stage<2 ? 1 : l.heightCm/Math.max(...profiles.map(profile=>snapshot(profile,stage).heightCm));
  const size=Math.min(height*.83,width*.95)*ratio*(stage===0 ? .54 : stage===1 ? .81 : 1);
  const id=String(p.id);
  if(view!==2){
    const canvas=document.createElement('canvas');
    const d=Math.min(2,Math.max(1.5,devicePixelRatio));
    canvas.width=width*d;canvas.height=height*d;
    canvas.setAttribute('aria-label',p.name+' in the garden');
    el.append(canvas);
    const c=canvas.getContext('2d')!;
    c.scale(d,d);
    const draw=()=>{
      c.clearRect(0,0,width,height);
      c.save();c.translate(width/2,height-3);
      const breeze=.22*Math.sin(clock*1.47-p.id*.45)+.11*Math.sin(clock*2.3-p.id*.21);
      drawAnnual(c,l,id,size,clock,breeze,0);c.restore();
    };
    draw();
    if(!inspect) live.push(draw);
  }
  if(view!==0){
    const {frame,shapes}=drawPressed(l,id);
    const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
    svg.setAttribute('viewBox',frame);
    svg.setAttribute('preserveAspectRatio','xMidYMax meet');
    svg.setAttribute('aria-label',p.name+' in the journal');
    const journalSize=stage===1 ? 1.43 : 1.19;
    svg.style.height=(size*journalSize)+'px';
    svg.style.transform='translateY('+Math.round(size*journalSize*.07-3)+'px)';
    if(stage===0){
      svg.setAttribute('viewBox','156 419 48 34');
      svg.style.height=(size*1.55)+'px';
      svg.style.transform='translateY('+Math.round(size*.137-3)+'px)';
    }
    svg.innerHTML=shapes;el.append(svg);
  }
}
function details(){
  const p=profiles[selected]!,l=snapshot(p,stage);
  get('#name').textContent=p.name;
  render(get('#pair'),p,1,true);
  const {leafForm,hairs,flowerColour,petalForm}=l.plant;
  const traits=[l.heightCm+' cm'];
  if(stage>0) traits.push(leafForm+' leaves',hairs>.5?'fine hairs':'sparse hairs');
  if(l.sideShoots) traits.push(l.sideShoots+' side shoots');
  if(stage===3) traits.push(l.flowers.buds+' buds');
  if(stage===4) traits.push(l.flowers.opened+' '+petalForm+' '+flowerColour+' flowers');
  if(stage>4) traits.push(l.flowers.pods+' pods');
  if(l.fallenLeafPairs) traits.push(l.fallenLeafPairs+' leaf pairs shed');
  if(stage===0)traits.push('seed leaves');
  get('#traits').textContent=traits.join(' · ');
  get('strong').textContent=stages[stage]!;
  get<HTMLButtonElement>('#prev').disabled=stage===0;
  get<HTMLButtonElement>('#next').disabled=stage===stages.length-1;
  get<HTMLAnchorElement>('#find').href='../landscape/?annual='+p.id+'&stage='+stage;
}
function layout(){
  live=[];
  document.body.classList.toggle('garden',mode===0);
  document.body.classList.toggle('paired',mode===1);
  plots.forEach(({art,label,summary},i)=>{
    const p=profiles[i]!;
    const l=snapshot(p,stage);
    summary.textContent=stage===0?'Seed leaves':stage===1?l.plant.leafForm+' leaves':stage===2?l.sideShoots+' side shoots':stage===3?l.flowers.buds+' buds':stage===4?l.plant.petalForm+' '+l.plant.flowerColour+' flowers':stage===5?l.flowers.pods+' seed pods':l.fallenLeafPairs+' leaf pairs shed';
    label.innerHTML='<b>'+p.name+'</b><span>'+snapshot(p,stage).heightCm+' cm</span>';
    render(art,p,mode);
  });
  if(mode===0){
    const rect=plots[0]!.art.getBoundingClientRect();
    const xs=strip.scrollWidth>strip.clientWidth+1?[strip.clientWidth/2]:plots.map(({art})=>{
      const box=art.getBoundingClientRect();return box.x+box.width/2;
    });
    paintBank(get('#pond'),backdrop,xs,rect.bottom-3);
  }
  get('#stage').querySelectorAll('button').forEach((b,i)=>b.ariaPressed=String(i===stage));
  get('#views').querySelectorAll('button').forEach((b,i)=>b.ariaPressed=String(i===mode));
  get('#wind').hidden=mode===2;
  get<HTMLAnchorElement>('header a').href='../landscape/?stage='+stage;
  if(modal.open)details();
  schedule();
  mark();
}
stages.forEach((name,i)=>{
  const btn=document.createElement('button');
  btn.textContent=name;btn.onclick=()=>{stage=i;layout();};get('#stage').append(btn);
});
get('#views').querySelectorAll('button').forEach((b,i)=>b.onclick=()=>{mode=i;layout();});
get('#close').onclick=()=>modal.close();
get('#prev').onclick=()=>{stage--;layout();};
get('#next').onclick=()=>{stage++;layout();};
function motion(value:boolean){
  paused=value;
  schedule();
  get('#wind').ariaLabel=get('#wind').title=paused?'Play breeze':'Pause breeze';
  get('#wind path').setAttribute('d',paused?'M6 4L19 12L6 20Z':'M8 5v14M16 5v14');
}
get('#wind').onclick=()=>motion(!paused);
reduced.onchange=()=>motion(reduced.matches);
let frame=0;
function schedule(){
  if(!frame&&!paused&&!modal.open&&mode!==2&&!document.hidden){
    frame=requestAnimationFrame(animate);
  }
}
modal.onclose=schedule;
document.onvisibilitychange=schedule;
function animate(now:number){
  frame=0;
  if(now-previous>=32){
    if(!paused&&!modal.open&&mode!==2){
      clock+=Math.min(.1,(now-previous)/1000);
      for(const draw of live)draw();
    }
    previous=now;
  }
  schedule();
}
motion(paused);
layout();
new ResizeObserver(layout).observe(strip);
const initial=profiles.findIndex(p=>p.id===Number(query.get('annual')));
if(initial>=0)strip.scrollLeft=initial*strip.clientWidth;
void document.fonts.ready.then(layout);
