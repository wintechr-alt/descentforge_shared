(function () {
    const ENEMY_TAG_BY_LIST = {
        "ENEMY_Q11_OUTLAW_PRINCE": "boss",
        "ENEMY_GILLIAM_1": "mini",
        "ENEMY_BOSS_ORBAN": "mini",
        "ENEMY_FAE_A2_NAMED": "mini",
        "ENEMY_GOLEM_A2_NAMED": "mini",
        "ENEMY_BACKBREAKER_1": "boss",
        "ENEMY_LT_DRYS": "mini",
        "ENEMY_LT_EIZ": "mini",
        "ENEMY_LT_ZERAI": "mini",
        "ENEMY_BOSS_XAIN": "boss",
        "ENEMY_SPECTER_A2_NAMED": "mini",
        "ENEMY_Q4_VAGABOND": "boss",
        "ENEMY_INTRO_BOSS": "boss",
        "ENEMY_Q8_BOSS_NE'KRUL": "boss",
        "ENEMY_BOSS_EURTH": "none",
        "ENEMY_BLOOD_SISTER_UNDEAD": "mini",
        "ENEMY_Q9_NEKRUL": "boss",
        "ENEMY_Q12_NE_KRUL_1": "mini",
        "ENEMY_Q12_NE_KRUL_2": "mini",
        "ENEMY_BOSS_ONE_FANG": "mini",
        "Q13_ENEMY_GREYSDON": "boss",
        "ENEMY_BOSS_GREYSDON": "none",
        "ENEMY_NAVOTH_1": "mini",
        "ENEMY_THE_BAILIFF": "mini",
        "ENEMY_BOSS_KHAMPANAX": "mini",
        "ENEMY_ZACHARETH_1": "boss",
        "A2Q02_ENEMY_MORANT": "mini",
        "ENEMY_BOSS_HOARY_FOX": "mini",
        "ENEMY_BOSS_ZADIE": "mini",
        "ENEMY_RENEYR_1": "boss",
        "ENEMY_GILLIAM_2": "boss",
        "A2Q01_VRASKHAR": "boss",
        "ENEMY_BOSS_ATHROK": "mini",
        "ENEMY_A2Q11_LEVIRAX_A": "boss",
        "ENEMY_A2Q11_LEVIRAX_B": "boss",
        "ENEMY_A2Q11_LEVIRAX_C": "boss",
        "ENEMY_DRAGON_1": "boss",
        "ENEMY_DRAGON_ELDER": "boss",
        "ENEMY_Q13_XENITH": "boss",
        "UNUSED_ENEMY_Q14_XENITH": "boss",
        "ENEMY_Q14_XENITH": "boss",
        "ENEMY_Q7_XENITH": "boss",
        "ENEMY_DRAGON_SCULPT": "boss",
        "ENEMY_Q8_XENITH": "boss",
        "ENEMY_BOSS_NAZGESH": "boss",
        "ENEMY_BERSERKER_1": "base",
        "ENEMY_WARY_BANDIT_1": "base",
        "ENEMY_ZEALOT_1": "base",
        "ENEMY_GOLEM_1": "base",
        "ENEMY_FAE_1": "base",
        "ENEMY_WOLF_1": "base",
        "ENEMY_SPECTER_1": "base",
        "ENEMY_WIGHT_1": "base",
        "ENEMY_HARBINGER_1": "base",
        "ENEMY_CENTURIAN_3": "base",
        "ENEMY_BLOOD_SISTER_1": "base",
        "ENEMY_DOOMCALLER_1": "base",
        "ENEMY_DRAGON_1": "base",
        "ENEMY_SALAMANDER_1": "base",
        "ENEMY_VAMPIRE_1": "base",
        "ENEMY_REANIMATE_1": "base",
        "ENEMY_VIPER_1": "base",
        "ENEMY_MERCENARY_1": "base",
        "ENEMY_BOSS_VRASKHAR": "mini",
        "Q13_ENEMY_FLAME_ZEALOT": "mini",
        "ENEMY_ZEALOT_RUNE_OF_BLADES": "mini",
        "ENEMY_Q4_HERMIT": "boss",
        "ENEMY_Q4_IGOR": "boss",
        "ENEMY_Q8_E2_BOSS_UTHUK": "mini",
    };
    const KEY = 'descentforge_forge_data_v1';
    function clone(v) { return JSON.parse(JSON.stringify(v || [])); }
    let state = { weaponParts: [] };
    try {
        const r = localStorage.getItem(KEY);
        if (r) {
            const p = JSON.parse(r);
            if (Array.isArray(p.weaponParts))
                state.weaponParts = p.weaponParts;
        }
    }
    catch (e) { }
    if (!Array.isArray(state.weaponParts) || !state.weaponParts.length)
        state.weaponParts = clone((typeof DATA !== "undefined") ? DATA.weaponParts : []);
    if (typeof DATA !== "undefined")
        DATA.weaponParts = state.weaponParts;
    function persist() {
  try {
    localStorage.setItem(KEY, JSON.stringify({ weaponParts: state.weaponParts.filter(function (p) { return !p.custom; }) }));
  } catch (e) {}
  if (typeof DATA !== "undefined") DATA.weaponParts = state.weaponParts;
}
    function esc(s) { return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
    function prettyName(s) { return String(s == null ? '' : s).replace(//g, ' Plus').replace(/\s+/g, ' ').trim(); }
    // Art lookup: custom items borrow the image of the part they were copied from.
    function artBase(id) {
      const all = state.weaponParts.concat((typeof DATA !== 'undefined' && DATA.gear) || []);
      const p = all.find(function (x) { return x.id === id; });
      if (p && p.imageId) return p.imageId;
      return String(id || '').replace(/_UPGRADED$|_PLUS$/i, '');
    }
    // Orden de la Item Pool y Reservado: por el número del id; a igual número, por familia;
    // base antes que mejorado (_UPGRADED / _PLUS).
    function poolOrderKey(id) {
        const raw = String(id || '').replace(/^RECIPE_/i, '');
        const m = raw.match(/\d+/);
        return {
            num: m ? +m[0] : Infinity,
            fam: raw.replace(/_UPGRADED$|_PLUS$/i, '').replace(/\d+/, ''),
            up: /_UPGRADED$|_PLUS$/i.test(raw) ? 1 : 0,
            raw: raw
        };
    }
    function sortPoolItems(list) {
        return list.slice().sort(function (a, b) {
            const ka = poolOrderKey(a && a.id), kb = poolOrderKey(b && b.id);
            if (ka.num !== kb.num) return ka.num < kb.num ? -1 : 1;
            if (ka.fam !== kb.fam) return ka.fam < kb.fam ? -1 : 1;
            if (ka.up !== kb.up) return ka.up - kb.up;
            return ka.raw < kb.raw ? -1 : (ka.raw > kb.raw ? 1 : 0);
        });
    }
    // ---- Item Pool / Reservado: agrupación compartida ----
    function slugPool(s) { return String(s || '').replace(/[^A-Za-z0-9]+/g, '-'); }
    // Etiqueta de Act II en caja (en vez de texto), para las tarjetas de objetos.
    function actBadgeHtml(x) {
        return (typeof itemActOf === 'function' && itemActOf(x) >= 2) ? '<span style="display:inline-block;border:1px solid var(--torch);color:var(--torch);border-radius:4px;padding:0 6px;font-size:11px;margin-left:6px;vertical-align:middle;">Act II</span>' : '';
    }
    /* WEAPON_RUNE_X (a rune weapon) matches the rune weapon part WEAPON_PART_A_X, which carries its image and hero. */
    function fgRunePartId(id) {
        const m = String(id || '').match(/^WEAPON_RUNE_(.+)$/i);
        if (!m) return null;
        const x = m[1].toUpperCase();
        // Try the plain name first (ICE_STORM -> WEAPON_PART_A_ICE_STORM), then the RUNE_ form (OF_BLADES -> WEAPON_PART_A_RUNE_OF_BLADES).
        const cands = ['WEAPON_PART_A_' + x, 'WEAPON_PART_A_RUNE_' + x];
        const parts = (typeof DATA !== 'undefined' && Array.isArray(DATA.weaponParts)) ? DATA.weaponParts : [];
        return cands.find(function (c) { return parts.some(function (p) { return p.id === c; }); }) || cands[0];
    }
    function poolGroupOf(x) {
        const id = String(x.id || '').toUpperCase();
        if (/ARMOR/.test(id)) return 'Armor';
        if (/TRINKET/.test(id)) return 'Trinkets';
        if (/WEAPON_PART/.test(id) || fgRunePartId(id)) return 'Weapons';
        if (/CSM/.test(id)) return 'Consumables';
        if (/MAT_/.test(id)) return 'Materials';
        return 'Other';
    }
    function poolImageFor(id) {
        id = String(id || '');
        if (fgRunePartId(id)) return poolImageFor('RECIPE_' + fgRunePartId(id) + '_UPGRADED');
        const _raw = id.replace(/^RECIPE_/i, '');
        const base = /^CUSTOM_/i.test(_raw) ? artBase(_raw) : _raw.replace(/_UPGRADED$|_PLUS$/i, '');
        let folder = null;
        if (hasNoArt(id)) return '';
        if (/ARMOR/.test(id)) folder = 'armor';
        else if (/TRINKET/.test(id)) folder = 'trinket';
        else if (/WEAPON_PART/.test(id)) folder = 'weapon';
        else if (/CSM/.test(id) || /MAT_/.test(id)) folder = 'csm';
        if (!folder) return '';
        return '<img src="../img/' + folder + '/' + base + '.png" style="width:64px;height:64px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:8px;" onerror="this.style.display=&quot;none&quot;;">';
    }
    function poolWeaponInfo(x) {
        const base = fgRunePartId(x.id) || String(x.id || '').replace(/^RECIPE_/i, '').replace(/_UPGRADED$|_PLUS$/i, '');
        const parts = (typeof DATA !== 'undefined' && Array.isArray(DATA.weaponParts)) ? DATA.weaponParts : [];
        const w = parts.find(function (p) { return p.id === base; }) || parts.find(function (p) { return base.indexOf(p.id) === 0; }) || null;
        let hero = 'Common';
        if (w && typeof HERO_FOR_CLASS !== 'undefined') hero = HERO_FOR_CLASS[w.class] || hero;
        const heroLabel = (typeof HERO_LABELS !== 'undefined' && hero !== 'Common') ? (HERO_LABELS[hero] || hero) : hero;
        return { hero: heroLabel, slot: w ? w.slot : '', cls: w ? w.class : 'Other' };
    }
    function poolClassLabel(c) {
        const m = { DualBlades: 'Dual Blades', ThrowingKnives: 'Throwing Knives' };
        return m[c] || String(c || 'Other');
    }
    // Armas: héroe > tipo principal (Sword, Warhammer...) > piezas por número, base antes que mejorada.
    function poolWeaponsHtml(items, cellFn, nav) {
        const heroes = {};
        items.forEach(function (x) {
            const info = poolWeaponInfo(x);
            const slot = info.slot || '?';
            const cl = poolClassLabel(info.cls);
            heroes[info.hero] = heroes[info.hero] || {};
            heroes[info.hero][cl] = heroes[info.hero][cl] || {};
            (heroes[info.hero][cl][slot] = heroes[info.hero][cl][slot] || []).push(x);
        });
        const countOf = function (o) { return Object.keys(o).reduce(function (n, k) { return n + o[k].length; }, 0); };
        const heroRank = function (l) { const i = Object.keys(HERO_LABELS).map(function (k) { return HERO_LABELS[k]; }).indexOf(l); return i < 0 ? 99 : i; };
        return Object.keys(heroes).sort(function (a, b) { return heroRank(a) - heroRank(b) || (a < b ? -1 : 1); }).map(function (hero) {
            const types = heroes[hero];
            const isShared = hero === 'Shared';
            const total = Object.keys(types).reduce(function (n, t) { return n + countOf(types[t]); }, 0);
            const heroKey = 'sec-weapons-hero-' + slugPool(hero);
            nav.push({ key: heroKey, label: hero + ' (' + total + ')', depth: 1 });
            const typeHtml = Object.keys(types).sort().map(function (cl) {
                const slots = types[cl];
                const tcount = countOf(slots);
                const tkey = 'sec-weapons-cls-' + slugPool(hero + '-' + cl);
                if (!isShared) nav.push({ key: tkey, label: cl + ' (' + tcount + ')', depth: 2 });
                let inner;
                if (isShared) {
                    inner = '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:6px;">' + Object.keys(slots).sort().map(function (s) { return slots[s].map(cellFn).join(''); }).join('') + '</div>';
                } else {
                    inner = Object.keys(slots).sort().map(function (slot) {
                        const skey = 'sec-weapons-slot-' + slugPool(hero + '-' + cl + '-' + slot);
                        const n = slots[slot].length;
                        return '<div data-poolsec="' + skey + '" style="margin:0 0 6px 0;"><div style="font-size:12px;color:var(--text);font-weight:700;margin-bottom:3px;">Part ' + esc(slot) + ' (' + n + ')</div><div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:6px;">' + slots[slot].map(cellFn).join('') + '</div></div>';
                    }).join('');
                }
                return '<div data-poolsec="' + tkey + '" style="margin:0 0 8px 8px;"><div style="font-size:12px;color:var(--dim);font-weight:600;margin-bottom:3px;">' + esc(cl) + ' (' + tcount + ')</div>' + inner + '</div>';
            }).join('');
            return '<div data-poolsec="' + heroKey + '" style="margin-bottom:8px;"><h4 style="margin:0 0 4px 0;font-size:13px;color:var(--text);font-weight:700;">' + esc(hero) + ' (' + total + ')</h4>' + typeHtml + '</div>';
        }).join('');
    }
    // Secciones por grupo (Armor, Trinkets, Weapons...). Devuelve el HTML y la lista para el menú rápido.
    function poolSectionsHtml(list, cellFn) {
        const order = ['Trinkets', 'Weapons', 'Armor', 'Consumables', 'Materials', 'Other'];
        const grouped = {};
        list.forEach(function (x) { const g = poolGroupOf(x); (grouped[g] = grouped[g] || []).push(x); });
        const nav = [];
        const html = order.map(function (gn) {
            const items = grouped[gn];
            if (!items || !items.length) return '';
            const key = 'sec-' + slugPool(gn);
            nav.push({ key: key, label: gn + ' (' + items.length + ')', depth: 0 });
            const head = '<h3 data-poolsec="' + key + '" style="margin:0 0 6px 0;font-size:15px;color:var(--text);font-weight:700;">' + esc(gn) + ' (' + items.length + ')</h3>';
            if (gn === 'Weapons') return '<div style="margin-bottom:8px;">' + head + poolWeaponsHtml(items, cellFn, nav) + '</div>';
            return '<div style="margin-bottom:8px;">' + head + '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:6px;">' + items.map(cellFn).join('') + '</div></div>';
        }).join('');
        return { html: html, nav: nav };
    }

    // ---- Campaign custom weapon parts & trinkets ----
    // Stored in camp.customWeaponParts / camp.customTrinkets (saved with the campaign).
    // Mirrored into state.weaponParts / DATA.gear so they behave like built-in items.
    function campCustoms() {
        if (typeof camp === 'undefined' || !camp) return { weapons: [], trinkets: [] };
        if (!Array.isArray(camp.customWeaponParts)) camp.customWeaponParts = [];
        if (!Array.isArray(camp.customTrinkets)) camp.customTrinkets = [];
        return { weapons: camp.customWeaponParts, trinkets: camp.customTrinkets };
    }
    function nextCustomNum(list, prefix) {
        let max = 0;
        list.forEach(function (p) {
            const id = String(p.id);
            if (id.indexOf(prefix) !== 0) return;
            const m = id.slice(prefix.length).match(/^(\d+)/);
            if (m) max = Math.max(max, +m[1]);
        });
        return max + 1;
    }
    function syncCustomsIntoGame() {
        const c = campCustoms();
        state.weaponParts = state.weaponParts.filter(function (p) { return !p.custom; })
            .concat(clone(c.weapons));
        if (typeof DATA !== 'undefined') {
            DATA.weaponParts = state.weaponParts;
            // One RECIPE_ per custom item, so it can be added to the Item Pool like the built-in ones.
            const baseRecipes = (DATA.recipes || []).filter(function (r) { return !r.custom; });
            const recipeFor = function (p) {
                const src = baseRecipes.find(function (r) { return r.id === 'RECIPE_' + p.imageId; }) || {};
                return { id: 'RECIPE_' + p.id, name: p.name, name_en: p.name_en, act: src.act || 1, value: src.value || 100, custom: true };
            };
            DATA.recipes = baseRecipes.concat(c.weapons.map(recipeFor), c.trinkets.map(recipeFor));
            DATA.gear = (DATA.gear || []).filter(function (g) { return !g.custom; })
                .concat(clone(c.trinkets).map(function (t) { return Object.assign({ kind: 'trinket' }, t); }));
        }
    }
    window.__forgeSyncCustoms = syncCustomsIntoGame;

    function createCustomWeaponPart(cls, slot, sourceId) {
        const c = campCustoms();
        const src = state.weaponParts.find(function (p) { return p.id === sourceId; }) || {};
        const prefix = 'CUSTOM_WEAPON_PART_' + slot + '_' + String(cls).toUpperCase() + '_';
        const id = prefix + nextCustomNum(c.weapons, prefix);
        const base = {
            class: cls, slot: slot,
            name: (src.name || src.name_en || sourceId) + ' (Personalizado)',
            name_en: (src.name_en || src.name || sourceId) + ' (Custom)',
            text: src.text || partFlavor(src),
            text_en: src.text_en || '',
            imageId: artBase(sourceId),
            custom: true
        };
        c.weapons.push(Object.assign({}, base, { id: id, upgrade: false }));
        c.weapons.push(Object.assign({}, base, { id: id + '_UPGRADED', upgrade: true }));
        syncCustomsIntoGame();
        return id;
    }
    function createCustomTrinket(sourceId) {
        const c = campCustoms();
        const src = ((typeof DATA !== 'undefined' && DATA.gear) || []).find(function (g) { return g.id === sourceId; }) || {};
        const id = 'CUSTOM_TRINKET_' + nextCustomNum(c.trinkets, 'CUSTOM_TRINKET_');
        // Cada idioma guarda su propio nombre; no se usa el idioma actual para escribir el nombre.
        const esNm = src.name || src.name_en || sourceId;
        const enNm = src.name_en || src.name || sourceId;
        const base = { name: esNm + ' (Personalizado)', name_en: enNm + ' (Custom)', text: '', text_en: '', imageId: artBase(sourceId), custom: true };
        c.trinkets.push(Object.assign({}, base, { id: id }));
        c.trinkets.push(Object.assign({}, base, { id: id + '_PLUS' }));
        syncCustomsIntoGame();
        return id;
    }
    function openWorkshopFor(id) {
        if (window.DescentForgeWorkshop && typeof window.DescentForgeWorkshop.open === 'function')
            window.DescentForgeWorkshop.open(id);
        // The Workshop opens as a popup over the Forge; no view switch.
    }
    function partFlavor(p) { if (!p)
        return ''; const enP = (document.documentElement.lang || '').toLowerCase().startsWith('en');
        if (enP && p.text_en) return p.text_en;
        if (p.text)
        return p.text; try {
        const k = (p.class || '') + '|' + (p.slot || '') + '|' + prettyName(p.name_en || p.name || '');
        if (typeof PART_EFFECTS !== 'undefined' && PART_EFFECTS[k])
            return PART_EFFECTS[k];
    }
    catch (e) { } ; return ''; }
    const overlay = document.createElement('div');
    overlay.id = 'forgeOverlay';
    overlay.style.cssText = 'position:fixed;left:0;right:0;bottom:0;z-index:10005;display:none;background:var(--board);color:var(--text);font-family:inherit;overflow:hidden;';
    overlay.innerHTML =
        '<div style="padding:10px 18px;background:var(--panel2);border-bottom:1px solid var(--edge);display:flex;align-items:center;justify-content:flex-start;position:relative;">' +
            '<h1 style="margin:0;font-size:18px;">Forge</h1>' +
            '<label style="display:flex;align-items:center;gap:6px;margin-left:14px;font-size:12px;">' + (forgeLanguage() === 'es' ? 'Acto' : 'Act') +
            '<select id="forgeActSel" style="padding:4px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);">' +
            '<option value="I">Act I</option><option value="II">Act II</option><option value="III">Act III</option></select></label>' +
            '<div style="position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);display:flex;gap:6px;">' +
            '<button id="forgeTopAddAll" data-t="addAllUpgSelectedAct" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;cursor:pointer;font-weight:600;font-size:12px;">Add all upgraded (selected act)</button>' +
            '<button id="forgeTopDefaultStart" data-t="defaultStartInventory" style="background:var(--gold);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;cursor:pointer;font-weight:600;font-size:12px;">Default Starting Inventory</button>' +
            '<button id="forgeTopManage" data-t="manageStartInventory" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 10px;cursor:pointer;font-size:12px;">Manage Starting Inventory</button>' +
            '<button id="forgeTopClear" data-t="clearAll" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 10px;cursor:pointer;font-size:12px;">Clear all</button>' +
            '</div>' +
            '</div>' +
            '<div style="display:flex;gap:8px;padding:8px 18px;background:var(--panel2);border-bottom:1px solid var(--edge);justify-content:center;">' +
            '<button data-forgecat="armor" data-t="armor" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Armor</button>' +
            '<button data-forgecat="trinkets" data-t="trinkets" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Trinkets</button>' +
            '<button data-forgecat="weaponinv" data-t="weapons" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Weapons</button>' +
            '<button data-forgecat="itempool" data-t="itemPool" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Item Pool</button>' +
            '<button data-forgecat="reserved" data-t="reserved" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Reserved</button>' +
            '<button data-forgecat="startinv" data-t="startingInventory" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Starting Inventory</button>' +
            '<button data-forgecat="enemies" data-t="enemies" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Enemies</button>' +
            '<button data-forgecat="hero" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Hero</button>' +
            '<button data-forgecat="party" style="padding:6px 12px;border:1px solid var(--edge);background:var(--panel);color:var(--text);border-radius:4px;cursor:pointer;">Party</button>' +
            '</div>' +
            '<div id="forgeMain" style="overflow:auto;height:calc(100% - 106px);padding:10px 18px;">' +
            '<div id="forgeSearchWrap">' +
            '<input id="forgeSearch" placeholder="Search weapon parts..." style="width:100%;padding:6px 8px;margin-bottom:8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' +
            '<div id="forgeNew" style="padding:6px 10px;margin-bottom:8px;background:var(--torch);color:var(--ink);border-radius:4px;cursor:pointer;text-align:center;font-weight:600;">+ New weapon part</div>' +
            '</div>' +
            '<div id="forgeList"></div>' +
            '<div id="forgeEditor" style="margin-top:12px;"></div>' +
            '</div>';
    document.body.appendChild(overlay);

    // Forge UI translations. The main editor uses UI/T(), but this separately
    // mounted overlay used hard-coded English strings and did not repaint when
    // the ES/EN switch changed. Translate rendered text nodes so every dynamic
    // Forge panel (including dialogs and empty states) follows the same switch.
    const FORGE_TEXT_ES = {
        'Forge':'Forja',
        'Search weapon parts...':'Buscar piezas de arma...',
        '+ New weapon part':'+ Nueva pieza de arma',
        'Select a weapon part to edit, or create a new one.':'Selecciona una pieza de arma para editarla o crea una nueva.',
        'ID':'Identificador',
        'Name (ES)':'Nombre (ES)',
        'Name (EN)':'Nombre (EN)',
        'Name':'Nombre',
        'Class':'Clase',
        'Slot':'Ranura',
        'Upgraded':'Mejorada',
        'Flavor text':'Texto descriptivo',
        'Save':'Guardar',
        'Duplicate':'Duplicar',
        'Delete':'Eliminar',
        'Edit':'Editar',
        'RSV':'RES',
        'RMV':'QUITAR',
        'REL':'LIBERAR',
        'Del':'Eliminar',
        'Cancel':'Cancelar',
        'none':'ninguno',
        'None':'Ninguno',
        'No items':'No hay objetos',
        'No items found.':'No se encontraron objetos.',
        'No available items.':'No hay objetos disponibles.',
        'No reserved items.':'No hay objetos reservados.',
        'No custom monsters.':'No hay monstruos personalizados.',
        'No enemy pools yet. Create one above.':'Todavía no hay grupos de enemigos. Crea uno arriba.',
        'No enemies found in file':'No se encontraron enemigos en el archivo.',
        'Could not parse file':'No se pudo interpretar el archivo.',
        'Loadout editor not available.':'El editor de equipamiento no está disponible.',
        'This weapon is not one of the selected hero default slots.':'Esta arma no pertenece a una de las ranuras predeterminadas del héroe seleccionado.',
        'Dialog not available':'El cuadro de diálogo no está disponible.',
        'Add all upgraded (selected act)':'Añadir todas las mejoras (acto seleccionado)',
        'Default Starting Inventory':'Inventario inicial predeterminado',
        'Manage Starting Inventory':'Gestionar inventario inicial',
        'Clear all':'Limpiar todo',
        'Armor':'Armaduras',
        'Trinkets':'Abalorios',
        'Weapons':'Armas',
        'Item Pool':'Grupo de objetos',
        'Reserved':'Reservados',
        'Starting Inventory':'Inventario inicial',
        'Enemies':'Enemigos',
        'In Starting Inventory':'En el inventario inicial',
        'Not in Starting Inventory':'No está en el inventario inicial',
        'Add all upgraded for selected Acts':'Añadir todas las mejoras de los actos seleccionados',
        'Add all base':'Añadir todos los básicos',
        'Add all upgraded':'Añadir todas las mejoras',
        'Clear':'Limpiar',
        'Armor - Act I':'Armaduras - Acto I',
        'Armor - Act II':'Armaduras - Acto II',
        'Trinkets - Act I':'Abalorios - Acto I',
        'Trinkets - Act II':'Abalorios - Acto II',
        'Items in Starting Inventory.':'Objetos del inventario inicial.',
        'Reserved items (story/feat rewards).':'Objetos reservados (recompensas de historia/proezas).',
        'Available recipes and items not in Starting Inventory.':'Recetas y objetos disponibles que no están en el inventario inicial.',
        'Add to Starting Inventory':'Añadir al inventario inicial',
        'Remove':'Quitar',
        'Release':'Liberar',
        'Base':'Básico',
        'Common':'Común',
        'Other':'Otro',
        'Named':'Con nombre propio',
        'Custom':'Personalizados',
        'Custom monster':'Monstruo personalizado',
        'Custom monsters':'Monstruos personalizados',
        'Base enemy':'Enemigo base',
        'Damage traits (W=Weak, R=Resist, blank=None)':'Rasgos de daño (W=Débil, R=Resiste, vacío=Ninguno)',
        'Immune to':'Inmune a',
        'Tiers (stats per hero count)':'Niveles (estadísticas según número de héroes)',
        'Mechanical traits':'Rasgos mecánicos',
        'Huge/Small are inherited from the base and shown in Advanced.':'Enorme/Pequeño se heredan del enemigo base y se muestran en Avanzado.',
        'Theme traits':'Rasgos temáticos',
        'Locked traits (inherited from base):':'Rasgos bloqueados (heredados del enemigo base):',
        'Activation':'Activación',
        'Tactics':'Tácticas',
        'Defense':'Defensa',
        'Advanced (edit locked)':'Avanzado (editar bloqueados)',
        'Locked theme traits':'Rasgos temáticos bloqueados',
        'Sword':'Espada',
        'Warhammer':'Martillo de guerra',
        'Staff':'Bastón',
        'Wand':'Varita',
        'DualBlades':'Hojas dobles',
        'Bow':'Arco',
        'Warbell':'Campana de guerra',
        'Spear':'Lanza',
        'Hammer':'Martillo',
        'Crossbow':'Ballesta',
        'Gauntlet':'Guantelete',
        'ThrowingKnives':'Cuchillos arrojadizos',
        'Rune':'Runa',
        'Bandit':'Bandido',
        'Fae':'Hada',
        'Golem':'Gólem',
        'Hybrid Harbinger':'Heraldo híbrido',
        'Reanimate':'Reanimado',
        'Salamander':'Salamandra',
        'Specter':'Espectro',
        'Uthuk Berserker':'Berserker Uthuk',
        'Uthuk Blood Witch':'Bruja sangrienta Uthuk',
        'Vampire':'Vampiro',
        'Viper Legionnaire':'Legionario víbora',
        'Wight':'Aparición',
        'Wolf':'Lobo',
        'Zealot':'Fanático',
        'Melee':'Cuerpo a cuerpo',
        'Ranged':'A distancia',
        'Striker':'Atacante',
        'Tank':'Defensor',
        'Support':'Apoyo',
        'Debuffer':'Perjudicador',
        'Fast':'Rápido',
        'Slow':'Lento',
        'Flying':'Volador',
        'Huge':'Enorme',
        'Small':'Pequeño',
        'Intelligent':'Inteligente',
        'Creature':'Criatura',
        'Undead':'No muerto',
        'Dragonkind':'Dragón',
        'Uthuk':'Uthuk',
        'Otherworldly':'De otro mundo',
        'Construct':'Constructo',
        'Wild':'Salvaje',
        'Raider':'Saqueador',
        'Mercenary':'Mercenario',
        'Type':'Tipo',
        'Faction':'Facción',
        'Feature':'Característica',
        'original':'original',
        'No items yet.':'Todavía no hay objetos.',
        'Load game data':'Cargar datos del juego',
        'External enemy data: not loaded':'Datos externos de enemigos: no cargados',
        'Filter: AND (all selected)':'Filtro: Y (todos los seleccionados)',
        'Filter: OR (any selected)':'Filtro: O (cualquiera seleccionado)',
        'Mech:':'Mecánica:',
        'Theme:':'Tema:',
        'Custom:':'Personalizados:',
        'Type':'Tipo',
        'Faction':'Facción',
        'Feature':'Característica',
        'Create pool':'Crear grupo',
        'Create Pool':'Crear grupo',
        'Add preset':'Añadir preajuste',
        'Preset: Base':'Preajuste: Básicos',
        'Preset: Uthuk Faction':'Preajuste: Facción Uthuk',
        'Preset: Dragon Faction':'Preajuste: Facción de dragones',
        'Preset: Baronial Faction':'Preajuste: Facción baronial',
        'Preset: Undead Faction':'Preajuste: Facción de no muertos',
        'Custom Pool':'Grupo personalizado',
        'Uthuk Faction':'Facción Uthuk',
        'Dragon Faction':'Facción de dragones',
        'Baronial Faction':'Facción baronial',
        'Undead Faction':'Facción de no muertos',
        'Act 1 Pool':'Grupo del Acto I',
        'Act 2 Pool':'Grupo del Acto II',
        'Mini-Bosses':'Minijefes',
        'Bosses':'Jefes',
        'active':'activo',
        'select':'Seleccionar',
        'Del pool':'Eliminar grupo',
        'enemies':'enemigos',
        'Empty':'Vacío',
        'Pool':'Grupo',
        'In Starting Inventory':'En el inventario inicial',
        'Not in Starting Inventory':'No está en el inventario inicial',
        'Shared Weapons - Act I':'Armas compartidas - Acto I',
        'Shared Weapons - Act II':'Armas compartidas - Acto II',
        'Common weapons':'Armas comunes',
        'No available items.':'No hay objetos disponibles.',
        'Add all upgraded for selected Acts':'Añadir todas las mejoras de los actos seleccionados',
        'click to make hero\'s loadout':'Pulsa para crear el equipamiento del héroe',
        'Make hero loadout':'Crear equipamiento del héroe',
        'none listed':'ninguno',
        'Resist: ':'Resiste: ',
        'Weak: ':'Débil a: ',
        'none listed':'ninguno',
        'original':'original',
        'HP':'Vida',
        'DEF':'DEF',
        'ATK':'ATQ',
        'Mech':'Mecánica',
        'Theme':'Tema',
        'Owned':'En propiedad',
        'External enemy data: parse found no enemies':'Datos externos de enemigos: no se encontraron enemigos',
        'External enemy data: file loaded but no game data global':'Datos externos de enemigos: se cargó el archivo, pero no contiene datos globales del juego',
        'External enemy data: no default file (use button to load)':'Datos externos de enemigos: no hay archivo predeterminado (usa el botón para cargarlo)',
        'External enemy data: auto-load failed':'Datos externos de enemigos: falló la carga automática',
        'External enemy data:':'Datos externos de enemigos:',
        'Could not parse file':'No se pudo interpretar el archivo',
        'No enemies found in file':'No se encontraron enemigos en el archivo',
        'Load failed:':'Error al cargar:',
        'Loaded':'Cargados',
        'enemies from game data.':'enemigos desde los datos del juego.',
        'Saved':'Guardado',
        'New Part':'Pieza nueva',
        'Custom monster ':'Monstruo personalizado ',
        'Loadout updated for ':'Equipamiento actualizado para ',
        'Failed: ':'Error: ',
        'slot ':'ranura ',
        'Available recipes and items not in Starting Inventory.':'Recetas y objetos disponibles que no están en el inventario inicial.'
    };
    const FORGE_TEXT_EN = Object.fromEntries(Object.entries(FORGE_TEXT_ES).map(([en, es]) => [es, en]));
    function forgeLanguage() {
        return (document.documentElement.lang || (typeof lang !== 'undefined' ? lang : 'en')).toLowerCase().startsWith('es') ? 'es' : 'en';
    }
    function translateForgeText(value) {
        const original = String(value == null ? '' : value);
        const trimmed = original.trim();
        if (!trimmed) return original;
        const dict = forgeLanguage() === 'es' ? FORGE_TEXT_ES : FORGE_TEXT_EN;
        let translated = dict[trimmed];
        if (translated == null) {
            if (forgeLanguage() === 'es') {
                translated = trimmed
                    .replace(/^Weapons \((\d+)\)$/, 'Armas ($1)')
                    .replace(/^Enemy Pools \((\d+)\)$/, 'Grupos de enemigos ($1)')
                    .replace(/^Pool (\d+)$/, 'Grupo $1')
                    .replace(/^Slot (\d+) - (.+)$/, 'Ranura $1 - $2')
                    .replace(/^Part ([ABC])$/, 'Pieza $1')
                    .replace(/^([ABC]) part \((\d+)\/(\d+) · owned (\d+)\)$/, 'Pieza $1 ($2/$3 · en propiedad $4)')
                    .replace(/^Custom monster (\d+)$/, 'Monstruo personalizado $1')
                    .replace(/^External enemy data: (\d+) loaded \((.+)\)$/, 'Datos externos de enemigos: $1 cargados ($2)')
                    .replace(/^External enemy data: (\d+) loaded \(button\)$/, 'Datos externos de enemigos: $1 cargados (botón)')
                    .replace(/^External enemy data: error (.+)$/, 'Datos externos de enemigos: error $1')
                    .replace(/^(\d+) enemies$/, '$1 enemigos')
                    .replace(/^Act I$/, 'Acto I')
                    .replace(/^Act II$/, 'Acto II');
            } else {
                translated = trimmed
                    .replace(/^Armas \((\d+)\)$/, 'Weapons ($1)')
                    .replace(/^Grupos de enemigos \((\d+)\)$/, 'Enemy Pools ($1)')
                    .replace(/^Grupo (\d+)$/, 'Pool $1')
                    .replace(/^Ranura (\d+) - (.+)$/, 'Slot $1 - $2')
                    .replace(/^Pieza ([ABC])$/, 'Part $1')
                    .replace(/^Pieza ([ABC]) \((\d+)\/(\d+) · en propiedad (\d+)\)$/, '$1 part ($2/$3 · owned $4)')
                    .replace(/^Monstruo personalizado (\d+)$/, 'Custom monster $1')
                    .replace(/^Datos externos de enemigos: (\d+) cargados \((.+)\)$/, 'External enemy data: $1 loaded ($2)')
                    .replace(/^Datos externos de enemigos: (\d+) cargados \(botón\)$/, 'External enemy data: $1 loaded (button)')
                    .replace(/^Datos externos de enemigos: error (.+)$/, 'External enemy data: error $1')
                    .replace(/^(\d+) enemigos$/, '$1 enemies')
                    .replace(/^Acto I$/, 'Act I')
                    .replace(/^Acto II$/, 'Act II');
            }
        }
        if (forgeLanguage() === 'es') {
            translated = translated
                .replace(/\bHP\b/g, 'Vida')
                .replace(/\bATK\b/g, 'ATQ')
                .replace(/\bAct I\b/g, 'Acto I')
                .replace(/\bAct II\b/g, 'Acto II')
                .replace(/\bMech:/g, 'Mecánica:')
                .replace(/\bTheme:/g, 'Tema:')
                .replace(/\bWeak:/g, 'Débil a:')
                .replace(/\bResist:/g, 'Resiste:');
        } else {
            translated = translated
                .replace(/\bVida\b/g, 'HP')
                .replace(/\bATQ\b/g, 'ATK')
                .replace(/\bActo I\b/g, 'Act I')
                .replace(/\bActo II\b/g, 'Act II')
                .replace(/\bMecánica:/g, 'Mech:')
                .replace(/\bTema:/g, 'Theme:')
                .replace(/\bDébil a:/g, 'Weak:')
                .replace(/\bResiste:/g, 'Resist:');
        }
        if (translated === trimmed) return original;
        const lead = original.match(/^\s*/)?.[0] || '';
        const tail = original.match(/\s*$/)?.[0] || '';
        return lead + translated + tail;
    }
    function applyForgeTranslations(root) {
        if (!root) return;
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        let node;
        while ((node = walker.nextNode())) {
            const next = translateForgeText(node.nodeValue);
            if (next !== node.nodeValue) node.nodeValue = next;
        }
        root.querySelectorAll('[placeholder],[title],[aria-label]').forEach(function (el) {
            ['placeholder', 'title', 'aria-label'].forEach(function (attr) {
                if (el.hasAttribute(attr)) {
                    const next = translateForgeText(el.getAttribute(attr));
                    if (next !== el.getAttribute(attr)) el.setAttribute(attr, next);
                }
            });
        });
    }
    window.__forgeRefreshLanguage = function () {
        applyForgeTranslations(overlay);
        if (window.__forgeOpen && typeof renderActiveCategory === 'function') {
            try { renderActiveCategory(); } catch (e) {}
        }
    };
    const forgeTextObserver = new MutationObserver(function () {
        applyForgeTranslations(overlay);
    });
    forgeTextObserver.observe(overlay, { childList: true, subtree: true, characterData: true });
    const forgeLangObserver = new MutationObserver(function () {
        window.__forgeRefreshLanguage();
    });
    forgeLangObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['lang'] });
    applyForgeTranslations(overlay);
    const HERO_NAMES = ['HERO_BRYNN', 'HERO_SYRUS', 'HERO_GALADEN', 'HERO_VAERIX', 'HERO_KEHLI', 'HERO_CHANCE'];
    const HERO_LABELS = { 'HERO_BRYNN': 'Brynn', 'HERO_SYRUS': 'Syrus', 'HERO_GALADEN': 'Galaden', 'HERO_VAERIX': 'Vaerix', 'HERO_KEHLI': 'Kehli', 'HERO_CHANCE': 'Chance', 'HERO_SHARED': 'Shared' };
    const HERO_weapons = { 'HERO_BRYNN': ['Sword', 'Warhammer'], 'HERO_SYRUS': ['Staff', 'Wand'], 'HERO_GALADEN': ['DualBlades', 'Bow'], 'HERO_VAERIX': ['Warbell', 'Spear'], 'HERO_KEHLI': ['Hammer', 'Crossbow'], 'HERO_CHANCE': ['Gauntlet', 'ThrowingKnives'], 'HERO_SHARED': ['Rune'] };
    let selectedHero = 'HERO_BRYNN';
    let activeCat = 'weaponinv';
    let selected = null;
    const carIdx = {};
    function partVariants(cls, slot) { return state.weaponParts.filter(function (w) { return w.class === cls && w.slot === slot; }).sort(function (a, b) { return a.id > b.id ? 1 : -1; }); }
    function isDefaultPart(cls, slot, id) {
  id = String(id || '');
  if (/^CUSTOM_/i.test(id)) return false;
  if (slot === 'A') return /_1$/i.test(id);
  if (slot === 'B' || slot === 'C') return /_0$/i.test(id);
  return false;
}
    function inStartInv(id) { try {
        return !!(typeof camp !== 'undefined' && camp.start && Array.isArray(camp.start.items) && camp.start.items.some(function (i) { return i.id === id; }));
    }
    catch (e) {
        return false;
    } }
    function setStartInv(id, on) { try {
        if (on && typeof isHiddenPoolItem === 'function' && isHiddenPoolItem(id)) return;
        if (typeof camp === 'undefined' || !camp)
            return;
        camp.start = camp.start || { items: [] };
        if (!Array.isArray(camp.start.items))
            camp.start.items = [];
        if (on) {
            if (fgIsItemReward(id) && fgReservedHas(fgItemKey(id))) {
                alert('That item is reserved for a feat (see Reserved). Release it there first.');
                return;
            }
            if (!camp.start.items.some(function (i) { return i.id === id; }))
                camp.start.items.push({ id: id, qty: 1 });
        }
        else {
            camp.start.items = camp.start.items.filter(function (i) { return i.id !== id; });
        }
        if (typeof renderRight === 'function')
            renderRight();
    }
    catch (e) { } }
    const classes = Array.from(new Set(state.weaponParts.map(function (x) { return x.class; }))).sort();
    function renderList() {
        const q = (overlay.querySelector('#forgeSearch').value || '').toLowerCase();
        const list = overlay.querySelector('#forgeList');
        list.innerHTML = '';
        state.weaponParts.slice().sort(function (a, b) { return a.id > b.id ? 1 : -1; }).filter(function (p) { return !q || String(p.id).toLowerCase().includes(q) || String(((typeof L === 'function') ? L(p, 'name') : (p.name || p.name_en)) || '').toLowerCase().includes(q); }).forEach(function (p) {
            const d = document.createElement('div');
            d.style.cssText = 'padding:8px;margin-bottom:4px;background:var(--panel2);border-radius:4px;cursor:pointer;display:flex;align-items:center;gap:8px;font-size:13px;';
            if (p.id === selected)
                d.style.outline = '1px solid var(--torch)';
            const img = document.createElement('img');
// Parse part ID which is in format "WeaponType|Slot|PartName"
// e.g., "Bow|C|Direvine Arrow Plus" - convert to proper image path
const parts = p.id.split("|");
const weaponType = parts[0] || "";
const slot = parts[1] || "";
// Map weapon type to image file prefix
// The PART_EFFECTS keys use mixed case (Sword, Warhammer) and ThrowingKnives
// The image files use uppercase (SWORD, WARHAMMER, THROWING_KNIVES)
const typeMap = {
  "sword": "SWORD", "sword_": "SWORD", "ThrowingKnives": "THROWING_KNIVES",
  "warhammer": "WARHAMMER", "warbell": "WARBELL",
  "staff": "STAFF", "wand": "WAND", "dualblades": "DUAL_BLADES",
  "bow": "BOW", "crossbow": "CROSSBOW", "gauntlet": "GAUNTLET",
  "spear": "SPEAR", "hammer": "HAMMER", "knives": "KNIVES"
};
const typeKey = typeMap[weaponType.toLowerCase()] || weaponType.toUpperCase();
const slotUpper = slot.toUpperCase();
// Use number 5 (Plus/upgraded version) if part name contains "Plus", otherwise use 1
const imgNum = p.id.includes("Plus") || p.id.includes(" +") ? 5 : 1;
img.src = "../img/weapon/WEAPON_PART_" + slotUpper + "_" + typeKey + "_" + imgNum + ".png";
img.onerror = function () { img.style.display = 'none'; };
            const span = document.createElement('span');
            span.textContent = p.id;
            d.appendChild(img);
            d.appendChild(span);
            d.addEventListener('click', function () { selected = p.id; renderAll(); });
            list.appendChild(d);
        });
    }
    function makeSelect(id, values, cur) { let h = '<select id="' + id + '" style="width:100%;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;margin-top:4px;box-sizing:border-box;">'; values.forEach(function (v) { h += '<option value="' + esc(v) + '"' + (v === cur ? ' selected' : '') + '>' + esc(v) + '</option>'; }); h += '</select>'; return h; }
    function fields(p) {
        return '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">ID</label><input id="wId" value="' + esc(p.id) + '" style="width:100%;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">Name (ES)</label><input id="wName" value="' + esc(p.name) + '" style="width:100%;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">Name (EN)</label><input id="wNameEn" value="' + esc(p.name_en) + '" style="width:100%;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">Class</label>' + makeSelect('wClass', classes, p.class) +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">Slot</label>' + makeSelect('wSlot', ['A', 'B', 'C'], p.slot) +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;"><input id="wUpgraded" type="checkbox"' + (p.upgrade ? ' checked' : '') + ' style="margin-right:6px;">Upgraded</label>' +
            '<label style="display:block;font-size:12px;color:var(--dim);margin-top:10px;">Flavor text</label><textarea id="wText" style="width:100%;min-height:48px;padding:6px 8px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' + esc(p.text || partFlavor(p)) + '</textarea>' +
            '<div style="margin-top:12px;display:flex;gap:8px;">' +
            '<button id="wSave" style="background:var(--torch);color:var(--ink);font-weight:600;padding:6px 12px;border:0;border-radius:4px;cursor:pointer;">Save</button>' +
            '<button id="wDup" style="background:var(--edge);color:var(--text);padding:6px 12px;border:1px solid var(--edge);border-radius:4px;cursor:pointer;">Duplicate</button>' +
            '<button id="wDel" style="background:var(--edge);color:var(--text);padding:6px 12px;border:1px solid var(--edge);border-radius:4px;cursor:pointer;">Delete</button>' +
            '</div>' +
            '<p id="wMsg" style="color:var(--verd);font-size:12px;margin-top:8px;"></p>';
    }
    function bindEditor(p, root) {
        const scope = root || overlay;
        const q = function (id) { return (scope == overlay) ? overlay.querySelector('#' + id) : document.getElementById(id); };
        const msg = q('wMsg');
        const sync = function () {
            p.id = q('wId').value;
            p.name = q('wName').value;
            p.name_en = q('wNameEn').value;
            p.class = q('wClass').value;
            p.slot = q('wSlot').value;
            p.upgrade = q('wUpgraded').checked;
            p.text = q('wText').value;
        };
        ['wId', 'wName', 'wNameEn', 'wClass', 'wSlot', 'wUpgraded', 'wText'].forEach(function (id) { const el = q(id); if (el)
            el.addEventListener('input', sync); });
        const dup = q('wDup');
        if (dup)
            dup.addEventListener('click', function () { sync(); const c = clone(p); c.id = p.id + '_COPY'; state.weaponParts.push(c); selected = c.id; persist(); renderAll(); });
        const del = q('wDel');
        if (del)
            del.addEventListener('click', function () { state.weaponParts = state.weaponParts.filter(function (x) { return x !== p; }); selected = null; persist(); renderAll(); if (typeof dlg !== 'undefined' && dlg && dlg.close)
                dlg.close(); });
        const save = q('wSave');
        if (save)
            save.addEventListener('click', function () { sync(); persist(); if (msg)
                msg.textContent = 'Saved'; });
    }
    function renderEditorTarget() {
        const e = overlay.querySelector('#forgeEditor');
        if (!e)
            return;
        const p = state.weaponParts.find(function (x) { return x.id === selected; });
        if (!p) {
            e.innerHTML = '';
            return;
        }
        e.innerHTML = fields(p);
        bindEditor(p);
    }
    function forgeAllowedAct2() { try {
        return !!(typeof camp !== "undefined" && camp && camp.meta && (camp.meta.act !== "I" || !!camp.meta.requiresAct2));
    }
    catch (e) {
        return false;
    } }
    function forgeTopDefaultStartInv() {
        try {
            camp.start = camp.start || { items: [] };
            const defaultParts = ["WEAPON_PART_A_KNIVES_1", "WEAPON_PART_A_WAND_1", "WEAPON_PART_A_DUAL_BLADES_1", "WEAPON_PART_A_BOW_1", "WEAPON_PART_A_WARBELL_1", "WEAPON_PART_A_SPEAR_1", "WEAPON_PART_A_HAMMER_1", "WEAPON_PART_A_SWORD_1", "WEAPON_PART_A_WARHAMMER_1", "WEAPON_PART_A_STAFF_1", "WEAPON_PART_A_CROSSBOW_1", "WEAPON_PART_A_GAUNTLET_1"];
            defaultParts.forEach(function (id) {
                // Checks if: 1. Base item is not selected AND 2. No upgrade (starts with baseID_) is selected in the starting inventory.
                if (!camp.start.items.some(function (i) { return i.id === id; }) && !camp.start.items.some(function (i) { return i.id.startsWith(id + '_'); })) {
                    if (fgReservedHas(fgItemKey(id))) return;
                    camp.start.items.push({ id: id, qty: 1 });
                }
            });
            // Starting skills: the cards every hero starts with.
            camp.start.skills = Array.isArray(camp.start.skills) ? camp.start.skills : [];
            FG_STARTING_SKILLS.forEach(function (id) { if (camp.start.skills.indexOf(id) < 0) camp.start.skills.push(id); });
            // Reserved: every item-type feat reward (skills are not inventory items), plus the extra fixed list.
            // Duplicates are skipped, so clicking this more than once never repeats an entry.
            camp.start.reservedItems = Array.isArray(camp.start.reservedItems) ? camp.start.reservedItems : [];
            const checkedFeats = camp.start.feats || [];
            const featRewardItems = Object.keys(FG_FEAT_REWARD_IDS)
                .filter(function (k) { return checkedFeats.indexOf(k) < 0 || fgStillNeeded(fgItemKey(FG_FEAT_REWARD_IDS[k]), k); })
                .map(function (k) { return FG_FEAT_REWARD_IDS[k]; })
                .filter(function (r) { return fgRewardIsItem(r) && !/^SKILL_/i.test(String(r)); });
            featRewardItems.concat(FG_DEFAULT_RESERVED_EXTRA).forEach(function (id) {
                if (camp.start.reservedItems.indexOf(id) === -1)
                    camp.start.reservedItems.push(id);
            });
        }
        catch (e) {
            // Existing error handling flow
        }
        if (typeof renderRight === "function") {
            renderRight();
        }
        renderActiveCategory();
    }
    function clearAllStartInv() { try {
        camp.start = camp.start || { items: [] };
        camp.start.items = [];
    }
    catch (e) { } if (typeof renderRight === 'function')
        renderRight(); renderActiveCategory(); }
    function renderArmorCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        const gear = ((typeof DATA !== 'undefined' && Array.isArray(DATA.gear)) ? DATA.gear.filter(function (g) { return g.kind === 'armor'; }) : []);
        const families = [];
        const seen = new Set();
        gear.forEach(function (g) {
            const m = String(g.id || '').match(/^ARMOR_[0-9]+/i);
            if (m && !seen.has(m[0])) {
                seen.add(m[0]);
                families.push(m[0].toUpperCase());
            }
        });
        families.sort(function (a, b) { return a.localeCompare(b, undefined, { numeric: true }); });
        const familyRows = families.map(function (fam) {
            const baseId = fam;
            const plusId = fam + '_PLUS';
            const g = gear.find(function (x) { return x.id === baseId; }) || gear.find(function (x) { return x.id === plusId; });
            const name = prettyName((typeof L === 'function' && g) ? L(g, 'name') : (g && (g.name || g.name_en) || fam));
            const baseOwned = inStartInv(baseId);
            const plusOwned = inStartInv(plusId);
            const act = (typeof itemActOf === 'function') ? itemActOf({ id: baseId }) : 1;
            const baseData = gear.find(function (x) { return x.id === baseId; });
            const img = baseData ? '<img src="../img/armor/' + baseId + '.png" style="width:64px;height:64px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:8px;" onerror="this.style.display=&quot;none&quot;;">' : '';
            return { act: act, html: '<div style="padding:8px;margin-bottom:6px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;">' +
                    img +
                    '<div style="flex:1;min-width:140px;">' + esc(name) + '<br style="clear:both;"> <span style="color:var(--dim);font-size:11px;">' + baseId + '</span>' + (act >= 2 ? '<span style="display:inline-block;border:1px solid var(--torch);color:var(--torch);border-radius:4px;padding:0 6px;font-size:11px;margin-left:6px;vertical-align:middle;">Act II</span>' : '') + '</div>' +
                    '<div style="display:flex;flex-direction:column;gap:4px;align-items:flex-start;">' +
                    '<label style="display:flex;align-items:center;gap:4px;font-size:12px;' + (plusOwned ? 'opacity:.45;' : '') + '"><input type="checkbox" data-startid="' + baseId + '" ' + (baseOwned ? 'checked' : '') + (plusOwned ? ' disabled' : '') + '> Base</label>' +
                    '<label style="display:flex;align-items:center;gap:4px;font-size:12px;"><input type="checkbox" data-startid="' + plusId + '" ' + (plusOwned ? 'checked' : '') + '> Upgraded</label>' +
                    '</div>' +
                    '</div>' };
        });
        const act1Rows = familyRows.filter(function (r) { return r.act < 2; }).map(function (r) { return r.html; }).join('');
        const act2Rows = familyRows.filter(function (r) { return r.act >= 2; }).map(function (r) { return r.html; }).join('');
        const allowedAct2 = forgeAllowedAct2();
        main.innerHTML =
            '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
                '<button id="forgeAddAllBase" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Add all base</button>' +
                '<button id="forgeAddAllUpgraded" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Add all upgraded</button>' +
                '<button id="forgeClearPage" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Clear</button>' +
                '</div>' +
                '<div style="padding:10px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;max-width:1080px;margin:0 auto;">' +
                '<h2 style="margin:0 0 6px 0;font-size:16px;">Armor</h2>' +
                '<h3 style="margin:12px 0 6px 0;font-size:14px;color:var(--torch);">Act I</h3>' +
                '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(380px,1fr));gap:8px;">' + (act1Rows || '<p style="color:var(--dim);">No items found.</p>') + '</div>' +
                (allowedAct2 ? '<h3 style="margin:14px 0 6px 0;font-size:14px;color:var(--torch);">Act II</h3>' +
                '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(380px,1fr));gap:8px;">' + (act2Rows || '<p style="color:var(--dim);">No items found.</p>') + '</div>' : '') +
                '</div>' +
                '<div id="forgeEditor" style="margin-top:12px;"></div>';
        main.querySelectorAll('input[data-startid]').forEach(function (cb) {
            cb.addEventListener('change', function () { var id = cb.getAttribute('data-startid'); if (cb.checked && /_PLUS$/i.test(id)) {
                setStartInv(id.replace(/_PLUS$/i, ''), false);
            } setStartInv(id, cb.checked); renderArmorCategory(); });
        });
        const addBaseBtn = main.querySelector('#forgeAddAllBase');
        if (addBaseBtn)
            addBaseBtn.addEventListener('click', function () { families.forEach(function (fam) { const act = (typeof itemActOf === 'function') ? itemActOf({ id: fam }) : 1; if (act >= 2 && !allowedAct2)
                return; if ((camp.start.items || []).some(function (i) { return i.id === (fam + '_PLUS') || i.id === (fam + '_UPGRADED'); }))
                return; setStartInv(fam, true); }); renderArmorCategory(); });
        const addUpgradedBtn = main.querySelector('#forgeAddAllUpgraded');
        if (addUpgradedBtn)
            addUpgradedBtn.addEventListener('click', function () { families.forEach(function (fam) { const act = (typeof itemActOf === 'function') ? itemActOf({ id: fam }) : 1; if (act >= 2 && !allowedAct2)
                return; setStartInv(fam + '_PLUS', true); setStartInv(fam, false); }); renderArmorCategory(); });
        const clearBtn = main.querySelector('#forgeClearPage');
        if (clearBtn)
            clearBtn.addEventListener('click', function () { main.querySelectorAll('input[data-startid]').forEach(function (cb) { setStartInv(cb.getAttribute('data-startid'), false); }); renderArmorCategory(); });
    }
    function renderTrinketsCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main) return;
        const gear = (DATA.gear || []).filter(function (g) { return g.kind === 'trinket'; });
        const families = [];
        const seen = new Set();
        gear.forEach(function (g) {
            const m = String(g.id || '').match(/^(TRINKET[0-9]+_ID|CUSTOM_TRINKET_[0-9]+)/i);
            if (!m) return;
            const fam = m[0].toUpperCase();
            if (!seen.has(fam)) { seen.add(fam); families.push(fam); }
        });
        families.sort(function (a, b) { return a.localeCompare(b, undefined, { numeric: true }); });
        const allowedAct2 = forgeAllowedAct2();
        const familyRows = families.map(function (fam) {
            const baseId = fam;
            const plusId = fam + '_PLUS';
            const g = gear.find(function (x) { return x.id === baseId; }) || gear.find(function (x) { return x.id === plusId; });
            const name = prettyName(g ? (typeof L === 'function' ? L(g, 'name') : (g.name || g.name_en)) : fam);
            const baseOwned = inStartInv(baseId);
            const plusOwned = inStartInv(plusId);
            const act = itemActOf({ id: baseId });
            const isCustom = /^CUSTOM_/i.test(baseId);
            const img = '<img src="../img/trinket/' + esc(artBase(baseId)) + '.png" style="width:64px;height:64px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:8px;" onerror="this.style.display=&quot;none&quot;;">';
            return {
                act: act,
                html: '<div style="padding:8px;margin-bottom:6px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;">' +
                    img +
                    '<div style="flex:1;min-width:140px;">' + esc(name) + '<br><span style="color:var(--dim);font-size:11px;">' + esc(baseId) + '</span>' + (act >= 2 ? '<span style="display:inline-block;border:1px solid var(--torch);color:var(--torch);border-radius:4px;padding:0 6px;font-size:11px;margin-left:6px;vertical-align:middle;">Act II</span>' : '') + '</div>' +
                    '<div style="display:flex;flex-direction:column;gap:4px;align-items:flex-start;">' +
                    '<label style="display:flex;align-items:center;gap:4px;font-size:12px;' + (plusOwned ? 'opacity:.45;' : '') + '"><input type="checkbox" data-startid="' + esc(baseId) + '" ' + (baseOwned ? 'checked' : '') + (plusOwned ? ' disabled' : '') + '> Base</label>' +
                    '<label style="display:flex;align-items:center;gap:4px;font-size:12px;"><input type="checkbox" data-startid="' + esc(plusId) + '" ' + (plusOwned ? 'checked' : '') + '> Upgraded</label>' +
                    '</div>' +
                    '<button class="sm" data-custedit="' + esc(baseId) + (isCustom ? '' : '|trinket') + '" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">' + (isCustom ? 'Edit' : 'Copy') + '</button>' +
                    '</div>'
            };
        });
        const act1Rows = familyRows.filter(function (r) { return r.act < 2; }).map(function (r) { return r.html; }).join('');
        const act2Rows = familyRows.filter(function (r) { return r.act >= 2; }).map(function (r) { return r.html; }).join('');
        main.innerHTML =
            '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
                '<button id="forgeAddAllBase" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Add all base</button>' +
                '<button id="forgeAddAllUpgraded" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Add all upgraded</button>' +
                '<button id="forgeClearPage" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Clear</button>' +
            '</div>' +
            '<div style="padding:10px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;max-width:1080px;margin:0 auto;">' +
                '<h2 style="margin:0 0 6px 0;font-size:16px;">Trinkets</h2>' +
                '<h3 style="margin:12px 0 6px 0;font-size:14px;color:var(--torch);">Act I</h3>' +
                '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(380px,1fr));gap:8px;">' + (act1Rows || '<p style="color:var(--dim);">No items found.</p>') + '</div>' +
                (allowedAct2 ? '<h3 style="margin:14px 0 6px 0;font-size:14px;color:var(--torch);">Act II</h3>' +
                '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(380px,1fr));gap:8px;">' + (act2Rows || '<p style="color:var(--dim);">No items found.</p>') + '</div>' : '') +
                '</div>' +
            '<div id="forgeEditor" style="margin-top:12px;"></div>';
        main.querySelectorAll('input[data-startid]').forEach(function (cb) {
            cb.addEventListener('change', function () {
                const id = cb.getAttribute('data-startid');
                if (cb.checked && /_PLUS$/i.test(id)) setStartInv(id.replace(/_PLUS$/i, ''), false);
                setStartInv(id, cb.checked);
                renderTrinketsCategory();
            });
        });
        const addBaseBtn = main.querySelector('#forgeAddAllBase');
        if (addBaseBtn) addBaseBtn.addEventListener('click', function () {
            families.forEach(function (fam) {
                const act = itemActOf({ id: fam });
                if (act >= 2 && !allowedAct2) return;
                if ((camp.start.items || []).some(function (i) { return i.id === fam + '_PLUS'; })) return;
                setStartInv(fam, true);
            });
            renderTrinketsCategory();
        });
        const addUpgradedBtn = main.querySelector('#forgeAddAllUpgraded');
        if (addUpgradedBtn) addUpgradedBtn.addEventListener('click', function () {
            families.forEach(function (fam) {
                const act = itemActOf({ id: fam });
                if (act >= 2 && !allowedAct2) return;
                setStartInv(fam + '_PLUS', true);
                setStartInv(fam, false);
            });
            renderTrinketsCategory();
        });
        const clearBtn = main.querySelector('#forgeClearPage');
        if (clearBtn) clearBtn.addEventListener('click', function () {
            main.querySelectorAll('input[data-startid]').forEach(function (cb) { setStartInv(cb.getAttribute('data-startid'), false); });
            renderTrinketsCategory();
        });
    }
    const ENEMY_TYPE_CAPS = { "0": { "family_name": "Uthuk Berserker", "cap": 4, "act": 1, "member_ids": ["ENEMY_BERSERKER_1", "ENEMY_BERSERKER_0", "ENEMY_Q4_VAGABOND", "ENEMY_EVIL_GALADEN", "ENEMY_BERSERKER_FLAYED"], "faction": "Uthuk Y'llan", "notes": "No heavy armor.", "weak_to": { "ENEMY_BERSERKER_1": ["Pierce", "Aquos"], "ENEMY_BERSERKER_0": ["Pierce"], "ENEMY_Q4_VAGABOND": ["Slash", "Lumos"], "ENEMY_EVIL_GALADEN": ["Pierce", "Aquos"], "ENEMY_BERSERKER_FLAYED": ["Pierce", "Aquos", "Terros"] } }, "1": { "family_name": "Bandit", "cap": 4, "act": 1, "member_ids": ["ENEMY_WARY_BANDIT_1", "ENEMY_BANDIT_CRAZED_1", "ENEMY_BANDIT_RUNEBLADE_1", "ENEMY_BANDIT_SHADOWALK_1", "ENEMY_Q11_OUTLAW_PRINCE", "ENEMY_Q7_BANDIT_SNIPER", "ENEMY_EVIL_CHANCE", "ENEMY_GILLIAM_1", "ENEMY_BANDIT_BARONIAL_1", "ENEMY_BANDIT_BARONIAL_ARBALESTER_1", "ENEMY_BANDIT_SNIPER_1", "ENEMY_BOSS_ORBAN"], "faction": "Wilds", "notes": "Cheap leather/cloth armor. Tamalir markets.", "weak_to": { "ENEMY_WARY_BANDIT_1": ["Pierce", "Anemos"], "ENEMY_BANDIT_CRAZED_1": ["Pierce", "Anemos", "Aquos"], "ENEMY_BANDIT_RUNEBLADE_1": ["Pierce", "Anemos", "Umbros"], "ENEMY_BANDIT_SHADOWALK_1": ["Pierce", "Anemos", "Lumos"], "ENEMY_Q11_OUTLAW_PRINCE": ["Pierce", "Anemos"], "ENEMY_Q7_BANDIT_SNIPER": ["Pierce", "Anemos", "Umbros"], "ENEMY_EVIL_CHANCE": ["Pierce", "Anemos"], "ENEMY_GILLIAM_1": ["Slash", "Mortos", "Fortunos"], "ENEMY_BANDIT_BARONIAL_1": ["Pierce", "Anemos", "Mortos"], "ENEMY_BANDIT_BARONIAL_ARBALESTER_1": ["Pierce", "Fortunos", "Mortos"], "ENEMY_BANDIT_SNIPER_1": ["Pierce", "Fortunos", "Anemos"], "ENEMY_BOSS_ORBAN": ["Pierce", "Aquos", "Fortunos"] } }, "2": { "family_name": "Zealot", "cap": 4, "act": 1, "member_ids": ["ENEMY_ZEALOT_1", "ENEMY_ZEALOT_A2_NAMED", "ENEMY_ZEALOT_BARONIAL_1", "ENEMY_ZEALOT_CRIMSON_1", "ENEMY_ZEALOT_DREAD_1", "ENEMY_ZEALOT_PALE_1", "ENEMY_ZEALOT_RUNE_OF_BLADES", "ENEMY_ZEALOT_SQ2", "ENEMY_EVIL_SYRUS", "Q13_ENEMY_FLAME_ZEALOT", "ENEMY_BOSS_GREYSDON", "ENEMY_Q4_HERMIT", "ENEMY_Q4_IGOR", "ENEMY_S2_NECROMANCER", "Q13_ENEMY_GREYSDON"], "faction": "Uthuk Y'llan", "notes": "Guards Uthuk villages/strongholds. (reclassified from an inconsistent \"Wilds (Uthuk-aligned)\" label to match the exact faction string quest files use.)", "weak_to": { "ENEMY_ZEALOT_1": ["Slash", "Ignos"], "ENEMY_ZEALOT_A2_NAMED": ["Slash", "Ignos", "Vigos"], "ENEMY_ZEALOT_BARONIAL_1": ["Slash", "Anemos", "Aquos"], "ENEMY_ZEALOT_CRIMSON_1": ["Slash", "Ignos", "Aquos"], "ENEMY_ZEALOT_DREAD_1": ["Slash", "Ignos", "Umbros"], "ENEMY_ZEALOT_PALE_1": ["Slash", "Ignos", "Lumos"], "ENEMY_ZEALOT_RUNE_OF_BLADES": ["Ignos", "Terros"], "ENEMY_ZEALOT_SQ2": ["Slash", "Ignos", "Lumos"], "ENEMY_EVIL_SYRUS": ["Slash", "Ignos"], "Q13_ENEMY_FLAME_ZEALOT": ["Pierce", "Aquos"], "ENEMY_BOSS_GREYSDON": ["Slash", "Ignos", "Umbros"], "ENEMY_Q4_HERMIT": ["Slash"], "ENEMY_Q4_IGOR": ["Slash"], "ENEMY_S2_NECROMANCER": ["Slash"], "Q13_ENEMY_GREYSDON": ["Aquos", "Umbros"] } }, "3": { "family_name": "Golem", "cap": 2, "act": 1, "member_ids": ["ENEMY_GOLEM_1", "ENEMY_GOLEM_A2_NAMED", "ENEMY_GOLEM_BARONIAL_1", "ENEMY_GOLEM_MISTWALKER_1", "ENEMY_GOLEM_Q2", "ENEMY_GOLEM_RAGESTONE_1", "ENEMY_GOLEM_RUNEBOUND_1", "ENEMY_S2_GOLEM", "ENEMY_EVIL_KEHLI", "ENEMY_DELPHYNDRAS_MISTAKE", "ENEMY_BACKBREAKER_1"], "faction": "Wilds", "notes": "Highmont Fortress. (label normalized from \"Wilds/Citadel\" to the exact faction string quest files use.)", "weak_to": { "ENEMY_GOLEM_1": ["Crush", "Aquos"], "ENEMY_GOLEM_A2_NAMED": ["Crush", "Aquos", "Terros"], "ENEMY_GOLEM_BARONIAL_1": ["Crush", "Aquos", "Mortos"], "ENEMY_GOLEM_MISTWALKER_1": ["Crush", "Aquos", "Lumos"], "ENEMY_GOLEM_Q2": ["Crush", "Aquos"], "ENEMY_GOLEM_RAGESTONE_1": ["Crush", "Aquos", "Ignos"], "ENEMY_GOLEM_RUNEBOUND_1": ["Crush", "Aquos", "Umbros"], "ENEMY_S2_GOLEM": ["Crush"], "ENEMY_EVIL_KEHLI": ["Crush", "Aquos"], "ENEMY_DELPHYNDRAS_MISTAKE": ["Crush", "Aquos", "Ignos"], "ENEMY_BACKBREAKER_1": ["Aquos", "Umbros"] } }, "4": { "family_name": "Fae", "cap": 2, "act": 1, "member_ids": ["ENEMY_FAE_1", "ENEMY_FAE_A2_NAMED", "ENEMY_FAE_HEATH_SPAWN", "ENEMY_FAE_MIST_SPAWN", "ENEMY_FAE_RU_SPAWN"], "faction": "Wilds", "notes": "Frostgate/Forthyn highlands, illusion stealth.", "weak_to": { "ENEMY_FAE_1": ["Crush", "Terros"], "ENEMY_FAE_A2_NAMED": ["Crush", "Terros"], "ENEMY_FAE_HEATH_SPAWN": ["Crush", "Terros", "Umbros"], "ENEMY_FAE_MIST_SPAWN": ["Crush", "Terros", "Lumos"], "ENEMY_FAE_RU_SPAWN": ["Crush", "Terros", "Aquos"] } }, "5": { "family_name": "Wolf", "cap": 3, "act": 1, "member_ids": ["ENEMY_SUMMONED_WOLF", "ENEMY_WOLF_1", "ENEMY_WOLF_BARONIAL_1", "ENEMY_WOLF_ELDERBONE", "ENEMY_WOLF_PUTRID", "ENEMY_WOLF_RED_EYED", "ENEMY_BOSS_ONE_FANG", "ENEMY_WOLF_S2"], "faction": "Wilds", "notes": "Woodland regions near Kell baronies.", "weak_to": { "ENEMY_SUMMONED_WOLF": ["Slash", "Anemos"], "ENEMY_WOLF_1": ["Slash", "Anemos"], "ENEMY_WOLF_BARONIAL_1": ["Slash", "Anemos", "Mortos"], "ENEMY_WOLF_ELDERBONE": ["Slash", "Anemos", "Umbros"], "ENEMY_WOLF_PUTRID": ["Slash", "Anemos", "Lumos"], "ENEMY_WOLF_RED_EYED": ["Slash", "Anemos", "Aquos"], "ENEMY_BOSS_ONE_FANG": ["Slash", "Anemos"], "ENEMY_WOLF_S2": ["Slash", "Ignos"] } }, "6": { "family_name": "Specter", "cap": 2, "act": 1, "member_ids": ["ENEMY_Q12_SPECTER", "ENEMY_SPECTER_1", "ENEMY_SPECTER_A2_NAMED", "ENEMY_SPECTER_DEATHBORN", "ENEMY_SPECTER_RUNEMARKED", "ENEMY_SUMMONED_SPECTER", "ENEMY_WRATHFUL_SPECTER", "Q8_GYLDREN"], "faction": "Waiqar's Undead Host", "notes": "Physical weapons pass through spectral forms.", "weak_to": { "ENEMY_Q12_SPECTER": [], "ENEMY_SPECTER_1": ["Anemos", "Lumos"], "ENEMY_SPECTER_A2_NAMED": ["Anemos", "Lumos", "Vigos"], "ENEMY_SPECTER_DEATHBORN": ["Anemos", "Lumos", "Umbros"], "ENEMY_SPECTER_RUNEMARKED": ["Anemos", "Lumos", "Umbros"], "ENEMY_SUMMONED_SPECTER": ["Anemos", "Lumos"], "ENEMY_WRATHFUL_SPECTER": ["Aquos", "Terros"], "Q8_GYLDREN": ["Anemos", "Lumos", "Umbros"] } }, "7": { "family_name": "Wight", "cap": 4, "act": 1, "member_ids": ["ENEMY_WIGHT_1", "ENEMY_WIGHT_BLOODGUARD", "ENEMY_EVIL_BRYNN"], "faction": "Waiqar's Undead Host", "notes": "Undead reinforcements, corrupted battlefields.", "weak_to": { "ENEMY_WIGHT_1": ["Crush", "Lumos"], "ENEMY_WIGHT_BLOODGUARD": ["Crush", "Lumos", "Toxos"], "ENEMY_EVIL_BRYNN": ["Crush", "Lumos"] } }, "8": { "family_name": "Hybrid Harbinger", "cap": 4, "act": 1, "member_ids": ["ENEMY_HARBINGER_1", "ENEMY_HARBINGER_BARONIAL_1", "ENEMY_HARBINGER_SELLSWORD", "ENEMY_HARBINGER_VANGUARD_1", "ENEMY_FIREBREATHER", "ENEMY_LT_DRYS", "ENEMY_LT_EIZ", "ENEMY_LT_ZERAI", "ENEMY_BOSS_XAIN", "ENEMY_EVIL_VAERIX"], "faction": "Dragon-Kin", "notes": "Leathery wings are the vulnerability point.", "weak_to": { "ENEMY_HARBINGER_1": ["Pierce", "Umbros"], "ENEMY_HARBINGER_BARONIAL_1": ["Pierce", "Mortos"], "ENEMY_HARBINGER_SELLSWORD": ["Pierce", "Toxos"], "ENEMY_HARBINGER_VANGUARD_1": ["Slash", "Pierce", "Umbros"], "ENEMY_FIREBREATHER": ["Pierce", "Umbros"], "ENEMY_LT_DRYS": ["Pierce", "Umbros"], "ENEMY_LT_EIZ": ["Pierce", "Umbros"], "ENEMY_LT_ZERAI": ["Pierce", "Umbros"], "ENEMY_BOSS_XAIN": ["Slash", "Umbros"], "ENEMY_EVIL_VAERIX": ["Pierce", "Umbros"] } }, "9": { "family_name": "Hybrid Centurion", "cap": 1, "act": 1, "member_ids": ["ENEMY_CENTURIAN_3", "ENEMY_CENTURIAN_VANGUARD_1", "ENEMY_Q13_XENITH", "UNUSED_ENEMY_Q14_XENITH", "ENEMY_Q14_XENITH", "ENEMY_Q7_XENITH", "ENEMY_DRAGON_SCULPT", "ENEMY_BOSS_NAZGESH", "ENEMY_Q8_XENITH"], "faction": "Dragon-Kin", "notes": "Thick plate-like scales.", "weak_to": { "ENEMY_CENTURIAN_3": ["Aquos", "Umbros"], "ENEMY_CENTURIAN_VANGUARD_1": ["Aquos", "Umbros"], "ENEMY_Q13_XENITH": ["Aquos", "Umbros"], "UNUSED_ENEMY_Q14_XENITH": ["Aquos", "Umbros"], "ENEMY_Q14_XENITH": ["Aquos", "Umbros"], "ENEMY_Q7_XENITH": ["Aquos", "Umbros"], "ENEMY_DRAGON_SCULPT": ["Pierce"], "ENEMY_BOSS_NAZGESH": ["Vigos", "Umbros"], "ENEMY_Q8_XENITH": ["Aquos", "Umbros"] } }, "10": { "family_name": "Uthuk Blood Witch", "cap": 4, "act": 1, "member_ids": ["ENEMY_BLOOD_SISTER_1", "ENEMY_BLOOD_SISTER_NIGHT", "ENEMY_BLOOD_SISTER_UNDEAD", "ENEMY_INTRO_BOSS", "ENEMY_BOSS_EURTH", "ENEMY_MISTWITCH", "ENEMY_Q12_NE_KRUL_1", "ENEMY_Q12_NE_KRUL_2", "ENEMY_Q8_BOSS_NE'KRUL", "ENEMY_Q8_E2_BOSS_UTHUK", "ENEMY_Q9_NEKRUL"], "faction": "Uthuk Y'llan", "notes": "Blood/void corruption rituals at ruined strongholds.", "weak_to": { "ENEMY_BLOOD_SISTER_1": ["Slash", "Aquos"], "ENEMY_BLOOD_SISTER_NIGHT": ["Slash", "Aquos", "Terros"], "ENEMY_BLOOD_SISTER_UNDEAD": ["Slash", "Aquos", "Lumos"], "ENEMY_INTRO_BOSS": ["Slash"], "ENEMY_BOSS_EURTH": ["Slash", "Aquos", "Vigos"], "ENEMY_MISTWITCH": ["Slash", "Aquos"], "ENEMY_Q12_NE_KRUL_1": ["Slash", "Aquos"], "ENEMY_Q12_NE_KRUL_2": ["Slash", "Aquos"], "ENEMY_Q8_BOSS_NE'KRUL": ["Slash", "Aquos"], "ENEMY_Q8_E2_BOSS_UTHUK": ["Slash", "Aquos"], "ENEMY_Q9_NEKRUL": ["Slash", "Aquos"] } }, "11": { "family_name": "Doomcaller", "cap": 2, "act": 2, "member_ids": ["ENEMY_DOOMCALLER_1", "ENEMY_NAVOTH_1", "ENEMY_THE_BAILIFF", "ENEMY_BOSS_KHAMPANAX"], "faction": "Waiqar's Undead Host", "notes": "Dark ritualists and death-cult servants channeling necromantic power; light robes, no armor.", "weak_to": { "ENEMY_DOOMCALLER_1": ["Slash", "Umbros", "Mortos"], "ENEMY_NAVOTH_1": ["Umbros", "Mortos"], "ENEMY_THE_BAILIFF": ["Slash", "Fortunos", "Umbros"], "ENEMY_BOSS_KHAMPANAX": ["Slash", "Umbros", "Toxos"] } }, "12": { "family_name": "Dragon", "cap": 1, "act": 2, "member_ids": ["ENEMY_DRAGON_1", "ENEMY_DRAGON_ELDER", "ENEMY_A2Q11_LEVIRAX_A", "ENEMY_A2Q11_LEVIRAX_B", "ENEMY_A2Q11_LEVIRAX_C"], "faction": "Dragon-Kin", "notes": "True dragons and dragonlord-aligned creatures (including the LeViraX line); heavy natural armor.", "weak_to": { "ENEMY_DRAGON_1": ["Pierce", "Vigos"], "ENEMY_DRAGON_ELDER": ["Pierce", "Vigos", "Umbros"], "ENEMY_A2Q11_LEVIRAX_A": ["Vigos"], "ENEMY_A2Q11_LEVIRAX_B": ["Vigos"], "ENEMY_A2Q11_LEVIRAX_C": ["Vigos"] } }, "13": { "family_name": "Salamander", "cap": 2, "act": 2, "member_ids": ["ENEMY_SALAMANDER_1", "ENEMY_SALAMANDER_MOLTEN", "ENEMY_BOSS_ZADIE"], "faction": "Dragon-Kin", "notes": "Fire-elemental reptiles; natural resistance to fire-aligned attacks.", "weak_to": { "ENEMY_SALAMANDER_1": ["Crush", "Mortos"], "ENEMY_SALAMANDER_MOLTEN": ["Crush", "Mortos", "Umbros"], "ENEMY_BOSS_ZADIE": ["Crush", "Umbros"] } }, "14": { "family_name": "Vampire", "cap": 2, "act": 2, "member_ids": ["ENEMY_VAMPIRE_1", "ENEMY_GILLIAM_2", "ENEMY_VAMPIRE_NAMED", "ENEMY_RENEYR_1"], "faction": "Waiqar's Undead Host", "notes": "Undead bloodline creatures; no armor, high mobility.", "weak_to": { "ENEMY_VAMPIRE_1": ["Pierce", "Ignos", "Lumos", "Vigos"], "ENEMY_GILLIAM_2": ["Pierce", "Ignos", "Lumos", "Vigos"], "ENEMY_VAMPIRE_NAMED": ["Pierce", "Lumos", "Vigos"], "ENEMY_RENEYR_1": ["Pierce", "Ignos", "Lumos"] } }, "15": { "family_name": "Reanimate", "cap": 4, "act": 2, "member_ids": ["ENEMY_REANIMATE_1", "ENEMY_REANIMATE_FAMILIAR"], "faction": "Waiqar's Undead Host", "notes": "Reanimated corpses raised as soldiers; brittle, no armor.", "weak_to": { "ENEMY_REANIMATE_1": ["Crush", "Vigos"], "ENEMY_REANIMATE_FAMILIAR": ["Crush", "Ignos", "Vigos"] } }, "16": { "family_name": "Viper Legionnaire", "cap": 4, "act": 2, "member_ids": ["ENEMY_VIPER_1", "ENEMY_BOSS_VRASKHAR", "A2Q01_VRASKHAR", "ENEMY_BOSS_ATHROK"], "faction": "Dragon-Kin", "notes": "Serpentine legionnaires fighting in disciplined formation; moderate natural armor.", "weak_to": { "ENEMY_VIPER_1": ["Slash", "Aquos", "Fortunos"], "ENEMY_BOSS_VRASKHAR": ["Slash", "Aquos", "Fortunos"], "A2Q01_VRASKHAR": ["Slash", "Aquos", "Mortos"], "ENEMY_BOSS_ATHROK": ["Anemos", "Aquos", "Fortunos"] } }, "17": { "family_name": "Mercenary", "cap": 4, "act": 2, "member_ids": ["ENEMY_MERCENARY_1", "ENEMY_MERCENARY_BARONIAL_1", "ENEMY_MERCENARY_BLOODTHIRSTY", "ENEMY_MERCENARY_FALLEN", "ENEMY_MERCENARY_TARNISHED", "ENEMY_MERCENARY_WYRMBOUND", "A2Q02_ENEMY_MORANT", "ENEMY_BOSS_HOARY_FOX", "ENEMY_ZACHARETH_1"], "faction": "Wilds", "notes": "Hired blades and opportunists, same broad grouping as the Act 1 Bandit family; light-to-moderate armor.", "weak_to": { "ENEMY_MERCENARY_1": ["Pierce", "Toxos", "Ignos"], "ENEMY_MERCENARY_BARONIAL_1": ["Pierce", "Ignos", "Mortos"], "ENEMY_MERCENARY_BLOODTHIRSTY": ["Pierce", "Mortos", "Ignos"], "ENEMY_MERCENARY_FALLEN": ["Pierce", "Vigos", "Ignos"], "ENEMY_MERCENARY_TARNISHED": ["Vigos", "Mortos"], "ENEMY_MERCENARY_WYRMBOUND": ["Pierce", "Toxos", "Anemos"], "A2Q02_ENEMY_MORANT": ["Pierce", "Lumos", "Terros"], "ENEMY_BOSS_HOARY_FOX": ["Crush", "Toxos", "Ignos"], "ENEMY_ZACHARETH_1": ["Aquos", "Toxos", "Fortunos"] } } };
    let enemyMechFilter = [];
    let enemyThemeFilter = [];
    let enemyFilterMode = 'and'; // 'and' = all selected, 'or' = any selected
    let enemyPoolsSelected = 0;
    const LOCKED_THEME_TRAITS = ['Construct', 'Cold', 'Creature', 'Dragonkind', 'Fire', 'Humanoid', 'Incorporeal', 'Intelligent', 'Otherworldly', 'Water', 'Subterranean'];
    function _lockedThemeTraits(baseId) {
        const e = ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (z) { return z.id === baseId; }) : null);
        const th = (e && Array.isArray(e.theme)) ? e.theme : [];
        return th.filter(function (t) { return LOCKED_THEME_TRAITS.indexOf(t) >= 0; });
    }
    function _sizeTraits(baseId) {
        const e = ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (z) { return z.id === baseId; }) : null);
        const mech = (e && Array.isArray(e.mech)) ? e.mech : [];
        return mech.filter(function (t) { return t === 'Huge' || t === 'Small'; });
    }
    function _baseWeaknesses(baseId) {
        if (!baseId || typeof ENEMY_TYPE_CAPS === 'undefined')
            return [];
        const keys = Object.keys(ENEMY_TYPE_CAPS);
        for (let i = 0; i < keys.length; i++) {
            const fam = ENEMY_TYPE_CAPS[keys[i]];
            if ((fam.member_ids || []).indexOf(baseId) >= 0 && fam.weak_to && fam.weak_to[baseId]) {
                return (fam.weak_to[baseId] || []).map(function (t) { return { damage: t, kind: 'weakness', when: 'always' }; });
            }
        }
        return [];
    }
    function _baseTiers(baseId) {
        const e = ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (z) { return z.id === baseId; }) : null);
        const tiers = (e && Array.isArray(e.tiers) && e.tiers.length) ? e.tiers : [1];
        return tiers.map(function (t) { const st = (e && e.tierStats && e.tierStats[t]) ? e.tierStats[t] : { hp: (e && e.hp) || 40, def: (e && e.def) || 2, atk: (e && e.atk) || 2 }; return { tier: +t, health: st.hp, defense: st.def, attack: st.atk }; });
    }
    function _baseExtra(baseId) {
        return { activation: '', tactics: '', defense: '' };
    }
    function _forgeWeaknessesFromExisting(existing, baseHint) {
        if (existing && Array.isArray(existing.weaknesses) && existing.weaknesses.length)
            return existing.weaknesses.slice();
        if (existing && Array.isArray(existing.wr) && existing.wr.length) {
            return existing.wr.map(function (w) { const parts = w.split(':'); return { damage: parts[0], kind: parts[1] === 'R' ? 'resist' : 'weakness', when: 'always' }; });
        }
        const bid = (existing && existing.base) || baseHint || (existing && existing.id);
        return _baseWeaknesses(bid);
    }
    function _externalBaseEnemyED(baseId) {
        const gd = window.DESCENTFORGE_EXTERNAL_GAME_DATA;
        if (!gd)
            return null;
        const src = (gd.catalogo) ? gd.catalogo : gd;
        const mons = Array.isArray(src.monstros) ? src.monstros : [];
        return mons.find(function (m) { const id = m._id || m.id || m.Id; return id === baseId; }) || null;
    }
    function _resolveExternalActivationED(ref, gd) {
        if (!ref)
            return null;
        const src = (gd && gd.catalogo) ? gd.catalogo : (gd || {});
        const acts = src.ativacoes || {};
        if (ref.id && acts[ref.id])
            return acts[ref.id];
        if (ref.ref) {
            const f = Object.values(acts).find(function (a) { return a._name === ref.ref; });
            if (f)
                return f;
        }
        if (typeof ref === 'string') {
            if (acts[ref])
                return acts[ref];
            const f = Object.values(acts).find(function (a) { return a._name === ref; });
            if (f)
                return f;
        }
        if (ref.speed !== undefined || ref.text_en !== undefined || ref.hint_en !== undefined || ref.text !== undefined)
            return ref;
        return null;
    }
    /* ---- Structured enemy activations / tactics / defense (read from the game data) ---- */
    function _rangeNameED(v) { return ({ 0: 'Melee', 1: 'Near', 2: 'Far' })[v] || (v == null ? '' : String(v)); }
    function _pickED(a, k) { return a[k] !== undefined ? a[k] : a[k.charAt(0).toUpperCase() + k.slice(1)]; }
    function _structActED(a) {
        return {
            id: a._id || a.id || '', nome: a._name || a.name || '', name_en: a.name_en || '', act: +(a._act || a.act || 0) || 0,
            speed: +_pickED(a, 'speed') || 0, damage: +_pickED(a, 'damage') || 0, aim: +_pickED(a, 'aim') || 0,
            attack: +_pickED(a, 'attack') || 0, range: +_pickED(a, 'range') || 0, healing: +_pickED(a, 'healing') || 0,
            shield: +_pickED(a, 'shield') || 0, initiative: +_pickED(a, 'initiative') || 0,
            rangeType: _rangeNameED(_pickED(a, 'rangeType')), next: '',
            text: a.text_en || a.text || '', hint: a.hint_en || a.hint || ''
        };
    }
    function _externalActivationTextsED(ext, gd) {
        const out = { activation: '', tactics: '' };
        if (!ext)
            return out;
        const arrs = [{ src: ext.Activations || ext.activations || [], target: 'activation' }, { src: ext.ManualActivations || ext.manualActivations || [], target: 'tactics' }];
        arrs.forEach(function (w) {
            const lines = [];
            (w.src || []).forEach(function (ref) {
                const a = _resolveExternalActivationED(ref, gd);
                if (!a)
                    return;
                const name = a._name || a.name || '';
                const text = a.text_en || a.text || '';
                const hint = a.hint_en || a.hint || '';
                const stats = [];
                if (a.speed !== undefined)
                    stats.push('Speed: ' + a.speed);
                if (a.damage !== undefined)
                    stats.push('Damage: ' + a.damage);
                if (a.aim !== undefined)
                    stats.push('Aim: ' + a.aim);
                if (a.attack !== undefined)
                    stats.push('Attack: ' + a.attack);
                if (a.range !== undefined)
                    stats.push('Range: ' + a.range);
                if (a.healing !== undefined)
                    stats.push('Healing: ' + a.healing);
                if (a.shield !== undefined)
                    stats.push('Shield: ' + a.shield);
                if (a.initiative !== undefined)
                    stats.push('Initiative: ' + a.initiative);
                if (a.rangeType !== undefined || a.RangeType !== undefined)
                    stats.push('RangeType: ' + (a.rangeType || a.RangeType));
                if (a.next !== undefined || (a.NextActivation && (a.NextActivation.id || a.NextActivation._name)))
                    stats.push('Next: ' + (a.next || (a.NextActivation && (a.NextActivation.id || a.NextActivation._name)) || ''));
                let block = '';
                if (name)
                    block += '**' + name + '**';
                const _t = text || '';
                if (_t)
                    block += (block ? '\n\n' : '') + _t;
                if (hint)
                    block += (block ? '\n\n' : '') + 'Hint: ' + hint;
                if (stats.length)
                    block += (block ? '\n' : '') + stats.join('\n');
                if (block)
                    lines.push(block);
            });
            out[w.target] = lines.join('\n\n');
        });
        return out;
    }
    /* The family (and its dropdown representative) that a base enemy belongs to, e.g. ENEMY_GOLEM_MISTWALKER_1 -> Golem. */
    function _familyInfoOf(baseId) {
        if (!baseId || typeof ENEMY_TYPE_CAPS === 'undefined' || !ENEMY_TYPE_CAPS)
            return null;
        const hasDef = function (x) { return (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) && DATA.enemies.some(function (e) { return e.id === x; }); };
        let found = null;
        Object.keys(ENEMY_TYPE_CAPS).forEach(function (k) {
            const fam = ENEMY_TYPE_CAPS[k];
            if (found || !fam || (fam.member_ids || []).indexOf(baseId) < 0)
                return;
            const members = fam.member_ids || [];
            let rep = null;
            for (let i = 0; i < members.length && !rep; i++)
                if (hasDef(members[i])) rep = members[i];
            found = { name: fam.family_name || 'Other', rep: rep || members[0] || baseId };
        });
        return found;
    }
    function openForgeCustomEnemy(id, baseHint) {
        console.log("OPEN", "id=", id, "baseHint=", baseHint, "tiers=", (id && ensureCustomEnemies().find(c => c.id === id) && ensureCustomEnemies().find(c => c.id === id).tiers) ? "yes" : "no");
        const list = ensureCustomEnemies();
        let existing = id ? list.find(function (c) { return c.id === id; }) : null;
        if (!existing && baseHint) {
            existing = list.find(function (c) { return c.id === baseHint || c.base === baseHint; }) ||
                ((typeof state !== 'undefined' && state && Array.isArray(state.custom && state.custom.enemies)) ? state.custom.enemies.find(function (c) { return c.id === baseHint || c.base === baseHint; }) : null) ||
                ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === baseHint && e.custom; }) : null);
        }
        let baseId = baseHint || (existing ? existing.base : null);
        if (!baseId && id && (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies) && DATA.enemies.some(function (e) { return e.id === id; })))
            baseId = id;
        const baseEnemy = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === baseId; }) : null;
        const c = existing || { id: (baseId ? ('CUSTOM_' + baseId) : ('CUSTOM_ENEMY_' + (list.length + 1))), name: (baseEnemy && ((typeof L === 'function') ? L(baseEnemy, 'name') : (baseEnemy.name || baseEnemy.name_en))) || ('Custom monster ' + (list.length + 1)), base: (baseId || ''), hp: (baseEnemy ? baseEnemy.hp : 40), def: (baseEnemy ? baseEnemy.def : 2), atk: (baseEnemy ? baseEnemy.atk : 2), mech: (baseEnemy && Array.isArray(baseEnemy.mech)) ? baseEnemy.mech.filter(function (t) { return t !== 'Huge' && t !== 'Small'; }).slice() : [], theme: (baseEnemy && Array.isArray(baseEnemy.theme)) ? baseEnemy.theme.slice() : [], weaknesses: _forgeWeaknessesFromExisting(existing, baseId), immune: (existing && Array.isArray(existing.immune)) ? existing.immune.slice() : ((baseEnemy && Array.isArray(baseEnemy.immune)) ? baseEnemy.immune.slice() : []) };
        if (!Array.isArray(c.tiers) || !c.tiers.length)
            c.tiers = _baseTiers(c.base || baseId);
        if (!Array.isArray(c.immune))
            c.immune = [];
        if (!c._traitMode || typeof c._traitMode !== 'object') {
            c._traitMode = {};
            ['Crush', 'Slash', 'Pierce', 'Ignos', 'Anemos', 'Aquos', 'Terros', 'Lumos', 'Umbros', 'Vigos', 'Mortos', 'Toxos', 'Fortunos'].forEach(function (t) { c._traitMode[t] = 'none'; });
            (c.weaknesses || []).forEach(function (w) { if (w && w.damage)
                c._traitMode[w.damage] = (w.kind === 'resist' ? 'resist' : 'weak'); });
        }
        if (!c.activation)
            c.activation = _baseExtra(c.base || baseId).activation || (baseEnemy && baseEnemy.activation) || '';
        if (!c.tactics)
            c.tactics = _baseExtra(c.base || baseId).tactics || (baseEnemy && baseEnemy.tactics) || '';
        // pull detailed activation data from externally loaded game data (if available)
        try {
            const ext = _externalBaseEnemyED(c.base || baseId || id);
            if (ext) {
                const gd = window.DESCENTFORGE_EXTERNAL_GAME_DATA;
                const texts = _externalActivationTextsED(ext, gd);
                if (texts.activation && (!c.activation || !String(c.activation).trim()))
                    c.activation = texts.activation;
                if (texts.tactics && (!c.tactics || !String(c.tactics).trim()))
                    c.tactics = texts.tactics;
                if (ext.defense_en && (!c.defense || !String(c.defense).trim()))
                    c.defense = ext.defense_en;
                if (!Array.isArray(c.actList) || !c.actList.length)
                    c.actList = (ext.Activations || ext.activations || []).map(function (r) { return _resolveExternalActivationED(r, gd); }).filter(Boolean).map(_structActED);
                if (!Array.isArray(c.tacticList) || !c.tacticList.length)
                    c.tacticList = (ext.ManualActivations || ext.manualActivations || []).map(function (r) { return _resolveExternalActivationED(r, gd); }).filter(Boolean).map(_structActED);
                if (!Array.isArray(c.defenseList) || !c.defenseList.length)
                    c.defenseList = ext.defense_en ? [{ nome: '', text: ext.defense_en, afterAttack: ext.ShowDefenseAfterAttack === 1 }] : [];
                if (Array.isArray(ext.immune) && (!Array.isArray(c.immune) || !c.immune.length))
                    c.immune = ext.immune.slice();
            }
        }
        catch (e) {
            console.warn('external activation pull failed', e);
        }
        if (c.defense == null && c.defence != null)
            c.defense = c.defence;
        if (!c.defense)
            c.defense = _baseExtra(c.base || baseId).defense || (baseEnemy && baseEnemy.defense) || '';
        if (c.tiers && c.tiers.length) {
            c.hp = c.tiers[0].health;
            c.def = c.tiers[0].defense;
            c.atk = c.tiers[0].attack;
        }
        // Build base options as FAMILY names (one representative enemy per family), so changing base changes the physical piece/model.
        const _familyReps = {};
        if (typeof ENEMY_TYPE_CAPS !== 'undefined') {
            const _keys = Object.keys(ENEMY_TYPE_CAPS);
            _keys.forEach(function (k) {
                const fam = ENEMY_TYPE_CAPS[k];
                if (!fam)
                    return;
                if ((fam.act || 1) > 1 && !(typeof forgeAllowedAct2 === 'function' && forgeAllowedAct2()))
                    return;
                const name = fam.family_name ? fam.family_name : 'Other';
                if (_familyReps[name])
                    return;
                const members = (fam.member_ids || []);
                let rep = null;
                for (let i = 0; i < members.length; i++) {
                    if ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) && DATA.enemies.some(function (e) { return e.id === members[i]; })) {
                        rep = members[i];
                        break;
                    }
                }
                if (!rep && members.length)
                    rep = members[0];
                if (rep)
                    _familyReps[name] = rep;
            });
        }
        // Fallback: if no caps, keep per-enemy options
        const _famNames = Object.keys(_familyReps).sort();
        const bases = ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies : []);
        let baseOpts = '';
        if (_famNames.length) {
            const _curFam = _familyInfoOf(c.base);
            baseOpts = _famNames.map(function (nm) { const rep = _familyReps[nm]; const on = _curFam ? (_curFam.name === nm) : (rep === c.base); return '<option value="' + esc(rep) + '" ' + (on ? 'selected' : '') + '>' + esc(nm) + '</option>'; }).join('') +
                '<option value="" ' + (c.base && !_curFam ? 'selected' : '') + '>— original —</option>';
        }
        else {
            baseOpts = bases.map(function (e) { return '<option value="' + esc(e.id) + '" ' + (e.id === c.base ? 'selected' : '') + '>' + esc((typeof L === 'function') ? (L(e, 'name') || e.id) : (e.name || e.name_en || e.id)) + '</option>'; }).join('');
        }
        const sizeTraits = _sizeTraits(c.base);
        const lockedSizeOpts = ['Huge', 'Small'].map(function (t) { return '<label style="font-size:11px;margin-right:8px;opacity:.7;"><input type="checkbox" value="' + esc(t) + '" ' + (sizeTraits.indexOf(t) >= 0 ? 'checked' : '') + ' disabled> ' + esc(t) + ' (locked)</label>'; }).join('');
        const _MEC = (typeof MECANICOS !== 'undefined') ? MECANICOS : ['Melee', 'Ranged', 'Striker', 'Tank', 'Support', 'Debuffer', 'Fast', 'Slow', 'Flying', 'Huge', 'Small'];
        const mechAll = _MEC.filter(function (t) { return t !== 'Huge' && t !== 'Small'; });
        const mechOpts = mechAll.map(function (t) { return '<label style="font-size:11px;margin-right:8px;"><input type="checkbox" value="' + esc(t) + '" data-cm="mech" ' + ((c.mech || []).indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join('');
        const _TEM = (typeof TEMATICOS !== 'undefined') ? TEMATICOS : ['Intelligent', 'Creature', 'Undead', 'Dragonkind', 'Uthuk', 'Otherworldly', 'Construct', 'Wild'];
        const lockedThemeTraits = LOCKED_THEME_TRAITS.slice();
        const themeTypeList = ['Undead', 'Dragonkind', 'Uthuk', 'Wild', 'Raider', 'Mercenary'];
        const themeFactionList = ['UndeadFaction', 'UthukFaction', 'DragonFaction', 'BaronialFaction'];
        const themeTypeTraits = _TEM.filter(function (t) { return themeTypeList.indexOf(t) >= 0 && lockedThemeTraits.indexOf(t) < 0; });
        const themeFactionTraits = _TEM.filter(function (t) { return themeFactionList.indexOf(t) >= 0 && lockedThemeTraits.indexOf(t) < 0; });
        const themeFeatureTraits = _TEM.filter(function (t) { return themeTypeList.indexOf(t) < 0 && themeFactionList.indexOf(t) < 0 && lockedThemeTraits.indexOf(t) < 0; });
        const mkTheme = function (arr) { return arr.map(function (t) { return '<label style="font-size:11px;margin-right:8px;"><input type="checkbox" value="' + esc(t) + '" data-cm="theme" ' + ((c.theme || []).indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join(''); };
        const themeOpts = (themeTypeTraits.length ? '<div style="font-size:10px;color:var(--dim);margin-bottom:2px;">Type</div><br><div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:6px;">' + mkTheme(themeTypeTraits) + '</div>' : '') +
            (themeFactionTraits.length ? '<div style="font-size:10px;color:var(--dim);margin-bottom:2px;">Faction</div><br><div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:6px;">' + mkTheme(themeFactionTraits) + '</div>' : '') +
            (themeFeatureTraits.length ? '<div style="font-size:10px;color:var(--dim);margin-bottom:2px;">Feature</div><br><div style="display:flex;flex-wrap:wrap;gap:6px;">' + mkTheme(themeFeatureTraits) + '</div>' : '');
        const lockedThemeOpts = lockedThemeTraits.map(function (t) { return '<label style="font-size:11px;margin-right:8px;"><input type="checkbox" value="' + esc(t) + '" data-cm="theme" ' + ((c.theme || []).indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join('');
        const portraitSrc = (typeof arte === 'function' && typeof ASSETS !== 'undefined' && ASSETS.enemyFamily) ? arte('portraits', (ASSETS.enemyFamily[c.base] || ASSETS.enemyFamily[(_familyInfoOf(c.base) || {}).rep] || '')) : '';
        const body = (portraitSrc
            ? '<div style="display:flex;gap:8px;align-items:center;justify-content:center;margin-bottom:6px;flex-wrap:wrap;">' +
                '<img id="fce_portrait" src="' + portraitSrc + '" style="width:64px;height:64px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;">' +
                '<div class="field" style="min-width:0;max-width:180px;"><label>Base enemy</label><select id="fce_base" style="width:75%;padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' + baseOpts + '</select></div>' +
                '<div id="fce_size_traits" style="display:flex;align-items:center;gap:4px;font-size:11px;opacity:.75;">' + lockedSizeOpts + '</div>' +
                '<label class="chk" style="margin-bottom:0;white-space:nowrap;"><input type="checkbox" id="fce_named" ' + (c.named ? 'checked' : '') + '> Named</label>' +
                '</div>'
            : '<div style="display:flex;gap:8px;align-items:center;justify-content:center;margin-bottom:6px;flex-wrap:wrap;">' +
                '<div class="field" style="min-width:0;max-width:180px;"><label>Base enemy</label><select id="fce_base" style="width:75%;padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;">' + baseOpts + '</select></div>' +
                '<div style="display:flex;align-items:center;gap:4px;font-size:11px;opacity:.75;">' + lockedSizeOpts + '</div>' +
                '<label class="chk" style="margin-bottom:0;white-space:nowrap;"><input type="checkbox" id="fce_named" ' + (c.named ? 'checked' : '') + '> Named</label>' +
                '</div>') +
            '<div style="display:grid;grid-template-columns:1fr 1fr;gap:6px;margin-bottom:6px;">' +
            '<div class="field"><label>ID</label><input id="fce_id" value="' + esc(c.id) + '" style="width:100%;padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;"></div>' +
            '<div class="field"><label>Name</label><input id="fce_name" value="' + esc(c.name || '') + '" style="width:100%;padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;box-sizing:border-box;"></div>' +
            '</div>' +
            '<input type="hidden" id="fce_hp" value="' + esc(c.hp) + '"><input type="hidden" id="fce_def" value="' + esc(c.def) + '"><input type="hidden" id="fce_atk" value="' + esc(c.atk) + '">' + '<div class="field"><label style="font-weight:600;">Damage traits (W=Weak, R=Resist, blank=None)</label><div id="fce_trait_mode" style="display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:4px 8px;"></div></div>' +
            '<div class="field"><label style="font-weight:600;">Immune to</label><div id="fce_immune_rows" style="display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:4px 8px;"></div></div>' +
            '<div class="field"><label>Tiers (stats per hero count)</label>' +
            '<div id="fce_tiers" style="display:flex;flex-direction:column;gap:6px;margin-bottom:6px;"></div>' +
            '</div>' +
            '<div class="field"><label>Mechanical traits</label><div style="display:flex;flex-wrap:wrap;gap:6px;">' + mechOpts + '</div><p class="help" style="font-size:11px;margin-top:4px;">Huge/Small are inherited from the base and shown in Advanced.</p></div>' +
            '<div class="field"><label>Theme traits</label><div style="display:flex;flex-wrap:wrap;gap:6px;">' + themeOpts + '</div><p class="help" style="font-size:11px;margin-top:4px;">Locked traits (inherited from base): ' + ((_lockedThemeTraits(c.base)).length ? _lockedThemeTraits(c.base).join(', ') : 'none') + '</p></div>' +
            '<div class="field"><label>Activation</label><div id="fce_activation_view" style="display:flex;flex-direction:column;gap:6px;margin-bottom:4px;"></div><input type="hidden" id="fce_activation" value="' + esc(c.activation || '') + '"></div>' +
            '<div class="field"><label>Tactics</label><div id="fce_tactics_view" style="display:flex;flex-direction:column;gap:6px;margin-bottom:4px;"></div><input type="hidden" id="fce_tactics" value="' + esc(c.tactics || '') + '"></div>' +
            '<div class="field"><label>Defense</label><div id="fce_defense_view" style="display:flex;flex-direction:column;gap:6px;margin-bottom:4px;"></div><input type="hidden" id="fce_defense" value="' + esc(c.defense || '') + '"></div>' +
            '<button id="fce_advanced" class="sm" style="margin-top:4px;background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">Advanced (edit locked)</button>' +
            '<div id="fce_adv" style="display:none;margin-top:6px;padding:6px;border:1px dashed var(--edge);border-radius:4px;">' +
            '<div style="font-size:10px;color:var(--dim);margin-bottom:4px;margin-top:6px;">Locked theme traits</div><div style="display:flex;flex-wrap:wrap;gap:6px;">' + lockedThemeOpts + '</div>' +
            '</div>';
        if (typeof openDlg === 'function') {
            openDlg('Custom monster', body, '<button id="fce_save" class="primary">Save</button><button id="fce_cancel">Cancel</button>');
            try {
                const _d = document.getElementById('dlg');
                if (_d) {
                    _d.style.maxWidth = '980px';
                    const _h = () => { _d.style.maxWidth = ''; _d.removeEventListener('close', _h); };
                    _d.addEventListener('close', _h);
                }
            }
            catch (e) { }
        }
        else {
            alert(translateForgeText('Dialog not available'));
            return;
        }
        const TRAIT_LIST = ['Crush', 'Slash', 'Pierce', 'Ignos', 'Anemos', 'Aquos', 'Terros', 'Lumos', 'Umbros', 'Vigos', 'Mortos', 'Toxos', 'Fortunos'];
        const TRAIT_GLYPH = function (d) { return d === 'Crush' ? '🔨' : d === 'Slash' ? '🗡️' : d === 'Pierce' ? '🏹' : ''; };
        const traitModeBox = document.getElementById('fce_trait_mode');
        if (!c._traitMode) {
            c._traitMode = {};
            ['Crush', 'Slash', 'Pierce', 'Ignos', 'Anemos', 'Aquos', 'Terros', 'Lumos', 'Umbros', 'Vigos', 'Mortos', 'Toxos', 'Fortunos'].forEach(function (t) { c._traitMode[t] = 'none'; });
            (c.weaknesses || []).forEach(function (w) { if (w && w.damage)
                c._traitMode[w.damage] = (w.kind === 'resist' ? 'resist' : 'weak'); });
        }
        function syncTraitModeWeaknesses() {
            c.weaknesses = [];
            Object.keys(c._traitMode).forEach(function (t) {
                if (c._traitMode[t] === 'weak')
                    c.weaknesses.push({ damage: t, kind: 'weakness', when: 'always' });
                else if (c._traitMode[t] === 'resist')
                    c.weaknesses.push({ damage: t, kind: 'resist', when: 'always' });
            });
        }
        function renderTraitMode() {
            if (!traitModeBox)
                return;
            const order = ['Slash', 'Pierce', 'Crush'].concat(TRAIT_LIST.filter(function (t) { return ['Slash', 'Pierce', 'Crush'].indexOf(t) < 0; }));
            traitModeBox.innerHTML = order.map(function (t) {
                const mode = c._traitMode[t] || 'none';
                return '<div style="display:inline-flex;align-items:center;justify-content:space-between;gap:4px;padding:2px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);font-size:11px;white-space:nowrap;">' +
                    '<span style="display:inline-flex;align-items:center;gap:2px;">' + (TRAIT_GLYPH(t) ? TRAIT_GLYPH(t) + ' ' : '') + esc(t) + '</span>' +
                    '<span style="display:flex;gap:2px;">' +
                    '<button type="button" data-tm="' + esc(t) + '" data-mode="weak" class="sm" style="padding:1px 5px;font-size:10px;' + ((mode === 'weak') ? 'background:var(--torch);color:#000;' : '') + '">W</button>' +
                    '<button type="button" data-tm="' + esc(t) + '" data-mode="resist" class="sm" style="padding:1px 5px;font-size:10px;' + ((mode === 'resist') ? 'background:var(--verd);color:#000;' : '') + '">R</button>' +
                    '<button type="button" data-tm="' + esc(t) + '" data-mode="none" class="sm" style="padding:1px 5px;font-size:10px;' + ((mode === 'none') ? 'background:var(--dim);color:#fff;' : '') + '">&#8211;</button>' +
                    '</span></div>';
            }).join('');
            traitModeBox.querySelectorAll('[data-tm]').forEach(function (btn) {
                btn.addEventListener('click', function () {
                    const t = btn.getAttribute('data-tm');
                    const md = btn.getAttribute('data-mode');
                    if (c._traitMode[t] === md)
                        c._traitMode[t] = 'none';
                    else
                        c._traitMode[t] = md;
                    syncTraitModeWeaknesses();
                    renderTraitMode();
                });
            });
        }
        syncTraitModeWeaknesses();
        renderTraitMode();
        const CONDS_IMMUNE = ['Dazed', 'Enfeebled', 'Afflicted', 'Slowed', 'Exposed', 'Doomed', 'Confused'];
        const immuneBox = document.getElementById('fce_immune_rows');
        function renderImmuneRows() { if (!immuneBox)
            return; immuneBox.innerHTML = CONDS_IMMUNE.map(function (cd) { return '<label style="display:inline-flex;align-items:center;gap:2px;padding:2px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);font-size:11px;cursor:pointer;white-space:nowrap;"><input type=\"checkbox\" value=\"' + esc(cd) + '\" data-ci=\"immune\" ' + ((c.immune || []).indexOf(cd) >= 0 ? 'checked' : '') + ' style=\"margin:0;\"> ' + esc(cd) + '</label>'; }).join(''); }
        if (immuneBox)
            renderImmuneRows();
        const tierBox = document.getElementById('fce_tiers');
        const renderTierRows = function () {
            if (!tierBox)
                return;
            tierBox.innerHTML = (c.tiers || []).map(function (t, idx) {
                return '<div style="display:grid;grid-template-columns:60px 1fr 1fr 1fr;gap:6px;align-items:center;">' +
                    '<span style="font-size:12px;color:var(--dim);">Tier ' + esc(t.tier) + '</span>' +
                    '<input data-fcetier="' + idx + '|health" type="number" value="' + esc(t.health) + '" placeholder="HP" style="padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;font-size:12px;">' +
                    '<input data-fcetier="' + idx + '|defense" type="number" value="' + esc(t.defense) + '" placeholder="DEF" style="padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;font-size:12px;">' +
                    '<input data-fcetier="' + idx + '|attack" type="number" value="' + esc(t.attack) + '" placeholder="ATK" style="padding:4px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;font-size:12px;">' +
                    '</div>';
            }).join('');
        };
        renderTierRows();
        const baseSel = document.getElementById('fce_base');
        if (baseSel)
            baseSel.addEventListener('change', function () {
                c.base = baseSel.value;
                c.weaknesses = _baseWeaknesses(baseSel.value).slice();
                if (!c._traitMode) {
                    c._traitMode = {};
                    TRAIT_LIST.forEach(function (t) { c._traitMode[t] = 'none'; });
                }
                (c.weaknesses || []).forEach(function (w) { if (w && w.damage)
                    c._traitMode[w.damage] = (w.kind === 'resist' ? 'resist' : 'weak'); });
                c.tiers = _baseTiers(baseSel.value);
                if (typeof syncTraitModeWeaknesses === 'function')
                    syncTraitModeWeaknesses();
                if (typeof renderTraitMode === 'function')
                    renderTraitMode();
                renderTierRows();
                const _be = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === baseSel.value; }) : (window.DESCENTFORGE_EXTERNAL_GAME_DATA ? _externalBaseEnemyED(baseSel.value) : null);
                if (_be && Array.isArray(_be.immune)) {
                    c.immune = _be.immune.slice();
                    if (typeof renderImmuneRows === 'function')
                        renderImmuneRows();
                }
                (function () { const _st = _sizeTraits(baseSel.value); const _sz = document.getElementById('fce_size_traits'); if (_sz)
                    _sz.innerHTML = ['Huge', 'Small'].map(function (t) { return '<label style="font-size:11px;margin-right:8px;opacity:.7;"><input type="checkbox" value="' + esc(t) + '" ' + (_st.indexOf(t) >= 0 ? 'checked' : '') + ' disabled> ' + esc(t) + ' (locked)</label>'; }).join(''); })();
                const _p = document.getElementById('fce_portrait');
                if (_p) {
                    const _src = (typeof arte === 'function' && typeof ASSETS !== 'undefined' && ASSETS.enemyFamily) ? arte('portraits', (ASSETS.enemyFamily[baseSel.value] || '')) : '';
                    if (_src) {
                        _p.src = _src;
                        _p.style.display = '';
                    }
                    else {
                        _p.style.display = 'none';
                    }
                }
            });
        const wadd = document.getElementById('fce_wadd');
        if (wadd)
            wadd.addEventListener('click', function () { (c.weaknesses = c.weaknesses || []).push({ damage: TRAIT_LIST[0], kind: 'weakness', when: 'always' }); renderWeakRows(); });
        // parse mech/theme on save unchanged; also ensure weaknesses remains c.weaknesses
        (function () {
            function splitBlocks(t) { return String(t || '').split(/\n\s*\n/).map(function (x) { return x.trim(); }).filter(Boolean); }
            function formatGameText(t) { if (!t)
                return ''; let s = String(t); s = s.replace(/\*\*([^*\n]+?)\*\*/g, '<b>$1</b>'); s = s.replace('\uf5e3', '💧'); s = s.replace('\uf5e5', '💥'); s = s.replace('\uf5de', '➕'); s = s.replace('\uf5e1', '⚡'); s = s.replace('\uf5e8', '⭐'); s = s.replace('\uf5d0', '❤️'); s = s.replace('\uf5e4', '🔺'); s = s.replace(/<style=Term[^>]*>([\s\S]*?)<\/style>/gi, function (m, inner) { const txt = inner.replace(/<link=[^>]*>/g, '').replace(/<\/link>/g, ''); return '<span style="color:#e05a4f;font-weight:600">' + txt + '</span>'; }); s = s.replace(/<style=Term>/g, '').replace(/<\/style>/g, '').replace(/<link=[^>]*>/g, '').replace(/<\/link>/g, ''); s = s.replace(/<b>/g, '').replace(/<\/b>/g, ''); s = s.replace(/<(?!i|u|em)[^>]*>/g, ''); var _tr = /\b(Affliction|affliction|conditions|Afflicted|afflicted|condition|enfeebled|terrified|terrifies|underlays|Enfeeble|confused|enfeeble|stresses|underlay|weakness|Prepare|afflict|confuse|exposed|impeded|infects|negates|prepare|scarred|terrify|wounded|Charge|Expose|Shifts|doomed|expose|impede|infect|injury|shifts|shroud|slowed|stress|Focus|Reach|Shift|dazed|focus|scars|shift|speed|tests|Doom|Scar|Slow|daze|doom|scar|slow|test|XP)\b/gi; s = s.replace(_tr, '<span style="color:#e05a4f;font-weight:600">$&</span>'); s = s.replace(/Tactic\s*\d+\s*:/g, function (m) { return '<b>' + m + '</b>'; }); return s; }
            function cardList(kind, c) {
                const key = { activation: 'actList', tactics: 'tacticList', defense: 'defenseList' }[kind];
                if (Array.isArray(c[key]) && c[key].length)
                    return c[key];
                const txt = c[kind] || '';
                return splitBlocks(txt).map(function (b) {
                    const m = b.match(/^(?:<b>|\*\*)?([^:<>*]{1,60})(?:<\/b>|\*\*)?:\s*([\s\S]*)$/);
                    return { nome: m ? m[1].replace(/^Tactic\s*\d*\s*/i, '').trim() : '', text: m ? m[2] : b, hint: '' };
                });
            }
            function renderCardsView(id, kind, c) {
                const el = document.getElementById(id);
                if (!el)
                    return;
                const items = cardList(kind, c);
                if (!items.length) {
                    el.innerHTML = '<p class="help" style="margin:0;">None.</p>';
                    return;
                }
                const stat = function (label, v) { return '<span style="font-size:11px;border:1px solid var(--edge);border-radius:4px;padding:1px 5px;background:var(--panel);">' + label + ' <b>' + esc(v) + '</b></span>'; };
                el.innerHTML = items.map(function (a) {
                    const head = a.nome ? '<div style="font-weight:700;font-size:14px;margin-bottom:4px;">' + esc(a.nome) + '</div>' : '';
                    const stats = kind === 'defense' ? '' :
                        '<div style="display:flex;flex-wrap:wrap;gap:4px;margin-bottom:6px;">' +
                        stat('Speed', a.speed) + stat('Damage', a.damage) + stat('Aim', a.aim) + stat('Attack', a.attack) +
                        stat('Range', a.range) + stat('Healing', a.healing) + stat('Shield', a.shield) + stat('Init', a.initiative) +
                        (a.rangeType ? stat('Type', a.rangeType) : '') + (a.next ? stat('Next', a.next) : '') + '</div>';
                    const badge = kind === 'defense' ? '<div style="font-size:11px;color:var(--dim);margin-bottom:4px;">' + (a.afterAttack ? 'Shown after the attack' : 'Shown before the attack') + '</div>' : '';
                    const hint = kind === 'defense' ? '' : '<div style="font-size:12px;margin-top:6px;"><span style="color:var(--dim);">Hint before it: </span>' + (a.hint ? '<i style="color:var(--dim);">' + formatGameText(a.hint) + '</i>' : '<span style="color:var(--dim);">none</span>') + '</div>';
                    return '<div style="border:2px solid var(--edge);border-radius:8px;background:var(--panel2);padding:8px 10px;margin-bottom:6px;">' +
                        head + stats + badge +
                        '<div style="font-size:13px;white-space:pre-wrap;">' + formatGameText(a.text) + '</div>' + hint + '</div>';
                }).join('');
            }
            renderCardsView('fce_activation_view', 'activation', c);
            renderCardsView('fce_tactics_view', 'tactics', c);
            renderCardsView('fce_defense_view', 'defense', c);
        })();
        const save = document.getElementById('fce_save');
        if (save)
            save.onclick = function () {
                const mechVals = [].slice.call(document.querySelectorAll('[data-cm="mech"]:checked')).map(function (x) { return x.value; });
                const themeVals = [].slice.call(document.querySelectorAll('[data-cm="theme"]:checked')).map(function (x) { return x.value; });
                const parsedTiers = (c.tiers || []).map(function (t, idx) {
                    const h = document.querySelector('[data-fcetier="' + idx + '|health"]');
                    const d = document.querySelector('[data-fcetier="' + idx + '|defense"]');
                    const a = document.querySelector('[data-fcetier="' + idx + '|attack"]');
                    return { tier: +t.tier, health: Math.max(1, parseInt(h && h.value, 10) || t.health), defense: Math.max(0, parseInt(d && d.value, 10) || t.defense), attack: Math.max(0, parseInt(a && a.value, 10) || t.attack) };
                });
                if (typeof syncTraitModeWeaknesses === 'function')
                    syncTraitModeWeaknesses();
                const __warr = (c.weaknesses || []).slice();
                const nc = { id: (document.getElementById('fce_id').value.trim() || c.id), name: (document.getElementById('fce_name').value.trim() || c.id), base: (document.getElementById('fce_base').value || c.base), hp: (parsedTiers[0] && parsedTiers[0].health) || c.hp, def: (parsedTiers[0] && parsedTiers[0].defense) || c.def, atk: (parsedTiers[0] && parsedTiers[0].attack) || c.atk, tiers: parsedTiers, mech: mechVals.concat(_sizeTraits(document.getElementById('fce_base').value)), theme: themeVals, activation: (document.getElementById('fce_activation').value.trim()), tactics: (document.getElementById('fce_tactics').value.trim()), defense: (document.getElementById('fce_defense').value.trim()), weaknesses: __warr, immune: [].slice.call(document.querySelectorAll('[data-ci="immune"]:checked')).map(function (x) { return x.value; }), named: (document.getElementById('fce_named') && document.getElementById('fce_named').checked), actList: c.actList, tacticList: c.tacticList, defenseList: c.defenseList };
                const originalId = id;
                const list2 = ensureCustomEnemies();
                // Update or append in the Forge bank by the ORIGINAL selection id.
                const _idx2 = list2.findIndex(function (z) { return z.id === originalId; });
                if (_idx2 >= 0)
                    list2[_idx2] = nc;
                else
                    list2.push(nc);
                camp.customEnemies = list2;
                // mirror to Workshop state bank (so it is a real .dmap custom enemy / DATA).
                try {
                    if (typeof state !== 'undefined' && state) {
                        if (!state.custom || typeof state.custom !== 'object')
                            state.custom = { enemies: [] };
                        if (!Array.isArray(state.custom.enemies))
                            state.custom.enemies = [];
                        const baseEnemy = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === nc.base; }) : null;
                        const tierNums = (baseEnemy && Array.isArray(baseEnemy.tiers) && baseEnemy.tiers.length) ? baseEnemy.tiers : [1];
                        const tall = { id: nc.id, name: nc.name, base: nc.base, named: !!nc.named,
                            tiers: tierNums.map(function (t) { return { tier: +t, health: nc.hp, defense: nc.def, attack: nc.atk }; }),
                            mechanical: (nc.mech || []).slice(), theme: (nc.theme || []).slice(),
                            weaknesses: (nc.weaknesses || []).map(function (w) { return { damage: w.damage, kind: w.kind, when: w.when || 'always' }; }) };
                        const si = state.custom.enemies.findIndex(function (c) { return c.id === originalId; });
                        if (si >= 0)
                            state.custom.enemies[si] = tall;
                        else
                            state.custom.enemies.push(tall);
                        if (typeof sincronizarTaller === 'function')
                            sincronizarTaller();
                    }
                }
                catch (e) {
                    console.warn('Forge->Scenario custom sync failed', e && (e.stack || e));
                }
                // Instantly register the Forge custom monster in DATA so it can be placed in the map editor.
                try {
                    const baseEnemy = (typeof delJuego === 'function' ? delJuego() : DATA.enemies).find(function (e) { return e.id === nc.base; }) ||
                        (DATA.enemies || []).find(function (e) { return e.id === nc.base; });
                    if (baseEnemy) {
                        for (let i = DATA.enemies.length - 1; i >= 0; i--) {
                            if (DATA.enemies[i].custom && DATA.enemies[i].id === nc.id) {
                                delete enemyById[DATA.enemies[i].id];
                                delete ASSETS.enemyFamily[DATA.enemies[i].id];
                                DATA.enemies.splice(i, 1);
                            }
                        }
                        const e = { id: nc.id, name: nc.name, name_en: nc.name, custom: true, base: nc.base,
                            hp: nc.hp, def: nc.def, atk: nc.atk,
                            tiers: nc.tiers.map(function (t) { return t.tier; }),
                            tierStats: Object.fromEntries(nc.tiers.map(function (t) { return [t.tier, { hp: t.health, def: t.defense, atk: t.attack }]; })),
                            wr: (nc.weaknesses || []).map(function (w) { return w.damage + ':' + (w.kind === 'resist' ? 'R' : 'W'); }),
                            type: baseEnemy.type, act: baseEnemy.act, size: baseEnemy.size, perQuest: baseEnemy.perQuest,
                            mech: (nc.mech || []).slice(), theme: (nc.theme || []).slice(), named: !!nc.named };
                        DATA.enemies.push(e);
                        enemyById[e.id] = e;
                        if (ASSETS.enemyFamily[nc.base])
                            ASSETS.enemyFamily[nc.id] = ASSETS.enemyFamily[nc.base];
                    }
                }
                catch (e) {
                    console.warn('Forge custom registration failed', e && (e.stack || e));
                }
                if (typeof dlg !== 'undefined' && dlg && dlg.close)
                    dlg.close();
                renderEnemiesCategory();
            };
        const adv = document.getElementById('fce_advanced');
        if (adv)
            adv.addEventListener('click', function () { const box = document.getElementById('fce_adv'); if (box)
                box.style.display = (box.style.display === 'none' ? 'block' : 'none'); });
        const cancel = document.getElementById('fce_cancel');
        if (cancel)
            cancel.onclick = function () { if (typeof dlg !== 'undefined' && dlg && dlg.close)
                dlg.close(); };
    }
    function ensureCustomEnemies() { if (!camp || typeof camp !== 'object')
        camp = {}; if (!Array.isArray(camp.customEnemies))
        camp.customEnemies = []; return camp.customEnemies; }
    function renderEnemiesCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        if (!camp || typeof camp !== 'object')
            camp = {};
        if (!Array.isArray(camp.customEnemies))
            camp.customEnemies = [];
        if (!Array.isArray(camp.enemyPools))
            camp.enemyPools = [];
        if (!camp.enemyTags || typeof camp.enemyTags !== 'object' || Array.isArray(camp.enemyTags))
            camp.enemyTags = {};
        if (camp.enemyPools.length === 0)
            enemyPoolsSelected = -1;
        else if (enemyPoolsSelected < 0 || enemyPoolsSelected >= camp.enemyPools.length)
            enemyPoolsSelected = Math.max(0, camp.enemyPools.length - 1);
        const baseItems = ((typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies : []).filter(function (e) {
            if (e.id === 'RANDOM_POOL') return false;
            return !(camp && Array.isArray(camp.customEnemies) && camp.customEnemies.some(function (c) { return c.id === e.id; }));
        });
        const customEnemies = (typeof camp !== 'undefined' && Array.isArray(camp.customEnemies)) ? camp.customEnemies : [];
        const customAsEnemies = customEnemies.map(function (c) {
            const be = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === c.base; }) : null;
            return { id: c.id, name: c.name, name_en: c.name, hp: c.hp, def: c.def, atk: c.atk, act: (be && be.act) || 1, mech: (c.mech || []).slice(), theme: (c.theme || []).slice(), named: !!c.named, weaknesses: c.weaknesses || [], custom: true, base: c.base };
        });
        const items = baseItems.concat(customAsEnemies); // custom monsters sit in their own family
        // Expose boss/mini tags as a Mech trait (like Huge/Small) for display and filtering.
        items.forEach(function (x) {
            if (!Array.isArray(x.mech))
                x.mech = [];
            const manual = (camp.enemyTags && camp.enemyTags[x.id]) || '';
            const mapped = (typeof ENEMY_TAG_BY_LIST !== 'undefined' && ENEMY_TAG_BY_LIST[x.id]) || '';
            const auto = !mapped && !manual ? (/boss/i.test(String(x.id || '')) ? 'boss' : (/named/i.test(String(x.id || '')) ? 'mini' : '')) : '';
            const tag = manual || mapped || auto;
            const mechTag = tag === 'boss' ? 'Boss' : (tag === 'mini' ? 'Mini' : (tag === 'base' ? 'Base' : ''));
            if (mechTag && x.mech.indexOf(mechTag) < 0)
                x.mech.push(mechTag);
            // Add "Common" mech tag to enemies that don't have Base, Mini, or Boss
            const hasBase = x.mech && x.mech.indexOf('Base') >= 0;
            const hasMini = x.mech && x.mech.indexOf('Mini') >= 0;
            const hasBoss = x.mech && x.mech.indexOf('Boss') >= 0;
            if (!hasBase && !hasMini && !hasBoss && !x.mech.includes('Common'))
                x.mech.push('Common');
        });
        const allowedAct2 = (typeof camp !== 'undefined' && camp.meta && (camp.meta.act !== 'I' || !!camp.meta.requiresAct2)) || false;
        const filteredBase = items.filter(function (x) { const act = familyAct(x); return !(act >= 2 && !allowedAct2); });
        function hasTag(x, t) { return t === 'Custom' ? !!x.custom : (x.mech || []).indexOf(t) >= 0; }
        const filtered = filteredBase.filter(function (x) {
            if (enemyMechFilter.length) {
                const ok = enemyFilterMode === 'and'
                    ? (Array.isArray(x.mech) && enemyMechFilter.every(function (t) { return hasTag(x, t); }))
                    : (Array.isArray(x.mech) && enemyMechFilter.some(function (t) { return hasTag(x, t); }));
                if (!ok)
                    return false;
            }
            if (enemyThemeFilter.length) {
                const ok = enemyFilterMode === 'and'
                    ? (Array.isArray(x.theme) && enemyThemeFilter.every(function (t) { return (x.theme || []).indexOf(t) >= 0; }))
                    : (Array.isArray(x.theme) && enemyThemeFilter.some(function (t) { return (x.theme || []).indexOf(t) >= 0; }));
                if (!ok)
                    return false;
            }
            return true;
        });
        const enemyById = {};
        items.forEach(function (e) { enemyById[e.id] = e; });
        function familyOf(id) {
            const _cu = (camp.customEnemies || []).find(function (c) { return c.id === id; });
            if (_cu) {
                if (typeof ENEMY_TYPE_CAPS !== 'undefined') {
                    const _ks = Object.keys(ENEMY_TYPE_CAPS);
                    for (let _i = 0; _i < _ks.length; _i++) {
                        const _f = ENEMY_TYPE_CAPS[_ks[_i]];
                        if ((_f.member_ids || []).indexOf(_cu.base) >= 0) return _f;
                    }
                }
                return { family_name: 'Custom', act: 1 };
            }
            if ((typeof state !== 'undefined' && state && Array.isArray(state.custom && state.custom.enemies) && (state.custom.enemies || []).some(function (c) { return c.id === id; })))
                return { family_name: 'Custom', act: 1 };
            const _de = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === id; }) : null;
            if (_de && _de.custom)
                return { family_name: 'Custom', act: _de.act || 1 };
            if (typeof ENEMY_TYPE_CAPS !== 'undefined') {
                const keys = Object.keys(ENEMY_TYPE_CAPS);
                for (let i = 0; i < keys.length; i++) {
                    const fam = ENEMY_TYPE_CAPS[keys[i]];
                    if ((fam.member_ids || []).indexOf(id) >= 0)
                        return fam;
                }
            }
            return null;
        }
        const FAMILY_PARENT = {};
        function familyName(fam) { if (!fam)
            return 'Other'; return FAMILY_PARENT[fam.family_name] || fam.family_name; }
        function weaknessOf(id) {
            const fam = familyOf(id);
            if (!fam || !fam.weak_to)
                return [];
            return fam.weak_to[id] || [];
        }
        function weaknessDisplayOf(id) {
            const cu = (camp.customEnemies || []).find(function (c) { return c.id === id; });
            if (cu && Array.isArray(cu.weaknesses) && cu.weaknesses.length) {
                return cu.weaknesses.map(function (w) { return (w.kind === 'resist' ? 'Resist: ' : '') + w.damage; }).filter(Boolean);
            }
            const wu = (typeof state !== 'undefined' && state && Array.isArray(state.custom && state.custom.enemies)) ? state.custom.enemies.find(function (c) { return c.id === id; }) : null;
            if (wu && Array.isArray(wu.weaknesses) && wu.weaknesses.length) {
                return wu.weaknesses.map(function (w) { return (w.kind === 'resist' ? 'Resist: ' : '') + w.damage; }).filter(Boolean);
            }
            // Taller/Ficha enemies store weaknesses as wr: ["Damage:W", "Damage:R"]
            const de = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e.id === id; }) : null;
            if (de && Array.isArray(de.wr) && de.wr.length) {
                return de.wr.map(function (w) { const parts = w.split(':'); const d = parts[0]; const k = parts[1]; return (k === 'R' ? 'Resist: ' : '') + d; }).filter(Boolean);
            }
            return weaknessOf(id);
        }
        function familyAct(x) { const fam = familyOf(x.id); return (fam && (fam.act === 1 || fam.act === 2)) ? fam.act : ((typeof itemActOf === 'function') ? itemActOf(x) : (x.act || 1)); }
        function actOf(x) { return familyAct(x); }
        function portrait(x) {
            let id = x.id;
            const cu = (camp.customEnemies || []).find(function (c) { return c.id === id; });
            if (cu && cu.base)
                id = cu.base;
            const famKey = (typeof ASSETS !== 'undefined' && ASSETS.enemyFamily) ? (ASSETS.enemyFamily[id] || '') : '';
            return (typeof arte === 'function') ? arte('portraits', famKey) : '';
        }
        function poolsOfEnemy(id) { const r = []; (camp.enemyPools || []).forEach(function (p, i) { if (Array.isArray(p.enemies) && p.enemies.indexOf(id) >= 0)
            r.push(i + 1); }); return r; }
        function row(x) {
            const act = actOf(x);
            const weak = weaknessDisplayOf(x.id);
            const src = portrait(x);
            const img = src ? '<img src="' + src + '" style="width:40px;height:40px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:6px;">' : '';
            const bossTagKey = (camp.enemyTags && camp.enemyTags[x.id]) || ENEMY_TAG_BY_LIST[x.id] || (/boss/i.test(String(x.id || '')) ? 'boss' : (/named/i.test(String(x.id || '')) ? 'mini' : ''));
            const bossTag = bossTagKey ? (bossTagKey === 'boss' ? 'BOSS' : (bossTagKey === 'mini' ? 'MINI' : (bossTagKey === 'base' ? 'BASE' : ''))) : '';
            const border = x.custom ? 'border-color:#3b82f6;box-shadow:0 0 0 1px #3b82f6;' : bossTag === 'BOSS' ? 'border-color:var(--torch);box-shadow:0 0 0 1px var(--torch);' : (bossTag === 'MINI' ? 'border-color:#d9a441;box-shadow:0 0 0 1px #d9a441;' : (bossTag === 'BASE' ? 'border-color:var(--verd);box-shadow:0 0 0 1px var(--verd);' : ''));
            return '<div style="padding:4px;margin-bottom:2px;border:1px solid var(--edge);' + border + 'background:var(--panel2);border-radius:6px;display:flex;flex-direction:column;gap:2px;">' +
                '<div style="display:flex;align-items:flex-start;gap:8px;">' +
                img +
                '<div style="flex:1;min-width:0;">' +
                '<div style="font-size:12px;">' + esc((typeof L === 'function') ? (L(x, 'name') || x.id) : (x.name || x.name_en || x.id)) + '</div>' +
                '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div>' +
                '<div style="color:var(--dim);font-size:10px;">HP ' + esc(x.hp) + ' | DEF ' + esc(x.def) + ' | ATK ' + esc(x.atk) + ' | Act ' + ((x.act || 1) >= 2 ? 'II' : 'I') + '  •  Mech: ' + esc((x.mech || []).join(', ') || '---') + '  •  Theme: ' + esc((x.theme || []).join(', ') || '---') + '</div>' +
                '<div style="color:var(--verd);font-size:11px;">Weak: ' + (weak.length ? weak.join(', ') : 'none listed') + '</div>' +
                (x.custom ? '<div style="display:inline-block;margin-right:4px;padding:1px 6px;border-radius:3px;font-size:10px;font-weight:700;background:#3b82f6;color:#fff;">CUSTOM</div>' : '') + (bossTag ? '<div style="display:inline-block;margin-top:2px;padding:1px 6px;border-radius:3px;font-size:10px;font-weight:700;background:' + (bossTag === 'BOSS' ? 'var(--torch)' : (bossTag === 'MINI' ? '#d9a441' : 'var(--verd)')) + ';color:#000;">' + bossTag + '</div>' : '') +
                '</div>' +
                '<button class="sm" data-forcustbase="' + x.id + '" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">Edit</button>' +
                ((camp.customEnemies || []).some(function (c) { return c.id === x.id; }) ? '<button class="sm" data-forcustdel="' + x.id + '" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">Del</button>' : '') +
                '</div>' +
                (camp.enemyPools.length ? '<div style="display:flex;gap:4px;flex-wrap:wrap;align-items:center;">' + camp.enemyPools.map(function (p, i) { const on = (Array.isArray(p.enemies) && p.enemies.indexOf(x.id) >= 0); return '<button class="sm" type="button" data-enempool="' + x.id + '" data-pool="' + i + '" style="background:' + (on ? 'var(--verd)' : 'var(--panel2)') + ';color:' + (on ? 'var(--ink)' : 'var(--text)') + ';border:1px solid var(--edge);border-radius:4px;padding:2px 8px;cursor:pointer;font-size:10px;">P' + (i + 1) + '</button>'; }).join('') + (function () { const ps = poolsOfEnemy(x.id); return ps && ps.length ? ' <span style="font-size:10px;padding:2px 6px;background:var(--panel2);border:1px solid var(--edge);border-radius:4px;">Pool ' + ps.join(',') + '</span>' : ''; })() + '</div>' : '') +
                '</div>';
        }
        const byFam = {};
        const order = [];
        filtered.forEach(function (x) {
            const fam = familyOf(x.id);
            const name = familyName(fam);
            if (!byFam[name]) {
                byFam[name] = [];
                order.push(name);
            }
            byFam[name].push(x);
        });
        order.sort();
        const blocks = order.map(function (famName) {
            function _rankTag(x) {
                const manual = (camp.enemyTags && camp.enemyTags[x.id]) || '';
                const listed = (typeof ENEMY_TAG_BY_LIST !== 'undefined' && ENEMY_TAG_BY_LIST[x.id]) || '';
                const auto = !manual && !listed ? (/boss/i.test(String(x.id || '')) ? 'boss' : (/named/i.test(String(x.id || '')) ? 'mini' : '')) : '';
                const tag = manual || listed || auto;
                const order = { 'base': 0, '': 1, 'none': 1, 'mini': 2, 'boss': 3 };
                return (typeof order[tag] !== 'undefined') ? order[tag] : 1;
            }
            const list = byFam[famName].slice().sort(function (a, b) {
                const r = _rankTag(a) - _rankTag(b);
                if (r !== 0)
                    return r;
                return ((a.act || 1) - (b.act || 1)) || String((typeof L === 'function') ? L(a, 'name') : (a.name || a.name_en || a.id)).localeCompare(String((typeof L === 'function') ? L(b, 'name') : (b.name || b.name_en || b.id)));
            });
            const rows = list.map(row).join('');
            const famCap = (function () { const fx = familyOf(list && list[0] ? list[0].id : ''); return (fx && fx.cap != null) ? ' (cap ' + fx.cap + ')' : ''; })();
            return '<div data-fam="' + esc(famName) + '" style="margin-bottom:10px;border:1px solid var(--edge);border-radius:6px;padding:8px;background:var(--panel);">' +
                '<h3 style="margin:0 0 6px 0;font-size:14px;">' + esc(famName) + famCap + '</h3>' +
                '<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:8px;">' + rows + '</div>' +
                '</div>';
        }).join('');
        const famNav = '<div style="width:180px;max-width:100%;display:flex;flex-direction:column;gap:4px;position:sticky;top:8px;height:calc(100vh - 220px);overflow-y:auto;padding:6px;border:1px solid var(--edge);border-radius:6px;background:var(--panel);">' +
            (order || []).map(function (f) {
                const famList = byFam[f] || [];
                const famImg = famList.length ? portrait(famList[0]) : '';
                const imgHtml = famImg ? '<img src="' + famImg + '" style="width:44px;height:44px;object-fit:contain;margin-right:8px;border-radius:4px;">' : '';
                return '<button type="button" data-famjump="' + esc(f) + '" style="display:flex;align-items:center;width:100%;padding:4px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);color:var(--text);cursor:pointer;font-size:11px;">' + imgHtml + esc(f) + '</button>';
            }).join('') +
            '</div>';
        const mechOpts = Array.from(new Set(filteredBase.reduce(function (acc, x) { if (Array.isArray(x.mech))
            x.mech.forEach(function (t) { if (['Base', 'Mini', 'Boss', 'Common'].indexOf(t) < 0)
                acc.push(t); }); return acc; }, []))).sort();
        const themeOpts = Array.from(new Set(filteredBase.reduce(function (acc, x) { if (Array.isArray(x.theme))
            x.theme.forEach(function (t) { acc.push(t); }); return acc; }, []))).sort();
        const customOpts = ['Custom', 'Base', 'Mini', 'Boss', 'Common'].filter(function (t) { if (t === 'Custom') { return (filteredBase || []).some(function (x) { return !!x.custom; }); } if (t === 'Common') {
            return (filteredBase || []).some(function (x) { return !Array.isArray(x.mech) || !(x.mech || []).includes('Base') && !(x.mech || []).includes('Mini') && !(x.mech || []).includes('Boss'); });
        }
        else {
            return (filteredBase || []).some(function (x) { return Array.isArray(x.mech) && x.mech.indexOf(t) >= 0; });
        } });
        const mechSel = '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;border-bottom:1px solid var(--edge);padding-bottom:4px;margin-bottom:2px;"><span style="font-size:11px;color:var(--text);width:68px;font-weight:600;">Mech:</span>' + mechOpts.map(function (t) { return '<label style="font-size:11px;white-space:nowrap;display:inline-flex;align-items:center;gap:4px;margin-right:10px;"><input type="checkbox" data-mech="' + esc(t) + '" ' + (enemyMechFilter.indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join(' ') + '</div>';
        const themeSel = '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;border-bottom:1px solid var(--edge);padding-bottom:4px;margin-bottom:2px;"><span style="font-size:11px;color:var(--text);width:68px;font-weight:600;">Theme:</span>' + themeOpts.map(function (t) { return '<label style="font-size:11px;white-space:nowrap;display:inline-flex;align-items:center;gap:4px;margin-right:10px;"><input type="checkbox" data-theme="' + esc(t) + '" ' + (enemyThemeFilter.indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join(' ') + '</div>';
        const customSel = '<div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;padding-bottom:4px;"><span style="font-size:11px;color:var(--text);width:68px;font-weight:600;">Custom:</span>' + customOpts.map(function (t) { return '<label style="font-size:11px;white-space:nowrap;display:inline-flex;align-items:center;gap:4px;margin-right:10px;"><input type="checkbox" data-mech="' + esc(t) + '" ' + (enemyMechFilter.indexOf(t) >= 0 ? 'checked' : '') + '> ' + esc(t) + '</label>'; }).join(' ') + '</div>';
        const createBtn = '<button id="enemCreatePool" style="padding:4px 8px;border:1px solid var(--edge);background:var(--torch);color:var(--ink);border-radius:4px;cursor:pointer;font-size:11px;">Create pool</button>';
        const customRows = (Array.isArray(customAsEnemies) && customAsEnemies.length) ? customAsEnemies.map(row).join('') : (camp.customEnemies || []).map(function (c) { return ''; }).join('');
        const customSection = '<div style="margin-top:12px;border:1px solid var(--edge);border-radius:6px;padding:8px;background:var(--panel);max-width:980px;margin-left:auto;margin-right:auto;">' +
            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">' +
            '<h3 style="margin:0;font-size:14px;">Custom</h3>' +
            '</div>' +
            (customRows || '<p style="color:var(--dim);font-size:12px;">No custom monsters.</p>') +
            '</div>';
        const presetFamilies = (typeof ENEMY_TYPE_CAPS !== 'undefined') ? Object.keys(ENEMY_TYPE_CAPS).map(function (k) { return ENEMY_TYPE_CAPS[k]; }).filter(function (f) { return f && Array.isArray(f.member_ids); }) : [];
        const BASE_PRESET_FAMILY_NAMES = { 'Bandit': 1, 'Fae': 1, 'Golem': 1, 'Hybrid Harbinger': 1, 'Mercenary': 1, 'Reanimate': 1, 'Salamander': 1, 'Specter': 1, 'Uthuk Berserker': 1, 'Uthuk Blood Witch': 1, 'Vampire': 1, 'Viper Legionnaire': 1, 'Wight': 1, 'Wolf': 1, 'Zealot': 1 };
        const presetOptions = [
            { value: 'base', label: 'Preset: Base' },
            { value: 'uthuk', label: 'Preset: Uthuk Faction' },
            { value: 'dragon', label: 'Preset: Dragon Faction' },
            { value: 'baronial', label: 'Preset: Baronial Faction' },
            { value: 'undead', label: 'Preset: Undead Faction' }
        ];
        const presetSelectHtml = '<div style="display:flex;gap:4px;margin-top:6px;">' +
            '<select id="enemPresetChoice" style="flex:1;padding:3px 6px;border:1px solid var(--edge);background:var(--panel2);color:var(--text);border-radius:4px;font-size:10px;">' +
            presetOptions.map(function (o) { return '<option value="' + esc(o.value) + '">' + esc(o.label) + '</option>'; }).join('') +
            '</select>' +
            '<button class="sm" type="button" data-addpreset style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:4px 8px;cursor:pointer;font-size:10px;">Add preset</button>' +
            '</div>';
        const poolRows = (camp.enemyPools || []).map(function (p, i) {
            const chips = (function (ids) {
                const groups = {};
                const order = [];
                (ids || []).forEach(function (id) { const fam = familyOf(id); const gname = (fam && fam.family_name) ? fam.family_name : (enemyById && enemyById[id] ? ((typeof L === 'function') ? (L(enemyById[id], 'name') || id) : (enemyById[id].name || enemyById[id].name_en || id)) : id); if (!groups[gname]) {
                    groups[gname] = { ids: [], sample: (enemyById && enemyById[id]) || { id: id } };
                    order.push(gname);
                } groups[gname].ids.push(id); });
                return order.map(function (gname) {
                    const g = groups[gname];
                    const src = g.sample;
                    const psrc = portrait(src || { id: g.ids[0] });
                    const rankTag = function (id) { const manual = (camp.enemyTags && camp.enemyTags[id]) || ''; const listed = (typeof ENEMY_TAG_BY_LIST !== 'undefined' && ENEMY_TAG_BY_LIST[id]) || ''; const auto = !manual && !listed ? (/boss/i.test(String(id || '')) ? 'boss' : (/named/i.test(String(id || '')) ? 'mini' : '')) : ''; const tag = manual || listed || auto; const order = { 'base': 0, '': 1, 'none': 1, 'mini': 2, 'boss': 3 }; return (typeof order[tag] !== 'undefined') ? order[tag] : 1; };
                    const rankedIds = g.ids.slice().sort(function (a, b) { const ea = enemyById && enemyById[a]; const eb = enemyById && enemyById[b]; const aa = (ea && ea.act) ? ea.act : 99; const ab = (eb && eb.act) ? eb.act : 99; const r = rankTag(a) - rankTag(b); if (r !== 0)
                        return r; if (aa !== ab)
                        return aa - ab; return String(a).localeCompare(String(b)); });
                    const idList = rankedIds.map(function (id) { const e = enemyById && enemyById[id]; const label = esc(e ? ((typeof L === 'function') ? (L(e, 'name') || id) : (e.name || e.name_en || id)) : id); return '<span style="display:inline-flex;align-items:center;gap:3px;margin-right:6px;"><button type="button" class="sm" data-rmpool="' + esc(id) + '" data-pool="' + i + '" style="border:0;background:transparent;color:var(--text);cursor:pointer;font-size:10px;line-height:1;padding:0;">x</button><span style="font-size:11px;">' + label + '</span></span>'; }).join(' ');
                    return '<span style="display:inline-flex;align-items:center;gap:4px;margin:2px 6px 2px 0;padding:3px 6px;background:var(--panel);border:1px solid var(--edge);border-radius:4px;">' + (psrc ? '<img src="' + psrc + '" style="width:30px;height:30px;object-fit:contain;border-radius:4px;">' : '') + '<span style="font-size:11px;">' + idList + '</span></span>';
                }).join('');
            })(Array.isArray(p.enemies) ? p.enemies : []);
            return '<div style="margin-bottom:6px;padding:6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel2);">' +
                '<div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">' +
                '<strong>Pool ' + (i + 1) + '</strong>' + (p && p.name ? ' <span style="color:var(--dim);font-size:10px;">' + esc(p.name) + '</span>' : '') + (i === enemyPoolsSelected ? ' <span style="color:var(--verd);font-size:10px;">active</span>' : '') +
                ' <button class="sm" data-selectpool="' + i + '">select</button>' + ' <button class="sm" data-delpool="' + i + '">Del pool</button>' +
                ' <span style="color:var(--dim);font-size:10px;">' + (p.enemies || []).length + ' enemies</span>' +
                '</div>' +
                '<div style="margin-top:4px;font-size:11px;color:var(--text);"' + ((Array.isArray(p.enemies) && p.enemies.length) ? '' : ' style="opacity:.5"') + '>' + ((Array.isArray(p.enemies) && p.enemies.length) ? chips : 'Empty') + '</div>' +
                (Array.isArray(p.enemies) && p.enemies.length ? '<div style="margin-top:4px;font-size:10px;color:var(--dim);user-select:all;word-break:break-all;">' + esc(p.enemies.join(', ')) + '</div>' : '') +
                '</div>';
        }).join('');
        const poolSection = '<div style="margin-top:12px;border:1px solid var(--edge);border-radius:6px;padding:8px;background:var(--panel);max-width:980px;margin-left:auto;margin-right:auto;">' +
            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">' +
            '<h3 style="margin:0;font-size:14px;">Enemy Pools (' + camp.enemyPools.length + ')</h3>' +
            '<button class="sm" type="button" data-createpool style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">Create pool</button>' +
            '</div>' +
            presetSelectHtml +
            (poolRows || '<p style="color:var(--dim);font-size:12px;">No enemy pools yet. Create one above.</p>') +
            '</div>';
        main.innerHTML =
            '<div style="width:980px;max-width:100%;margin:0 auto 8px;display:flex;flex-direction:column;gap:4px;border:1px solid var(--edge);border-radius:6px;padding:6px;background:var(--panel2);">' + mechSel + themeSel + customSel +
                '<div style="text-align:right;display:flex;gap:4px;justify-content:flex-end;align-items:center;flex-wrap:wrap;">' +
                '<button id="loadExtEnemyData" class="sm" type="button" style="border:1px solid var(--edge);border-radius:4px;padding:3px 8px;cursor:pointer;font-size:10px;background:var(--panel2);color:var(--text);">Load game data</button>' +
                '<span id="extEnemyDataStatus" style="font-size:10px;color:var(--dim);margin-left:6px;">External enemy data: not loaded</span>' +
                '<button id="enemyFilterMode" class="sm" type="button" style="border:1px solid var(--edge);border-radius:4px;padding:3px 8px;cursor:pointer;font-size:10px;background:var(--panel2);color:var(--text);">Filter: ' + (enemyFilterMode === 'and' ? 'AND (all selected)' : 'OR (any selected)') + '</button>' +
                '</div>' +
                '</div>' +
                '<div style="display:grid;grid-template-columns:180px minmax(0,1fr) 360px;gap:12px;max-width:1520px;margin:0 auto;align-items:start;">' +
                famNav +
                '<div style="min-width:0;">' + blocks + '' + '</div>' +
                '<div style="position:sticky;top:8px;height:calc(100vh - 220px);overflow-y:scroll;overscroll-behavior:contain;">' + poolSection + '</div>' +
                '</div>';
        main.querySelectorAll('[data-mech]').forEach(function (cb) { cb.addEventListener('change', function () { var t = cb.getAttribute('data-mech'); if (cb.checked) {
            if (enemyMechFilter.indexOf(t) < 0)
                enemyMechFilter.push(t);
        }
        else {
            enemyMechFilter = enemyMechFilter.filter(function (v) { return v !== t; });
        } renderEnemiesCategory(); }); });
        main.querySelectorAll('[data-theme]').forEach(function (cb) { cb.addEventListener('change', function () { var t = cb.getAttribute('data-theme'); if (cb.checked) {
            if (enemyThemeFilter.indexOf(t) < 0)
                enemyThemeFilter.push(t);
        }
        else {
            enemyThemeFilter = enemyThemeFilter.filter(function (v) { return v !== t; });
        } renderEnemiesCategory(); }); });
        const _fm = main.querySelector('#enemyFilterMode');
        if (_fm)
            _fm.addEventListener('click', function () { enemyFilterMode = (enemyFilterMode === 'and' ? 'or' : 'and'); renderEnemiesCategory(); });
        const _led = main.querySelector('#loadExtEnemyData');
        if (_led)
            _led.addEventListener('click', function () { openExternalEnemyGameDataPicker(); });
        main.querySelectorAll('[data-famjump]').forEach(function (btn) { btn.addEventListener('click', function () { var name = btn.getAttribute('data-famjump'); var tg = main.querySelector('[data-fam="' + (window.CSS && CSS.escape ? CSS.escape(name) : name) + '"]'); if (tg)
            tg.scrollIntoView({ behavior: 'smooth', block: 'start' }); }); });
        const _c = main.querySelector('#enemCreatePool');
        if (_c)
            _c.addEventListener('click', function () { if (!camp.enemyPools)
                camp.enemyPools = []; camp.enemyPools.push({ enemies: [] }); enemyPoolsSelected = camp.enemyPools.length - 1; renderEnemiesCategory(); if (typeof ensureMapEnemyPoolsFromCamp === 'function') {
                ensureMapEnemyPoolsFromCamp();
                if (typeof renderPalette === 'function')
                    renderPalette();
                if (typeof renderRight === 'function')
                    renderRight();
                if (typeof refreshRandomPoolDropdown === 'function')
                    refreshRandomPoolDropdown();
            } });
        const _s = main.querySelector('#enemPoolSel');
        if (_s)
            _s.addEventListener('change', function () { enemyPoolsSelected = parseInt(_s.value, 10); renderEnemiesCategory(); });
        main.querySelectorAll('[data-enempool]').forEach(function (btn) { btn.addEventListener('click', function () { var id = btn.getAttribute('data-enempool'); var pi = parseInt(btn.getAttribute('data-pool'), 10); var p = camp.enemyPools && camp.enemyPools[pi]; if (!p)
            return; if (!Array.isArray(p.enemies))
            p.enemies = []; var i = p.enemies.indexOf(id); if (i < 0)
            p.enemies.push(id);
        else
            p.enemies.splice(i, 1); renderEnemiesCategory(); if (typeof ensureMapEnemyPoolsFromCamp === 'function') {
            ensureMapEnemyPoolsFromCamp();
            if (typeof renderPalette === 'function')
                renderPalette();
            if (typeof renderRight === 'function')
                renderRight();
            if (typeof refreshRandomPoolDropdown === 'function')
                refreshRandomPoolDropdown();
        } }); });
        main.querySelectorAll('[data-createpool]').forEach(function (b) { b.addEventListener('click', function () { if (!camp.enemyPools)
            camp.enemyPools = []; camp.enemyPools.push({ name: 'Base', enemies: [] }); enemyPoolsSelected = camp.enemyPools.length - 1; renderEnemiesCategory(); if (typeof ensureMapEnemyPoolsFromCamp === 'function') {
            ensureMapEnemyPoolsFromCamp();
            if (typeof renderPalette === 'function')
                renderPalette();
            if (typeof renderRight === 'function')
                renderRight();
            if (typeof refreshRandomPoolDropdown === 'function')
                refreshRandomPoolDropdown();
        } }); });
        main.querySelectorAll('[data-addpreset]').forEach(function (b) {
            b.addEventListener('click', function () {
                if (!camp.enemyPools)
                    camp.enemyPools = [];
                const sel = main.querySelector('#enemPresetChoice');
                const val = sel ? sel.value : '';
                if (!val)
                    return;
                const allowedAct2 = forgeAllowedAct2();
                let ids = [];
                if (val === 'base') {
                    ids = [
                        'ENEMY_BERSERKER_1', 'ENEMY_WARY_BANDIT_1', 'ENEMY_ZEALOT_1', 'ENEMY_GOLEM_1', 'ENEMY_FAE_1',
                        'ENEMY_WOLF_1', 'ENEMY_SPECTER_1', 'ENEMY_WIGHT_1', 'ENEMY_HARBINGER_1', 'ENEMY_BLOOD_SISTER_1',
                        'ENEMY_DOOMCALLER_1', 'ENEMY_SALAMANDER_1', 'ENEMY_VAMPIRE_1', 'ENEMY_REANIMATE_1', 'ENEMY_VIPER_1',
                        'ENEMY_MERCENARY_1'
                    ];
                }
                else if (val === 'uthuk') {
                    ids = [
                        'ENEMY_BANDIT_CRAZED_1', 'ENEMY_FAE_RU_SPAWN', 'ENEMY_GOLEM_RAGESTONE_1', 'ENEMY_BERSERKER_1',
                        'ENEMY_BERSERKER_FLAYED', 'ENEMY_BLOOD_SISTER_1', 'ENEMY_BLOOD_SISTER_NIGHT', 'ENEMY_WOLF_RED_EYED',
                        'ENEMY_ZEALOT_CRIMSON_1'
                    ];
                }
                else if (val === 'dragon') {
                    ids = [
                        'ENEMY_BANDIT_RUNEBLADE_1', 'ENEMY_Q7_BANDIT_SNIPER', 'ENEMY_FAE_HEATH_SPAWN', 'ENEMY_GOLEM_RUNEBOUND_1',
                        'ENEMY_HARBINGER_1', 'ENEMY_FIREBREATHER', 'ENEMY_HARBINGER_VANGUARD_1', 'ENEMY_WOLF_ELDERBONE',
                        'ENEMY_BOSS_GREYSDON', 'ENEMY_ZEALOT_DREAD_1'
                    ];
                }
                else if (val === 'baronial') {
                    ids = [
                        'ENEMY_BANDIT_BARONIAL_1', 'ENEMY_BANDIT_BARONIAL_ARBALESTER_1', 'ENEMY_GOLEM_BARONIAL_1',
                        'ENEMY_HARBINGER_BARONIAL_1', 'ENEMY_WOLF_BARONIAL_1', 'ENEMY_ZEALOT_BARONIAL_1'
                    ];
                }
                else if (val === 'undead') {
                    ids = [
                        'ENEMY_BANDIT_SHADOWALK_1', 'ENEMY_FAE_MIST_SPAWN', 'ENEMY_GOLEM_MISTWALKER_1', 'ENEMY_SPECTER_1',
                        'Q8_GYLDREN', 'ENEMY_SPECTER_DEATHBORN', 'ENEMY_SPECTER_RUNEMARKED', 'ENEMY_SUMMONED_SPECTER',
                        'ENEMY_BLOOD_SISTER_UNDEAD', 'ENEMY_WIGHT_1', 'ENEMY_WIGHT_BLOODGUARD', 'ENEMY_WOLF_PUTRID',
                        'ENEMY_ZEALOT_SQ2', 'ENEMY_ZEALOT_PALE_1'
                    ];
                }
                else if (val === 'act1') {
                    ids = (DATA.enemies || []).filter(function (e) { return (itemActOf ? itemActOf(e) : e.act || 1) < 2; }).map(function (e) { return e.id; });
                }
                else if (val === 'act2') {
                    ids = (DATA.enemies || []).filter(function (e) { return !((itemActOf ? itemActOf(e) : e.act || 1) < 2); }).map(function (e) { return e.id; });
                }
                else if (val === 'mini' || val === 'boss') {
                    ids = (DATA.enemies || []).filter(function (e) { return !!(ENEMY_TAG_BY_LIST[e.id] === val || (camp.enemyTags && camp.enemyTags[e.id] === val)); }).map(function (e) { return e.id; });
                    if (!ids.length) {
                        ids = Object.keys(ENEMY_TAG_BY_LIST).filter(function (id) { return ENEMY_TAG_BY_LIST[id] === val; });
                    }
                }
                else if (val.indexOf('family:') === 0) {
                    const fname = val.slice('family:'.length);
                    const fam = presetFamilies.find(function (f) { return f.family_name === fname; });
                    if (fam)
                        ids = fam.member_ids.slice();
                }
                ids = Array.from(new Set(ids)).filter(function (id) {
                    const e = (DATA.enemies || []).find(function (x) { return x.id === id; }) || ((typeof state !== 'undefined' && state && Array.isArray(state.custom && state.custom.enemies)) ? state.custom.enemies.find(function (x) { return x.id === id; }) : undefined);
                    if (!e)
                        return true;
                    const act = (itemActOf ? itemActOf(e) : (e.act || 1));
                    return !(act >= 2 && !allowedAct2);
                });
                var poolName = 'Custom Pool';
                if (val === 'base')
                    poolName = 'Base';
                else if (val === 'uthuk')
                    poolName = 'Uthuk Faction';
                else if (val === 'dragon')
                    poolName = 'Dragon Faction';
                else if (val === 'baronial')
                    poolName = 'Baronial Faction';
                else if (val === 'undead')
                    poolName = 'Undead Faction';
                else if (val === 'act1')
                    poolName = 'Act 1 Pool';
                else if (val === 'act2')
                    poolName = 'Act 2 Pool';
                else if (val === 'mini')
                    poolName = 'Mini-Bosses';
                else if (val === 'boss')
                    poolName = 'Bosses';
                else if (val.indexOf('family:') === 0)
                    poolName = val.slice('family:'.length) + ' Pool';
                camp.enemyPools.push({ name: poolName, enemies: ids });
                enemyPoolsSelected = camp.enemyPools.length - 1;
                renderEnemiesCategory();
            });
        });
        main.querySelectorAll('[data-selectpool]').forEach(function (b) { b.addEventListener('click', function () { enemyPoolsSelected = parseInt(b.getAttribute('data-selectpool'), 10); renderEnemiesCategory(); }); });
        main.querySelectorAll('[data-delpool]').forEach(function (b) { b.addEventListener('click', function () { var idx = parseInt(b.getAttribute('data-delpool'), 10); if (isNaN(idx))
            return; camp.enemyPools.splice(idx, 1); if (camp.enemyPools.length === 0)
            enemyPoolsSelected = -1;
        else if (enemyPoolsSelected >= camp.enemyPools.length)
            enemyPoolsSelected = camp.enemyPools.length - 1; renderEnemiesCategory(); }); });
        main.querySelectorAll('[data-rmpool]').forEach(function (b) { b.addEventListener('click', function () { var pid = b.getAttribute('data-pool'); var eid = b.getAttribute('data-rmpool'); var p = camp.enemyPools && camp.enemyPools[parseInt(pid, 10)]; if (!p || !Array.isArray(p.enemies))
            return; p.enemies = p.enemies.filter(function (x) { return x !== eid; }); renderEnemiesCategory(); }); });
        main.querySelectorAll('[data-forcustedit]').forEach(function (b) { b.addEventListener('click', function () { openForgeCustomEnemy(b.getAttribute('data-forcustedit')); }); });
        main.querySelectorAll('[data-forcustdel]').forEach(function (b) { b.addEventListener('click', function () { var id = b.getAttribute('data-forcustdel'); camp.customEnemies = (camp.customEnemies || []).filter(function (c) { return c.id !== id; }); renderEnemiesCategory(); }); });
        main.querySelectorAll('[data-forcustbase]').forEach(function (b) {
            b.addEventListener('click', function () {
                const baseId = b.getAttribute('data-forcustbase');
                function _findExisting() {
                    var f = null;
                    if (camp && Array.isArray(camp.customEnemies)) {
                        f = camp.customEnemies.find(function (c) { return c.id === baseId || c.base === baseId; });
                        if (f)
                            return f;
                    }
                    if (typeof state !== 'undefined' && state && Array.isArray(state.custom && state.custom.enemies)) {
                        f = state.custom.enemies.find(function (c) { return c.id === baseId || c.base === baseId; });
                        if (f)
                            return f;
                    }
                    if (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) {
                        f = DATA.enemies.find(function (e) { return e.id === baseId && e.custom; });
                        if (f)
                            return f;
                    }
                    return null;
                }
                const existing = _findExisting();
                openForgeCustomEnemy(existing ? existing.id : null, baseId);
            });
        });
    }
    function sharedVariants(slot, rune) {
        const keyHint = rune.toUpperCase();
        return partVariants('Rune', slot).filter(function (w) { return String(w.id || '').toUpperCase().indexOf(keyHint) >= 0; });
    }
    function sharedCol(rune) {
        const aArr = sharedVariants('A', rune).filter(function (w) { return inStartInv(w.id) || isDefaultPart('Rune', 'A', w.id); });
        const cArr = sharedVariants('C', rune).filter(function (w) { return inStartInv(w.id) || isDefaultPart('Rune', 'C', w.id); });
        const bId = 'WEAPON_PART_B_' + rune;
        const bPart = state.weaponParts.find(function (w) { return w.id === bId; });
        const aKey = 'shared|Rune|A|' + rune;
        const cKey = 'shared|Rune|C|' + rune;
        let aIdx = carIdx[aKey];
        if (aIdx == null || aIdx < 0 || aIdx >= aArr.length) {
            const def = aArr.find(function (w) { return isDefaultPart('Rune', 'A', w.id); });
            const wf = aArr.filter(function (w) { return partFlavor(w); });
            if (def)
                aIdx = aArr.indexOf(def);
            else if (wf.length)
                aIdx = aArr.indexOf(wf[0]);
            else
                aIdx = 0;
        }
        let cIdx = carIdx[cKey];
        if (cIdx == null || cIdx < 0 || cIdx >= cArr.length) {
            const def = cArr.find(function (w) { return isDefaultPart('Rune', 'C', w.id); });
            const wf = cArr.filter(function (w) { return partFlavor(w); });
            if (def)
                cIdx = cArr.indexOf(def);
            else if (wf.length)
                cIdx = cArr.indexOf(wf[0]);
            else
                cIdx = 0;
        }
        const aCur = aArr.length ? aArr[aIdx] : null;
        const cCur = cArr.length ? cArr[cIdx] : null;
        const car = function (cls, slot, arr, idx, key, showImg) {
            if (!arr.length)
                return '<div style="color:var(--dim);font-size:12px;text-align:center;padding:8px 0;">none</div>';
            const p = arr[idx];
            const name = prettyName((typeof L === 'function') ? L(p, 'name') : (p.name || p.name_en || p.id));
            const imgTag = (showImg && !hasNoArt(p.id)) ? '<img src="../img/weapon/' + String(p.id).replace(/_UPGRADED$/i, '').replace(/_PLUS$/i, '') + '.png" style="width:100%;max-width:180px;aspect-ratio:1/1;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:6px;margin-bottom:6px;" onerror="this.style.display=&quot;none&quot;;">' : '';
            const flavor = prettyName(partFlavor(p));
            const owned = arr.filter(function (w) { return inStartInv(w.id); }).length;
            return '<div style="border:1px solid var(--edge);background:var(--panel);border-radius:6px;padding:8px;width:100%;max-width:240px;">' +
                '<div style="font-size:11px;color:var(--dim);margin-bottom:4px;">' + slot + ' part (' + (idx + 1) + '/' + arr.length + ' · owned ' + owned + ')</div>' +
                (imgTag ? (imgTag + '<div style="margin-bottom:4px;"></div>') : '') +
                '<div style="display:flex;align-items:center;gap:8px;justify-content:space-between;margin-bottom:6px;">' +
                (arr.length > 1 ? '<button data-sharedstep="' + key + '|-1" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;cursor:pointer;padding:2px 8px;">&lt;</button>' : '') +
                '<div style="flex:1;text-align:center;font-size:13px;word-break:break-word;">' + esc(name) + '</div>' +
                (arr.length > 1 ? '<button data-sharedstep="' + key + '|1" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;cursor:pointer;padding:2px 8px;">&gt;</button>' : '') +
                '</div>' +
                (flavor ? '<div style="color:var(--dim);font-size:11px;text-align:center;margin-bottom:6px;line-height:1.3;">' + esc(flavor) + '</div>' : '') +
                '<div style="margin-top:6px;text-align:center;"><button class="sm" data-custedit="' + esc(p.id) + (p.custom ? '' : '|' + cls + '|' + slot) + '" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:4px 10px;cursor:pointer;font-size:12px;">' + (p.custom ? 'Edit' : 'Copy') + '</button></div>' +
                '</div>';
        };
        const ownedShared = sharedVariants('A', rune).some(function (w) { return inStartInv(w.id); }) || inStartInv('WEAPON_PART_B_' + rune) || sharedVariants('C', rune).some(function (w) { return inStartInv(w.id); });
        return '<div style="display:flex;flex-direction:column;align-items:center;gap:8px;padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:8px;opacity:' + (ownedShared ? '1' : '.45') + ';filter:' + (ownedShared ? 'none' : 'grayscale(1)') + ';">' +
            '<div style="font-weight:600;margin-bottom:6px;">' + rune.replace(/_/g, ' ') + (/DRAGONSBANE|FEAR|SUNBURST/i.test(rune) ? ' (Act II)' : '') + '</div>' +
            '<div style="font-size:11px;color:' + ((sharedVariants('A', rune).some(function (w) { return inStartInv(w.id); }) || inStartInv('WEAPON_PART_B_' + rune) || sharedVariants('C', rune).some(function (w) { return inStartInv(w.id); })) ? 'var(--verd)' : 'var(--dim)') + ';margin-bottom:6px;">' + ((sharedVariants('A', rune).some(function (w) { return inStartInv(w.id); }) || inStartInv('WEAPON_PART_B_' + rune) || sharedVariants('C', rune).some(function (w) { return inStartInv(w.id); })) ? 'In Starting Inventory' : 'Not in Starting Inventory') + '</div>' +
            car('Rune', 'A', aArr, aIdx, aKey, true) +
            (!ownedShared ? '<div style="text-align:center;margin-top:6px;"><button data-addshared="' + rune + '" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;cursor:pointer;font-weight:600;font-size:12px;">Add to Starting Inventory</button></div>' : '') +
            '</div>';
    }
    function renderSharedCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        const runes = ['DRAGONSBANE', 'FEAR', 'ICE_STORM', 'LIGHTNING_STRIKE', 'RUNE_OF_BLADES', 'SUNBURST'];
        const act1Runes = runes.filter(function (r) { return !/DRAGONSBANE|FEAR|SUNBURST/i.test(r); });
        const act2Runes = runes.filter(function (r) { return /DRAGONSBANE|FEAR|SUNBURST/i.test(r); });
        const act1Cols = act1Runes.map(function (rune) { return sharedCol(rune); }).join('');
        const act2Cols = act2Runes.map(function (rune) { return sharedCol(rune); }).join('');
        main.innerHTML =
            '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
                '<button id="forgeAddAllAct" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Add all upgraded for selected Acts</button>' +
                '<button id="forgeManageStart" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Manage Starting Inventory</button>' +
                '</div>' +
                '<h2 style="margin:0 0 8px 0;font-size:16px;">Shared Weapons - Act I</h2>' +
                '<div style="display:grid;grid-template-columns:repeat(2,1fr);gap:12px;align-content:start;margin-bottom:10px;">' + act1Cols + '</div>' +
                '<h2 style="margin:0 0 8px 0;font-size:16px;">Shared Weapons - Act II</h2>' +
                '<div style="display:grid;grid-template-columns:repeat(2,1fr);gap:12px;align-content:start;">' + act2Cols + '</div>' +
                '<div id="forgeEditor" style="margin-top:12px;"></div>';
        main.querySelectorAll('[data-sharedstep]').forEach(function (b) {
            b.addEventListener('click', function () {
                const parts = b.getAttribute('data-sharedstep').split('|');
                const rune = parts[0], slot = parts[1], dir = parseInt(parts[parts.length - 1], 10);
                const key = 'shared|Rune|' + slot + '|' + rune;
                const arr = sharedVariants(slot, rune).filter(function (w) { return inStartInv(w.id) || isDefaultPart('Rune', slot, w.id); });
                if (!arr.length)
                    return;
                let idx = carIdx[key] || 0;
                idx = (idx + dir + arr.length) % arr.length;
                carIdx[key] = idx;
                renderSharedCategory();
            });
        });
        main.querySelectorAll('[data-editpart]').forEach(function (b) { b.addEventListener('click', function () { selected = b.getAttribute('data-editpart'); renderEditorTarget(); }); });
        const clearBtn = main.querySelector('#forgeInvClear');
        if (clearBtn)
            clearBtn.addEventListener('click', function () { main.querySelectorAll('input[data-startid]').forEach(function (cb) { setStartInv(cb.getAttribute('data-startid'), false); }); renderWeaponInventoryCategory(); });
    }
    function renderLoadoutCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (typeof abrirPantallaLoadout === 'function') {
            try {
                abrirPantallaLoadout();
            }
            catch (e) {
                console.warn('Open shared loadout failed', e && (e.stack || e));
            }
            return;
        }
        if (!main)
            return;
        main.innerHTML = '<div id="hlPantallaBody"></div>';
        if (typeof pintarPantallaLoadout === 'function')
            pintarPantallaLoadout();
    }
    // Botones del menú rápido: llevan a la sección correspondiente.
    function poolWireJump(main) {
        main.querySelectorAll('[data-pooljump]').forEach(function (b) {
            b.addEventListener('click', function () {
                const t = main.querySelector('[data-poolsec="' + b.getAttribute('data-pooljump') + '"]');
                if (t) t.scrollIntoView({ behavior: 'smooth', block: 'start' });
            });
        });
    }
    // Diseño común: menú rápido a la izquierda y caja clara con los grupos a la derecha.
    function poolLayoutHtml(built) {
        return '<div style="display:flex;flex-wrap:wrap;gap:12px;align-items:flex-start;">' +
            '<nav style="width:160px;flex:none;position:sticky;top:0;align-self:flex-start;max-height:70vh;overflow:auto;">' + poolNavHtml(built.nav) + '</nav>' +
            '<div style="flex:1 1 300px;min-width:0;padding:10px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;">' + built.html + '</div></div>';
    }
    function renderStartingInventoryCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        camp.start = camp.start || { items: [], reservedItems: [] };
        if (!Array.isArray(camp.start.items))
            camp.start.items = [];
        const ids = camp.start.items.map(function (i) { return i.id; });
        let allPool = [];
        if (typeof GRUPOS_INICIO === 'function') {
            GRUPOS_INICIO().filter(function (g) { return g && g[0] !== 'loot'; }).forEach(function (g) { (g[1] || []).forEach(function (x) { allPool.push(x); }); });
        }
        const poolById = {};
        allPool.forEach(function (x) { if (x && x.id)
            poolById[x.id] = x; });
        const allItems = sortPoolItems(ids.map(function (id) { var x = poolById[id] || (typeof DATA !== 'undefined' && DATA.recipes ? DATA.recipes.find(function (r) { return r.id === id; }) : null) || { id: id }; return x; }));
        function imageFor(id) {
            id = String(id || '');
            const _raw = id.replace(/^RECIPE_/i, ''); let base = /^CUSTOM_/i.test(_raw) ? artBase(_raw) : _raw.replace(/_UPGRADED$|_PLUS$/i, '');
            let folder = null;
            if (/ARMOR/.test(id))
                folder = 'armor';
            else if (/TRINKET/.test(id))
                folder = 'trinket';
            else if (/WEAPON_PART/.test(id))
                folder = 'weapon';
            else if (/CSM/.test(id) || /MAT_/.test(id))
                folder = 'csm';
            if (!folder)
                return '';
            return '<img src="../img/' + folder + '/' + base + '.png" style="width:40px;height:40px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:6px;" onerror="this.style.display=&quot;none&quot;;">';
        }
        function groupOf(x) {
            const id = String(x.id || '').toUpperCase();
            if (/ARMOR/.test(id))
                return 'Armor';
            if (/TRINKET/.test(id))
                return 'Trinkets';
            if (/WEAPON_PART/.test(id))
                return 'Weapons';
            if (/CSM/.test(id))
                return 'Consumables';
            if (/MAT_/.test(id))
                return 'Materials';
            return 'Other';
        }
        function titleOf(x) { const n = prettyName((typeof L === 'function') ? L(x, 'name') : (x.name || x.name_en || x.id)); return n || x.id; }
        function renderGroup(items) {
            const cells = items.map(function (x) {
                return '<div style="padding:6px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:8px;font-size:12px;line-height:1.2;">' + imageFor(x.id) + '<span style="word-break:break-all;flex:1;">' + esc(titleOf(x)) + '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div></span><button data-remove="' + x.id + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:2px 6px;cursor:pointer;font-size:10px;">RMV</button></div>';
            }).join('');
            return cells;
        }
        const startCell = function (x) {
            const name = titleOf(x);
            return '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;font-size:12px;line-height:1.2;">' + poolImageFor(x.id) + '<span style="word-break:break-all;flex:1;">' + esc(name) + actBadgeHtml(x) + '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div></span><button data-remove="' + esc(x.id) + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:2px 6px;cursor:pointer;font-size:10px;">Remove</button></div>';
        };
        const startBuilt = poolSectionsHtml(allItems, startCell);
        main.innerHTML =
            '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
                '<button id="forgeStartClear" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Clear</button>' +
                '</div>' +
                '<div style="color:var(--dim);font-size:12px;margin-bottom:8px;text-align:center;">Items in Starting Inventory.</div>' +
                (ids.length ? '' : '<p style="color:var(--dim);text-align:center;margin-top:20px;">No items.</p>') +
                poolLayoutHtml(startBuilt);
        poolWireJump(main);
        main.querySelectorAll('[data-remove]').forEach(function (b) {
            b.addEventListener('click', function () {
                const id = b.getAttribute('data-remove');
                camp.start.items = camp.start.items.filter(function (i) { return i.id !== id; });
                renderStartingInventoryCategory();
                if (typeof renderRight === 'function')
                    renderRight();
            });
        });
        const clearBtn = main.querySelector('#forgeStartClear');
        if (clearBtn)
            clearBtn.addEventListener('click', function () {
                if (typeof clearAllStartInv === 'function')
                    clearAllStartInv();
                if (typeof renderRight === 'function')
                    renderRight();
                renderStartingInventoryCategory();
            });
    }
    function renderReservedItemsCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        camp.start = camp.start || { items: [], reservedItems: [] };
        if (!Array.isArray(camp.start.reservedItems))
            camp.start.reservedItems = [];
        const ids = camp.start.reservedItems.slice();
        const allPool = [];
        if (typeof GRUPOS_INICIO === 'function') {
            GRUPOS_INICIO().filter(function (g) { return g && g[0] !== 'loot'; }).forEach(function (g) { (g[1] || []).forEach(function (x) { allPool.push(x); }); });
        }
        const poolById = {};
        allPool.forEach(function (x) { if (x && x.id) poolById[x.id] = x; });
        const allItems = sortPoolItems(ids.map(function (id) {
            return poolById[id] || (typeof DATA !== 'undefined' && DATA.recipes ? DATA.recipes.find(function (r) { return r.id === id; }) : null) || (typeof DATA !== 'undefined' && DATA.gear ? DATA.gear.find(function (g) { return g.id === id; }) : null) || (typeof DATA !== 'undefined' && DATA.weapons ? DATA.weapons.find(function (w) { return w.id === id; }) : null) || { id: id };
        }));
        const cellFn = function (x) {
            const name = prettyName((typeof L === 'function') ? L(x, 'name') : (x.name || x.name_en || x.id));
            const flavor = (typeof partFlavor === 'function') ? partFlavor(x) : '';
            const title = flavor || name || x.id;
            return '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;font-size:12px;line-height:1.2;">' + poolImageFor(x.id) + '<span style="word-break:break-all;flex:1;">' + esc(title) + actBadgeHtml(x) + fgReservedBadgeHtml(x.id) + (title !== x.id ? '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div>' : '') + fgReservedDetailHtml(x.id) + '</span><button data-release="' + esc(x.id) + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:2px 6px;cursor:pointer;font-size:10px;">Release</button></div>';
        };
        const built = poolSectionsHtml(allItems, cellFn);
        main.innerHTML =
            '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
                '<button id="forgeReservedClear" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Clear</button>' +
                '</div>' +
                '<div style="color:var(--dim);font-size:12px;margin-bottom:8px;text-align:center;">Reserved items (story/feat rewards).</div>' +
                (ids.length ? '' : '<p style="color:var(--dim);text-align:center;margin-top:20px;">No reserved items.</p>') +
                poolLayoutHtml(built);
        poolWireJump(main);
        main.querySelectorAll('[data-release]').forEach(function (b) {
            b.addEventListener('click', function () {
                const id = b.getAttribute('data-release');
                camp.start.reservedItems = camp.start.reservedItems.filter(function (x) { return x !== id; });
                renderReservedItemsCategory();
            });
        });
        const clearBtn = main.querySelector('#forgeReservedClear');
        if (clearBtn)
            clearBtn.addEventListener('click', function () { camp.start.reservedItems = []; renderReservedItemsCategory(); });
    }
    // Menú rápido en árbol: cada héroe y cada tipo de arma se pliega; las piezas A/B/C son los botones.
    // Menú rápido compacto y sin plegar: cada héroe, y debajo sus tipos de arma con sangría.
    function poolNavHtml(nav) {
        return nav.map(function (n) {
            return '<button data-pooljump="' + n.key + '" style="display:block;width:100%;text-align:left;margin:0 0 3px 0;padding:3px 8px;padding-left:' + (8 + (n.depth > 1 ? 14 : 0)) + 'px;background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;cursor:pointer;font-size:12px;font-weight:' + (n.depth <= 1 ? '600' : '400') + ';">' + esc(n.label) + '</button>';
        }).join('');
    }
    function renderItemPoolCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main)
            return;
        const pool = (typeof poolDeCampana === 'function') ? poolDeCampana() : { recetas: [], objetos: [] };
        const poolIds = new Set(pool.recetas.concat(pool.objetos));
        const allItems = [];
        const seen = {};
        if (typeof GRUPOS_INICIO === 'function') {
            GRUPOS_INICIO().filter(function (g) { return g && g[0] !== 'loot'; }).forEach(function (g) {
                (g[1] || []).forEach(function (x) {
                    if (x && x.id && !seen[x.id]) { seen[x.id] = 1; allItems.push(x); }
                });
            });
        }
        const avail = sortPoolItems(allItems.filter(function (x) { return poolIds.has(String(x.id)); }));
        const excludedAll = sortPoolItems(allItems.filter(function (x) { return typeof isExcludedItem === 'function' && isExcludedItem(x.id); }));
        // Sigue el filtro de Act principal: en Act I no se muestran objetos de Act II.
        const excluded = excludedAll.filter(function (x) { return forgeAllowedAct2() || itemActOf(x) < 2; });
        const cellFn = function (x) {
            const name = prettyName((typeof L === 'function') ? L(x, 'name') : (x.name || x.name_en || x.id));
            return '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;font-size:12px;line-height:1.2;">' + poolImageFor(x.id) + '<span style="word-break:break-all;flex:1;">' + esc(name) + actBadgeHtml(x) + '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div></span><button data-reserve="' + esc(x.id) + '" style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:2px 6px;cursor:pointer;font-size:10px;">RSV</button></div>';
        };
        const plainCell = function (x) {
            const name = prettyName((typeof L === 'function') ? L(x, 'name') : (x.name || x.name_en || x.id));
            return '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;font-size:12px;line-height:1.2;opacity:0.75;">' + poolImageFor(x.id) + '<span style="word-break:break-all;flex:1;">' + esc(name) + actBadgeHtml(x) + '<div style="color:var(--dim);font-size:11px;">' + esc(x.id) + '</div></span></div>';
        };
        const built = poolSectionsHtml(avail, cellFn);
        const nav = built.nav.slice();
        let exclHtml = '';
        if (excludedAll.length) {
            nav.push({ key: 'sec-excluded', label: 'Excluded (' + excluded.length + ')', depth: 0 });
            exclHtml = '<div data-poolsec="sec-excluded" style="margin-top:14px;padding-top:10px;border-top:1px solid var(--edge);">' +
                '<h3 style="margin:0 0 2px 0;font-size:15px;color:var(--text);font-weight:700;">Excluded (' + excluded.length + ')</h3>' +
                '<div style="color:var(--dim);font-size:11px;margin-bottom:6px;">Cannot be added to the Starting Inventory or the Item Pool, and is not exported.</div>' +
                (excluded.length ? '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(340px,1fr));gap:6px;">' + excluded.map(plainCell).join('') + '</div>' : '<p style="color:var(--dim);font-size:12px;">No excluded items for this act.</p>') + '</div>';
        }
        const navHtml = poolNavHtml(nav);
        main.innerHTML =
            '<div style="color:var(--dim);font-size:12px;margin-bottom:8px;text-align:center;">Available recipes and items not in Starting Inventory.</div>' +
            (avail.length ? '' : '<p style="color:var(--dim);text-align:center;margin-top:20px;">No available items.</p>') +
            '<div style="display:flex;flex-wrap:wrap;gap:12px;align-items:flex-start;">' +
                '<nav style="width:160px;flex:none;position:sticky;top:0;align-self:flex-start;max-height:70vh;overflow:auto;">' + navHtml + '</nav>' +
                '<div style="flex:1 1 300px;min-width:0;padding:10px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;">' + built.html + exclHtml + '</div>' +
            '</div>';
        main.querySelectorAll('[data-reserve]').forEach(function (b) {
            b.addEventListener('click', function () {
                const id = b.getAttribute('data-reserve');
                camp.start = camp.start || { items: [], reservedItems: [] };
                if (!Array.isArray(camp.start.reservedItems))
                    camp.start.reservedItems = [];
                if (camp.start.reservedItems.indexOf(id) === -1)
                    camp.start.reservedItems.push(id);
                renderItemPoolCategory();
            });
        });
        main.querySelectorAll('[data-pooljump]').forEach(function (b) {
            b.addEventListener('click', function () {
                const t = main.querySelector('[data-poolsec="' + b.getAttribute('data-pooljump') + '"]');
                if (t)
                    t.scrollIntoView({ behavior: 'smooth', block: 'start' });
            });
        });
    }
    function renderWeaponInventoryCategory() {
  const main = overlay.querySelector('#forgeMain');
  if (!main) return;
  if (!selectedHero) selectedHero = 'HERO_BRYNN';
  const heroes = (typeof HERO_ORDER !== 'undefined') ? HERO_ORDER : Object.keys(HERO_LABELS);
  // Shared has no loadout slots: its list is the Rune class (Part A only).
  const classes = selectedHero === 'HERO_SHARED' ? ['Rune'] : (HERO_DEFAULT_LOADOUT_CLASSES[selectedHero] || []);
  const left = heroes.map(function (h) {
    const on = h === selectedHero;
    return '<button data-hero="' + h + '" style="padding:10px 6px;background:' + (on ? 'var(--torch)' : 'var(--panel2)') +
      ';color:' + (on ? 'var(--ink)' : 'var(--text)') + ';border:1px solid var(--edge);border-radius:6px;cursor:pointer;font-weight:' + (on ? '700' : '400') + ';">' + heroPortraitTag(h) + '<span>' + esc(HERO_LABELS[h] || h) + '</span></button>';
  }).join('');

  /* Retrato del héroe: ../img/heros/<Nombre>.jpeg (o .png). Si no existe, se oculta. */
  function heroPortraitTag(h) {
    var base = '../img/heros/' + (HERO_LABELS[h] || h);
    return '<img src="' + base + '.jpeg" data-alt="' + base + '.png" '
      + 'onerror="if(this.dataset.alt){var a=this.dataset.alt;this.dataset.alt=\'\';this.src=a;}else{this.style.display=\'none\';}" '
      + 'style="width:100%;height:auto;aspect-ratio:1/1;object-fit:cover;border-radius:4px;display:block;margin:0 0 4px;">';
  }
  function groupRows(cls, slotLetter) {
    const allowedAct2 = forgeAllowedAct2();
    const parts = state.weaponParts.filter(function (w) {
      if ((slotLetter === 'B' || slotLetter === 'C') && /_0$/i.test(String(w.id || ''))) return false;
      if (itemActOf({ id: w.id }) >= 2 && !allowedAct2) return false;
      return w.class === cls && w.slot === slotLetter;
    });
    const seen = new Set();
    const families = [];
    parts.forEach(function (w) {
      const base = String(w.id || '').replace(/_UPGRADED$/i, '');
      if (!seen.has(base)) { seen.add(base); families.push(base); }
    });
    families.sort(function (a, b) { return String(a).localeCompare(String(b)); });
    return families.map(function (baseId) {
      const plusId = baseId + '_UPGRADED';
      const basePart = parts.find(function (x) { return x.id === baseId; });
      const plusPart = parts.find(function (x) { return x.id === plusId; });
      const g = basePart || plusPart;
      const baseOwned = inStartInv(baseId);
      const plusOwned = inStartInv(plusId);
      const isCustom = /^CUSTOM_/i.test(baseId);
      const img = '<img src="../img/weapon/' + esc(artBase(baseId)) + '.png" style="width:40px;height:40px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;margin-right:8px;" onerror="this.style.display=&quot;none&quot;;">';
      const wname = prettyName(g ? (typeof L === 'function' ? (L(g, 'name') || baseId) : (g.name || g.name_en || baseId)) : baseId);
      const flavor = partFlavor(g || {});
      const partAct = itemActOf({ id: baseId });
      return '<div style="padding:6px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:8px;">' +
        img +
        '<div style="flex:1;font-size:12px;word-break:break-all;">' + esc(wname) + (partAct >= 2 ? '<span style="display:inline-block;border:1px solid var(--torch);color:var(--torch);border-radius:4px;padding:0 6px;font-size:11px;margin-left:6px;vertical-align:middle;">Act II</span>' : '') +
        (flavor && flavor !== wname ? '<div style="color:var(--dim);font-size:11px;">' + esc(flavor) + '</div>' : '') +
        '<div style="color:var(--dim);font-size:11px;">' + esc(baseId) + '</div></div>' +
        '<div style="display:flex;flex-direction:column;gap:4px;align-items:flex-start;">' +
        (basePart ? '<label style="display:flex;align-items:center;gap:4px;font-size:12px;' + (plusOwned ? 'opacity:.45;' : '') + '"><input type="checkbox" data-startid="' + esc(baseId) + '" ' + (baseOwned ? 'checked' : '') + (plusOwned ? ' disabled' : '') + '> Base</label>' : '') +
        (plusPart ? '<label style="display:flex;align-items:center;gap:4px;font-size:12px;"><input type="checkbox" data-startid="' + esc(plusId) + '" ' + (plusOwned ? 'checked' : '') + '> Upgraded</label>' : '') +
        '</div>' +
        '<button class="sm" data-custedit="' + esc(baseId) + (isCustom ? '' : '|' + cls + '|' + slotLetter) + '" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:4px 8px;cursor:pointer;font-size:11px;">' + (isCustom ? 'Edit' : 'Copy') + '</button>' +
        '</div>';
    }).join('');
  }

  const slotsHtml = classes.map(function (cls, i) {
    return '<div style="border:1px solid var(--edge);border-radius:8px;padding:8px;margin-bottom:10px;background:var(--panel);">' +
      '<div style="font-weight:600;margin-bottom:8px;">' + (selectedHero === 'HERO_SHARED' ? 'Shared' : 'Slot ' + (i + 1) + ' - ' + esc(cls)) + '</div>' +
      '<div style="margin-bottom:6px;font-size:12px;color:var(--dim);">Part A</div>' + (groupRows(cls, 'A') || '<p style="color:var(--dim);font-size:12px;">No items</p>') +
      '<div style="margin:8px 0 6px 0;font-size:12px;color:var(--dim);">Part B</div>' + (groupRows(cls, 'B') || '<p style="color:var(--dim);font-size:12px;">No items</p>') +
      '<div style="margin:8px 0 6px 0;font-size:12px;color:var(--dim);">Part C</div>' + (groupRows(cls, 'C') || '<p style="color:var(--dim);font-size:12px;">No items</p>') +
      '</div>';
  }).join('');

  main.innerHTML =
    '<div style="display:flex;gap:8px;justify-content:center;margin-bottom:10px;flex-wrap:wrap;position:static;background:var(--panel2);padding:8px 0;">' +
      '<button id="forgeInvAddBase" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Add all base</button>' +
      '<button id="forgeInvAddUpgraded" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Add all upgraded</button>' +
      '<button id="forgeInvAddBaseAll" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Add all base (all heroes)</button>' +
      '<button id="forgeInvAddUpgradedAll" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Add all upgraded (all heroes)</button>' +
      '<button id="forgeInvClear" style="background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;">Clear</button>' +
    '</div>' +
    '<div style="display:grid;grid-template-columns:130px 1fr;gap:12px;height:100%;">' +
      '<div style="display:flex;flex-direction:column;gap:8px;">' + left + '</div>' +
      '<div style="min-width:0;"><div style="display:grid;grid-template-columns:repeat(2,1fr);gap:12px;">' + slotsHtml + '</div></div>' +
    '</div>' +
    '<div id="forgeEditor" style="margin-top:12px;"></div>';

  main.querySelectorAll('button[data-hero]').forEach(function (b) {
    b.addEventListener('click', function () { selectedHero = b.getAttribute('data-hero'); renderWeaponInventoryCategory(); });
  });
  main.querySelectorAll('input[data-startid]').forEach(function (cb) {
    cb.addEventListener('change', function () {
      const id = cb.getAttribute('data-startid');
      if (cb.checked && /_UPGRADED$/i.test(id)) setStartInv(id.replace(/_UPGRADED$/i, ''), false);
      setStartInv(id, cb.checked);
      renderWeaponInventoryCategory();
    });
  });
  const addBaseBtn = main.querySelector('#forgeInvAddBase');
  if (addBaseBtn) addBaseBtn.addEventListener('click', function () {
    main.querySelectorAll('input[data-startid]').forEach(function (cb) {
      const id = cb.getAttribute('data-startid');
      if (!id || /_UPGRADED$/i.test(id)) return;
      if ((camp.start.items || []).some(function (i) { return i.id === id + '_UPGRADED'; })) return;
      setStartInv(id, true);
    });
    renderWeaponInventoryCategory();
  });
  const addUpgradedBtn = main.querySelector('#forgeInvAddUpgraded');
  if (addUpgradedBtn) addUpgradedBtn.addEventListener('click', function () {
    main.querySelectorAll('input[data-startid]').forEach(function (cb) {
      const id = cb.getAttribute('data-startid');
      if (!id || !/_UPGRADED$/i.test(id)) return;
      setStartInv(id, true);
      setStartInv(id.replace(/_UPGRADED$/i, ''), false);
    });
    renderWeaponInventoryCategory();
  });
  /* Item ids a hero's Weapons page lists (the same rows groupRows draws), without changing the page. */
  function weaponIdsForHero(h) {
    const prev = selectedHero;
    selectedHero = h;
    try {
      const cls = h === 'HERO_SHARED' ? ['Rune'] : (HERO_DEFAULT_LOADOUT_CLASSES[h] || []);
      const html = cls.map(function (c) { return groupRows(c, 'A') + groupRows(c, 'B') + groupRows(c, 'C'); }).join('');
      const ids = [];
      const re = /data-startid="([^"]+)"/g;
      let m;
      while ((m = re.exec(html))) ids.push(m[1]);
      return ids;
    } finally { selectedHero = prev; }
  }
  function weaponIdsAllHeroes() {
    const out = [];
    heroes.forEach(function (h) { weaponIdsForHero(h).forEach(function (id) { if (out.indexOf(id) < 0) out.push(id); }); });
    return out;
  }
  const addBaseAllBtn = main.querySelector('#forgeInvAddBaseAll');
  if (addBaseAllBtn) addBaseAllBtn.addEventListener('click', function () {
    weaponIdsAllHeroes().forEach(function (id) {
      if (/_UPGRADED$/i.test(id)) return;
      if ((camp.start.items || []).some(function (i) { return i.id === id + '_UPGRADED'; })) return;
      setStartInv(id, true);
    });
    renderWeaponInventoryCategory();
  });
  const addUpgradedAllBtn = main.querySelector('#forgeInvAddUpgradedAll');
  if (addUpgradedAllBtn) addUpgradedAllBtn.addEventListener('click', function () {
    weaponIdsAllHeroes().forEach(function (id) {
      if (!/_UPGRADED$/i.test(id)) return;
      setStartInv(id, true);
      setStartInv(id.replace(/_UPGRADED$/i, ''), false);
    });
    renderWeaponInventoryCategory();
  });
  const clearBtn = main.querySelector('#forgeInvClear');
  if (clearBtn) clearBtn.addEventListener('click', function () {
    main.querySelectorAll('input[data-startid]').forEach(function (cb) { setStartInv(cb.getAttribute('data-startid'), false); });
    renderWeaponInventoryCategory();
  });
}

    /* ---- Hero and Party pages ---- */
    function fgStart() {
        if (typeof camp === 'undefined' || !camp) return null;
        camp.start = camp.start || { gold: 0, items: [], skills: [] };
        return camp.start;
    }
    function fgChange(fn) { if (typeof cambio === 'function') cambio(fn); else fn(); }
    function fgHeroPortrait(h) {
        const base = '../img/heros/' + (HERO_LABELS[h] || h);
        return '<img src="' + base + '.jpeg" data-alt="' + base + '.png" alt="" style="width:56px;height:56px;object-fit:cover;border-radius:4px;display:block;margin:0 auto 4px;" onerror="if(this.dataset.alt){var a=this.dataset.alt;this.dataset.alt=\'\';this.src=a;}else{this.style.display=\'none\';}">';
    }
    /* Names of the skills and feats for every hero (from the in-game lists). */
const FG_SKILL_NAMES = {
        "SKILL_BRYNN_1": "Rallying Cry / Battle Cry",
        "SKILL_BRYNN_2": "Taunt / Field Medicine",
        "SKILL_BRYNN_3": "Bracing Presence / Righteous Vengeance",
        "SKILL_BRYNN_4": "Reprieve / Stout-Hearted",
        "SKILL_BRYNN_5": "Whirlwind / Adaptive Tactics",
        "SKILL_BRYNN_6": "Inspiring Fighter / Vigilant Watch",
        "SKILL_BRYNN_7": "Coordination / Into the Fray",
        "SKILL_BRYNN_8": "Stand Fast / Interpose",
        "SKILL_BRYNN_9": "Counterswing / Challenge",
        "SKILL_BRYNN_10": "Crashing Wave / Proud Stature",
        "SKILL_BRYNN_11": "Second Wind / Diehard",
        "SKILL_SYRUS_1": "Shared Pain / Shared Energy",
        "SKILL_SYRUS_2": "Cold Snap / Wings of Wind",
        "SKILL_SYRUS_3": "Pursuit of Knowledge / Verge of Breakthrough",
        "SKILL_SYRUS_4": "Phoenix Cry / Flames and Fury",
        "SKILL_SYRUS_5": "Bound in Battle / Synchronous Bond",
        "SKILL_SYRUS_6": "Helpful Companion / Sworn Companion",
        "SKILL_SYRUS_7": "Invoke Lightning / Entreat Darkness",
        "SKILL_SYRUS_8": "Cloud Cover / Magnetism",
        "SKILL_SYRUS_9": "Bonded Blast / Concerted Effort",
        "SKILL_SYRUS_10": "Feed on Life / Feed on Fire",
        "SKILL_SYRUS_11": "Phoenix Friendship Flare / Phoenix Friendship Unity",
        "SKILL_GALADEN_1": "Bloodwood Sap / Seasoned Hunter",
        "SKILL_GALADEN_2": "Prowess / Flow",
        "SKILL_GALADEN_3": "Blackroot Toxin / Backflip",
        "SKILL_GALADEN_4": "Confer / Precision",
        "SKILL_GALADEN_5": "Quickdraw / Outflank",
        "SKILL_GALADEN_6": "Flourish / Footwork",
        "SKILL_GALADEN_7": "Last Mercy / Death's Shadow",
        "SKILL_GALADEN_8": "Unwavering / Twin-Bloom Venom",
        "SKILL_GALADEN_9": "Seize the Moment / Hunter's Instinct",
        "SKILL_GALADEN_10": "Controlled Breathing / Press the Attack",
        "SKILL_GALADEN_11": "Wind of Blades / Pinpoint Targeting",
        "SKILL_VAERIX_1": "Destiny's Call / Fate's Embrace",
        "SKILL_VAERIX_2": "Passing Illness / Poultice",
        "SKILL_VAERIX_3": "Greater Purpose / Call to Greatness",
        "SKILL_VAERIX_4": "Encourage / Embolden",
        "SKILL_VAERIX_5": "Reassurance / Resilience",
        "SKILL_VAERIX_6": "Improved Methodology / Kind Words",
        "SKILL_VAERIX_7": "Zealous Fire / Fire Breath",
        "SKILL_VAERIX_8": "Mend / Calming Presence",
        "SKILL_VAERIX_9": "Shatter / Ever Forward",
        "SKILL_VAERIX_10": "Shape / Unyielding",
        "SKILL_VAERIX_11": "Speaker / Dreamer",
        "SKILL_KEHLI_1": "Try This / Try That",
        "SKILL_KEHLI_2": "Fixed It! / Again?",
        "SKILL_KEHLI_3": "I Got This / A Word of Caution",
        "SKILL_KEHLI_4": "Let's Do That Again / Can't Keep Me Down",
        "SKILL_KEHLI_5": "Trueforged / Pouch of Stardust",
        "SKILL_KEHLI_6": "Improvised Concoction / While the Iron's Hot",
        "SKILL_KEHLI_7": "Unstable Elements / Risky Design",
        "SKILL_KEHLI_8": "Stroke of Genius / Strip it for Parts",
        "SKILL_KEHLI_9": "Shield Construct / Nuts and Bolts",
        "SKILL_KEHLI_10": "Fire-Thrower Sentry / Spit and Baling Wire",
        "SKILL_KEHLI_11": "Temporal Reservoir / A Hope and a Prayer",
        "SKILL_CHANCE_1": "Disguise / Careful",
        "SKILL_CHANCE_2": "Fury / Lucky Strike",
        "SKILL_CHANCE_3": "Sleight of Hand / Shifty",
        "SKILL_CHANCE_4": "Distraction / Hidden Plans",
        "SKILL_CHANCE_5": "Underhanded / Hand of Fortune",
        "SKILL_CHANCE_6": "Out of the Shadows / Slip Through",
        "SKILL_CHANCE_7": "Hidden Blade / Contingency Plans",
        "SKILL_CHANCE_8": "Flickering Shadows / Draining Chill",
        "SKILL_CHANCE_9": "Dark Shift / Umbral Burst",
        "SKILL_CHANCE_10": "Hands of Night / Blades of Night",
        "SKILL_CHANCE_11": "Endless Void / Lie in Wait"
    };
const FG_FEAT_NAMES = {
        "FEAT_BRYNN_1": "Stand Ready: Attack with your sword in two consecutive rounds (5)",
        "FEAT_BRYNN_2": "Double Jeopardy: Attack one enemy two times with your hammer in the same round (5)",
        "FEAT_BRYNN_3": "Protector: Finish a round while enemies are on the map without any other hero having an injury (4)",
        "FEAT_BRYNN_4": "Keep the Peace: Deal damage to zealots and bandits with your attacks (25)",
        "FEAT_BRYNN_5": "Vanguard: Become wounded (1)",
        "FEAT_BRYNN_6": "On My Count: Open a door or gate before any hero attacks or interacts during a round (1)",
        "FEAT_BRYNN_7": "Backslash: Attack two different enemies with your sword during one round (5)",
        "FEAT_BRYNN_8": "Final Judgement: Defeat an enemy with your hammer (3)",
        "FEAT_BRYNN_9": "Necessary Sacrifice: Become wounded while no other hero has an injury (2)",
        "FEAT_BRYNN_10": "Just Reward: Deal damage to zealots and bandits with your attacks (50)",
        "FEAT_BRYNN_11": "Vanguard II: Win a quest with an injury (1)",
        "FEAT_BRYNN_12": "A Time for War: Attack three times during a round (2)",
        "FEAT_BRYNN_13": "United Front: Finish a round where all heroes attacked and dealt damage (3)",
        "FEAT_BRYNN_14": "Finish the Fight: Using your hammer, defeat an enemy that at least 1 other hero has damaged (2)",
        "FEAT_BRYNN_15": "Clean Up a Mess: Using your sword, defeat an enemy that at least 1 other hero has damaged (2)",
        "FEAT_BRYNN_16": "Stand Strong: Finish a round with 3 or more enemies in play (3)",
        "FEAT_BRYNN_17": "Hit Where it Hurts: Deal additional damage using enemy weaknesses (16)",
        "FEAT_BRYNN_18": "Too Stubborn to Die: Win a quest with a major injury (1)",
        "FEAT_BRYNN_19": "Ask for Trouble: Open a door or gate while there are enemies in play (2)",
        "FEAT_BRYNN_20": "In Adelynn's Name: Deal damage to dragonkind enemies with your attacks (75)",
        "FEAT_SYRUS_1": "Frontline Fighter: Attack an enemy you have not attacked before (6)",
        "FEAT_SYRUS_2": "Versatile: Attack then interact during the same round (2)",
        "FEAT_SYRUS_3": "Magic Touch: Attack fae and specters with your wand (5)",
        "FEAT_SYRUS_4": "Deconstructing a Mystery: Attack one or more animus with your staff (3)",
        "FEAT_SYRUS_5": "Lost Knowledge: Interact with a shelf (5)",
        "FEAT_SYRUS_6": "Dangerous Knowledge: Interact with a lectern while enemies are on the map (1)",
        "FEAT_SYRUS_7": "Keen Observation: In one round, attack two enemies you have not attacked before (4)",
        "FEAT_SYRUS_8": "On a Mission: Interact twice during the same round (3)",
        "FEAT_SYRUS_9": "Gate Keeper: Deal 20 damage to a fae or specter during a single attack with your wand (3)",
        "FEAT_SYRUS_10": "Dying Breath: Defeat an animus with your staff (2)",
        "FEAT_SYRUS_11": "Archivist: Interact with a shelf (8)",
        "FEAT_SYRUS_12": "Greater Purpose: Become wounded during a round in which you did not attack (1)",
        "FEAT_SYRUS_13": "Lesson Learned: Become wounded (2)",
        "FEAT_SYRUS_14": "Time to Reflect: Do not attack during a round (3)",
        "FEAT_SYRUS_15": "Intrinsic Bond: Interact with a fire (3)",
        "FEAT_SYRUS_16": "Gathering Information: Interact in three consecutive rounds (2)",
        "FEAT_SYRUS_17": "Ancient Lore: Interact with a statue (3)",
        "FEAT_SYRUS_18": "Enkindled Bond: Three enemies are defeated by damage from affliction in the same round (1)",
        "FEAT_SYRUS_19": "Rune Magic: Deal damage by attacking with a Rune weapon (60)",
        "FEAT_SYRUS_20": "Mastery: Defeat an enemy with 3 or more statuses (3)",
        "FEAT_GALADEN_1": "Deterrence: Defeat an enemy that has a tactic (1)",
        "FEAT_GALADEN_2": "Be Aggressive: Attack an undamaged enemy with your blades (6)",
        "FEAT_GALADEN_3": "Hunting Party: Any hero attacks an exposed enemy (5)",
        "FEAT_GALADEN_4": "Blood Debt: Deal damage to blood witches or berserkers with your attacks (25)",
        "FEAT_GALADEN_5": "Pathfinder: Activate a sight token (2)",
        "FEAT_GALADEN_6": "Weapon Master: Attack with both your blades and bow in one round (2)",
        "FEAT_GALADEN_7": "Lone Wolf: Single handedly defeat an enemy (2)",
        "FEAT_GALADEN_8": "Hail of Arrows: Attack an undamaged enemy with your bow (8)",
        "FEAT_GALADEN_9": "Death Omen: Any hero defeats an exposed enemy (5)",
        "FEAT_GALADEN_10": "Blood Debt II: Deal damage to blood witches or berserkers with your attacks (50)",
        "FEAT_GALADEN_11": "Trailblazer: Activate a sight token before any hero attacks or interacts during a round (2)",
        "FEAT_GALADEN_12": "Tactical Awareness: Attack different enemies with both your blades and bow in one round (1)",
        "FEAT_GALADEN_13": "Pile On: Attack an enemy that has 4 or more statuses (4)",
        "FEAT_GALADEN_14": "Stand Clear: Using your bow, attack a confused enemy (3)",
        "FEAT_GALADEN_15": "No More: Interact with a shrine (1)",
        "FEAT_GALADEN_16": "Singular Attention: Attack with your blades in three consecutive rounds (1)",
        "FEAT_GALADEN_17": "Easy Prey: Attack an enfeebled enemy (4)",
        "FEAT_GALADEN_18": "Tireless: Attack 4 times in the same round (2)",
        "FEAT_GALADEN_19": "Lay of the Land: Activate a sight token while there are enemies on the map (3)",
        "FEAT_GALADEN_20": "Lead the Strike: Attack an enemy before any hero attacks or interacts during a round (3)",
        "FEAT_VAERIX_1": "Enduring Light: Resolve an enemy activation without any hero being wounded (10)",
        "FEAT_VAERIX_2": "Every Advantage: Deal additional damage using enemy weaknesses (8)",
        "FEAT_VAERIX_3": "Unquenchable Thirst: Interact with a well (3)",
        "FEAT_VAERIX_4": "Call of Repentance: Deal damage to harbingers and centurions with your warbell (25)",
        "FEAT_VAERIX_5": "Something to Prove: Attack two different enemies with your spear during one round (2)",
        "FEAT_VAERIX_6": "Purging Fire: An enemy is defeated by damage from affliction (1)",
        "FEAT_VAERIX_7": "New Designs: Gain a recipe during your interactions (2)",
        "FEAT_VAERIX_8": "Excessive Measures: Deal additional damage past zero health using enemy weaknesses (15)",
        "FEAT_VAERIX_9": "Another Path: Do not attack during a round in which each other hero attacks (3)",
        "FEAT_VAERIX_10": "Resounding Judgement: Deal damage to harbingers and centurions with your warbell (50)",
        "FEAT_VAERIX_11": "Sudden Strikes: Attack an enemy with your spear who has not been attacked that round (9)",
        "FEAT_VAERIX_12": "Coup de Grâce: Defeat an enemy with at least five statuses (1)",
        "FEAT_VAERIX_13": "Know Thy Enemy: Deal additional damage using enemy weaknesses (12)",
        "FEAT_VAERIX_14": "Veteran of Ancient Wars: Deal at least 50 damage with a single attack (1)",
        "FEAT_VAERIX_15": "See it Through: Win a quest while no heroes are injured (1)",
        "FEAT_VAERIX_16": "Contemplation: Do not attack during a round when there are enemies on the map (2)",
        "FEAT_VAERIX_17": "Dragon's Magic: Interact with a bell (2)",
        "FEAT_VAERIX_18": "Untold Tales: Interact with terrain a hero has already interacted with (5)",
        "FEAT_VAERIX_19": "Deny the Advantage: Interact with a shrine (1)",
        "FEAT_VAERIX_20": "Deliberate Action: Attack the same enemy with two different weapons in the same round (3)",
        "FEAT_KEHLI_1": "Over the Top: Defeat an enemy who has two or more statuses (2)",
        "FEAT_KEHLI_2": "Born Leader: Be the first hero to interact or attack during a round (7)",
        "FEAT_KEHLI_3": "Unyielding: Attack an enemy with your hammer while you have an injury (3)",
        "FEAT_KEHLI_4": "Pick a Fight: Attack an undamaged enemy (3)",
        "FEAT_KEHLI_5": "Just a Sip: Interact with a cauldron (1)",
        "FEAT_KEHLI_6": "Rapid Reload: Attack one enemy two times with your crossbow in the same round (5)",
        "FEAT_KEHLI_7": "Supply Run: Any hero gains crafting materials from interacting and attacking (144)",
        "FEAT_KEHLI_8": "Clear the Way: Defeat an enemy during the first attack that round, before any other hero has interacted (2)",
        "FEAT_KEHLI_9": "Audacity: Attack an enemy with your hammer while you have a major injury (3)",
        "FEAT_KEHLI_10": "Rabble-rouser: Attack an undamaged enemy (6)",
        "FEAT_KEHLI_11": "Bottle Collection: Any hero gains a consumable during a quest (3)",
        "FEAT_KEHLI_12": "Pincushion: Single handedly defeat an enemy with your crossbow (2)",
        "FEAT_KEHLI_13": "Right Tool for the Job: Deal additional damage using enemy weaknesses (12)",
        "FEAT_KEHLI_14": "Add Injury to Insult: Attack an enemy that has 2 or more statuses (4)",
        "FEAT_KEHLI_15": "Simple Mechanics: Interact with a wagon (3)",
        "FEAT_KEHLI_16": "Chaos is a Ladder: Interact with a fire (3)",
        "FEAT_KEHLI_17": "Boundless Enthusiasm: Interact before any hero attacks or interacts during a round (4)",
        "FEAT_KEHLI_18": "Varied Interests: During the same round, attack an enemy, then interact with a piece of terrain no hero has interacted with (4)",
        "FEAT_KEHLI_19": "What's Next?: During the same round, open a door or gate after attacking (2)",
        "FEAT_KEHLI_20": "\"Hello There!\": Attack an undamaged enemy with your crossbow (4)",
        "FEAT_CHANCE_1": "Snake Eyes: Attack two different enemies with your knives during one round (3)",
        "FEAT_CHANCE_2": "Undercover: Interact while there are enemies on the map, or perform an interaction that causes enemies to spawn (5)",
        "FEAT_CHANCE_3": "Prowler: Interact with a token or piece of terrain that no hero has interacted with before (6)",
        "FEAT_CHANCE_4": "Turncoat: Attack a bandit (5)",
        "FEAT_CHANCE_5": "Thief: Open a chest (2)",
        "FEAT_CHANCE_6": "Personal Touch: Defeat an enemy with your Clawed Gauntlet (2)",
        "FEAT_CHANCE_7": "Double Trouble: Defeat two different enemies with your knives during one round (1)",
        "FEAT_CHANCE_8": "Priority Target: Interact while there are three or more enemies on the map (3)",
        "FEAT_CHANCE_9": "Prowler II: Interact with a token or piece of terrain that no hero has interacted with before (8)",
        "FEAT_CHANCE_10": "Master of Shadows: Win a quest without having an injury (1)",
        "FEAT_CHANCE_11": "Requisitionist: Open a chest (4)",
        "FEAT_CHANCE_12": "Dodge This: Defeat a bandit with your Clawed Gauntlet (1)",
        "FEAT_CHANCE_13": "High Perch: Interact with a statue (3)",
        "FEAT_CHANCE_14": "Decisive Strike: Deal at least 30 damage with one attack (1)",
        "FEAT_CHANCE_15": "Finders, Keepers: Open a chest (4)",
        "FEAT_CHANCE_16": "Escape Notice: Finish a round while another hero is wounded but you are not (3)",
        "FEAT_CHANCE_17": "On the Backfoot: Attack an enemy that has 2 or more statuses (4)",
        "FEAT_CHANCE_18": "At Home in the Dark: Remove a fire by interacting with it (2)",
        "FEAT_CHANCE_19": "Slip Past Them: Interact while there are 3 or more enemies on the map (4)",
        "FEAT_CHANCE_20": "Stinging Swarm: Attack with your knives 3 times in a single round (2)"
    };
    /* Reward given for each feat (blank = not listed). */
    const FG_FEAT_REWARDS = {
        "FEAT_BRYNN_1": "Taunt / Field Medicine Skill",
        "FEAT_BRYNN_2": "Deadman's Haft Recipe",
        "FEAT_BRYNN_3": "Sahe Pommel Recipe",
        "FEAT_BRYNN_4": "Bracing Presence / Righteous Vengeance Skill",
        "FEAT_BRYNN_5": "Remembrance Hilt Recipe",
        "FEAT_BRYNN_6": "Westridge Guard Recipe",
        "FEAT_BRYNN_7": "Coordination / Into the Fray Skill",
        "FEAT_BRYNN_8": "Inspiring Fighter / Vigilant Watch Skill",
        "FEAT_BRYNN_9": "Guardian Potion Recipe",
        "FEAT_BRYNN_10": "Horn of Courage Recipe Plus",
        "FEAT_BRYNN_11": "Ironbound Rune Recipe Plus",
        "FEAT_BRYNN_12": "Warrior Breath Recipe",
        "FEAT_CHANCE_1": "Hooked Grip Recipe",
        "FEAT_CHANCE_2": "Shadow-weave Gloves Recipe",
        "FEAT_CHANCE_3": "Sleight of Hand / Shifty Skill",
        "FEAT_CHANCE_4": "Distraction / Hidden Plans Skill",
        "FEAT_CHANCE_5": "Cobrastrike Belt Recipe",
        "FEAT_CHANCE_6": "Cruel Bracers Recipe",
        "FEAT_CHANCE_7": "Underhanded / Hand of Fortune Skill",
        "FEAT_CHANCE_8": "Out of the Shadows / Slip Through Skill",
        "FEAT_CHANCE_9": "Smoke Bomb Recipe",
        "FEAT_CHANCE_10": "Shadow Bracers Recipe Plus",
        "FEAT_CHANCE_11": "Rogue Sweat Recipe",
        "FEAT_CHANCE_12": "Rune of Blades Recipe (upgraded)",
        "FEAT_GALADEN_1": "Nightlace String Recipe",
        "FEAT_GALADEN_2": "Hooked Offhand Recipe",
        "FEAT_GALADEN_3": "Twilight Arrow Recipe",
        "FEAT_GALADEN_4": "Bloodscript Pommel Recipe",
        "FEAT_GALADEN_5": "Blackroot Toxin / Backflip Skill",
        "FEAT_GALADEN_6": "Bloodwood Sap / Seasoned Hunter Skill",
        "FEAT_GALADEN_7": "Warrior Breath Recipe Plus",
        "FEAT_GALADEN_8": "War Rune Recipe Plus",
        "FEAT_GALADEN_9": "Quickdraw / Outflank Skill",
        "FEAT_GALADEN_10": "Bloodthirsty Bracers Recipe Plus",
        "FEAT_GALADEN_11": "Flourish / Footwork Skill",
        "FEAT_GALADEN_12": "Crimson Potion Recipe",
        "FEAT_KEHLI_1": "Try This / Try That Skill",
        "FEAT_KEHLI_2": "Kehlik Haft Recipe",
        "FEAT_KEHLI_3": "Devastator's Grip Recipe",
        "FEAT_KEHLI_4": "Gnomewood Stock Recipe",
        "FEAT_KEHLI_5": "Let's Do That Again / Can't Keep Me Down Skill",
        "FEAT_KEHLI_6": "Spiral Bolts Recipe",
        "FEAT_KEHLI_7": "Rogue Sweat Recipe Plus",
        "FEAT_KEHLI_8": "Unstable Elements / Risky Design Skill",
        "FEAT_KEHLI_9": "Guardian Potion Recipe",
        "FEAT_KEHLI_10": "Mana Weave Recipe Plus",
        "FEAT_KEHLI_11": "Brew Basket Recipe Plus",
        "FEAT_KEHLI_12": "Trueforged / Pouch of Stardust Skill",
        "FEAT_SYRUS_1": "Phoenix Cry / Flames and Fury Skill",
        "FEAT_SYRUS_2": "Stormwind Lacing Recipe",
        "FEAT_SYRUS_3": "Eye Ornament Recipe",
        "FEAT_SYRUS_4": "Nature Wrap Recipe",
        "FEAT_SYRUS_5": "Pursuit of Knowledge / Verge of Breakthrough Skill",
        "FEAT_SYRUS_6": "Scarlet Wrap Recipe",
        "FEAT_SYRUS_7": "Lightning Strike Recipe (upgraded)",
        "FEAT_SYRUS_8": "Smoke Bomb Recipe Plus",
        "FEAT_SYRUS_9": "Mage Dust Recipe",
        "FEAT_SYRUS_10": "Dead Man's Compass Recipe Plus",
        "FEAT_SYRUS_11": "Invoke Lightning / Entreat Darkness Skill",
        "FEAT_SYRUS_12": "Helpful Companion / Sworn Companion Skill",
        "FEAT_VAERIX_1": "Passing Illness / Poultice Skill",
        "FEAT_VAERIX_2": "Inscribed Haft Recipe",
        "FEAT_VAERIX_3": "Engraved Haft Recipe",
        "FEAT_VAERIX_4": "Greater Purpose / Call to Greatness Skill",
        "FEAT_VAERIX_5": "Jeweled Grip Recipe",
        "FEAT_VAERIX_6": "Radiant Tail Recipe",
        "FEAT_VAERIX_7": "Wanderer's Stone Recipe Plus",
        "FEAT_VAERIX_8": "Crimson Potion Recipe Plus",
        "FEAT_VAERIX_9": "Reassurance / Resilience Skill",
        "FEAT_VAERIX_10": "Zealous Fire / Fire Breath Skill",
        "FEAT_VAERIX_11": "Stormbound Pendant Recipe Plus",
        "FEAT_VAERIX_12": "Mage Dust Recipe Plus"
    };
    /* Id del objeto que da cada proeza (si da uno). Las que solo dan una habilidad no tienen id. */
    const FG_FEAT_REWARD_IDS = {
        "FEAT_BRYNN_1": "SKILL_BRYNN_2",
        "FEAT_BRYNN_2": "RECIPE_WEAPON_PART_B_WARHAMMER_2",
        "FEAT_BRYNN_3": "RECIPE_WEAPON_PART_C_WARHAMMER_3",
        "FEAT_BRYNN_4": "SKILL_BRYNN_3",
        "FEAT_BRYNN_5": "RECIPE_WEAPON_PART_C_SWORD_3",
        "FEAT_BRYNN_6": "RECIPE_WEAPON_PART_B_SWORD_2",
        "FEAT_BRYNN_7": "SKILL_BRYNN_7",
        "FEAT_BRYNN_8": "SKILL_BRYNN_6",
        "FEAT_BRYNN_9": "RECIPE_CSM_GUARDIAN_POTION",
        "FEAT_BRYNN_10": "RECIPE_TRINKET4_ID_PLUS",
        "FEAT_BRYNN_11": "RECIPE_TRINKET5_ID_PLUS",
        "FEAT_BRYNN_12": "RECIPE_CSM_WARRIOR_BREATH",
        "FEAT_BRYNN_13": "RECIPE_WEAPON_PART_C_SWORD_4",
        "FEAT_BRYNN_14": "RECIPE_WEAPON_PART_C_WARHAMMER_5",
        "FEAT_BRYNN_15": "RECIPE_WEAPON_PART_B_SWORD_4",
        "FEAT_BRYNN_16": "RECIPE_CSM_STALWART",
        "FEAT_BRYNN_17": "RECIPE_TRINKET_20_ID_PLUS",
        "FEAT_BRYNN_18": "SKILL_BRYNN_11",
        "FEAT_BRYNN_19": "RECIPE_ARMOR_20_PLUS",
        "FEAT_BRYNN_20": "RECIPE_WEAPON_PART_A_SWORD_ANCESTRAL_UPGRADED",
        "FEAT_CHANCE_1": "RECIPE_WEAPON_PART_B_KNIVES_3",
        "FEAT_CHANCE_2": "RECIPE_WEAPON_PART_B_GAUNTLET_1",
        "FEAT_CHANCE_3": "SKILL_CHANCE_3",
        "FEAT_CHANCE_4": "SKILL_CHANCE_4",
        "FEAT_CHANCE_5": "RECIPE_WEAPON_PART_C_KNIVES_2",
        "FEAT_CHANCE_6": "RECIPE_WEAPON_PART_C_GAUNTLET_3",
        "FEAT_CHANCE_7": "SKILL_CHANCE_5",
        "FEAT_CHANCE_8": "SKILL_CHANCE_6",
        "FEAT_CHANCE_9": "RECIPE_CSM_SMOKE_BOMB",
        "FEAT_CHANCE_10": "RECIPE_TRINKET8_ID_PLUS",
        "FEAT_CHANCE_11": "RECIPE_CSM_ROGUE_SWEAT",
        "FEAT_CHANCE_12": "RECIPE_WEAPON_PART_A_RUNE_OF_BLADES_UPGRADED",
        "FEAT_CHANCE_13": "RECIPE_WEAPON_PART_B_GAUNTLET_4",
        "FEAT_CHANCE_14": "RECIPE_WEAPON_PART_C_KNIVES_5",
        "FEAT_CHANCE_15": "RECIPE_WEAPON_PART_C_GAUNTLET_5",
        "FEAT_CHANCE_16": "RECIPE_CSM_WHIRLWIND",
        "FEAT_CHANCE_17": "RECIPE_TRINKET16_ID_PLUS",
        "FEAT_CHANCE_18": "SKILL_CHANCE_11",
        "FEAT_CHANCE_19": "RECIPE_ARMOR_22_PLUS",
        "FEAT_CHANCE_20": "RECIPE_WEAPON_PART_A_KNIVES_5_UPGRADED",
        "FEAT_GALADEN_1": "RECIPE_WEAPON_PART_B_BOW_1",
        "FEAT_GALADEN_2": "RECIPE_WEAPON_PART_B_DUAL_BLADES_2",
        "FEAT_GALADEN_3": "RECIPE_WEAPON_PART_C_BOW_3",
        "FEAT_GALADEN_4": "RECIPE_WEAPON_PART_C_DUAL_BLADES_2",
        "FEAT_GALADEN_5": "SKILL_GALADEN_3",
        "FEAT_GALADEN_6": "SKILL_GALADEN_1",
        "FEAT_GALADEN_7": "RECIPE_CSM_WARRIOR_BREATH",
        "FEAT_GALADEN_8": "RECIPE_TRINKET12_ID_PLUS",
        "FEAT_GALADEN_9": "SKILL_GALADEN_5",
        "FEAT_GALADEN_10": "RECIPE_TRINKET1_ID_PLUS",
        "FEAT_GALADEN_11": "SKILL_GALADEN_6",
        "FEAT_GALADEN_12": "RECIPE_CSM_CRIMSON_POTION",
        "FEAT_GALADEN_13": "RECIPE_WEAPON_PART_B_BOW_5",
        "FEAT_GALADEN_14": "RECIPE_WEAPON_PART_B_DUAL_BLADES_5",
        "FEAT_GALADEN_15": "RECIPE_WEAPON_PART_C_DUAL_BLADES_5",
        "FEAT_GALADEN_16": "RECIPE_CSM_WHIRLWIND",
        "FEAT_GALADEN_17": "RECIPE_TRINKET17_ID_PLUS",
        "FEAT_GALADEN_18": "SKILL_GALADEN_11",
        "FEAT_GALADEN_19": "RECIPE_ARMOR_27_PLUS",
        "FEAT_GALADEN_20": "RECIPE_WEAPON_PART_A_BOW_4_UPGRADED",
        "FEAT_KEHLI_1": "SKILL_KEHLI_1",
        "FEAT_KEHLI_2": "RECIPE_WEAPON_PART_B_HAMMER_3",
        "FEAT_KEHLI_3": "RECIPE_WEAPON_PART_C_HAMMER_3",
        "FEAT_KEHLI_4": "RECIPE_WEAPON_PART_B_CROSSBOW_3",
        "FEAT_KEHLI_5": "SKILL_KEHLI_4",
        "FEAT_KEHLI_6": "RECIPE_WEAPON_PART_C_CROSSBOW_2",
        "FEAT_KEHLI_7": "RECIPE_CSM_ROGUE_SWEAT",
        "FEAT_KEHLI_8": "SKILL_KEHLI_7",
        "FEAT_KEHLI_9": "RECIPE_CSM_GUARDIAN_POTION",
        "FEAT_KEHLI_10": "RECIPE_TRINKET7_ID_PLUS",
        "FEAT_KEHLI_11": "RECIPE_TRINKET2_ID_PLUS",
        "FEAT_KEHLI_12": "SKILL_KEHLI_5",
        "FEAT_KEHLI_13": "RECIPE_WEAPON_PART_B_HAMMER_5",
        "FEAT_KEHLI_14": "RECIPE_WEAPON_PART_C_CROSSBOW_4",
        "FEAT_KEHLI_15": "RECIPE_WEAPON_PART_C_HAMMER_4",
        "FEAT_KEHLI_16": "RECIPE_CSM_EFFICACIOUS",
        "FEAT_KEHLI_17": "RECIPE_TRINKET18_ID_PLUS",
        "FEAT_KEHLI_18": "SKILL_KEHLI_11",
        "FEAT_KEHLI_19": "RECIPE_ARMOR_26_PLUS",
        "FEAT_KEHLI_20": "RECIPE_WEAPON_PART_A_CROSSBOW_5_UPGRADED",
        "FEAT_SYRUS_1": "SKILL_SYRUS_4",
        "FEAT_SYRUS_2": "RECIPE_WEAPON_PART_C_STAFF_2",
        "FEAT_SYRUS_3": "RECIPE_WEAPON_PART_C_WAND_3",
        "FEAT_SYRUS_4": "RECIPE_WEAPON_PART_B_WAND_2",
        "FEAT_SYRUS_5": "SKILL_SYRUS_3",
        "FEAT_SYRUS_6": "RECIPE_WEAPON_PART_B_STAFF_2",
        "FEAT_SYRUS_7": "RECIPE_WEAPON_PART_A_LIGHTNING_STRIKE_UPGRADED",
        "FEAT_SYRUS_8": "RECIPE_CSM_SMOKE_BOMB",
        "FEAT_SYRUS_9": "RECIPE_CSM_MAGE_DUST",
        "FEAT_SYRUS_10": "RECIPE_TRINKET3_ID_PLUS",
        "FEAT_SYRUS_11": "SKILL_SYRUS_7",
        "FEAT_SYRUS_12": "SKILL_SYRUS_6",
        "FEAT_SYRUS_13": "RECIPE_WEAPON_PART_B_STAFF_5",
        "FEAT_SYRUS_14": "RECIPE_WEAPON_PART_B_WAND_4",
        "FEAT_SYRUS_15": "RECIPE_WEAPON_PART_C_STAFF_4",
        "FEAT_SYRUS_16": "RECIPE_CSM_EFFICACIOUS",
        "FEAT_SYRUS_17": "RECIPE_TRINKET15_ID_PLUS",
        "FEAT_SYRUS_18": "SKILL_SYRUS_11",
        "FEAT_SYRUS_19": "RECIPE_ARMOR_23_PLUS",
        "FEAT_SYRUS_20": "RECIPE_WEAPON_PART_A_WAND_4_UPGRADED",
        "FEAT_VAERIX_1": "SKILL_VAERIX_2",
        "FEAT_VAERIX_2": "RECIPE_WEAPON_PART_C_WARBELL_2",
        "FEAT_VAERIX_3": "RECIPE_WEAPON_PART_B_SPEAR_2",
        "FEAT_VAERIX_4": "SKILL_VAERIX_3",
        "FEAT_VAERIX_5": "RECIPE_WEAPON_PART_B_WARBELL_2",
        "FEAT_VAERIX_6": "RECIPE_WEAPON_PART_C_SPEAR_1",
        "FEAT_VAERIX_7": "RECIPE_TRINKET11_ID_PLUS",
        "FEAT_VAERIX_8": "RECIPE_CSM_CRIMSON_POTION",
        "FEAT_VAERIX_9": "SKILL_VAERIX_5",
        "FEAT_VAERIX_10": "SKILL_VAERIX_7",
        "FEAT_VAERIX_11": "RECIPE_TRINKET9_ID_PLUS",
        "FEAT_VAERIX_12": "RECIPE_CSM_MAGE_DUST",
        "FEAT_VAERIX_13": "RECIPE_WEAPON_PART_B_SPEAR_4",
        "FEAT_VAERIX_14": "RECIPE_WEAPON_PART_C_WARBELL_4",
        "FEAT_VAERIX_15": "RECIPE_WEAPON_PART_B_WARBELL_4",
        "FEAT_VAERIX_16": "RECIPE_CSM_STALWART",
        "FEAT_VAERIX_17": "RECIPE_TRINKET19_ID_PLUS",
        "FEAT_VAERIX_18": "SKILL_VAERIX_11",
        "FEAT_VAERIX_19": "RECIPE_ARMOR_25_PLUS",
        "FEAT_VAERIX_20": "RECIPE_ARMOR_25_PLUS"
    };
    /* Reward que se guarda en la proeza: el id del objeto si lo hay, si no el texto de la habilidad. */
    function fgFeatRewardValue(src) { return FG_FEAT_REWARD_IDS[src] || FG_FEAT_REWARDS[src] || ''; }
    function fgRewardIsItem(r) { return /^(RECIPE_|SKILL_)/i.test(String(r || '')); }
    /* Texto bonito para la página, sacado de la proeza o del nombre del objeto en los datos. */
    /* Name of a reward for display: skill name, then the game data name, then the feat table, then a readable ID. */
    function fgDataRecordOf(id) {
        const d = (typeof DATA !== 'undefined' && DATA) || {};
        const lists = ['recipes', 'gear', 'weapons', 'weaponParts', 'consumables', 'loot', 'trinkets'];
        for (let k = 0; k < lists.length; k++) {
            const hit = ((d[lists[k]]) || []).find(function (x) { return x && x.id === id; });
            if (hit) return hit;
        }
        return null;
    }
    function fgRewardText(r) {
        if (!r) return '';
        if (/^SKILL_/i.test(r)) return FG_SKILL_NAMES[r] || r;
        if (!fgRewardIsItem(r)) return r;
        const rec = fgDataRecordOf(r);
        if (rec) {
            let name = prettyName((typeof L === 'function') ? L(rec, 'name') : (rec.name || rec.name_en));
            if (/_PLUS$/i.test(r)) name = name.replace(/\s*\(upgraded\)\s*$/i, '') + ' Plus';
            return name;
        }
        const feat = Object.keys(FG_FEAT_REWARD_IDS).find(function (k) { return FG_FEAT_REWARD_IDS[k] === r; });
        if (feat && FG_FEAT_REWARDS[feat]) return FG_FEAT_REWARDS[feat];
        return r.replace(/^RECIPE_/, '').replace(/_/g, ' ').toLowerCase().replace(/\b\w/g, function (c) { return c.toUpperCase(); });
    }
    /* Extra items the Default Starting Inventory always reserves (not tied to a feat). */
    const FG_DEFAULT_RESERVED_EXTRA = [];
    /* Story skills (base-game dialogue or scenario events, from the cheatsheet). They are unavailable in a custom campaign unless accounted for. */
    const FG_STORY_SKILL_SOURCES = {"SKILL_BRYNN_4": {"text": "the scenario or city events: TANGERINE City Event 0 I Found It, E_C1_1 Kehli Recipes, E_C2_0 (Transition).", "validator": false}, "SKILL_BRYNN_5": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_BRYNN_8": {"text": "the scenario or city events: A2S01 The Citadel.", "validator": false}, "SKILL_BRYNN_9": {"text": "the scenario or city events: A2S03 Lords and Loyalists, A2S05 Dragonsbane.", "validator": false}, "SKILL_BRYNN_10": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S03 Lords and Loyalists, A2S07 Death and Betrayal.", "validator": false}, "SKILL_SYRUS_2": {"text": "the scenario or city events: E_C2_0 (Transition).", "validator": false}, "SKILL_SYRUS_5": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_SYRUS_8": {"text": "the scenario or city events: A2S01 The Citadel.", "validator": false}, "SKILL_SYRUS_9": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S03 Lords and Loyalists, A2S07 Death and Betrayal.", "validator": false}, "SKILL_SYRUS_10": {"text": "the scenario or city events: A2S03 Lords and Loyalists, A2S05 Dragonsbane.", "validator": false}, "SKILL_GALADEN_4": {"text": "the scenario or city events: E_C2_0 (Transition).", "validator": false}, "SKILL_GALADEN_7": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_GALADEN_8": {"text": "the scenario or city events: A2S01 The Citadel.", "validator": false}, "SKILL_GALADEN_9": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S03 Lords and Loyalists, A2S07 Death and Betrayal.", "validator": false}, "SKILL_GALADEN_10": {"text": "the scenario or city events: A2S03 Lords and Loyalists, A2S05 Dragonsbane.", "validator": false}, "SKILL_VAERIX_4": {"text": "the scenario or city events: E_C2_0 (Transition).", "validator": false}, "SKILL_VAERIX_6": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_VAERIX_8": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S01 The Citadel, A2S03 Lords and Loyalists, A2S05 Dragonsbane, A2S07 Death and Betrayal.", "validator": false}, "SKILL_VAERIX_9": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S01 The Citadel, A2S03 Lords and Loyalists, A2S05 Dragonsbane, A2S07 Death and Betrayal.", "validator": false}, "SKILL_VAERIX_10": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S01 The Citadel, A2S03 Lords and Loyalists, A2S05 Dragonsbane, A2S07 Death and Betrayal.", "validator": false}, "SKILL_KEHLI_2": {"text": "the scenario or city events: TANGERINE City Event 0 I Found It, E_C2_0 (Transition).", "validator": false}, "SKILL_KEHLI_6": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_KEHLI_8": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S05 Dragonsbane, A2S07 Death and Betrayal.", "validator": false}, "SKILL_KEHLI_9": {"text": "the scenario or city events: A2S01 The Citadel, A2S03 Lords and Loyalists.", "validator": false}, "SKILL_KEHLI_10": {"text": "the scenario or city events: A2S01 The Citadel, A2S03 Lords and Loyalists.", "validator": false}, "SKILL_CHANCE_2": {"text": "the scenario or city events: TANGERINE City Event 0 I Found It, E_C2_0 (Transition).", "validator": false}, "SKILL_CHANCE_7": {"text": "the scenario or city events: E_C3_0.", "validator": true}, "SKILL_CHANCE_8": {"text": "the scenario or city events: A2S01 The Citadel.", "validator": false}, "SKILL_CHANCE_9": {"text": "the scenario or city events: A2S03 Lords and Loyalists, A2S05 Dragonsbane.", "validator": false}, "SKILL_CHANCE_10": {"text": "the scenario or city events: A2SS07 Death and Betrayal Arrival, A2S03 Lords and Loyalists, A2S07 Death and Betrayal.", "validator": false}};
    /* City-event groups for story skills: 2 Act I nodes, 3 Act II nodes. */
    const FG_CITY_TEXT = 'Word of your deeds reaches the city. The party gains new skill cards and 1 XP.';
    const FG_CITY_GROUPS = [
        { key: 'a1-scripts', act: 1, label: 'Act I scenario scripts', skills: ['SKILL_BRYNN_4', 'SKILL_SYRUS_2', 'SKILL_GALADEN_4', 'SKILL_VAERIX_4', 'SKILL_KEHLI_2', 'SKILL_CHANCE_2'] },
        { key: 'a1-validator', act: 1, label: 'Act I city events and save validation', skills: ['SKILL_BRYNN_5', 'SKILL_SYRUS_5', 'SKILL_GALADEN_7', 'SKILL_VAERIX_6', 'SKILL_KEHLI_6', 'SKILL_CHANCE_7'] },
        { key: 'a2-8', act: 2, label: 'Act II set 8', skills: ['SKILL_BRYNN_8', 'SKILL_SYRUS_8', 'SKILL_GALADEN_8', 'SKILL_VAERIX_8', 'SKILL_KEHLI_8', 'SKILL_CHANCE_8'] },
        { key: 'a2-9', act: 2, label: 'Act II set 9', skills: ['SKILL_BRYNN_9', 'SKILL_SYRUS_9', 'SKILL_GALADEN_9', 'SKILL_VAERIX_9', 'SKILL_KEHLI_9', 'SKILL_CHANCE_9'] },
        { key: 'a2-10', act: 2, label: 'Act II set 10', skills: ['SKILL_BRYNN_10', 'SKILL_SYRUS_10', 'SKILL_GALADEN_10', 'SKILL_VAERIX_10', 'SKILL_KEHLI_10', 'SKILL_CHANCE_10'] }
    ];
    function fgCityGroupNode(g) {
        return (camp.nodes || []).find(function (n) { return n && n.cityGroup === g.key; }) || null;
    }
    /* A group counts as added once its node carries the skills and XP in its Rewards box. */
    function fgCityGroupAdded(g) {
        const n = fgCityGroupNode(g);
        return !!(n && n.rewards && Array.isArray(n.rewards.skills) && n.rewards.skills.length);
    }
    function fgCityGroupOfSkill(skillId) {
        return FG_CITY_GROUPS.find(function (g) { return g.skills.indexOf(skillId) >= 0; }) || null;
    }
    /* Adds the city-event nodes for one act: a dialogue with giveXp 1 and unlockSkill per skill, linked to an unlinked city node. */
    /* Adds the city-event nodes for one act. Skills and XP go in the node's Rewards box (as with any node);
       the dialogue only holds the text. Nodes made by an earlier version get moved over to the Rewards box. */
    function fgAddCityEvents(act) {
        const groups = FG_CITY_GROUPS.filter(function (g) { return g.act === act && !fgCityGroupAdded(g); });
        if (!groups.length) return;
        fgChange(function () {
            camp.dialogues = camp.dialogues || [];
            camp.nodes = camp.nodes || [];
            groups.forEach(function (g) {
                const dlgId = 'city-dlg-' + g.key;
                let node = fgCityGroupNode(g);
                if (!node) {
                    node = {
                        id: 'city-' + g.key, name: g.label, description: '', coords: [0, 0], marker: 'city', kind: 'dialogue',
                        map: '', onArrive: dlgId, onTravel: '', onComplete: '',
                        spawn: { auto: true, afterNodes: [], afterQuests: [], questsThisAct: 0 },
                        rewards: { items: [], materials: 0 }, cityGroup: g.key
                    };
                    camp.nodes.push(node);
                }
                node.rewards = node.rewards || { items: [], materials: 0 };
                node.rewards.xp = 1;
                node.rewards.skills = g.skills.slice();
                node.onArrive = node.onArrive || dlgId;
                const d = camp.dialogues.find(function (x) { return x.id === node.onArrive; });
                if (d) { d.actions = []; d.text = d.text || FG_CITY_TEXT; }
                else camp.dialogues.push({ id: node.onArrive, type: 'normal', speaker: '', title: '', text: FG_CITY_TEXT, background: 7, options: [], actions: [] });
            });
        });
        renderHeroCategory();
    }
    /* The box above the skills list: story groups not yet added, with Act 1 and Act 2 buttons. */
    function fgCityBoxHtml() {
        const act2Allowed = forgeAllowedAct2();
        const left = FG_CITY_GROUPS.filter(function (g) { return !fgCityGroupAdded(g); });
        const a1Left = left.some(function (g) { return g.act === 1; });
        const a2Left = left.some(function (g) { return g.act === 2; });
        const rows = left.map(function (g) {
            return '<div style="font-size:12px;margin:3px 0;"><b>' + esc(g.label) + '</b>: ' +
                g.skills.map(function (s) { return esc(FG_SKILL_NAMES[s] || s); }).join(', ') + '</div>';
        }).join('');
        const btn = function (id, label, on, tip) {
            return '<button id="' + id + '" ' + (on ? '' : 'disabled') + ' title="' + esc(tip) + '" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;font-weight:600;font-size:12px;cursor:' + (on ? 'pointer' : 'not-allowed') + ';opacity:' + (on ? '1' : '.45') + ';">' + label + '</button>';
        };
        const actions = (a1Left || a2Left)
            ? '<div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:6px;">' +
                btn('fgCityAct1', 'Add Act 1 city events', a1Left, 'Adds the Act I city-event nodes') +
                btn('fgCityAct2', 'Add Act 2 city events', a2Left && act2Allowed, act2Allowed ? 'Adds the Act II city-event nodes' : 'Set the campaign to Act II to add these') +
              '</div>'
            : '<div style="font-size:12px;margin-top:6px;">All city events added.</div>';
        if (!left.length) return '';
        return '<div style="padding:8px;margin-bottom:8px;border:1px solid var(--torch);border-radius:6px;">' +
            '<div style="font-weight:600;margin-bottom:4px;color:var(--torch);">Story skills not unlockable yet</div>' +
            rows + actions + '</div>';
    }

    /* Skill cards each hero starts with (Kehli and Chance start with one more than the others, per the rules). */
    const FG_STARTING_SKILLS = ['SKILL_BRYNN_1', 'SKILL_SYRUS_1', 'SKILL_GALADEN_2', 'SKILL_VAERIX_1', 'SKILL_KEHLI_3', 'SKILL_CHANCE_1'];
    /* Why a reserved item is there: which feats grant it, whether it is also a starting item, or the default list. */
    function fgReservedSources(id) {
        const feats = Object.keys(FG_FEAT_REWARD_IDS).filter(function (k) { return FG_FEAT_REWARD_IDS[k] === id; });
        const inStart = !!(camp && camp.start && Array.isArray(camp.start.items) && camp.start.items.some(function (i) { return i.id === id; }));
        const isDefault = FG_DEFAULT_RESERVED_EXTRA.indexOf(id) >= 0;
        return { feats: feats, inStart: inStart, isDefault: isDefault };
    }
    function fgFeatHeroName(feat) {
        const tok = ((String(feat).match(/^FEAT_([A-Z]+)_/) || [])[1]) || '';
        return tok ? tok.charAt(0) + tok.slice(1).toLowerCase() : '';
    }
    /* Small badges shown on the reserved cell. */
    function fgReservedBadgeHtml(id) {
        const s = fgReservedSources(id);
        const pill = function (text, color, tip) {
            return '<span title="' + esc(tip) + '" style="display:inline-block;border:1px solid ' + color + ';color:' + color + ';border-radius:4px;padding:0 6px;font-size:11px;margin-left:6px;vertical-align:middle;">' + esc(text) + '</span>';
        };
        let out = '';
        if (s.feats.length)
            out += pill('Feat reward', 'var(--torch)', 'Granted by ' + s.feats.length + ' feat' + (s.feats.length > 1 ? 's' : '') + ' (see below)');
        if (s.inStart)
            out += pill('Starting item', 'var(--verd)', 'Also in the Starting Inventory');
        if (s.isDefault)
            out += pill('Default reserved', 'var(--gold)', 'Reserved by the Default Starting Inventory button (not from a feat)');
        if (!s.feats.length && !s.inStart && !s.isDefault)
            out += pill('Manual', 'var(--dim)', 'Added to Reserved by hand');
        return out;
    }
    /* Line under the name: the feat(s) that give the item, with the feat's description. */
    function fgReservedDetailHtml(id) {
        const s = fgReservedSources(id);
        if (!s.feats.length) return '';
        return s.feats.map(function (f) {
            const hero = fgFeatHeroName(f);
            return '<div style="color:var(--torch);font-size:11px;margin-top:2px;">Reward: ' + esc(hero) + ' - ' + esc(f) + '</div>';
        }).join('');
    }
    function fgFeatId(h, n) { return 'FEAT_' + String(HERO_LABELS[h] || h).toUpperCase() + '_' + n; }
    function renderHeroCategory() {
        const main = overlay.querySelector('#forgeMain');
        const st = fgStart();
        if (!main || !st) return;
        if (HERO_NAMES.indexOf(selectedHero) < 0) selectedHero = 'HERO_BRYNN';
        const h = selectedHero;
        const allowed2 = forgeAllowedAct2();   // Act 2 items only show when the selected act includes Act 2
        const allSkills = (typeof DATA !== 'undefined' && DATA && DATA.skills) || [];
        const skillsAll = allSkills.filter(function (s) { return s.hero === h; })
            .sort(function (a, b) { return (a.n || 0) - (b.n || 0); });
        const skillsAct1 = skillsAll.filter(function (s) { return (s.act || 1) < 2; });
        const skillsAct2 = skillsAll.filter(function (s) { return (s.act || 1) >= 2; });
        const skills = Array.isArray(st.skills) ? st.skills : [];
        const feats = Array.isArray(st.feats) ? st.feats : [];
        const btn = function (id, label, primary) {
            return '<button id="' + id + '" type="button" style="' + (primary
                ? 'background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;cursor:pointer;font-weight:600;font-size:12px;'
                : 'background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 10px;cursor:pointer;font-size:12px;') +
                '">' + label + '</button>';
        };
        const wrapBtns = function (inner) {
            return '<div style="display:flex;gap:6px;justify-content:center;align-items:center;flex-wrap:wrap;margin-bottom:8px;">' + inner + '</div>';
        };
        const goldBtn = function (id, label) {
            return '<button id="' + id + '" type="button" style="background:var(--gold);color:var(--ink);border:0;border-radius:4px;padding:6px 10px;cursor:pointer;font-weight:600;font-size:12px;">' + label + '</button>';
        };
        const skillBtns = wrapBtns(
            btn('fgSkAll', 'Add All', true) + btn('fgSkAllHeroes', 'Add All (All Heroes)', true)) +
            wrapBtns(btn('fgSkClear', 'Clear All') + btn('fgSkClearHeroes', 'Clear All (All Heroes)'));
        const featBtns = wrapBtns(
            btn('fgFtAll', 'Add All', true) + btn('fgFtAllHeroes', 'Add All (All Heroes)', true)) +
            wrapBtns(btn('fgFtClear', 'Clear All') + btn('fgFtClearHeroes', 'Clear All (All Heroes)')) +
            wrapBtns(goldBtn('fgFtCopyAll', 'Copy All') + goldBtn('fgFtCopyAllHeroes', 'Copy All (All Heroes)'));
        const heroTileImg = function (x) {
    var base = '../img/heros/' + (HERO_LABELS[x] || x);
        return '<img src="' + base + '.jpeg" data-alt="' + base + '.png" '
          + 'onerror="if(this.dataset.alt){var a=this.dataset.alt;this.dataset.alt=\'\';this.src=a;}else{this.style.display=\'none\';}" '
          + 'style="width:100%;height:auto;aspect-ratio:1/1;object-fit:cover;border-radius:4px;display:block;margin:0 0 4px;">';
        };
        const left = HERO_NAMES.map(function (x) {
            const on = x === h;
            return '<button data-hero="' + x + '" style="padding:10px 6px;margin-bottom:8px;width:100%;background:' + (on ? 'var(--torch)' : 'var(--panel2)') +
                ';color:' + (on ? 'var(--ink)' : 'var(--text)') + ';border:1px solid var(--edge);border-radius:6px;cursor:pointer;font-weight:' + (on ? '700' : '400') + ';">' +
                heroTileImg(x) + '<span>' + esc(HERO_LABELS[x] || x) + '</span></button>';
        }).join('');
        const actHead = function (t) { return '<h3 style="margin:14px 0 6px 0;font-size:14px;color:var(--torch);">' + t + '</h3>'; };
        const none = '<p style="color:var(--dim);">None</p>';
        /* Which feats unlock a skill: default feats whose reward is that skill, plus custom feats. */
        const fgSkillUnlockHtml = function (skillId) {
            const start = FG_STARTING_SKILLS.indexOf(skillId) >= 0
                ? '<br><small style="color:var(--gold);font-size:11px;font-weight:600;">Starting skill</small>' : '';
            const src = [];
            const featName = function (f) { return String(f || '').split(':')[0].trim() || f; };
            Object.keys(FG_FEAT_REWARD_IDS).forEach(function (k) {
                if (FG_FEAT_REWARD_IDS[k] === skillId) src.push(featName(FG_FEAT_NAMES[k]) + ' (Feat)');
            });
            campCustomFeats().forEach(function (f) {
                if (f.reward === skillId) src.push((f.name || f.id) + ' (Custom feat)');
            });
            /* Every city-event node in the campaign whose Rewards box gives this skill (a skill can come from more than one node). */
            const cityNodes = (camp.nodes || []).filter(function (n) {
                return n && (n.marker === 'city' || n.cityGroup) && n.rewards && Array.isArray(n.rewards.skills) && n.rewards.skills.indexOf(skillId) >= 0;
            }).map(function (n) { return n.name || n.id; });
            if (cityNodes.length) return start + '<br><small style="color:var(--gold);font-size:11px;font-weight:600;">City Event' + (cityNodes.length > 1 ? 's' : '') + ': ' + esc(cityNodes.join(', ')) + '</small>';
            const story = FG_STORY_SKILL_SOURCES[skillId];
            if (story) {
                if (src.length) return start + '<br><small style="color:var(--torch);font-size:11px;">Story skill, accounted for by: ' + esc(src.join(', ')) + '</small>';
                return start + '<br><small style="color:var(--torch);font-size:11px;font-weight:600;">Story skill, granted in the base game by ' + esc(story.text) +
                    (story.validator ? ' Also forced after Act 1 Quest 10.' : '') +
                    ' Unavailable in this custom campaign unless a custom feat, map or narrative event grants it.</small>';
            }
            if (src.length) return start + '<br><small style="color:var(--torch);font-size:11px;">Skill unlocked by: ' + esc(src.join(', ')) + '</small>';
            return start;
        };
        const skillRow = function (s) {
            return '<label style="display:flex;gap:8px;align-items:center;justify-content:flex-start;padding:6px 8px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;"><input type="checkbox" style="margin:0;flex:none;width:auto;" data-fgskill="' + esc(s.id) + '"' + (skills.indexOf(s.id) >= 0 ? ' checked' : '') + '><span>' + esc(FG_SKILL_NAMES[s.id] || s.id) + '<br><small style="opacity:.7;">' + esc(s.id) + ' · ' + (s.xp || 0) + ' XP (display only)</small>' + fgSkillUnlockHtml(s.id) + '</span></label>';
        };
        const featRow = function (n) {
            const id = fgFeatId(h, n);
            return '<div style="display:flex;align-items:center;gap:6px;padding:4px 8px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;"><label style="flex:1;display:flex;gap:8px;align-items:center;justify-content:flex-start;padding:4px 0;"><input type="checkbox" style="margin:0;flex:none;width:auto;" data-fgfeat="' + id + '"' + (feats.indexOf(id) >= 0 ? ' checked' : '') + '><span>' + esc(FG_FEAT_NAMES[id] || id) + fgDupBadgeFor(fgFeatRewardValue(id), id) + fgUnlockLineFor(id) + fgVerifyNoteFor(id) + '<br><small style="opacity:.7;">' + id + '</small>' + (fgFeatRewardValue(id) ? '<br><span style="color:var(--torch);font-size:11px;">Reward: ' + esc(fgRewardText(fgFeatRewardValue(id))) + '</span>' + (fgRewardIsItem(fgFeatRewardValue(id)) ? '<br><small style="opacity:.7;">' + esc(fgFeatRewardValue(id)) + '</small>' : '') : '') + '</span></label><button type="button" data-fgcopy="' + n + '" style="padding:2px 8px;font-size:12px;">Copy</button></div>';
        };
        const customRows = campCustomFeats().map(function (f, i) { return { f: f, i: i }; }).filter(function (x) { return x.f.hero === h && (allowed2 || (x.f.act || 1) < 2); }).map(function (x) {
            const f = x.f;
            return '<div style="display:flex;align-items:center;gap:6px;padding:4px 8px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;"><label style="flex:1;display:flex;gap:8px;align-items:center;justify-content:flex-start;padding:4px 0;"><input type="checkbox" style="margin:0;flex:none;width:auto;" data-fgfeat="' + esc(f.id) + '"' + (feats.indexOf(f.id) >= 0 ? ' checked' : '') + '><span>' + esc(f.name || f.id) + fgDupBadgeFor(f.reward, f.id) + '<br><small style="opacity:.7;">' + esc(f.id) + (f.requirement ? ' · ' + esc(f.requirement) + ' (' + (f.target || 1) + ')' : '') + '</small>' + (f.reward ? '<br><span style="color:var(--torch);font-size:11px;">Reward: ' + esc(fgRewardText(f.reward)) + '</span>' + (fgRewardIsItem(f.reward) ? '<br><small style="opacity:.7;">' + esc(f.reward) + '</small>' : '') : '') + '</span></label><button type="button" data-fgcedit="' + x.i + '" style="padding:2px 8px;font-size:12px;">Edit</button></div>';
        }).join('') || none;
        let feats1 = '', feats2 = '';
        for (let n = 1; n <= 20; n++) { if (n <= 12) feats1 += featRow(n); else feats2 += featRow(n); }
        // Estilo de grupos como en Weapons: caja exterior clara (--panel), grupos de Act y filas en caja oscura (--panel2).
        const colBox = function (btns, title, body) {
            return '<div><div style="min-height:122px;">' + btns + '</div>' +
                '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;">' +
                '<h2 style="margin:0 0 6px 0;font-size:16px;">' + title + '</h2>' + body + '</div></div>';
        };
        const actGroup = function (inner) {
            return '<div style="margin-bottom:6px;">' + inner + '</div>';
        };
        const featsBody = actGroup(actHead('Act 1') + feats1) + (allowed2 ? actGroup(actHead('Act 2') + feats2) : '') +
            actGroup(actHead('Custom') + customRows);
        const skillsBody = actGroup(actHead('Act 1') + (skillsAct1.map(skillRow).join('') || none)) +
            (allowed2 ? actGroup(actHead('Act 2') + (skillsAct2.map(skillRow).join('') || none)) : '');
        const dupGroups = fgDuplicateGroups();
        main.innerHTML =
            '<div style="display:grid;grid-template-columns:130px 1fr;gap:12px;">' +
            '<div>' + left + '</div>' +
            '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;align-content:start;">' +
            colBox(featBtns + fgDupMsgHtml(dupGroups), 'Feats', featsBody) +
            colBox(skillBtns, 'Skills', fgCityBoxHtml() + skillsBody) +
            '</div></div>' + fgUnlockNoteHtml();

        main.querySelectorAll('[data-hero]').forEach(function (b) {
            b.addEventListener('click', function () { selectedHero = b.getAttribute('data-hero'); renderHeroCategory(); });
        });
        main.querySelectorAll('[data-fgskill]').forEach(function (cb) {
            cb.addEventListener('change', function () {
                const id = cb.getAttribute('data-fgskill');
                fgChange(function () {
                    const S = fgStart();
                    const arr = S.skills || (S.skills = []);
                    if (cb.checked) { if (arr.indexOf(id) < 0) arr.push(id); }
                    else { S.skills = arr.filter(function (x) { return x !== id; }); }
                });
            });
        });
        main.querySelectorAll('[data-fgcedit]').forEach(function (b) {
            b.addEventListener('click', function () { openFeatPopup(+b.getAttribute('data-fgcedit')); });
        });
        main.querySelectorAll('[data-fgcopy]').forEach(function (b) {
            b.addEventListener('click', function () { fgCopyFeat(h, +b.getAttribute('data-fgcopy')); renderHeroCategory(); });
        });
        main.querySelectorAll('[data-fgfeat]').forEach(function (cb) {
            cb.addEventListener('change', function () {
                const id = cb.getAttribute('data-fgfeat');
                fgChange(function () {
                    const S = fgStart();
                    const arr = S.feats || (S.feats = []);
                    if (cb.checked) { if (arr.indexOf(id) < 0) arr.push(id); }
                    else { S.feats = arr.filter(function (x) { return x !== id; }); }
                    fgDefaultFeatToggled(id, cb.checked);
                });
                renderHeroCategory();
            });
        });

        // Skills: "Add/Clear All" = the selected hero; "(All Heroes)" = every hero.
        const skillIdsFor = function (allHeroes) {
            return allSkills.filter(function (s) { return allHeroes || s.hero === h; }).map(function (s) { return s.id; });
        };
        const featIdsFor = function (allHeroes) {
            const out = [];
            (allHeroes ? HERO_NAMES : [h]).forEach(function (x) { for (let n = 1; n <= 20; n++) out.push(fgFeatId(x, n)); });
            return out;
        };
        const editList = function (key, ids, add) {
            fgChange(function () {
                const S = fgStart();
                const arr = S[key] || (S[key] = []);
                if (add) { ids.forEach(function (id) { if (arr.indexOf(id) < 0) arr.push(id); }); }
                else { const drop = new Set(ids); S[key] = arr.filter(function (x) { return !drop.has(x); }); }
                // Feats: same release/restore as ticking the checkbox, so reserved rewards follow the feat list.
                if (key === 'feats') ids.forEach(function (id) { fgDefaultFeatToggled(id, add); });
            });
            renderHeroCategory();
        };
        const wire = function (id, fn) { const el = main.querySelector('#' + id); if (el) el.addEventListener('click', fn); };
        wire('fgSkAll', function () { editList('skills', skillIdsFor(false), true); });
        wire('fgSkAllHeroes', function () { editList('skills', skillIdsFor(true), true); });
        wire('fgSkClear', function () { editList('skills', skillIdsFor(false), false); });
        wire('fgSkClearHeroes', function () { editList('skills', skillIdsFor(true), false); });
        wire('fgFtCopyAll', function () { fgCopyAllFeats([h], allowed2); renderHeroCategory(); });
        wire('fgFtCopyAllHeroes', function () { fgCopyAllFeats(HERO_NAMES, allowed2); renderHeroCategory(); });
        wire('fgFtAll', function () { editList('feats', featIdsFor(false), true); });
        wire('fgFtAllHeroes', function () { editList('feats', featIdsFor(true), true); });
        wire('fgCityAct1', function () { fgAddCityEvents(1); });
        wire('fgCityAct2', function () { if (forgeAllowedAct2()) fgAddCityEvents(2); });
        wire('fgFtClear', function () { editList('feats', featIdsFor(false), false); });
        wire('fgFtClearHeroes', function () { editList('feats', featIdsFor(true), false); });
    }
    window.__forgeFeatRewards = function () { return fgRewardOptions(); };
    window.__forgeFeatRewardGroups = function () { return fgRewardGroups(); };
    window.__forgeSetFeatReward = function (feat, reward) { return fgSetFeatReward(feat, reward); };
    /* ---- Custom feats (saved in camp.customFeats, exported with the .dcamp) ---- */
    function campCustomFeats() {
        if (typeof camp === 'undefined' || !camp) return [];
        if (!Array.isArray(camp.customFeats)) camp.customFeats = [];
        return camp.customFeats;
    }
    function fgCustomFeatId(h) {
        const base = String(HERO_LABELS[h] || h).toUpperCase();
        let max = 0;
        campCustomFeats().forEach(function (f) {
            const m = String(f.id).match(new RegExp('^FEAT_CUSTOM_' + base + '_(\\d+)$'));
            if (m) max = Math.max(max, +m[1]);
        });
        return 'FEAT_CUSTOM_' + base + '_' + (max + 1);
    }
    function fgFeatRecord(h, n) {
        const src = fgFeatId(h, n);
        const full = FG_FEAT_NAMES[src] || src;
        const mm = full.match(/^([^:]+):\s*(.*?)\s*\((\d+)\)\s*$/);
        return {
            id: fgCustomFeatId(h), hero: h,
            name: mm ? mm[1] : full,
            requirement: mm ? mm[2] : '',
            target: mm ? +mm[3] : 1,
            act: n <= 12 ? 1 : 2,
            reward: fgFeatRewardValue(src)
        };
    }
    function fgCopyAllFeats(heroes, allowed2) {
        fgChange(function () {
            const list = campCustomFeats();
            heroes.forEach(function (h) { for (let n = 1; n <= 20; n++) {
                if (n > 12 && !allowed2) continue;   // Act 2 feats only when the selected act includes Act 2
                const rec = fgFeatRecord(h, n);
                // ids are numbered as they are pushed so each copy gets its own id
                rec.id = 'FEAT_CUSTOM_' + String(HERO_LABELS[h] || h).toUpperCase() + '_' + (list.reduce(function (mx, f) {
                    const m = String(f.id).match(new RegExp('^FEAT_CUSTOM_' + String(HERO_LABELS[h] || h).toUpperCase() + '_(\\d+)$'));
                    return m ? Math.max(mx, +m[1]) : mx;
                }, 0) + 1);
                list.push(rec);
                if (fgIsItemReward(rec.reward) && !fgReservedHas(fgItemKey(rec.reward)) &&
                    !(camp.start.items || []).some(function (i) { return fgItemKey(i.id) === fgItemKey(rec.reward); })) {
                    if (!Array.isArray(camp.start.reservedItems)) camp.start.reservedItems = [];
                    camp.start.reservedItems.push(rec.reward);
                }
            } });
        });
    }
    function openFeatPopup(i) {
        const f = campCustomFeats()[i];
        if (!f) return;
        const old = document.getElementById('fgFeatPopup');
        if (old) old.remove();
        const el = document.createElement('div');
        el.id = 'fgFeatPopup';
        el.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.55);z-index:10010;display:flex;align-items:center;justify-content:center;';
        const heroOpts = HERO_NAMES.map(function (x) { return '<option value="' + x + '"' + (x === f.hero ? ' selected' : '') + '>' + esc(HERO_LABELS[x] || x) + '</option>'; }).join('');
        const actOpts = [1, 2].map(function (a) { return '<option value="' + a + '"' + ((f.act || 1) === a ? ' selected' : '') + '>Act ' + a + '</option>'; }).join('');
        const rewardOpts = '<option value="">(none)</option>' + fgRewardGroups().map(function (g) { return '<optgroup label="' + esc(g.label) + '">' + g.items.map(function (r) { return '<option value="' + esc(r.id) + '"' + (r.id === f.reward ? ' selected' : '') + '>' + esc(r.label) + '</option>'; }).join('') + '</optgroup>'; }).join('');
        const inp = 'style="width:100%;padding:6px 8px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);box-sizing:border-box;margin-top:3px;"';
        const btnStyle = 'background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;';
        el.innerHTML = '<div style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:8px;padding:16px;width:min(520px,92vw);max-height:88vh;overflow:auto;">' +
            '<h3 style="margin:0 0 10px 0;">' + esc(f.id) + '</h3>' +
            '<label style="display:block;margin-bottom:8px;">Name<input id="fgfp_name" value="' + esc(f.name || '') + '" ' + inp + '></label>' +
            '<label style="display:block;margin-bottom:8px;">Requirement<input id="fgfp_req" value="' + esc(f.requirement || '') + '" ' + inp + '></label>' +
            '<label style="display:block;margin-bottom:8px;">Target<input id="fgfp_target" type="number" min="1" value="' + esc(f.target || 1) + '" ' + inp + '></label>' +
            '<label style="display:block;margin-bottom:8px;">Hero<select id="fgfp_hero" ' + inp + '>' + heroOpts + '</select></label>' +
            '<label style="display:block;margin-bottom:8px;">Act<select id="fgfp_act" ' + inp + '>' + actOpts + '</select></label>' +
            '<label style="display:block;margin-bottom:8px;">Reward<select id="fgfp_reward" ' + inp + '>' + rewardOpts + '</select></label>' +
            '<div id="fgfp_note" style="color:var(--torch);font-size:12px;margin:-4px 0 8px 0;">' + esc(fgRewardNote(f, f.reward)) + '</div>' +
            '<div style="margin-top:14px;display:flex;gap:8px;justify-content:flex-end;">' +
            '<button id="fgfp_del" type="button" style="' + btnStyle + '">Delete</button>' +
            '<button id="fgfp_cancel" type="button" style="' + btnStyle + '">Cancel</button>' +
            '<button id="fgfp_save" type="button" style="background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Save</button>' +
            '</div></div>';
        document.body.appendChild(el);
        const close = function () { el.remove(); };
        el.onclick = function (e) { if (e.target === el) close(); };
        el.querySelector('#fgfp_reward').addEventListener('change', function () {
            el.querySelector('#fgfp_note').textContent = fgRewardNote(f, this.value);
        });
        el.querySelector('#fgfp_cancel').onclick = close;
        el.querySelector('#fgfp_save').onclick = function () {
            const v = function (id) { return el.querySelector('#' + id).value; };
            const cur = campCustomFeats()[i];
            if (!cur) return;
            const newReward = v('fgfp_reward');
            const err = (newReward !== (cur.reward || '')) ? fgRewardConflict(cur, newReward) : null;
            if (err) { window.alert(err); return; }
            fgChange(function () {
                cur.name = v('fgfp_name');
                cur.requirement = v('fgfp_req');
                cur.target = Math.max(1, +v('fgfp_target') || 1);
                cur.hero = v('fgfp_hero');
                cur.act = +v('fgfp_act') || 1;
                fgSetFeatReward(cur, newReward);
            });
            close();
            renderHeroCategory();
        };
        el.querySelector('#fgfp_del').onclick = function () {
            if (!window.confirm('Delete this custom feat?')) return;
            fgChange(function () {
                const cur = campCustomFeats()[i];
                if (cur) fgSetFeatReward(cur, '');
                campCustomFeats().splice(i, 1);
            });
            close();
            renderHeroCategory();
        };
    }
    function fgCopyFeat(h, n) {
        const src = fgFeatId(h, n);
        const full = FG_FEAT_NAMES[src] || src;
        const mm = full.match(/^([^:]+):\s*(.*?)\s*\((\d+)\)\s*$/);
        const rec = {
            id: fgCustomFeatId(h), hero: h,
            name: mm ? mm[1] : full,
            requirement: mm ? mm[2] : '',
            target: mm ? +mm[3] : 1,
            act: n <= 12 ? 1 : 2,
            reward: fgFeatRewardValue(src)
        };
        fgChange(function () {
            const err = fgRewardConflict(rec, rec.reward);
            if (err) { alert(err + ' The copy was made without a reward.'); rec.reward = ''; }
            else if (rec.reward) fgSetFeatReward(rec, rec.reward);
            campCustomFeats().push(rec);
        });
    }
    /* Item key: strips RECIPE_ and the _UPGRADED / _PLUS suffixes so a recipe and its item compare equal. */
    function fgItemKey(id) {
        return String(id || '').replace(/^RECIPE_/i, '');
    }
    function fgIsItemReward(r) {
        return !!r && !/^SKILL_|^MAT_/i.test(String(r));
    }
    /* Returns a message if this reward can't go on this feat, otherwise null. */
    function fgRewardConflict(feat, reward) {
        if (!fgIsItemReward(reward)) return null;
        const key = fgItemKey(reward);
        if (typeof camp !== 'undefined' && camp && camp.start && Array.isArray(camp.start.items)) {
            const hit = camp.start.items.find(function (i) { return fgItemKey(i.id) === key; });
            if (hit) return 'That item is already in the Starting Inventory (' + hit.id + '). Remove it there first.';
        }
        return null;
    }
    /* Inline note for a reward dropdown: empty when nothing else gives this reward. */
    function fgRewardNote(feat, reward) {
        const h = fgRewardHolders(feat, reward);
        return h.length ? 'Already the reward for ' + h.join(', ') + '. Shared reserved item.' : '';
    }
    window.__forgeRewardNote = function (feat, reward) { return fgRewardNote(feat, reward); };
    /* Default feats still unchecked that give this item (a checked feat has released it). */
    function fgUncheckedFeatsGiving(key, skipFeat) {
        const checked = fgStart().feats || [];
        return Object.keys(FG_FEAT_REWARD_IDS).filter(function (k) {
            return fgItemKey(FG_FEAT_REWARD_IDS[k]) === key && checked.indexOf(k) < 0 && k !== skipFeat;
        });
    }
    /* Feats (default or custom, other than this one) that already give this reward. */
    /* Every reward given by two or more feats (unchecked default feats and custom feats). */
    function fgDuplicateGroups() {
        const checked = fgStart().feats || [];
        const byKey = {};
        const add = function (reward, who) {
            if (!fgIsItemReward(reward)) return;
            const k = fgItemKey(reward);
            (byKey[k] = byKey[k] || { reward: reward, holders: [] }).holders.push(who);
        };
        Object.keys(FG_FEAT_REWARD_IDS).forEach(function (k) { if (checked.indexOf(k) < 0) add(FG_FEAT_REWARD_IDS[k], k); });
        campCustomFeats().forEach(function (f) { if (f.reward) add(f.reward, f.id); });
        return Object.keys(byKey).map(function (k) { return byKey[k]; })
            .filter(function (g) { return g.holders.length > 1; })
            .map(function (g) { return { reward: g.reward, label: fgRewardText(g.reward), holders: g.holders }; });
    }
    function fgDupBadgeFor(reward, selfId) {
        return ''; // duplicates are defined by the game; not shown as errors
        if (!fgIsItemReward(reward)) return '';
        const key = fgItemKey(reward);
        const g = fgDuplicateGroups().find(function (x) { return fgItemKey(x.reward) === key; });
        if (!g) return '';
        const others = g.holders.filter(function (x) { return x !== selfId; });
        return '<span title="Also the reward for: ' + esc(others.join(', ')) + '" style="color:var(--torch);margin-left:6px;">⚠ duplicate reward</span>';
    }
    /* Unlock rules per default feat, from the extracted game data: [act, feats completed needed, prerequisite feat]. */
    const FG_FEAT_UNLOCK = {"FEAT_BRYNN_1":[1,0,null],"FEAT_BRYNN_2":[1,0,null],"FEAT_BRYNN_3":[1,0,null],"FEAT_BRYNN_4":[1,0,null],"FEAT_BRYNN_5":[1,0,null],"FEAT_BRYNN_6":[1,0,null],"FEAT_BRYNN_7":[1,4,"FEAT_BRYNN_1"],"FEAT_BRYNN_8":[1,4,"FEAT_BRYNN_2"],"FEAT_BRYNN_9":[1,4,"FEAT_BRYNN_3"],"FEAT_BRYNN_10":[1,4,"FEAT_BRYNN_4"],"FEAT_BRYNN_11":[1,4,"FEAT_BRYNN_5"],"FEAT_BRYNN_12":[1,4,null],"FEAT_BRYNN_13":[2,8,null],"FEAT_BRYNN_14":[2,8,null],"FEAT_BRYNN_15":[2,8,null],"FEAT_BRYNN_16":[2,8,null],"FEAT_BRYNN_17":[2,14,null],"FEAT_BRYNN_18":[2,12,null],"FEAT_BRYNN_19":[2,14,null],"FEAT_BRYNN_20":[2,14,null],"FEAT_SYRUS_1":[1,0,null],"FEAT_SYRUS_2":[1,0,null],"FEAT_SYRUS_3":[1,0,null],"FEAT_SYRUS_4":[1,0,null],"FEAT_SYRUS_5":[1,0,null],"FEAT_SYRUS_6":[1,0,null],"FEAT_SYRUS_7":[1,4,"FEAT_SYRUS_1"],"FEAT_SYRUS_8":[1,4,"FEAT_SYRUS_2"],"FEAT_SYRUS_9":[1,4,"FEAT_SYRUS_3"],"FEAT_SYRUS_10":[1,4,"FEAT_SYRUS_4"],"FEAT_SYRUS_11":[1,4,"FEAT_SYRUS_5"],"FEAT_SYRUS_12":[1,4,null],"FEAT_SYRUS_13":[2,8,null],"FEAT_SYRUS_14":[2,8,null],"FEAT_SYRUS_15":[2,8,null],"FEAT_SYRUS_16":[2,8,null],"FEAT_SYRUS_17":[2,12,null],"FEAT_SYRUS_18":[2,12,null],"FEAT_SYRUS_19":[2,14,null],"FEAT_SYRUS_20":[2,14,null],"FEAT_GALADEN_1":[1,0,null],"FEAT_GALADEN_2":[1,0,null],"FEAT_GALADEN_3":[1,0,null],"FEAT_GALADEN_4":[1,0,null],"FEAT_GALADEN_5":[1,0,null],"FEAT_GALADEN_6":[1,0,null],"FEAT_GALADEN_7":[1,4,null],"FEAT_GALADEN_8":[1,4,"FEAT_GALADEN_2"],"FEAT_GALADEN_9":[1,4,"FEAT_GALADEN_3"],"FEAT_GALADEN_10":[1,4,"FEAT_GALADEN_4"],"FEAT_GALADEN_11":[1,4,"FEAT_GALADEN_5"],"FEAT_GALADEN_12":[1,4,"FEAT_GALADEN_6"],"FEAT_GALADEN_13":[2,8,null],"FEAT_GALADEN_14":[2,8,null],"FEAT_GALADEN_15":[2,8,null],"FEAT_GALADEN_16":[2,8,null],"FEAT_GALADEN_17":[2,12,null],"FEAT_GALADEN_18":[2,12,null],"FEAT_GALADEN_19":[2,14,null],"FEAT_GALADEN_20":[2,14,null],"FEAT_VAERIX_1":[1,0,null],"FEAT_VAERIX_2":[1,0,null],"FEAT_VAERIX_3":[1,0,null],"FEAT_VAERIX_4":[1,0,null],"FEAT_VAERIX_5":[1,0,null],"FEAT_VAERIX_6":[1,0,null],"FEAT_VAERIX_7":[1,4,null],"FEAT_VAERIX_8":[1,4,"FEAT_VAERIX_2"],"FEAT_VAERIX_9":[1,4,null],"FEAT_VAERIX_10":[1,4,"FEAT_VAERIX_4"],"FEAT_VAERIX_11":[1,4,"FEAT_VAERIX_5"],"FEAT_VAERIX_12":[1,4,"FEAT_VAERIX_6"],"FEAT_VAERIX_13":[2,8,"FEAT_VAERIX_2"],"FEAT_VAERIX_14":[2,8,null],"FEAT_VAERIX_15":[2,8,null],"FEAT_VAERIX_16":[2,8,null],"FEAT_VAERIX_17":[2,12,null],"FEAT_VAERIX_18":[2,12,null],"FEAT_VAERIX_19":[2,14,null],"FEAT_VAERIX_20":[2,14,null],"FEAT_KEHLI_1":[1,0,null],"FEAT_KEHLI_2":[1,0,null],"FEAT_KEHLI_3":[1,0,null],"FEAT_KEHLI_4":[1,0,null],"FEAT_KEHLI_5":[1,0,null],"FEAT_KEHLI_6":[1,0,null],"FEAT_KEHLI_7":[1,4,null],"FEAT_KEHLI_8":[1,4,"FEAT_KEHLI_2"],"FEAT_KEHLI_9":[1,4,"FEAT_KEHLI_3"],"FEAT_KEHLI_10":[1,4,"FEAT_KEHLI_4"],"FEAT_KEHLI_11":[1,4,"FEAT_KEHLI_5"],"FEAT_KEHLI_12":[1,4,"FEAT_KEHLI_6"],"FEAT_KEHLI_13":[2,8,null],"FEAT_KEHLI_14":[2,8,null],"FEAT_KEHLI_15":[2,8,null],"FEAT_KEHLI_16":[2,8,null],"FEAT_KEHLI_17":[2,12,null],"FEAT_KEHLI_18":[2,12,null],"FEAT_KEHLI_19":[2,14,null],"FEAT_KEHLI_20":[2,14,null],"FEAT_CHANCE_1":[1,0,null],"FEAT_CHANCE_2":[1,0,null],"FEAT_CHANCE_3":[1,0,null],"FEAT_CHANCE_4":[1,0,null],"FEAT_CHANCE_5":[1,0,null],"FEAT_CHANCE_6":[1,0,null],"FEAT_CHANCE_7":[1,4,"FEAT_CHANCE_1"],"FEAT_CHANCE_8":[1,4,"FEAT_CHANCE_2"],"FEAT_CHANCE_9":[1,4,"FEAT_CHANCE_3"],"FEAT_CHANCE_10":[1,4,null],"FEAT_CHANCE_11":[1,4,"FEAT_CHANCE_5"],"FEAT_CHANCE_12":[1,4,"FEAT_CHANCE_6"],"FEAT_CHANCE_13":[2,8,null],"FEAT_CHANCE_14":[2,8,null],"FEAT_CHANCE_15":[2,8,null],"FEAT_CHANCE_16":[2,8,null],"FEAT_CHANCE_17":[2,12,null],"FEAT_CHANCE_18":[2,12,null],"FEAT_CHANCE_19":[2,14,null],"FEAT_CHANCE_20":[2,14,null]};
    /* Reward IDs still to be confirmed in the game data. */
    const FG_VERIFY_NOTES = {};
    function fgVerifyNoteFor(feat) {
        if (!FG_VERIFY_NOTES[feat]) return '';
        return '<br><small style="color:var(--torch);font-size:11px;font-weight:600;">' + esc(FG_VERIFY_NOTES[feat]) + '</small>';
    }
    /* Unlock line on a default feat card; empty when the feat is available from the start. */
    function fgUnlockLineFor(feat) {
        const u = FG_FEAT_UNLOCK[feat];
        if (!u) return '';
        const parts = [];
        if (u[0] === 2) parts.push('Act II');
        if (u[1] > 0) parts.push('after ' + u[1] + ' completed feats');
        if (u[2]) {
            const pn = String(FG_FEAT_NAMES[u[2]] || '').split(':')[0].trim() || u[2];
            parts.push('requires ' + pn + ' (' + u[2] + ')');
        }
        if (!parts.length) return '';
        return '<br><small style="color:var(--torch);font-size:11px;">Unlocks: ' + esc(parts.join(', ')) + '</small>';
    }
    /* Skill counts for the bottom note: starting, feat-granted, story-only, accounted for by custom feats. */
    function fgSkillCounts() {
        const feat = {};
        Object.keys(FG_FEAT_REWARD_IDS).forEach(function (k) { const r = FG_FEAT_REWARD_IDS[k]; if (/^SKILL_/.test(r)) feat[r] = true; });
        const story = Object.keys(FG_STORY_SKILL_SOURCES);
        const custom = {};
        campCustomFeats().forEach(function (f) { if (/^SKILL_/.test(f.reward || '')) custom[f.reward] = true; });
        const accounted = story.filter(function (k) { return custom[k]; }).length;
        return { starting: FG_STARTING_SKILLS.length, feat: Object.keys(feat).length, story: story.length, accounted: accounted, unavailable: story.length - accounted };
    }
    /* Bottom of the Hero page: how feats and skills unlock in the game. */
    function fgUnlockNoteHtml() {
        return '<div style="margin-top:14px;padding:10px 12px;border-top:1px solid var(--edge);color:var(--dim);font-size:12px;line-height:1.5;">' +
            '<b style="color:var(--text);">How feats and skills unlock</b><br>' +
            'Each hero\'s feats are offered by completion count: the first six need 0 completed feats, the next six need 4, then 8, 12 and 14. ' +
            'Most also need one prerequisite feat completed, and a feat is only offered in its act (Act I or Act II). ' +
            'Two eligible feats are offered at random each time a feat completes. Completing a feat grants its reward: a skill is added to the Skills list, and an item comes from the recipe list. ' +
            'Custom feats are not part of the game data, so their availability and rewards depend on the mod.' +
            (function () {
                const c = fgSkillCounts();
                return '<br><br><b style="color:var(--text);">Skills in this campaign</b><br>' + c.starting + ' starting, ' + c.feat + ' granted by feats, ' + c.story +
                    ' story-only (' + c.accounted + ' accounted for by custom feats, ' + c.unavailable + ' unavailable here).';
            })() +
            '</div>';
    }
    function fgDupMsgHtml(groups) {
        return ''; // duplicates are defined by the game; not shown as errors
        const sorted = groups.slice().sort(function (a, b) { return a.label.localeCompare(b.label); });
        return '<div style="margin-top:8px;padding:6px 8px;border:1px solid var(--torch);border-radius:6px;color:var(--torch);font-size:12px;">' +
            '<div style="font-weight:600;margin-bottom:4px;">Duplicate rewards (' + sorted.length + ')</div>' +
            sorted.map(function (g) {
                return '<div>⚠ ' + esc(g.label) + ': ' + esc(g.holders.join(', ')) + ' (shared reserved item)</div>';
            }).join('') + '</div>';
    }
    function fgRewardHolders(feat, reward) {
        const key = fgItemKey(reward);
        if (!fgIsItemReward(reward)) return [];
        const out = fgUncheckedFeatsGiving(key, feat);
        campCustomFeats().forEach(function (f) {
            if (f !== feat && f.reward && fgItemKey(f.reward) === key) out.push(f.id);
        });
        return out;
    }
    /* Reserved list entries are matched by item key too, so duplicates are skipped. */
    function fgReservedHas(key) {
        return Array.isArray(camp.start && camp.start.reservedItems) && camp.start.reservedItems.some(function (r) { return fgItemKey(r) === key; });
    }
    /* Sets a feat's reward and keeps Reserved in step. Returns an error message, or null on success. */
    function fgSetFeatReward(feat, reward) {
        const err = fgRewardConflict(feat, reward);
        if (err) return err;
        const holders = fgRewardHolders(feat, reward);
        if (holders.length) {
            window.alert('Note: ' + fgRewardText(reward) + ' is already the reward for ' + holders.join(', ') +
                '. Allowed, but both feats will share this one reserved item.');
        }
        const old = feat.reward;
        feat.reward = reward || '';
        if (typeof camp === 'undefined' || !camp) return null;
        camp.start = camp.start || { items: [] };
        if (!Array.isArray(camp.start.reservedItems)) camp.start.reservedItems = [];
        // Release the old reward if nothing else still needs it.
        if (fgIsItemReward(old) && old !== feat.reward) {
            const oldKey = fgItemKey(old);
            const stillUsed = campCustomFeats().some(function (f) { return f.reward && fgItemKey(f.reward) === oldKey; }) ||
                fgUncheckedFeatsGiving(oldKey, feat).length > 0 ||
                FG_DEFAULT_RESERVED_EXTRA.some(function (x) { return fgItemKey(x) === oldKey; });
            if (!stillUsed) camp.start.reservedItems = camp.start.reservedItems.filter(function (r) { return fgItemKey(r) !== oldKey; });
        }
        if (fgIsItemReward(feat.reward) && !fgReservedHas(fgItemKey(feat.reward)))
            camp.start.reservedItems.push(feat.reward);
        return null;
    }
    /* A default feat's checkbox releases its item from Reserved; unchecking puts it back. */
    function fgStillNeeded(key, skipFeatId) {
        const checked = fgStart().feats || [];
        if (campCustomFeats().some(function (f) { return f.reward && fgItemKey(f.reward) === key; })) return true;
        return Object.keys(FG_FEAT_REWARD_IDS).some(function (k) {
            return k !== skipFeatId && fgItemKey(FG_FEAT_REWARD_IDS[k]) === key && checked.indexOf(k) < 0;
        });
    }
    function fgDefaultFeatToggled(featId, isChecked) {
        const reward = FG_FEAT_REWARD_IDS[featId];
        if (!fgRewardIsItem(reward)) return;
        const key = fgItemKey(reward);
        const S = fgStart();
        if (!Array.isArray(S.reservedItems)) S.reservedItems = [];
        if (isChecked) {
            if (!fgStillNeeded(key, featId)) S.reservedItems = S.reservedItems.filter(function (r) { return fgItemKey(r) !== key; });
        } else {
            const inStart = (S.items || []).some(function (i) { return fgItemKey(i.id) === key; });
            if (!inStart && !S.reservedItems.some(function (r) { return fgItemKey(r) === key; })) S.reservedItems.push(reward);
        }
    }

    /* Grouped, ordered reward list for dropdowns: [{ label, items: [{ id, label }] }]. */
    const FG_CLASS_ORDER = ['Sword', 'Warhammer', 'Staff', 'Wand', 'Bow', 'DualBlades', 'Spear', 'Warbell', 'Crossbow', 'Hammer', 'Gauntlet', 'ThrowingKnives', 'Knives', 'Rune'];
    function fgRewardGroups() {
        const fixed = ['Upgrade Orbs', 'Armor', 'Trinkets'];
        const tail = ['Consumables', 'Other', 'Skills'];
        const buckets = {};
        const weapon = {};
        fixed.concat(tail).forEach(function (g) { buckets[g] = []; });
        if (fgUpgradeOrbOn()) buckets['Upgrade Orbs'].push({ id: 'MAT_ORB', label: 'Upgrade Orb' });
        fgRewardOptions().forEach(function (id) {
            if (id === 'MAT_ORB') return;
            const label = fgRewardText(id);
            if (/^SKILL_/i.test(id)) { buckets['Skills'].push({ id: id, label: label }); return; }
            const pg = (typeof poolGroupOf === 'function') ? poolGroupOf({ id: id }) : 'Other';
            if (/Weapons/.test(pg)) {
                const info = (typeof poolWeaponInfo === 'function') ? poolWeaponInfo({ id: id }) : { cls: 'Other', slot: '' };
                const cls = info.cls || 'Other';
                (weapon[cls] = weapon[cls] || []).push({ id: id, label: label, slot: info.slot || '' });
                return;
            }
            const g = /Armor/.test(pg) ? 'Armor' : (/Trinkets/.test(pg) ? 'Trinkets' : (/Consumables/.test(pg) ? 'Consumables' : 'Other'));
            buckets[g].push({ id: id, label: label });
        });
        const sortItems = function (arr) { arr.sort(function (a, b) { return (a.slot || '').localeCompare(b.slot || '') || a.label.localeCompare(b.label); }); return arr; };
        const weaponClasses = Object.keys(weapon).sort(function (a, b) {
            const ia = FG_CLASS_ORDER.indexOf(a), ib = FG_CLASS_ORDER.indexOf(b);
            if (ia < 0 && ib < 0) return a.localeCompare(b);
            if (ia < 0) return 1;
            if (ib < 0) return -1;
            return ia - ib;
        });
        const out = [];
        const push = function (label, items) { if (items.length) out.push({ label: label, items: items }); };
        push('Upgrade Orbs', buckets['Upgrade Orbs']);
        push('Armor', sortItems(buckets['Armor']));
        push('Trinkets', sortItems(buckets['Trinkets']));
        weaponClasses.forEach(function (c) { push(poolClassLabel(c), sortItems(weapon[c])); });
        push('Consumables', sortItems(buckets['Consumables']));
        push('Other', sortItems(buckets['Other']));
        push('Skills', sortItems(buckets['Skills']));
        return out;
    }
    function fgRewardOptions() {
        const set = new Set();
        Object.keys(FG_FEAT_REWARD_IDS).forEach(function (k) { set.add(FG_FEAT_REWARD_IDS[k]); });
        Object.keys(FG_SKILL_NAMES).forEach(function (k) { set.add(k); });
        ((typeof DATA !== 'undefined' && DATA && DATA.recipes) || []).forEach(function (r) { if (r && r.id) set.add(r.id); });
        campCustomFeats().forEach(function (f) { if (f.reward) set.add(f.reward); });
        return Array.from(set).filter(Boolean).sort(function (a, b) { return fgRewardText(a).localeCompare(fgRewardText(b)); });
    }
    function renderCustomFeatsCategory() {
        const main = overlay.querySelector('#forgeMain');
        if (!main) return;
        const list = campCustomFeats();
        const rewards = fgRewardOptions();
        const sel = function (cls, value, opts) {
            return '<select data-cf="' + cls + '" style="padding:4px 6px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);">' + opts + '</select>';
        };
        const cards = list.length ? list.map(function (f, i) {
            const heroOpts = HERO_NAMES.map(function (x) { return '<option value="' + x + '"' + (x === f.hero ? ' selected' : '') + '>' + esc(HERO_LABELS[x] || x) + '</option>'; }).join('');
            const actOpts = [1, 2].map(function (a) { return '<option value="' + a + '"' + (a === (f.act || 1) ? ' selected' : '') + '>Act ' + a + '</option>'; }).join('');
            const rewardOpts = '<option value="">(none)</option>' + fgRewardGroups().map(function (g) { return '<optgroup label="' + esc(g.label) + '">' + g.items.map(function (r) { return '<option value="' + esc(r.id) + '"' + (r.id === f.reward ? ' selected' : '') + '>' + esc(r.label) + '</option>'; }).join('') + '</optgroup>'; }).join('');
            return '<div style="padding:10px;margin-bottom:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;">' +
                '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;"><b>' + esc(f.id) + '</b>' +
                '<button type="button" data-cfdel="' + i + '" style="padding:3px 10px;">Delete</button></div>' +
                '<div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:8px;">' +
                '<label>Name<br><input data-cfi="' + i + '" data-cff="name" value="' + esc(f.name || '') + '" style="width:100%;"></label>' +
                '<label>Hero<br>' + sel('hero', f.hero, heroOpts).replace('data-cf="hero"', 'data-cfi="' + i + '" data-cff="hero"') + '</label>' +
                '<label>Act<br>' + sel('act', f.act, actOpts).replace('data-cf="act"', 'data-cfi="' + i + '" data-cff="act"') + '</label>' +
                '<label>Requirement<br><input data-cfi="' + i + '" data-cff="requirement" value="' + esc(f.requirement || '') + '" style="width:100%;"></label>' +
                '<label>Target<br><input type="number" min="1" data-cfi="' + i + '" data-cff="target" value="' + esc(f.target || 1) + '" style="width:100%;"></label>' +
                '<label>Reward<br>' + sel('reward', f.reward, rewardOpts).replace('data-cf="reward"', 'data-cfi="' + i + '" data-cff="reward" style="width:100%;"') + '</label>' +
                '<div style="grid-column:1/-1;color:var(--torch);font-size:12px;">' + esc(fgRewardNote(f, f.reward)) + '</div>' +
                '</div></div>';
        }).join('') : '<p style="color:var(--dim);">No custom feats yet. Use the Copy button on a feat in the Hero page.</p>';
        main.innerHTML = '<div style="max-width:900px;margin:0 auto;"><h2 style="margin:0 0 10px 0;font-size:16px;">Custom Feats</h2>' + cards + '</div>';
        const set = function (i, key, val) { fgChange(function () { const f = campCustomFeats()[i]; if (f) f[key] = val; }); };
        main.querySelectorAll('[data-cfi]').forEach(function (el) {
            const i = +el.getAttribute('data-cfi'), key = el.getAttribute('data-cff');
            el.addEventListener(el.tagName === 'SELECT' ? 'change' : 'change', function () {
                let v = el.value;
                if (key === 'target' || key === 'act') v = +v || (key === 'act' ? 1 : 1);
                if (key === 'reward') {
                    const f = campCustomFeats()[i];
                    const err = f ? fgSetFeatReward(f, v) : 'Feat not found.';
                    if (err) alert(err);
                    renderCustomFeatsCategory();
                    return;
                }
                set(i, key, v);
                if (key === 'hero' || key === 'name' || key === 'reward' || key === 'act') renderCustomFeatsCategory();
            });
        });
        main.querySelectorAll('[data-cfdel]').forEach(function (b) {
            b.addEventListener('click', function () {
                const i = +b.getAttribute('data-cfdel');
                fgChange(function () {
                    const cur = campCustomFeats()[i];
                    if (cur) fgSetFeatReward(cur, '');
                    campCustomFeats().splice(i, 1);
                });
                renderCustomFeatsCategory();
            });
        });
    }
    /* ---- Custom materials (camp.customMaterials; quantities live in camp.start.items) ---- */
    function campCustomMats() {
        if (typeof camp === 'undefined' || !camp) return [];
        if (!Array.isArray(camp.customMaterials)) camp.customMaterials = [];
        return camp.customMaterials;
    }
    function fgNextMatId() {
        let max = 0;
        campCustomMats().forEach(function (m) {
            const r = String(m.id).match(/^MAT_CUSTOM_(\d+)$/);
            if (r) max = Math.max(max, +r[1]);
        });
        return 'MAT_CUSTOM_' + (max + 1);
    }
    function openMatPopup() {
        const old = document.getElementById('fgMatPopup');
        if (old) old.remove();
        const el = document.createElement('div');
        el.id = 'fgMatPopup';
        el.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.55);z-index:10010;display:flex;align-items:center;justify-content:center;';
        const inp = 'style="width:100%;padding:6px 8px;border:1px solid var(--edge);border-radius:4px;background:var(--panel);color:var(--text);box-sizing:border-box;margin-top:3px;"';
        const btnStyle = 'background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;';
        el.innerHTML = '<div style="background:var(--panel);color:var(--text);border:1px solid var(--edge);border-radius:8px;padding:16px;width:min(420px,92vw);">' +
            '<h3 style="margin:0 0 10px 0;">Create new material</h3>' +
            '<label style="display:block;margin-bottom:8px;">Name<input id="fgmp_name" ' + inp + '></label>' +
            '<div style="margin-top:14px;display:flex;gap:8px;justify-content:flex-end;">' +
            '<button id="fgmp_cancel" type="button" style="' + btnStyle + '">Cancel</button>' +
            '<button id="fgmp_save" type="button" style="background:var(--gold);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;">Create</button>' +
            '</div></div>';
        document.body.appendChild(el);
        const close = function () { el.remove(); };
        el.onclick = function (e) { if (e.target === el) close(); };
        el.querySelector('#fgmp_cancel').onclick = close;
        el.querySelector('#fgmp_save').onclick = function () {
            const name = el.querySelector('#fgmp_name').value.trim();
            if (!name) { el.querySelector('#fgmp_name').focus(); return; }
            fgChange(function () { campCustomMats().push({ id: fgNextMatId(), name: name }); });
            close();
            renderPartyCategory();
        };
        setTimeout(function () { const i = el.querySelector('#fgmp_name'); if (i) i.focus(); }, 0);
    }
    function fgUpgradeOrbOn() {
        return campCustomMats().some(function (m) { return m.id === 'MAT_ORB'; });
    }
    function fgToggleUpgradeOrb() {
        fgChange(function () {
            const list = campCustomMats();
            if (fgUpgradeOrbOn()) {
                camp.customMaterials = list.filter(function (m) { return m.id !== 'MAT_ORB'; });
                if (typeof setCantidadMaterialInicio === 'function') setCantidadMaterialInicio('MAT_ORB', 0);
            } else {
                list.push({ id: 'MAT_ORB', name: 'Upgrade Orb' });
            }
        });
        renderPartyCategory();
    }
    function renderPartyCategory() {
        const main = overlay.querySelector('#forgeMain');
        const st = fgStart();
        if (!main || !st) return;
        const btn = function (id, label, primary) {
            return '<button id="' + id + '" type="button" style="' + (primary
                ? 'background:var(--torch);color:var(--ink);border:0;border-radius:4px;padding:6px 12px;cursor:pointer;font-weight:600;'
                : 'background:var(--panel2);color:var(--text);border:1px solid var(--edge);border-radius:4px;padding:6px 12px;cursor:pointer;') +
                '">' + label + '</button>';
        };
        // Consumables: families (base + _PLUS), grouped by act, with BASE / UPGRADED checkboxes like the Armor page.
        const csm = (typeof DATA !== 'undefined' && DATA && Array.isArray(DATA.consumables)) ? DATA.consumables : [];
        const families = [];
        const seen = new Set();
        csm.forEach(function (c) {
            const base = String(c.id || '').replace(/_PLUS$/i, '');
            if (!seen.has(base)) { seen.add(base); families.push(base); }
        });
        const rowFor = function (base) {
            const plusId = base + '_PLUS';
            const data = csm.find(function (x) { return x.id === base; }) || csm.find(function (x) { return x.id === plusId; }) || {};
            const name = data.name_en || data.name || base;
            const baseOwned = inStartInv(base);
            const plusOwned = inStartInv(plusId);
            const hasPlus = csm.some(function (x) { return x.id === plusId; });
            const act = data.act || 1;
            return { act: act, html:
                '<div style="padding:8px;margin-bottom:6px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;flex-wrap:wrap;">' +
                '<img src="../img/csm/' + esc(base) + '.png" alt="" style="width:64px;height:64px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;" onerror="this.style.display=\'none\'">' +
                '<div style="flex:1;min-width:140px;">' + esc(name) + '<br><span style="color:var(--dim);font-size:11px;">' + esc(base) + '</span></div>' +
                '<div style="display:flex;flex-direction:column;gap:4px;align-items:flex-start;">' +
                '<label style="display:flex;align-items:center;gap:4px;font-size:12px;' + (plusOwned ? 'opacity:.45;' : '') + '"><input type="checkbox" data-fgcsm="' + esc(base) + '" data-fgcsmkind="base"' + (baseOwned ? ' checked' : '') + (plusOwned ? ' disabled' : '') + '> Base</label>' +
                (hasPlus ? '<label style="display:flex;align-items:center;gap:4px;font-size:12px;"><input type="checkbox" data-fgcsm="' + esc(plusId) + '" data-fgcsmkind="plus"' + (plusOwned ? ' checked' : '') + '> Upgraded</label>' : '') +
                '</div></div>' };
        };
        // Special consumables: not starting potions. Listed below the page, with no checkboxes.
        const SPECIAL_NAMES = ['Endurance Potion', 'Invisibility Potion', 'Mud Potion', 'Mutation Potion', 'Phoenix Ash Potion', 'Slayer Potion', 'Caution Serum', 'Knack Juice'];
        const isSpecialFam = function (base) {
            const d = csm.find(function (x) { return x.id === base; }) || csm.find(function (x) { return x.id === base + '_PLUS'; }) || {};
            return SPECIAL_NAMES.indexOf(String(d.name_en || d.name || '').replace(/ Plus$/, '')) >= 0;
        };
        const specialFams = families.filter(isSpecialFam);
        const specialHtml = specialFams.length ?
            '<div style="margin-top:12px;"><h3 style="margin:12px 0 6px 0;font-size:14px;color:var(--torch);">Special Consumables - Limited</h3>' +
            '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:8px;">' +
            specialFams.map(function (base) {
                const d = csm.find(function (x) { return x.id === base; }) || csm.find(function (x) { return x.id === base + '_PLUS'; }) || {};
                return '<div style="padding:8px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;display:flex;align-items:center;gap:10px;">' +
                    '<img src="../img/csm/' + esc(base) + '.png" alt="" style="width:48px;height:48px;object-fit:contain;background:var(--ink);border:1px solid var(--edge);border-radius:4px;" onerror="this.style.display=\'none\'">' +
                    '<div>' + esc(d.name_en || d.name || base) + '<br><span style="color:var(--dim);font-size:11px;">' + esc(base) + '</span></div></div>';
            }).join('') + '</div></div>' : '';
        const mainFams = families.filter(function (b) { return !isSpecialFam(b); });
        const rows = mainFams.map(rowFor);
        const act1 = rows.filter(function (r) { return r.act < 2; }).map(function (r) { return r.html; }).join('');
        const act2 = rows.filter(function (r) { return r.act >= 2; }).map(function (r) { return r.html; }).join('');
        const allowedAct2 = forgeAllowedAct2();
        const matRow = function (m) {
            const img = (typeof imagenInicio === 'function') ? imagenInicio(m.id) : '';
            const q = (typeof cantidadMaterialInicio === 'function') ? cantidadMaterialInicio(m.id) : 0;
            return '<div style="display:flex;gap:6px;align-items:center;padding:6px 8px;margin-bottom:4px;border:1px solid var(--edge);background:var(--panel2);border-radius:6px;">' +
                (img ? '<img src="' + img + '" alt="" style="width:64px;height:64px;object-fit:contain;" onerror="this.style.display=\'none\'">' : '') +
                '<span style="flex:1;">' + esc(m.name_en || m.name || m.id) + '</span>' +
                '<input type="number" min="0" value="' + esc(q) + '" data-fgmat="' + esc(m.id) + '" style="max-width:70px;"></div>';
        };
        const matRowsBase = ((typeof DATA !== 'undefined' && DATA && DATA.materials) || []).map(matRow).join('');
        const matRowsCustom = campCustomMats().map(function (m) { return matRow({ id: m.id, name: m.name || m.id }); }).join('');
        const matRows = matRowsBase + (matRowsCustom ? '<h3 style="margin:14px 0 6px 0;font-size:14px;color:var(--torch);">Custom Materials</h3>' + matRowsCustom : '');

        const colBtns = function (inner) { return '<div style="min-height:44px;display:flex;gap:8px;justify-content:center;align-items:flex-start;flex-wrap:wrap;margin-bottom:8px;">' + inner + '</div>'; };
        const lightBox = function (inner) { return '<div style="padding:10px;border:1px solid var(--edge);background:var(--panel);border-radius:6px;">' + inner + '</div>'; };
        const actHead3 = function (t) { return '<h3 style="margin:12px 0 6px 0;font-size:14px;color:var(--torch);">' + t + '</h3>'; };
        const cellGrid = function (inner) { return '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:8px;">' + inner + '</div>'; };
        const none = '<p style="color:var(--dim);">No items found.</p>';
        main.innerHTML =
            // top row: XP, gold and the initial button, centred above the two columns
            '<div style="display:flex;gap:16px;justify-content:center;align-items:center;flex-wrap:wrap;margin-bottom:12px;background:var(--panel2);padding:8px 0;">' +
            '<label style="display:flex;gap:6px;align-items:center;">XP <input id="fgXp" type="number" min="0" value="' + esc(st.xp || 0) + '" style="max-width:90px;"></label>' +
            '<label style="display:flex;gap:6px;align-items:center;">Gold <input id="fgGold" type="number" min="0" value="' + esc(st.gold || 0) + '" style="max-width:90px;"></label>' +
            '<label style="display:flex;gap:6px;align-items:center;" title="Extra shop slots (ShopExtraSlots)">Extra Shop Slots <input id="fgShopSlots" type="number" min="0" value="' + esc(st.shopExtraSlots || 0) + '" style="max-width:90px;"></label>' +
            '<label style="display:flex;gap:6px;align-items:center;" title="Feat refreshes remaining (FeatRerollsRemaining)">Feat Refreshes <input id="fgFeatRerolls" type="number" min="0" value="' + esc(st.featRerolls ?? 5) + '" style="max-width:90px;"></label>' +
            btn('fgInitial', 'Add initial') +
            '</div>' +
            '<div style="display:grid;grid-template-columns:minmax(0,1fr) 300px;gap:12px;align-items:start;">' +
            // left column: consumables
            '<div>' +
            colBtns(btn('fgCsmAddBase', 'Add all base') + btn('fgCsmAddUpgraded', 'Add all upgraded', true) + btn('fgCsmClear', 'Clear')) +
            lightBox('<h2 style="margin:0 0 6px 0;font-size:16px;">Consumables</h2>' +
                actHead3('Act I') + cellGrid(act1 || none) +
                (allowedAct2 ? actHead3('Act II') + cellGrid(act2 || none) : '') + specialHtml) +
            '</div>' +
            // right column: materials
            '<div>' +
            colBtns(btn('fgAddOrb', fgUpgradeOrbOn() ? 'Disable Upgrade Orbs' : 'Enable Upgrade Orbs', true)) +
            lightBox('<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:8px;"><h2 style="margin:0;font-size:16px;">Materials</h2>' + btn('fgNewMat', 'Create new material') + '</div>' +
                (matRows || none)) +
            '</div>' +
            '</div>';

        wireBtn(main, 'fgNewMat', openMatPopup);
        wireBtn(main, 'fgAddOrb', fgToggleUpgradeOrb);
        const xp = main.querySelector('#fgXp');
        if (xp) xp.addEventListener('change', function () { fgChange(function () { fgStart().xp = Math.max(0, Math.round(+xp.value || 0)); }); });
        const shopSlots = main.querySelector('#fgShopSlots');
        if (shopSlots) shopSlots.addEventListener('change', function () { fgChange(function () { fgStart().shopExtraSlots = Math.max(0, Math.round(+shopSlots.value || 0)); }); });
        const featRerolls = main.querySelector('#fgFeatRerolls');
        if (featRerolls) featRerolls.addEventListener('change', function () { fgChange(function () { fgStart().featRerolls = Math.max(0, Math.round(+featRerolls.value || 0)); }); });
        const gold = main.querySelector('#fgGold');
        if (gold) gold.addEventListener('change', function () { fgChange(function () { fgStart().gold = Math.max(0, Math.round(+gold.value || 0)); }); });
        const initial = main.querySelector('#fgInitial');
        if (initial) initial.addEventListener('click', function () {
            if (typeof setInitialMaterials === 'function') fgChange(function () { setInitialMaterials(); });
            renderPartyCategory();
        });
        // consumable checkboxes: a family holds either its base or its upgraded version
        main.querySelectorAll('[data-fgcsm]').forEach(function (cb) {
            cb.addEventListener('change', function () {
                const id = cb.getAttribute('data-fgcsm');
                const base = id.replace(/_PLUS$/i, '');
                fgChange(function () {
                    if (cb.checked) setStartInv(id.replace(/_PLUS$/i, '') === id ? base + '_PLUS' : base, false);
                    setStartInv(id, cb.checked);
                });
                renderPartyCategory();
            });
        });
        const setFamilies = function (fn) {
            fgChange(function () { mainFams.forEach(function (base) { fn(base); }); });
            renderPartyCategory();
        };
        wireBtn(main, 'fgCsmAddBase', function () { setFamilies(function (base) { setStartInv(base, true); setStartInv(base + '_PLUS', false); }); });
        wireBtn(main, 'fgCsmAddUpgraded', function () { setFamilies(function (base) { setStartInv(base + '_PLUS', true); setStartInv(base, false); }); });
        wireBtn(main, 'fgCsmClear', function () { setFamilies(function (base) { setStartInv(base, false); setStartInv(base + '_PLUS', false); }); });
        main.querySelectorAll('[data-fgmat]').forEach(function (inp) {
            inp.addEventListener('change', function () {
                fgChange(function () { if (typeof setCantidadMaterialInicio === 'function') setCantidadMaterialInicio(inp.getAttribute('data-fgmat'), +inp.value); });
            });
        });
    }
    function wireBtn(root, id, fn) { const el = root.querySelector('#' + id); if (el) el.addEventListener('click', fn); }
    function renderActiveCategory() {
        const as = overlay.querySelector('#forgeActSel');
        if (as && typeof camp !== 'undefined' && camp && camp.meta) as.value = camp.meta.act || 'I';
        if (activeCat === 'weapons')
        renderLoadoutCategory();
    else if (activeCat === 'customfeats')
        renderCustomFeatsCategory();
    else if (activeCat === 'hero')
        renderHeroCategory();
    else if (activeCat === 'party')
        renderPartyCategory();
    else if (activeCat === 'shared')
        renderSharedCategory();
    else if (activeCat === 'itempool')
        renderItemPoolCategory();
    else if (activeCat === 'reserved')
        renderReservedItemsCategory();
    else if (activeCat === 'startinv')
        renderStartingInventoryCategory();
    else if (activeCat === 'armor')
        renderArmorCategory();
    else if (activeCat === 'trinkets')
        renderTrinketsCategory();
    else if (activeCat === 'weaponinv')
        renderWeaponInventoryCategory();
    else if (activeCat === 'enemies')
        renderEnemiesCategory(); }
    function renderAll() { }
    function setCat(cat) {
        activeCat = cat;
        overlay.querySelectorAll('[data-forgecat]').forEach(function (b) {
            const on = b.getAttribute('data-forgecat') === cat;
            b.style.background = on ? 'var(--torch)' : 'var(--panel)';
            b.style.color = on ? 'var(--ink)' : 'var(--text)';
            b.style.fontWeight = on ? '600' : '400';
        });
        const searchWrap = overlay.querySelector('#forgeSearchWrap');
        const list = overlay.querySelector('#forgeList');
        const editor = overlay.querySelector('#forgeEditor');
        if (cat === 'weapons') {
            if (searchWrap)
                searchWrap.style.display = 'none';
            if (list)
                list.style.display = 'none';
        }
        else if (cat === 'shared') {
            if (searchWrap)
                searchWrap.style.display = 'none';
            if (list)
                list.style.display = 'none';
            renderSharedCategory();
        }
        else if (cat === 'itempool') {
            if (searchWrap)
                searchWrap.style.display = 'none';
            if (list)
                list.style.display = 'none';
            if (editor)
                editor.innerHTML = '';
            renderItemPoolCategory();
        }
        else {
            if (searchWrap)
                searchWrap.style.display = 'none';
            if (list)
                list.innerHTML = '';
            if (editor)
                editor.innerHTML = '';
            renderActiveCategory();
        }
    }
    overlay.querySelectorAll('[data-forgecat]').forEach(function (b) {
        b.addEventListener('click', function () { setCat(b.getAttribute('data-forgecat')); });
    });
    // One delegated listener for every Edit button (weapon carousel, weapon inventory, trinkets).
    overlay.addEventListener('click', function (e) {
        const b = e.target.closest ? e.target.closest('[data-custedit]') : null;
        if (!b) return;
        const parts = b.getAttribute('data-custedit').split('|');
        const srcId = parts[0];
        let id;
        if (/^CUSTOM_/i.test(srcId)) id = srcId;
        else if (parts[1] === 'trinket') id = createCustomTrinket(srcId);
        else id = createCustomWeaponPart(parts[1], parts[2], srcId);
        if (/^CUSTOM_/i.test(srcId)) openWorkshopFor(id);
        else renderActiveCategory();
    });
    overlay.querySelector('#forgeSearch').addEventListener('input', function () { if (activeCat === 'weaponinv')
        renderList(); });
    overlay.querySelector('#forgeNew').addEventListener('click', function () { const c = { id: 'WEAPON_PART_NEW', name: 'New Part', name_en: 'New Part', class: 'Rune', slot: 'A', upgrade: false }; state.weaponParts.push(c); selected = c.id; persist(); renderAll(); });
    const modesel = document.getElementById('modesel');
    const btn = document.createElement('button');
    btn.textContent = typeof T === 'function' ? T('modeForge') : 'Forge';
    btn.id = 'forgeBtn';
    btn.setAttribute('data-forge', '1');
    btn.setAttribute('data-t', 'modeForge');
    if (modesel)
        modesel.appendChild(btn);
    const actSel = overlay.querySelector('#forgeActSel');
    if (actSel) {
        actSel.addEventListener('change', function () {
            const v = actSel.value;
            const apply = function () { if (typeof camp !== 'undefined' && camp && camp.meta) { camp.meta.act = v; camp.meta.requiresAct2 = (v !== 'I'); } };
            if (typeof cambio === 'function') cambio(apply); else apply();
            if (typeof pintarInicioPopup === 'function') { try { pintarInicioPopup(); } catch (e) {} }
            if (typeof renderRight === 'function') renderRight();
            renderActiveCategory();
        });
    }
    const topAddAll = overlay.querySelector('#forgeTopAddAll');
    if (topAddAll)
        topAddAll.addEventListener('click', function () { if (typeof addAllUpgradedGlobal === 'function')
            addAllUpgradedGlobal(); renderActiveCategory(); });
    const topManage = overlay.querySelector('#forgeTopManage');
    const topDefault = overlay.querySelector("#forgeTopDefaultStart");
    if (topDefault)
        topDefault.addEventListener("click", function () { forgeTopDefaultStartInv(); renderActiveCategory(); });
    if (topManage)
        topManage.addEventListener('click', function () { if (typeof abrirInicioPopup === 'function')
            abrirInicioPopup(); });
    const topClear = overlay.querySelector('#forgeTopClear');
    if (topClear)
        topClear.addEventListener('click', function () { clearAllStartInv(); renderActiveCategory(); });
    function placeForge() { var h = document.querySelector('header'); var top = h ? (h.getBoundingClientRect().bottom || h.offsetHeight || 0) : 0; overlay.style.top = top + 'px'; }
    function openForge(mode='forge') { window.__forgeOpen = true; placeForge(); overlay.style.display = 'block'; btn.classList.add('on'); document.querySelectorAll('#modesel [data-mode]').forEach(function (b) { b.classList.remove('on', b.dataset.mode !== mode); }); renderActiveCategory(); }
    function closeForge() { window.__forgeOpen = false; overlay.style.display = 'none'; btn.classList.remove('on'); document.querySelectorAll('#modesel [data-mode]').forEach(function (b) { b.classList.toggle('on', b.dataset.mode === mode); }); }
    try {
        if (typeof addStartItem === 'function') {
            const origAddStartItem = addStartItem;
            window.addStartItem = function (id) { const r = origAddStartItem.apply(this, arguments); setTimeout(function () { if (window.__forgeOpen && activeCat === 'itempool')
                renderActiveCategory(); }, 0); return r; };
        }
        if (typeof abrirInicioPopup === 'function') {
            const origAbrirInicioPopup = abrirInicioPopup;
            window.abrirInicioPopup = function () {
                const r = origAbrirInicioPopup.apply(this, arguments);
                setTimeout(function () {
                    const done = document.getElementById('iniDone');
                    if (done)
                        done.addEventListener('click', function () { setTimeout(function () { if (window.__forgeOpen && activeCat === 'itempool')
                            renderActiveCategory(); }, 0); });
                    if (window.__forgeOpen && activeCat === 'itempool')
                        renderActiveCategory();
                }, 0);
                return r;
            };
        }
    }
    catch (e) {
        console.warn('forge hooks', e);
    }
    btn.addEventListener('click', function () { if (overlay.style.display === 'block')
        closeForge();
    else
        openForge(); });
    // Workshop hooks: the same portrait lookup and the same full enemy editor as the Forge.
    window.__forgeEnemyPortrait = function (id) {
        let k = id;
        const cu = (camp && Array.isArray(camp.customEnemies)) ? camp.customEnemies.find(function (c) { return c.id === id; }) : null;
        if (cu && cu.base) k = cu.base;
        const _fi = _familyInfoOf(k);
        const famKey = (typeof ASSETS !== 'undefined' && ASSETS.enemyFamily) ? (ASSETS.enemyFamily[k] || ASSETS.enemyFamily[(_fi || {}).rep] || '') : '';
        return (typeof arte === 'function') ? arte('portraits', famKey) : '';
    };
    window.__forgeOpenEnemy = function (id) { openForgeCustomEnemy(id); };
    function _formatGameTextTop(t) { if (!t)
                return ''; let s = String(t); s = s.replace(/\*\*([^*\n]+?)\*\*/g, '<b>$1</b>'); s = s.replace('\uf5e3', '💧'); s = s.replace('\uf5e5', '💥'); s = s.replace('\uf5de', '➕'); s = s.replace('\uf5e1', '⚡'); s = s.replace('\uf5e8', '⭐'); s = s.replace('\uf5d0', '❤️'); s = s.replace('\uf5e4', '🔺'); s = s.replace(/<style=Term[^>]*>([\s\S]*?)<\/style>/gi, function (m, inner) { const txt = inner.replace(/<link=[^>]*>/g, '').replace(/<\/link>/g, ''); return '<span style="color:#e05a4f;font-weight:600">' + txt + '</span>'; }); s = s.replace(/<style=Term>/g, '').replace(/<\/style>/g, '').replace(/<link=[^>]*>/g, '').replace(/<\/link>/g, ''); s = s.replace(/<b>/g, '').replace(/<\/b>/g, ''); s = s.replace(/<(?!i|u|em)[^>]*>/g, ''); var _tr = /\b(Affliction|affliction|conditions|Afflicted|afflicted|condition|enfeebled|terrified|terrifies|underlays|Enfeeble|confused|enfeeble|stresses|underlay|weakness|Prepare|afflict|confuse|exposed|impeded|infects|negates|prepare|scarred|terrify|wounded|Charge|Expose|Shifts|doomed|expose|impede|infect|injury|shifts|shroud|slowed|stress|Focus|Reach|Shift|dazed|focus|scars|shift|speed|tests|Doom|Scar|Slow|daze|doom|scar|slow|test|XP)\b/gi; s = s.replace(_tr, '<span style="color:#e05a4f;font-weight:600">$&</span>'); s = s.replace(/Tactic\s*\d+\s*:/g, function (m) { return '<b>' + m + '</b>'; }); return s; }
    window.__forgeFormatText = function (t) { return _formatGameTextTop(t || ''); };
    window.__forgeAbilityPool = function () {
        const gd = window.DESCENTFORGE_EXTERNAL_GAME_DATA || window.BIGORNA_JOGO;
        if (!gd) return null;
        const src = gd.catalogo ? gd.catalogo : gd;
        const mons = src.monstros || [];
        const monName = function (m) { return m.name_en || m._name || m._id || ''; };
        const actByKey = {}, tacByKey = {}, defs = [], seenD = {};
        const actOut = [], tacOut = [];
        // every activation in the data file, with the monsters that use it (if any)
        Object.keys(src.ativacoes || {}).forEach(function (k) {
            const a = src.ativacoes[k];
            if (!a) return;
            const key = a._id || a.id || k;
            if (!actByKey[key]) { actByKey[key] = _structActED(a); actByKey[key].from = []; actOut.push(actByKey[key]); }
        });
        // activations: which monsters use each one
        mons.forEach(function (m) {
            (m.Activations || m.activations || []).forEach(function (r) {
                const a = _resolveExternalActivationED(r, gd);
                if (!a) return;
                const key = a._id || a.id || a._name;
                if (!actByKey[key]) { actByKey[key] = _structActED(a); actByKey[key].from = []; actOut.push(actByKey[key]); }
                if (actByKey[key].from.indexOf(monName(m)) < 0) actByKey[key].from.push(monName(m));
            });
        });
        // tactics and defenses
        mons.forEach(function (m) {
            (m.ManualActivations || m.manualActivations || []).forEach(function (r) {
                const a = _resolveExternalActivationED(r, gd);
                if (!a) return;
                const key = a._id || a.id || a._name;
                if (!tacByKey[key]) { tacByKey[key] = _structActED(a); tacByKey[key].from = []; tacOut.push(tacByKey[key]); }
                if (tacByKey[key].from.indexOf(monName(m)) < 0) tacByKey[key].from.push(monName(m));
            });
            if (m.defense_en) {
                if (!seenD[m.defense_en]) { seenD[m.defense_en] = { nome: '', text: m.defense_en, afterAttack: m.ShowDefenseAfterAttack === 1, from: [] }; defs.push(seenD[m.defense_en]); }
                if (seenD[m.defense_en].from.indexOf(monName(m)) < 0) seenD[m.defense_en].from.push(monName(m));
            }
        });
        actOut.forEach(function (a) { a.from = a.from.join(', '); });
        tacOut.forEach(function (a) { a.from = a.from.join(', '); });
        defs.forEach(function (d) { d.from = d.from.join(', '); });
        // activations that are still unnamed in the data fall back to the key
        return { activations: actOut, tactics: tacOut, defenses: defs };
    };

    window.__openForge = openForge;
    window.__setCat = setCat;
    window.addEventListener('resize', function () { if (overlay.style.display === 'block')
        placeForge(); });
  if (modesel) {
    modesel.addEventListener('click', function(e) { 
      const real = e.target.closest('[data-mode]');
      console.log('[forge.js] Mode click:', real?.dataset.mode);
      
      // Allow switching to flow mode even if forge overlay is open
      if (real && real.dataset.mode === 'flow') {
        closeForge(); // Close forge first, then let setMode handle the transition
      } else if (real) {
        closeForge(); 
      }
    });
  }
})();
// === DescentForge external game data (enemy) override ===
function _bitsED(mask, list) { const out = []; if (!mask || !list)
    return out; for (let i = 0; i < list.length; i++) {
    if (mask & (1 << i))
        out.push(list[i]);
} return out; }
function _traitNameED(v) { try {
    if (typeof TRAITS !== 'undefined' && TRAITS[v])
        return TRAITS[v];
}
catch (e) { } return v; }
function convertExternalEnemyED(c) {
    const tiers = Array.isArray(c.Tiers) ? c.Tiers : [];
    const first = tiers.length ? tiers[0] : {};
    const act = (typeof c._act === 'number') ? (c._act + 1) : (c.act || 1);
    const id = c._id || c.id || c.Id;
    // keep curated mech/theme from the embedded snapshot when available (bitmasks differ by game version)
    const orig = (typeof DATA !== 'undefined' && Array.isArray(DATA.enemies)) ? DATA.enemies.find(function (e) { return e && e.id === id; }) : null;
    return {
        id: id,
        name: c.name_en || c._name || c.name || id,
        name_en: c.name_en || c._name || '',
        type: c.Type || c.type || (orig && orig.type) || '',
        act: act || (orig && orig.act) || 1,
        size: (typeof c.Size === 'number') ? c.Size : ((orig && orig.size) || 0),
        mech: (orig && Array.isArray(orig.mech)) ? orig.mech.slice() : [],
        theme: (orig && Array.isArray(orig.theme)) ? orig.theme.slice() : [],
        named: !!c.IsNamed,
        villain: !!c.IsVillain,
        immune: _bitsED(c.ImmuneTo || 0, ['Dazed', 'Enfeebled', 'Afflicted', 'Slowed', 'Exposed', 'Doomed', 'Confused']),
        perQuest: c.PerQuest || c.perQuest || 0,
        hp: first.StartingHealth || 0,
        def: first.Defense || 0,
        atk: first.BaseAttack || 0,
        tiers: tiers.map(function (t) { return t.Tier; }),
        tierStats: (function () { const o = {}; tiers.forEach(function (t) { o[t.Tier] = { hp: t.StartingHealth, def: t.Defense, atk: t.BaseAttack }; }); return o; })(),
        custom: false,
        _external: true
    };
}
function applyExternalEnemyGameData(parsed) {
    try {
        window.DESCENTFORGE_EXTERNAL_GAME_DATA = parsed;
        const src = (parsed && parsed.catalogo) ? parsed.catalogo : parsed || {};
        const mons = Array.isArray(src.monstros) ? src.monstros : (Array.isArray(parsed && parsed.monstros) ? parsed.monstros : []);
        const conv = mons.map(convertExternalEnemyED).filter(function (e) { return e && e.id; });
        if (!conv.length)
            return false;
        updateExtEnemyDataStatus('External enemy data: ' + conv.length + ' loaded (button)');
        // keep custom enemies already in editor
        const custom = (window.DESCENTFORGE_EXTERNAL_GAME_DATA.enemies || []).filter(function (e) { return e && e.custom; });
        // Keep virtual/special base entries (like RANDOM_POOL) that external catalogs do not contain.
        window.DESCENTFORGE_EXTERNAL_GAME_DATA.enemies = custom.concat(conv);
        window.DESCENTFORGE_EXTERNAL_ENEMY_COUNT = conv.length;
        return true;
    }
    catch (err) {
        console.warn('external enemy game data apply failed', err);
        return false;
    }
}
function extractJsonED(text) {
    text = String(text || '').trim();
    try {
        return JSON.parse(text);
    }
    catch (e) { }
    const a = text.indexOf('{'), b = text.lastIndexOf('}');
    if (a >= 0 && b > a) {
        try {
            return JSON.parse(text.slice(a, b + 1));
        }
        catch (e) { }
    }
    return null;
}
function openExternalEnemyGameDataPicker() {
    const inp = document.createElement('input');
    inp.type = 'file';
    inp.accept = '.js,.json';
    inp.onchange = async function () {
        const f = inp.files && inp.files[0];
        if (!f)
            return;
        try {
            const txt = await f.text();
            const parsed = extractJsonED(txt);
            if (!parsed) {
                alert(translateForgeText('Could not parse file'));
                return;
            }
            const ok = applyExternalEnemyGameData(parsed);
            if (!ok) {
                alert(translateForgeText('No enemies found in file'));
                return;
            }
            if (typeof renderEnemiesCategory === 'function')
                renderEnemiesCategory();
            alert((forgeLanguage() === 'es' ? 'Cargados ' : 'Loaded ') + (window.DESCENTFORGE_EXTERNAL_ENEMY_COUNT || 0) + (forgeLanguage() === 'es' ? ' enemigos desde los datos del juego.' : ' enemies from game data.'));
        }
        catch (err) {
            alert(translateForgeText('Load failed:') + ' ' + (err && err.message ? err.message : err));
        }
    };
    inp.click();
}
function updateExtEnemyDataStatus(msg) { try {
    const el = document.getElementById('extEnemyDataStatus');
    if (el)
        el.textContent = msg;
}
catch (e) { } }
function tryAutoExternalEnemyGameData() {
    function applyAndReport(parsed, note) {
        if (!parsed)
            return false;
        const ok = applyExternalEnemyGameData(parsed);
        if (ok) {
            updateExtEnemyDataStatus('External enemy data: ' + (window.DESCENTFORGE_EXTERNAL_ENEMY_COUNT || 0) + ' loaded (' + note + ')');
            if (typeof renderEnemiesCategory === 'function')
                renderEnemiesCategory();
            return true;
        }
        updateExtEnemyDataStatus('External enemy data: parse found no enemies');
        return false;
    }
    // Already present?
    if (window.DESCENTFORGE_EXTERNAL_GAME_DATA) {
        applyAndReport(window.DESCENTFORGE_EXTERNAL_GAME_DATA, 'global');
        return;
    }
    if (window.BIGORNA_JOGO) {
        window.DESCENTFORGE_EXTERNAL_GAME_DATA = window.BIGORNA_JOGO;
        applyAndReport(window.BIGORNA_JOGO, 'global JS');
        return;
    }
    // Prefer injected script (works better under file://)
    try {
        const sc = document.createElement('script');
        sc.src = 'descentforge-game-data.js';
        sc.async = true;
        sc.onload = function () { try {
            const g = window.BIGORNA_JOGO || window.DESCENTFORGE_GAME_DATA;
            if (g) {
                window.DESCENTFORGE_EXTERNAL_GAME_DATA = g;
                applyAndReport(g, 'auto-loaded file');
            }
            else {
                updateExtEnemyDataStatus('External enemy data: file loaded but no game data global');
            }
        }
        catch (e) {
            updateExtEnemyDataStatus('External enemy data: error ' + (e && e.message ? e.message : e));
        } };
        sc.onerror = function () { updateExtEnemyDataStatus('External enemy data: no default file (use button to load)'); };
        document.head.appendChild(sc);
    }
    catch (e) {
        updateExtEnemyDataStatus('External enemy data: auto-load failed');
    }
    // fetch fallback (may be blocked on file://)
    try {
        fetch('descentforge-game-data.js').then(function (r) { if (!r.ok)
            throw new Error('HTTP ' + r.status); return r.text(); }).then(function (txt) {
            try {
                // if script tag didn't succeed, try JSON-ish parse
                if (!window.DESCENTFORGE_EXTERNAL_GAME_DATA) {
                    const parsed = extractJsonED ? extractJsonED(txt) : null;
                    if (parsed) {
                        window.DESCENTFORGE_EXTERNAL_GAME_DATA = parsed;
                        applyAndReport(parsed, 'fetch');
                    }
                }
            }
            catch (e) {
                console.warn(e);
            }
        }).catch(function () { });
    }
    catch (e) { }
}
try {
    setTimeout(tryAutoExternalEnemyGameData, 0);
}
catch (e) { }

