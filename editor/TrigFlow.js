/* TrigFlow.js
 * Trigger Flow Chart for the Triggers editor.
 * This is NOT the Campaign node editor. It uses the main editor's shared
 * state/catalog/helpers (state, TRG, evById, acById, cdById, guardado, etc.).
 * Load after the main inline editor script has initialized those globals.
 */

/* ================= disparadores: modo flujo (organigrama) =================
   Mismos `state.triggers`, vistos como nodos con flechas que revelan por qué
   se encadenan (variable compartida, trigger que lanza a otro, mismo objeto).
   Posiciones, zoom y selección son solo de la interfaz del editor (`trgFlow`);
   nunca se escriben en el .dmap. */

let trgFlow=(function(){
  try{ const v=guardado.leer('descentforge.trgFlow'); if(v){ const o=JSON.parse(v); o._win=false; o._drag={}; o.curSvg=null; o.curContent=null; return o; } }catch(e){}
  return {zoom:1,panX:0,panY:0,sel:null,pos:{},groups:{},hasCentered:false,curSvg:null,curContent:null,_win:false,_drag:{}};
})();
/* Al pulsar un disparador en la lista (sencillo o avanzado) se resalta su nodo
   en el diagrama. Si el diagrama no está abierto, queda marcado y se verá al abrirlo. */
function trgFlowHighlightTrigger(id){
  if(!id) return;
  trgFlow.sel=id; trgFlowSave();
  const ov=document.getElementById('trgflowOverlay');
  if(!ov || ov.style.display==='none') return;
  renderTriggerFlowSVG(ov);                       // deja al día el diseño (trgFlow.layout)
  const pos=trgFlow.layout && trgFlowGroupedNodePos(id, trgFlow.layout, trgFlow.laneResult);
  const stage=ov.querySelector('.trgflow-stage');
  if(pos && stage){
    const W=stage.clientWidth, H=stage.clientHeight;
    const z=Math.min(3, Math.max(trgFlow.zoom, 0.55));  // un acercamiento suave
    trgFlow.zoom=z;
    trgFlow.panX=W/2 - z*(pos.x+pos.w/2);
    trgFlow.panY=H/2 - z*(pos.y+pos.h/2);
    trgFlow.hasCentered=true;
    trgFlowSave();
  }
  renderTriggerFlowSVG(ov);                       // se vuelve a dibujar ya centrado
}
/* Vuelve a dibujar el diagrama si está abierto (cambios hechos en la lista). */
function trgFlowRefresh(){
  const ov=document.getElementById('trgflowOverlay');
  if(ov && ov.style.display!=='none') renderTriggerFlowSVG(ov);
}
function trgFlowSave(){
  const copy=Object.assign({},trgFlow);
  ['curSvg','curContent','_win','_drag','laneResult','layout','_redraw','_preview'].forEach(function(k){ delete copy[k]; });
  guardado.poner('descentforge.trgFlow',JSON.stringify(copy));
}

/* ================= Trigger flow chart: normalized read-only model (Phase 1) =================
   Builds a typed, read-only snapshot of a scenario map's triggers, objectives and the
   keys they produce or consume. Keys carry a type prefix:
     var:<name>    variable written / read
     group:<id>    reveal group revealed / spawned into
     int:<n>       interactable acted on / interacted with
     obj:#<n>      objective gone-to / completed / checked by index
     obj:current   current objective completed
     choice:<n>    showChoice offered / choiceMade on interactable n
     chain:<id>    runTrigger/enableTrigger/disableTrigger / afterTrigger
   The snapshot is rebuilt from `state` on every call and never mutates `state`.
   Later phases (lanes, assignment passes, puzzle clusters, summary bar) query this
   snapshot instead of reaching straight into `state`. */
