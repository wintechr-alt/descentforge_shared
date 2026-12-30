using System.Collections.Generic;

namespace DescentForge;

public static class ObjetivosAuto
{
	public static readonly Dictionary<string, string> Formas = new Dictionary<string, string>
	{
		["brew_cauldron"] = "objeto",
		["collect_keys"] = "llaves",
		["counter_at_least"] = "contador",
		["defeat_all"] = "todos",
		["defeat_all_before_rounds"] = "todos",
		["defeat_boss"] = "jefe",
		["defeat_boss_alone"] = "grupo",
		["defeat_group"] = "grupo",
		["defeat_groups"] = "grupos",
		["defeat_half"] = "mitad",
		["defeat_last_standing"] = "todos",
		["defeat_n"] = "cuenta",
		["defeat_n_group"] = "cuenta",
		["defeat_no_revive"] = "todos",
		["defeat_summoner"] = "jefe",
		["discover_secret"] = "objeto",
		["draw_well"] = "objeto",
		["expose_boss"] = "expuesto",
		["extinguish_fires"] = "apagados",
		["open_all_chests"] = "cofres",
		["open_chest"] = "objeto",
		["open_door"] = "objeto",
		["open_vault"] = "objeto",
		["read_lectern"] = "objeto",
		["reduce_hp"] = "salud",
		["ring_bell"] = "objeto",
		["ritual_stop"] = "rito",
		["search_shelves"] = "tipo_n",
		["survive_darkness"] = "rondas",
		["survive_fire"] = "rondas",
		["survive_no_death"] = "rondas",
		["survive_outnumbered"] = "rondas",
		["survive_rounds"] = "rondas",
		["survive_until_help"] = "rondas",
		["use_n_objects"] = "objetos_n",
		["use_object"] = "objeto",
		["use_shrine"] = "objeto",
		["var_reaches"] = "variable"
	};

	public static bool LoJuzgaElMod(string id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return Formas.ContainsKey(id);
		}
		return false;
	}

	public static string Forma(string id)
	{
		if (id == null || !Formas.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}
}
