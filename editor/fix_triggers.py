
#!/usr/bin/env python3
file_path = r"c:/Users/Chris/Desktop/Game/DescentForge_Campaign_Builder/editor/index.html"

with open(file_path, 'r', encoding='utf-8') as f:
    lines = f.readlines()

insert_after_line = None
for i, line in enumerate(lines):
    if 'bindModoTrg(el);' in line:
        insert_after_line = i + 1
        break

if insert_after_line < 0:
    print('ERROR: Could not find marker')
else:
    insert_code = '''// Advanced mode event bindings (separate handlers per trigger)
el.querySelector('#t_add').onclick=()=>{
  cambio(()=>state.triggers.push({
    id:'t'+Date.now().toString(36),
    name:T('newTrigger'),
    once:true,
    event:{id:'heroEntersArea',params:{}},
    conditions:[],
    actions:[]
  }));
  trgOpen=state.triggers.length-1;
  renderRight();
};

el.querySelector('#t_tpl').onclick=openPresetPicker;

bindModoTrg(el);

const bindAdvListeners=()=>{
  el.querySelectorAll('[data-topen]').forEach(b=>b.onclick=()=>{
    const i=+b.dataset.topen; trgOpen=(trgOpen===i?-1:i); renderRight();
  });
  el.querySelectorAll('[data-tdel]').forEach(b=>b.onclick=()=>{
    cambio(()=>lista.splice(+b.dataset.tdel,1)); trgOpen=-1; renderRight(); draw();
  });
  el.querySelectorAll('[data-tname]').forEach(inp=>inp.oninput=()=>{
    lista[+inp.dataset.tname].name=inp.value;
  });
  el.querySelectorAll('[data-tonce]').forEach(inp=>inp.onchange=()=>{
    lista[+inp.dataset.tonce].once=inp.checked; renderRight();
  });
  el.querySelectorAll('[data-tev]').forEach(b=>b.onclick=()=>openEventPicker(+b.dataset.tev));
  el.querySelectorAll('[data-tact]').forEach(b=>b.onclick=()=>openActionPicker(+b.dataset.tact));
  el.querySelectorAll('[data-tcond]').forEach(b=>b.onclick=()=>openCondPicker(+b.dataset.tcond));
  el.querySelectorAll('[data-telse]').forEach(b=>b.onclick=()=>openActionPicker(+b.dataset.telse,'else'));
  el.querySelectorAll('[data-tedel]').forEach(b=>b.onclick=()=>{
    const [i,ai]=b.dataset.tedel.split('|').map(Number);
    cambio(()=>{ lista[i].else.splice(ai,1); if(!lista[i].else.length) delete lista[i].else; }); renderRight();
  });
  el.querySelectorAll('[data-tadel]').forEach(b=>b.onclick=()=>{
    const [i,ai]=b.dataset.tadel.split('|').map(Number); cambio(()=>lista[i].actions.splice(ai,1)); renderRight();
  });
  el.querySelectorAll('[data-tcdel]').forEach(b=>b.onclick=()=>{
    const [i,ci]=b.dataset.tcdel.split('|').map(Number); cambio(()=>lista[i].conditions.splice(ci,1)); renderRight();
  });
  el.querySelectorAll('[data-taup]').forEach(b=>b.onclick=()=>{
    const [i,ai]=b.dataset.taup.split('|').map(Number);
    const A=lista[i].actions; cambio(()=>{ [A[ai-1],A[ai]]=[A[ai],A[ai-1]]; }); renderRight();
  });
};
bindAdvListeners();

'''

    new_lines = lines[:insert_after_line] + [insert_code]
    
    with open(file_path, 'w', encoding='utf-8') as f:
        f.writelines(new_lines)
    
    print(f'Inserted at line {insert_after_line + 1}')