const trgModel=(function(){
  const K_VAR='var', K_GROUP='group', K_INT='int', K_OBJ='obj', K_CHOICE='choice';

  const VAR_WRITE=new Set(['setVariable','addVariable','subVariable','initVariable','randomVariable','setCampaignVar','askYesNo']);
  const VAR_READ_EVENT=new Set(['variableEquals','variableAbove','varChanged']);
  const VAR_READ_COND=new Set(['variableEquals','variableAbove','varEquals','varChanged']);

  const GROUP_PRODUCE=new Set(['revealTiles','revealGroup']);
  const GROUP_CONSUME=new Set(['spawnGroup']);

  const INT_PRODUCE=new Set(['hideObject','showObject','outlineObject','openDoor','closeDoor','lockDoor','unlockDoor','setInteractable','spendObject','reopenObject','moveObject']);
  const INT_CONSUME_EVENT=new Set(['interacted','doorOpened','chestOpened']);

  const CHAIN_ACTION=new Set(['runTrigger','enableTrigger','disableTrigger']);
  const CHAIN_EVENT='afterTrigger';

  const OBJ_PRODUCE=new Set(['goToObjective','completeObjective']);
  const OBJ_CONSUME=new Set(['objectiveIs']);

  const CHOICE_PRODUCE=new Set(['showChoice']);
  const CHOICE_CONSUME_EVENT=new Set(['choiceMade']);

  function paramOf(params,key){ return params&&params[key]!==undefined?params[key]:null; }

  function addKey(map,key,nodeId,kind){
    if(!key) return;
    let e=map.get(key); if(!e){e={produce:[],consume:[]}; map.set(key,e); }
    if(kind==='produce'){ if(e.produce.indexOf(nodeId)<0) e.produce.push(nodeId); }
    else { if(e.consume.indexOf(nodeId)<0) e.consume.push(nodeId); }
  }

  function prefix(type,val){ return type+':'+String(val); }

  /* Scan one trigger and record every key it produces/consumes into `keys`. */
  function scanTriggerKeys(t,keys){
    const ev=t.event&&t.event.id?evById[t.event.id]:null;
    const evParams=t.event&&t.event.params||{};
    const tid=t.id;

    /* event */
    if(ev){
      if(VAR_READ_EVENT.has(ev.id)){ const v=paramOf(evParams,'var'); if(v) addKey(keys,prefix(K_VAR,v),tid,'consume'); }
      if(INT_CONSUME_EVENT.has(ev.id)){ const v=paramOf(evParams,'interactable'); if(v!==null&&v!==undefined) addKey(keys,prefix(K_INT,+v),tid,'consume'); }
      if(ev.id===CHAIN_EVENT){ const v=paramOf(evParams,'trigger'); if(v) addKey(keys,'chain:'+v,tid,'consume'); }
      if(CHOICE_CONSUME_EVENT.has(ev.id)){ const v=paramOf(evParams,'interactable'); if(v!==null&&v!==undefined) addKey(keys,prefix(K_CHOICE,+v),tid,'consume'); }
    }

    /* objectiveComplete has no objective param: it fires when the current objective
       is done. Link it to the objective of its step, read from the step variable
       (e.g. varEquals quest_step 2 -> objective #2). Without this it floats unlinked. */
    if(ev && ev.id==='objectiveComplete'){
      var stepN=null;
      (t.conditions||[]).forEach(function(c){
        var p=c.params||{};
        if(c.id==='varEquals' && stepN===null && typeof p.value==='number' && p.value>0 && /step|obj/i.test(String(p.var||''))) stepN=p.value;
      });
      if(stepN!==null) addKey(keys,prefix(K_OBJ,'#'+stepN),tid,'consume');
    }

    /* conditions */
    (t.conditions||[]).forEach(function(c){
      const p=c.params||{};
      if(VAR_READ_COND.has(c.id)){ const v=paramOf(p,'var'); if(v) addKey(keys,prefix(K_VAR,v),tid,'consume'); }
      if(OBJ_CONSUME.has(c.id)){ const n=paramOf(p,'n'); if(n!==null&&n!==undefined) addKey(keys,prefix(K_OBJ,'#'+n),tid,'consume'); }
    });

    /* actions */
    (t.actions||[]).forEach(function(a){
      const d=acById[a.id]; const p=a.params||{};
      if(d&&VAR_WRITE.has(d.id)){ const v=paramOf(p,'var'); if(v) addKey(keys,prefix(K_VAR,v),tid,'produce'); }
      if(d&&GROUP_PRODUCE.has(d.id)){ const v=paramOf(p,'group'); if(v) addKey(keys,prefix(K_GROUP,v),tid,'produce'); }
      if(d&&GROUP_CONSUME.has(d.id)){ const v=paramOf(p,'group'); if(v) addKey(keys,prefix(K_GROUP,v),tid,'consume'); }
      if(d&&INT_PRODUCE.has(d.id)){ const v=paramOf(p,'interactable'); if(v!==null&&v!==undefined) addKey(keys,prefix(K_INT,+v),tid,'produce'); }
      if(d&&CHAIN_ACTION.has(d.id)){ const v=paramOf(p,'trigger'); if(v) addKey(keys,'chain:'+v,tid,'produce'); }
      if(d&&OBJ_PRODUCE.has(d.id)){
        /* goToObjective is a jump, not a completion: it gets its own key */
        if(d.id==='goToObjective'){ const n=paramOf(p,'n'); if(n!==null&&n!==undefined) addKey(keys,'jump:#'+n,tid,'produce'); }
        else { addKey(keys,prefix(K_OBJ,'current'),tid,'produce'); }
      }
      if(d&&CHOICE_PRODUCE.has(d.id)){
        if(ev&&INT_CONSUME_EVENT.has(ev.id)){ const v=paramOf(evParams,'interactable'); if(v!==null&&v!==undefined) addKey(keys,prefix(K_CHOICE,+v),tid,'produce'); }
      }
    });
  }

  /* Build a read-only snapshot from a scenario state object. */
  function build(stateArg){
    const trigs=(stateArg&&stateArg.triggers)||[];
    const O=(stateArg&&stateArg.objectives)||{primary:[],optional:[],failConditions:[]};

    const triggers=trigs.map(function(t,i){
      return {id:t.id, idx:i, name:String(t.name||''), once:!!t.once,
              event:t.event||{id:'',params:{}}, conditions:t.conditions||[], actions:t.actions||[],
              reads:[], writes:[], type:'trigger'};
    });

    const objectives=[];
    [].concat(
      (O.primary||[]).map(function(o,i){return {list:'primary',oi:i,o:o};}),
      (O.optional||[]).map(function(o,i){return {list:'optional',oi:i,o:o};}),
      (O.failConditions||[]).map(function(o,i){return {list:'failConditions',oi:i,o:o};})
    ).forEach(function(item){
      const o=item.o;
      /* Repeated objective ids (e.g. two "collect_keys") get a suffix so each node stays separate. */
      const base=String(o.id);
      const uses=objectives.filter(function(x){ return x.id===base || x.id.indexOf(base+'#')===0; }).length;
      const uid = uses ? base+'#'+(uses+1) : base;
      objectives.push({id:uid, list:item.list, oi:item.oi,
                       name:String(o.text||o.id), text:String(o.text||''),
                       params:o.params||{}, type:'objective'});
    });

    const keys=new Map();
    triggers.forEach(function(n){ scanTriggerKeys(n, keys); });

    /* Attach flat reads/writes arrays (convenient for display layers). */
    triggers.forEach(function(n){
      const r=new Set(), w=new Set();
      keys.forEach(function(info,key){
        const type=key.split(':')[0];
        if(info.produce.indexOf(n.id)>=0) w.add({key:key,type:type});
        if(info.consume.indexOf(n.id)>=0) r.add({key:key,type:type});
      });
      n.writes=Array.from(w);
      n.reads=Array.from(r);
    });

    const byIdTrigger=new Map(); triggers.forEach(function(t){ byIdTrigger.set(t.id,t); });
    const byIdObjective=new Map(); objectives.forEach(function(o){ byIdObjective.set(o.id,o); });

    return {
      triggers: triggers,
      objectives: objectives,
      keyIndex: keys,
      tiles: (stateArg&&stateArg.board&&stateArg.board.tiles)||[],
      enemies: (stateArg&&stateArg.spawns&&stateArg.spawns.enemies)||[],
      interactables: (stateArg&&stateArg.spawns&&stateArg.spawns.interactables)||[],
      triggerById: function(id){ return byIdTrigger.get(id)||null; },
      objectiveById: function(id){ return byIdObjective.get(id)||null; },
      keysForTrigger: function(id){
        var n=byIdTrigger.get(id);
        if(!n) return {produce:[],consume:[]};
        return {produce:[].concat(n.writes.map(function(x){ return x.key; })),
                consume:[].concat(n.reads.map(function(x){ return x.key; }))};
      },
      allKeys: function(){ return Array.from(keys.keys()); },
      build: build
    };
  }

  /* Assign every trigger/objective node to a lane and return a deterministic lane order.
     Lanes: setup (mapStart), primary:N (tied to primary objective index N, 0-based),
            optional, defeat (failConditions), victory (win/loseEncounter), unassigned.
     Never mutates the snapshot. */
  function assignLanes(snapshot){
    const triggers = snapshot.triggers;
    const objectives = snapshot.objectives;
    const nodeLane = new Map();   // nodeId -> laneName
    const lanes = new Map();      // laneName -> nodeId[]

    function ensure(lane){ if(!lanes.has(lane)) lanes.set(lane, []); }

    /* objective id -> lane name; primary objectives keep their 0-based list index.
       First list wins when the same id appears in more than one list (primary >
       optional > failConditions), so an objective node is never claimed twice. */
    const objIdToLane = new Map();
    const primaryByIndex = new Map();   // primary oi -> objective node id 'obj:<id>'
    objectives.forEach(function(o){
      if(o.list === 'primary' && !objIdToLane.has(o.id)){
        objIdToLane.set(o.id, 'primary:' + o.oi);
        primaryByIndex.set(o.oi, 'obj:' + o.id);
      } else if(o.list === 'optional' && !objIdToLane.has(o.id)){
        objIdToLane.set(o.id, 'optional');
      } else if(o.list === 'failConditions' && !objIdToLane.has(o.id)){
        objIdToLane.set(o.id, 'defeat');
      }
    });

    /* Which lane a trigger claims through objective reads/writes. obj:#n is 1-based
       and maps to the primary objective at oi = n-1. */
    function triggerObjectiveLane(t){
      var i, n, oi;
      for(i = 0; i < (t.reads || []).length; i++){
        if((t.reads[i] || {}).type === 'obj'){
          n = String((t.reads[i] || {}).key || '');
          if(n.indexOf('obj:#') === 0){
            oi = +n.slice(5) - 1;
            if(primaryByIndex.has(oi)) return 'primary:' + oi;
          }
        }
      }
      for(i = 0; i < (t.writes || []).length; i++){
        if((t.writes[i] || {}).type === 'obj'){
          n = String((t.writes[i] || {}).key || '');
          if(n.indexOf('obj:#') === 0){
            oi = +n.slice(5) - 1;
            if(primaryByIndex.has(oi)) return 'primary:' + oi;
          }
        }
      }
      for(i = 0; i < (t.writes || []).length; i++){
        if((t.writes[i] || {}).type === 'obj' && (t.writes[i] || {}).key === 'obj:current'){
          if(primaryByIndex.has(0)) return 'primary:0';
          return 'unassigned';
        }
      }
      return null;
    }

    /* Phase variable (e.g. quest_step): a varEquals gate of N belongs to primary objective N-1. */
    var phase = detectPhaseVariable(snapshot).variable;
    function phaseLane(t){
      if(!phase) return null;
      for(var i = 0; i < (t.conditions || []).length; i++){
        var c = t.conditions[i] || {};
        if(c.id === 'varEquals' && c.params && c.params.var === phase){
          var oi = +c.params.value - 1;
          if(primaryByIndex.has(oi)) return 'primary:' + oi;
        }
      }
      return null;
    }

    triggers.forEach(function(t){
      var lane = null;
      var hasEnd = false;
      (t.actions || []).forEach(function(a){
        var d = acById[a && a.id];
        if(d && (d.id === 'winEncounter' || d.id === 'loseEncounter')) hasEnd = true;
      });
      if(hasEnd){ lane = 'victory'; }
      if(!lane && (t.reads || []).concat(t.writes || []).some(function(k){ return String(k.key).indexOf('var:opt_') === 0; })){ lane = 'optional'; }
      if(!lane && t.event && t.event.id === 'mapStart'){ lane = 'setup'; }
      if(!lane){ lane = phaseLane(t); }
      if(!lane){ lane = triggerObjectiveLane(t); }
      if(!lane){ lane = 'unassigned'; }

      nodeLane.set(t.id, lane);
      ensure(lane);
      lanes.get(lane).push(t.id);
    });

    objectives.forEach(function(o){
      var lane = objIdToLane.get(o.id) || 'unassigned';
      /* Place each objective node once (first list wins). */
      if(nodeLane.has('obj:' + o.id)) return;
      nodeLane.set('obj:' + o.id, lane);
      ensure(lane);
      lanes.get(lane).push('obj:' + o.id);
    });

    /* Leftover triggers inherit a lane from any node they share a key with. */
    var changed = true;
    while(changed){
      changed = false;
      snapshot.keyIndex.forEach(function(info){
        var ids = [].concat(info.produce, info.consume);
        var lane = null;
        for(var i = 0; i < ids.length; i++){
          var l = nodeLane.get(ids[i]);
          if(l && l !== 'unassigned' && l !== 'setup'){ lane = l; break; }
        }
        if(!lane) return;
        ids.forEach(function(id){
          if(nodeLane.get(id) === 'unassigned'){ nodeLane.set(id, lane); changed = true; }
        });
      });
    }

    /* Counters: a trigger that adds to a counter joins the lane of the triggers that read it. */
    (function(){
      const laneOfVar=new Map();
      snapshot.triggers.forEach(function(t){
        const l=nodeLane.get(t.id); if(!l || l==='unassigned' || l==='setup') return;
        const ev=t.event||{}, ep=ev.params||{};
        const rd=[];
        if(ev.id==='variableAbove' && ep.var!==undefined) rd.push(ep.var);
        (t.conditions||[]).forEach(function(c){ if(c.params && c.params.var!==undefined) rd.push(c.params.var); });
        rd.forEach(function(v){ if(!laneOfVar.has(v)) laneOfVar.set(v,l); });
      });
      snapshot.triggers.forEach(function(t){
        if(nodeLane.get(t.id)!=='unassigned') return;
        const w=(t.actions||[]).find(function(a){ return a.id==='addVariable' && a.params && laneOfVar.has(a.params.var); });
        if(w) nodeLane.set(t.id, laneOfVar.get(w.params.var));
      });
    })();

    /* Stray triggers: a card alone in a lane with no objective joins the lane of the
       trigger that unlocks its door, or the trigger that writes the variable it reads. */
    (function(){
      const countIn=new Map();
      snapshot.triggers.forEach(function(t){ const l=nodeLane.get(t.id); countIn.set(l,(countIn.get(l)||0)+1); });
      const hasObj=function(l){ return Array.from(nodeLane.keys()).some(function(k){ return String(k).indexOf('obj:')===0 && nodeLane.get(k)===l; }); };
      snapshot.triggers.forEach(function(t){
        const l=nodeLane.get(t.id);
        if(!l || countIn.get(l)!==1 || hasObj(l)) return;
        const ev=t.event||{}, ep=ev.params||{};
        let target;
        if(ev.id==='doorOpened' && ep.interactable!==undefined){
          const u=snapshot.triggers.find(function(x){ return x.id!==t.id && (x.actions||[]).some(function(a){ return a.id==='unlockDoor' && a.params && a.params.interactable===ep.interactable; }); });
          if(u) target=nodeLane.get(u.id);
        }
        if(!target && ev.id==='variableAbove' && ep.var!==undefined){
          const w=snapshot.triggers.find(function(x){ return x.id!==t.id && (x.actions||[]).some(function(a){ return (a.id==='addVariable'||a.id==='setVariable') && a.params && a.params.var===ep.var; }); });
          if(w) target=nodeLane.get(w.id);
        }
        if(target && target!==l && target!=='unassigned'){ nodeLane.set(t.id, target); }
      });
    })();

    /* A trigger that reveals or spawns a group joins the lane of the objective for that group. */
    snapshot.triggers.forEach(function(t){
      if(nodeLane.get(t.id)!=='unassigned') return;
      const op=(t.actions||[]).find(function(a){ return (a.id==='revealTiles'||a.id==='spawnGroup') && a.params && a.params.group!==undefined; });
      if(!op) return;
      const G=String(op.params.group);
      const ob=(snapshot.objectives||[]).find(function(o){
        const p=o.params||{};
        if(p.group!==undefined && String(p.group)===G) return true;
        return !!p.enemy && (snapshot.enemies||[]).some(function(e){ return e.enemy===p.enemy && String(e.group)===G; });
      });
      const L=ob ? nodeLane.get('obj:'+ob.id) : undefined;
      if(L) nodeLane.set(t.id, L);
    });

    /* Rebuild lane membership from nodeLane so moved nodes sit in their new lanes. */
    lanes.clear();
    nodeLane.forEach(function(lane, id){ ensure(lane); lanes.get(lane).push(id); });

    /* Revealed areas (tile groups): guessed owner objective. The revealing triggers and an
       area card move into that objective, and the area is linked from its revealing triggers. */
    const AREA_GUESS = {'Hidden':'primary:1','Choice':'primary:1','Room 3':'primary:4','Room 4':'primary:4'};
    const revealers = new Map();
    snapshot.triggers.forEach(function(t){
      (t.actions||[]).forEach(function(a){
        if((a.id==='revealTiles'||a.id==='revealGroup'||a.id==='revealRoom') && a.params && a.params.group){
          const g=String(a.params.group);
          if(!revealers.has(g)) revealers.set(g,[]);
          revealers.get(g).push(t.id);
        }
      });
    });
    revealers.forEach(function(ids, label){
      const owner=AREA_GUESS[label];
      if(!owner) return;
      if(ids.some(function(id){ const l=nodeLane.get(id); return l && l!=='unassigned'; })) return;
      ensure(owner);
      const pool=lanes.get('unassigned')||[];
      ids.forEach(function(id){
        if(nodeLane.get(id)!=='unassigned') return;
        const i=pool.indexOf(id); if(i>=0) pool.splice(i,1);
        nodeLane.set(id, owner); lanes.get(owner).push(id);
      });
      const aid='area:'+label;
      snapshot.triggers.push({id:aid, name:'Area: '+label, text:trgFlowAreaText(snapshot,label), event:{id:'area',params:{}}, actions:[], once:false, reads:[], writes:[], area:label});
      snapshot.keyIndex.forEach(function(info){
        if(info.produce.some(function(id){ return ids.indexOf(id)>=0; })) info.consume.push(aid);
      });
      nodeLane.set(aid, owner); lanes.get(owner).push(aid);
    });

    /* Unassigned triggers that act on an interactable go with the nearest reveal tile's owner. */
    (function(){
      const inter=snapshot.interactables||[], tiles=(snapshot.tiles||[]).filter(function(t){ return t.reveal; });
      snapshot.triggers.forEach(function(t){
        if(nodeLane.get(t.id)!=='unassigned') return;
        const ix=t.event && t.event.params && t.event.params.interactable;
        const it=(ix!==undefined && ix!==null) ? inter[+ix] : null;
        if(!it || !it.pos || !tiles.length) return;
        let best=null, bd=Infinity;
        tiles.forEach(function(tile){
          const d=Math.hypot(tile.pos[0]-it.pos[0], tile.pos[1]-it.pos[1])+(tile.level===it.level?0:100);
          if(d<bd){ bd=d; best=tile; }
        });
        const owner=best && AREA_GUESS[best.reveal];
        if(!owner) return;
        const pool=lanes.get('unassigned')||[];
        const i=pool.indexOf(t.id); if(i>=0) pool.splice(i,1);
        ensure(owner); nodeLane.set(t.id, owner); lanes.get(owner).push(t.id);
      });
    })();

    /* Split leftover triggers into connected groups (shared keys), one lane per group. */
    if(lanes.has('unassigned')){
      var pool = lanes.get('unassigned');
      var parent = new Map();
      pool.forEach(function(id){ parent.set(id, id); });
      var find = function(x){ while(parent.get(x) !== x){ parent.set(x, parent.get(parent.get(x))); x = parent.get(x); } return x; };
      snapshot.keyIndex.forEach(function(info){
        var m = [].concat(info.produce, info.consume).filter(function(id){ return parent.has(id); });
        for(var i = 1; i < m.length; i++){ parent.set(find(m[i]), find(m[0])); }
      });
      var groups = new Map();
      pool.forEach(function(id){ var r = find(id); if(!groups.has(r)) groups.set(r, []); groups.get(r).push(id); });
      lanes.delete('unassigned');
      var gi = 0;
      groups.forEach(function(members){
        gi++;
        var name = gi === 1 ? 'unassigned' : 'unassigned' + gi;
        lanes.set(name, members);
        members.forEach(function(id){ nodeLane.set(id, name); });
      });
    }

    /* Enemy triggers: a trigger that acts on an enemy, or on a group an objective is about,
       joins that objective's lane. A choice prompt then joins the lane of its outcomes. */
    (function(){
      const ENEMY_ACTS=new Set(['spawnEnemyAt','damageEnemy','healEnemy','removeEnemy','addWeakness','addResistance']);
      const isUn=function(id){ const l=nodeLane.get(id); return !!l && l.indexOf('unassigned')===0; };
      const moveTo=function(id,tgt){
        const old=nodeLane.get(id);
        if(lanes.has(old)) lanes.set(old, lanes.get(old).filter(function(x){ return x!==id; }));
        lanes.get(tgt).push(id); nodeLane.set(id,tgt);
      };
      const laneForEnemy=function(eid){
        const e=(snapshot.enemies||[]).find(function(x){ return x.enemy===eid; });
        const grp=e ? e.group : undefined;
        const ob=(snapshot.objectives||[]).find(function(o){
          const p=o.params||{};
          return (p.enemy!==undefined && String(p.enemy)===String(eid)) || (grp!==undefined && p.group!==undefined && String(p.group)===String(grp));
        });
        return ob ? nodeLane.get('obj:'+ob.id) : undefined;
      };
      snapshot.triggers.forEach(function(t){
        if(!isUn(t.id)) return;
        const ev=t.event||{}, ep=ev.params||{};
        let tgt;
        if(ev.id==='groupDefeated' && ep.group!==undefined){
          const ob=(snapshot.objectives||[]).find(function(o){ return (o.params||{}).group!==undefined && String(o.params.group)===String(ep.group); });
          if(ob) tgt=nodeLane.get('obj:'+ob.id);
          if(!tgt){ const m=(snapshot.enemies||[]).find(function(x){ return String(x.group)===String(ep.group); }); if(m) tgt=laneForEnemy(m.enemy); }
        }
        if(!tgt) (t.actions||[]).forEach(function(a){
          const p=a.params||{};
          if(!tgt && ENEMY_ACTS.has(a.id) && p.enemy!==undefined) tgt=laneForEnemy(p.enemy);
        });
        if(tgt && lanes.has(tgt) && tgt.indexOf('unassigned')!==0) moveTo(t.id,tgt);
      });
      snapshot.triggers.forEach(function(t){
        if(!isUn(t.id)) return;
        const prompts=(t.actions||[]).filter(function(a){ return a.id==='askYesNo' && a.params && a.params.var!==undefined; });
        if(!prompts.length) return;
        const v=prompts[0].params.var;
        const out=snapshot.triggers.find(function(x){ return (x.event||{}).id==='varChanged' && ((x.event||{}).params||{}).var===v && !isUn(x.id); });
        if(out){ const tgt=nodeLane.get(out.id); if(lanes.has(tgt)) moveTo(t.id,tgt); }
      });
    })();

    /* Stray triggers: a lone trigger in an unassigned lane joins the lane of the trigger
       that unlocks its door, or the trigger that writes the variable it reads. */
    (function(){
      Array.from(lanes.keys()).filter(function(k){ return k.indexOf('unassigned')===0; }).forEach(function(k){
        const mem=lanes.get(k);
        if(!mem || mem.length!==1) return;
        const t=snapshot.triggers.find(function(x){ return x.id===mem[0]; });
        if(!t) return;
        const ev=t.event||{}, ep=ev.params||{};
        let tgt;
        if(ev.id==='doorOpened' && ep.interactable!==undefined){
          const u=snapshot.triggers.find(function(x){ return x.id!==t.id && (x.actions||[]).some(function(a){ return a.id==='unlockDoor' && a.params && a.params.interactable===ep.interactable; }); });
          if(u) tgt=nodeLane.get(u.id);
        }
        if(!tgt && ev.id==='variableAbove' && ep.var!==undefined){
          const w=snapshot.triggers.find(function(x){ return x.id!==t.id && (x.actions||[]).some(function(a){ return (a.id==='addVariable'||a.id==='setVariable') && a.params && a.params.var===ep.var; }); });
          if(w) tgt=nodeLane.get(w.id);
        }
        if(tgt && tgt.indexOf('unassigned')!==0 && lanes.has(tgt)){
          lanes.set(k,[]); lanes.get(tgt).push(t.id); nodeLane.set(t.id,tgt);
        }
      });
      Array.from(lanes.keys()).filter(function(k){ return k.indexOf('unassigned')===0 && lanes.get(k).length===0; }).forEach(function(k){ lanes.delete(k); });
    })();

    /* Deterministic lane order: setup, primary by index, optional, defeat, victory, unassigned groups. */
    var laneOrder = [];
    if(lanes.has('setup')) laneOrder.push('setup');
    Array.from(lanes.keys()).filter(function(k){ return k.indexOf('primary:') === 0; })
      .sort(function(a, b){ return +a.split(':')[1] - +b.split(':')[1]; })
      .forEach(function(k){ laneOrder.push(k); });
    if(lanes.has('optional')) laneOrder.push('optional');
    if(lanes.has('defeat')) laneOrder.push('defeat');
    if(lanes.has('victory')) laneOrder.push('victory');
    Array.from(lanes.keys()).filter(function(k){ return k.indexOf('unassigned') === 0; }).forEach(function(k){ laneOrder.push(k); });

    /* Victory goes right after the lane of the objective it completes, so its
       completion edge is short. */
    if(lanes.has('victory') && lanes.get('victory').length){
      const tv=snapshot.triggerById(lanes.get('victory')[0]);
      const g=tv && tv.event && tv.event.params ? tv.event.params.group : undefined;
      const ob=(snapshot.objectives||[]).find(function(o){
        const p=o.params||{};
        if(p.group!==undefined && String(p.group)===String(g)) return true;
        return !!p.enemy && (snapshot.enemies||[]).some(function(e){ return e.enemy===p.enemy && String(e.group)===String(g); });
      });
      const L=ob ? nodeLane.get('obj:'+ob.id) : undefined;
      const at=L ? laneOrder.indexOf(L) : -1;
      if(at>=0){
        laneOrder=laneOrder.filter(function(x){ return x!=='victory'; }); laneOrder.splice(laneOrder.indexOf(L)+1,0,'victory');
        const moveIds=lanes.get('victory').slice();
        lanes.set('victory', []);
        moveIds.forEach(function(id){ nodeLane.set(id, L); lanes.get(L).push(id); });
      }
    }
    return { lanes: lanes, laneOrder: laneOrder, nodeLane: nodeLane };
  }

  /* Build edges from the key index: every producer→consumer pair for a shared key
     becomes a typed edge. Also adds objective↔trigger edges for objectiveIs /
     goToObjective / completeObjective relationships that cross the objective node.
     Never mutates the snapshot. Returns {edges, byNode}. */
  function buildEdges(snapshot){
    var edges = [];
    var byNode = {};   // nodeId -> {incoming:[], outgoing:[]}
    function ensureNode(id){ if(!byNode[id]) byNode[id]={incoming:[],outgoing:[]}; }

    /* map-start triggers only initialize variables; they get no arrows */
    var setupIds = new Set(snapshot.triggers.filter(function(t){ return t.event && t.event.id === 'mapStart'; }).map(function(t){ return t.id; }));
    /* the phase variable is already shown by lane membership, so it draws no arrows */
    var phaseKey = 'var:' + detectPhaseVariable(snapshot).variable;

    /* key-driven edges: producer → consumer */
    snapshot.keyIndex.forEach(function(info, key){
      if(key === phaseKey) return;
      var sep = key.indexOf(':');
      var type = sep>=0 ? key.slice(0,sep) : key;
      var label = sep>=0 ? key.slice(sep+1) : key;
      info.produce.forEach(function(from){
        if(setupIds.has(from)) return;
        /* a trigger that reads a key it also writes is a guard, not a hand-off */
        if(info.consume.indexOf(from)>=0) return;
        /* outlining a token only highlights it; it is not a hand-off */
        var ivKey = key.indexOf('int:')===0 ? +key.slice(4) : null;
        if(ivKey!==null && (snapshot.triggerById(from)||{actions:[]}).actions.some(function(a){
              var d=acById[a.id]; return d && d.id==='outlineObject' && +(a.params||{}).interactable===ivKey; })) return;
        info.consume.forEach(function(to){
          if(from===to) return;
          ensureNode(from); ensureNode(to);
          var edge={from:from, to:to, type:type, label:label, key:key};
          edges.push(edge);
          byNode[from].outgoing.push(edge);
          byNode[to].incoming.push(edge);
        });
      });
    });

    /* objective↔trigger edges through the objective node.
       condition objectiveIs(n)  → edge FROM objective node TO trigger
       action   goToObjective n  → edge FROM trigger TO objective node
       action   completeObjective → edge FROM trigger TO primary objective #0 */
    snapshot.triggers.forEach(function(t){
      (t.reads||[]).forEach(function(r){
        if(r.type!=='obj' || r.key.indexOf('obj:#')!==0) return;
        var oi=+r.key.slice(5)-1;
        var obj = snapshot.objectives.find(function(o){ return o.list==='primary' && o.oi===oi; });
        if(!obj) return;
        var from='obj:'+obj.id, to=t.id;
        ensureNode(from); ensureNode(to);
        var edge={from:from, to:to, type:'obj', label:'obj:'+(oi+1), key:r.key};
        edges.push(edge);
        byNode[from].outgoing.push(edge);
        byNode[to].incoming.push(edge);
      });
      (t.writes||[]).forEach(function(w){
        if(w.type==='jump'){
          var jn=+w.key.slice(6)-1;
          var jo=snapshot.objectives.find(function(o){ return o.list==='primary' && o.oi===jn; });
          if(!jo) return;
          var jf=t.id, jt='obj:'+jo.id;
          ensureNode(jf); ensureNode(jt);
          var je={from:jf, to:jt, type:'jump', label:'jump obj:'+(jn+1), key:w.key};
          edges.push(je); byNode[jf].outgoing.push(je); byNode[jt].incoming.push(je);
          return;
        }
        if(w.type!=='obj') return;
        var targetObj=null, label='';
        if(w.key.indexOf('obj:#')===0){
          var oi=+w.key.slice(5)-1;
          targetObj = snapshot.objectives.find(function(o){ return o.list==='primary' && o.oi===oi; });
          label='obj:'+(oi+1);
        } else if(w.key==='obj:current'){
          targetObj = snapshot.objectives.find(function(o){ return o.list==='primary' && o.oi===0; });
          label='obj:current';
        }
        if(!targetObj) return;
        var from=t.id, to='obj:'+targetObj.id;
        ensureNode(from); ensureNode(to);
        var edge={from:from, to:to, type:'obj', label:label, key:w.key};
        edges.push(edge);
        byNode[from].outgoing.push(edge);
        byNode[to].incoming.push(edge);
      });
    });

    /* objectiveComplete fires when the objective of its step is done. The step
       number (varEquals on a step variable) picks the objective in map order. */
    snapshot.triggers.forEach(function(t){
      const ev=t.event||{};
      if(ev.id!=='objectiveComplete') return;
      const sc=(t.conditions||[]).find(function(c){ return c.id==='varEquals' && c.params && typeof c.params.value==='number' && /step|obj/i.test(String(c.params.var||'')); });
      if(!sc) return;
      const o=(snapshot.objectives||[])[sc.params.value-1];
      if(o) edges.push({from:'obj:'+o.id, to:t.id, type:'obj', label:'completed'});
    });

    /* Objective links from the objective's own goal:
       defeat a group -> the triggers that fire on that group being defeated;
       defeat an enemy -> the triggers that fire on that enemy being defeated;
       gather a counter -> the triggers that write that counter. */
    snapshot.objectives.forEach(function(o){
      const p=o.params||{}, oid='obj:'+o.id, base=String(o.id).split('#')[0];
      snapshot.triggers.forEach(function(t){
        const ev=t.event||{}, ep=ev.params||{};
        if(base==='defeat_group' && p.group && ev.id==='groupDefeated' && String(ep.group)===String(p.group))
          edges.push({from:t.id, to:oid, type:'obj', label:'defeat '+p.group});
        const bossDown = (ev.id==='enemyDefeated' && String(ep.enemy)===String(p.enemy)) ||
          (ev.id==='groupDefeated' && (snapshot.enemies||[]).some(function(e){ return e.enemy===p.enemy && String(e.group)===String(ep.group); }));
        if(base==='defeat_boss' && p.enemy && bossDown)
          edges.push({from:t.id, to:oid, type:'obj', label:'defeat boss'});
        const reachesGoal = base==='collect_keys' && p.var && ev.id==='variableAbove' && ep.var===p.var && Number(ep.value)>=(Number(p.n)||1)-1;
        if(reachesGoal) edges.push({from:t.id, to:oid, type:'obj', label:'gather '+p.var});
        const goalReaderExists = base==='collect_keys' && p.var && snapshot.triggers.some(function(x){
          const xe=x.event||{}, xp=xe.params||{};
          return xe.id==='variableAbove' && xp.var===p.var && Number(xp.value)>=(Number(p.n)||1)-1; });
        if(base==='collect_keys' && p.var && !goalReaderExists && ev.id!=='mapStart' && (t.writes||[]).some(function(w){ return (w.key||w)==='var:'+p.var; }))
          edges.push({from:t.id, to:oid, type:'obj', label:'gather '+p.var});
      });
    });

    /* Counters: a card that fires "variable above N" comes after the one at the lower N.
       Producers feed only the first card in that order, and each card feeds the next. */
    (function(){
      const thr=function(id){
        const t=snapshot.triggers.find(function(x){ return x.id===id; });
        const ev=t && t.event;
        return ev && ev.id==='variableAbove' ? {v:ev.params&&ev.params.var, n:+(ev.params&&ev.params.value)} : null;
      };
      const byVar=new Map();
      edges.forEach(function(e){ if(e.type==='var') { if(!byVar.has(e.label)) byVar.set(e.label,[]); byVar.get(e.label).push(e); } });
      byVar.forEach(function(list, v){
        const consumers=Array.from(new Set(list.map(function(e){ return e.to; })));
        const ranked=consumers.map(function(id){ return {id:id, th:thr(id)}; })
          .filter(function(c){ return c.th && c.th.v===v && !isNaN(c.th.n); })
          .sort(function(a,b){ return a.th.n-b.th.n; });
        if(ranked.length<2) return;
        const first=ranked[0].id;
        const drop=new Set(ranked.slice(1).map(function(c){ return c.id; }));
        for(let i=edges.length-1;i>=0;i--){
          const e=edges[i];
          if(e.type==='var' && e.label===v && drop.has(e.to)) edges.splice(i,1);
        }
        for(let i=0;i<ranked.length-1;i++){
          edges.push({from:ranked[i].id, to:ranked[i+1].id, type:'chain', label:v+' ≥ '+ranked[i+1].th.n});
        }
        list.forEach(function(e){ if(e.type==='var' && e.label===v && e.to===first){} });
      });
    })();
    return {edges: edges, byNode: byNode};
  }

  /* Detect the map's phase variable (e.g. quest_step): the numeric variable whose
     writes advance the scenario stage and whose reads gate later triggers. Scores
     each var: key by producer/consumer count, objective-progression linkage,
     map-start initialization and value spread. Never mutates the snapshot.
     Returns {variable: <name|null>, score: <number>, reasons: <string[]>}. */
  function detectPhaseVariable(snapshot){
    var varKeys = snapshot.allKeys().filter(function(k){ return k.indexOf('var:')===0; });
    var candidates = [];
    varKeys.forEach(function(key){
      var name = key.slice(4);
      var info = snapshot.keyIndex.get(key);
      if(!info) return;
      var producers = [].concat(info.produce||[]);
      var consumers = [].concat(info.consume||[]);
      var producerCount = producers.length;
      var consumerCount = consumers.length;
      var reasons = [];
      var score = 0;

      /* Few, distinct writers = stage advances (cap so a busy flag can't dominate). */
      score += Math.min(producerCount, 3) * 2;
      if(producerCount>=2) reasons.push(producerCount+' writers');

      /* Many readers = many gates depend on it (strongest signal after progression). */
      score += Math.min(consumerCount, 3) * 4;
      if(consumerCount>=2) reasons.push(consumerCount+' readers');

      /* Initialized at mapStart: a setup trigger writes it. */
      var initAtMapStart = producers.some(function(tid){
        var t = snapshot.triggerById(tid);
        return t && t.event && t.event.id==='mapStart';
      });
      if(initAtMapStart){ score += 4; reasons.push('initialized at map start'); }

      /* Objective progression: a write to this var is followed (same trigger) by
         goToObjective, meaning the var write gates an objective change. Strongest signal. */
      var objProgression = producers.some(function(tid){
        var t = snapshot.triggerById(tid);
        if(!t) return false;
        return (t.writes||[]).some(function(w){
          return w.key===key && (t.writes||[]).some(function(w2){ return w2.type==='obj' && w2.key.indexOf('obj:#')===0; });
        });
      });
      if(objProgression){ score += 10; reasons.push('drives objective progression'); }

      /* Value spread: distinct numeric values written (1,2,3... = phase-like). */
      var values = new Set();
      producers.forEach(function(tid){
        var t = snapshot.triggerById(tid);
        if(!t) return;
        (t.actions||[]).forEach(function(a){
          var d = acById[a && a.id];
          var p = a.params||{};
          if(d && (d.id==='setVariable'||d.id==='addVariable') && p.var===name && typeof p.value==='number'){
            values.add(p.value);
          }
        });
      });
      var valueSpread = values.size;
      score += Math.min(valueSpread, 4) * 2;
      if(valueSpread>=3) reasons.push(valueSpread+' distinct values');

      candidates.push({variable: name, key: key, score: score, reasons: reasons,
                       producers: producerCount, consumers: consumerCount,
                       initAtMapStart: initAtMapStart, objProgression: objProgression,
                       valueSpread: valueSpread});
    });

    /* Score desc, then objective-progression desc, then readers desc (tie-breakers). */
    candidates.sort(function(a,b){
      if(b.score!==a.score) return b.score - a.score;
      if(Number(b.objProgression)!==Number(a.objProgression)) return Number(b.objProgression)-Number(a.objProgression);
      return b.consumers - a.consumers;
    });
    var best = candidates[0] || {variable: null, score: 0, reasons: [], producers: 0, consumers: 0, initAtMapStart: false, objProgression: false, valueSpread: 0};
    best.candidates = candidates;
    return best;
  }

  /* Pattern groups, in priority order (a trigger joins at most one):
     choice   - askYesNo/showChoice writes V; varChanged outcomes on V
     pressure - everyNRounds adds to X; triggers that read X
     counter  - addVariable writes X from other triggers; triggers that read X
     Returns [{kind,title,key,members}] with at least two members each. */
  /* Timers and start triggers (everyNRounds) that share a lane with an objective
     hang off that objective with a dashed "while active" edge. Needs the lanes,
     so it runs after assignLanes. */
  function timerEdges(snap, laneResult){
    const nodeLane=(laneResult&&laneResult.nodeLane)||new Map(), out=[];
    snap.objectives.forEach(function(o){
      const oid='obj:'+o.id, L=nodeLane.get(oid);
      if(!L) return;
      snap.triggers.forEach(function(t){
        if(!t.event || t.event.id!=='everyNRounds') return;
        if(nodeLane.get(t.id)!==L) return;
        out.push({from:oid, to:t.id, type:'obj', label:'while active'});
      });
    });
    /* The win trigger sits in its objective's branch; an arrow runs from it to the Victory box. */
    snap.triggers.forEach(function(t){
      if(!(t.actions||[]).some(function(a){ return a.id==='winEncounter'; })) return;
      if(nodeLane.get(t.id)==='victory') return;
      out.push({from:t.id, to:'lane:victory', type:'obj', label:'victory'});
    });

    /* Room openers: a trigger that reveals or spawns the group a defeat_group
       objective is about, plus other triggers on the same token (call-outs),
       feed that objective. Edge runs from the opener to the objective. */
    snap.objectives.forEach(function(o){
      const p=o.params||{}, oid='obj:'+o.id;
      if(!p.group || !nodeLane.get(oid)) return;
      const openers=snap.triggers.filter(function(t){
        return (t.actions||[]).some(function(a){ return (a.id==='revealTiles'||a.id==='spawnGroup') && a.params && String(a.params.group)===String(p.group); });
      });
      const ints=new Set();
      openers.forEach(function(t){ const ev=t.event||{}; if(ev.id==='interacted' && ev.params && ev.params.interactable!==undefined) ints.add(ev.params.interactable); });
      const linked=new Set(openers.map(function(t){ return t.id; }));
      snap.triggers.forEach(function(t){
        const ev=t.event||{};
        if(ev.id==='interacted' && ev.params && ints.has(ev.params.interactable)) linked.add(t.id);
      });
      linked.forEach(function(id){
        if(id===oid) return;
        out.push({from:id, to:oid, type:'obj', label:'opens '+p.group});
      });
    });
    return out;
  }

  /* Summary cards: triggers in one lane with the same event and actions become one card.
     The card lists each member, and each line opens that trigger in the right panel. */
  function applyMerges(snap, laneResult, edgeResult){
    const nodeLane=laneResult.nodeLane, lanes=laneResult.lanes;
    const sig=function(t){ return (t.event&&t.event.id)+'|'+JSON.stringify((t.actions||[]).map(function(a){ return [a.id,a.params]; })); };
    const groups=new Map();
    snap.triggers.forEach(function(t){
      if(!t.event || t.event.id==='mapStart') return;
      const l=nodeLane.get(t.id); if(!l || l==='setup') return;
      const k=l+'|'+sig(t); if(!groups.has(k)) groups.set(k,[]); groups.get(k).push(t);
    });
    const remap=new Map(), drop=new Set(), added=[];
    groups.forEach(function(ms){
      if(ms.length<2) return;
      const first=ms[0], id='merge:'+first.id, lane=nodeLane.get(first.id);
      const msg=(first.actions||[]).find(function(a){ return a.id==='showMessage'; });
      const title=msg ? 'Messages' : String(((first.actions||[])[0]||{}).id||'Triggers');
      added.push({lane:lane, summary:{id:id, name:(first.name||title)+' x'+ms.length, merged:true, members:ms.map(function(m){ return m.id; }),
        event:first.event, actions:first.actions, conditions:[], once:first.once}});
      ms.forEach(function(m){ remap.set(m.id,id); drop.add(m.id); });
    });
    if(!added.length) return;
    snap.triggers=snap.triggers.filter(function(t){ return !drop.has(t.id); }).concat(added.map(function(a){ return a.summary; }));
    const baseById=snap.triggerById;
    snap.triggerById=function(id){ const s=added.find(function(a){ return a.summary.id===id; }); return s ? s.summary : baseById(id); };
    added.forEach(function(a){ nodeLane.set(a.summary.id, a.lane); });
    lanes.forEach(function(ids,l){
      const out=[], seen=new Set();
      ids.forEach(function(id){ const r=remap.has(id)?remap.get(id):id; if(!seen.has(r)){ seen.add(r); out.push(r); } });
      lanes.set(l,out);
    });
    const seenE=new Set(), edges=[];
    edgeResult.edges.forEach(function(e){
      const f=remap.get(e.from)||e.from, t=remap.get(e.to)||e.to;
      if(f===t) return;
      const key=f+'|'+t+'|'+e.type+'|'+(e.label||'');
      if(seenE.has(key)) return; seenE.add(key);
      edges.push(Object.assign({}, e, {from:f, to:t}));
    });
    edgeResult.edges=edges;
  }

  function detectPatternGroups(snap){
    const trigs=snap.triggers||[];
    const claimed=new Set(), groups=[];
    const ev=t=>(t.event&&t.event.id)||'', ep=t=>(t.event&&t.event.params)||{};
    const acts=t=>t.actions||[], conds=t=>t.conditions||[];
    const reads=(t,X)=>{ const e=ev(t), p=ep(t);
      if((e==='variableAbove'||e==='variableBelow'||e==='varEquals') && p.var===X) return true;
      return conds(t).some(function(c){ return c.params && c.params.var===X; }); };
    function add(kind,title,key,ids){
      const free=[...new Set(ids)].filter(function(id){ return !claimed.has(id); });
      if(free.length<2) return;
      free.forEach(function(id){ claimed.add(id); });
      groups.push({kind:kind,title:title,key:key,members:free});
    }
    /* Collect: the token triggers that add to a gather objective's counter form one box,
       titled from the objective text, e.g. (collect 2 Mote Traces) -> Collect 'Mote Traces'. */
    (snap.objectives||[]).forEach(function(o){
      const p=o.params||{};
      if(String(o.id).split('#')[0]!=='collect_keys' || !p.var) return;
      const m=/collect\s+\d+\s+([^)]+)\)/i.exec(String(o.text||''));
      const name=m ? m[1].trim() : p.var;
      const toks=trigs.filter(function(t){
        return ev(t)==='interacted' && acts(t).some(function(a){ return a.id==='addVariable' && a.params && a.params.var===p.var; });
      }).map(function(t){ return t.id; });
      add('collect',"Collect '"+name+"'",'collect:'+p.var, toks);
    });

    /* Opens: triggers that reveal or spawn one group, and the other triggers on the same token. */
    const openGroups=new Map();
    trigs.forEach(function(t){ acts(t).forEach(function(a){
      if((a.id==='revealTiles'||a.id==='spawnGroup') && a.params && a.params.group!==undefined && ev(t)!=='everyNRounds'){
        const g=String(a.params.group); if(!openGroups.has(g)) openGroups.set(g,[]); openGroups.get(g).push(t);
      } }); });
    openGroups.forEach(function(opens,g){
      const ints=new Set(); opens.forEach(function(t){ if(ev(t)==='interacted' && ep(t).interactable!==undefined) ints.add(ep(t).interactable); });
      const callouts=trigs.filter(function(t){ return ev(t)==='interacted' && ep(t).interactable!==undefined && ints.has(ep(t).interactable); }).map(function(t){ return t.id; });
      add('opens','Opens '+g,'opens:'+g, opens.map(function(t){ return t.id; }).concat(callouts));
    });

    const prompts=new Map();
    trigs.forEach(function(t){ acts(t).forEach(function(a){
      if((a.id==='askYesNo'||a.id==='showChoice') && a.params && a.params.var!==undefined) prompts.set(a.params.var, (prompts.get(a.params.var)||[]).concat([t.id])); }); });
    prompts.forEach(function(ids,v){
      const outs=trigs.filter(function(t){ return ev(t)==='varChanged' && ep(t).var===v; }).map(function(t){ return t.id; });
      add('choice','Choice: '+v,'choice:'+v, ids.concat(outs));
    });
    const ticks=new Map();
    trigs.forEach(function(t){ if(ev(t)!=='everyNRounds') return; acts(t).forEach(function(a){
      if(a.id==='addVariable' && a.params) ticks.set(a.params.var,(ticks.get(a.params.var)||[]).concat([t.id])); }); });
    ticks.forEach(function(ids,X){
      const rd=trigs.filter(function(t){ return reads(t,X); }).map(function(t){ return t.id; });
      add('pressure','Pressure: '+X,'pressure:'+X, ids.concat(rd));
    });
    const writers=new Map();
    trigs.forEach(function(t){ acts(t).forEach(function(a){
      if(a.id==='addVariable' && a.params && ev(t)!=='everyNRounds') writers.set(a.params.var,(writers.get(a.params.var)||[]).concat([t.id])); }); });
    writers.forEach(function(ids,X){
      const rd=trigs.filter(function(t){ return reads(t,X); }).map(function(t){ return t.id; });
      if(rd.length) add('counter','Counter: '+X,'counter:'+X, ids.concat(rd));
    });
    return groups;
  }

  /* Detect puzzle clusters: groups of triggers linked by showChoice (producer)
     and choiceMade (consumer) on the same interactable. E.g. a lectern with
     several dials, each offering a choice and handled by choiceMade triggers.
     Never mutates the snapshot. Returns {clusters, triggerCluster} where
     triggerCluster maps trigger id -> cluster id. */
  function detectPuzzleClusters(snapshot){
    var clusters = [];
    var triggerCluster = new Map(); // trigger id -> cluster id
    var choiceKeys = snapshot.allKeys().filter(function(k){ return k.indexOf('choice:')===0; });

    choiceKeys.forEach(function(key){
      var info = snapshot.keyIndex.get(key);
      if(!info) return;
      var producers = [].concat(info.produce||[]);
      var consumers = [].concat(info.consume||[]);
      if(producers.length===0 || consumers.length===0) return;

      var interactable = +key.slice(7); // "choice:" is 7 chars
      var members = [].concat(producers).concat(consumers);
      members = members.filter(function(v,i,self){ return self.indexOf(v)===i; });

      /* Title from the showChoice action text, falling back to the interactable id. */
      var title = 'Puzzle: interactable ' + interactable;
      producers.some(function(tid){
        var t = snapshot.triggerById(tid);
        if(!t) return false;
        var found = (t.actions||[]).some(function(a){
          var d = acById[a && a.id];
          var p = a.params||{};
          if(d && d.id==='showChoice' && p.text){
            title = String(p.text);
            return true;
          }
          return false;
        });
        return found;
      });

      var cluster = {
        id: 'cluster:' + key,
        choiceKey: key,
        interactable: interactable,
        title: title,
        members: members,
        producers: producers,
        consumers: consumers,
        collapsible: true,
        type: 'puzzle'
      };
      clusters.push(cluster);

      members.forEach(function(tid){
        triggerCluster.set(tid, cluster.id);
      });
    });

    return {clusters: clusters, triggerCluster: triggerCluster};
  }

  return {build: build, assignLanes: assignLanes, buildEdges: buildEdges, detectPhaseVariable: detectPhaseVariable, detectPuzzleClusters: detectPuzzleClusters, detectPatternGroups: detectPatternGroups, timerEdges: timerEdges, applyMerges: applyMerges, K_VAR: K_VAR, K_GROUP: K_GROUP, K_INT: K_INT, K_OBJ: K_OBJ, K_CHOICE: K_CHOICE};
})();

