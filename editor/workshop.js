// Workshop: edits the campaign's custom weapon parts, trinkets and custom enemies
// (camp.customWeaponParts / camp.customTrinkets / camp.customEnemies).
// Weapon and trinket edits happen in a popup here. Enemy edits use the Forge's own
// enemy editor, so every field is available exactly as in the Forge.
window.DescentForgeWorkshop = (function () {
  let tab = 'weapons';
  let popup = null; // { key, tab, draft, hasBase, hasUp }

  // ---- language ----
  function isEN() { return (document.documentElement.lang || '').toLowerCase().startsWith('en'); }
  function T(es, en) { return isEN() ? en : es; }
  function pick(p, field) {
    if (!p) return '';
    return isEN() ? (p[field + '_en'] || p[field] || '') : (p[field] || p[field + '_en'] || '');
  }

  // ---- data ----
  function getCamp() {
    if (typeof camp === 'undefined' || !camp) return null;
    if (!Array.isArray(camp.customWeaponParts)) camp.customWeaponParts = [];
    if (!Array.isArray(camp.customTrinkets)) camp.customTrinkets = [];
    if (!Array.isArray(camp.customEnemies)) camp.customEnemies = [];
    return camp;
  }
  function listFor(t) {
    const c = getCamp();
    if (!c) return [];
    return t === 'weapons' ? c.customWeaponParts : c.customTrinkets;
  }
  function isUp(id) { return /_UPGRADED$|_PLUS$/i.test(String(id)); }
  function pairKey(id) { return String(id).replace(/_UPGRADED$|_PLUS$/i, ''); }
  function groups(t) {
    const map = {};
    listFor(t).forEach(function (p) {
      const k = pairKey(p.id);
      const g = map[k] || (map[k] = { key: k, base: null, up: null });
      if (isUp(p.id)) g.up = p; else g.base = p;
    });
    return Object.keys(map).sort().map(function (k) { return map[k]; });
  }
  function findGroup(t, key) {
    return groups(t).find(function (g) { return g.key === key; }) || null;
  }
  function enemies() { const c = getCamp(); return c ? c.customEnemies : []; }
  function findEnemy(id) { return enemies().find(function (e) { return e.id === id; }) || null; }
  function imgSrc(p, t) {
    return '../img/' + (t === 'weapons' ? 'weapon' : 'trinket') + '/' +
      (p.imageId || pairKey(p.id)) + '.png';
  }
  function esc(s) {
    return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/</g, '&lt;')
      .replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  }
  function changed() {
    if (typeof window.__forgeSyncCustoms === 'function') window.__forgeSyncCustoms();
    if (typeof window.__forgeRefresh === 'function') window.__forgeRefresh();
    if (typeof window.DescentForgeCampChanged === 'function') window.DescentForgeCampChanged();
  }

  // ---- grid cards ----
  function itemCard(t, g) {
    const head = g.base || g.up;
    const meta = t === 'weapons' ? esc((head.class || '') + ' · ' + (head.slot || '')) : T('Abalorio', 'Trinket');
    const parts = (g.base ? T('Básico', 'Base') : '') + (g.base && g.up ? ' + ' : '') +
      (g.up ? T('Mejorado', 'Upgraded') : '');
    return '<div style="border:1px solid var(--edge);background:var(--panel2);border-radius:6px;padding:8px;' +
      'display:flex;flex-direction:column;gap:6px;align-items:center;text-align:center;">' +
      '<img src="' + imgSrc(head, t) + '" onerror="this.style.display=\'none\'" ' +
      'style="width:72px;height:72px;object-fit:contain;background:var(--ink);border-radius:4px;">' +
      '<div style="font-size:12px;">' + esc(pick(head, 'name') || g.key) + '</div>' +
      '<div style="font-size:10px;color:var(--dim);">' + meta + '</div>' +
      '<div style="font-size:10px;color:var(--dim);">' + parts + '</div>' +
      '<button data-wsedit="' + esc(g.key) + '" style="background:var(--torch);color:var(--ink);border:0;' +
      'border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Editar', 'Edit') + '</button>' +
      '</div>';
  }

  function enemyPortrait(e) {
    try {
      if (typeof window.__forgeEnemyPortrait === 'function') return window.__forgeEnemyPortrait(e.id) || '';
    } catch (err) { /* fall through */ }
    return '';
  }
  function baseEnemyName(e) {
    const b = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies))
      ? DATA.enemies.find(function (x) { return x.id === e.base; }) : null;
    return b ? pick(b, 'name') : (e.base || '');
  }
  function enemyCard(e) {
    const src = enemyPortrait(e);
    return '<div style="border:1px solid var(--edge);background:var(--panel2);border-radius:6px;padding:8px;' +
      'display:flex;flex-direction:column;gap:6px;align-items:center;text-align:center;">' +
      '<img src="' + esc(src) + '" onerror="this.style.display=\'none\'" ' +
      'style="width:72px;height:72px;object-fit:contain;background:var(--ink);border-radius:4px;">' +
      '<div style="font-size:12px;">' + esc(pick(e, 'name') || e.id) + '</div>' +
      '<div style="font-size:10px;color:var(--dim);">' + esc(baseEnemyName(e)) + '</div>' +
      '<div style="display:flex;gap:6px;">' +
      '<button data-wsabil="' + esc(e.id) + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);' +
      'border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Habilidades', 'Abilities') + '</button>' +
      '<button data-wsenemy="' + esc(e.id) + '" style="background:var(--torch);color:var(--ink);border:0;' +
      'border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Editar', 'Edit') + '</button>' +
      '<button data-wsenemydel="' + esc(e.id) + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);' +
      'border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Eliminar', 'Delete') + '</button>' +
      '</div></div>';
  }

  // ---- custom materials (camp.customMaterials; quantities are set in the Forge's Party page) ----
  function mats() { const c = getCamp(); if (!c) return []; if (!Array.isArray(c.customMaterials)) c.customMaterials = []; return c.customMaterials; }
  function matCard(m, i) {
    const inp = 'style="width:100%;padding:4px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);box-sizing:border-box;"';
    return '<div style="padding:10px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;">' +
      '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;"><b>' + esc(m.id) + '</b>' +
      '<button data-wmdel="' + i + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Eliminar', 'Delete') + '</button></div>' +
      '<label>' + T('Nombre', 'Name') + '<br><input data-wmi="' + i + '" value="' + esc(m.name || '') + '" ' + inp + '></label>' +
      '</div>';
  }
  function bindMatCards(main) {
    main.querySelectorAll('[data-wmi]').forEach(function (el) {
      el.addEventListener('change', function () {
        const m = mats()[+el.getAttribute('data-wmi')];
        if (!m) return;
        m.name = el.value;
        changed();
      });
    });
    main.querySelectorAll('[data-wmdel]').forEach(function (b) {
      b.addEventListener('click', function () {
        mats().splice(+b.getAttribute('data-wmdel'), 1);
        changed();
        render();
      });
    });
  }

  // ---- custom feats (camp.customFeats; edited here and in the Forge's Custom Feats page) ----
  function feats() { const c = getCamp(); if (!c) return []; if (!Array.isArray(c.customFeats)) c.customFeats = []; return c.customFeats; }
  function heroList() {
    return (typeof HERO_ORDER !== 'undefined' && Array.isArray(HERO_ORDER)) ? HERO_ORDER
      : ['HERO_BRYNN', 'HERO_SYRUS', 'HERO_GALADEN', 'HERO_VAERIX', 'HERO_KEHLI', 'HERO_CHANCE'];
  }
  function heroLabel(h) { return String(h || '').replace(/^HERO_/, '').charAt(0) + String(h || '').replace(/^HERO_/, '').slice(1).toLowerCase(); }
  function rewardOptions() {
    if (typeof window.__forgeFeatRewards === 'function') return window.__forgeFeatRewards();
    const set = {};
    ((typeof DATA !== 'undefined' && DATA && DATA.recipes) || []).forEach(function (r) { const n = r.name_en || r.name; if (n) set[n] = true; });
    feats().forEach(function (f) { if (f.reward) set[f.reward] = true; });
    return Object.keys(set).sort();
  }
  function featCard(f, i) {
    const heroOpts = heroList().map(function (h) {
      return '<option value="' + h + '"' + (h === f.hero ? ' selected' : '') + '>' + esc(heroLabel(h)) + '</option>';
    }).join('');
    const actOpts = [1, 2].map(function (a) {
      return '<option value="' + a + '"' + ((f.act || 1) === a ? ' selected' : '') + '>Act ' + a + '</option>';
    }).join('');
    let rewardOpts;
    if (typeof window.__forgeFeatRewardGroups === 'function') {
      rewardOpts = '<option value="">' + T('(ninguna)', '(none)') + '</option>' + window.__forgeFeatRewardGroups().map(function (g) {
        return '<optgroup label="' + esc(g.label) + '">' + g.items.map(function (r) {
          return '<option value="' + esc(r.id) + '"' + (r.id === f.reward ? ' selected' : '') + '>' + esc(r.label) + '</option>';
        }).join('') + '</optgroup>';
      }).join('');
    } else {
      const rewards = rewardOptions();
      if (f.reward && rewards.indexOf(f.reward) < 0) rewards.push(f.reward);
      rewardOpts = '<option value="">' + T('(ninguna)', '(none)') + '</option>' + rewards.map(function (r) {
        return '<option value="' + esc(r) + '"' + (r === f.reward ? ' selected' : '') + '>' + esc(r) + '</option>';
      }).join('');
    }
    const inp = 'style="width:100%;padding:4px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);box-sizing:border-box;"';
    return '<div style="padding:10px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;">' +
      '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;"><b>' + esc(f.id) + '</b>' +
      '<button data-wfdel="' + i + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + T('Eliminar', 'Delete') + '</button></div>' +
      '<div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:8px;">' +
      '<label>' + T('Nombre', 'Name') + '<br><input data-wfi="' + i + '" data-wff="name" value="' + esc(f.name || '') + '" ' + inp + '></label>' +
      '<label>' + T('Héroe', 'Hero') + '<br><select data-wfi="' + i + '" data-wff="hero" data-wfsel="1" ' + inp + '>' + heroOpts + '</select></label>' +
      '<label>Act<br><select data-wfi="' + i + '" data-wff="act" data-wfsel="1" ' + inp + '>' + actOpts + '</select></label>' +
      '<label>' + T('Requisito', 'Requirement') + '<br><input data-wfi="' + i + '" data-wff="requirement" value="' + esc(f.requirement || '') + '" ' + inp + '></label>' +
      '<label>' + T('Objetivo', 'Target') + '<br><input type="number" min="1" data-wfi="' + i + '" data-wff="target" value="' + esc(f.target || 1) + '" ' + inp + '></label>' +
      '<label>' + T('Recompensa', 'Reward') + '<br><select data-wfi="' + i + '" data-wff="reward" data-wfsel="1" ' + inp + '>' + rewardOpts + '</select></label>' +
      (typeof window.__forgeRewardNote === 'function' && window.__forgeRewardNote(f, f.reward)
        ? '<div style="grid-column:1/-1;color:var(--torch);font-size:12px;">' + esc(window.__forgeRewardNote(f, f.reward)) + '</div>' : '') +
      '</div></div>';
  }
  function bindFeatCards(main) {
    main.querySelectorAll('[data-wfi]').forEach(function (el) {
      el.addEventListener('change', function () {
        const f = feats()[+el.getAttribute('data-wfi')];
        if (!f) return;
        const key = el.getAttribute('data-wff');
        if (key === 'reward' && typeof window.__forgeSetFeatReward === 'function') {
          const err = window.__forgeSetFeatReward(f, el.value);
          if (err) alert(err);
          changed();
          render();
          return;
        }
        f[key] = (key === 'target' || key === 'act') ? (+el.value || 1) : el.value;
        changed();
        if (el.getAttribute('data-wfsel')) render();
      });
    });
    main.querySelectorAll('[data-wfdel]').forEach(function (b) {
      b.addEventListener('click', function () {
        const idx = +b.getAttribute('data-wfdel');
        const cur = feats()[idx];
        if (cur && typeof window.__forgeSetFeatReward === 'function') window.__forgeSetFeatReward(cur, '');
        feats().splice(idx, 1);
        changed();
        render();
      });
    });
  }

  function render() {
    const main = document.getElementById('workshopMainContent');
    if (!main) return;
    if (!getCamp()) {
      main.innerHTML = '<p style="padding:20px;text-align:center;color:#666;">' +
        T('No hay campaña cargada.', 'No campaign loaded.') + '</p>';
      return;
    }
    const tabBtn = function (k, label) {
      const on = tab === k;
      return '<button data-wstab="' + k + '" style="margin:2px 4px;padding:6px 12px;' +
        'border:1px solid var(--edge);background:' + (on ? 'var(--torch)' : 'var(--panel)') + ';' +
        'color:' + (on ? 'var(--ink)' : 'var(--text)') + ';border-radius:4px;cursor:pointer;">' + label + '</button>';
    };

    if (tab === 'materials') {
      const list = mats();
      main.innerHTML =
        '<h2 style="margin:0 0 8px 0;">' + T('Catálogo personalizado', 'Custom Catalog') + '</h2>' +
        tabBtn('weapons', T('Piezas de arma', 'Weapon Parts')) +
        tabBtn('trinkets', T('Abalorios', 'Trinkets')) +
        tabBtn('enemies', T('Enemigos', 'Enemies')) +
        tabBtn('feats', T('Proezas', 'Feats')) +
        tabBtn('materials', T('Materiales', 'Materials')) +
        '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:10px;margin-top:10px;">' +
        (list.length ? list.map(matCard).join('') :
          '<p style="color:#666;">' + T('Todavía no hay materiales. Créalos en la Forja, en Grupo, con «Crear nuevo material».',
            'No custom materials yet. Create them in the Forge, on the Party page, with «Create new material».') + '</p>') +
        '</div>';
      main.querySelectorAll('[data-wstab]').forEach(function (b) {
        b.addEventListener('click', function () { setTab(b.getAttribute('data-wstab')); });
      });
      bindMatCards(main);
      return;
    }
    if (tab === 'feats') {
      const list = feats();
      main.innerHTML =
        '<h2 style="margin:0 0 8px 0;">' + T('Catálogo personalizado', 'Custom Catalog') + '</h2>' +
        tabBtn('weapons', T('Piezas de arma', 'Weapon Parts')) +
        tabBtn('trinkets', T('Abalorios', 'Trinkets')) +
        tabBtn('enemies', T('Enemigos', 'Enemies')) +
        tabBtn('feats', T('Proezas', 'Feats')) +
        tabBtn('materials', T('Materiales', 'Materials')) +
        '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(360px,1fr));gap:10px;margin-top:10px;">' +
        (list.length ? list.map(featCard).join('') :
          '<p style="color:#666;">' + T('Todavía no hay proezas. Usa «Copiar» en la Forja, en Héroe, junto a cada proeza.',
            'No custom feats yet. Use Copy in the Forge, on the Hero page next to a feat.') + '</p>') +
        '</div>';
      main.querySelectorAll('[data-wstab]').forEach(function (b) {
        b.addEventListener('click', function () { setTab(b.getAttribute('data-wstab')); });
      });
      bindFeatCards(main);
      return;
    }

    let body;
    if (tab === 'enemies') {
      const list = enemies();
      body = list.length
        ? list.map(enemyCard).join('')
        : '<p style="color:#666;">' + T('No hay enemigos personalizados. Créalos en la Forja, en Enemigos.',
          'No custom enemies. Create them in the Forge, under Enemies.') + '</p>';
    } else {
      const gs = groups(tab);
      body = gs.length
        ? gs.map(function (g) { return itemCard(tab, g); }).join('')
        : '<p style="color:#666;">' + T('Todavía no hay elementos. Usa «Copiar» en la Forja para crear uno.',
          'No custom items yet. Use Copy in the Forge to create one.') + '</p>';
    }

    main.innerHTML =
      '<h2 style="margin:0 0 8px 0;">' + T('Catálogo personalizado', 'Custom Catalog') + '</h2>' +
      tabBtn('weapons', T('Piezas de arma', 'Weapon Parts')) +
      tabBtn('trinkets', T('Abalorios', 'Trinkets')) +
      tabBtn('enemies', T('Enemigos', 'Enemies')) +
      tabBtn('feats', T('Proezas', 'Feats')) +
      tabBtn('materials', T('Materiales', 'Materials')) +
      '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(160px,1fr));gap:10px;margin-top:10px;">' +
      body + '</div>';

    main.querySelectorAll('[data-wstab]').forEach(function (b) {
      b.addEventListener('click', function () { setTab(b.getAttribute('data-wstab')); });
    });
    main.querySelectorAll('[data-wsedit]').forEach(function (b) {
      b.addEventListener('click', function () { openItemPopup(b.getAttribute('data-wsedit')); });
    });
    main.querySelectorAll('[data-wsabil]').forEach(function (b) {
      b.addEventListener('click', function () { openAbilities(b.getAttribute('data-wsabil')); });
    });
    main.querySelectorAll('[data-wsenemy]').forEach(function (b) {
      b.addEventListener('click', function () { openForgeEnemyEditor(b.getAttribute('data-wsenemy')); });
    });
    main.querySelectorAll('[data-wsenemydel]').forEach(function (b) {
      b.addEventListener('click', function () { deleteEnemy(b.getAttribute('data-wsenemydel')); });
    });
  }

  // ---- activations, tactics and defense of a custom monster (cards, delete, add from the game data) ----
  var ABIL = { activation: { key: 'actList', txt: 'activation', es: 'Activación', en: 'Activation' },
               tactics: { key: 'tacticList', txt: 'tactics', es: 'Tácticas', en: 'Tactics' },
               defense: { key: 'defenseList', txt: 'defense', es: 'Defensa', en: 'Defense' } };
  function abilText(list, kind) {
    if (kind === 'defense') return (list || []).map(function (d) { return d.text || ''; }).filter(Boolean).join('\n\n');
    return (list || []).map(function (a) { return (a.nome ? a.nome + ': ' : '') + (a.text || ''); }).filter(Boolean).join('\n\n');
  }
  function syncAbilityText(e) {
    e.activation = abilText(e.actList, 'activation');
    e.tactics = abilText(e.tacticList, 'tactics');
    e.defense = abilText(e.defenseList, 'defense');
    e.defenseAfterAttack = (e.defenseList && e.defenseList[0]) ? !!e.defenseList[0].afterAttack : true;
  }
  function abilCard(kind, a, i) {
    const stat = function (l, v) { return '<span style="font-size:11px;border:1px solid var(--edge);border-radius:4px;padding:1px 5px;background:var(--panel);">' + l + ' <b>' + esc(v) + '</b></span>'; };
    const stats = kind === 'defense' ? '' : '<div style="display:flex;flex-wrap:wrap;gap:4px;margin:4px 0;">' +
      stat('Speed', a.speed) + stat('Damage', a.damage) + stat('Aim', a.aim) + stat('Attack', a.attack) + stat('Range', a.range) +
      stat('Healing', a.healing) + stat('Shield', a.shield) + stat('Init', a.initiative) + (a.rangeType ? stat('Type', a.rangeType) : '') + '</div>';
    return '<div style="border:2px solid var(--edge);border-radius:8px;background:var(--panel2);padding:8px 10px;margin-bottom:6px;">' +
      '<div style="display:flex;justify-content:space-between;align-items:center;gap:6px;">' +
      '<b>' + esc(a.nome || (kind === 'defense' ? T('Defensa', 'Defense') : '')) + '</b>' +
      '<button data-wsadel="' + kind + ':' + i + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:2px 8px;cursor:pointer;font-size:12px;">×</button></div>' +
      stats + '<div style="font-size:12px;white-space:pre-wrap;">' + fmtText(a.text) + '</div>' +
      (a.hint ? '<div style="font-size:11px;font-style:italic;color:var(--dim);margin-top:4px;">' + fmtText(a.hint) + '</div>' : '') +
      '</div>';
  }
  function openAbilities(id) {
    const e = findEnemy(id);
    if (!e) return;
    const pool = (typeof window.__forgeAbilityPool === 'function') ? window.__forgeAbilityPool() : null;
    const old = document.getElementById('wsAbilPopup'); if (old) old.remove();
    const el = document.createElement('div');
    el.id = 'wsAbilPopup';
    el.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.55);z-index:10010;display:flex;align-items:center;justify-content:center;';
    const btnS = 'background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;';
    const section = function (kind) {
      const list = e[ABIL[kind].key] || [];
      return '<div style="margin-bottom:14px;"><div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">' +
        '<h3 style="margin:0;font-size:15px;">' + T(ABIL[kind].es, ABIL[kind].en) + '</h3>' +
        '<button data-wsadd="' + kind + '" style="' + btnS + '">+ ' + T('Añadir', 'Add') + '</button></div>' +
        (list.length ? list.map(function (a, i) { return abilCard(kind, a, i); }).join('') :
          '<p style="color:var(--dim);margin:0;font-size:12px;">' + T('Ninguna.', 'None.') + '</p>') + '</div>';
    };
    el.innerHTML = '<div style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:8px;padding:16px;width:min(640px,94vw);max-height:90vh;overflow:auto;">' +
      '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;"><h2 style="margin:0;font-size:17px;">' + esc(pick(e, 'name') || e.id) + '</h2>' +
      '<button data-wsclose="1" style="' + btnS + '">' + T('Cerrar', 'Close') + '</button></div>' +
      (pool ? section('activation') + section('tactics') + section('defense') :
        '<p style="color:var(--dim);">' + T('Carga el archivo de datos del juego para usar las listas.', 'Load the game data file to use the lists.') + '</p>') +
      '</div>';
    document.body.appendChild(el);
    const close = function () { el.remove(); render(); };
    el.onclick = function (ev) { if (ev.target === el) close(); };
    el.querySelector('[data-wsclose]').onclick = close;
    el.querySelectorAll('[data-wsadel]').forEach(function (b) {
      b.addEventListener('click', function () {
        const parts = b.getAttribute('data-wsadel').split(':');
        const kind = parts[0], i = +parts[1];
        const en = findEnemy(id); if (!en) return;
        en[ABIL[kind].key].splice(i, 1);
        syncAbilityText(en); changed();
        el.remove(); openAbilities(id);
      });
    });
    el.querySelectorAll('[data-wsadd]').forEach(function (b) {
      b.addEventListener('click', function () { openPicker(id, b.getAttribute('data-wsadd'), pool); });
    });
  }
  function fmtText(t) { return (typeof window.__forgeFormatText === 'function') ? window.__forgeFormatText(t || '') : esc(t || ''); }
  function openPicker(id, kind, pool) {
    const old = document.getElementById('wsPicker'); if (old) old.remove();
    const all = (pool && pool[kind === 'activation' ? 'activations' : (kind === 'tactics' ? 'tactics' : 'defenses')]) || [];
    const isDef = kind === 'defense';
    const el = document.createElement('div');
    el.id = 'wsPicker';
    el.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.6);z-index:10020;display:flex;align-items:center;justify-content:center;';
    const sel = 'padding:5px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);color:var(--text);';
    const types = []; all.forEach(function (x) { if (x.rangeType && types.indexOf(x.rangeType) < 0) types.push(x.rangeType); });
    const acts = []; all.forEach(function (x) { if (x.act && acts.indexOf(x.act) < 0) acts.push(x.act); });
    acts.sort(function (x, y) { return x - y; });
    el.innerHTML = '<div style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:8px;padding:14px;width:min(640px,94vw);max-height:90vh;display:flex;flex-direction:column;">' +
      '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:8px;"><b>' + T('Elegir', 'Choose') + ' · ' + T(ABIL[kind].es, ABIL[kind].en) + '</b>' +
      '<button data-wspclose="1" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 10px;cursor:pointer;">' + T('Cerrar', 'Close') + '</button></div>' +
      '<input id="wsPickSearch" placeholder="' + T('Buscar…', 'Search…') + '" style="width:100%;padding:6px 8px;margin-bottom:6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);color:var(--text);box-sizing:border-box;">' +
      '<div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:8px;font-size:12px;">' +
      '<label>' + T('Ordenar', 'Sort') + ' <select id="wsPickSort" style="' + sel + '">' +
        '<option value="name">' + T('Nombre', 'Name') + '</option><option value="from">' + T('Origen', 'Source') + '</option>' +
        (isDef ? '' : '<option value="speed">Speed</option><option value="damage">Damage</option><option value="attack">Attack</option><option value="range">Range</option>') +
      '</select></label>' +
      (isDef ? '' : '<label>' + T('Tipo', 'Range type') + ' <select id="wsPickType" style="' + sel + '"><option value="">' + T('Todos', 'All') + '</option>' +
        types.map(function (t) { return '<option value="' + esc(t) + '">' + esc(t) + '</option>'; }).join('') + '</select></label>') +
      (isDef || !acts.length ? '' : '<label>Act <select id="wsPickAct" style="' + sel + '"><option value="">' + T('Todos', 'All') + '</option>' +
        acts.map(function (a) { return '<option value="' + a + '">' + a + '</option>'; }).join('') + '</select></label>') +
      '</div>' +
      '<div id="wsPickList" style="overflow:auto;"></div></div>';
    document.body.appendChild(el);
    el.onclick = function (ev) { if (ev.target === el) el.remove(); };
    el.querySelector('[data-wspclose]').onclick = function () { el.remove(); };
    const sortKey = function (x, k) { return k === 'from' ? (x.from || '') : (k === 'name' ? (x.nome || x.name_en || x.id || '') : (x[k] || 0)); };
    const draw = function () {
      const q = (el.querySelector('#wsPickSearch').value || '').toLowerCase();
      const sort = el.querySelector('#wsPickSort').value;
      const typeSel = el.querySelector('#wsPickType') ? el.querySelector('#wsPickType').value : '';
      const actSel = el.querySelector('#wsPickAct') ? el.querySelector('#wsPickAct').value : '';
      const idx = all.map(function (x, i) { return i; }).filter(function (i) {
        const x = all[i];
        if (typeSel && x.rangeType !== typeSel) return false;
        if (actSel && String(x.act) !== actSel) return false;
        if (q) {
          const hay = ((x.nome || '') + ' ' + (x.name_en || '') + ' ' + (x.from || '') + ' ' + (x.text || '') + ' ' + (x.hint || '')).toLowerCase();
          if (hay.indexOf(q) < 0) return false;
        }
        return true;
      });
      const numeric = ['speed', 'damage', 'attack', 'range'].indexOf(sort) >= 0;
      idx.sort(function (i, j) {
        const x = all[i], y = all[j];
        if (numeric) return (y[sort] || 0) - (x[sort] || 0) || String(sortKey(x, 'name')).localeCompare(String(sortKey(y, 'name')));
        return String(sortKey(x, sort)).localeCompare(String(sortKey(y, sort)));
      });
      const rows = idx.map(function (i) {
        const x = all[i];
        const title = isDef ? (x.from || T('Defensa', 'Defense')) : (x.nome || x.name_en || x.id);
        const stats = isDef ? '' : '<div style="font-size:11px;color:var(--dim);">S' + x.speed + ' D' + x.damage + ' A' + x.attack + ' R' + x.range + (x.rangeType ? ' · ' + esc(x.rangeType) : '') + (x.act ? ' · Act ' + x.act : '') + '</div>';
        const from = (!isDef && x.from) ? '<div style="font-size:11px;color:var(--dim);">' + T('Origen', 'From') + ': ' + esc(x.from) + '</div>' : (isDef && x.from ? '<div style="font-size:11px;color:var(--dim);">' + T('Origen', 'From') + ': ' + esc(x.from) + '</div>' : '');
        return '<button data-wspick="' + i + '" style="display:block;width:100%;text-align:left;background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:6px;padding:8px 10px;margin-bottom:6px;cursor:pointer;">' +
          '<div style="font-weight:700;font-size:14px;">' + esc(title) + '</div>' + stats + from +
          '<div style="font-size:12px;margin-top:4px;white-space:pre-wrap;">' + fmtText(x.text) + '</div>' +
          (x.hint ? '<div style="font-size:11px;font-style:italic;color:var(--dim);margin-top:4px;">' + fmtText(x.hint) + '</div>' : '') +
          '</button>';
      }).join('');
      el.querySelector('#wsPickList').innerHTML = rows || '<p style="color:var(--dim);">' + T('Nada con esos filtros.', 'Nothing matches these filters.') + '</p>';
      el.querySelectorAll('[data-wspick]').forEach(function (b) {
        b.addEventListener('click', function () {
          const pick0 = JSON.parse(JSON.stringify(all[+b.getAttribute('data-wspick')]));
          const en = findEnemy(id); if (!en) return;
          const key = ABIL[kind].key;
          if (!Array.isArray(en[key])) en[key] = [];
          if (isDef) en[key] = [pick0]; else en[key].push(pick0);
          syncAbilityText(en); changed();
          el.remove();
          const pop = document.getElementById('wsAbilPopup'); if (pop) pop.remove();
          openAbilities(id);
        });
      });
    };
    el.querySelector('#wsPickSearch').addEventListener('input', draw);
    el.querySelector('#wsPickSort').addEventListener('change', draw);
    if (el.querySelector('#wsPickType')) el.querySelector('#wsPickType').addEventListener('change', draw);
    if (el.querySelector('#wsPickAct')) el.querySelector('#wsPickAct').addEventListener('change', draw);
    draw();
  }

  // ---- enemy editing (uses the Forge's editor) ----
  function openForgeEnemyEditor(id) {
    if (typeof window.__forgeOpenEnemy !== 'function') {
      alert(T('El editor de enemigos de la Forja no está disponible.', 'The Forge enemy editor is not available.'));
      return;
    }
    window.__forgeOpenEnemy(id);
    // When the Forge's dialog closes, redraw the Workshop with the saved values.
    const dlg = document.getElementById('dlg');
    if (dlg) dlg.addEventListener('close', function () { render(); changed(); }, { once: true });
  }

  function deleteEnemy(id) {
    if (!window.confirm(T('¿Eliminar este enemigo personalizado?', 'Delete this custom enemy?'))) return;
    const c = getCamp();
    c.customEnemies = c.customEnemies.filter(function (e) { return e.id !== id; });
    (c.enemyPools || []).forEach(function (p) {
      if (Array.isArray(p.enemies)) p.enemies = p.enemies.filter(function (x) { return x !== id; });
    });
    if (c.enemyTags && typeof c.enemyTags === 'object') delete c.enemyTags[id];
    if (typeof state !== 'undefined' && state && state.custom && Array.isArray(state.custom.enemies)) {
      state.custom.enemies = state.custom.enemies.filter(function (x) { return x.id !== id; });
    }
    changed();
    render();
  }

  // ---- weapon / trinket popup ----
  function field(id, label, val, multi) {
    const style = 'width:100%;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);' +
      'color:var(--text);border-radius:4px;box-sizing:border-box;';
    return '<label style="display:block;font-size:12px;color:var(--dim);margin-top:8px;">' + label + '</label>' +
      (multi
        ? '<textarea id="' + id + '" style="' + style + 'min-height:48px;">' + esc(val) + '</textarea>'
        : '<input id="' + id + '" value="' + esc(val) + '" style="' + style + '">');
  }
  function flavorRows(label, es, en, idEs, idEn) {
    return '<div style="margin-top:10px;font-size:12px;font-weight:600;">' + label + '</div>' +
      field(idEs, T('Texto descriptivo (ES)', 'Flavor text (ES)'), es, true) +
      field(idEn, T('Texto descriptivo (EN)', 'Flavor text (EN)'), en, true);
  }

  // Read whatever is typed in the popup into the draft, so a language switch keeps it.
  function captureDraft() {
    if (!popup) return;
    const el = function (id) { const e = document.getElementById(id); return e ? e.value : null; };
    const d = popup.draft;
    ['name', 'nameEn', 'textBase', 'textBaseEn', 'textUp', 'textUpEn'].forEach(function (k) {
      const v = el('dfw_' + k);
      if (v !== null) d[k] = v;
    });
  }

  function openItemPopup(key) {
    const g = findGroup(tab, key);
    if (!g) return;
    const head = g.base || g.up;
    popup = {
      key: key, tab: tab,
      draft: {
        name: head.name || '', nameEn: head.name_en || '',
        textBase: g.base ? (g.base.text || '') : '', textBaseEn: g.base ? (g.base.text_en || '') : '',
        textUp: g.up ? (g.up.text || '') : '', textUpEn: g.up ? (g.up.text_en || '') : ''
      },
      hasBase: !!g.base, hasUp: !!g.up
    };
    renderPopup();
  }

  function renderPopup() {
    if (!popup) return;
    let el = document.getElementById('dfwPopup');
    if (!el) {
      el = document.createElement('div');
      el.id = 'dfwPopup';
      document.body.appendChild(el);
    }
    el.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.55);z-index:10010;' +
      'display:flex;align-items:center;justify-content:center;';
    const d = popup.draft;
    el.innerHTML =
      '<div style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:8px;' +
      'padding:16px;width:min(520px,92vw);max-height:88vh;overflow:auto;">' +
      '<h3 style="margin:0 0 4px 0;">' + esc(popup.key) + '</h3>' +
      field('dfw_name', T('Nombre (ES)', 'Name (ES)'), d.name) +
      field('dfw_nameEn', T('Nombre (EN)', 'Name (EN)'), d.nameEn) +
      (popup.hasBase ? flavorRows(T('Básico', 'Base'), d.textBase, d.textBaseEn, 'dfw_textBase', 'dfw_textBaseEn') : '') +
      (popup.hasUp ? flavorRows(T('Mejorado', 'Upgraded'), d.textUp, d.textUpEn, 'dfw_textUp', 'dfw_textUpEn') : '') +
      '<div style="margin-top:14px;display:flex;gap:8px;justify-content:flex-end;">' +
      '<button id="dfw_delete" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);' +
      'border-radius:4px;padding:6px 12px;cursor:pointer;">' + T('Eliminar', 'Delete') + '</button>' +
      '<button id="dfw_cancel" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);' +
      'border-radius:4px;padding:6px 12px;cursor:pointer;">' + T('Cancelar', 'Cancel') + '</button>' +
      '<button id="dfw_save" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;' +
      'padding:6px 12px;cursor:pointer;font-weight:600;">' + T('Guardar', 'Save') + '</button>' +
      '</div></div>';

    el.onclick = function (e) { if (e.target === el) closePopup(); };
    document.getElementById('dfw_save').onclick = savePopup;
    document.getElementById('dfw_cancel').onclick = closePopup;
    document.getElementById('dfw_delete').onclick = deletePopup;
  }

  function closePopup() {
    popup = null;
    const el = document.getElementById('dfwPopup');
    if (el) el.remove();
  }

  function savePopup() {
    if (!popup) return;
    captureDraft();
    const d = popup.draft;
    const g = findGroup(popup.tab, popup.key);
    if (g) {
      [g.base, g.up].forEach(function (p) {
        if (!p) return;
        p.name = d.name;
        p.name_en = d.nameEn;
      });
      if (g.base) { g.base.text = d.textBase; g.base.text_en = d.textBaseEn; }
      if (g.up) { g.up.text = d.textUp; g.up.text_en = d.textUpEn; }
    }
    changed();
    closePopup();
    render();
  }

  function deletePopup() {
    if (!popup) return;
    if (!window.confirm(T('¿Eliminar este elemento personalizado?', 'Delete this custom item?'))) return;
    const g = findGroup(popup.tab, popup.key);
    if (g) {
      const ids = [g.base && g.base.id, g.up && g.up.id].filter(Boolean);
      const c = getCamp();
      const listKey = popup.tab === 'weapons' ? 'customWeaponParts' : 'customTrinkets';
      c[listKey] = c[listKey].filter(function (p) { return ids.indexOf(p.id) < 0; });
      if (c.start && Array.isArray(c.start.items)) {
        c.start.items = c.start.items.filter(function (i) { return ids.indexOf(i.id) < 0; });
      }
    }
    changed();
    closePopup();
    render();
  }

  function setTab(t) {
    tab = t === 'trinkets' ? 'trinkets' : (t === 'enemies' ? 'enemies' : (t === 'feats' ? 'feats' : (t === 'materials' ? 'materials' : 'weapons')));
    closePopup();
    render();
  }

  // Redraw when the page language changes, keeping anything typed in the popup.
  new MutationObserver(function () {
    render();
    if (popup) { captureDraft(); renderPopup(); }
  }).observe(document.documentElement, { attributes: true, attributeFilter: ['lang'] });

  return {
    init: render,
    render: render,
    showWeaponParts: render,
    setTab: setTab,
    setCategory: setTab,
    showFeats: function () { setTab('feats'); },
    open: function (id) {
      if (findEnemy(id)) { tab = 'enemies'; render(); openForgeEnemyEditor(id); return; }
      tab = /TRINKET/i.test(id) ? 'trinkets' : 'weapons';
      render();
      openItemPopup(pairKey(id));
    },
    openPopup: openItemPopup,
    openEnemyEditor: openForgeEnemyEditor,
    save: savePopup,
    remove: deletePopup
  };
})();
