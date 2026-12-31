// Writes plant-language-examples.json: what both teams' tests have to reproduce once the language is agreed.
//   node contract/drafts/plant-language-examples.mjs
import {writeFileSync} from 'node:fs';
import {U,build,plants,siteOf,tipOrder} from './plant-language-trial.mjs';

const id='00000000-0000-4000-8000-000000000001';
const round=v=>Math.round(v*1e6)/1e6+0;
const [genes,grown]=plants['Tall annual'];
const [woody,bush]=plants['Winterwake'];
const branch={path:'1/3.0',size:1,genes:{...genes,BRA:70}};
const inFlower={...grown,floweringStems:1};

// title, genes, state, branch, numbers of the heads that are there
const cases=[
  ['Full-grown, with four heads',genes,inFlower,null,[0,1,2,3]],
  ['The same after heads 0 and 1 were pruned and two new ones grew',genes,inFlower,null,[2,3,4,5]],
  ['A seedling without a node',genes,{...grown,heightCm:3,nodes:0,branchesFrom:null,floweringStems:null},null,[]],
  ['Growing its fourth node',genes,{...grown,heightCm:28,nodes:3.4,floweringStems:null},null,[]],
  ['No side shoots yet',genes,{...grown,heightCm:15,nodes:2,branchesFrom:null,floweringStems:null},null,[]],
  ['Its leaves not out yet',genes,{...inFlower,leafSize:0},null,[]],
  ['Half of its leaves fallen',genes,{...inFlower,leavesFallen:.5},null,[]],
  ['With a mutated branch, 60% grown',genes,inFlower,{...branch,size:.6},[0,1,2,3]],
  ['After the branch was cut',genes,inFlower,{...branch,genes:null},[0,1,2,3]],
  ['Three stems and a fourth that is 30% grown; the third grew after the buds had formed',woody,{...bush,stems:3.3,floweringStems:2},null,[0,1,2]],
  ['Asleep for the winter',woody,{...bush,stems:3,leavesFallen:1,floweringStems:null},null,[]],
];
const examples=cases.map(([title,g,state,branch,heads])=>{
  const plant=build(id,shown(g),state,branch&&{...branch,genes:branch.genes&&shown(branch.genes)});
  return {
    title,genes:shown(g),state,branch:branch&&{...branch,genes:branch.genes&&shown(branch.genes)},
    expected:{
      shoots:plant.axes.sort((a,b)=>tipOrder(a.part,b.part)).map(a=>({path:a.part,base:a.points[0].map(round),tip:a.points.at(-1).map(round),thickness:round(a.D),internodes:a.points.length-1})),
      leaves:plant.leaves.length,
      tips:state.floweringStems===null?[]:plant.flowers.map(f=>f.path).sort(tipOrder),
      heads:heads.map(head=>({head,...siteOf(plant.flowers,head)})),
      branchHeads:branch?.genes&&state.floweringStems!==null?[0,1].map(head=>({head,...siteOf(plant.flowers,head,true)})):[],
      stub:plant.stubs[0]?.path??null,
    },
  };
});
// The trial's colours and flower size are not part of an example.
function shown(g){const {col,bark,flo,FLZ,...rest}=g;return rest}
const draws=[['1/3.1','branch'],['1/3.1','angle'],['1/3.1','length'],['1','flower'],['1/3.1/2.1','branch'],['1/3.0/1','turn']].map(([part,purpose])=>({part,purpose,first4Bytes:U(id,part,purpose)*2**32}));
writeFileSync(new URL('plant-language-examples.json',import.meta.url),JSON.stringify({language:1,id,draws,examples},null,1)+'\n');
for(const e of examples) console.log(e.title,'|',e.expected.shoots.length,'shoots',e.expected.leaves,'leaves',e.expected.tips.length,'tips',JSON.stringify(e.expected.heads.map(h=>`${h.head}:${h.path}#${h.stalk}`)));