/* ================= Trigger flow chart: grouped layout (finish.md) =================
   Objective-grouped lanes with frames enclosing cards, orthogonal edge routing,
   and lane-level flow arrows. Layout and drawing only; does not touch trgModel,
   the normalized model, or editor data access. */

const CFG_CARD_W = 260;
let CFG_CARD_H = 140;
const CFG_TEST_GAP = 72;   /* room under a cause card for its test's arrow and labels */
const CFG_FRAME_PAD = 24;
const CFG_GAP_CARD = 44;
const CFG_GAP_LANE = 72;
const CFG_COL_GAP = 56;
const CFG_SUB_PAD = 12;
const CFG_SUB_LABEL_H = 20;
const CFG_HEADER_H = 44;
const CFG_FRAME_RX = 12;
const CFG_CARD_RX = 8;
const CFG_BG = '#d9cdb5';

const LANE_BORDER_COLOR = {
  setup: '#7a4fb0',      // purple
  optional: '#7a4fb0',   // purple
  primary: '#1f6feb',    // blue
  defeat: '#b8483c',     // red (fail branch)
  victory: '#1f6feb',    // blue
  unassigned: '#b8483c'  // red
};

function trgFlowLaneLabel(lane){
  if(lane==='setup'){ const v=T('laneSetup'); return (v && v!=='laneSetup') ? v : 'Map Start'; }
  if(lane==='optional') return T('laneOptional','Optional');
  if(lane==='defeat') return T('laneDefeat','Defeat');
  if(lane==='victory') return 'Victory';
  if(lane.indexOf('unassigned')===0){ const n=lane.slice(10); return T('laneUnassigned','Unassigned')+(n?' '+n:''); }
  if(lane.indexOf('primary:')===0) return T('lanePrimary','Objective ')+(+lane.slice(8)+1);
  return lane;
}

/* Compute grouped lane layout: one vertical frame per lane, cards stacked inside.
   Returns {frames: Map<laneName,{x,y,w,h,headerH,cardIds[]}>,
            cardPos: Map<cardId,{x,y,w,h}>,
            laneGapX: Map<laneName,{left,right}>,
            totalW, totalH}.
   Never mutates the snapshot. */
function trgFlowWrapText(text, width, maxLines){
  var words=String(text||'').split(/\s+/).filter(Boolean), lines=[], cur='';
  words.forEach(function(w){
    if(cur && (cur+' '+w).length>width){ lines.push(cur); cur=w; }
    else { cur=(cur+' '+w).trim(); }
  });
  if(cur) lines.push(cur);
  if(lines.length>maxLines){
    lines=lines.slice(0,maxLines);
    var last=lines[maxLines-1];
    lines[maxLines-1]=(last.length>width-1?last.slice(0,width-1):last)+'…';
  }
  return lines;
}

/* Short name for an objective, as the Objectives panel shows it. */
const TRG_OBJ_TITLES={collect_keys:'Gather the keys', defeat_group:'Defeat a group', defeat_boss:'Defeat the boss', search_shelves:'Search the shelves', all_heroes_defeated:'All heroes defeated'};
function trgFlowObjTitle(o){
  const base=String(o.id||'').split('#')[0];
  if(TRG_OBJ_TITLES[base]) return TRG_OBJ_TITLES[base];
  const t=base.replace(/_/g,' ');
  return t.charAt(0).toUpperCase()+t.slice(1);
}

/* Readable text for names and requirements. */
function trgFlowHuman(s){
  return String(s||'').replace(/_L\d+_ch\d+/g,'').replace(/_/g,' ').replace(/\s+/g,' ').trim();
}
function trgFlowRequirement(o){
  const p=o.params||{}, id=String(o.id||'').split('#')[0];
  if(id==='collect_keys') return 'Gather '+(p.n||'?')+' keys';
  if(id==='defeat_group') return 'Defeat group '+(p.group||'?');
  if(id==='defeat_boss') return 'Defeat '+trgFlowHuman(String(p.enemy||'').replace(/^ENEMY_/,'').toLowerCase());
  if(id==='search_shelves') return 'Search '+(p.n||'?')+' shelves';
  if(id==='all_heroes_defeated') return 'Fail if all heroes fall';
  return '';
}

function trgFlowStoryLayout(el){
  if(el.open){
    el.style.width=''; el.style.maxWidth='440px'; el.style.maxHeight='45%'; el.style.padding='6px 10px';
    el.style.background='#f5efe4'; el.style.border='1px solid #c9b99a'; el.style.boxShadow='0 2px 8px rgba(0,0,0,.15)';
  } else {
    el.style.width='max-content'; el.style.maxWidth='none'; el.style.maxHeight='none'; el.style.padding='3px 8px';
    el.style.background='#f5efe4'; el.style.border='1px solid #c9b99a'; el.style.boxShadow='none';
  }
}

/* Quest story: each objective in order, with its requirement and the messages players see. */
function trgFlowRenderStory(stage, snap, laneResult){
  let btn=stage.querySelector('.trgflow-storybtn'), el=stage.querySelector('.trgflow-story');
  if(!btn){
    btn=document.createElement('div'); btn.className='trgflow-storybtn';
    btn.style.cssText='position:absolute;left:8px;top:76px;z-index:51;padding:4px 10px;border-radius:6px;background:#f5efe4;border:1px solid #c9b99a;font:bold 12px sans-serif;color:#2a241c;cursor:pointer;user-select:none;width:max-content;';
    stage.appendChild(btn);
  }
  btn.onclick=function(){ trgFlow.storyOpen=!trgFlow.storyOpen; trgFlowSave(); trgFlowRenderStory(stage, snap, laneResult); };
  if(!el){
    el=document.createElement('div'); el.className='trgflow-story';
    el.style.cssText='position:absolute;left:8px;top:104px;z-index:50;max-width:440px;max-height:45%;overflow:auto;background:#f5efe4;border:1px solid #c9b99a;border-radius:6px;padding:6px 10px;font:12px sans-serif;color:#2a241c;box-shadow:0 2px 8px rgba(0,0,0,.15);';
    stage.appendChild(el);
  }
  el.style.display=trgFlow.storyOpen?'block':'none';
  btn.textContent=(trgFlow.storyOpen?'▾ ':'▸ ')+'Quest story';
  const esc=function(x){ return String(x).replace(/[&<>]/g,function(c){ return {'&':'&amp;','<':'&lt;','>':'&gt;'}[c]; }); };
  const trigById=new Map(snap.triggers.map(function(t){ return [t.id,t]; }));
  const objById=new Map(snap.objectives.map(function(o){ return ['obj:'+o.id,o]; }));
  const names={setup:'Setup',optional:'Optional objective',defeat:'If the heroes fall',victory:'Ending'};
  const parts=[];
  laneResult.laneOrder.forEach(function(lane){
    if(lane.indexOf('unassigned')===0) return;
    const members=laneResult.lanes.get(lane)||[];
    const objMember=members.find(function(id){ return objById.has(id); });
    const msgs=[], details=[];
    members.forEach(function(id){
      const t=trigById.get(id); if(!t) return;
      (t.actions||[]).forEach(function(a){
        if(a.id==='showMessage' && a.params && a.params.text) msgs.push(String(a.params.text));
        if((a.id==='revealTiles'||a.id==='revealGroup'||a.id==='revealRoom') && a.params && a.params.group){
          const g=String(a.params.group), tl=trgFlowTileList(snap,g);
          details.push('Reveals '+g+': '+(tl.join(', ')||'no tiles'));
        }
        if(a.id==='spawnGroup' && a.params && a.params.group){
          const g=String(a.params.group), fe=trgFlowGroupEnemies(snap,g);
          details.push('Spawns group '+g+': '+(fe.join(', ')||'no enemies'));
        }
      });
    });
    if(!objMember && !msgs.length && !details.length) return;
    let head=names[lane]||'';
    if(lane.indexOf('primary:')===0) head='Objective '+(+lane.split(':')[1]+1);
    const o=objMember?objById.get(objMember):null;
    let html='<div style="margin:6px 0 8px;"><b>'+esc(head)+'</b>';
    if(o) html+='<div style="font-weight:700;margin-top:2px;">'+esc(o.text||trgFlowObjTitle(o))+'</div>'+(trgFlowRequirement(o)?'<div style="color:#8a6d1f;">▸ '+esc(trgFlowRequirement(o))+'</div>':'');
    msgs.slice(0,3).forEach(function(m){ html+='<div style="color:#5a4a3a;margin-top:2px;">'+esc(m)+'</div>'; });
    details.forEach(function(d){ html+='<div style="color:#2a7f6f;margin-top:2px;">'+esc(d)+'</div>'; });
    parts.push(html+'</div>');
  });
  el.innerHTML=parts.join('');
}

/* Reveal tiles and enemy groups, described in full. */
function trgFlowTileList(snap, group){
  return (snap.tiles||[]).filter(function(t){ return t.reveal===group; })
    .map(function(t){ return String(t.tile).toUpperCase()+(t.level?' (lvl '+t.level+')':''); });
}
function trgFlowGroupEnemies(snap, group){
  return (snap.enemies||[]).filter(function(e){ return e.group===group; })
    .map(function(e){ return trgFlowHuman(String(e.enemy).replace(/^ENEMY_/,'').toLowerCase())+(e.tier?' (tier '+e.tier+')':''); });
}
function trgFlowAreaText(snap, label){
  const tiles=trgFlowTileList(snap,label), foes=trgFlowGroupEnemies(snap,label);
  return 'Tiles: '+(tiles.join(', ')||'none')+'. Enemies: '+(foes.length?foes.join(', '):'none')+'.';
}

