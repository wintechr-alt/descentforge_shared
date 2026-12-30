using System;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.D3;
using FFG.D3.UI;
using NodeCanvas.Framework;
using UnityEngine;

namespace DescentForge;

public static class Botin
{
	private static readonly List<InventoryChange> _ultimoCambio = new List<InventoryChange>();

	private static readonly List<string> _reserva = new List<string>();

	public static void EnseñarCartel()
	{
		if (_ultimoCambio.Count == 0)
		{
			return;
		}
		try
		{
			UIInventoryChangedCallout inventoryChangedCallout = SingletonBehaviour<UIGame>.Instance.InventoryChangedCallout;
			if ((UnityEngine.Object)(object)inventoryChangedCallout == (UnityEngine.Object)null)
			{
				Bootstrap.Log("no hay cartel de inventario en esta pantalla");
				return;
			}
			inventoryChangedCallout.SyncTo(_ultimoCambio.ToArray(), (InventoryChange[])null);
			((Component)inventoryChangedCallout).gameObject.SetActive(true);
			Bootstrap.Log($"cartel del botín: {_ultimoCambio.Count} cosa(s)");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("cartel del botín: " + ex.Message);
		}
	}

	public static void CerrarCartel()
	{
		if (_ultimoCambio.Count == 0)
		{
			return;
		}
		_ultimoCambio.Clear();
		try
		{
			UIInventoryChangedCallout inventoryChangedCallout = SingletonBehaviour<UIGame>.Instance.InventoryChangedCallout;
			if (inventoryChangedCallout != null)
			{
				inventoryChangedCallout.CloseCallout();
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("cerrando el cartel: " + ex.Message);
		}
	}

	public static void Contar(string titulo, string texto, Action<string, string, Action> cuadro)
	{
		EnseñarCartel();
		bool cerrado = false;
		Action action = () =>
		{
			if (!cerrado)
			{
				cerrado = true;
				CerrarCartel();
			}
		};
		try
		{
			cuadro(titulo, texto, action);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("contando el botín: " + ex.Message);
			action();
		}
	}

	public static void Apuntar(IItemDetails cosa, int cuantas)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected Obj, but got Unknown
		if (cosa != null && cuantas > 0)
		{
			_ultimoCambio.Add(new InventoryChange(cosa, cuantas));
		}
	}

	public static string Repartir(Dmap.Botin b)
	{
		if (b == null)
		{
			return null;
		}
		_ultimoCambio.Clear();
		try
		{
			string text = Extras(b);
			if (string.IsNullOrEmpty(b.Modo) || b.Modo == "none")
			{
				return text;
			}
			if (b.Modo == "explicit")
			{
				List<string> list = new List<string>();
				foreach (string item in b.Objetos ?? new List<string>())
				{
					string text2 = Uno(item, b.Puntos, acumular: true);
					if (text2 != null)
					{
						list.Add(text2);
					}
				}
				if (text != null)
				{
					list.Add(text);
				}
				return (list.Count > 0) ? string.Join("\n", list) : null;
			}
			int num = Math.Max(1, b.Cuantas);
			List<string> list2 = new List<string>();
			HashSet<string> hashSet = new HashSet<string>();
			for (int i = 0; i < num; i++)
			{
				LootModel val = AlAzar(b.Rasgos, hashSet);
				if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
				{
					if (i == 0)
					{
						Bootstrap.Log("botín al azar: no hay ninguna carta que encaje");
					}
					break;
				}
				hashSet.Add(((ModelBase)val).Id);
				string text3 = Gastar(val, b.Puntos);
				if (text3 != null)
				{
					list2.Add(text3);
				}
			}
			if (text != null)
			{
				list2.Add(text);
			}
			return (list2.Count > 0) ? string.Join("\n", list2) : null;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude repartir el botín: " + ex.Message);
			return null;
		}
	}

