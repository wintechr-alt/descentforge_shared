// Minimal workshop.js for weapon parts catalog
window.DescentForgeWorkshop = {
  weaponParts: [],
  partData: {}, // Store full part data globally for access from all methods
  customParts: [], // Store user-created custom parts
  selectedPartForCopy: null, // Track which part is selected for copying
  
  init: function() {
    console.log("[Workshop] Initializing...");
    if (!window.DescentForgeWorkshop._retryCount) window.DescentForgeWorkshop._retryCount = 0;
    
    // Get PART_EFFECTS from window or local variable
    const partsObj = window.PART_EFFECTS || (typeof PART_EFFECTS !== "undefined" ? PART_EFFECTS : {});
    
    if (!partsObj || Object.keys(partsObj).length === 0) {
      console.log("[Workshop] Parts not ready, retrying...");
      if (window.DescentForgeWorkshop._retryCount < 3) {
        window.DescentForgeWorkshop._retryCount++;
        setTimeout(() => this.init(), 150);
        return;
      } else {
        console.warn("[Workshop] Parts still not ready after retries, showing fallback");
        // Use empty data for fallback
        const partsObj = {};
      }
    } else {
      window.DescentForgeWorkshop._retryCount = 0;
      // Store the full PART_EFFECTS data globally so it's accessible from all methods
      this.partData = partsObj;
      console.log("[Workshop] Loaded " + Object.keys(partsObj).length + " parts");
    }
    
    // Always populate weaponParts with what we have (even if empty for fallback)
    this.weaponParts = Object.keys(this.partData);
    
    // Load custom parts from localStorage
    const savedCustoms = window.DescentForgeWorkshop._getSavedCustomParts();
    if (savedCustoms) {
      this.customParts = savedCustoms;
      console.log("[Workshop] Loaded " + this.customParts.length + " custom parts");
    }
    
    // Add "custom" category support - show all non-copy parts
    const customIds = this.customParts.map(cp => cp.id);
    if (this.weaponParts.length > 0) {
      // Remove any existing custom entries that aren't in our data
      this.weaponParts = this.weaponParts.filter(pId => !customIds.includes(pId));
    } else {
      this.weaponParts = customIds;
    }
    
    // Always display all parts by default on init
    this.currentCategory = 'all';
    this.showWeaponParts();
  },
  
  _getSavedCustomParts: function() {
    try {
      const saved = localStorage.getItem('descentforge_custom_parts');
      if (saved) {
        return JSON.parse(saved);
      }
    } catch (e) {
      console.warn('[Workshop] Failed to load custom parts from localStorage:', e);
    }
    return null;
  },
  
  _saveCustomParts: function() {
    try {
      localStorage.setItem('descentforge_custom_parts', JSON.stringify(this.customParts));
      console.log('[Workshop] Saved ' + this.customParts.length + ' custom parts');
    } catch (e) {
      console.warn('[Workshop] Failed to save custom parts:', e);
    }
  },
  
  deleteCustomPart: function(partId) {
    const index = this.customParts.findIndex(cp => cp.id === partId);
    if (index !== -1) {
      this.customParts.splice(index, 1);
      this._saveCustomParts();
      console.log('[Workshop] Deleted custom part:', partId);
      return true;
    }
    return false;
  },

  editPart: function(partId, name, flavorText, damage, effect) {
    if (!this.partData[partId]) {
      console.warn('[Workshop] Cannot edit - part not found in data');
      return false;
    }
    
    // Check quota (max 10 custom parts)
    if (this.customParts.length >= 10) {
      alert('You can only create up to 10 custom weapon parts. Delete some first!');
      return false;
    }
    
    const original = this.partData[partId];
    let displayName = name || 'Copy of ' + (original.name || partId);
    let flavorTextBase = effect ? effect : '';
    let damageValue = damage || '';
    
    // Check for duplicates and add counter
    const existingCopies = this.customParts.filter(cp => {
      const nameLower = cp.name ? cp.name.toLowerCase() : '';
      return nameLower.startsWith('copy of ' + original.name.toLowerCase());
    });
    
    if (existingCopies.length > 0) {
      let counter = existingCopies.length;
      displayName = (name || 'Copy of ' + (original.name || partId)) + ' #' + (counter + 1);
    }
    
    // Create the copy with a unique ID
    const copyId = partId + '_copy_' + Math.floor(Math.random() * 10000);
    
    this.customParts.push({
      id: copyId,
      name: displayName,
      flavorText: flavorTextBase || '',
      damage: damageValue || '',
      effect: effect || original.effect || ''
    });
    
    // Save to localStorage
    this._saveCustomParts();
    
    console.log('[Workshop] Created editable copy:', copyId);
    
    // Refresh the UI
    this.showWeaponParts();
    
    return true;
  },

  showEditModal: function(part, partId) {
    // Reuse existing selectPart highlighting to focus on this card
    const card = document.querySelector(`[data-id="${partId}"]`);
    if (card) {
      card.scrollIntoView({ behavior: 'smooth', block: 'center' });
      card.style.borderColor = '#4a9';
      setTimeout(() => {
        card.style.borderColor = this.currentCategory !== 'custom' ? '#ccc' : '#285';
      }, 300);
      
      // Open edit form - prompt for each property
      const namePrompt = prompt('Edit Custom Part Name:\n\n' + part.name, part.name || '');
      if (namePrompt && namePrompt.trim()) {
        this.customParts = this.customParts.map(cp => 
          cp.id === partId ? { ...cp, name: namePrompt.trim() } : cp
        );
      }
      
      const flavorPrompt = prompt('Edit Custom Part Flavor Text:\n\n' + part.flavorText, part.flavorText || '');
      if (flavorPrompt && flavorPrompt.trim()) {
        this.customParts = this.customParts.map(cp => 
          cp.id === partId ? { ...cp, flavorText: flavorPrompt.trim() } : cp
        );
      }
      
      const damagePrompt = prompt('Edit Custom Part Damage Value:\n\n' + part.damage, part.damage || '');
      if (damagePrompt && damagePrompt.trim()) {
        this.customParts = this.customParts.map(cp => 
          cp.id === partId ? { ...cp, damage: damagePrompt.trim() } : cp
        );
      }
      
      const effectPrompt = prompt('Edit Custom Part Effect/Description:\n\n' + part.effect, part.effect || '');
      if (effectPrompt && effectPrompt.trim()) {
        this.customParts = this.customParts.map(cp => 
          cp.id === partId ? { ...cp, effect: effectPrompt.trim() } : cp
        );
      }
      
      // Save changes to localStorage
      this._saveCustomParts();
    }
  },
  
  // Get the category for a weapon part based on its ID
  getPartCategory: function(partId) {
    // Map weapon part IDs to categories
    const categoryMap = {
      // Sword category
      'sword': 'swords',
      'sword_basic': 'swords',
      'sword_': 'swords',
      'sword_1': 'swords',
      'sword_2': 'swords',
      'sword_3': 'swords',
      'sword_4': 'swords',
      'sword_5': 'swords',
      'sword_ancestral': 'swords',
      // Warhammer category
      'warhammer': 'warhammers',
      'warbell': 'warhammers',
      'warbell_': 'warhammers',
      'warhammer_': 'warhammers',
      'warhammer_1': 'warhammers',
      'warhammer_2': 'warhammers',
      'warhammer_3': 'warhammers',
      'warhammer_4': 'warhammers',
      'warhammer_5': 'warhammers',
      // Staff category
      'staff': 'staffs',
      'staff_': 'staffs',
      'staff_1': 'staffs',
      'staff_2': 'staffs',
      'staff_3': 'staffs',
      'staff_4': 'staffs',
      'staff_5': 'staffs',
      // Wand category
      'wand': 'wands',
      'wand_': 'wands',
      'wand_1': 'wands',
      'wand_2': 'wands',
      'wand_3': 'wands',
      'wand_4': 'wands',
      // Dual blades category
      'dualblades': 'dualblades',
      'dualblades_': 'dualblades',
      'dualblades_1': 'dualblades',
      'dualblades_2': 'dualblades',
      'dualblades_3': 'dualblades',
      'dualblades_4': 'dualblades',
      'dualblades_5': 'dualblades',
      // Bow category
      'bow': 'bows',
      'bow_': 'bows',
      'bow_1': 'bows',
      'bow_2': 'bows',
      'bow_3': 'bows',
      'bow_4': 'bows',
      'bow_5': 'bows',
      // Crossbow category
      'crossbow': 'crossbows',
      'crossbow_': 'crossbows',
      'crossbow_1': 'crossbows',
      'crossbow_2': 'crossbows',
      'crossbow_3': 'crossbows',
      'crossbow_4': 'crossbows',
      'crossbow_5': 'crossbows',
      // Gauntlet category
      'gauntlet': 'gauntlets',
      'gauntlet_': 'gauntlets',
      'gauntlet_1': 'gauntlets',
      'gauntlet_2': 'gauntlets',
      'gauntlet_3': 'gauntlets',
      'gauntlet_4': 'gauntlets',
      // Spear category
      'spear': 'spears',
      'spear_': 'spears',
      'spear_1': 'spears',
      'spear_2': 'spears',
      'spear_3': 'spears',
      'spear_4': 'spears',
      // Hammer category
      'hammer': 'hammers',
      'hammer_': 'hammers',
      'hammer_1': 'hammers',
      'hammer_2': 'hammers',
      'hammer_3': 'hammers',
      'hammer_4': 'hammers',
      // Knives category
      'knives': 'knives',
      'knives_': 'knives',
      'knives_1': 'knives',
      'knives_2': 'knives',
      'knives_3': 'knives',
      'knives_4': 'knives',
      // Additional weapon types from the forge data
      'a_bow': 'bows',
      'a_crossbow': 'crossbows',
      'a_dual_blades': 'dualblades',
      'a_gauntlet': 'gauntlets',
      'a_hammer': 'hammers',
      'a_knives': 'knives',
      'a_sword': 'swords',
      'a_spear': 'spears',
      'a_staff': 'staffs',
      'a_wand': 'wands',
      'a_warbell': 'warhammers',
      'a_warhammer': 'warhammers',
    };
    
    // Check exact match first, then prefix match
    if (categoryMap[partId]) {
      return categoryMap[partId];
    }
    
    // Try prefix matching (part IDs like "sword_1", "warhammer_2")
    for (const [prefix, cat] of Object.entries(categoryMap)) {
      if (partId.startsWith(prefix.replace(/_/g, ''))) {
        return cat;
      }
    }
    
    return 'all';
  },
  
  // Get the display name for a category
  getCategoryName: function(category) {
    const names = {
      'all': 'All Weapons',
      'swords': 'Swords',
      'warhammers': 'Warhammers',
      'staffs': 'Staves',
      'wands': 'Wands',
      'dualblades': 'Dual Blades',
      'bows': 'Bows',
      'crossbows': 'Crossbows',
      'gauntlets': 'Gauntlets',
      'spears': 'Spears',
      'hammers': 'Hammers',
      'knives': 'Knives',
      'throwingknives': 'Throwing Knives',
      'tier-a': 'Tier A',
      'tier-b': 'Tier B',
      'tier-c': 'Tier C',
      'custom': 'Custom Weapons',
    };
    return names[category] || category;
  },
  
  // Set the current category and re-render
  setCategory: function(category) {
    this.currentCategory = category;
    this.showWeaponParts();
  },
  
  showWeaponParts: function() {
    const main = document.getElementById("workshopMainContent");
    if (!main) return;
    
    // Use the globally stored partData instead of local 'parts' variable
    const effectsObj = this.partData || {};
    
    // Determine which parts to show based on current category
    let partsToShow = this.weaponParts;
    if (this.currentCategory !== 'all') {
      partsToShow = this.weaponParts.filter(pId => this.getPartCategory(pId) === this.currentCategory);
    }
    
    // Category filter buttons HTML - include "Custom" button
    const categories = ['all', 'swords', 'warhammers', 'staffs', 'wands', 
                        'dualblades', 'bows', 'crossbows', 'gauntlets', 
                        'spears', 'hammers', 'knives', 'throwingknives',
                        'tier-a', 'tier-b', 'tier-c', 'custom'];
    
    const categoryButtons = categories.map(cat => {
      const isActive = cat === this.currentCategory;
      const name = this.getCategoryName(cat);
      return '<button class="' + (isActive ? 'active' : '') + 
        '" style="margin:2px 4px;padding:6px 12px;border:1px solid ' + (isActive ? 'var(--edge)' : 'var(--panel)') + 
        ';background:' + (isActive ? 'var(--torch)' : 'var(--panel)') + 
        ';color:' + (isActive ? 'var(--ink)' : 'var(--text)') + 
        ';border-radius:4px;cursor:pointer;font-size:12px;"' +
        ' onclick="window.DescentForgeWorkshop.setCategory(\'' + cat + '\')">' + name + '</button>';
    }).join('');
    
    main.innerHTML = "<h2>Weapon Parts Catalog</h2>" + categoryButtons;
    
    if (partsToShow.length > 0) {
      main.innerHTML += '<div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(140px,1fr));gap:12px;margin-top:8px;">';
      this.weaponParts.forEach((pId) => {
        // Only show parts matching current category - arrow function preserves 'this' context
        if (this.getPartCategory(pId) !== this.currentCategory && this.currentCategory !== 'all') return;
        
        // Get the flavor text from PART_EFFECTS using this part ID
        const effects = effectsObj[pId] || "";
        
        // Check if this is a custom part (ends with _copy_)
        const isCustom = pId.includes('_copy_');
        
        if (isCustom) {
          // Custom part: no image, EDIT button instead of COPY
          main.innerHTML += '<div style="border:1px solid #ccc;border-radius:6px;padding:8px;background:#fff;cursor:pointer;text-align:center;height:200px;display:flex;flex-direction:column;justify-content:center;"' +
            ' onclick="window.DescentForgeWorkshop.selectPart(this)" data-id="' + pId + '" data-category="' + this.currentCategory + '">';
          main.innerHTML += '<div style="height:120px;background:#fff200;border-color:#dcb;color:#654;font-size:11px;text-align:center;padding:12px 8px;border-radius:4px;margin-bottom:8px;">(custom)</div>';
          main.innerHTML += '<strong style="font-size:11px;color:#333;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;max-width:100%;">' + pId + '</strong>';
          main.innerHTML += '<button style="margin:4px auto;width:50%;height:22px;background:#666;color:#fff;border:none;padding:3px 8px;font-size:10px;border-radius:3px;cursor:pointer;margin-top:4px;">EDIT</button>';
       main.innerHTML += '</div>'; // Close the weapon-parts grid
        } else {
          // Base part: compact layout with COPY button and image
          let imgPath = '../img/weapon/' + pId + '.png';
          
          main.innerHTML += '<div style="border:1px solid #ccc;border-radius:6px;padding:8px;background:#fff;cursor:pointer;text-align:center;height:200px;display:flex;flex-direction:column;justify-content:center;"' +
            ' onclick="window.DescentForgeWorkshop.selectPart(this)" data-id="' + pId + '" data-category="' + this.currentCategory + '">';
          main.innerHTML += '<button style="margin:4px auto;width:30%;height:22px;background:#666;color:#fff;border:none;padding:2px 6px;font-size:10px;border-radius:3px;cursor:pointer;">COPY</button>';
          main.innerHTML += '<div style="display:flex;align-items:center;justify-content:center;height:164px;margin-top:4px;">';
          main.innerHTML += '<img src="' + imgPath + '" style="width:100%;height:132px;object-fit:contain;background:#eee;border-radius:4px;padding:4px;" onerror="this.style.display=\'none\'; this.nextElementSibling.style.display=\'block\';" alt="' + pId + '">' +
            '<div style="display:none;height:132px;background:#f5f5f5;border-radius:4px;padding:4px;margin-top:4px;">No image</div>';
          main.innerHTML += '</div>';
          main.innerHTML += '<strong style="font-size:11px;color:#333;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;max-width:100%;">' + pId + '</strong>';
          
          // Display flavor text preview (only for base parts)
          if (effects && effects.length > 0) {
            const shortText = effects.substring(0, 60) + (effects.length > 60 ? '...' : '');
            main.innerHTML += '<div style="font-size:9px;color:#888;margin-top:4px;padding:2px 0 0 0;background:#f5f5f5;border-radius:3px;line-height:1.4;max-height:64px;overflow:hidden;">' + shortText.replace(/</g, '&lt;').replace(/>/g, '&gt;') + '</div>';
          } else {
            main.innerHTML += '<div style="font-size:9px;color:#aaa;margin-top:2px;padding:2px 0 0 0;background:#fafafa;border-radius:3px;line-height:1.4;">(no desc)</div>';
          }
          
          main.innerHTML += '</div>';
        }
       }); // Close the weaponParts.forEach() loop
        
      main.innerHTML += '</div>';
    } else {
      main.innerHTML += '<p style="padding:20px;text-align:center;color:#666;">No weapon parts available</p>';
    }
  },
  
  selectPart: function(card) {
    // Show detailed information when part is selected
    const pId = card.getAttribute('data-id') || '';
    // Use the globally stored partData instead of local 'parts' variable
    const effectsObj = this.partData || {};
    const effects = effectsObj[pId] || "";
    
    const text = (pId.replace(/_/g, ' ') || '') + ': ' + (effects || '');
    console.log("[Workshop] Selected:", text);
    
    // Visual feedback - highlight the card
    card.style.borderColor = '#4a9';
    setTimeout(() => {
      card.style.borderColor = '#ccc';
    }, 300);
  }
};