function trgFlowGroupedLayout(snapshot, laneResult, opt){
  trgFlowSizeCards(snapshot);
  opt=opt||{};
  const startX=opt.startX||0, startY=opt.startY||0;
  const edges=opt.edges||[];
  const saved=(trgFlow&&trgFlow.pos)||{};
  const lanes=laneResult.lanes;
  const isUn=function(l){ return l.indexOf('unassigned')===0; };
  const isFail=function(l){ return l==='defeat'; };
  const mainOrder=laneResult.laneOrder.filter(function(l){ return l!=='optional' && !isUn(l) && !isFail(l); });
  const failOrder=laneResult.laneOrder.filter(isFail);
  const unOrder=laneResult.laneOrder.filter(isUn);
  const optOrder=laneResult.laneOrder.filter(function(l){ return l==='optional'; });
  const frames=new Map(), cardPos=new Map(), laneGapX=new Map();
  const subs=new Map(), subOf=new Map(), groupBoxes=new Map(), groupOf=new Map(), groupIds=new Map();
  const patGroups=trgModel.detectPatternGroups(snapshot);

  function layoutLane(lane, frameX, frameY){
    const all=[].concat(lanes.get(lane)||[]);
    const cardIds=all.slice();
    const objIds=all.filter(function(id){ return id.indexOf('obj:')===0; });
    const inLane=new Set(cardIds);
    // Depth on a DAG: drop back-edges (cycles) found by DFS, then longest path in topological order.
    const out=new Map(); cardIds.forEach(function(id){ out.set(id,[]); });
    /* Depth: whatever a trigger leads to comes after the objective it completes,
       so the objective is the hub of its branch (trigger -> objective -> consumers). */
    const doneBy=new Map();
    edges.forEach(function(e){ if(e.type==='obj' && e.from.indexOf('obj:')!==0 && e.to.indexOf('obj:')===0 && inLane.has(e.to)) doneBy.set(e.from, e.to); });
    const depEdges=edges.filter(function(e){ return !/^while active/.test(e.label||''); });
    /* Readers of one counter run in threshold order (progress 1/2 before loot collected). */
    const readersByVar=new Map();
    snapshot.triggers.forEach(function(t){
      const ev=t.event||{}, ep=ev.params||{};
      if(ev.id==='variableAbove' && ep.var!==undefined && inLane.has(t.id)){
        if(!readersByVar.has(ep.var)) readersByVar.set(ep.var,[]);
        readersByVar.get(ep.var).push({id:t.id, v:Number(ep.value)||0});
      }
    });
    readersByVar.forEach(function(rs){
      rs.sort(function(a,b){ return a.v-b.v; });
      for(let i=0;i<rs.length-1;i++){
        if(rs[i].v<rs[i+1].v) depEdges.push({from:rs[i].id, to:rs[i+1].id, type:'var'});
      }
    });
    edges.forEach(function(e){ if(e.type!=='obj' && e.type!=='jump' && doneBy.has(e.from) && e.to.indexOf('obj:')!==0) depEdges.push({from:doneBy.get(e.from), to:e.to, type:e.type}); });
    depEdges.forEach(function(e){ if(inLane.has(e.from) && inLane.has(e.to) && e.from!==e.to) out.get(e.from).push(e.to); });
    const seen=new Map(), topo=[];
    const visit=function(u){
      seen.set(u,1);
      out.get(u).forEach(function(v){ if(!seen.has(v)) visit(v); });
      seen.set(u,2); topo.push(u);
    };
    cardIds.forEach(function(id){ if(!seen.has(id)) visit(id); });
    topo.reverse();
    const pos=new Map(); topo.forEach(function(id,i){ pos.set(id,i); });
    const depth=new Map(); cardIds.forEach(function(id){ depth.set(id,0); });
    const propagate=function(){
      topo.forEach(function(u){
        out.get(u).forEach(function(v){
          if(pos.get(v)>pos.get(u)) depth.set(v, Math.max(depth.get(v), depth.get(u)+1));
        });
      });
    };
    propagate();
    /* An objective sits one column after the trigger that completes it, so the
       chain reads left to right: completing trigger -> objective -> what follows. */
    objIds.forEach(function(o){
      const preds=edges.filter(function(e){ return e.to===o && e.type==='obj' && e.from.indexOf('obj:')!==0 && inLane.has(e.from); });
      if(preds.length) depth.set(o, Math.max.apply(null, preds.map(function(e){ return depth.get(e.from)+1; })));
    });
    propagate();
    const cols=new Map();
    cardIds.forEach(function(id){ const d=depth.get(id); if(!cols.has(d)) cols.set(d,[]); cols.get(d).push(id); });

    const objRec=objIds[0] ? snapshot.objectives.find(function(o){ return 'obj:'+o.id===objIds[0]; }) : null;
    const req=objRec ? trgFlowRequirement(objRec) : '';
    const titleLines=[objRec ? trgFlowObjTitle(objRec) : trgFlowLaneLabel(lane)].concat(req ? ['▸ '+req] : []);
    const narrLines=objRec && objRec.text ? trgFlowWrapText(objRec.text, 58, 2) : [];
    const headerLines=titleLines.concat(narrLines);
    const headerBold=titleLines.length;
    const headerH=Math.max(CFG_HEADER_H, 18+headerLines.length*15+16);
    const colStride=CFG_CARD_W+2*CFG_SUB_PAD+CFG_COL_GAP;
    const baseX=frameX+CFG_FRAME_PAD, baseY=frameY+CFG_FRAME_PAD+headerH;

    // Branches: cards joined by an arrow inside the lane form one branch, shown as its own labelled box.
    const innerEdges=edges.filter(function(e){ return inLane.has(e.from) && inLane.has(e.to) && e.from!==e.to; });
    const parent=new Map(); cardIds.forEach(function(id){ parent.set(id,id); });
    const root=function(x){ while(parent.get(x)!==x){ parent.set(x,parent.get(parent.get(x))); x=parent.get(x); } return x; };
    innerEdges.forEach(function(e){ parent.set(root(e.from), root(e.to)); });
    /* A pattern group, and the round timers of a lane, belong to one branch so they share a row. */
    /* Groups that share a counter (the collect box and its counter) form one branch. */
    const byVarGroups=new Map();
    patGroups.forEach(function(g){
      const v=String(g.key).split(':').slice(1).join(':');
      if(!byVarGroups.has(v)) byVarGroups.set(v,[]);
      byVarGroups.get(v).push(g);
    });
    byVarGroups.forEach(function(gs){
      const ms=[];
      gs.forEach(function(g){ g.members.forEach(function(id){ if(inLane.has(id)) ms.push(id); }); });
      for(let i=1;i<ms.length;i++) parent.set(root(ms[0]), root(ms[i]));
    });
    if(objIds.length) cardIds.forEach(function(id){
      const t=snapshot.triggerById(id);
      if(t && t.event && t.event.id==='everyNRounds') parent.set(root(id), root(objIds[0]));
    });
    const groups=new Map();
    cardIds.forEach(function(id){ const r=root(id); if(!groups.has(r)) groups.set(r,[]); groups.get(r).push(id); });
    const minDepth=function(list){ return Math.min.apply(null, list.map(function(id){ return depth.get(id); })); };
    const branchList=Array.from(groups.values()).sort(function(x,y){
      return minDepth(x)-minDepth(y) || cardIds.indexOf(x[0])-cardIds.indexOf(y[0]);
    });

    let top=baseY;
    branchList.forEach(function(list, bi){
      const boxed=list.length>=2;
      const byDepth=new Map();
      list.forEach(function(id){ const d=depth.get(id); if(!byDepth.has(d)) byDepth.set(d,[]); byDepth.get(d).push(id); });
      const innerTop=top+CFG_SUB_LABEL_H+CFG_SUB_PAD;
      let rows=0;
      byDepth.forEach(function(ids, d){
        ids.forEach(function(id, ri){
          const pv=trgFlow._preview;
          const pvIn=pv && (pv.type==='lane' ? pv.key===lane : pv.key===lane+'#'+bi);
          const npv=trgFlow._nodePreview;
          const sv=(npv&&npv.id===id)?{x:npv.x,y:npv.y}:(pvIn?null:saved[id]);
          const x=sv?sv.x:baseX+d*colStride+CFG_SUB_PAD;
          const y=sv?sv.y:innerTop+ri*(CFG_CARD_H+CFG_GAP_CARD);
          cardPos.set(id,{x:x,y:y,w:CFG_CARD_W,h:CFG_CARD_H});
        });
        rows=Math.max(rows, ids.length);
      });
      /* A completing trigger takes its objective's row, so the chain reads straight across. */
      list.forEach(function(oid){
        if(oid.indexOf('obj:')!==0) return;
        const op=cardPos.get(oid);
        const cEdge=edges.filter(function(e){ return e.to===oid && e.type==='obj' && e.from.indexOf('obj:')!==0 && list.indexOf(e.from)>=0 && !saved[e.from]; })[0];
        if(!op || !cEdge) return;
        const cid=cEdge.from, d=depth.get(cid);
        const rowOf=function(y){ return Math.round((y-innerTop)/(CFG_CARD_H+CFG_GAP_CARD)); };
        /* a moved objective keeps its default row here, so its column doesn't shift */
        const defCol=list.filter(function(id){ return depth.get(id)===depth.get(oid); });
        const npvO=trgFlow._nodePreview;
        const movedO=!!saved[oid] || !!(npvO && npvO.id===oid);
        const r=movedO ? defCol.indexOf(oid) : rowOf(op.y);
        const others=list.filter(function(id){ return id!==oid && id!==cid && depth.get(id)===d && !saved[id] && cardPos.has(id); })
          .sort(function(a,b){ return cardPos.get(a).y-cardPos.get(b).y; });
        const setRow=function(id,row){ const p=cardPos.get(id); cardPos.set(id,{x:p.x,y:innerTop+row*(CFG_CARD_H+CFG_GAP_CARD),w:CFG_CARD_W,h:CFG_CARD_H}); };
        let slot=0;
        others.forEach(function(id){ if(slot===r) slot++; setRow(id,slot); slot++; });
        setRow(cid,r);
      });

      /* A test (showChallenge) hangs directly below the card that caused it. */
      list.forEach(function(id){
        const trg=snapshot.triggerById(id);
        if(!trg || !(trg.actions||[]).some(function(a){ return a.id==='showChallenge'; })) return;
        const incs=edges.filter(function(e){ return e.to===id && e.from!==id && list.indexOf(e.from)>=0 && cardPos.has(e.from); });
        const inc=incs.find(function(e){ return e.from.indexOf('obj:')===0; }) || incs[0];
        if(!inc || saved[id]) return;   /* a dragged test keeps where it was put */
        const pp=cardPos.get(inc.from), ty=pp.y+CFG_CARD_H+CFG_TEST_GAP;
        cardPos.set(id,{x:pp.x, y:ty, w:CFG_CARD_W, h:CFG_CARD_H});
        rows=Math.max(rows, Math.ceil((ty+CFG_CARD_H-innerTop)/(CFG_CARD_H+CFG_GAP_CARD)));
      });
      /* Secondary triggers (round timers and pressure clocks) sit in one row under the
         main chain, in depth order, so they read as a side track like tests do. */
      const secSet=new Set();
      list.forEach(function(id){ const t=snapshot.triggerById(id); if(t && t.event && t.event.id==='everyNRounds') secSet.add(id); });
      patGroups.forEach(function(g){ if(g.kind==='pressure' && g.members.every(function(id){ return list.indexOf(id)>=0; })) g.members.forEach(function(id){ secSet.add(id); }); });
      const secIds=list.filter(function(id){ return secSet.has(id) && !saved[id]; });
      if(secIds.length){
        let mainBottom=innerTop;
        list.forEach(function(id){ if(secSet.has(id)) return; const p=cardPos.get(id); if(p) mainBottom=Math.max(mainBottom,p.y+CFG_CARD_H); });
        const sy=mainBottom+CFG_TEST_GAP;
        secIds.sort(function(a,b){ return depth.get(a)-depth.get(b) || cardIds.indexOf(a)-cardIds.indexOf(b); });
        secIds.forEach(function(id,k){ cardPos.set(id,{x:baseX+k*colStride+CFG_SUB_PAD, y:sy, w:CFG_CARD_W, h:CFG_CARD_H}); });
        rows=Math.max(rows, Math.ceil((sy+CFG_CARD_H-innerTop)/(CFG_CARD_H+CFG_GAP_CARD)));
      }

      if(boxed){
        const ps=list.map(function(id){ return cardPos.get(id); });
        const minX=Math.min.apply(null, ps.map(function(p){ return p.x; }));
        const minY=Math.min.apply(null, ps.map(function(p){ return p.y; }));
        const maxX=Math.max.apply(null, ps.map(function(p){ return p.x; }));
        const maxY=Math.max.apply(null, ps.map(function(p){ return p.y; }));
        const first=list.slice().sort(function(x,y){ return depth.get(x)-depth.get(y); })[0];
        const trig=first.indexOf('obj:')===0 ? null : snapshot.triggers.find(function(t){ return t.id===first; });
        const objInBranch=list.find(function(id){ return id.indexOf('obj:')===0; });
        const objRecB=objInBranch ? snapshot.objectives.find(function(o){ return 'obj:'+o.id===objInBranch; }) : null;
        const nm=objRecB ? trgFlowObjTitle(objRecB) : (first.indexOf('obj:')===0 ? 'Objective' : trgFlowHuman(trig?trig.name:first));
        const key=lane+'#'+bi;
        const sx=minX-CFG_SUB_PAD, sy=minY-CFG_SUB_LABEL_H-CFG_SUB_PAD;
        subs.set(key, {x:sx, y:sy, w:(maxX+CFG_CARD_W+CFG_SUB_PAD)-sx, h:(maxY+CFG_CARD_H+CFG_SUB_PAD)-sy, label:'Branch · '+nm});
        list.forEach(function(id){ subOf.set(id,key); });
      }
      top = innerTop + rows*CFG_CARD_H + Math.max(0,rows-1)*CFG_GAP_CARD + CFG_SUB_PAD + CFG_SUB_PAD;
    });

    // Group boxes: cards in one branch and one column that send to the same targets are boxed together.
    const outTo=new Map(); cardIds.forEach(function(id){ outTo.set(id,new Set()); });
    innerEdges.forEach(function(e){ outTo.get(e.from).add(e.to); });
    branchList.forEach(function(list, bi){
      const bySig=new Map();
      const pgs=patGroups.filter(function(g){ return g.members.every(function(id){ return list.indexOf(id)>=0; }); });
      const patIds=new Set(); pgs.forEach(function(g){ g.members.forEach(function(id){ patIds.add(id); }); });
      list.forEach(function(id){
        const sig=Array.from(outTo.get(id)).sort().join('|');
        if(!sig || patIds.has(id)) return;
        const k=depth.get(id)+'#'+sig;
        if(!bySig.has(k)) bySig.set(k,[]);
        bySig.get(k).push(id);
      });
      let gi=0;
      pgs.forEach(function(g, pi){
        const ps=g.members.map(function(id){ return cardPos.get(id); }).filter(Boolean);
        if(ps.length<2) return;
        const minX=Math.min.apply(null, ps.map(function(p){ return p.x; })), minY=Math.min.apply(null, ps.map(function(p){ return p.y; }));
        const maxX=Math.max.apply(null, ps.map(function(p){ return p.x; })), maxY=Math.max.apply(null, ps.map(function(p){ return p.y; }));
        const gkey=lane+'!'+bi+'.p'+pi;
        g.members.forEach(function(id){ groupOf.set(id,gkey); }); groupIds.set(gkey, g.members.slice());
        groupBoxes.set(gkey, {key:gkey, kind:g.kind, label:g.title, x:minX-CFG_SUB_PAD, y:minY-CFG_SUB_PAD, w:(maxX+CFG_CARD_W+CFG_SUB_PAD)-(minX-CFG_SUB_PAD), h:(maxY+CFG_CARD_H+CFG_SUB_PAD)-(minY-CFG_SUB_PAD)});
      });
      bySig.forEach(function(ids){
        if(ids.length<2) return;
        const ps=ids.map(function(id){ return cardPos.get(id); });
        const minX=Math.min.apply(null, ps.map(function(p){ return p.x; }));
        const minY=Math.min.apply(null, ps.map(function(p){ return p.y; }));
        const maxX=Math.max.apply(null, ps.map(function(p){ return p.x; }));
        const maxY=Math.max.apply(null, ps.map(function(p){ return p.y; }));
        const gkey=lane+'!'+bi+'.'+(gi++); ids.forEach(function(id){ groupOf.set(id,gkey); }); groupIds.set(gkey, ids.slice());
      groupBoxes.set(gkey, {key:gkey, x:minX-CFG_SUB_PAD, y:minY-CFG_SUB_PAD, w:(maxX+CFG_CARD_W+CFG_SUB_PAD)-(minX-CFG_SUB_PAD), h:(maxY+CFG_CARD_H+CFG_SUB_PAD)-(minY-CFG_SUB_PAD)});
      });
    });

    // Raw extents (no moves): neighbouring lanes are placed from these.
    let rfx=frameX, rfr=frameX+CFG_CARD_W+2*CFG_FRAME_PAD, rfb=frameY+headerH+2*CFG_FRAME_PAD;
    cardIds.forEach(function(id){
      const p=cardPos.get(id);
      rfx=Math.min(rfx, p.x-CFG_SUB_PAD-CFG_FRAME_PAD);
      rfr=Math.max(rfr, p.x+CFG_CARD_W+CFG_SUB_PAD+CFG_FRAME_PAD);
      rfb=Math.max(rfb, p.y+CFG_CARD_H+CFG_SUB_PAD+CFG_FRAME_PAD);
    });

    // Moved groups: the lane offset moves everything in the lane, sub-group offsets move their stage.
    const lo=trgFlowOffset('lane',lane);
    cardIds.forEach(function(id){
      const p=cardPos.get(id), k=subOf.get(id), so=(k&&trgFlowOffset('sub',k))||{dx:0,dy:0};
      const gk=groupOf.get(id), go=(gk&&trgFlowOffset('gbox',gk))||{dx:0,dy:0};
      p.x+=lo.dx+so.dx+go.dx; p.y+=lo.dy+so.dy+go.dy;
    });
    /* Boxes refit to the cards they hold, so a moved card or group leaves its box correct. */
    const extent=function(ids){
      const ps=ids.map(function(id){ return cardPos.get(id); }).filter(Boolean);
      if(!ps.length) return null;
      const minX=Math.min.apply(null, ps.map(function(p){ return p.x; })), minY=Math.min.apply(null, ps.map(function(p){ return p.y; }));
      const maxX=Math.max.apply(null, ps.map(function(p){ return p.x; })), maxY=Math.max.apply(null, ps.map(function(p){ return p.y; }));
      return {minX:minX, minY:minY, maxX:maxX, maxY:maxY};
    };
    subs.forEach(function(sb, key){
      if(key.indexOf(lane+'#')!==0) return;
      const ext=extent(cardIds.filter(function(id){ return subOf.get(id)===key; }));
      if(!ext) return;
      sb.x=ext.minX-CFG_SUB_PAD; sb.y=ext.minY-CFG_SUB_LABEL_H-CFG_SUB_PAD;
      sb.w=(ext.maxX+CFG_CARD_W+CFG_SUB_PAD)-sb.x; sb.h=(ext.maxY+CFG_CARD_H+CFG_SUB_PAD)-sb.y;
    });
    groupBoxes.forEach(function(gb, gk){
      if(gk.indexOf(lane+'!')!==0) return;
      const ext=extent(groupIds.get(gk)||[]);
      if(!ext) return;
      gb.x=ext.minX-CFG_SUB_PAD; gb.y=ext.minY-CFG_SUB_LABEL_H-CFG_SUB_PAD;
      gb.w=(ext.maxX+CFG_CARD_W+CFG_SUB_PAD)-gb.x; gb.h=(ext.maxY+CFG_CARD_H+CFG_SUB_PAD)-gb.y;
    });

    // Final lane frame encloses the moved cards and sub-groups.
    let fx=frameX+lo.dx, fr=frameX+lo.dx+CFG_CARD_W+2*CFG_FRAME_PAD, fb=frameY+lo.dy+headerH+2*CFG_FRAME_PAD, fy=frameY+lo.dy;
    cardIds.forEach(function(id){
      const p=cardPos.get(id);
      fy=Math.min(fy, p.y-CFG_SUB_LABEL_H-CFG_SUB_PAD-headerH-CFG_FRAME_PAD);
      fx=Math.min(fx, p.x-CFG_SUB_PAD-CFG_FRAME_PAD);
      fr=Math.max(fr, p.x+CFG_CARD_W+CFG_SUB_PAD+CFG_FRAME_PAD);
      fb=Math.max(fb, p.y+CFG_CARD_H+CFG_SUB_PAD+CFG_FRAME_PAD);
    });
    frames.set(lane,{x:fx,y:fy,w:fr-fx,h:fb-fy,headerH:headerH,headerLines:headerLines,headerBold:headerBold,cardIds:cardIds,objIds:objIds});
    laneGapX.set(lane,{left:fx, right:fr+CFG_GAP_LANE/2});
    return {right:rfr, bottom:frameY+rfb-frameY};
  }

  function placeRow(order, rowY){
    let cx=startX, bottom=rowY, right=startX;
    order.forEach(function(lane){
      const r=layoutLane(lane, cx, rowY);
      cx=r.right+CFG_GAP_LANE;
      right=Math.max(right,r.right);
      bottom=Math.max(bottom,r.bottom);
    });
    return {rightX:right, bottomY:bottom};
  }

  // Rows: main flow, fail branch, unassigned groups, optional objectives.
  let y=startY, rightX=startX, bottomY=startY;
  [mainOrder, failOrder, unOrder, optOrder].forEach(function(order){
    if(!order.length) return;
    const row=placeRow(order, bottomY===startY ? startY : bottomY+CFG_GAP_LANE);
    rightX=Math.max(rightX,row.rightX);
    bottomY=row.bottomY;
  });
  return {frames:frames, cardPos:cardPos, laneGapX:laneGapX, subs:subs, subOf:subOf, groupBoxes:groupBoxes, groupOf:groupOf, groupIds:groupIds,
          totalW:rightX-startX+CFG_GAP_LANE, totalH:bottomY-startY};
}

/* Get the position/rect for a node ID (trigger card or objective frame). */
function trgFlowGroupedNodePos(nodeId, layout, laneResult){
  const cardPos=layout.cardPos;
  const frames=layout.frames;
  if(cardPos.has(nodeId)) return cardPos.get(nodeId);
  // Objective node: find which lane frame it belongs to
  for(var [lane,fr] of frames){
    if(fr.objIds.indexOf(nodeId)>=0){
      return {x:fr.x,y:fr.y,w:fr.w,h:fr.h};
    }
  }
  return null;
}

/* Render a grouped trigger flow SVG: lane frames enclosing cards, orthogonal
   edges routed through lane gaps, and lane-level flow arrows between adjacent
   frames. `snapshot` is a trgModel.build() result; `laneResult` from
   trgModel.assignLanes(); `edges` from trgModel.buildEdges();
   `clusters` from trgModel.detectPuzzleClusters(). Never mutates the snapshot. */
/* Card icons: the token, door and enemy portraits a trigger is about.
   One portrait per enemy in the group. Pictures come from ASSETS / PROPIOS. */
const TRG_ICON_ENEMY_ACTS=new Set(['spawnEnemyAt','damageEnemy','healEnemy','removeEnemy','addWeakness','addResistance']);
const TRG_ICON_DOOR_ACTS=new Set(['unlockDoor','lockDoor','openDoor','closeDoor']);
function trgFlowEnemyIcon(id){
  const fam=(ASSETS.enemyFamily||{})[id]||'';
  const src=fam ? arte('portraits',fam) : null;
  return src ? {src:src, label:fam, key:'enemy:'+id} : null;
}
function trgFlowCardIcons(t){
  const ev=t.event||{}, ep=ev.params||{};
  const ints=state.spawns.interactables||[];
  const out=[], seen=new Set();
  const add=function(ic){ if(ic && !seen.has(ic.key)){ seen.add(ic.key); out.push(ic); } };
  const doorIcon={src:arte('props','door'), label:'Door', key:'door'};
  /* enemies: every enemy of the group, or the named one */
  const addGroup=function(g){ (state.spawns.enemies||[]).forEach(function(x){ if(x.group===g) add(trgFlowEnemyIcon(x.enemy)); }); };
  if(ev.id==='groupDefeated') addGroup(ep.group);
  else if(ev.id==='enemyDefeated') add(trgFlowEnemyIcon(ep.enemy));
  (t.actions||[]).forEach(function(a){
    const p=a.params||{};
    if(TRG_ICON_ENEMY_ACTS.has(a.id)) add(trgFlowEnemyIcon(p.enemy));
    if(a.id==='spawnGroup') addGroup(p.group);
  });
  return out.filter(function(ic){ return ic.src; });
}

/* Card height fits the longest action list, so every step shows. */
function trgFlowSizeCards(snapshot){
  let m=0; (snapshot.triggers||[]).forEach(function(t){ m=Math.max(m,(t.actions||[]).length); });
  /* Basic cards are a fixed small size; Advanced cards grow to fit their step list. */
  CFG_CARD_H = (trgFlow.detail==='advanced') ? Math.max(140, 136+m*11) : 124;
}
/* One line per action: the action name in words and its first value. */
function trgFlowStepLine(a){
  const d=acById[a.id];
  const nm=String((d&&d.id)||a.id).replace(/([A-Z])/g,' $1').replace(/_/g,' ').toLowerCase().trim();
  const p=a.params||{};
  const vals=Object.keys(p).map(function(k){ return p[k]; }).filter(function(v){ return typeof v==='string'||typeof v==='number'; });
  return vals.length ? nm+' — '+String(vals[0]) : nm;
}
/* Token or door a trigger acts on: shown as image + (x, y) instead of the name. */
function trgFlowTokenIcon(t){
  const ev=t.event||{}, ep=ev.params||{};
  const o=(state.spawns.interactables||[])[+ep.interactable];
  if(!o || !(ev.id==='interacted'||ev.id==='doorOpened'||ev.id==='chestOpened')) return null;
  if(o.type==='SightToken') return {src:arte('props','sighttoken'), pos:o.pos, key:'sight'};
  if(o.type==='InteractToken') return {src:arte('props','interacttoken'), pos:o.pos, key:'interact'};
  if(o.type==='Door' || ev.id==='doorOpened') return {src:arte('props','door'), pos:o.pos, key:'door'};
  return null;
}

/* Summary card: one card for several triggers. Each line opens that trigger in the right panel. */
function trgFlowMemberLabel(m){
  const ev=m.event||{};
  const def=(typeof evById!=='undefined') ? evById[ev.id] : null;
  let raw='';
  try { raw = def ? String(fraseDe(def, ev.params||{})).replace(/<[^>]+>/g,'') : ''; } catch(e) { raw=''; }
  return raw || ev.id || m.name || m.id;
}
function trgFlowDrawMerged(content, cardId, t, p, border){
  const NS='http://www.w3.org/2000/svg';
  const g=document.createElementNS(NS,'g');
  g.setAttribute('class','trgflow-node trgflow-merged'); g.setAttribute('data-tfid',cardId);
  g.setAttribute('transform',`translate(${p.x},${p.y})`);
  const outer=document.createElementNS(NS,'rect');
  outer.setAttribute('width',CFG_CARD_W); outer.setAttribute('height',CFG_CARD_H); outer.setAttribute('rx',CFG_CARD_RX);
  outer.setAttribute('fill','#efe5cc'); outer.setAttribute('stroke',border||'#8a6d1f'); outer.setAttribute('stroke-width','2');
  g.appendChild(outer);
  const text=function(x,y,size,fill,weight,txt){
    const el=document.createElementNS(NS,'text');
    el.setAttribute('x',x); el.setAttribute('y',y); el.setAttribute('font-size',size); el.setAttribute('fill',fill);
    if(weight) el.setAttribute('font-weight',weight);
    el.textContent=txt; return el;
  };
  g.appendChild(text(10,18,'12','#2a241c','700',t.name));
  const members=(t.members||[]).map(function(id){ return state.triggers.find(function(x){ return x.id===id; }); }).filter(Boolean);
  const rowH=24, gap=4, top=28;
  const room=Math.max(1, Math.floor((CFG_CARD_H-top-6)/(rowH+gap)));
  const shown=members.slice(0, members.length>room ? room-1 : room);
  shown.forEach(function(m,i){
    const idx=state.triggers.indexOf(m);
    const y=top+i*(rowH+gap);
    const row=document.createElementNS(NS,'rect');
    row.setAttribute('x',6); row.setAttribute('y',y); row.setAttribute('width',CFG_CARD_W-12); row.setAttribute('height',rowH); row.setAttribute('rx',4);
    row.setAttribute('fill','#fdf9f0'); row.setAttribute('stroke','#8a6d1f'); row.setAttribute('stroke-width','1');
    row.style.cursor='pointer';
    row.addEventListener('mousedown', function(ev){ ev.stopPropagation(); });
    row.addEventListener('click', function(ev){ ev.stopPropagation(); showTriggerDetailInRightPanel(idx); });
    g.appendChild(row);
    const lab=text(12, y+15, '9.5', '#3a2e22', '', (i+1)+'. '+trgFlowMemberLabel(m));
    lab.style.pointerEvents='none';
    g.appendChild(lab);
  });
  if(members.length>shown.length){
    const y=top+shown.length*(rowH+gap);
    g.appendChild(text(10, y+12, '9.5', '#6a5a4a', '', '+'+(members.length-shown.length)+' more'));
  }
  content.appendChild(g);
}