	private static string Extras(Dmap.Botin b)
	{
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Expected Obj, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected Obj, but got Unknown
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Expected Obj, but got Unknown
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		if (b.Oro > 0)
		{
			val.ChangeGoldDuringQuest(b.Oro);
			_ultimoCambio.Add(new InventoryChange((IItemDetails)(object)new GoldDetails(b.Oro), b.Oro));
			list.Add(Textos.T("botin_oro", b.Oro));
		}
		if (b.Materiales > 0)
		{
			List<CraftingMaterialModel> list2 = UserCollectionManager.GetCraftingMaterials(true)?.ToList();
			if (list2 != null && list2.Count > 0)
			{
				Dictionary<CraftingMaterialModel, int> dictionary = new Dictionary<CraftingMaterialModel, int>();
				for (int i = 0; i < b.Materiales; i++)
				{
					Meter(dictionary, list2[UnityEngine.Random.Range(0, list2.Count)], 1);
				}
				foreach (KeyValuePair<CraftingMaterialModel, int> item in dictionary)
				{
					SerializedCraftingMaterial craftingMaterial = val.GetCraftingMaterial(item.Key);
					if (craftingMaterial != null)
					{
						craftingMaterial.Qty += item.Value;
					}
					else
					{
						val.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedCraftingMaterial(item.Key, item.Value), true);
					}
					try
					{
						SerializedQuestSummary questSummary = val.QuestSummary;
						if (questSummary != null)
						{
							questSummary.AddToObtainedItems(((ModelBase)item.Key).Id, item.Value);
						}
					}
					catch
					{
					}
					_ultimoCambio.Add(new InventoryChange((IItemDetails)(object)item.Key, item.Value));
					list.Add($"{item.Value}× {NombreMaterial(item.Key)}");
				}
			}
		}
		if (b.Recetas > 0)
		{
			foreach (string item2 in DeLaLista(val.AvailableRecipeIds, b.Recetas, "receta"))
			{
				if (Acciones.EnseñarReceta(item2, alCartel: false))
				{
					list.Add(NombreDe(item2));
				}
				else
				{
					Bootstrap.Log("botín: la receta «" + item2 + "» no se pudo enseñar");
				}
			}
		}
		if (b.Equipo > 0)
		{
			foreach (string item3 in DeLaLista(val.AvailableItemIds, b.Equipo, "equipo"))
			{
				if (Acciones.EntregarObjeto(item3, 1))
				{
					list.Add(NombreDe(item3));
				}
				else
				{
					Bootstrap.Log("botín: «" + item3 + "» no se pudo entregar");
				}
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return string.Join("\n", list);
	}

	private static List<string> DeLaLista(List<string> disponibles, int cuantos, string que)
	{
		List<string> list = new List<string>();
		if (disponibles == null || disponibles.Count == 0)
		{
			Bootstrap.Log("botín: el juego no ofrece ninguna " + que + " ahora mismo");
			return list;
		}
		List<string> list2 = new List<string>(disponibles);
		for (int i = 0; i < cuantos; i++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = UnityEngine.Random.Range(0, list2.Count);
			list.Add(list2[index]);
			list2.RemoveAt(index);
		}
		return list;
	}

	public static string Uno(string id, int puntos, bool acumular = false)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		if (!acumular)
		{
			_ultimoCambio.Clear();
		}
		LootModel loot = UserCollectionManager.GetLoot(id, true);
		if ((UnityEngine.Object)(object)loot != (UnityEngine.Object)null)
		{
			return Gastar(loot, puntos);
		}
		if (!Acciones.EntregarObjeto(id, 1))
		{
			return null;
		}
		return Nombre(id);
	}

	public static string CartaEn(SerializedGame partida, string id, int puntos)
	{
		LootModel loot = UserCollectionManager.GetLoot(id, true);
		if (!((UnityEngine.Object)(object)loot == (UnityEngine.Object)null))
		{
			return Gastar(loot, puntos, partida);
		}
		return null;
	}

	public static string DeEnemigo(SerializedEnemy e, int puntos)
	{
		_ultimoCambio.Clear();
		LootModel[] array = ((e == null) ? null : e.Model?.DefaultLoot);
		if (array == null || array.Length == 0)
		{
			return null;
		}
		return Gastar(array[UnityEngine.Random.Range(0, array.Length)], puntos);
	}

