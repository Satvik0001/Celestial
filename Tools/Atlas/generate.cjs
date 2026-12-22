// Recreate the bundled offline atlas from the upstream data files listed in Docs/Atlas.md.
const fs = require('node:fs');
const path = require('node:path');
const input = process.argv[2];
if (!input) throw Error('Supply the directory containing the d3-celestial data files.');
const load = name => JSON.parse(fs.readFileSync(path.join(input, name+'.json'), 'utf8'));
const labels = load('constellations').features;
const shapes = load('constellations.lines').features;
const names = load('starnames');
const stars = new Map(load('stars.6').features.map(s => [String(s.geometry.coordinates), s]));
const order = 'Lyr Vel UMi CrB Peg And Ari Tau Gem Cnc Leo Vir Lib Sco Sgr Cap Aqr Psc Ori UMa Cas Cru Cyg Aql'.split(' ');
for (const {id} of labels) if (!order.includes(id)) order.push(id);
if (order.length !== 88) throw Error('Unexpected constellation count');
const charts = order.map(code => {
  // Serpens has two disjoint parts. Each input polyline stays separate.
  const lines=shapes.filter(f=>f.id===code).flatMap(f=>f.geometry.coordinates);
  const nodes=new Map();
  for(const pt of lines.flat()){
    const key=String(pt);
    if(nodes.has(key)) continue;
    const star=stars.get(key);
    const id=star?.id||0;
    const label=names[id];
    nodes.set(key,{ra:(pt[0]+360)%360, dec:pt[1], mag:star?.properties.mag??null,
      hip:id, name:label?.name || '', local:label?.c===code});
  }
  const points=[...nodes.values()];
  const byLight=(a,b)=>(a.mag??99)-(b.mag??99);
  const first=points.filter(p=>p.local && p.name).sort(byLight)[0] ??
    points.filter(p=>p.local).sort(byLight)[0] ?? points.slice().sort(byLight)[0];
  const edges=[];
  const ids=new Map();
  for(const line of lines){
    let prev;
    for(const coord of line){
      const key=String(coord);
      if(!ids.has(key)) ids.set(key,ids.size);
      const here=ids.get(key);
      if(prev!==undefined && here!==prev) edges.push(prev,here);
      prev=here;
    }
  }
  const title=({Ser:'Serpens',CrA:'Corona Australis'})[code]??labels.find(f=>f.id===code).properties.name;
  if(!first.hip || edges.length===0) throw Error('Missing stars in '+title);
  return {title,code,focus:points.indexOf(first),label:first.name||('HIP '+first.hip),
    stars:points.map(p=>({ra:+p.ra.toFixed(4),dec:p.dec,mag:p.mag??99,hip:p.hip})),edges};
});
const dir=path.resolve(__dirname,'../../Assets/Celestial/Resources');
fs.writeFileSync(path.join(dir,'Atlas.json'), JSON.stringify({charts})+'\n');
fs.copyFileSync(path.join(input,'LICENSE'),path.join(dir,'AtlasLicense.txt'));
console.log(charts.length+' charts, '+charts.flatMap(c=>c.stars).length+' plotted stars');
console.log(charts.map(c=>c.code+' '+c.label).join(', '));