function trgFlowGroupedSVG(snapshot, laneResult, edges, clusters, opt){
  trgFlowSizeCards(snapshot);
  opt=opt||{};
  const zoom=opt.zoom||1, panX=opt.panX||0, panY=opt.panY||0;
  const sel=opt.sel||null;
  const layout=opt.layout||trgFlowGroupedLayout(snapshot, laneResult, opt);
  const frames=layout.frames, cardPos=layout.cardPos, laneGapX=layout.laneGapX;
  const laneOrder=laneResult.laneOrder, lanes=laneResult.lanes;

  const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
  svg.className='trgflow-svg trgflow-svg-grouped';
  svg.style.cssText='position:absolute;left:0;top:0;width:100%;height:100%;overflow:visible;display:block;';
  svg.setAttribute('width',Math.max(400,layout.totalW));
  svg.setAttribute('height',Math.max(300,layout.totalH));
  const bgRect=document.createElementNS('http://www.w3.org/2000/svg','rect');
  bgRect.setAttribute('width',Math.max(400,layout.totalW));
  bgRect.setAttribute('height',Math.max(300,layout.totalH));
  bgRect.setAttribute('fill',CFG_BG);
  svg.appendChild(bgRect);
  const defs=document.createElementNS('http://www.w3.org/2000/svg','defs'); svg.appendChild(defs);
  const m=document.createElementNS('http://www.w3.org/2000/svg','marker');
  m.setAttribute('id','flowArrowOrth'); m.setAttribute('markerUnits','userSpaceOnUse'); m.setAttribute('markerWidth','8'); m.setAttribute('markerHeight','8');
  m.setAttribute('refX','8'); m.setAttribute('refY','4'); m.setAttribute('orient','auto-start-reverse');
  const mp=document.createElementNS('http://www.w3.org/2000/svg','path');
  mp.setAttribute('d','M0,0 L0,8 L8,4 Z'); mp.setAttribute('fill','#8a6d1f'); m.appendChild(mp);
  defs.appendChild(m);

  const content=document.createElementNS('http://www.w3.org/2000/svg','g');
  content.setAttribute('transform',`translate(${panX},${panY}) scale(${zoom})`);
  svg.appendChild(content);

  const nodeById=new Map();
  snapshot.triggers.forEach(function(t){ nodeById.set(t.id,t); });
  snapshot.objectives.forEach(function(o){ nodeById.set('obj:'+o.id,o); });
  const clusterOf=laneResult.triggerCluster||new Map();

  /* ---- Draw frames (lane backgrounds with header bars) ---- */
  laneOrder.forEach(function(lane){
    const fr=frames.get(lane); if(!fr) return;
    const border=LANE_BORDER_COLOR[lane.replace(/\d+$/,'')]||'#9e9e9e';
    const frameBg=document.createElementNS('http://www.w3.org/2000/svg','rect');
    frameBg.setAttribute('x',fr.x); frameBg.setAttribute('y',fr.y);
    frameBg.setAttribute('width',fr.w); frameBg.setAttribute('height',fr.h);
    frameBg.setAttribute('rx',CFG_FRAME_RX); frameBg.setAttribute('fill','#c7b9a3');
    frameBg.setAttribute('stroke',border); frameBg.setAttribute('stroke-width','1.5');
    frameBg.setAttribute('fill-opacity','0.85'); frameBg.setAttribute('data-group','lane'); frameBg.setAttribute('data-key',lane); frameBg.style.cursor='move'; content.appendChild(frameBg);
    const header=document.createElementNS('http://www.w3.org/2000/svg','rect');
    header.setAttribute('x',fr.x+CFG_FRAME_PAD); header.setAttribute('y',fr.y+CFG_FRAME_PAD);
    header.setAttribute('width',fr.w-2*CFG_FRAME_PAD); header.setAttribute('height',fr.headerH);
    header.setAttribute('rx',CFG_FRAME_RX-3); header.setAttribute('fill','#5a4a3a');
    header.setAttribute('stroke','none'); content.appendChild(header);
    fr.headerLines.forEach(function(line, i){
      const hText=document.createElementNS('http://www.w3.org/2000/svg','text');
      hText.setAttribute('x',fr.x+CFG_FRAME_PAD+10); hText.setAttribute('y',fr.y+CFG_FRAME_PAD+18+i*15);
      hText.setAttribute('fill','#f0e6d2'); var bold=i<(fr.headerBold||1); hText.setAttribute('font-size',i===0?'14':(bold?'11':'10')); hText.setAttribute('font-weight',bold?'700':'400'); hText.setAttribute('fill',bold?'#f0e6d2':'#d6c9ad');
      hText.textContent=line; content.appendChild(hText);
    });
    const kindText=document.createElementNS('http://www.w3.org/2000/svg','text');
    kindText.setAttribute('x',fr.x+CFG_FRAME_PAD+10); kindText.setAttribute('y',fr.y+CFG_FRAME_PAD+fr.headerH-8);
    kindText.setAttribute('fill','#c7b9a3'); kindText.setAttribute('font-size','9'); kindText.setAttribute('fill-opacity','0.8');
    kindText.textContent=lane; content.appendChild(kindText);
  });

  /* ---- Stage sub-groups inside each lane ---- */
  layout.subs.forEach(function(sb, sKey){
    /* A lane with a single branch shows just the lane box, not a second box inside it. */
    if(Array.from(layout.subs.keys()).filter(function(k){ return k.split('#')[0]===sKey.split('#')[0]; }).length===1) return;
    var r=document.createElementNS('http://www.w3.org/2000/svg','rect');
    r.setAttribute('data-group','sub'); r.setAttribute('data-key',sKey); r.style.cursor='move';
    r.setAttribute('x',sb.x); r.setAttribute('y',sb.y); r.setAttribute('width',sb.w); r.setAttribute('height',sb.h);
    r.setAttribute('rx',CFG_CARD_RX+2); r.setAttribute('fill','#e8d8b8'); r.setAttribute('fill-opacity','0.55');
    r.setAttribute('stroke','#a89060'); r.setAttribute('stroke-width','1');
    content.appendChild(r);
    var t=document.createElementNS('http://www.w3.org/2000/svg','text');
    t.setAttribute('x',sb.x+8); t.setAttribute('y',sb.y+14);
    t.setAttribute('fill','#5a4a3a'); t.setAttribute('font-size','10'); t.setAttribute('font-weight','700');
    t.textContent=sb.label; content.appendChild(t);
  });

  /* ---- Group boxes: cards that feed the same targets from the same column ---- */
  var pendingLabels=[];
  layout.groupBoxes.forEach(function(gb){
    var r=document.createElementNS('http://www.w3.org/2000/svg','rect');
    r.setAttribute('x',gb.x); r.setAttribute('y',gb.y); r.setAttribute('width',gb.w); r.setAttribute('height',gb.h);
    r.setAttribute('rx',CFG_CARD_RX+2); r.setAttribute('fill','#f3e7c9'); r.setAttribute('fill-opacity','0.9');
    r.setAttribute('data-group','gbox'); r.setAttribute('data-key',gb.key); r.style.cursor='move';
    if(gb.kind==='collect'){ r.setAttribute('fill','#fbf1d6'); r.setAttribute('fill-opacity','1'); r.setAttribute('stroke','#8a6d1f'); r.setAttribute('stroke-width','2.5'); r.setAttribute('stroke-dasharray','none'); }
    if(gb.label){
      var lg=document.createElementNS('http://www.w3.org/2000/svg','g');
      var lw=Math.min(gb.w-16, gb.label.length*6.4+14);
      var lb=document.createElementNS('http://www.w3.org/2000/svg','rect');
      lb.setAttribute('x',gb.x+6); lb.setAttribute('y',gb.y+2); lb.setAttribute('width',lw); lb.setAttribute('height',17); lb.setAttribute('rx',4);
      lb.setAttribute('fill','#fff8e8'); lb.setAttribute('stroke','#8a6d1f'); lb.setAttribute('stroke-width','1');
      lg.appendChild(lb);
      var gt=document.createElementNS('http://www.w3.org/2000/svg','text');
      gt.setAttribute('x',gb.x+12); gt.setAttribute('y',gb.y+14); gt.setAttribute('font-size','11'); gt.setAttribute('font-weight','700');
      gt.style.setProperty('fill','#2a241c','important'); gt.style.setProperty('opacity','1','important');
      gt.textContent=gb.label; lg.appendChild(gt);
      pendingLabels.push(lg);
    }
    r.setAttribute('stroke','#8a6d1f'); r.setAttribute('stroke-width','1.2'); r.setAttribute('stroke-dasharray','5 3');
    content.appendChild(r);
  });

  /* ---- Draw orthogonal edges (before nodes) ---- */
  const edgeCount=new Map();
  /* Links inside one group box are already shown by the box, so they aren't drawn again. */
  /* A link that crosses a group edge (group to group, group to node, or node to group) is drawn
     from the box, not from the card inside it. */
  const bothGrouped=function(e){
    const a=layout.groupOf && layout.groupOf.get(e.from), b=layout.groupOf && layout.groupOf.get(e.to);
    return (!!a || !!b) && a!==b;
  };
  const sameGroupEdge=function(e){
    if(bothGrouped(e)) return true; /* drawn box to box below */
    /* A variable link that points back to an earlier card is state wiring, not flow: hide it. */
    const pf=trgFlowGroupedNodePos(e.from,layout,laneResult), pt=trgFlowGroupedNodePos(e.to,layout,laneResult);
    return e.type!=='obj' && !!pf && !!pt && pt.x<pf.x;
  };
  edges.forEach(function(e){
    if(sameGroupEdge(e)) return;
    var key=e.from+'|'+e.to;
    var c=(edgeCount.get(key)||0)+1; edgeCount.set(key,c);
  });
  var aggPairs=new Map();
  var innerAgg=new Map();
  var brBundles=new Map();
  function cardAnchorOf(id){
    var p=layout.cardPos.get(id);
    return p ? {key:'card:'+id, x:p.x, y:p.y, w:p.w, h:p.h} : null;
  }
  function anchorOf(id){
    if(id.indexOf('lane:')===0){
      var lfr=frames.get(id.slice(5));
      return lfr ? {key:id, x:lfr.x, y:lfr.y, w:lfr.w, h:lfr.headerH+2*CFG_FRAME_PAD} : null;
    }
    if(id.indexOf('obj:')===0 && !layout.cardPos.has(id)){
      var lf=laneOfNode(id), fr=lf&&frames.get(lf);
      return fr ? {key:id, x:fr.x, y:fr.y, w:fr.w, h:fr.headerH+2*CFG_FRAME_PAD} : null;
    }
    var k=layout.subOf.get(id);
    if(k){ var sb=layout.subs.get(k); return {key:k, x:sb.x, y:sb.y, w:sb.w, h:sb.h}; }
    var p=layout.cardPos.get(id);
    return p ? {key:'card:'+id, x:p.x, y:p.y, w:p.w, h:p.h} : null;
  }
  function laneOfNode(id){
    for(var i=0;i<laneOrder.length;i++){
      var fr=frames.get(laneOrder[i]);
      if(fr && (fr.cardIds.indexOf(id)>=0 || fr.objIds.indexOf(id)>=0)) return laneOrder[i];
    }
    return null;
  }
  var edgeIndex=new Map();
  edges.forEach(function(e){
    var key=e.from+'|'+e.to;
    var idx=(edgeIndex.get(key)||0)+1; edgeIndex.set(key,idx);
    var total=edgeCount.get(key)||idx;  // sin cuenta (undefined) daba NaN en el trazo
    var f=trgFlowGroupedNodePos(e.from,layout,laneResult);
    var t=trgFlowGroupedNodePos(e.to,layout,laneResult);
    if(!f||!t) return;
    var tTr=snapshot.triggerById(e.to);
    if(tTr && (tTr.actions||[]).some(function(a){ return a.id==='showChallenge'; }) && t.y>f.y+f.h-1){
      var vx=f.x+f.w/2, tx=t.x+t.w/2, vy1=f.y+f.h, vy2=t.y, vmid=(vy1+vy2)/2, vp=document.createElementNS('http://www.w3.org/2000/svg','path');
      vp.setAttribute('d','M'+vx+' '+vy1+' C'+vx+' '+vmid+' '+tx+' '+vmid+' '+tx+' '+vy2);
      vp.setAttribute('fill','none'); vp.setAttribute('stroke','#8a6d1f'); vp.setAttribute('stroke-width','2');
      vp.setAttribute('marker-end','url(#flowArrowOrth)'); vp.setAttribute('class','trgflow-edge'); vp.setAttribute('data-from',e.from); vp.setAttribute('data-to',e.to);
      vp.setAttribute('data-from',e.from); vp.setAttribute('data-to',e.to);
      var vt=document.createElementNS('http://www.w3.org/2000/svg','title'); vt.textContent=e.label; vp.appendChild(vt);
      content.appendChild(vp);
      return;
    }
    /* An edge that points left leaves the source's left side and enters the
       target's right side, so it doesn't loop back across the chart. */
    var back = (t.x+t.w) < f.x;
    var x1=back ? f.x : f.x+f.w, y1=f.y+f.h/2;
    var x2=back ? t.x+t.w : t.x, y2=t.y+t.h/2;
    y1=f.y+f.h*idx/(total+1);
    var fL=laneOfNode(e.from), tL=laneOfNode(e.to);
    if(fL && tL && fL!==tL){
      var pk=fL+'|'+tL;
      if(!aggPairs.has(pk)) aggPairs.set(pk,{from:fL,to:tL,labels:[]});
      var labs=aggPairs.get(pk).labels;
      if(e.label && labs.indexOf(e.label)<0) labs.push(e.label);
      return;
    }
    if(fL && fL===tL){
      var sameBr=layout.subOf.get(e.from) && layout.subOf.get(e.from)===layout.subOf.get(e.to);
      /* Same-branch links are drawn one by one below; only links that cross branches use arcs. */
      if(!sameBr){
        var fa=anchorOf(e.from), ta=anchorOf(e.to);
        if(fa && ta && fa.key!==ta.key){
          var ik=fa.key+'>'+ta.key;
          if(!innerAgg.has(ik)) innerAgg.set(ik,{from:fa,to:ta,labels:[]});
          var il=innerAgg.get(ik).labels;
          if(e.label && il.indexOf(e.label)<0) il.push(e.label);
        }
        return;
      }
    }
    var sameLane=false;
    laneOrder.forEach(function(lane){
      var fr=frames.get(lane);
      if(!fr) return;
      var fIn=fr.cardIds.indexOf(e.from)>=0 || fr.objIds.indexOf(e.from)>=0;
      var tIn=fr.cardIds.indexOf(e.to)>=0 || fr.objIds.indexOf(e.to)>=0;
      if(fIn&&tIn) sameLane=true;
    });
    var path='';
    if(sameLane){
      path=trgFlowCurve(x1,y1,x2,y2);
    } else {
      var fLane=null, tLane=null;
      laneOrder.forEach(function(lane){
        var fr=frames.get(lane);
        if(!fr) return;
        if(fr.cardIds.indexOf(e.from)>=0 || fr.objIds.indexOf(e.from)>=0) fLane=lane;
        if(fr.cardIds.indexOf(e.to)>=0 || fr.objIds.indexOf(e.to)>=0) tLane=lane;
      });
      var gapX = (fLane && laneGapX.has(fLane)) ? laneGapX.get(fLane).right : (x1+x2)/2;
      path=trgFlowCurve(x1,y1,x2,y2);
    }
    const pathEl=document.createElementNS('http://www.w3.org/2000/svg','path');
    pathEl.setAttribute('d',path);
    pathEl.setAttribute('fill','none');
    pathEl.setAttribute('stroke','#8a6d1f');
    pathEl.setAttribute('stroke-width','2');
    const softEdge=e.type==='jump' || /^while active/.test(e.label||'');
    pathEl.setAttribute('stroke-dasharray', softEdge ? '1,3' : '4,3');
    if(softEdge){ pathEl.setAttribute('stroke','#6d6152'); pathEl.setAttribute('stroke-opacity','0.55'); }
    pathEl.setAttribute('marker-end','url(#flowArrowOrth)');
    pathEl.setAttribute('class','trgflow-edge'); pathEl.setAttribute('data-from',e.from); pathEl.setAttribute('data-to',e.to);
    (function(){ var tl=document.createElementNS('http://www.w3.org/2000/svg','title'); tl.textContent='link: '+e.from+' -> '+e.to+' ('+e.type+(e.label?' '+e.label:'')+')'; pathEl.appendChild(tl); })();
    const title=document.createElementNS('http://www.w3.org/2000/svg','title'); title.textContent=e.label; pathEl.appendChild(title);
    content.appendChild(pathEl);
  });

  /* ---- One arrow per sub-group pair inside a lane ---- */
  innerAgg.forEach(function(ag){
    if(ag.to.x < ag.from.x) return; /* backward arcs are state wiring */
    /* Objective links are already drawn per edge; an aggregate arc on top doubles them. */
    if(String(ag.to.key||'').indexOf('obj:')>=0 || String(ag.from.key||'').indexOf('obj:')>=0) return;
    var x1=ag.from.x+ag.from.w, y1=ag.from.y+ag.from.h/2, x2=ag.to.x, y2=ag.to.y+ag.to.h/2;
    var pathEl=document.createElementNS('http://www.w3.org/2000/svg','path');
    pathEl.setAttribute('d',trgFlowCurve(x1,y1,x2,y2,trgFlowGroupBulge(y1,y2)));
    pathEl.setAttribute('fill','none'); pathEl.setAttribute('stroke','#8a6d1f'); pathEl.setAttribute('stroke-width','2');
    pathEl.setAttribute('marker-end','url(#flowArrowOrth)');
    pathEl.setAttribute('class','trgflow-edge'); pathEl.setAttribute('data-from',ag.from.key); pathEl.setAttribute('data-to',ag.to.key);
    var ttl=document.createElementNS('http://www.w3.org/2000/svg','title'); ttl.textContent=ag.labels.join(', ');
    pathEl.appendChild(ttl);
    content.appendChild(pathEl);
    if(ag.labels.length){
      var lb=document.createElementNS('http://www.w3.org/2000/svg','text');
      lb.setAttribute('x',(x1+x2)/2); lb.setAttribute('y',(y1+y2)/2-6);
      lb.setAttribute('fill','#8a6d1f'); lb.setAttribute('font-size','9'); lb.setAttribute('text-anchor','middle');
      lb.setAttribute('font-weight','700');
      var lbTxt=ag.labels.slice(0,2).join(', ')+(ag.labels.length>2?' …':'');
      var lbX=(x1+x2)/2, lbY=(y1+y2)/2-6, lbW=lbTxt.length*6+14;
      var lbBg=document.createElementNS('http://www.w3.org/2000/svg','rect');
      lbBg.setAttribute('x',lbX-lbW/2); lbBg.setAttribute('y',lbY-12); lbBg.setAttribute('width',lbW); lbBg.setAttribute('height',16);
      lbBg.setAttribute('rx','8'); lbBg.setAttribute('fill','#fff7e0'); lbBg.setAttribute('stroke','#8a6d1f'); lbBg.setAttribute('stroke-width','1');
      content.appendChild(lbBg);
      lb.textContent=lbTxt; lb.setAttribute('x',lbX); lb.setAttribute('y',lbY);
      content.appendChild(lb);
    }
  });

  /* ---- Inside a branch, the same variable from several cards is one bundled arrow ---- */
  function bundleBox(ids){
    var ps=Array.from(ids).map(function(id){ return layout.cardPos.get(id); }).filter(Boolean);
    var x1=Math.min.apply(null, ps.map(function(p){ return p.x; })), y1=Math.min.apply(null, ps.map(function(p){ return p.y; }));
    var x2=Math.max.apply(null, ps.map(function(p){ return p.x+p.w; })), y2=Math.max.apply(null, ps.map(function(p){ return p.y+p.h; }));
    return {x:x1, y:y1, w:x2-x1, h:y2-y1};
  }
  brBundles.forEach(function(b){
    if(true) return; /* bundle boxes spanned several columns and drew loops; each link is drawn on its own */
    /* Drop only the targets that sit left of the sources: those links are state wiring. */
    var srcIds=Array.from(b.from);
    var minSrcX=Math.min.apply(null, srcIds.map(function(id){ var p=trgFlowGroupedNodePos(id,layout,laneResult); return p?p.x:Infinity; }));
    var keepTo=Array.from(b.to).filter(function(id){ var p=trgFlowGroupedNodePos(id,layout,laneResult); return !!p && p.x>=minSrcX; });
    if(!keepTo.length) return;
    b.to=new Set(keepTo);
    var A=bundleBox(b.from), B=bundleBox(b.to);
    if(B.x < A.x) return;
    var x1=A.x+A.w, y1=A.y+A.h/2, x2=B.x, y2=B.y+B.h/2;
    var pathEl=document.createElementNS('http://www.w3.org/2000/svg','path');
    pathEl.setAttribute('d',trgFlowCurve(x1,y1,x2,y2,trgFlowGroupBulge(y1,y2)));
    pathEl.setAttribute('fill','none'); pathEl.setAttribute('stroke','#8a6d1f'); pathEl.setAttribute('stroke-width','2.25');
    pathEl.setAttribute('marker-end','url(#flowArrowOrth)'); pathEl.setAttribute('class','trgflow-edge'); var lst=function(x){ return (x && typeof x.forEach==='function' && !(x instanceof Map)) ? Array.from(x).map(String).join(',') : String(x); }; pathEl.setAttribute('data-from',lst(b.from)); pathEl.setAttribute('data-to',lst(b.to));
    content.appendChild(pathEl);
    if(b.label){
      var lbTxt=b.label.length>24?b.label.slice(0,23)+'…':b.label;
      var lbX=(x1+x2)/2, lbY=(y1+y2)/2-6, lbW=lbTxt.length*6+14;
      var lbBg=document.createElementNS('http://www.w3.org/2000/svg','rect');
      lbBg.setAttribute('x',lbX-lbW/2); lbBg.setAttribute('y',lbY-12); lbBg.setAttribute('width',lbW); lbBg.setAttribute('height',16);
      lbBg.setAttribute('rx','8'); lbBg.setAttribute('fill','#fff7e0'); lbBg.setAttribute('stroke','#8a6d1f'); lbBg.setAttribute('stroke-width','1');
      content.appendChild(lbBg);
      var lb=document.createElementNS('http://www.w3.org/2000/svg','text');
      lb.setAttribute('x',lbX); lb.setAttribute('y',lbY); lb.setAttribute('fill','#8a6d1f');
      lb.setAttribute('font-size','9'); lb.setAttribute('text-anchor','middle'); lb.setAttribute('font-weight','700');
      lb.textContent=lbTxt; content.appendChild(lb);
    }
  });

  /* ---- One arrow per group pair for cross-group connections ---- */
  var aggKeys=new Set();
  aggPairs.forEach(function(ag){
    var A=frames.get(ag.from), B=frames.get(ag.to);
    if(!A||!B) return;
    if(B.x < A.x) return; /* backward lane arcs are state wiring */
    aggKeys.add(ag.from+'|'+ag.to);
    var x1=A.x+A.w, y1=A.y+A.h/2, x2=B.x, y2=B.y+B.h/2;
    var pathEl=document.createElementNS('http://www.w3.org/2000/svg','path');
    pathEl.setAttribute('d',trgFlowCurve(x1,y1,x2,y2,trgFlowGroupBulge(y1,y2)));
    pathEl.setAttribute('fill','none'); pathEl.setAttribute('stroke','#5a4a3a'); pathEl.setAttribute('stroke-width','2.5');
    pathEl.setAttribute('marker-end','url(#flowArrowOrth)');
    pathEl.setAttribute('class','trgflow-edge'); pathEl.setAttribute('data-from',ag.from); pathEl.setAttribute('data-to',ag.to);
    var ttl=document.createElementNS('http://www.w3.org/2000/svg','title'); ttl.textContent=ag.labels.join(', ') || ag.from+' → '+ag.to;
    pathEl.appendChild(ttl);
    content.appendChild(pathEl);
    if(ag.labels.length){
      var lb=document.createElementNS('http://www.w3.org/2000/svg','text');
      lb.setAttribute('x',(x1+x2)/2); lb.setAttribute('y',(y1+y2)/2-6);
      lb.setAttribute('fill','#5a4a3a'); lb.setAttribute('font-size','9'); lb.setAttribute('text-anchor','middle');
      lb.setAttribute('font-weight','700');
      var lbTxt=ag.labels.slice(0,2).join(', ')+(ag.labels.length>2?' …':'');
      var lbX=(x1+x2)/2, lbY=(y1+y2)/2-6, lbW=lbTxt.length*6+14;
      var lbBg=document.createElementNS('http://www.w3.org/2000/svg','rect');
      lbBg.setAttribute('x',lbX-lbW/2); lbBg.setAttribute('y',lbY-12); lbBg.setAttribute('width',lbW); lbBg.setAttribute('height',16);
      lbBg.setAttribute('rx','8'); lbBg.setAttribute('fill','#fff7e0'); lbBg.setAttribute('stroke','#8a6d1f'); lbBg.setAttribute('stroke-width','1');
      content.appendChild(lbBg);
      lb.textContent=lbTxt; lb.setAttribute('x',lbX); lb.setAttribute('y',lbY);
      content.appendChild(lb);
    }
  });

  /* ---- Draw lane-level flow arrows between adjacent frames ---- */
  var mainLanes=laneOrder.filter(function(l){ return l!=='optional' && l!=='defeat' && l.indexOf('unassigned')!==0; });
  for(var li=0; li<mainLanes.length-1; li++){
    var lA=mainLanes[li], lB=mainLanes[li+1];
    var frA=frames.get(lA), frB=frames.get(lB);
    if(!frA||!frB) continue;
    if(aggKeys.has(lA+'|'+lB)) continue;
    var midY=frA.y+frA.h/2;
    var laneLabel='';
    edges.forEach(function(e){
      var f=trgFlowGroupedNodePos(e.from,layout,laneResult);
      var t=trgFlowGroupedNodePos(e.to,layout,laneResult);
      if(!f||!t) return;
      if(e.type!=='obj' && t.x<f.x) return; /* backward links are state wiring */
      var fInA=frA.cardIds.indexOf(e.from)>=0 || frA.objIds.indexOf(e.from)>=0;
      var tInB=frB.cardIds.indexOf(e.to)>=0 || frB.objIds.indexOf(e.to)>=0;
      if(fInA && tInB && e.label){ laneLabel=e.label; }
    });
    const laneArrow=document.createElementNS('http://www.w3.org/2000/svg','path');
    var yA=midY, yB=frB.y+frB.h/2;
    laneArrow.setAttribute('d',trgFlowCurve(frA.x+frA.w,yA,frB.x,yB,trgFlowGroupBulge(yA,yB)));
    laneArrow.setAttribute('class','trgflow-edge'); laneArrow.setAttribute('data-from',lA); laneArrow.setAttribute('data-to',lB);
    (function(){ var tl=document.createElementNS('http://www.w3.org/2000/svg','title'); tl.textContent='lane link: '+lA+' -> '+lB; laneArrow.appendChild(tl); })();
    laneArrow.setAttribute('fill','none');
    laneArrow.setAttribute('stroke','#5a4a3a'); laneArrow.setAttribute('stroke-width','3');
    laneArrow.setAttribute('marker-end','url(#flowArrowOrth)');
    content.appendChild(laneArrow);
  }
  /* ---- Draw puzzle cluster frames (simple highlight) ---- */
  /* Cluster frames are not drawn: the choice group box covers the same cards. */
  (clusters||[]).forEach(function(cl){ if(true) return;
    var ids=cl.members||[];
    var xs=[], ys=[];
    ids.forEach(function(id){ var p=cardPos.get(id); if(p){ xs.push(p.x); ys.push(p.y); } });
    if(xs.length===0) return;
    var minX=Math.min.apply(null,xs)-8, minY=Math.min.apply(null,ys)-30; /* room for the title above the cards */
    var maxX=Math.max.apply(null,xs)+CFG_CARD_W+8, maxY=Math.max.apply(null,ys)+CFG_CARD_H+8;
    var g=document.createElementNS('http://www.w3.org/2000/svg','g');
    g.setAttribute('class','trgflow-cluster'); g.setAttribute('data-cid',cl.id);
    var frame=document.createElementNS('http://www.w3.org/2000/svg','rect');
    frame.setAttribute('x',minX); frame.setAttribute('y',minY);
    frame.setAttribute('width',maxX-minX); frame.setAttribute('height',maxY-minY);
    frame.setAttribute('rx',8); frame.setAttribute('fill','#e8d8b8'); frame.setAttribute('stroke','#a89060'); frame.setAttribute('stroke-width',1.5);
    frame.setAttribute('fill-opacity','0.3'); g.appendChild(frame);
    var ct=document.createElementNS('http://www.w3.org/2000/svg','text');
    ct.setAttribute('x',minX+6); ct.setAttribute('y',minY+14); ct.setAttribute('fill','#5a4a3a'); ct.setAttribute('font-size','10');
    ct.setAttribute('font-weight','700'); ct.textContent=cl.title; g.appendChild(ct);
    content.appendChild(g);
  });

  /* ---- Draw cards inside frames ---- */
  laneOrder.forEach(function(lane){
    var fr=frames.get(lane); if(!fr) return;
    var border=LANE_BORDER_COLOR[lane.replace(/\d+$/,'')]||'#9e9e9e';
    fr.cardIds.forEach(function(cardId){
      var p=cardPos.get(cardId); if(!p) return;
      var t=nodeById.get(cardId);
      if(!t) return;
      if(t.merged){ trgFlowDrawMerged(content, cardId, t, p, border); return; }
      var g=document.createElementNS('http://www.w3.org/2000/svg','g');
      g.setAttribute('class','trgflow-node'+(sel===cardId?' sel':''));
      g.setAttribute('data-tfid',cardId); g.setAttribute('transform',`translate(${p.x},${p.y})`);
      g.style.cursor='pointer';
      if(sel===cardId){
        var halo=document.createElementNS('http://www.w3.org/2000/svg','rect');
        halo.setAttribute('x',-16); halo.setAttribute('y',-16);
        halo.setAttribute('width',CFG_CARD_W+32); halo.setAttribute('height',CFG_CARD_H+32);
        halo.setAttribute('rx',CFG_CARD_RX+12); halo.setAttribute('fill','#ffe600'); halo.setAttribute('opacity','0.9');
        halo.setAttribute('pointer-events','none'); g.appendChild(halo);
      }
      var isObj=cardId.indexOf('obj:')===0;
      var isArea=cardId.indexOf('area:')===0;
      var rect=document.createElementNS('http://www.w3.org/2000/svg','rect');
      rect.setAttribute('width',CFG_CARD_W); rect.setAttribute('height',CFG_CARD_H); rect.setAttribute('rx',CFG_CARD_RX);
      var setsObj=(t.actions||[]).some(function(a){ return a.id==='setObjectiveText'; });
      if(isObj){
        var band=document.createElementNS('http://www.w3.org/2000/svg','rect');
        band.setAttribute('x',0); band.setAttribute('y',0); band.setAttribute('width',CFG_CARD_W); band.setAttribute('height',18);
        band.setAttribute('rx',CFG_CARD_RX); band.setAttribute('fill','#2f6fbf'); band.setAttribute('class','trgflow-objband');
        band.style.setProperty('fill','#2f6fbf','important');
        var bl=document.createElementNS('http://www.w3.org/2000/svg','text');
        bl.setAttribute('x',10); bl.setAttribute('y',13); bl.setAttribute('fill','#ffffff'); bl.setAttribute('font-size','9'); bl.setAttribute('font-weight','700');
        bl.textContent='OBJECTIVE';
      }
      rect.setAttribute('fill',isObj?'#b9d5f7':'#f5efe4'); rect.setAttribute('stroke',(isObj||setsObj)?'#2f6fbf':border);
      if(isObj){ rect.style.setProperty('fill','#b9d5f7','important'); rect.style.setProperty('stroke','#2f6fbf','important'); }
      /* A trigger with no actions yet (e.g. from + New trigger) gets a mild red so it stands out. */
      if(!isObj && !isArea && !(t.actions||[]).length){ rect.setAttribute('fill','#f6d5d0'); rect.setAttribute('stroke','#6e1a12'); rect.setAttribute('stroke-width','2.5'); rect.style.setProperty('fill','#f6d5d0','important'); rect.style.setProperty('stroke','#6e1a12','important'); }
      if(isArea){ rect.setAttribute('fill','#d4efe8'); rect.setAttribute('stroke','#2a7f6f'); rect.style.setProperty('fill','#d4efe8','important'); rect.style.setProperty('stroke','#2a7f6f','important'); }
      rect.setAttribute('stroke-width',sel===cardId?'2.5':((isObj||setsObj||isArea)?'2.5':'1.2')); g.appendChild(rect);
      if(isObj){ g.appendChild(band); g.appendChild(bl); }
      var name=isObj?trgFlowObjTitle(t):trgFlowHuman(t.name||T('unnamed'));
      var disp=name.length>34?name.slice(0,31)+'…':name;
      var icons=(isObj||isArea)?[]:trgFlowCardIcons(t);
      var tok=(isObj||isArea)?null:trgFlowTokenIcon(t);
      if(tok && !tok.src) tok=null;
      var t1=document.createElementNS('http://www.w3.org/2000/svg','text');
      t1.setAttribute('x',10); t1.setAttribute('y',isObj?36:20);
      t1.setAttribute('fill','#2a241c'); t1.setAttribute('font-weight','700'); t1.setAttribute('font-size','12');
      t1.textContent=disp;
      t1.setAttribute('title',name); g.appendChild(t1);
      if(tok){
        var ctx=document.createElementNS('http://www.w3.org/2000/svg','text');
        ctx.setAttribute('x',52); ctx.setAttribute('y',46); ctx.setAttribute('fill','#2a241c'); ctx.setAttribute('font-weight','700'); ctx.setAttribute('font-size','13');
        ctx.textContent='('+tok.pos[0]+', '+tok.pos[1]+')'; g.appendChild(ctx);
      }
      var ev=isObj?null:evById[t.event?.id];
      var evRaw=ev?fraseDe(ev,t.event.params||{}):T('noEvent');
      var evText=(isObj||isArea)?String(t.text||''):String(evRaw).replace(/<[^>]+>/g,'');
      if(tok) evText=evText.replace(/:\s*[A-Za-z]+(_\d+)+\s*$/,'');
      var y0=(!isObj && !isArea && tok)?76:38;
      var evLines=trgFlowWrapText(evText,(isObj||isArea)?44:(tok?34:40),(trgFlow.detail==='advanced'||!tok)?3:2);
      if(!isObj && !isArea){
        var wl=document.createElementNS('http://www.w3.org/2000/svg','text');
        wl.setAttribute('x',10); wl.setAttribute('y',y0); wl.setAttribute('font-size','11'); wl.setAttribute('font-weight','700');
        wl.style.setProperty('fill','var(--torch)','important'); wl.textContent='When:'; g.appendChild(wl);
      }
      var bodyY=(isObj||isArea)?50:y0+15;
      evLines.forEach(function(line,li){
        var t2=document.createElementNS('http://www.w3.org/2000/svg','text');
        t2.setAttribute('x',10); t2.setAttribute('y',isObj?bodyY+li*11:bodyY+li*14);
        t2.setAttribute('font-size',(isObj||isArea)?'9.5':'11');
        if(isObj||isArea) t2.setAttribute('fill','#6a5a4a'); else t2.style.setProperty('fill','var(--torch)','important');
        t2.textContent=line; g.appendChild(t2);
      });
      var cy=bodyY+(isObj||isArea?evLines.length*11:evLines.length*14)+8;
      var ep=(t.event&&t.event.params)||{};
      var grps=[];
      if(!isObj && !isArea){
        if(ev&&ev.id==='groupDefeated'&&ep.group!==undefined) grps.push(ep.group);
        (t.actions||[]).forEach(function(a){ if(a.id==='spawnGroup'&&a.params&&a.params.group!==undefined&&grps.indexOf(a.params.group)<0) grps.push(a.params.group); });
      }
      var ac=t.actions||[];
      if(!isObj && !isArea){
        var iconTop=CFG_CARD_H-44, footY=CFG_CARD_H-10;
        if(ac.length && trgFlow.detail==='advanced'){
          var th=document.createElementNS('http://www.w3.org/2000/svg','text');
          th.setAttribute('x',10); th.setAttribute('y',cy); th.setAttribute('fill','#2a241c'); th.setAttribute('font-size','10'); th.setAttribute('font-weight','700');
          th.textContent='Then:'; g.appendChild(th); cy+=13;
        }
        for(var si=0; si<(trgFlow.detail==='advanced'?ac.length:0); si++){
          var ln=trgFlowStepLine(ac[si]);
          var inIcons=icons.length && cy+11>iconTop;
          var wAv=inIcons ? (CFG_CARD_W-10-Math.min(icons.length,5)*34-14) : CFG_CARD_W-20;
          var maxCh=Math.max(8,Math.floor(wAv/5.8));
          ln=(si+1)+'. '+(ln.length>maxCh?ln.slice(0,maxCh-1)+'…':ln);
          var ts=document.createElementNS('http://www.w3.org/2000/svg','text');
          ts.setAttribute('x',10); ts.setAttribute('y',cy); ts.setAttribute('fill','#6a5a4a'); ts.setAttribute('font-size','10');
          ts.textContent=ln; g.appendChild(ts); cy+=11;
        }
      }
      var t3=document.createElementNS('http://www.w3.org/2000/svg','text');
      t3.setAttribute('x',10); t3.setAttribute('y',CFG_CARD_H-10);
      t3.setAttribute('fill','#6a5a4a'); t3.setAttribute('font-size','9.5');
      t3.textContent=isArea?'Area · opened from the trigger above':isObj?(trgFlowRequirement(t)||'Objective'):(t.once?T('onceOnly'):''); g.appendChild(t3);
      if(tok){
        var tim=document.createElementNS('http://www.w3.org/2000/svg','image');
        tim.setAttribute('x',10); tim.setAttribute('y',24); tim.setAttribute('width',36); tim.setAttribute('height',36);
        tim.setAttribute('preserveAspectRatio','xMidYMid meet');
        tim.setAttribute('href',tok.src); tim.setAttributeNS('http://www.w3.org/1999/xlink','href',tok.src);
        if(tok.key==='door') tim.setAttribute('transform','rotate(180 28 42)');
        g.appendChild(tim);
      }
      if(grps.length && icons.length && trgFlow.detail==='advanced'){
        var gl=document.createElementNS('http://www.w3.org/2000/svg','text');
        gl.setAttribute('x',CFG_CARD_W-8); gl.setAttribute('text-anchor','end'); gl.setAttribute('y',CFG_CARD_H-48);
        gl.setAttribute('fill','#5a4a3a'); gl.setAttribute('font-size','10'); gl.setAttribute('font-weight','700');
        gl.textContent='enemy group: '+grps.join(', '); g.appendChild(gl);
      }
      if(icons.length){
        var IS=30, IG=4, shown=icons.slice(0,5), more=icons.length-shown.length;
        var rowW=shown.length*(IS+IG)-IG+(more>0?26:0);
        var ix0=CFG_CARD_W-8-rowW;
        shown.forEach(function(ic,k){
          var ix=ix0+k*(IS+IG);
          var fb=document.createElementNS('http://www.w3.org/2000/svg','rect');
          fb.setAttribute('x',ix); fb.setAttribute('y',CFG_CARD_H-44); fb.setAttribute('width',IS); fb.setAttribute('height',IS); fb.setAttribute('rx',3);
          fb.setAttribute('fill','#efe6d2'); fb.setAttribute('stroke','#8a6d1f'); fb.setAttribute('stroke-width','1');
          g.appendChild(fb);
          var im=document.createElementNS('http://www.w3.org/2000/svg','image');
          im.setAttribute('x',ix+1); im.setAttribute('y',CFG_CARD_H-43); im.setAttribute('width',IS-2); im.setAttribute('height',IS-2);
          im.setAttribute('preserveAspectRatio','xMidYMid meet');
          im.setAttribute('href',ic.src); im.setAttributeNS('http://www.w3.org/1999/xlink','href',ic.src);
          var itl=document.createElementNS('http://www.w3.org/2000/svg','title'); itl.textContent=ic.label; im.appendChild(itl);
          g.appendChild(im);
        });
        if(more>0){
          var mt=document.createElementNS('http://www.w3.org/2000/svg','text');
          mt.setAttribute('x',ix0+shown.length*(IS+IG)+2); mt.setAttribute('y',CFG_CARD_H-14);
          mt.setAttribute('fill','#6a5a4a'); mt.setAttribute('font-size','10'); mt.setAttribute('font-weight','700');
          mt.textContent='+'+more; g.appendChild(mt);
        }
      }
      if(t.once){
        var c=document.createElementNS('http://www.w3.org/2000/svg','circle');
        c.setAttribute('cx',CFG_CARD_W-12); c.setAttribute('cy',18); c.setAttribute('r',6);
        c.setAttribute('fill','#c9a44a'); g.appendChild(c);
      }
      content.appendChild(g);
    });
  });
  /* Group to group: one arrow per pair of boxes, from the first box's right side to the second's left. */
  (function(){
    const anchorOf=function(id){
      const g=layout.groupOf.get(id);
      if(g){ const gb=layout.groupBoxes.get(g); return gb ? {key:g, x:gb.x, y:gb.y, w:gb.w, h:gb.h} : null; }
      const pos=trgFlowGroupedNodePos(id,layout,laneResult);
      return pos ? {key:id, x:pos.x, y:pos.y, w:pos.w||CFG_CARD_W, h:pos.h||CFG_CARD_H} : null;
    };
    const pairs=new Map();
    edges.forEach(function(e){
      if(!bothGrouped(e)) return;
      const fk=layout.groupOf.get(e.from)||e.from, tk=layout.groupOf.get(e.to)||e.to;
      const k=fk+'>'+tk;
      if(!pairs.has(k)) pairs.set(k,{from:e.from, to:e.to});
    });
    pairs.forEach(function(pr){
      const A=anchorOf(pr.from), B=anchorOf(pr.to);
      if(!A||!B||B.x<A.x+A.w-1) return;
      const x1=A.x+A.w, y1=A.y+A.h/2, x2=B.x, y2=B.y+B.h/2;
      const el=document.createElementNS('http://www.w3.org/2000/svg','path');
      el.setAttribute('d',trgFlowCurve(x1,y1,x2,y2,trgFlowGroupBulge(y1,y2)));
      el.setAttribute('fill','none'); el.setAttribute('stroke','#8a6d1f'); el.setAttribute('stroke-width','2');
      el.setAttribute('marker-end','url(#flowArrowOrth)'); el.setAttribute('class','trgflow-edge');
      el.setAttribute('data-from',A.key); el.setAttribute('data-to',B.key);
      content.appendChild(el);
    });
  })();

  /* Group titles go on top of everything, so no box or frame can cover them. */
  pendingLabels.forEach(function(t){ content.appendChild(t); });

  /* Every link gets a hover label and a hit area on its stroke, so any arrow can be identified. */
  svg.querySelectorAll('path.trgflow-edge, path[data-from]').forEach(function(p){
    if(!p.querySelector('title')){
      var tl=document.createElementNS('http://www.w3.org/2000/svg','title');
      var f=p.getAttribute('data-from'), tt=p.getAttribute('data-to');
      tl.textContent = (f||tt) ? 'link: '+(f||'?')+' -> '+(tt||'?') : 'link (no endpoints)';
      p.appendChild(tl);
    }
    p.style.pointerEvents='visibleStroke';
  });
  return svg;
}

