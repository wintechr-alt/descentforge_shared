using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.WorldMap;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DescentForge;

public static class MapaMundo
{
	private static readonly Dictionary<string, IDestination> _nuestros = new Dictionary<string, IDestination>();

	private static readonly Dictionary<string, string> _dueño = new Dictionary<string, string>();

	private static bool _todasPuestas;

	private static string _tiendaDe;

	private static readonly List<ItemModel> _articulos = new List<ItemModel>();

	private static readonly List<LocationModel> _oficialesApagados = new List<LocationModel>();

	private static Button _enganchado;

	private static string _nodoDelCuadro;

	private static string Clave(Dcamp c)
	{
		return c?.Metadatos?.Id ?? c?.Carpeta ?? "";
	}

	public static int RegistrarTodas()
	{
		if (_todasPuestas)
		{
			return 0;
		}
		int num = 0;
		try
		{
			if ((UnityEngine.Object)(object)Encuentro.EscenaBase() == (UnityEngine.Object)null)
			{
				return 0;
			}
			foreach (Dcamp item in Dcamp.CargarTodas(Bootstrap.MapsFolder))
			{
				foreach (Dcamp.Nodo nodo in item.Nodos)
				{
					if (!string.IsNullOrEmpty(nodo?.Id) && Registrar(item, nodo) != null)
					{
						num++;
					}
				}
				try
				{
					Terminos.RegistrarCampana(item);
				}
				catch (Exception ex)
				{
					Bootstrap.Log("textos de «" + item.NombreVisible + "»: " + ex.Message);
				}
			}
			_todasPuestas = true;
			if (num > 0)
			{
				Bootstrap.Log($"destinos de comunidad registrados para poder cargar partida: {num}");
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("no puedo registrar los destinos de las campañas: " + ex2.Message);
		}
		return num;
	}

	public static IDestination Registrar(Dcamp c, Dcamp.Nodo n)
	{
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		if (_nuestros.TryGetValue(n.Id, out var value))
		{
			if (!_dueño.TryGetValue(n.Id, out var value2) || value2 == Clave(c))
			{
				return value;
			}
			Bootstrap.Log("AVISO: el destino «" + n.Id + "» está en «" + value2 + "» y en «" + Clave(c) + "»; ahora es de «" + Clave(c) + "». Cambia el id en una de las dos campañas");
			_nuestros.Remove(n.Id);
		}
		_dueño[n.Id] = Clave(c);
		if (!n.EsEscenario && n.Marcador == "narrative")
		{
			return RegistrarEvento(c, n);
		}
		QuestModel val = ScriptableObject.CreateInstance<QuestModel>();
		((UnityEngine.Object)val).name = "DescentForge_" + n.Id;
		Poner(val, "_id", n.Id);
		Poner(val, "_act", ActoDe(c));
		Poner(val, "_keyName", Terminos.DeNodo(n, desc: false));
		Poner(val, "_descKey", Terminos.DeNodo(n, desc: true));
		Poner(val, "_mapCoordinates", (object)new Vector2(n.Coords[0], n.Coords[1]));
		Poner(val, "_useDefaultTravelDT", true);
		Poner(val, "_hasArrivalDT", false);
		Poner(val, "_spawnAutomatically", true);
		val.Type = (!(n.Marcador == "main")) ? QuestModel.QuestType.Side : QuestModel.QuestType.Main;
		val.RequiredHeroes = new string[0];
		val.RequireWin = false;
		QuestModel val2 = Encuentro.EscenaBase();
		if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
		{
			val.SceneAssetPath = val2.SceneAssetPath;
			Poner(val, "_localizationAssetPath", Campo(val2, "_localizationAssetPath"));
			Poner(val, "_questMusic", Campo(val2, "_questMusic"));
		}
		else
		{
			Bootstrap.Log("«" + n.Id + "» se queda sin escena: no hay misión que prestarla");
		}
		_nuestros[n.Id] = (IDestination)(object)val;
		EnLaColeccion(((ModelBase)val).Id, val, "s_allQuests", "s_ownedQuests");
		return (IDestination)(object)val;
	}

	private static IDestination RegistrarEvento(Dcamp c, Dcamp.Nodo n)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		NarrativeEventModel val = ScriptableObject.CreateInstance<NarrativeEventModel>();
		((UnityEngine.Object)val).name = "DescentForge_" + n.Id;
		Poner(val, "_id", n.Id);
		Poner(val, "_act", ActoDe(c));
		Poner(val, "_keyName", Terminos.DeNodo(n, desc: false));
		Poner(val, "_keyDesc", Terminos.DeNodo(n, desc: true));
		Poner(val, "_mapCoordinates", (object)new Vector2(n.Coords[0], n.Coords[1]));
		Poner(val, "_useDefaultTravelDT", true);
		Poner(val, "_hasArrivalDT", false);
		Poner(val, "_spawnAutomatically", true);
		Poner(val, "_requiredCompletedQuests", new string[0]);
		Poner(val, "_requiredCompletedNarrativeEvents", new string[0]);
		Poner(val, "_requiredCompletedCityEvents", new string[0]);
		_nuestros[n.Id] = (IDestination)(object)val;
		EnLaColeccion(n.Id, val, "s_allNarrativeEvents", "s_ownedNarrativeEvents");
		Bootstrap.Log("«" + n.Id + "» entra como evento narrativo");
		return (IDestination)(object)val;
	}