	private static LootModel AlAzar(List<string> rasgos, HashSet<string> yaDadas = null)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		List<LootModel> list = UserCollectionManager.GetFilteredLoots(true, true);
		if (list == null || list.Count == 0)
		{
			return null;
		}
		if (yaDadas != null && yaDadas.Count > 0)
		{
			List<LootModel> list2 = list.Where((LootModel c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && !yaDadas.Contains(((ModelBase)c).Id)).ToList();
			if (list2.Count > 0)
			{
				list = list2;
			}
		}
		LootTraits pedidos = Rasgos(rasgos);
		if ((int)pedidos != 0)
		{
			List<LootModel> list3 = list.Where((LootModel c) =>
			{
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				return (UnityEngine.Object)(object)c != (UnityEngine.Object)null && c.HasAny(pedidos);
			}).ToList();
			if (list3.Count > 0)
			{
				list = list3;
			}
			else
			{
				Bootstrap.Log("botín: ninguna carta lleva «" + string.Join(", ", rasgos) + "»; se reparte sin filtrar");
			}
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	private static LootTraits Rasgos(List<string> rasgos)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		LootTraits val = (LootTraits)0;
		foreach (string item in rasgos ?? new List<string>())
		{
			if (!string.IsNullOrEmpty(item))
			{
				if (Enum.TryParse<LootTraits>(item, true, out LootTraits result))
				{
					val |= result;
				}
				else
				{
					Bootstrap.Log("rasgo de botín desconocido: «" + item + "»");
				}
			}
		}
		return val;
	}

	private static string Gastar(LootModel carta, int puntos, SerializedGame en = null)
	{
		//IL_0338: Unknown result type (might be due to invalid IL or missing references)
		//IL_0342: Expected Obj, but got Unknown
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Expected Obj, but got Unknown
		object obj = en;
		if (obj == null)
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			obj = ((instance != null) ? instance.Data : null);
		}
		SerializedGame val = (SerializedGame)obj;
		if (val == null || (UnityEngine.Object)(object)carta == (UnityEngine.Object)null)
		{
			return null;
		}
		if (puntos <= 0)
		{
			puntos = 3;
		}
		int num = 0;
		try
		{
			GlobalBlackboard globalBB = GameData.GlobalBB;
			num = ((globalBB != null) ? ((Blackboard)globalBB).GetValue<int>("LootTarget") : 0);
		}
		catch
		{
		}
		float uncommonMaterialPercent = val.GetUncommonMaterialPercent(num);
		if (val.LootRemaining == 0)
		{
			val.LootRemaining = 10;
			val.LootUncommon = 0;
		}
		else
		{
			val.LootRemaining--;
		}
		Dictionary<CraftingMaterialModel, int> dictionary = new Dictionary<CraftingMaterialModel, int>();
		int num2 = puntos;
		if (uncommonMaterialPercent > UnityEngine.Random.Range(0f, 1f))
		{
			val.LootUncommon++;
			CraftingMaterialModel randomCraftingMaterial = carta.GetRandomCraftingMaterial(true, int.MaxValue);
			CraftingMaterialModel randomCraftingMaterial2 = carta.GetRandomCraftingMaterial(false, int.MaxValue);
			if ((UnityEngine.Object)(object)randomCraftingMaterial2 == (UnityEngine.Object)null)
			{
				Bootstrap.Log("la carta «" + ((ModelBase)carta).Id + "» no tiene materiales poco comunes");
				return null;
			}
			Meter(dictionary, randomCraftingMaterial2, 1);
			num2 -= ((ItemModel)randomCraftingMaterial2).Value;
			while (num2 > 0 && (UnityEngine.Object)(object)randomCraftingMaterial != (UnityEngine.Object)null && (((ItemModel)randomCraftingMaterial).Value <= num2 || ((ItemModel)randomCraftingMaterial2).Value <= num2))
			{
				CraftingMaterialModel val2;
				if (((ItemModel)randomCraftingMaterial2).Value > num2)
				{
					val2 = randomCraftingMaterial;
				}
				else if (((ItemModel)randomCraftingMaterial).Value > num2)
				{
					val2 = randomCraftingMaterial2;
				}
				else
				{
					val2 = ((UnityEngine.Random.Range(0f, 1f) < 0.95f) ? randomCraftingMaterial : randomCraftingMaterial2);
				}
				Meter(dictionary, val2, 1);
				num2 -= ((ItemModel)val2).Value;
			}
		}
		else
		{
			CraftingMaterialModel randomCraftingMaterial3 = carta.GetRandomCraftingMaterial(true, int.MaxValue);
			CraftingMaterialModel randomCraftingMaterial4 = carta.GetRandomCraftingMaterial(true, int.MaxValue);
			if ((UnityEngine.Object)(object)randomCraftingMaterial3 == (UnityEngine.Object)null && (UnityEngine.Object)(object)randomCraftingMaterial4 == (UnityEngine.Object)null)
			{
				Bootstrap.Log("la carta «" + ((ModelBase)carta).Id + "» no tiene materiales comunes");
				return null;
			}
			randomCraftingMaterial3 = randomCraftingMaterial3 ?? randomCraftingMaterial4;
			randomCraftingMaterial4 = randomCraftingMaterial4 ?? randomCraftingMaterial3;
			CraftingMaterialModel val3 = (FFGTools.GetRandomBool() ? randomCraftingMaterial3 : randomCraftingMaterial4);
			Meter(dictionary, val3, 1);
			num2 -= ((ItemModel)val3).Value;
			while (num2 > 0 && (((ItemModel)randomCraftingMaterial3).Value <= num2 || ((ItemModel)randomCraftingMaterial4).Value <= num2))
			{
				CraftingMaterialModel val4;
				if (((ItemModel)randomCraftingMaterial3).Value > num2)
				{
					val4 = randomCraftingMaterial4;
				}
				else if (((ItemModel)randomCraftingMaterial4).Value > num2)
				{
					val4 = randomCraftingMaterial3;
				}
				else
				{
					val4 = ((UnityEngine.Random.Range(0f, 1f) > 0.61f) ? randomCraftingMaterial4 : randomCraftingMaterial3);
				}
				Meter(dictionary, val4, 1);
				num2 -= ((ItemModel)val4).Value;
			}
		}
		List<string> list = new List<string>();
		foreach (KeyValuePair<CraftingMaterialModel, int> item in dictionary)
		{
			SerializedCraftingMaterial craftingMaterial = val.GetCraftingMaterial(item.Key);
			if (craftingMaterial != null)
			{
				craftingMaterial.Qty += item.Value;
			}
			else
			{
				val.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedCraftingMaterial(item.Key, item.Value), true);
			}
			try
			{
				SerializedQuestSummary questSummary = val.QuestSummary;
				if (questSummary != null)
				{
					questSummary.AddToObtainedItems(((ModelBase)item.Key).Id, item.Value);
				}
			}
			catch
			{
			}
			list.Add($"{item.Value}× {NombreMaterial(item.Key)}");
			_ultimoCambio.Add(new InventoryChange((IItemDetails)(object)item.Key, item.Value));
		}
		if (list.Count == 0)
		{
			return null;
		}
		string text = NombreCarta(carta);
		Bootstrap.Log(string.Format("botín de «{0}» por {1} puntos: {2}", ((ModelBase)carta).Id, puntos, string.Join(", ", list)));
		if (!string.IsNullOrEmpty(text))
		{
			return string.Join(", ", list) + " (" + text + ")";
		}
		return string.Join(", ", list);
	}

	private static void Meter(Dictionary<CraftingMaterialModel, int> bolsa, CraftingMaterialModel m, int n)
	{
		if (!((UnityEngine.Object)(object)m == (UnityEngine.Object)null))
		{
			bolsa[m] = (bolsa.TryGetValue(m, out var value) ? value : 0) + n;
		}
	}

	private static string NombreMaterial(CraftingMaterialModel m)
	{
		try
		{
			string text = FFGLocalization.Get(((ItemModel)m).GetNameKey(), false);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		catch
		{
		}
		return ((m != null) ? ((ModelBase)m).Id : null) ?? "?";
	}

	private static string NombreCarta(LootModel c)
	{
		try
		{
			string text = FFGLocalization.Get(c.KeyName, false);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		catch
		{
		}
		return null;
	}

	private static string Nombre(string id)
	{
		return NombreDe(id);
	}

	private static string NombreDe(string id)
	{
		try
		{
			ItemModel item = UserCollectionManager.GetItem(id, false);
			string text = (((UnityEngine.Object)(object)item != (UnityEngine.Object)null) ? FFGLocalization.Get(item.KeyName) : null);
			if (!string.IsNullOrEmpty(text) && text != item.KeyName)
			{
				return text;
			}
		}
		catch
		{
		}
		return id;
	}

	public static void OlvidarReserva()
	{
		_reserva.Clear();
	}

	public static void CambiarReserva(string id, bool quitar)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		if (quitar)
		{
			_reserva.RemoveAll((string x) => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
		}
		else if (!_reserva.Contains(id))
		{
			_reserva.Add(id);
		}
		Bootstrap.Log("  reserva de objetos: " + ((_reserva.Count == 0) ? "vacía" : string.Join(", ", _reserva)));
	}

	public static string DeLaReserva(int cuantos)
	{
		if (_reserva.Count == 0)
		{
			return null;
		}
		_ultimoCambio.Clear();
		List<string> list = new List<string>();
		for (int i = 0; i < cuantos; i++)
		{
			if (_reserva.Count <= 0)
			{
				break;
			}
			int index = UnityEngine.Random.Range(0, _reserva.Count);
			string text = _reserva[index];
			_reserva.RemoveAt(index);
			string text2 = null;
			try
			{
				text2 = Uno(text, 3, acumular: true);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("  «" + text + "» de la reserva: " + ex.Message);
			}
			if (text2 != null)
			{
				list.Add(text2);
			}
			else
			{
				Bootstrap.Log("  «" + text + "» de la reserva no se pudo entregar");
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return string.Join("\n", list);
	}

	public static string QuitarOro(int cuanto)
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val == null || cuanto <= 0)
		{
			return null;
		}
		int gold = val.Gold;
		int num = Math.Min(cuanto, Math.Max(0, gold));
		if (num > 0)
		{
			val.ChangeGoldDuringQuest(-num);
		}
		Bootstrap.Log($"  el grupo pierde {num} de oro (tenía {gold})");
		if (num <= 0)
		{
			return Textos.T("oro_no_habia");
		}
		return Textos.T("oro_perdido", num);
	}

	public static string QuitarMaterialesAlAzar(int n)
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val == null || n <= 0)
		{
			return null;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int i = 0; i < n; i++)
		{
			List<SerializedCraftingMaterial> list = (val.CraftingMaterials ?? new List<SerializedCraftingMaterial>()).Where((SerializedCraftingMaterial x) => x != null && (UnityEngine.Object)(object)x.Model != (UnityEngine.Object)null && x.Qty > 0).ToList();
			if (list.Count == 0)
			{
				break;
			}
			SerializedCraftingMaterial val2 = list[UnityEngine.Random.Range(0, list.Count)];
			val2.Qty--;
			string key = NombreMaterial(val2.Model);
			dictionary[key] = ((!dictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
			try
			{
				SerializedQuestSummary questSummary = val.QuestSummary;
				if (questSummary != null)
				{
					questSummary.RemoveFromObtainedItems(((ModelBase)val2.Model).Id, 1);
				}
			}
			catch
			{
			}
			if (val2.Qty <= 0)
			{
				val.RemoveTreasureDuringQuest((ISerializationCallbackReceiver)(object)val2, true);
			}
		}
		if (dictionary.Count == 0)
		{
			return Textos.T("materiales_no_habia");
		}
		string text = string.Join(", ", dictionary.Select((KeyValuePair<string, int> x) => x.Value + " × " + x.Key));
		Bootstrap.Log("  el grupo pierde materiales: " + text);
		return Textos.T("materiales_perdidos", text);
	}
}