/* Build the summary bar HTML: trigger/objective counts, phase variable report,
   and a "show unassigned" toggle. Consumes trgModel results. */
function trgFlowSummaryBarHTML(snapshot, laneResult, phaseVar, showUnassigned){
  const trgs=snapshot.triggers, objs=snapshot.objectives;
  const laneCounts={};
  (laneResult.laneOrder||[]).forEach(function(l){ laneCounts[l]=(laneResult.lanes.get(l)||[]).length; });
  const unassignedCount=laneCounts.unassigned||0;
  const pv=phaseVar||{variable:null,score:0,reasons:[]};
  const pvHTML=pv.variable?`<span class="pv">${esc('Phase variable: '+pv.variable)}${pv.reasons.length?` (${pv.reasons.join(', ')})`:''}</span>`:'<span class="pv none">'+T('noPhaseVar','No phase variable detected')+'</span>';
  const unassignedBtn=showUnassigned
    ?`<button class="sm" id="tfHideUnassigned">${T('hideUnassigned','Hide unassigned')}</button>`
    :`<button class="sm" id="tfShowUnassigned">${T('showUnassigned','Show unassigned')} (${unassignedCount})</button>`;
  return `<div class="trgflow-summary" style="padding:6px 10px;border-bottom:1px solid var(--edge);background:var(--panel2);font-size:12px;color:var(--text);display:flex;gap:14px;align-items:center;flex-wrap:wrap;">
    <span><b>${trgs.length}</b> ${T('triggersShort','triggers')} · <b>${objs.length}</b> ${T('objectivesShort','objectives')}</span>
    <span>${pvHTML}</span>
    <span>${unassignedBtn}</span>
  </div>`;
}

/* Side panel extra HTML: reads/writes/reasons for a selected trigger, using the
   trgModel snapshot. Appended after the existing trigger detail fields. */
function trgFlowSidePanelExtra(el, triggerId, snapshot){
  const t=snapshot.triggerById(triggerId); if(!t) return '';
  const writes=(t.writes||[]), reads=(t.reads||[]);
  const wHtml=writes.length?writes.map(function(w){
    return '<span class="kw">'+esc(w.key)+'</span>';
  }).join(' · '):T('none','—');
  const rHtml=reads.length?reads.map(function(r){
    return '<span class="kr">'+esc(r.key)+'</span>';
  }).join(' · '):T('none','—');
  return `<div style="margin-top:10px;border-top:1px solid var(--edge);padding-top:8px;">
    <div style="font-size:11px;color:var(--dim);margin-bottom:4px;text-transform:uppercase;letter-spacing:0.5px;">${T('produces','Produces')}</div>
    <div class="keychips">${wHtml}</div>
    <div style="font-size:11px;color:var(--dim);margin-top:6px;margin-bottom:4px;text-transform:uppercase;letter-spacing:0.5px;">${T('consumes','Consumes')}</div>
    <div class="keychips">${rHtml}</div>
  </div>`;
}
const TRG_PALETTE=['#1f6feb','#7a4fb0','#8a6d1f','#8f3128','#3d6b60','#6d6152','#a8571b','#2a241c'];
const TRG_VAR_WRITE=new Set(['setVariable','addVariable','subVariable','initVariable','randomVariable','setCampaignVar']);
const TRG_VAR_READ=new Set(['variableEquals','variableAbove','varChanged']);
const TRG_OBJ_ACTION=new Set(['hideObject','showObject','outlineObject','openDoor','closeDoor','lockDoor','unlockDoor','setInteractable','spendObject','reopenObject','moveObject']);
const TRG_EDGE_COLOR={ var:'#6d6152', chain:'#1f6feb', obj:'#8a6d1f' };

function trgFlowWrittenVars(t){ const out=new Set(); (t.actions||[]).forEach(a=>{const d=acById[a.id]; if(d&&TRG_VAR_WRITE.has(d.id)){const v=(a.params||{}).var; if(v) out.add(v);}}); return out; }
function trgFlowReadVars(t){ const out=new Set(); (t.conditions||[]).forEach(c=>{const d=cdById[c.id]; if(d&&TRG_VAR_READ.has(d.id)){const v=(c.params||{}).var; if(v) out.add(v);}}); const ev=evById[t.event?.id]; if(ev&&TRG_VAR_READ.has(ev.id)){const v=(t.event.params||{}).var; if(v) out.add(v);} return out; }
function trgFlowEventObject(t){ const ev=evById[t.event?.id]; if(ev&&(ev.id==='interacted'||ev.id==='doorOpened'||ev.id==='chestOpened')){const v=(t.event.params||{}).interactable; if(v!==undefined) return +v;} return null; }
function trgFlowActionObjects(t){ const out=new Set(); (t.actions||[]).forEach(a=>{const d=acById[a.id]; if(d&&TRG_OBJ_ACTION.has(d.id)){const v=(a.params||{}).interactable; if(v!==undefined) out.add(+v);}}); return out; }
function trgFlowChainTargets(t){ const out=[]; (t.actions||[]).forEach(a=>{const d=acById[a.id]; const p=a.params||{}; if(d&&(d.id==='runTrigger'||d.id==='enableTrigger'||d.id==='disableTrigger')&&p.trigger) out.push({id:p.trigger,how:d.id==='runTrigger'?'lanzar':(d.id==='enableTrigger'?'activar':'desactivar')}); }); const ev=evById[t.event?.id]; if(ev&&ev.id==='afterTrigger'){const v=(t.event.params||{}).trigger; if(v) out.push({id:v,how:'después de'});} return out; }
function trgFlowObjName(idx){ if(idx===null||idx===undefined) return '#'+idx; const o=state.spawns.interactables[+idx]; if(o) return o.name||L(propDef(o.type),'name')||('#'+idx); return '#'+idx; }
function trgFlowNodeColor(t){ if(trgFlow.groups[t.id]) return trgFlowGroupColor(trgFlow.groups[t.id]); if(t.type==='objective'){ if(t.list==='failConditions') return '#b8483c'; if(t.list==='optional') return '#c9a44a'; return '#3d6b60'; } const ev=evById[t.event?.id]; if(ev&&ev.id==='mapStart') return '#7a4fb0'; const hasWin=(t.actions||[]).some(a=>acById[a.id]&&acById[a.id].id==='winEncounter'); const hasLose=(t.actions||[]).some(a=>acById[a.id]&&acById[a.id].id==='loseEncounter'); if(hasWin||hasLose) return '#8f3128'; return '#1f6feb'; }
function trgFlowGroupColor(group){ if(!group) return TRG_PALETTE[0]; let h=0; for(let i=0;i<group.length;i++) h=((h<<5)-h+group.charCodeAt(i))|0; return TRG_PALETTE[Math.abs(h)%TRG_PALETTE.length]; }

function trgFlowBuild(){
  const lista=state.triggers;
  const nodes=lista.map((t,i)=>{ const p=trgFlow.pos[t.id]||{x:0,y:0}; return {id:t.id,idx:i,t,x:p.x,y:p.y,type:'trigger'}; });
  
  // Add objective nodes
  const O=state.objectives||{};
  const objNodes=[];
  [...(O.primary||[]).map((o,i)=>({list:'primary',oi:i,o})),
     ...(O.optional||[]).map((o,i)=>({list:'optional',oi:i,o})),
     ...(O.failConditions||[]).map((o,i)=>({list:'failConditions',oi:i,o}))].forEach(({list,oi,o})=>{
    const nodeId='obj:'+o.id;
    objNodes.push({id:nodeId,idx:oi,t:o,x:0,y:0,type:'objective',list,oi});
  });
  nodes.push(...objNodes);
  
  const byId=new Map(nodes.map(n=>[n.id,n]));
  const edges=[];
  const reads=new Map(), writes=new Map(), evObj=new Map(), acObj=new Map();
  nodes.forEach(n=>{ reads.set(n.id,trgFlowReadVars(n.t)); writes.set(n.id,trgFlowWrittenVars(n.t)); const eo=trgFlowEventObject(n.t); if(eo!==null){const arr=evObj.get(eo)||[]; arr.push(n.id); evObj.set(eo,arr);} trgFlowActionObjects(n.t).forEach(o=>{const arr=acObj.get(o)||[]; arr.push(n.id); acObj.set(o,arr);}); });
  nodes.forEach(a=>{ for(const v of writes.get(a.id)){ nodes.forEach(b=>{ if(b.id!==a.id && reads.get(b.id).has(v)) edges.push({from:a.id,to:b.id,type:'var',label:v}); }); } });
  nodes.forEach(a=>{ trgFlowChainTargets(a.t).forEach(c=>{ if(byId.has(c.id)) edges.push({from:a.id,to:c.id,type:'chain',label:c.how}); }); });
  evObj.forEach((ids,o)=>{ const targets=acObj.get(o)||[]; ids.forEach(aid=>{ targets.forEach(bid=>{ if(aid!==bid) edges.push({from:aid,to:bid,type:'obj',label:trgFlowObjName(o)}); }); }); });
  
  // Connect objectives to triggers
  // Trigger condition 'objectiveIs' with params.n → objective at index n enables trigger → edge FROM objective TO trigger
  // Trigger action 'goToObjective' or 'completeObjective' → trigger changes objective → edge FROM trigger TO objective
  const Oprimary=O.primary||[];
  nodes.forEach(n=>{
    if(n.type!=='trigger') return;
    const t=n.t;
    // Check conditions for objectiveIs
    (t.conditions||[]).forEach(c=>{
      const d=cdById[c.id];
      if(d&&d.id==='objectiveIs'&&c.params&&c.params.n!==undefined){
        const objIdx=+c.params.n-1;
        const obj=Oprimary[objIdx];
        if(obj){
          const objNodeId='obj:'+obj.id;
          edges.push({from:objNodeId,to:n.id,type:'obj',label:'obj:#'+(objIdx+1)});
        }
      }
    });
    // Check actions for goToObjective/completeObjective
    (t.actions||[]).forEach(a=>{
      const d=acById[a.id];
      if(d&&(d.id==='goToObjective'||d.id==='completeObjective')&&a.params){
        if(d.id==='goToObjective'&&a.params.n!==undefined){
          const objIdx=+a.params.n-1;
          const obj=Oprimary[objIdx];
          if(obj){
            const objNodeId='obj:'+obj.id;
            edges.push({from:n.id,to:objNodeId,type:'obj',label:'obj:#'+(objIdx+1)});
          }
        } else if(d.id==='completeObjective'){
          // completeObjective affects current objective - connect to first primary objective if any
          if(Oprimary.length>0){
            const obj=Oprimary[0];
            const objNodeId='obj:'+obj.id;
            edges.push({from:n.id,to:objNodeId,type:'obj',label:'obj:current'});
          }
        }
      }
    });
  });
  
  return {nodes,edges};
}

/* Reset view: fit every node on screen (not just the far corner), centered, zoom
   capped so small charts don't blow up. Returns false if the stage has no size yet,
   so the next redraw tries again instead of centering on nothing. */