	private static void EnLaColeccion(string id, object modelo, params string[] campos)
	{
		foreach (string text in campos)
		{
			try
			{
				if (typeof(UserCollectionManager).GetField(text, BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) is IDictionary dictionary)
				{
					dictionary[id] = modelo;
					continue;
				}
				Bootstrap.Log("no encuentro " + text + ": el destino «" + id + "» no será resoluble");
			}
			catch (Exception ex)
			{
				Bootstrap.Log("no puedo registrar «" + id + "» en " + text + ": " + ex.Message);
			}
		}
	}

	private static Act ActoDe(Dcamp c)
	{
		string text = (c.Metadatos?.Acto ?? "I").Trim().ToUpperInvariant();
		if (!(text == "II"))
		{
			if (text == "III")
			{
				return (Act)2;
			}
			return (Act)0;
		}
		return (Act)1;
	}

	private static object Campo(object obj, string campo)
	{
		Type type = obj.GetType();
		while (type != null)
		{
			FieldInfo field = type.GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic);
			if (field != null)
			{
				return field.GetValue(obj);
			}
			type = type.BaseType;
		}
		return null;
	}

	private static void Poner(object obj, string campo, object valor)
	{
		Type type = obj.GetType();
		FieldInfo fieldInfo = null;
		while (type != null && fieldInfo == null)
		{
			fieldInfo = type.GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic);
			type = type.BaseType;
		}
		if (fieldInfo == null)
		{
			Bootstrap.Log("campo «" + campo + "» no existe en " + obj.GetType().Name);
		}
		else
		{
			fieldInfo.SetValue(obj, valor);
		}
	}

	public static void Sincronizar(Dcamp c, Progreso p)
	{
		if (c == null || !SingletonBehaviour<WorldMapSceneController>.IsInitialized)
		{
			return;
		}
		WorldMapSceneController instance = SingletonBehaviour<WorldMapSceneController>.Instance;
		int num = 0;
		int num2 = 0;
		foreach (Dcamp.Nodo nodo in c.Nodos)
		{
			if (nodo.EnLaCiudad)
			{
				continue;
			}
			bool flag = p.DebeAparecer(c, nodo);
			IDestination val;
			if (flag)
			{
				val = Registrar(c, nodo);
			}
			else
			{
				val = (_nuestros.TryGetValue(nodo.Id, out var value) ? value : null);
			}
			if (val != null)
			{
				DestinationNode val2 = instance.FindNode(val);
				if (flag && (UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
				{
					instance.AddDestination(val);
					num++;
				}
				else if (!flag && (UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
				{
					instance.RemoveDestination(val);
					num2++;
				}
			}
		}
		if (num > 0 || num2 > 0)
		{
			Bootstrap.Log($"mapa del mundo: {num} destinos puestos, {num2} quitados");
		}
		EnLaPartida(c, p);
		Tienda(c);
	}

	private static void EnLaPartida(Dcamp c, Progreso p)
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val?.ActiveDestinationIds == null || val.CompletedDestinationIds == null)
		{
			return;
		}
		int num = 0;
		foreach (Dcamp.Nodo nodo in c.Nodos)
		{
			if (nodo == null || string.IsNullOrEmpty(nodo.Id))
			{
				continue;
			}
			bool flag = p.EstaCompletado(nodo.Id);
			bool flag2 = !flag && !nodo.EnLaCiudad && p.DebeAparecer(c, nodo);
			if (flag)
			{
				if (!val.CompletedDestinationIds.Contains(nodo.Id))
				{
					val.CompletedDestinationIds.Add(nodo.Id);
					num++;
				}
			}
			else if (val.CompletedDestinationIds.Remove(nodo.Id))
			{
				num++;
			}
			if (flag2)
			{
				if (!val.ActiveDestinationIds.Contains(nodo.Id))
				{
					val.ActiveDestinationIds.Add(nodo.Id);
					num++;
				}
			}
			else if (val.ActiveDestinationIds.Remove(nodo.Id))
			{
				num++;
			}
		}
		foreach (string id in val.ActiveDestinationIds.ToList())
		{
			if (c.Nodos.Any((Dcamp.Nodo n) => n?.Id == id))
			{
				continue;
			}
			val.ActiveDestinationIds.Remove(id);
			num++;
			Bootstrap.Log("destino «" + id + "» no es de la campaña: se quita del mapa");
			try
			{
				if (SingletonBehaviour<WorldMapSceneController>.IsInitialized)
				{
					WorldMapSceneController instance2 = SingletonBehaviour<WorldMapSceneController>.Instance;
					IDestination val2;
					if (!UserCollectionManager.QuestExists(id))
					{
						IDestination narrativeEvent = (IDestination)(object)UserCollectionManager.GetNarrativeEvent(id, false);
						val2 = narrativeEvent;
					}
					else
					{
						IDestination narrativeEvent = (IDestination)(object)UserCollectionManager.GetQuest(id, false);
						val2 = narrativeEvent;
					}
					IDestination val3 = val2;
					if (val3 != null && (UnityEngine.Object)(object)instance2.FindNode(val3) != (UnityEngine.Object)null)
					{
						instance2.RemoveDestination(val3);
					}
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("al quitar «" + id + "» del mapa: " + ex.Message);
			}
		}
		if (num > 0)
		{
			Bootstrap.Log($"partida al día con el progreso: {num} cambio(s) en sus destinos");
		}
	}

	private static void Tienda(Dcamp c)
	{
		Dcamp.Tienda tienda = c?.Comercio;
		List<Dcamp.Articulo> list = tienda?.Articulos ?? new List<Dcamp.Articulo>();
		if (tienda == null || (list.Count == 0 && !tienda.Sustituye))
		{
			return;
		}
		try
		{
			ShopController shopController = SingletonBehaviour<WorldMapSceneController>.Instance.ShopController;
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (shopController?.FeaturedItems == null || val == null)
			{
				return;
			}
			string text = Clave(c);
			if (_tiendaDe != text)
			{
				_tiendaDe = text;
				_articulos.Clear();
				List<ItemModel> allItemModels = UserCollectionManager.GetAllItemModels(true);
				foreach (Dcamp.Articulo a in list)
				{
					if (a != null && !string.IsNullOrEmpty(a.Id))
					{
						ItemModel val2 = allItemModels.FirstOrDefault((ItemModel m) => ((ModelBase)m).Id == a.Id);
						if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
						{
							Bootstrap.Log("  la tienda pide «" + a.Id + "», que este jugador no tiene; se salta");
						}
						else if (val2 is ConsumableModel || val2.GetValue(false) <= 0)
						{
							Bootstrap.Log("  la tienda pide «" + a.Id + "», que el juego no vende (vale 0); se salta");
						}
						else
						{
							_articulos.Add(val2);
						}
					}
				}
			}
			int num = 0;
			int num2 = 0;
			HashSet<ItemModel> hashSet = new HashSet<ItemModel>();
			foreach (ItemModel articulo in _articulos)
			{
				RecipeModel val3 = (RecipeModel)(object)((articulo is RecipeModel) ? articulo : null);
				if (!((val3 != null) ? (val.GetDiscoveredRecipe(val3) != null) : (val.GetDiscoveredItem(articulo) != null)))
				{
					hashSet.Add(articulo);
					if (!shopController.FeaturedItems.ContainsKey(articulo))
					{
						shopController.FeaturedItems[articulo] = 1;
						num++;
					}
				}
			}
			if (tienda.Sustituye)
			{
				foreach (ItemModel item in shopController.FeaturedItems.Keys.ToList())
				{
					if (!hashSet.Contains(item))
					{
						shopController.FeaturedItems.Remove(item);
						num2++;
					}
				}
			}
			if (num != 0 || num2 != 0)
			{
				shopController.SaveShopData();
				Bootstrap.Log($"tienda de la campaña: {num} artículo(s) puesto(s)" + ((num2 > 0) ? $", {num2} del juego retirado(s)" : ""));
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo poner la tienda de la campaña: " + ex.Message);
		}
	}

	public static void OlvidarTienda()
	{
		_tiendaDe = null;
		_articulos.Clear();
	}

	private static bool Resuelve(string id)
	{
		try
		{
			if (string.IsNullOrEmpty(id))
			{
				return false;
			}
			if (UserCollectionManager.QuestExists(id))
			{
				return (UnityEngine.Object)(object)UserCollectionManager.GetQuest(id, true) != (UnityEngine.Object)null;
			}
			if (UserCollectionManager.NarrativeEventExists(id))
			{
				return (UnityEngine.Object)(object)UserCollectionManager.GetNarrativeEvent(id, true) != (UnityEngine.Object)null;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static int RepararDestinos()
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<string> list = ((instance != null) ? instance.Data : null)?.ActiveDestinationIds;
			if (list == null || list.Count == 0)
			{
				return 0;
			}
			List<string> list2 = list.Where((string id2) => !Resuelve(id2)).ToList();
			if (list2.Count == 0)
			{
				return 0;
			}
			List<Dcamp> source = Dcamp.CargarTodas(Bootstrap.MapsFolder);
			int num = 0;
			int num2 = 0;
			foreach (string id in list2)
			{
				Dcamp dcamp = source.FirstOrDefault((Dcamp c) => c.Nodos.Any((Dcamp.Nodo n) => n.Id == id));
				Dcamp.Nodo nodo = dcamp?.Nodos.FirstOrDefault((Dcamp.Nodo n) => n.Id == id);
				if (nodo != null)
				{
					Registrar(dcamp, nodo);
					if (Resuelve(id))
					{
						num++;
						continue;
					}
				}
				list.Remove(id);
				num2++;
				Bootstrap.Log("el destino «" + id + "» no lo sabe resolver nadie: se quita de la partida para que el mapa no reviente");
			}
			if (num > 0 || num2 > 0)
			{
				Bootstrap.Log($"destinos reparados: {num} repuesto(s), {num2} quitado(s)");
			}
			return num + num2;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo reparar los destinos: " + ex.Message);
			return 0;
		}
	}

	public static void ApagarOficiales()
	{
		if (_oficialesApagados.Count > 0)
		{
			return;
		}
		try
		{
			List<LocationModel> list = new List<LocationModel>();
			list.AddRange((IEnumerable<LocationModel>)UserCollectionManager.GetQuests(false));
			list.AddRange((IEnumerable<LocationModel>)UserCollectionManager.GetNarrativeEvents(false));
			list.AddRange((IEnumerable<LocationModel>)UserCollectionManager.GetCityEvents(false));
			foreach (LocationModel item in list)
			{
				if (!((UnityEngine.Object)(object)item == (UnityEngine.Object)null) && !EsNuestro(((ModelBase)item).Id) && item.SpawnAutomatically)
				{
					Poner(item, "_spawnAutomatically", false);
					_oficialesApagados.Add(item);
				}
			}
			Bootstrap.Log("destinos oficiales que salen solos, apagados mientras dure la campaña: " + _oficialesApagados.Count);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo apagar los destinos oficiales: " + ex.Message);
		}
	}

	public static void EncenderOficiales()
	{
		if (_oficialesApagados.Count == 0)
		{
			return;
		}
		foreach (LocationModel oficialesApagado in _oficialesApagados)
		{
			try
			{
				Poner(oficialesApagado, "_spawnAutomatically", true);
			}
			catch
			{
			}
		}
		Bootstrap.Log($"destinos oficiales devueltos a como estaban: {_oficialesApagados.Count}");
		_oficialesApagados.Clear();
	}

	public static void Limpiar()
	{
		if (SingletonBehaviour<WorldMapSceneController>.IsInitialized)
		{
			WorldMapSceneController instance = SingletonBehaviour<WorldMapSceneController>.Instance;
			foreach (IDestination value in _nuestros.Values)
			{
				try
				{
					if ((UnityEngine.Object)(object)instance.FindNode(value) != (UnityEngine.Object)null)
					{
						instance.RemoveDestination(value);
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("al quitar «" + value.Id + "»: " + ex.Message);
				}
			}
		}
		_nuestros.Clear();
	}

	public static bool EsNuestro(string id)
	{
		return _nuestros.ContainsKey(id);
	}

	public static void VigilarFicha()
	{
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected Obj, but got Unknown
		if (!SingletonBehaviour<WorldMapSceneController>.IsInitialized)
		{
			return;
		}
		DestinationNode currentNode = SingletonBehaviour<WorldMapSceneController>.Instance.CurrentNode;
		object obj;
		if (currentNode == null)
		{
			obj = null;
		}
		else
		{
			IDestination model = currentNode.Model;
			obj = ((model != null) ? model.Id : null);
		}
		string text = (string)obj;
		if (text == _nodoDelCuadro)
		{
			return;
		}
		_nodoDelCuadro = text;
		Desenganchar();
		if (text == null || !EsNuestro(text))
		{
			return;
		}
		try
		{
			DestinationDetails val = SingletonBehaviour<UIGame>.Instance?.DestinationDetails;
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				return;
			}
			Dcamp.Nodo nodo = Campana.Abierta?.Nodo_(text);
			if (nodo != null && !nodo.EsEscenario)
			{
				Button buttonTravel = val.ButtonTravel;
				if (!((UnityEngine.Object)(object)buttonTravel == (UnityEngine.Object)null))
				{
					((UnityEvent)buttonTravel.onClick).AddListener((UnityAction)Pulsado);
					_enganchado = buttonTravel;
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo enganchar la ficha del destino: " + ex.Message);
		}
	}

	private static void Pulsado()
	{
		string nodoDelCuadro = _nodoDelCuadro;
		Desenganchar();
		try
		{
			DestinationDetails obj = SingletonBehaviour<UIGame>.Instance?.DestinationDetails;
			if (obj != null)
			{
				((UIDialogBase)obj).SetVisibility(false, true);
			}
		}
		catch
		{
		}
		Campana.AlPulsarDestino(nodoDelCuadro);
	}

	private static void Desenganchar()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected Obj, but got Unknown
		if (!((UnityEngine.Object)(object)_enganchado == (UnityEngine.Object)null))
		{
			try
			{
				((UnityEvent)_enganchado.onClick).RemoveListener((UnityAction)Pulsado);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("al soltar el botón: " + ex.Message);
			}
			_enganchado = null;
		}
	}
}
