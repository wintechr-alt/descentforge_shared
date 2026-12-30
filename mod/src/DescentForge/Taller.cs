using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FFG.Core;
using FFG.D3;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace DescentForge;

public static class Taller
{
	private static readonly Dictionary<string, EnemyModel> _puestos = new Dictionary<string, EnemyModel>(StringComparer.OrdinalIgnoreCase);

	private static readonly string[] MECANICOS = new string[11]
	{
		"Melee", "Ranged", "Striker", "Tank", "Support", "Debuffer", "Fast", "Slow", "Flying", "Huge",
		"Small"
	};

	private static readonly string[] TEMATICOS = new string[23]
	{
		"Intelligent", "Creature", "Undead", "Dragonkind", "Uthuk", "Otherworldly", "Construct", "Wild", "Fire", "Cold",
		"Civilized", "Subterranean", "Water", "MagicUser", "Raider", "Mercenary", "Stealthy", "Incorporeal", "Humanoid", "UndeadFaction",
		"UthukFaction", "DragonFaction", "BaronialFaction"
	};

	private static readonly Dictionary<string, string> _baseDe = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _conLogica = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static bool EsPropio(string id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return _puestos.ContainsKey(id);
		}
		return false;
	}

	public static void EnlazarLogica()
	{
		if (_baseDe.Count == 0 || _conLogica.Count == _baseDe.Count || !SingletonBehaviour<GameController>.IsInitialized)
		{
			return;
		}
		Dictionary<int, ModelsGameLogic> modelLogicMap = SingletonBehaviour<GameController>.Instance.ModelLogicMap;
		if (modelLogicMap == null)
		{
			return;
		}
		foreach (KeyValuePair<string, string> item in _baseDe)
		{
			if (!_conLogica.Contains(item.Key))
			{
				int hashCode = item.Key.GetHashCode();
				ModelsGameLogic value2;
				if (modelLogicMap.TryGetValue(hashCode, out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null)
				{
					_conLogica.Add(item.Key);
				}
				else if (modelLogicMap.TryGetValue(item.Value.GetHashCode(), out value2) && !((UnityEngine.Object)(object)value2 == (UnityEngine.Object)null))
				{
					modelLogicMap[hashCode] = value2;
					_conLogica.Add(item.Key);
					Bootstrap.Log("taller: «" + item.Key + "» usa la lógica de " + item.Value + " (activación, derrota y reacciones)");
				}
			}
		}
	}

	public static void Registrar(Dmap m)
	{
		List<JObject> list = m?.Propio?.Enemigos;
		if (list == null || list.Count == 0)
		{
			return;
		}
		int num = 0;
		foreach (JObject item in list)
		{
			try
			{
				if (item != null && RegistrarMonstruo(item))
				{
					num++;
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("taller: el monstruo «" + (string)((item != null) ? item["id"] : null) + "» no se pudo registrar: " + ex.Message);
			}
		}
		if (num > 0)
		{
			Terminos.Confirmar();
		}
		Bootstrap.Log($"taller: {num} de {list.Count} monstruo(s) propio(s) registrados");
	}

	public static void Olvidar()
	{
		if (_puestos.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<string, EnemyModel> puesto in _puestos)
		{
			foreach (IDictionary item in Colecciones())
			{
				try
				{
					if (item.Contains(puesto.Key) && item[puesto.Key] == puesto.Value)
					{
						item.Remove(puesto.Key);
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("taller: retirando «" + puesto.Key + "»: " + ex.Message);
				}
			}
			try
			{
				if ((UnityEngine.Object)(object)puesto.Value != (UnityEngine.Object)null)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)puesto.Value);
				}
			}
			catch
			{
			}
		}
		Bootstrap.Log($"taller: {_puestos.Count} monstruo(s) propio(s) retirados de la colección del juego");
		try
		{
			if (SingletonBehaviour<GameController>.IsInitialized)
			{
				Dictionary<int, ModelsGameLogic> modelLogicMap = SingletonBehaviour<GameController>.Instance.ModelLogicMap;
				foreach (string item2 in _conLogica)
				{
					modelLogicMap?.Remove(item2.GetHashCode());
				}
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("taller: soltando las lógicas: " + ex2.Message);
		}
		_conLogica.Clear();
		_baseDe.Clear();
		_puestos.Clear();
	}

	private static IEnumerable<IDictionary> Colecciones()
	{
		string[] array = new string[2] { "s_allEnemies", "s_ownedEnemies" };
		foreach (string text in array)
		{
			IDictionary dictionary = null;
			try
			{
				dictionary = typeof(UserCollectionManager).GetField(text, BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as IDictionary;
			}
			catch (Exception ex)
			{
				Bootstrap.Log("taller: no llego a " + text + ": " + ex.Message);
			}
			if (dictionary != null)
			{
				yield return dictionary;
			}
			else
			{
				Bootstrap.Log("taller: la colección del juego ya no tiene «" + text + "»");
			}
		}
	}

	private static FieldInfo Campo(Type t, string nombre)
	{
		while (t != null)
		{
			FieldInfo field = t.GetField(nombre, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field;
			}
			t = t.BaseType;
		}
		return null;
	}

	private static int Mascara(JToken lista, string[] nombres)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		foreach (JToken x in (JArray)(((object)((lista is JArray) ? lista : null)) ?? ((object)new JArray())))
		{
			int num2 = Array.FindIndex(nombres, (string n) => string.Equals(n, (string)x, StringComparison.OrdinalIgnoreCase));
			if (num2 >= 0)
			{
				num |= 1 << num2;
			}
		}
		return num;
	}

	private static bool RegistrarMonstruo(JObject j)
	{
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_032e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Invalid comparison between Unknown and I4
		//IL_0410: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_045e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Expected Obj, but got Unknown
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0502: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_050e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0513: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		string text = (string)j["id"];
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (_puestos.ContainsKey(text))
		{
			return false;
		}
		EnemyModel val = null;
		try
		{
			val = UserCollectionManager.GetEnemy(text, false);
		}
		catch
		{
		}
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			Bootstrap.Log("taller: «" + text + "» ya es un enemigo del juego; un monstruo propio necesita un id nuevo");
			return false;
		}
		EnemyModel val2 = null;
		try
		{
			val2 = UserCollectionManager.GetEnemy((string)j["base"], false);
		}
		catch
		{
		}
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			Bootstrap.Log("taller: «" + text + "»: su enemigo de base «" + (string)j["base"] + "» no existe en el juego");
			return false;
		}
		EnemyModel val3 = ScriptableObject.CreateInstance<EnemyModel>();
		((UnityEngine.Object)val3).name = "DescentForge_" + text;
		FieldInfo fieldInfo = Campo(typeof(EnemyModel), "_id");
		if (fieldInfo == null)
		{
			Bootstrap.Log("taller: el modelo de enemigo ya no tiene «_id»");
			return false;
		}
		fieldInfo.SetValue(val3, text);
		Campo(typeof(EnemyModel), "_act")?.SetValue(val3, ((ModelBase)val2).Act);
		string text2 = ((string)j["name"]) ?? text;
		val3.KeyNameSingular = Terminos.Clave("TALLER_SING_" + text, text2) ?? val2.KeyNameSingular;
		val3.KeyNamePlural = Terminos.Clave("TALLER_PLUR_" + text, ((string)j["plural"]) ?? text2) ?? val2.KeyNamePlural;
		string text3 = (string)j["description"];
		val3.KeyNameDescription = (string.IsNullOrWhiteSpace(text3) ? val2.KeyNameDescription : Terminos.Clave("TALLER_DESC_" + text, text3));
		val3.IsNamed = ((bool?)j["named"]) ?? val2.IsNamed;
		val3.IsVillain = ((bool?)j["villain"]) ?? val2.IsVillain;
		val3.MechanicalTraits = (EnemyMechanicalTraits)((j["mechanical"] is JArray) ? Mascara(j["mechanical"], MECANICOS) : ((int)val2.MechanicalTraits));
		val3.ThemeTraits = (EnemyThemeTraits)((j["theme"] is JArray) ? Mascara(j["theme"], TEMATICOS) : ((int)val2.ThemeTraits));
		val3.StrengthsValue = ((int?)j["strength"]) ?? val2.StrengthsValue;
		JToken val4 = j["weaknesses"];
		JArray val5 = (JArray)(object)((val4 is JArray) ? val4 : null);
		if (val5 != null)
		{
			List<AppliedDamageTrait> list = new List<AppliedDamageTrait>();
			foreach (JToken item2 in val5)
			{
				if (Enum.TryParse<DamageTraits>((string)item2[(object)"damage"], true, out DamageTraits result) && (int)result != 13)
				{
					AppliedDamageTrait item = new AppliedDamageTrait((EnemyTraitType)((!((string)item2[(object)"kind"] == "resist")) ? 1 : (-1)), result);
					string text4 = (string)item2[(object)"when"];
					item.TraitIs = (EnemyTraitActive)((text4 == "hard") ? 2 : ((text4 == "off") ? 1 : 0));
					list.Add(item);
				}
			}
			val3.WeaknessesAndResistances = list.ToArray();
		}
		else
		{
			val3.WeaknessesAndResistances = val2.WeaknessesAndResistances;
		}
		List<EnemyTier> list2 = new List<EnemyTier>();
		JToken val6 = j["tiers"];
		foreach (JToken item3 in (JArray)(((object)((val6 is JArray) ? val6 : null)) ?? ((object)new JArray())))
		{
			list2.Add(new EnemyTier
			{
				Tier = (((int?)item3[(object)"tier"]) ?? 1),
				StartingHealth = Math.Max(1, ((int?)item3[(object)"health"]) ?? 10),
				Defense = Math.Max(0, ((int?)item3[(object)"defense"]) ?? 1),
				BaseAttack = Math.Max(0, ((int?)item3[(object)"attack"]) ?? 1)
			});
		}
		val3.Tiers = ((list2.Count > 0) ? list2.ToArray() : (val2.Tiers ?? new EnemyTier[0]));
		val3.Type = val2.Type;
		val3.Size = val2.Size;
		val3.ImmuneTo = val2.ImmuneTo;
		val3.DefensiveKey = val2.DefensiveKey;
		val3.ShowDefenseAfterAttack = val2.ShowDefenseAfterAttack;
		val3.Activations = val2.Activations;
		val3.ManualActivations = val2.ManualActivations;
		val3.NoPlasticID = val2.NoPlasticID;
		val3.IsBossTexture = val2.IsBossTexture;
		val3.IsBossTabOverride = val2.IsBossTabOverride;
		val3.BossTabOverride = val2.BossTabOverride;
		val3.IsRandomEligible = false;
		val3.RandSpawnBlockedByDefault = true;
		val3.IsRandomSpecial = false;
		val3.IsLimitiedSpawn = false;
		val3.SpawnCountPerQuest = val2.SpawnCountPerQuest;
		string[] array = new string[5] { "SpawnSound", "AttackSound", "DefendSound", "DefeatSound", "DefaultLoot" };
		foreach (string text5 in array)
		{
			try
			{
				FieldInfo field = typeof(EnemyModel).GetField(text5);
				if (field != null)
				{
					field.SetValue(val3, field.GetValue(val2));
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("taller: copiando " + text5 + ": " + ex.Message);
			}
		}
		val3.DataAssetBundleName = val2.DataAssetBundleName;
		val3.TextureTabAssetPath = val2.TextureTabAssetPath;
		val3.TextureTabBossAssetPath = val2.TextureTabBossAssetPath;
		val3.AnimatedPrefabAssetPath = val2.AnimatedPrefabAssetPath;
		val3.AnimatedBossPrefabAssetPath = val2.AnimatedBossPrefabAssetPath;
		val3.PlasticPrefabAssetPath = val2.PlasticPrefabAssetPath;
		val3.PreviewPrefabAssetPath = val2.PreviewPrefabAssetPath;
		val3.MaterialAssetPath = val2.MaterialAssetPath;
		val3.LogicAssetPath = val2.LogicAssetPath;
		int num = 0;
		foreach (IDictionary item4 in Colecciones())
		{
			item4[text] = val3;
			num++;
		}
		if (num == 0)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)val3);
			return false;
		}
		_puestos[text] = val3;
		_baseDe[text] = ((ModelBase)val2).Id;
		Bootstrap.Log("taller: monstruo propio «" + text2 + "» (" + text + ") sobre " + ((ModelBase)val2).Id + ": " + $"{val3.Tiers.Length} nivel(es)");
		return true;
	}
}