function trgFlowFit(stage,svg){
  // Triggers without a saved position would all sit at 0,0: lay them out first.
  if(state.triggers.some(t=>!trgFlow.pos[t.id])){ trgFlowAutoLayout(); return false; }
  const {nodes}=trgFlowBuild();
  if(!nodes.length) return false;
  const rect=stage.getBoundingClientRect();
  const w=rect.width||stage.clientWidth, hgt=rect.height||stage.clientHeight;
  if(!(w>0 && hgt>0)) return false;
  const PAD=40;
  const x0=Math.min(...nodes.map(n=>n.x))-PAD, y0=Math.min(...nodes.map(n=>n.y))-PAD;
  const x1=Math.max(...nodes.map(n=>n.x+TRG_NODE_W))+PAD, y1=Math.max(...nodes.map(n=>n.y+TRG_NODE_H))+PAD;
  const bw=x1-x0, bh=y1-y0;
  trgFlow.zoom=Math.max(0.05,Math.min(1,w/bw,hgt/bh));
  trgFlow.panX=(w-bw*trgFlow.zoom)/2-x0*trgFlow.zoom;
  trgFlow.panY=(hgt-bh*trgFlow.zoom)/2-y0*trgFlow.zoom;
  trgFlow.hasCentered=true; trgFlowSave();
  svg.querySelector('g').setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`);
  return true;
}

/* Reset view for the grouped lane renderer: fit every frame on screen,
   centered, zoom capped so small charts don't blow up. Returns false if the
   stage has no size yet, so the next redraw tries again. */
function trgFlowFitGrouped(stage,svg,laneResult,layout){
  if(!laneResult||!layout) return false;
  const rect=stage.getBoundingClientRect();
  const w=rect.width||stage.clientWidth, hgt=rect.height||stage.clientHeight;
  if(!(w>0 && hgt>0)) return false;
  const PAD=40;
  // Overall bounds: union of all frames (which contain all cards)
  const frames=laneResult.laneOrder.map(l=>layout.frames.get(l)).filter(Boolean);
  if(!frames.length) return false;
  const x0=Math.min(...frames.map(f=>f.x))-PAD, y0=Math.min(...frames.map(f=>f.y))-PAD;
  const x1=Math.max(...frames.map(f=>f.x+f.w))+PAD, y1=Math.max(...frames.map(f=>f.y+f.h))+PAD;
  const bw=x1-x0, bh=y1-y0;
  trgFlow.zoom=Math.max(0.05,Math.min(1,w/bw,hgt/bh));
  trgFlow.panX=(w-bw*trgFlow.zoom)/2-x0*trgFlow.zoom;
  trgFlow.panY=(hgt-bh*trgFlow.zoom)/2-y0*trgFlow.zoom;
  trgFlow.hasCentered=true; trgFlowSave();
  const content=svg.querySelector('g');
  if(content) content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`);
  return true;
}
function trgFlowAutoLayout(){
  // Grouped layout is lane-driven; positions come from trgFlowGroupedLayout.
  // Reset saved positions so nodes are re-placed on next redraw, then re-center.
  Object.keys(trgFlow.pos||{}).forEach(k=>{ delete trgFlow.pos[k]; });
  trgFlow.laneOff={}; trgFlow.subOff={};
  trgFlow.hasCentered=false; trgFlowSave(); renderRight();
}
const TRG_NODE_W=204, TRG_NODE_H=106, TRG_COL=276, TRG_ROW=136, TRG_PAD=70;
function trgFlowEdgePath(f,t){
  const x1=f.x+TRG_NODE_W, y1=f.y+TRG_NODE_H/2, x2=t.x, y2=t.y+TRG_NODE_H/2;
  return `M ${x1},${y1} C ${x1+90},${y1} ${x2-90},${y2} ${x2},${y2}`;
}
function trgFlowMarker(svg,id,fill){
  const m=document.createElementNS('http://www.w3.org/2000/svg','marker');
  m.setAttribute('id',id); m.setAttribute('markerWidth','9'); m.setAttribute('markerHeight','9'); m.setAttribute('refX','7'); m.setAttribute('refY','4'); m.setAttribute('orient','auto-start-reverse');
  const p=document.createElementNS('http://www.w3.org/2000/svg','path'); p.setAttribute('d','M0,0 L0,8 L8,4 Z'); p.setAttribute('fill',fill); m.appendChild(p); svg.querySelector('defs').appendChild(m);
}
function trgFlowSVG(stage,nodes,edges){
  const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
  svg.className='trgflow-svg';
  svg.style.cssText='position:absolute;left:0;top:0;width:100%;height:100%;overflow:visible;display:block;background:var(--board);';
  const defs=document.createElementNS('http://www.w3.org/2000/svg','defs');
  svg.appendChild(defs);
  trgFlowMarker(svg,'flowArrowChain','#1f6feb'); trgFlowMarker(svg,'flowArrowVar','#6d6152'); trgFlowMarker(svg,'flowArrowObj','#8a6d1f');
  const content=document.createElementNS('http://www.w3.org/2000/svg','g');
  content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`);
  svg.appendChild(content);
  edges.forEach(e=>{ const f=nodes.find(n=>n.id===e.from), t=nodes.find(n=>n.id===e.to); if(!f||!t) return; const path=document.createElementNS('http://www.w3.org/2000/svg','path'); path.setAttribute('d',trgFlowEdgePath(f,t)); path.setAttribute('fill','none'); path.setAttribute('stroke',TRG_EDGE_COLOR[e.type]||'#6d6152'); path.setAttribute('stroke-width',2.2); path.setAttribute('marker-end','url(#flowArrow'+(e.type==='var'?'Var':e.type==='obj'?'Obj':'Chain')+')'); if(e.type==='var') path.setAttribute('stroke-dasharray','6,4'); if(e.type==='obj') path.setAttribute('stroke-dasharray','2,2'); path.setAttribute('class','trgflow-edge'); path.setAttribute('data-from',e.from); path.setAttribute('data-to',e.to); const title=document.createElementNS('http://www.w3.org/2000/svg','title'); title.textContent=e.label; path.appendChild(title); content.appendChild(path); });
  nodes.forEach(n=>{
    const g=document.createElementNS('http://www.w3.org/2000/svg','g');
    g.setAttribute('class','trgflow-node'+(trgFlow.sel===n.id?' sel':''));
    g.setAttribute('data-tfid',n.id);
    g.setAttribute('transform',`translate(${n.x},${n.y})`);
    g.style.cursor='pointer';
    if(n.type==='objective'){
      // Objective node: smaller, rounded rect, different styling
      const rect=document.createElementNS('http://www.w3.org/2000/svg','rect');
      rect.setAttribute('width',TRG_NODE_W-40);
      rect.setAttribute('height',TRG_NODE_H-30);
      rect.setAttribute('rx',10);
      rect.setAttribute('fill','var(--panel2)');
      rect.setAttribute('stroke',trgFlowNodeColor(n.t));
      rect.setAttribute('stroke-width',trgFlow.sel===n.id?'2.5':'1.2');
      g.appendChild(rect);
      const name=String(n.t.name||T('unnamed'));
      const disp=name.length>28?name.slice(0,25)+'…':name;
      const t1=document.createElementNS('http://www.w3.org/2000/svg','text');
      t1.setAttribute('x',(TRG_NODE_W-40)/2);
      t1.setAttribute('y',(TRG_NODE_H-30)/2-4);
      t1.setAttribute('fill','var(--text)');
      t1.setAttribute('font-weight','700');
      t1.setAttribute('font-size','11');
      t1.setAttribute('text-anchor','middle');
      t1.textContent=disp;
      t1.setAttribute('title',name);
      g.appendChild(t1);
      const cat=document.createElementNS('http://www.w3.org/2000/svg','text');
      cat.setAttribute('x',(TRG_NODE_W-40)/2);
      cat.setAttribute('y',(TRG_NODE_H-30)/2+10);
      cat.setAttribute('fill','var(--dim)');
      cat.setAttribute('font-size','9');
      cat.setAttribute('text-anchor','middle');
      cat.textContent=n.t.list+':'+(n.oi+1);
      g.appendChild(cat);
      content.appendChild(g);
    } else {
      // Trigger node (existing behavior)
      const rect=document.createElementNS('http://www.w3.org/2000/svg','rect');
      rect.setAttribute('width',TRG_NODE_W);
      rect.setAttribute('height',TRG_NODE_H);
      rect.setAttribute('rx',8);
      rect.setAttribute('fill','var(--panel2)');
      rect.setAttribute('stroke',trgFlowNodeColor(n.t));
      rect.setAttribute('stroke-width',trgFlow.sel===n.id?'2.5':'1.2');
      g.appendChild(rect);
      const name=String(n.t.name||T('unnamed'));
      const disp=name.length>36?name.slice(0,33)+'…':name;
      const t1=document.createElementNS('http://www.w3.org/2000/svg','text');
      t1.setAttribute('x',12);
      t1.setAttribute('y',24);
      t1.setAttribute('fill','var(--text)');
      t1.setAttribute('font-weight','700');
      t1.setAttribute('font-size','13');
      t1.textContent=disp;
      t1.setAttribute('title',name);
      g.appendChild(t1);
      const ev=evById[n.t.event?.id];
      const evLab=ev?fraseDe(ev,n.t.event.params||{}):T('noEvent');
      const t2=document.createElementNS('http://www.w3.org/2000/svg','text');
      t2.setAttribute('x',12);
      t2.setAttribute('y',44);
      t2.setAttribute('fill','var(--dim)');
      t2.setAttribute('font-size','10.5');
      t2.textContent=evLab.length>42?evLab.slice(0,39)+'…':evLab;
      g.appendChild(t2);
      const ac=n.t.actions||[];
      const t3=document.createElementNS('http://www.w3.org/2000/svg','text');
      t3.setAttribute('x',12);
      t3.setAttribute('y',60);
      t3.setAttribute('fill','var(--dim)');
      t3.setAttribute('font-size','10.5');
      t3.textContent=T('actionCount',ac.length)+(n.t.once?' · '+T('onceOnly'):'');
      g.appendChild(t3);
      if(n.t.once){
        const c=document.createElementNS('http://www.w3.org/2000/svg','circle');
        c.setAttribute('cx',TRG_NODE_W-20);
        c.setAttribute('cy',18);
        c.setAttribute('r',7);
        c.setAttribute('fill','var(--torch)');
        g.appendChild(c);
      }
      content.appendChild(g);
    }
  });
  return svg;
}
/* Saved node and group positions belong to one map. Switch them when the loaded map changes. */
function trgFlowMapKey(snap){
  const str=snap.objectives.map(function(o){ return o.id+'|'+o.text; }).join('#')+'@'+snap.triggers.map(function(t){ return t.id; }).join(',');
  let h=0; for(let i=0;i<str.length;i++){ h=(h*31+str.charCodeAt(i))|0; }
  return 'm'+(h>>>0).toString(36);
}
function trgFlowActivateMap(snap){
  const key=trgFlowMapKey(snap);
  if(trgFlow.mapKey===key) return;
  trgFlow.maps=trgFlow.maps||{};
  if(trgFlow.mapKey){ trgFlow.maps[trgFlow.mapKey]={pos:trgFlow.pos||{}, laneOff:trgFlow.laneOff||{}, subOff:trgFlow.subOff||{}}; }
  const m=trgFlow.maps[key]||{pos:{},laneOff:{},subOff:{}};
  trgFlow.pos=m.pos; trgFlow.laneOff=m.laneOff; trgFlow.subOff=m.subOff; trgFlow.mapKey=key;
}
function trgFlowOffset(type,key){
  const b=(type==='lane'?trgFlow.laneOff:trgFlow.subOff)||{};
  const base=b[key]||{dx:0,dy:0};
  const pv=trgFlow._preview;
  if(pv && pv.type===type && pv.key===key) return {dx:base.dx+pv.dx, dy:base.dy+pv.dy};
  return base;
}
function trgFlowApplyGroupMove(G, dx, dy){
  const L=trgFlow.layout;
  trgFlow.laneOff=trgFlow.laneOff||{}; trgFlow.subOff=trgFlow.subOff||{};
  const bucket = G.type==='lane' ? trgFlow.laneOff : trgFlow.subOff;
  const cur=bucket[G.key]||{dx:0,dy:0};
  bucket[G.key]={dx:Math.round(cur.dx+dx), dy:Math.round(cur.dy+dy)};
  let ids=[];
  if(L && G.type==='lane'){ const fr=L.frames.get(G.key); ids=fr?fr.cardIds:[]; }
  else if(L && G.type==='gbox'){ ids=(L.groupIds&&L.groupIds.get(G.key))||[]; }
  else if(L){ L.subOf.forEach(function(k,id){ if(k===G.key) ids.push(id); }); }
  ids.forEach(function(id){ delete trgFlow.pos[id]; });
  trgFlowSave();
}
function trgFlowCurve(x1,y1,x2,y2,bulge){
  const dx=Math.max(40,Math.abs(x2-x1)*0.5), b=bulge||0;
  return `M ${x1},${y1} C ${x1+dx},${y1-b} ${x2-dx},${y2-b} ${x2},${y2}`;
}
/* group-to-group arrows: arch upward when the two ends are level, so they curve too */
function trgFlowGroupBulge(y1,y2){ return Math.abs(y2-y1)<40 ? 70 : 0; }
function trgFlowSvgPt(svg,ev){ const pt=svg.createSVGPoint(); pt.x=ev.clientX; pt.y=ev.clientY; return pt.matrixTransform(svg.getScreenCTM().inverse()); }
function trgFlowDetail(el,idx){
  const t=state.triggers[idx]; if(!t) return;
  const ev=evById[t.event?.id];
  const conds=t.conditions||[], acts=t.actions||[];
  let h=`
  <div style="padding:6px 10px;border-bottom:1px solid var(--edge);display:flex;align-items:center;justify-content:space-between;background:var(--panel2);">
    <h3 style="margin:0;font-size:14px;">${esc(t.name||T('unnamed'))}</h3>
    <button class="sm" id="tfDel">${T('sDelete')}</button>
  </div>
  <div style="padding:8px 10px;">
    <div class="field" style="margin-bottom:8px;"><label style="display:block;font-size:11px;color:var(--dim);margin-bottom:3px;">${T('trgName')}</label><input data-pk="trg|${idx}|name" value="${esc(t.name||'')}" style="width:100%;box-sizing:border-box;"></div>
    <label class="chk" style="margin-bottom:8px;display:block;"><input type="checkbox" data-pk="trg|${idx}|once" ${t.once?'checked':''}> ${T('trgOnce')}</label>
    <div class="slbl" style="margin-top:6px;">${T('when')}</div>
    <div class="objtext" style="margin:4px 0 8px;">${ev?fraseDe(ev,t.event.params||{}):esc(T('noEvent'))}</div>
    <button class="sm" data-tfev="${idx}" style="width:100%;">${T('change')}</button>
    <div class="slbl" style="margin-top:10px;">${T('onlyIf')}</div>
    ${conds.map((c,ci)=>{const d=cdById[c.id]; return `<div style="display:flex;gap:6px;align-items:center;margin:4px 0;border:1px solid var(--edge);border-radius:4px;padding:4px 6px;background:var(--panel);">${d?esc(L(d,'name')):esc(c.id)}${d&&d.params.length?`<div style="flex:1;">${d.params.map(p=>paramField(p,c.params,`trg|${idx}|cond|${ci}`)).join('')}</div>`:''}<button class="sm" data-tfcdel="${idx}|${ci}">✕</button></div>`;}).join('')||`<p class="empty" style="margin:6px 0;">${T('noConds')}</p>`}
    <button class="sm" data-tfcadd="${idx}" style="width:100%;margin-top:6px;">${T('sAddCond')}</button>
    <div class="slbl" style="margin-top:10px;">${T('then')}</div>
    ${acts.map((a,ai)=>{const d=acById[a.id]; return `<div style="display:flex;gap:6px;align-items:center;margin:4px 0;border:1px solid var(--edge);border-radius:4px;padding:4px 6px;background:var(--panel);"><div style="flex:1;"><strong style="font-size:11.5px;">${esc(d?L(d,'name'):a.id)}</strong>${d&&d.params.length?`<div style="font-size:10.5px;color:var(--dim);margin-top:3px;">${d.params.map(p=>paramField(p,a.params||(a.params={}),`trg|${idx}|act|${ai}`)).join('')}</div>`:''}</div><div style="display:flex;gap:4px;align-items:center;"><button class="sm" data-tfaup="${idx}|${ai}" ${ai===0?'disabled':''}>↑</button><button class="sm" data-tfadel="${idx}|${ai}">✕</button></div></div>`;}).join('')||`<p class="empty" style="margin:6px 0;">${T('noActions')}</p>`}
    <button class="sm" data-tfaadd="${idx}" style="width:100%;margin-top:6px;">${T('sAddStep')}</button>
    <div style="margin-top:10px;border-top:1px solid var(--edge);padding-top:8px;"><button class="primary sm" id="tfAdv" style="width:100%;">${TS('Actualizar','Update')}</button></div>
  </div>`;
  el.innerHTML=h;
  bindParams(el);
  el.querySelector('#tfDel').onclick=()=>{ cambio(()=>{ state.triggers.splice(idx,1); }); trgFlow.sel=null; renderRight(); };
  el.querySelector('[data-tfev]').onclick=()=>{ openEventPicker(idx); };
  el.querySelector('[data-tfcadd]').onclick=()=>{ openCondPicker(idx); };
  el.querySelector('[data-tfaadd]').onclick=()=>{ openActionPicker(idx); };
  el.querySelector('#tfAdv').onclick=()=>{ ponerModoTrg('advanced'); trgOpen=idx; renderRight(); };
  el.querySelectorAll('[data-tfcdel]').forEach(b=>{ b.onclick=()=>{ const [i,ci]=b.dataset.tfcdel.split('|').map(Number); cambio(()=>{ state.triggers[i].conditions.splice(ci,1); }); renderRight(); }; });
  el.querySelectorAll('[data-tfadel]').forEach(b=>{ b.onclick=()=>{ const [i,ai]=b.dataset.tfadel.split('|').map(Number); cambio(()=>{ state.triggers[i].actions.splice(ai,1); }); renderRight(); }; });
  el.querySelectorAll('[data-tfaup]').forEach(b=>{ b.onclick=()=>{ const [i,ai]=b.dataset.tfaup.split('|').map(Number); const A=state.triggers[i].actions; cambio(()=>{ [A[ai-1],A[ai]]=[A[ai],A[ai-1]]; }); renderRight(); }; });
}
function showObjectiveDetailInRightPanel(oi){
  const P=(state.objectives&&state.objectives.primary)||[];
  const o=P[oi]; if(!o) return;
  const rpanel=document.getElementById('rpanel'); if(!rpanel) return;
  // Quitar detalle previo si existe
  const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove();
  const detail=document.createElement('div');
  detail.className='trgflow-right-detail';
  detail.style.cssText='margin-top:10px;padding:10px;border:1px solid var(--edge);border-radius:6px;background:var(--panel2);overflow-y:auto;max-height:calc(100vh - 140px);box-sizing:border-box;';
  const helpPara=rpanel.querySelector('p.objtext');
  if(helpPara) helpPara.insertAdjacentElement('afterend',detail); else rpanel.appendChild(detail);
  const d=objById[o.id];
  detail.innerHTML=tarjetaObjetivo(o,oi,'odel')+(objectiveTargetStatusHTML(o)||'');
  detail.querySelector('[data-odel]')?.addEventListener('click',()=>{ P.splice(oi,1); detail.remove(); renderRight(); });
  detail.querySelectorAll('[data-otext]').forEach(inp=>inp.oninput=()=>{ o.text=inp.value; });
  detail.querySelectorAll('[data-ohid]').forEach(c=>c.onchange=()=>{ if(c.checked) o.hidden=true; else { delete o.hidden; delete o.mission; } showObjectiveDetailInRightPanel(oi); });
  detail.querySelectorAll('[data-omis]').forEach(inp=>inp.oninput=()=>{ const v=inp.value.trim(); if(v) o.mission=v; else delete o.mission; });
  bindParams(detail);
}

/* Remember which trigger is open, so the editor can be reopened after a picker closes. */
function reselectTrgFlow(){
  if(trgFlow.selIdx==null || !state.triggers[trgFlow.selIdx] || !document.getElementById('rpanel')) return false;
  if(trgFlow._redraw) trgFlow._redraw();
  showTriggerDetailInRightPanel(trgFlow.selIdx);
  return true;
}
function showTriggerDetailInRightPanel(idx){
  trgFlow.selIdx=idx;
  const t=state.triggers[idx]; if(!t) return;
  const rpanel=document.getElementById('rpanel'); if(!rpanel) return;
  // Quitar detalle previo si existe
  const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove();
  const detail=document.createElement('div');
  detail.className='trgflow-right-detail';
  detail.style.cssText='margin-top:10px;padding:10px;border:1px solid var(--edge);border-radius:6px;background:var(--panel2);overflow-y:auto;max-height:calc(100vh - 140px);box-sizing:border-box;';
  const helpPara=rpanel.querySelector('p.objtext');
  if(helpPara) helpPara.insertAdjacentElement('afterend',detail); else rpanel.appendChild(detail);
  trgFlowDetail(detail,idx);
  // Sobrescribir los botones que llaman a renderRight() para que refresquen el panel derecho
  const tfDel=detail.querySelector('#tfDel'); if(tfDel) tfDel.onclick=()=>{ cambio(()=>{ state.triggers.splice(idx,1); }); trgFlow.sel=null; detail.remove(); renderRight(); };
  /* Name: each keystroke updates the trigger; leaving the field saves it and refreshes the chart. */
  const nameIn=detail.querySelector('input[data-pk="trg|'+idx+'|name"]');
  if(nameIn){
    nameIn.oninput=()=>{ state.triggers[idx].name=nameIn.value; };
    nameIn.onchange=()=>{ cambio(()=>{ state.triggers[idx].name=nameIn.value; }); trgFlowRefresh(); };
  }
  /* Antes de que cualquier botón del editor (condiciones, pasos…) vuelva a dibujar el panel,
     el nombre escrito ya está guardado en el disparador. */
  detail.addEventListener('pointerdown',()=>{ if(nameIn && state.triggers[idx]) state.triggers[idx].name=nameIn.value; },true);
  /* Update: guarda lo escrito, refresca el nodo y se queda en la misma pantalla. */
  const tfAdv=detail.querySelector('#tfAdv'); if(tfAdv) tfAdv.onclick=()=>{
    const v=nameIn ? nameIn.value : null;
    cambio(()=>{ if(v!==null) state.triggers[idx].name=v; });
    trgFlowRefresh();
    showTriggerDetailInRightPanel(idx);
  };
  detail.querySelectorAll('[data-tfcdel]').forEach(b=>{ b.onclick=()=>{ const [i,ci]=b.dataset.tfcdel.split('|').map(Number); cambio(()=>{ state.triggers[i].conditions.splice(ci,1); }); showTriggerDetailInRightPanel(i); }; });
  detail.querySelectorAll('[data-tfadel]').forEach(b=>{ b.onclick=()=>{ const [i,ai]=b.dataset.tfadel.split('|').map(Number); cambio(()=>{ state.triggers[i].actions.splice(ai,1); }); showTriggerDetailInRightPanel(i); }; });
  detail.querySelectorAll('[data-tfaup]').forEach(b=>{ b.onclick=()=>{ const [i,ai]=b.dataset.tfaup.split('|').map(Number); const A=state.triggers[i].actions; cambio(()=>{ [A[ai-1],A[ai]]=[A[ai],A[ai-1]]; }); showTriggerDetailInRightPanel(i); }; });
  bindParams(detail);
}

function renderTriggersFlow(el){
  el.innerHTML='';
  el.innerHTML=`<h3>${T('triggers')} ${selectorModoTrg()}</h3><p class="objtext">${T('trgHelp')}</p>`;
  bindModoTrg(el);
  const lista=state.triggers;
  const wrap=document.createElement('div'); wrap.className='trgflow-wrap'; wrap.style.cssText='display:flex;height:100%;box-sizing:border-box;'; el.appendChild(wrap);
  const stage=document.createElement('div'); stage.className='trgflow-stage'; stage.style.cssText='flex:1;min-width:0;position:relative;overflow:hidden;background:var(--board);'; wrap.appendChild(stage);
  const toolbar=document.createElement('div'); toolbar.className='trgflow-toolbar'; toolbar.style.cssText='position:absolute;left:8px;top:8px;z-index:50;display:flex;gap:5px;flex-wrap:wrap;'; stage.appendChild(toolbar);
  const mkBtn=(label,cls,title)=>{ const b=document.createElement('button'); b.type='button'; b.className='sm '+cls; b.textContent=label; if(title) b.title=title; toolbar.appendChild(b); return b; };
  mkBtn(T('sFlow'),'trgflow-btn-autolayout','Auto-layout (ordenar por dependencias)');
  mkBtn('Reset view','trgflow-btn-reset','Centrar y ajustar zoom');
  mkBtn('+','trgflow-btn-zoomin','Acercar');
  mkBtn('−','trgflow-btn-zoomout','Alejar');
  mkBtn('+ '+T('newTrigger'),'trgflow-btn-add primary','Nuevo trigger');

  const hint=document.createElement('div'); hint.className='trgflow-hint';
  hint.style.cssText='position:absolute;left:8px;top:44px;z-index:50;font:11px sans-serif;color:var(--dim);background:var(--panel);padding:3px 8px;border-radius:4px;pointer-events:none;';
  hint.textContent=FL('Arrastra el fondo para desplazar · Ctrl + arrastrar un grupo para moverlo (⌘ en Mac)','Drag background to pan · Ctrl + drag a group to move it (⌘ on Mac)');
  stage.appendChild(hint);
  let svg=null;
  const redraw=()=>{ if(svg) svg.remove(); const snap=trgModel.build(state); const laneResult=trgModel.assignLanes(snap); const edgeResult=trgModel.buildEdges(snap); edgeResult.edges=edgeResult.edges.concat(trgModel.timerEdges(snap, laneResult)); trgModel.applyMerges(snap, laneResult, edgeResult); const clusterResult=trgModel.detectPuzzleClusters(snap); trgFlow.laneResult=laneResult; trgFlowActivateMap(snap);
    trgFlow.layout=trgFlowGroupedLayout(snap,laneResult,{edges:edgeResult.edges});
    trgFlowRenderStory(stage, snap, laneResult); svg=trgFlowGroupedSVG(snap,laneResult,trgFlowVisibleEdges(edgeResult.edges),clusterResult.clusters,{zoom:trgFlow.zoom,panX:trgFlow.panX,panY:trgFlow.panY,sel:trgFlow.sel,layout:trgFlow.layout}); stage.appendChild(svg); wireStage(svg); return svg; };
  trgFlow._redraw=function(){ svg=redraw(); };
  svg=redraw();

  if(!trgFlow._win){
    window.addEventListener('mousemove',ev=>{
      const svg=trgFlow.curSvg; if(!svg) return;
      const D=trgFlow._drag;
      if(D.groupDrag){
        const G=D.groupDrag;
        const gdx=(ev.clientX-G.sx)/trgFlow.zoom, gdy=(ev.clientY-G.sy)/trgFlow.zoom;
        if(Math.abs(gdx)+Math.abs(gdy)>3){
          trgFlow._preview={type:G.type,key:G.key,dx:gdx,dy:gdy};
          if(!D.raf) D.raf=requestAnimationFrame(function(){ D.raf=null; if(trgFlow._redraw) trgFlow._redraw(); });
        }
        return;
      }
      if(D.dragging&&D.dragNode){ D.moved=true; const pt=trgFlowSvgPt(svg,ev); const nx=(pt.x-trgFlow.panX)/trgFlow.zoom-D.dragOffX; const ny=(pt.y-trgFlow.panY)/trgFlow.zoom-D.dragOffY; D.dragNode.setAttribute('transform',`translate(${nx},${ny})`); return; }
      if(D.panning){ trgFlow.panX=D.panOrigX+(ev.clientX-D.panStartX); trgFlow.panY=D.panOrigY+(ev.clientY-D.panStartY); const content=trgFlow.curContent; if(content) content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); trgFlowSave(); }
    });
    window.addEventListener('mouseup',ev=>{
      const D=trgFlow._drag;
      if(D.groupDrag){
        const G=D.groupDrag; D.groupDrag=null; trgFlow._preview=null;
        const gdx=(ev.clientX-G.sx)/trgFlow.zoom, gdy=(ev.clientY-G.sy)/trgFlow.zoom;
        if(Math.abs(gdx)+Math.abs(gdy)>3){ trgFlowApplyGroupMove(G,gdx,gdy); if(trgFlow._redraw) trgFlow._redraw(); }
      }
      if(D.dragging){ D.dragging=false; trgFlow._nodePreview=null; if(D.dragNode){ const tr=D.dragNode.getAttribute('transform'); const inner=tr.slice(tr.indexOf('(')+1,tr.lastIndexOf(')')); const [mx,my]=inner.split(',').map(Number); const wasMoved=D.moved; if(inner&&wasMoved){ const id=D.dragNode.getAttribute('data-tfid'); trgFlow.pos[id]={x:mx,y:my}; trgFlowSave(); } D.dragNode=null; D.moved=false; if(wasMoved&&trgFlow._redraw) trgFlow._redraw(); } }
      D.panning=false;
    });
    trgFlow._win=true;
  }

  if(lista.length && !trgFlow.hasCentered){ trgFlowFitGrouped(stage,svg,trgFlow.laneResult,trgFlow.layout); }

  const setDetail=id=>{ if(id.indexOf('area:')===0) return; if(id.indexOf('obj:')===0){ const objId=id.slice(4).split('#')[0]; const P=(state.objectives&&state.objectives.primary)||[]; const oi=P.findIndex(o=>o.id===objId); if(oi>=0){ trgFlow.sel=null; sel={k:'objective',i:oi}; rtab='trg'; syncTabs(); const rpanel=document.getElementById('rpanel'); if(rpanel){ const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove(); } showObjectiveDetailInRightPanel(oi); } return; } trgFlow.sel=id; trgFlowSave(); const tIdx=state.triggers.findIndex(t=>t.id===id); if(tIdx<0) return; if(trgModo!=='flow'){ trgOpen=tIdx; rtab='trg'; syncTabs(); renderRight(); const card=document.querySelector('#rpanel [data-topen="'+tIdx+'"]'); if(card){ const c=card.closest('.card')||card; c.style.scrollMarginTop='70px'; c.scrollIntoView({block:'start',behavior:'smooth'}); } return; } showTriggerDetailInRightPanel(tIdx); };
  const clearDetail=()=>{ trgFlow.sel=null; trgFlowSave(); sel=null; rtab='sel'; syncTabs(); const rpanel=document.getElementById('rpanel'); if(rpanel){ const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove(); } renderRight(); };

  function wireStage(svg){
    trgFlow.curSvg=svg; trgFlow.curContent=svg.querySelector('g');
    const content=trgFlow.curContent;
    const D=trgFlow._drag;
    content.querySelectorAll('.trgflow-node').forEach(g=>{
      g.addEventListener('click',ev=>{ ev.stopPropagation(); setDetail(g.getAttribute('data-tfid')); });
    });
    svg.addEventListener('click',ev=>{ if(!ev.target.closest('.trgflow-node')&&!ev.target.closest('.trgflow-edge')) clearDetail(); });
    svg.addEventListener('wheel',ev=>{ ev.preventDefault(); const pt=trgFlowSvgPt(svg,ev); const old=trgFlow.zoom; let nz=old; if(ev.deltaY<0) nz=Math.min(3,old*1.1); else if(ev.deltaY>0) nz=Math.max(0.05,old/1.1); if(nz===old) return; trgFlow.zoom=nz; trgFlow.panX=pt.x-(pt.x-trgFlow.panX)/old*nz; trgFlow.panY=pt.y-(pt.y-trgFlow.panY)/old*nz; trgFlowSave(); content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); });
    svg.addEventListener('mousedown',ev=>{
      if(ev.button!==0) return;
      const node=ev.target.closest('.trgflow-node');
      if(node){ ev.stopPropagation(); D.dragging=true; D.moved=false; D.dragNode=node; const pt=trgFlowSvgPt(svg,ev); const tr=node.getAttribute('transform'); const inner=tr.slice(tr.indexOf('(')+1,tr.lastIndexOf(')')); const [mx,my]=inner.split(',').map(Number); D.dragOffX=(pt.x-trgFlow.panX)/trgFlow.zoom-mx; D.dragOffY=(pt.y-trgFlow.panY)/trgFlow.zoom-my; return; }
      const grp=ev.target.closest('[data-group]');
      if(grp && (ev.ctrlKey||ev.metaKey)){ D.groupDrag={type:grp.getAttribute('data-group'),key:grp.getAttribute('data-key'),sx:ev.clientX,sy:ev.clientY}; return; }
      D.panning=true; D.panStartX=ev.clientX; D.panStartY=ev.clientY; D.panOrigX=trgFlow.panX; D.panOrigY=trgFlow.panY;
    });
  }

  toolbar.querySelector('.trgflow-btn-autolayout').onclick=trgFlowAutoLayout;
  toolbar.querySelector('.trgflow-btn-reset').onclick=()=>{ if(svg && trgFlowFitGrouped(stage,svg,trgFlow.laneResult,trgFlow.layout)){ trgFlowSave(); } else { trgFlow.hasCentered=false; trgFlowSave(); redraw(); } };
  toolbar.querySelector('.trgflow-btn-zoomin').onclick=()=>{ trgFlow.zoom=Math.min(3,trgFlow.zoom*1.25); trgFlowSave(); svg.querySelector('g').setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); };
  toolbar.querySelector('.trgflow-btn-zoomout').onclick=()=>{ trgFlow.zoom=Math.max(0.05,trgFlow.zoom/1.25); trgFlowSave(); svg.querySelector('g').setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); };
  toolbar.querySelector('.trgflow-btn-add').onclick=()=>{ cambio(()=>state.triggers.push({id:'t'+Date.now().toString(36),name:T('newTrigger'),once:true,event:{id:'mapStart',params:{}},conditions:[],actions:[]})); trgFlow.sel=null; renderRight(); };

  if(lista.length===0){
    el.insertAdjacentHTML('beforeend','<p class="empty" style="margin:26px 10px;">'+T('noTriggers')+'</p>');
    wrap.style.display='none';
    return;
  }
  if(trgFlow.sel){
    detail.style.display='';
    stage.style.flex='1';
    const idx=state.triggers.findIndex(t=>t.id===trgFlow.sel);
    if(idx>=0) trgFlowDetail(detail,idx);
  }
}
/* Los valores de partida de un objetivo, acción o condición recién añadidos.
   Además del `def` del catálogo, se rellena solo **lo que no tiene elección**:
   si en el tablero hay un único cofre, «¿qué objeto?» no es una pregunta. Sin
   esto el editor pedía elegir entre una sola opción y, hasta hacerlo, sacaba un
   aviso de «falta rellenar» que parece un error del mapa y no lo es. */
function defParams(d){
  const o={};
  (d.params||[]).forEach(p=>{
    if(p.def!==undefined){ o[p.key]=p.def; return; }
    const unico=candidatoUnico(p.type);
    if(unico!==null) o[p.key]=unico;
  });
  return o;
}

/* El único candidato posible para un tipo de parámetro, o null si hay que elegir. */
/* Show Trigger Flow Chart in the center panel (main window) */
function showTriggerFlowInCenter(){
  // Show the trigger flow overlay in the main window
  const trgflowOverlay = document.getElementById('trgflowOverlay');
  if(trgflowOverlay){
    trgflowOverlay.style.display='block';
    // Render the trigger flow SVG into the overlay
    renderTriggerFlowSVG(trgflowOverlay);
  }
}

/* Render the Trigger Flow SVG into the given container (for main window) */
/* Basic hides the step-level detail and the connector kinds that only matter in advanced. */
function trgFlowVisibleEdges(edges){
  /* "while active" links are not drawn: secondary triggers are grouped in the objective's branch instead. */
  const live0=edges.filter(function(e){ return !/^while active/.test(e.label||''); });
  /* What a completing trigger unlocks is drawn from its objective, so the chain reads
     completer -> objective -> unlocked. */
  const compOf=new Map();
  live0.forEach(function(e){ if(e.type==='obj' && e.to.indexOf('obj:')===0 && e.from.indexOf('obj:')!==0) compOf.set(e.from, e.to); });
  const live=live0.map(function(e){
    if(e.type!=='obj' && compOf.has(e.from) && e.to.indexOf('obj:')!==0) return Object.assign({}, e, {from:compOf.get(e.from)});
    return e;
  });
  if(trgFlow.detail==='advanced') return live;
  return live.filter(function(e){ return e.type!=='jump' && !(e.type==='obj' && /^opens /.test(e.label||'')); });
}

/* Save the chart as a PNG, cropped to the chart's own bounds.
   CSS variables are resolved first so the colours survive. */
function trgFlowExportPng(svgEl){
  if(!svgEl) return;
  const g0=svgEl.querySelector('g'); if(!g0) return;
  const bb=g0.getBBox(), pad=24;
  const W=bb.width+2*pad, H=bb.height+2*pad;
  const clone=svgEl.cloneNode(true);
  clone.querySelector('g').removeAttribute('transform');
  clone.setAttribute('viewBox',[bb.x-pad,bb.y-pad,W,H].join(' '));
  clone.setAttribute('width',W); clone.setAttribute('height',H);
  const cs=getComputedStyle(document.documentElement);
  let xml=new XMLSerializer().serializeToString(clone);
  xml=xml.replace(/var\((--[\w-]+)\)/g,function(_,v){ return cs.getPropertyValue(v).trim()||'#000'; });
  const img=new Image();
  img.onload=function(){
    const scale=2, c=document.createElement('canvas'); c.width=W*scale; c.height=H*scale;
    const ctx=c.getContext('2d'); ctx.fillStyle=cs.getPropertyValue('--panel').trim()||'#fff'; ctx.fillRect(0,0,c.width,c.height);
    ctx.drawImage(img,0,0,c.width,c.height);
    c.toBlob(function(blob){
      const a=document.createElement('a'); a.href=URL.createObjectURL(blob); a.download='trigger-flow.png';
      document.body.appendChild(a); a.click(); a.remove();
    },'image/png');
  };
  img.src='data:image/svg+xml;charset=utf-8,'+encodeURIComponent(xml);
}

function renderTriggerFlowSVG(container){
  container.querySelectorAll('.trgflow-wrap').forEach(function(n){ n.remove(); });
  // Uses the shared module-level trgFlow state so layout, input handlers,
  // and persistence all operate on the same object.
  const wrap=document.createElement('div'); wrap.className='trgflow-wrap'; wrap.style.cssText='display:flex;height:100%;width:100%;box-sizing:border-box;'; container.appendChild(wrap);
  const stage=document.createElement('div'); stage.className='trgflow-stage'; stage.style.cssText='flex:1;min-width:0;position:relative;overflow:hidden;background:var(--board);'; wrap.appendChild(stage);
  const toolbar=document.createElement('div'); toolbar.className='trgflow-toolbar'; toolbar.style.cssText='position:absolute;left:8px;top:8px;z-index:50;display:flex;gap:5px;flex-wrap:wrap;'; stage.appendChild(toolbar);
  const mkBtn=(label,cls,title)=>{ const b=document.createElement('button'); b.type='button'; b.className='sm '+cls; b.textContent=label; if(title) b.title=title; toolbar.appendChild(b); return b; };
  const FLEN=(document.documentElement.lang||'es').toLowerCase().startsWith('en');
  const FL=(es,en)=>FLEN?en:es;
  mkBtn('Auto-layout','trgflow-btn-autolayout',FL('Ordenar por dependencias','Auto-layout (sort by dependencies)'));
  mkBtn(FL('Restablecer vista','Reset view'),'trgflow-btn-reset',FL('Centrar y ajustar zoom','Center and fit zoom'));
  mkBtn('+','trgflow-btn-zoomin',FL('Acercar','Zoom in'));
  mkBtn('-','trgflow-btn-zoomout',FL('Alejar','Zoom out'));
  const modeBtn=mkBtn(trgFlow.detail==='advanced'?FL('Modo: avanzado','Mode: advanced'):FL('Modo: básico','Mode: basic'),'trgflow-btn-mode',FL('Alternar entre básico y avanzado','Toggle basic and advanced'));
  mkBtn(FL('Exportar PNG','Export PNG'),'trgflow-btn-png',FL('Guardar el diagrama como imagen','Save the chart as an image'));
  mkBtn(FL('+ Nuevo trigger','+ New trigger'),'trgflow-btn-add primary',FL('Nuevo trigger','New trigger'));
  toolbar.querySelector('.trgflow-btn-add').onclick=()=>{ cambio(()=>state.triggers.push({id:'t'+Date.now().toString(36),name:T('newTrigger'),once:true,event:{id:'mapStart',params:{}},conditions:[],actions:[]})); trgFlow.sel=null; if(trgFlow._redraw){ trgFlow._redraw(); } renderRight(); };
  mkBtn(FL('× Cerrar','× Close'),'trgflow-btn-close',FL('Cerrar el diagrama de flujo','Close flow chart'));
  const hint=document.createElement('div'); hint.className='trgflow-hint';
  hint.style.cssText='position:absolute;left:8px;top:44px;z-index:50;font:11px sans-serif;color:var(--dim);background:var(--panel);padding:3px 8px;border-radius:4px;pointer-events:none;';
  hint.textContent=FL('Arrastra el fondo para desplazar · Ctrl + arrastrar un grupo para moverlo (⌘ en Mac)','Drag background to pan · Ctrl + drag a group to move it (⌘ on Mac)');
  stage.appendChild(hint);
  let svg=null;
  const redraw=()=>{ if(svg) svg.remove(); const snap=trgModel.build(state); const laneResult=trgModel.assignLanes(snap); const edgeResult=trgModel.buildEdges(snap); edgeResult.edges=edgeResult.edges.concat(trgModel.timerEdges(snap, laneResult)); trgModel.applyMerges(snap, laneResult, edgeResult); const clusterResult=trgModel.detectPuzzleClusters(snap); trgFlow.laneResult=laneResult; trgFlowActivateMap(snap);
    trgFlow.layout=trgFlowGroupedLayout(snap,laneResult,{edges:edgeResult.edges});
    trgFlowRenderStory(stage, snap, laneResult); svg=trgFlowGroupedSVG(snap,laneResult,trgFlowVisibleEdges(edgeResult.edges),clusterResult.clusters,{zoom:trgFlow.zoom,panX:trgFlow.panX,panY:trgFlow.panY,sel:trgFlow.sel,layout:trgFlow.layout}); stage.appendChild(svg); wireStage(svg); return svg; };
  trgFlow._redraw=function(){ svg=redraw(); };
  svg=redraw();
  if(!trgFlow._win){
    window.addEventListener('mousemove',ev=>{
      const svg=trgFlow.curSvg; if(!svg) return;
      const D=trgFlow._drag;
      if(D.groupDrag){
        const G=D.groupDrag;
        const gdx=(ev.clientX-G.sx)/trgFlow.zoom, gdy=(ev.clientY-G.sy)/trgFlow.zoom;
        if(Math.abs(gdx)+Math.abs(gdy)>3){
          trgFlow._preview={type:G.type,key:G.key,dx:gdx,dy:gdy};
          if(!D.raf) D.raf=requestAnimationFrame(function(){ D.raf=null; if(trgFlow._redraw) trgFlow._redraw(); });
        }
        return;
      }
      if(D.dragging&&D.dragNode){ D.moved=true;
        const pt=trgFlowSvgPt(svg,ev);
        const nx=(pt.x-trgFlow.panX)/trgFlow.zoom-D.dragOffX;
        const ny=(pt.y-trgFlow.panY)/trgFlow.zoom-D.dragOffY;
        D.dragNode.setAttribute('transform',`translate(${nx},${ny})`);
        trgFlow._nodePreview={id:D.dragNode.getAttribute('data-tfid'),x:nx,y:ny};
        if(!D.raf) D.raf=requestAnimationFrame(function(){ D.raf=null; if(trgFlow._redraw) trgFlow._redraw(); });
        return;
      }
      if(D.panning){ trgFlow.panX=D.panOrigX+(ev.clientX-D.panStartX); trgFlow.panY=D.panOrigY+(ev.clientY-D.panStartY); const content=trgFlow.curContent; if(content) content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); trgFlowSave(); }
    });
    window.addEventListener('mouseup',ev=>{
      const D=trgFlow._drag;
      if(D.groupDrag){
        const G=D.groupDrag; D.groupDrag=null; trgFlow._preview=null;
        const gdx=(ev.clientX-G.sx)/trgFlow.zoom, gdy=(ev.clientY-G.sy)/trgFlow.zoom;
        if(Math.abs(gdx)+Math.abs(gdy)>3){ trgFlowApplyGroupMove(G,gdx,gdy); if(trgFlow._redraw) trgFlow._redraw(); }
      }
      if(D.dragging){ D.dragging=false; trgFlow._nodePreview=null; if(D.dragNode){ const tr=D.dragNode.getAttribute('transform'); const inner=tr.slice(tr.indexOf('(')+1,tr.lastIndexOf(')')); const [mx,my]=inner.split(',').map(Number); const wasMoved=D.moved; if(inner&&wasMoved){ const id=D.dragNode.getAttribute('data-tfid'); trgFlow.pos[id]={x:mx,y:my}; trgFlowSave(); } D.dragNode=null; D.moved=false; if(wasMoved&&trgFlow._redraw) trgFlow._redraw(); } }
      D.panning=false;
    });
    trgFlow._win=true;
  }
  const lista=state.triggers;
  if(lista.length && !trgFlow.hasCentered){ trgFlowFitGrouped(stage,svg,trgFlow.laneResult,trgFlow.layout); }
  const setDetail=id=>{ if(id.indexOf('area:')===0) return; if(id.indexOf('obj:')===0){ const objId=id.slice(4).split('#')[0]; const P=(state.objectives&&state.objectives.primary)||[]; const oi=P.findIndex(o=>o.id===objId); if(oi>=0){ trgFlow.sel=null; sel={k:'objective',i:oi}; renderTriggerFlowSVG(container); rtab='trg'; syncTabs(); const rpanel=document.getElementById('rpanel'); if(rpanel){ const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove(); } showObjectiveDetailInRightPanel(oi); } return; } trgFlow.sel=id; trgFlowSave(); renderTriggerFlowSVG(container); const tIdx=state.triggers.findIndex(t=>t.id===id); if(tIdx<0) return; if(trgModo!=='flow'){ trgOpen=tIdx; rtab='trg'; syncTabs(); renderRight(); const card=document.querySelector('#rpanel [data-topen="'+tIdx+'"]'); if(card){ const c=card.closest('.card')||card; c.style.scrollMarginTop='70px'; c.scrollIntoView({block:'start',behavior:'smooth'}); } return; } showTriggerDetailInRightPanel(tIdx); };
  const clearDetail=()=>{ if(trgFlow.sel==null) return; trgFlow.sel=null; trgFlowSave(); const rpanel=document.getElementById('rpanel'); if(rpanel){ const old=rpanel.querySelector('.trgflow-right-detail'); if(old) old.remove(); } renderTriggerFlowSVG(container); };
  function wireStage(svg){
    trgFlow.curSvg=svg; trgFlow.curContent=svg.querySelector('g');
    const content=trgFlow.curContent;
    const D=trgFlow._drag;
    content.querySelectorAll('.trgflow-node').forEach(g=>{
      g.addEventListener('click',ev=>{
        ev.stopPropagation(); setDetail(g.getAttribute('data-tfid'));
      });
    });
    svg.addEventListener('click',ev=>{
      /* Un clic en el fondo (p. ej. al terminar de arrastrar para mover el diagrama) no quita el editor. */
    });
    svg.addEventListener('wheel',ev=>{
      ev.preventDefault(); const pt=trgFlowSvgPt(svg,ev); const old=trgFlow.zoom; let nz=old; if(ev.deltaY<0) nz=Math.min(3,old*1.1); else if(ev.deltaY>0) nz=Math.max(0.05,old/1.1); if(nz===old) return; trgFlow.zoom=nz; trgFlow.panX=pt.x-(pt.x-trgFlow.panX)/old*nz; trgFlow.panY=pt.y-(pt.y-trgFlow.panY)/old*nz; trgFlowSave(); content.setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); });
    svg.addEventListener('mousedown',ev=>{
      if(ev.button!==0) return;
      const node=ev.target.closest('.trgflow-node');
      if(node){ ev.stopPropagation(); D.dragging=true; D.moved=false; D.dragNode=node; const pt=trgFlowSvgPt(svg,ev); const tr=node.getAttribute('transform'); const inner=tr.slice(tr.indexOf('(')+1,tr.lastIndexOf(')')); const [mx,my]=inner.split(',').map(Number); D.dragOffX=(pt.x-trgFlow.panX)/trgFlow.zoom-mx; D.dragOffY=(pt.y-trgFlow.panY)/trgFlow.zoom-my; return; }
      const grp=ev.target.closest('[data-group]');
      if(grp && (ev.ctrlKey||ev.metaKey)){ D.groupDrag={type:grp.getAttribute('data-group'),key:grp.getAttribute('data-key'),sx:ev.clientX,sy:ev.clientY}; return; }
      D.panning=true; D.panStartX=ev.clientX; D.panStartY=ev.clientY; D.panOrigX=trgFlow.panX; D.panOrigY=trgFlow.panY;
    });
  }
  toolbar.querySelector('.trgflow-btn-autolayout').onclick=trgFlowAutoLayout;
  toolbar.querySelector('.trgflow-btn-reset').onclick=()=>{ if(svg && trgFlowFitGrouped(stage,svg,trgFlow.laneResult,trgFlow.layout)){ trgFlowSave(); } else { trgFlow.hasCentered=false; trgFlowSave(); redraw(); } };
  toolbar.querySelector('.trgflow-btn-zoomin').onclick=()=>{ trgFlow.zoom=Math.min(3,trgFlow.zoom*1.25); trgFlowSave(); svg.querySelector('g').setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); };
  toolbar.querySelector('.trgflow-btn-zoomout').onclick=()=>{ trgFlow.zoom=Math.max(0.05,trgFlow.zoom/1.25); trgFlowSave(); svg.querySelector('g').setAttribute('transform',`translate(${trgFlow.panX},${trgFlow.panY}) scale(${trgFlow.zoom})`); };
  toolbar.querySelector('.trgflow-btn-mode').onclick=()=>{ trgFlow.detail = trgFlow.detail==='advanced' ? 'basic' : 'advanced'; modeBtn.textContent = trgFlow.detail==='advanced' ? FL('Modo: avanzado','Mode: advanced') : FL('Modo: básico','Mode: basic'); trgFlowSave(); redraw(); };
  toolbar.querySelector('.trgflow-btn-png').onclick=()=>trgFlowExportPng(svg);
  toolbar.querySelector('.trgflow-btn-close').onclick=()=>{ trgflowOverlay.style.display='none'; showRightPanel(); trgModo='simple'; guardado.poner('descentforge.trgModo','simple'); renderRight(); };
  if(lista.length===0){
    wrap.style.display='flex';
    // Keep toolbar (with close button) visible, show empty message
    const svg=stage.querySelector('svg');
    if(svg) svg.remove();
    const existingEmpty=stage.querySelector('.empty');
    if(existingEmpty) existingEmpty.remove();
    const emptyMsg=document.createElement('p');
    emptyMsg.className='empty';
    emptyMsg.style.cssText='margin-top:56px;margin-bottom:10px;';
    emptyMsg.textContent='No triggers';
    stage.appendChild(emptyMsg);
    return;
  }
  /* El resaltado del nodo lo pone trgFlow.sel en el dibujo; el detalle sale en el panel derecho. */
}
