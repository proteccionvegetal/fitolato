'use strict';
const $=id=>document.getElementById(id);
const all={
  curvas:['Curvas de enfermedad','Evolución por parcela, ABCPE, ABCPE relativa y AUDPS.','parcela tratamiento dia valor'],
  incidencia:['Incidencia','Calculá el porcentaje a partir de los conteos y analizá su evolución.','parcela tratamiento dia afectadas evaluadas'],
  concordancia:['Concordancia','Sesgo, error absoluto medio y coeficiente de Lin por evaluador.','unidad evaluador referencia estimado'],
  mapa:['Mapa de observaciones','Visualizá la intensidad de enfermedad por coordenada.','parcela x y valor'],
  rendimiento:['Enfermedad y rendimiento','Regresión lineal descriptiva por parcela.','parcela enfermedad rinde']
};
const PAGE=40,MAX=10000,MAXFILE=2000000;
const R_URL='https://webr.r-wasm.org/v0.6.0/';
const palette=['#35e2e4','#8fb7ff','#84e6b0','#febd86','#c8acf4','#ffd96f','#ef9ab7'];
const names={abcpe:'ABCPE (%·día)',abcpe_rel:'ABCPE relativa (%)',audps:'AUDPS (%·día)',ccc:'CCC de Lin',mae:'Error medio abs. (p.p.)',sesgo:'Sesgo (p.p.)',r2:'R²',inicio:'Inicio (días)',fin:'Fin (días)',media:'ABCPE media',n:'N',valor:'Valor (%)'};
let mode='curvas',view='inicio',busy=false,page=0,barOnly={},active=new Set(),rSetup,demoSetup;
const sheets={},reports={};
const schema=m=>all[m][2].split(' ');
const display=n=>n===''?'—':/^-?\d+(?:\.\d+)?(?:e-?\+?\d+)?$/i.test(n) ? Number(n).toLocaleString('es-AR',{maximumFractionDigits:6}) : n;
const canonicalize=s=>s.trim().toLowerCase();
function status(s,bad=false){$('status').textContent=s;$('status').classList.toggle('error',bad);}
function element(tag,text){const n=document.createElement(tag);if(text!==undefined)n.textContent=text;return n;}
function current(){return sheets[mode]??(sheets[mode]={cols:schema(mode),rows:[],label:'Planilla nueva',revision:0});}
// RFC-style quoted CSV, including separators, line breaks, CRLF and UTF-8 BOM.
export function parseCsv(source){
 const s=source.replace(/^\uFEFF/,'');if(!s.trim())throw new Error('El CSV está vacío.');
 let inQ=false,semi=0,comma=0;
 for(let i=0;i<s.length;i++){const c=s[i];if(c==='"'){if(inQ&&s[i+1]==='"'){i++;continue;}inQ=!inQ;}else if(!inQ){if(c==='\n'||c==='\r')break;if(c===';')semi++;if(c===',')comma++;}}
 const sep=semi>0?';':(comma>0?',':';');
 let rows=[],row=[],cell='',quoted=false,after=false,opened=false;
 const field=()=>{row.push(cell);cell='';after=false;opened=false;};
 const line=()=>{field();if(row.some(v=>v!=='')||row.length>1)rows.push(row);row=[];if(rows.length>MAX+1)throw Error('Máximo: 10.000 filas.');};
 for(let i=0;i<s.length;i++){const c=s[i];
  if(quoted){if(c==='"'){if(s[i+1]==='"'){cell+='"';i++;}else{quoted=false;after=true;}}else cell+=c;continue;}
  if(c===sep){field();continue;}
  if(c==='\n'||c==='\r'){if(c==='\r'&&s[i+1]==='\n')i++;line();continue;}
  if(after)throw Error('Hay texto después de una comilla de cierre.');
  if(c==='"'){if(cell||opened)throw Error('Hay una comilla fuera de posición.');quoted=true;opened=true;}else cell+=c;
 }
 if(quoted)throw Error('Hay una comilla sin cerrar.');
 if(cell||row.length||after)line();
 if(!rows.length)throw Error('El CSV está vacío.');
 const cols=rows.shift().map(x=>x.trim());if(cols.length>100||new Set(cols.map(canonicalize)).size!==cols.length||cols.some(x=>!x||x.length>100))throw Error('Usá hasta 100 nombres de columna no vacíos y sin repetir.');
 if(rows.some(x=>x.length!==cols.length))throw Error('Una fila no tiene el mismo número de columnas.');
 return {cols,rows};
}
const quote=x=>'"'+String(x).replace(/"/g,'""')+'"';
function safeCell(s){return /^[\s\u0000-\u001f]*[=+\-@]/.test(s)&&!/^[-+]?\d+(?:[.,]\d+)?(?:[eE][-+]?\d+)?$/.test(s.trim())?"'"+s:s;}
export function toCsv(t,protect=false){return [t.cols,...t.rows].map(r=>r.map(s=>quote(protect?safeCell(String(s)):s)).join(';')).join('\r\n')+'\r\n';}
function save(name,data,mime){const href=URL.createObjectURL(new Blob([data],{type:mime}));const a=element('a');a.href=href;a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(href),2000);}
function saveCsv(name,t){save(name,'\uFEFF'+toCsv(t,true),'text/csv;charset=utf-8');}
function setView(v){view=v;document.querySelectorAll('nav [data-view]').forEach(b=>b.setAttribute('aria-current',String(b.dataset.view===v)));$('inicio').hidden=v!=='inicio';$('tablas').hidden=v!=='tablas';$('analysis').hidden=!all[v];
 $('title').textContent=all[v]?.[0]||(v==='tablas'?'Tablas':'Inicio');$('subtitle').textContent=all[v]?.[1]||(v==='tablas'?'Editá la planilla antes de mandarla a R.':'Análisis de epidemias y evaluaciones por parcela.');
 if(v==='tablas')renderEditor();if(all[v])renderReport();
}
function editFrom(v){mode=v;page=0;active=new Set();setView('tablas');}
function editSheet(data,label){sheets[mode]={...data,label,revision:(sheets[mode]?.revision||0)+1};page=0;active=new Set();renderEditor();}
function change(){const t=current();t.revision++;$('source').textContent=t.label+' · '+t.rows.length+' filas · cambios en memoria';}
function renderEditor(){
 const t=current();$('mode').value=mode;$('source').textContent=t.label+' · '+t.rows.length+' filas · datos en memoria';$('colSelect').replaceChildren(...t.cols.map((c,i)=>new Option(c,i)));
 page=Math.min(page,Math.max(0,Math.ceil(t.rows.length/PAGE)-1));
 const head=element('thead'),hr=element('tr');hr.append(element('th','Fila'),...t.cols.map(c=>element('th',c)));head.append(hr);
 const body=element('tbody');
 t.rows.slice(page*PAGE,(page+1)*PAGE).forEach((r,j)=>{
 const i=page*PAGE+j,tr=element('tr'),cell=element('td'),ck=element('input');ck.type='checkbox';ck.checked=active.has(i);ck.setAttribute('aria-label','Seleccionar fila '+(i+1));ck.onchange=()=>ck.checked?active.add(i):active.delete(i);cell.append(ck,document.createTextNode(' '+(i+1)));tr.append(cell);
 r.forEach((v,k)=>{const td=element('td'),f=element('input');f.value=v;f.setAttribute('aria-label',t.cols[k]+' fila '+(i+1));f.addEventListener('input',()=>{r[k]=f.value;change();});td.append(f);tr.append(td);});body.append(tr);
 });
 $('editor').replaceChildren(head,body);$('page').textContent=t.rows.length?'Página '+(page+1)+' / '+Math.ceil(t.rows.length/PAGE):'Sin filas';
 $('prev').disabled=page===0;$('next').disabled=(page+1)*PAGE>=t.rows.length;
}
function nav(v){status('');setView(v);}
async function loadDemo(m,run=false){
 if(busy)return;
 if(sheets[m]?.rows.length&&sheets[m].label!=='Datos ficticios'&&!window.confirm('¿Reemplazar la planilla en memoria de este módulo con datos ficticios?'))return;
 try{
  demoSetup??=fetch('./ejemplos.json',{credentials:'omit'}).then(r=>{if(!r.ok)throw Error('No se encontraron los ejemplos.');return r.json();}).catch(e=>{demoSetup=null;throw e;});
  const examples=await demoSetup;mode=m;editSheet(parseCsv(examples[m]),'Datos ficticios');if(run)await analyze();else status('Se cargó el ejemplo ficticio.');
 } catch(e){status(e.message,true);}
}
async function setupR(){
 $('engine').textContent='Cargando R…';
 const lib=await import(R_URL+'webr.mjs');
 const webR=new lib.WebR({baseUrl:R_URL,channelType:lib.ChannelType.PostMessage});
 let timer;
 try{
  await Promise.race([webR.init(),new Promise((_,reject)=>{timer=setTimeout(()=>reject(Error('La descarga de R superó el tiempo de espera.')),65000);})]);
  const res=await fetch('./motor.R',{credentials:'omit'});if(!res.ok)throw Error('No se encontró el script del análisis.');
  const code=await res.text(),version=await webR.evalRString('R.version.string');
  $('engine').textContent=version.replace('R version','R').replace(/ \(.*$/,'')+' · WebR';return {webR,code};
 }catch(e){webR.close();throw e;}finally{clearTimeout(timer);}
}
function safeOut(raw){return new TextDecoder().decode(raw);}
async function analyze(){
 if(busy)return;
 const m=mode,t=current(),rev=t.revision,src=t.label;
 try{
  if(!t.rows.length)throw Error('Cargá lecturas o el ejemplo ficticio.');
  const missing=schema(m).filter(c=>!t.cols.map(canonicalize).includes(c));if(missing.length)throw Error('Faltan columnas: '+missing.join(', '));
  const bytes=new TextEncoder().encode(toCsv(t));if(bytes.length>MAXFILE)throw Error('El CSV no debe superar 2 MB.');
  busy=true;$('analyze').disabled=true;$('quickDemo').disabled=true;$('demo').disabled=true;
  status(rSetup?'Calculando con R…':'Descargando el motor R; el primer inicio puede tardar…');
  rSetup??=setupR().catch(e=>{rSetup=null;$('engine').textContent='R no iniciado';throw Error('No se pudo iniciar R. Revisá la conexión y volvé a intentar. '+e.message);});
  const {webR,code}=await rSetup;
  status('Calculando con R…');
  const input='/tmp/fitolato-in.csv',output='/tmp/fitolato-out.csv',puntos=output+'.puntos',barras=output+'.barras';
  const clear=()=>webR.evalRVoid('unlink(c("/tmp/fitolato-in.csv","/tmp/fitolato-out.csv","/tmp/fitolato-out.csv.puntos","/tmp/fitolato-out.csv.barras"))');
  await clear();
  let result;
  try {
   await webR.FS.writeFile(input,bytes);
   // m is a fixed known module ID; CSV bytes never become R source.
   if(!Object.hasOwn(all,m))throw Error('Módulo desconocido.');
   await webR.evalRVoid('local({ commandArgs <- function(trailingOnly=FALSE) c("'+m+'","'+input+'","'+output+'");\n'+code+'\n})');
   const optional=async p=>(await webR.evalRBoolean('file.exists("'+p+'")'))?parseCsv(safeOut(await webR.FS.readFile(p))):null;
   result={table:parseCsv(safeOut(await webR.FS.readFile(output))),points:await optional(puntos),bars:await optional(barras),revision:rev,src,count:t.rows.length};
  }finally{await clear().catch(()=>{});}
  reports[m]=result;
  if(current()===t&&t.revision===rev&&mode===m){status(result.count+' lecturas procesadas con R · '+src+'.');setView(m);}
  else{status('R terminó. Los resultados de '+all[m][0]+' quedaron disponibles en su pestaña.');if(view===m)renderReport();}
 }catch(e){status('No se completó el análisis. '+e.message,true);}
 finally{busy=false;$('analyze').disabled=false;$('quickDemo').disabled=false;$('demo').disabled=false;}
}
const svgNS='http://www.w3.org/2000/svg';
function sEl(tag,attrs={},label){const n=document.createElementNS(svgNS,tag);for(const [k,v] of Object.entries(attrs))n.setAttribute(k,v);if(label!==undefined)n.textContent=label;return n;}
const xy=list=>list.filter(p=>Number.isFinite(p.x)&&Number.isFinite(p.y));
function renderPlot(r,m){
 const svg=$('plot');svg.replaceChildren(sEl('title',{},all[m][0]),sEl('rect',{width:700,height:320,fill:'#1d242f'}));
 $('legend').replaceChildren();if(!r)return;
 let sets=[],bars=[],xName='',yName='',fit=null,forceY=false;
 if(m==='curvas'||m==='incidencia'){
  forceY=true;xName='Días';yName='Intensidad (%)';const gp=new Map();
  for(const [id,g,x,y] of r.points?.rows||[]){const a=gp.get(id)||{name:id+' · '+g,points:[],connect:true};a.points.push({x:+x,y:+y,name:id});gp.set(id,a);}
  sets=[...gp.values()];sets.forEach(s=>s.points.sort((a,b)=>a.x-b.x));
  if(barOnly[m]&&r.bars){bars=r.bars.rows.map(([n,v])=>[n,+v]);sets=[];xName='Tratamiento';yName='ABCPE (%·día)';forceY=false;}
 }else if(m==='concordancia'){const idx=r.table.cols.indexOf('ccc');bars=r.table.rows.filter(row=>row[idx]!=='').map(row=>[row[0],+row[idx]]);xName='Evaluador';yName='CCC de Lin';}
 else if(m==='mapa'){sets=[{name:'Parcela · intensidad (%)',points:r.table.rows.map(([name,x,y,v])=>({name,x:+x,y:+y,v:+v}))}];xName='X';yName='Y';}
 else {sets=[{name:'Parcelas',points:(r.points?.rows||[]).map(([name,x,y])=>({name,x:+x,y:+y}))}];xName='Enfermedad (%)';yName='Rendimiento';fit=[+r.table.rows[0][1],+r.table.rows[0][2]];}
 sets=sets.map(s=>({...s,points:xy(s.points)}));bars=bars.filter(x=>Number.isFinite(x[1]));
 const allpoints=sets.flatMap(s=>s.points);
 if(!allpoints.length&&!bars.length){svg.append(sEl('text',{x:350,y:155,fill:'#b0c1d1','text-anchor':'middle'},'Sin datos suficientes para graficar.'));return;}
 const range=a=>[Math.min(...a),Math.max(...a)];
 let [minX,maxX]=bars.length?[0,bars.length]:range(allpoints.map(p=>p.x));
 let [minY,maxY]=bars.length?range([0,...bars.map(p=>p[1])]):(forceY?[0,100]:range(allpoints.map(p=>p.y)));
 if(minX===maxX){minX-=.5;maxX+=.5;}if(minY===maxY){minY-=.5;maxY+=.5;}
 const x=v=>70+(v-minX)/(maxX-minX)*602,y=v=>260-(v-minY)/(maxY-minY)*223;
 const num=v=>v.toLocaleString('es-AR',{maximumFractionDigits:2});
 for(let i=0;i<=4;i++){const v=minY+i*(maxY-minY)/4,py=y(v);svg.append(sEl('line',{x1:70,x2:672,y1:py,y2:py,stroke:'#3f4d5c'}),sEl('text',{x:62,y:py+4,fill:'#b0c1d1','text-anchor':'end','font-size':12},num(v)));}
 svg.append(sEl('text',{x:70,y:20,fill:'#e4ecf4','font-size':13},yName),sEl('text',{x:672,y:311,fill:'#e4ecf4','font-size':13,'text-anchor':'end'},xName));
 if(!bars.length) for(let i=0;i<=4;i++){const v=minX+i*(maxX-minX)/4;svg.append(sEl('text',{x:x(v),y:280,fill:'#b0c1d1','text-anchor':'middle','font-size':12},num(v)));}
 if(fit?.every(Number.isFinite)){const clip=sEl('clipPath',{id:'plot-clip'});clip.append(sEl('rect',{x:70,y:37,width:602,height:223}));svg.append(clip,sEl('line',{x1:x(minX),x2:x(maxX),y1:y(fit[1]+fit[0]*minX),y2:y(fit[1]+fit[0]*maxX),stroke:'#ffd96f','stroke-width':2,'clip-path':'url(#plot-clip)'}));}
 if(bars.length){const w=Math.min(52,420/bars.length);bars.slice(0,300).forEach(([n,v],i)=>{const x0=x(i+.5),rect=sEl('rect',{x:x0-w/2,y:Math.min(y(0),y(v)),width:w,height:Math.max(1,Math.abs(y(v)-y(0))),fill:'#35e2e4'});rect.append(sEl('title',{},n+': '+num(v)));svg.append(rect);if(bars.length<=10)svg.append(sEl('text',{x:x0,y:280,fill:'#b0c1d1','text-anchor':'middle','font-size':10},n.length>13?n.slice(0,12)+'…':n));});}
 let drawn=0;
 sets.slice(0,100).forEach((s,i)=>{const col=palette[i%palette.length],items=s.points.slice(0,Math.max(0,1500-drawn));drawn+=items.length;if(!items.length)return;
  if(s.connect&&items.length>1)svg.append(sEl('polyline',{points:items.map(p=>x(p.x)+','+y(p.y)).join(' '),stroke:col,'stroke-width':2.3,fill:'none',pathLength:1,class:'trace'}));
  for(const p of items){const dot=sEl('circle',{cx:x(p.x),cy:y(p.y),r:m==='mapa'?7:3.5,fill:p.v===undefined?col:'hsl('+(177-p.v*1.7)+' 82% 61%)',stroke:'#172129'});dot.append(sEl('title',{},p.name+' · '+num(p.x)+', '+num(p.y)+(p.v===undefined?'':' · '+num(p.v)+' %')));svg.append(dot);}
  const label=element('span',s.name);label.style.setProperty('--swatch',col);$('legend').append(label);
 });
 if(drawn<allpoints.length||bars.length>300)$('legend').append(element('span','Vista limitada por tamaño; exportá la tabla para ver todos los resultados.'));
}
function renderReport(){
 const m=view,r=reports[m],t=sheets[m];$('export').disabled=!r;$('svg').disabled=!r;$('switchChart').hidden=!r?.bars;
 $('result').replaceChildren();$('note').textContent=!r?'Cargá un ejemplo ficticio o abrí la planilla en Tablas.':r.src+' · '+r.count+' lecturas. '+(r.revision!==t?.revision?'La planilla cambió; volvé a analizar para actualizar. ':'')+
 (m==='curvas'||m==='incidencia'?r.bars?'ABCPE por trapecios, barras solo para ventanas comparables.':'No se muestran barras sin suficientes lecturas y ventanas equivalentes.':m==='rendimiento'?'Ajuste descriptivo: no implica causalidad.':'');
 if(r){
  const box=element('thead'),hr=element('tr');hr.append(...r.table.cols.map(c=>element('th',names[c]||c)));box.append(hr);
  const body=element('tbody'),frag=document.createDocumentFragment();
  r.table.rows.slice(0,300).forEach(row=>{const tr=element('tr');row.forEach((v,i)=>tr.append(element('td',/^(parcela|tratamiento|evaluador)$/.test(r.table.cols[i])?v:display(v))));frag.append(tr);});body.append(frag);
  if(r.table.rows.length>300)$('note').textContent+=' La tabla muestra las primeras 300 filas; el CSV incluye todas.';
  $('result').replaceChildren(box,body);
 }renderPlot(r,m);
}
for(const [m,v] of Object.entries(all)){const b=element('button',v[0]);b.onclick=()=>nav(m);$('cards').append(b);$('mode').add(new Option(v[0],m));}
document.querySelectorAll('[data-view]').forEach(b=>b.onclick=()=>nav(b.dataset.view));
$('start').onclick=()=>loadDemo('curvas',true);$('demo').onclick=()=>loadDemo(mode);$('quickDemo').onclick=()=>loadDemo(view,true);
$('mode').onchange=()=>editFrom($('mode').value);
$('edit').onclick=()=>editFrom(view);
$('analyze').onclick=analyze;$('prev').onclick=()=>{page--;renderEditor();};$('next').onclick=()=>{page++;renderEditor();};
$('addRow').onclick=()=>{const t=current();if(t.rows.length>=MAX)return status('Máximo: 10.000 filas.',true);t.rows.push(t.cols.map(()=>''));page=Math.floor((t.rows.length-1)/PAGE);change();renderEditor();$('editor').querySelector('tbody tr:last-child input:not([type=checkbox])')?.focus();};
$('removeRow').onclick=()=>{if(!active.size)return status('Seleccioná las filas que querés quitar.',true);const t=current();t.rows=t.rows.filter((_,i)=>!active.has(i));active.clear();change();renderEditor();};
$('addCol').onclick=()=>{const t=current(),c=$('colName').value.trim();if(!c||t.cols.length>=100||t.cols.some(x=>canonicalize(x)===canonicalize(c)))return status('Usá un nombre de columna nuevo. Máximo: 100 columnas.',true);t.cols.push(c);t.rows.forEach(r=>r.push(''));$('colName').value='';change();renderEditor();};
$('removeCol').onclick=()=>{const t=current(),i=$('colSelect').selectedIndex;if(i<0||t.cols.length<2)return status('Conservá al menos una columna.',true);t.cols.splice(i,1);t.rows.forEach(r=>r.splice(i,1));change();renderEditor();};
$('csv').onchange=async e=>{const f=e.target.files[0],m=mode;e.target.value='';if(!f||busy)return;if(current().rows.length&&!window.confirm('¿Reemplazar esta planilla en memoria?'))return;try{if(f.size>MAXFILE)throw Error('El CSV no debe superar 2 MB.');const data=parseCsv(new TextDecoder('utf-8',{fatal:true}).decode(await f.arrayBuffer()));if(m!==mode)return;editSheet(data,'CSV importado');status('Planilla importada.');}catch(x){status('No se importó el CSV. Usá UTF-8. '+x.message,true);}};
$('save').onclick=()=>saveCsv('fitolato-'+mode+'.csv',current());$('template').onclick=()=>saveCsv('plantilla-'+view+'.csv',{cols:schema(view),rows:[]});
$('export').onclick=()=>{const r=reports[view];if(r)saveCsv('fitolato-'+view+'-resultados.csv',r.table);};
$('svg').onclick=()=>{const r=reports[view];if(!r)return;const copy=$('plot').cloneNode(true);copy.querySelectorAll('.trace').forEach(e=>e.removeAttribute('class'));save('fitolato-'+view+'.svg',new XMLSerializer().serializeToString(copy),'image/svg+xml');};
$('switchChart').onclick=()=>{barOnly[view]=!barOnly[view];renderReport();};setView('inicio');

