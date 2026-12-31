// Writes plant-language-examples.json: what both teams' tests have to reproduce (contract/plant-language.md).
//   node contract/plant-language-examples.mjs
import {writeFileSync} from 'node:fs';
import {U,build,plants,siteOf,branchSiteOf,headsLeft,tipOrder} from './plant-language-trial.mjs';

const idOf=number=>`00000000-0000-4000-8000-${String(number).padStart(12,'0')}`;
const id=idOf(1);
const round=v=>Math.round(v*1e6)/1e6+0;
const [genes,grown]=plants['Tall annual'];
const [woody,bush]=plants['Winterwake'];
const [broad,tree]=plants['Broad tree'];
const branch={path:'1/3.0',size:1,genes:{...genes,BRA:70}};
const inFlower={...grown,floweringStems:1};
const asleep={floweringStems:null};
const manyStems={...bush,floweringStems:9};
// The first tree (ADR 0043): it flowers before it is full-grown, and gets more nodes only between two flowerings.
const gold={...genes,THK:.04,PHY:'alternate',BRP:.85,BRA:52,BLR:.62,API:.35,GRV:.45,LFL:55,LFW:.5,LFN:9,LFP:55,LVS:1,FLN:.7};
const young={...grown,heightCm:320,nodes:12,branchesFrom:6,floweringStems:1};
const limb={path:'1/6.0',size:1,genes:{...gold,GRV:-.6}};
const twig={path:'1/6.0',genes:woody};

// title, genes, state, and what else there is: branch, flowers (count, pruned, pods: the numbers of the heads that bear one), number of the id
const cases=[
  ['Full-grown, with four heads',genes,inFlower,{flowers:{count:4,pruned:0,pods:[]}}],
  ['The same after two were pruned and two new ones grew',genes,inFlower,{flowers:{count:4,pruned:2,pods:[]}}],
  ['Heads 0 and 2 bear pods, before a cut',genes,inFlower,{flowers:{count:4,pruned:0,pods:[0,2]}}],
  ['The same after a cut took 1 and 3, with a new head',genes,inFlower,{flowers:{count:3,pruned:2,pods:[0,2]}}],
  ['The same with the next head 40% grown',genes,inFlower,{flowers:{count:3.4,pruned:2,pods:[0,2]}}],
  ['A seedling without a node',genes,{...grown,...asleep,heightCm:3,nodes:0,branchesFrom:null}],
  ['Growing its fourth node',genes,{...grown,...asleep,heightCm:28,nodes:3.4}],
  ['No side shoots yet',genes,{...grown,...asleep,heightCm:15,nodes:2,branchesFrom:null}],
  ['Its leaves not out yet',genes,{...inFlower,leafSize:0}],
  ['Half of its leaves fallen',genes,{...inFlower,leavesFallen:.5}],
  ['With a mutated branch, 60% grown',genes,inFlower,{branch:{...branch,size:.6},flowers:{count:4,pruned:0,pods:[]}}],
  ['After the branch was cut',genes,inFlower,{branch:{...branch,genes:null},flowers:{count:4,pruned:0,pods:[]}}],
  ['A branch at the end of a shoot whose leader is as strong as can be',genes,{...grown,...asleep,heightCm:8,nodes:1,branchesFrom:null},{branch:{path:'1/1.0',size:.5,genes:{...genes,API:1}}}],
  ['Three stems and a fourth that is 30% grown; the third grew after the buds had formed',woody,{...bush,stems:3.3,floweringStems:2},{flowers:{count:3,pruned:0,pods:[]}}],
  ['Asleep for the winter',woody,{...bush,...asleep,stems:3,leavesFallen:1}],
  ['Many stems, the mutated branch 60% grown',woody,manyStems,{branch:{...twig,size:.6},isLarge:true}],
  ['The same at 70%: its two heads stay where they are',woody,manyStems,{branch:{...twig,size:.7},isLarge:true}],
  ['Tips that can flower only at the third step from the stem',{...broad,FLN:.01},{...tree,floweringStems:1},{flowers:{count:4,pruned:0,pods:[]},number:2,isLarge:true}],
  ['A tree in its first flower, with 12 of its 20 nodes and a mutated branch',gold,young,{branch:limb,flowers:{count:48,pruned:0,pods:[]},number:3,isLarge:true}],
  ['The same half-way, in a later flowering: the branch is where it was',gold,{...young,heightCm:560,nodes:16},{branch:limb,flowers:{count:84,pruned:0,pods:[]},number:3,isLarge:true}],
  ['The same full-grown',gold,{...young,heightCm:800,nodes:20},{branch:limb,flowers:{count:120,pruned:0,pods:[]},number:3,isLarge:true}],
  ['No tip that can flower, so all heads sit on the first stem',{...genes,FLN:0},inFlower,{flowers:{count:2,pruned:0,pods:[]}}],
];
const examples=cases.map(([title,g,state,{branch=null,flowers=null,number=1,isLarge=false}={}])=>{
  const mutated=branch&&{...branch,genes:branch.genes&&shown(branch.genes)};
  const plant=build(idOf(number),shown(g),state,mutated);
  const shoots=plant.axes.sort((a,b)=>tipOrder(a.part,b.part));
  return {
    title,id:idOf(number),genes:shown(g),state,branch:mutated,flowers,
    expected:{
      shootCount:shoots.length,
      // Left out for the largest plants
      shoots:isLarge?null:shoots.map(a=>({path:a.part,base:a.points[0].map(round),tip:a.points.at(-1).map(round),thickness:round(a.D),internodes:a.points.length-1})),
      leaves:plant.leaves.length,
      tips:plant.flowers.map(f=>f.path).sort(tipOrder),
      heads:flowers?headsLeft(flowers.count,flowers.pruned,flowers.pods).map(head=>({head,...siteOf(plant.flowers,head)})):[],
      branchHeads:mutated?.genes&&state.floweringStems!==null?[0,1].map(head=>({head,...branchSiteOf(mutated,head)})):[],
      stub:plant.stubs[0]?.path??null,
    },
  };
});
// The trial's colours and flower size are not part of an example.
function shown(g){const {col,bark,flo,FLZ,...rest}=g;return rest}
const draws=[['1/3.1','branch'],['1/3.1','angle'],['1/3.1','length'],['1','flower'],['1/3.1/2.1','branch'],['1/3.0/1','turn']].map(([part,purpose])=>({part,purpose,first4Bytes:U(id,part,purpose)*2**32}));
writeFileSync(new URL('plant-language-examples.json',import.meta.url),write({language:1,id,draws,examples}));
// One line for each shoot, tip and head.
function write(all){return JSON.stringify(all,null,1).replace(/[{[]\s*(?:"path"|"head"|"part")[^{}]*}/g,part=>part.replace(/\s+/g,' '))+'\n'}
for(const e of examples) console.log(e.title,'|',e.expected.shootCount,'shoots',e.expected.leaves,'leaves',e.expected.tips.length,'tips',JSON.stringify(e.expected.heads.map(h=>`${h.head}:${h.path}#${h.stalk}`)));
