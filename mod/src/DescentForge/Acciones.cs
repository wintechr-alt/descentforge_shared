using System;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class Acciones
{
	public static Progreso Estado;

	public static void Ejecutar(Dcamp c, List<Dcamp.Accion> lista, Action alTerminar)
	{
		Siguiente(c, lista ?? new List<Dcamp.Accion>(), 0, () =>
		{
			Botin.CerrarCartel();
			alTerminar?.Invoke();
		});
	}

	private static void Siguiente(Dcamp c, List<Dcamp.Accion> lista, int i, Action alTerminar)
	{
		//IL_03dc: Unknown result type (might be due to invalid IL or missing references)
		if (i >= lista.Count)
		{
			alTerminar?.Invoke();
			return;
		}
		Dcamp.Accion accion = lista[i];
		Action action = () =>
		{
			Siguiente(c, lista, i + 1, alTerminar);
		};
		try
		{
			switch (accion.Que)
			{
			case "unlockNode":
				Estado?.Desbloquear(accion.Nodo);
				break;
			case "completeNode":
				Estado?.Completar(accion.Nodo);
				break;
			case "setVar":
				Estado?.PonerVar(accion.Variable, accion.Valor);
				break;
			case "addVar":
				Estado?.PonerVar(accion.Variable, (Estado?.Var(accion.Variable) ?? 0) + accion.Valor);
				break;
			case "giveItem":
				if (Entregar(accion.Objeto, Math.Max(1, accion.Cantidad)))
				{
					Botin.EnseñarCartel();
				}
				break;
			case "giveGold":
			{
				GameData instance = SingletonBehaviour<GameData>.Instance;
				SerializedGame val = ((instance != null) ? instance.Data : null);
				int num = Math.Max(0, (accion.N > 0) ? accion.N : accion.Valor);
				if (val != null && num > 0)
				{
					if (val.QuestSummary != null)
					{
						val.ChangeGoldDuringQuest(num);
					}
					else
					{
						val.Gold += num;
					}
					Bootstrap.Log($"  el grupo recibe {num} de oro (tiene {val.Gold})");
					try
					{
						Botin.Apuntar((IItemDetails)(object)new GoldDetails(num), num);
						Botin.EnseñarCartel();
					}
					catch (Exception ex)
					{
						Bootstrap.Log("  cartel del oro: " + ex.Message);
					}
				}
				break;
			}
			case "giveMaterials":
				if (Materiales(accion.N) != null)
				{
					Botin.EnseñarCartel();
				}
				break;
			case "giveRecipe":
				if (EnseñarReceta(accion.Receta, alCartel: true))
				{
					Botin.EnseñarCartel();
				}
				break;
			case "removeMaterials":
				QuitarMateriales(accion.Material, Math.Max(1, accion.Cantidad));
				break;
			case "choiceMade":
				Guion.Eligio(accion.N, accion.Dialogo);
				break;
			case "declararMesa":
				Guion.DeclararMesa(accion.N);
				break;
			case "confirmarMesa":
				Guion.ConfirmarMesa();
				break;
			case "showDialogue":
			{
				Dcamp.Dialogo dialogo = c.Dialogo_(accion.Dialogo);
				if (dialogo != null && Conversacion.Mostrar(c, dialogo, action))
				{
					return;
				}
				break;
			}
			case "startScenario":
				Bootstrap.Log("acción «startScenario» hacia «" + accion.Mapa + "»");
				Campana.LanzarMapa(c, accion.Mapa);
				return;
			default:
				Bootstrap.Log("acción desconocida «" + accion.Que + "», se salta");
				break;
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("la acción «" + accion.Que + "» falló: " + ex2.Message);
		}
		action();
	}

	public static bool EntregarObjeto(string idObjeto, int cantidad)
	{
		return Entregar(idObjeto, cantidad);
	}

	public static string EntregarMateriales(int n)
	{
		return Materiales(n);
	}

	public static bool EnseñarReceta(string idReceta, bool alCartel)
	{
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected Obj, but got Unknown
		if (string.IsNullOrEmpty(idReceta))
		{
			return false;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		RecipeModel recipe = UserCollectionManager.GetRecipe(idReceta, true);
		if (val == null || (UnityEngine.Object)(object)recipe == (UnityEngine.Object)null)
		{
			Bootstrap.Log("la receta «" + idReceta + "» no la tiene comprada el jugador; se salta");
			return false;
		}
		if (val.GetDiscoveredRecipe(((ModelBase)recipe).Id) != null)
		{
			Bootstrap.Log("el grupo ya conocía «" + ((ModelBase)recipe).Id + "»");
			return true;
		}
		val.AvailableRecipeIds?.Remove(((ModelBase)recipe).Id);
		val.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedRecipe(recipe)
		{
			Crafted = true
		}, true);
		if (alCartel)
		{
			Botin.Apuntar((IItemDetails)(object)recipe, 1);
		}
		Bootstrap.Log("receta aprendida: «" + ((ModelBase)recipe).Id + "»");
		return true;
	}

	public static int QuitarMateriales(string idMaterial, int cuantos)
	{
		if (string.IsNullOrEmpty(idMaterial))
		{
			return -1;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		CraftingMaterialModel craftingMaterial = UserCollectionManager.GetCraftingMaterial(idMaterial, true);
		SerializedCraftingMaterial val2 = ((val == null || (UnityEngine.Object)(object)craftingMaterial == (UnityEngine.Object)null) ? null : val.GetCraftingMaterial(craftingMaterial));
		if (val2 == null)
		{
			Bootstrap.Log("el grupo no lleva «" + idMaterial + "»");
			return -1;
		}
		int num = Math.Min(Math.Max(1, cuantos), val2.Qty);
		val2.Qty -= num;
		if (val2.Qty <= 0)
		{
			val.RemoveTreasureDuringQuest((ISerializationCallbackReceiver)(object)val2, true);
		}
		try
		{
			SerializedQuestSummary questSummary = val.QuestSummary;
			if (questSummary != null)
			{
				questSummary.RemoveFromObtainedItems(((ModelBase)craftingMaterial).Id, num);
			}
		}
		catch
		{
		}
		Bootstrap.Log($"quitados {num}× «{((ModelBase)craftingMaterial).Id}»" + ((num < cuantos) ? $" (pedías {cuantos}, no llevaba más)" : ""));
		return num;
	}

	private static bool Entregar(string idObjeto, int cantidad)
	{
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Expected Obj, but got Unknown
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Expected Obj, but got Unknown
		if (string.IsNullOrEmpty(idObjeto))
		{
			return false;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val == null)
		{
			Bootstrap.Log("sin partida: no puedo entregar objetos");
			return false;
		}
		if ((UnityEngine.Object)(object)UserCollectionManager.GetLoot(idObjeto, true) != (UnityEngine.Object)null)
		{
			return Botin.Uno(idObjeto, 3 * Math.Max(1, cantidad)) != null;
		}
		ItemModel val2 = UserCollectionManager.GetAllItemModels(true).FirstOrDefault((ItemModel m) => ((ModelBase)m).Id == idObjeto);
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			Bootstrap.Log("el objeto «" + idObjeto + "» no lo tiene comprado el jugador; se salta");
			return false;
		}
		ConsumableModel val3 = (ConsumableModel)(object)((val2 is ConsumableModel) ? val2 : null);
		if (val3 != null)
		{
			SerializedConsumableItem consumableItem = val.GetConsumableItem(val3, true);
			if (consumableItem != null)
			{
				consumableItem.Qty = Math.Max(0, consumableItem.Qty + cantidad);
			}
			else
			{
				val.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedConsumableItem(val3, cantidad), true);
			}
		}
		else
		{
			for (int num = 0; num < cantidad; num++)
			{
				val.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedItem(val2), true);
			}
		}
		Botin.Apuntar((IItemDetails)(object)val2, cantidad);
		Bootstrap.Log($"entregado {cantidad}x «{idObjeto}»");
		return true;
	}

	private static string Materiales(int n)
	{
		if (n <= 0)
		{
			return null;
		}
		string text = Botin.Repartir(new Dmap.Botin
		{
			Modo = "random",
			Puntos = n
		});
		if (text == null)
		{
			Bootstrap.Log("no pude repartir materiales");
		}
		return text;
	}
}
