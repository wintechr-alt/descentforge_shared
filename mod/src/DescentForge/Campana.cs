using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FFG.Core;
using FFG.D3;
using NodeCanvas.Framework;
using UnityEngine;

namespace DescentForge;

public static class Campana
{
	private static Dcamp.Nodo _enCurso;

	private static MonoBehaviour _anfitrion;

	private static int _ranuraProbada = int.MinValue;

	private static string _introPendiente;

	private static int _intentosIntro;

	private const int MAX_INTENTOS_INTRO = 20;

	private static string _visitaEnCurso;

	// v0.1.14C.026: plazas extra de tienda pendientes de volcar al blackboard global.
	// El .dcamp puede pedirlas en «start» (ShopExtraSlots); si «@Global_BB» aún no
	// existe cuando se crea la partida, se reintentan al entrar en un encuentro.
	private static int _plazasTiendaPendientes;

	public static Dcamp Abierta { get; private set; }

	public static Progreso Estado { get; private set; }

	public static bool JugandoUnDestino => _enCurso != null;

	public static void Abrir(Dcamp c, MonoBehaviour anfitrion, int ranura, bool nueva)
	{
		Cerrar();
		Abierta = c;
		_anfitrion = anfitrion;
		Estado = Progreso.Cargar(c, ranura, nueva);
		Acciones.Estado = Estado;
		Terminos.RegistrarCampana(c);
		MapaMundo.ApagarOficiales();
		Bootstrap.Log("campaña abierta: «" + c.NombreVisible + "» " + $"({c.Nodos.Count} nodos, {Estado.Completados.Count} completados)");
		Sincronizar();
	}

	private static void InventarioInicial(SerializedGame g, Dcamp.Comienzo ini)
	{
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Expected Obj, but got Unknown
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Expected Obj, but got Unknown
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Expected Obj, but got Unknown
		if (g == null || ini == null)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		if (ini.Oro > 0)
		{
			g.Gold += ini.Oro;
		}
		foreach (Dcamp.ObjetoInicial item in ini.Objetos ?? new List<Dcamp.ObjetoInicial>())
		{
			if (item == null || string.IsNullOrEmpty(item.Id))
			{
				continue;
			}
			ItemModel val = null;
			try
			{
				val = UserCollectionManager.GetItem(item.Id, false);
			}
			catch
			{
			}
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				string text = Botin.CartaEn(g, item.Id, 3 * Math.Max(1, item.Cantidad));
				if (text != null)
				{
					num++;
					Bootstrap.Log("  carta de salida «" + item.Id + "»: " + text);
				}
				else
				{
					Bootstrap.Log("  objeto de salida «" + item.Id + "»: no existe");
				}
				continue;
			}
			if (val is ConsumableModel)
			{
				Bootstrap.Log("  consumible de salida «" + item.Id + "»: se salta (el juego los borra al cargar el mapa del mundo; dalo como recompensa o con giveItem)");
				continue;
			}
			RecipeModel receta = (RecipeModel)(object)((val is RecipeModel) ? val : null);
			if (receta != null)
			{
				if (g.DiscoveredRecipes == null)
				{
					g.DiscoveredRecipes = new List<SerializedRecipe>();
				}
				if (!g.DiscoveredRecipes.Any((SerializedRecipe x) => x != null && x.Id == ((ModelBase)receta).Id))
				{
					g.DiscoveredRecipes.Add(new SerializedRecipe(receta));
				}
			}
			else
			{
				CraftingMaterialModel val2 = (CraftingMaterialModel)(object)((val is CraftingMaterialModel) ? val : null);
				if (val2 != null)
				{
					int num3 = Math.Max(1, item.Cantidad);
					SerializedCraftingMaterial craftingMaterial = g.GetCraftingMaterial(val2);
					if (craftingMaterial != null)
					{
						craftingMaterial.Qty += num3;
					}
					else
					{
						g.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedCraftingMaterial(val2, num3), true);
					}
				}
				else if (g.GetItem(((ModelBase)val).Id) == null)
				{
					g.AddTreasureDuringQuest((ISerializationCallbackReceiver)new SerializedItem(val), true);
				}
			}
			num++;
		}
		foreach (string item2 in ini.Habilidades ?? new List<string>())
		{
			if (!string.IsNullOrEmpty(item2))
			{
				SkillModel val3 = null;
				try
				{
					val3 = UserCollectionManager.GetSkill(item2, false);
				}
				catch
				{
				}
				if ((UnityEngine.Object)(object)val3 == (UnityEngine.Object)null)
				{
					Bootstrap.Log("  habilidad de salida «" + item2 + "»: no existe");
					continue;
				}
				FFGTools.AddUniqueItem<string>((ICollection<string>)g.UnlockedSkills, ((ModelBase)val3).Id);
				num2++;
			}
		}
		Bootstrap.Log($"inventario de salida: {ini.Oro} de oro, {num} objeto(s), " + $"{num2} habilidad(es)");
	}

	// v0.1.14C.026: «start» del .dcamp también puede llevar xp, ShopExtraSlots y
	// FeatRerollsRemaining (el editor ya los exporta); se SUMAN a los valores que
	// tenga la partida nueva — así «subir» las repeticiones de proeza o el XP no
	// pisa lo que el juego ya ha puesto. Las plazas de tienda viven en el
	// blackboard global («@Global_BB», variable ShopExtraSlots), que es lo que
	// luego se serializa en el SerializedBlackboard del guardado.
	private static void ValoresDeInicio(SerializedGame g, Dcamp.Comienzo ini)
	{
		if (g == null || ini == null)
		{
			return;
		}
		if (ini.Experiencia > 0)
		{
			int xpAntes = g.PartyXP;
			g.PartyXP += ini.Experiencia;
			Bootstrap.Log($"salida: experiencia {xpAntes} → {g.PartyXP} (+{ini.Experiencia})");
		}
		if (ini.RepeticionesProezas > 0)
		{
			int antes = g.FeatRerollsRemaining;
			g.FeatRerollsRemaining += ini.RepeticionesProezas;
			Bootstrap.Log($"salida: repeticiones de proeza {antes} → {g.FeatRerollsRemaining} (+{ini.RepeticionesProezas})");
		}
		if (ini.PlazasTienda > 0)
		{
			_plazasTiendaPendientes += ini.PlazasTienda;
			AplicarPlazasTienda();
		}
	}

	private static void AplicarPlazasTienda()
	{
		if (_plazasTiendaPendientes <= 0)
		{
			return;
		}
		GlobalBlackboard globalBB = GameData.GlobalBB;
		if (globalBB == null)
		{
			// sin blackboard aún: queda pendiente y se reintenta en AlEntrarEnEncuentro
			Bootstrap.Log("salida: «@Global_BB» todavía no existe; las plazas extra de tienda quedan pendientes");
			return;
		}
		int actuales = 0;
		Variable<int> existente = ((Blackboard)globalBB).GetVariable<int>("ShopExtraSlots");
		if (existente != null)
		{
			actuales = existente.value;
		}
		globalBB.SetValue("ShopExtraSlots", actuales + _plazasTiendaPendientes);
		Bootstrap.Log($"salida: plazas extra de tienda {actuales} → {actuales + _plazasTiendaPendientes} (+{_plazasTiendaPendientes})");
		_plazasTiendaPendientes = 0;
	}

	private static void RecetasDeCampana(SerializedGame partida, Dcamp c)
	{
		if (partida == null || c.RecetasDisponibles == null)
		{
			return;
		}
		int num = 0;
		foreach (string idReceta in c.RecetasDisponibles)
		{
			if (string.IsNullOrEmpty(idReceta))
			{
				continue;
			}
			RecipeModel receta = null;
			try
			{
				receta = UserCollectionManager.GetRecipe(idReceta, false);
			}
			catch
			{
			}
			if ((UnityEngine.Object)(object)receta == (UnityEngine.Object)null)
			{
				Bootstrap.Log("  receta de campaña «" + idReceta + "»: no existe");
				continue;
			}
			FFGTools.AddUniqueItem<string>((ICollection<string>)partida.AvailableRecipeIds, ((ModelBase)receta).Id);
			num++;
		}
		if (num > 0)
		{
			Bootstrap.Log($"recetas de campaña: {num} disponibles al empezar");
		}
	}

	// v0.1.14C.014: Los objetos que la campaña ofrece al empezar (.dcamp «AvailableItemIds»),
	// reflejados en partida.AvailableItemIds — el mismo esquema que las recetas.
	private static void ObjetosDeCampana(SerializedGame partida, Dcamp c)
	{
		if (partida == null || c.ObjetosDisponibles == null)
		{
			return;
		}
		int num = 0;
		foreach (string idObjeto in c.ObjetosDisponibles)
		{
			if (string.IsNullOrEmpty(idObjeto))
			{
				continue;
			}
			if (!ExisteObjeto(idObjeto))
			{
				Bootstrap.Log("  objeto de campaña «" + idObjeto + "»: no existe");
				continue;
			}
			FFGTools.AddUniqueItem<string>((ICollection<string>)partida.AvailableItemIds, idObjeto);
			num++;
		}
		if (num > 0)
		{
			Bootstrap.Log($"objetos de campaña: {num} disponibles al empezar");
		}
	}

	private static bool ExisteObjeto(string id)
	{
		try
		{
			List<ItemModel> lista = UserCollectionManager.GetAllItemModels(true)?.ToList();
			if (lista != null && lista.Any((ItemModel m) => ((ModelBase)m).Id == id))
			{
				return true;
			}
			return (UnityEngine.Object)(object)UserCollectionManager.GetLoot(id, false) != (UnityEngine.Object)null;
		}
		catch
		{
			return false;
		}
	}

	public static string EmpezarPartida(Dcamp c, MonoBehaviour anfitrion)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected Obj, but got Unknown
		try
		{
			int firstFreeIndex = SingletonBehaviour<SaveLoadController>.Instance.GetFirstFreeIndex();
			Abrir(c, anfitrion, firstFreeIndex, nueva: true);
			CampaignModel val = CampanaDelJuego(c);
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				return Textos.T("sin_campana_base");
			}
			SerializedGame val2 = new SerializedGame(((ModelBase)val).Id);
			val2.Initialize();
			val2.PartyName = c.NombreVisible;
			TodosLosHeroes(val2, "partida nueva");
			try
			{
				InventarioInicial(val2, c.Inicio);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("inventario de salida: " + ex.Message);
			}
			// v0.1.14C.026: xp, ShopExtraSlots y FeatRerollsRemaining de «start».
			try
			{
				ValoresDeInicio(val2, c.Inicio);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("valores de salida: " + ex.Message);
			}
			try
			{
				RecetasDeCampana(val2, c);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("recetas de campaña: " + ex.Message);
			}
			// v0.1.14C.014: los objetos «AvailableItemIds» del .dcamp entran también en la partida.
			try
			{
				ObjetosDeCampana(val2, c);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("objetos de campaña: " + ex.Message);
			}
			if (val2.FeatProgresses.Count == 0 && val2.RealCompletedFeats.Count == 0)
			{
				val2.SetPartyStartingFeats();
				Bootstrap.Log($"proezas de salida: {val2.FeatProgresses.Count} " + "(una por héroe del grupo)");
			}
			int num = 0;
			foreach (Dcamp.Nodo nodo in c.Nodos)
			{
				if (Estado.DebeAparecer(c, nodo))
				{
					MapaMundo.Registrar(c, nodo);
					FFGTools.AddUniqueItem<string>((ICollection<string>)val2.ActiveDestinationIds, nodo.Id);
					num++;
				}
			}
			if (num == 0)
			{
				return Textos.T("campana_sin_inicio");
			}
			SingletonBehaviour<GameData>.Instance.CurrentSaveIndex = firstFreeIndex;
			Bootstrap.Log("partida nueva de «" + c.NombreVisible + "» en la ranura " + $"{SingletonBehaviour<GameData>.Instance.CurrentSaveIndex} " + $"con {num} destinos de salida");
			SingletonBehaviour<LevelLoader>.Instance.LoadWorldMap(val2, true, false, false, false);
			_enCurso = null;
			_introPendiente = c.Intro;
			_intentosIntro = 0;
			return null;
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("no puedo empezar la partida: " + ex2);
			return ex2.Message;
		}
	}

	private static CampaignModel CampanaDelJuego(Dcamp c)
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		string text = (c.Metadatos?.Acto ?? "I").Trim().ToUpperInvariant();
		List<CampaignModel> list = UserCollectionManager.GetCampaigns(true).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		Act buscado = (Act)((text == "II") ? 1 : ((text == "III") ? 2 : 0));
		return list.FirstOrDefault((CampaignModel x) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return ((ModelBase)x).Act == buscado;
		}) ?? list.First();
	}

	private static void TodosLosHeroes(SerializedGame partida, string cuando)
	{
		List<string> list = partida?.UnavailableHeroes;
		if (list != null && list.Count != 0)
		{
			int count = list.Count;
			list.Clear();
			Bootstrap.Log($"{cuando}: desbloqueados {count} héroe(s) que la campaña oficial " + "deja cerrados al empezar");
		}
	}

	public static bool ReabrirSiHaceFalta(MonoBehaviour anfitrion)
	{
		if (Abierta != null)
		{
			return false;
		}
		try
		{
			GameData juego = SingletonBehaviour<GameData>.Instance;
			GameData val = juego;
			SerializedGame val2 = ((val != null) ? val.Data : null);
			List<string> activos = val2?.ActiveDestinationIds;
			if (activos == null || activos.Count == 0)
			{
				return false;
			}
			if (juego.CurrentSaveIndex <= 0)
			{
				return false;
			}
			if (juego.CurrentSaveIndex == _ranuraProbada)
			{
				return false;
			}
			_ranuraProbada = juego.CurrentSaveIndex;
			List<Dcamp> list = (from x in Dcamp.CargarTodas(Bootstrap.MapsFolder)
				where x.Nodos.Any((Dcamp.Nodo n) => activos.Contains(n.Id))
				select x).ToList();
			if (list.Count > 1)
			{
				Bootstrap.Log($"partida cargada: {list.Count} campañas tienen sus destinos " + "(" + string.Join(", ", list.Select((Dcamp x) => x.NombreVisible)) + ")");
			}
			Dcamp dcamp = list.FirstOrDefault((Dcamp x) => Progreso.HayProgreso(x, juego.CurrentSaveIndex));
			Dcamp[] array = ((dcamp == null) ? list.Take(1).ToArray() : new Dcamp[1] { dcamp });
			int num = 0;
			if (num < array.Length)
			{
				Dcamp dcamp2 = array[num];
				Bootstrap.Log("partida cargada: es «" + dcamp2.NombreVisible + "»; reabriéndola");
				Abrir(dcamp2, anfitrion, juego.CurrentSaveIndex, nueva: false);
				TodosLosHeroes(val2, "partida cargada");
				return true;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo reconocer la campaña de la partida: " + ex.Message);
		}
		return false;
	}

	public static void Cerrar()
	{
		_ranuraProbada = int.MinValue;
		if (Abierta != null)
		{
			MapaMundo.EncenderOficiales();
			MapaMundo.Limpiar();
			MapaMundo.OlvidarTienda();
			Abierta = null;
			Estado = null;
			_enCurso = null;
			_visitaEnCurso = null;
			Acciones.Estado = null;
			_introPendiente = null;
			_intentosIntro = 0;
			// v0.1.14C.026: las plazas de tienda pendientes no pasan de una campaña a otra
			_plazasTiendaPendientes = 0;
		}
	}

	public static void Sincronizar()
	{
		if (Abierta == null)
		{
			return;
		}
		try
		{
			MapaMundo.Sincronizar(Abierta, Estado);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo sincronizar el mapa: " + ex.Message);
		}
		if (_introPendiente != null)
		{
			Dcamp.Dialogo dialogo = Abierta.Dialogo_(_introPendiente);
			if (dialogo == null)
			{
				Bootstrap.Log("la campaña dice que abre con «" + _introPendiente + "», que no existe; se sigue sin intro");
				_introPendiente = null;
			}
			else if (Conversacion.Mostrar(Abierta, dialogo, null))
			{
				Bootstrap.Log("intro de la campaña: «" + dialogo.Id + "»");
				_introPendiente = null;
			}
			else if (++_intentosIntro >= 20)
			{
				Bootstrap.Log("no he conseguido sacar la intro «" + dialogo.Id + "» tras " + $"{20} intentos; se sigue sin ella");
				_introPendiente = null;
			}
		}
	}

	public static void EnLaCiudad()
	{
		if (Abierta == null || Estado == null)
		{
			return;
		}
		if (_visitaEnCurso != null)
		{
			if (!Estado.EstaCompletado(_visitaEnCurso))
			{
				return;
			}
			_visitaEnCurso = null;
		}
		if (!Conversacion.HayCuadro)
		{
			Dcamp.Nodo nodo = Abierta.Nodos.FirstOrDefault((Dcamp.Nodo x) => x != null && x.EnLaCiudad && !x.EsEscenario && !Estado.EstaCompletado(x.Id) && Estado.DebeAparecer(Abierta, x));
			if (nodo != null)
			{
				_visitaEnCurso = nodo.Id;
				Bootstrap.Log("visita a la ciudad: «" + (nodo.Nombre ?? nodo.Id) + "»");
				AlPulsarDestino(nodo.Id);
			}
		}
	}

	public static bool AlPulsarDestino(string idDestino)
	{
		if (Abierta == null)
		{
			return false;
		}
		Dcamp.Nodo n = Abierta.Nodo_(idDestino);
		if (n == null || (!n.EnLaCiudad && !MapaMundo.EsNuestro(idDestino)))
		{
			return false;
		}
		Bootstrap.Log("destino «" + (n.Nombre ?? n.Id) + "» (" + n.Tipo + ")");
		Action despues = () =>
		{
			Entrar(n);
		};
		Dcamp.Dialogo alLlegar = Abierta.Dialogo_(n.AlLlegar);
		Action action = ((alLlegar == null) ? despues : ((Action)(() =>
		{
			if (!Conversacion.Mostrar(Abierta, alLlegar, despues))
			{
				despues();
			}
		})));
		Dcamp.Dialogo dialogo = Abierta.Dialogo_(n.AlViajar);
		if (dialogo != null && Conversacion.Mostrar(Abierta, dialogo, action))
		{
			return true;
		}
		action();
		return true;
	}

	private static void Entrar(Dcamp.Nodo n)
	{
		if (!n.EsEscenario)
		{
			Completar(n);
			return;
		}
		string text = Abierta.RutaMapa(n);
		if (text == null)
		{
			Bootstrap.Log("el nodo «" + n.Id + "» apunta a «" + n.Mapa + "», que no está en la carpeta");
			return;
		}
		try
		{
			Dmap m = Dmap.Cargar(text);
			_enCurso = n;
			string text2 = Encuentro.Lanzar(m, _anfitrion);
			if (text2 != null)
			{
				_enCurso = null;
				Bootstrap.Log("no se pudo lanzar «" + n.Id + "»: " + text2);
			}
		}
		catch (Exception ex)
		{
			_enCurso = null;
			Bootstrap.Log("el mapa «" + n.Mapa + "» no se puede leer: " + ex.Message);
		}
	}

	public static void LanzarMapa(Dcamp c, string archivo)
	{
		Dcamp.Nodo nodo = c.Nodos.FirstOrDefault((Dcamp.Nodo x) => x.Mapa == archivo);
		if (nodo != null)
		{
			Entrar(nodo);
			return;
		}
		string text = Path.Combine(c.Carpeta ?? ".", archivo ?? "");
		if (!File.Exists(text))
		{
			Bootstrap.Log("no encuentro «" + archivo + "» en la carpeta de la campaña");
			return;
		}
		try
		{
			Encuentro.Lanzar(Dmap.Cargar(text), _anfitrion);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("«" + archivo + "» no se puede leer: " + ex.Message);
		}
	}

	public static void AlEntrarEnEncuentro()
	{
		// v0.1.14C.026: reintentar las plazas extra de tienda que «start» dejó pendientes
		try
		{
			AplicarPlazasTienda();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("plazas extra de tienda: " + ex.Message);
		}
		if (Abierta == null || _enCurso != null)
		{
			return;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		string text = ((instance == null) ? null : instance.Data?.CurrentDestinationId);
		if (string.IsNullOrEmpty(text) || !MapaMundo.EsNuestro(text))
		{
			return;
		}
		Dcamp.Nodo nodo = Abierta.Nodo_(text);
		if (nodo == null || !nodo.EsEscenario)
		{
			return;
		}
		string text2 = Abierta.RutaMapa(nodo);
		if (text2 == null)
		{
			Bootstrap.Log("«" + nodo.Id + "» apunta a «" + nodo.Mapa + "», que no está en la carpeta");
			return;
		}
		try
		{
			Dmap dmap = Dmap.Cargar(text2);
			_enCurso = nodo;
			Bootstrap.Log("montando «" + dmap.NombreVisible + "» sobre la escena cargada por el juego");
			_anfitrion.StartCoroutine(Montar(dmap));
		}
		catch (Exception ex)
		{
			Bootstrap.Log("el mapa «" + nodo.Mapa + "» no se puede leer: " + ex.Message);
		}
	}

	public static IEnumerator Llegada()
	{
		Dcamp.Nodo n = _enCurso;
		if (Abierta == null || n == null)
		{
			yield break;
		}
		string[] array = new string[2] { n.AlViajar, n.AlLlegar };
		foreach (string id in array)
		{
			Dcamp.Dialogo dialogo = Abierta.Dialogo_(id);
			if (dialogo == null)
			{
				continue;
			}
			bool cerrado = false;
			if (!Conversacion.Mostrar(Abierta, dialogo, () =>
			{
				cerrado = true;
			}))
			{
				Bootstrap.Log("«" + dialogo.Id + "» no se ha podido enseñar al llegar a «" + n.Id + "»");
			}
			else
			{
				float limite = Time.unscaledTime + 600f;
				while (!cerrado && Time.unscaledTime < limite && _enCurso == n)
				{
					yield return null;
				}
			}
		}
	}

	private static IEnumerator Montar(Dmap m)
	{
		return Encuentro.Preparar(m, _anfitrion);
	}

	public static void AlVolverDelEncuentro(bool victoria)
	{
		if (Abierta != null && _enCurso != null)
		{
			Dcamp.Nodo enCurso = _enCurso;
			_enCurso = null;
			if (!victoria)
			{
				Bootstrap.Log("«" + enCurso.Id + "» se perdió: el nodo sigue disponible");
			}
			else
			{
				Completar(enCurso);
			}
		}
	}

	private static void Completar(Dcamp.Nodo n)
	{
		Estado.Completar(n.Id);
		Recompensar(n);
		Dcamp.Dialogo dialogo = Abierta.Dialogo_(n.AlCompletar);
		if (dialogo == null || !Conversacion.Mostrar(Abierta, dialogo, Sincronizar))
		{
			Sincronizar();
		}
	}

	private static void Recompensar(Dcamp.Nodo n)
	{
		Dcamp.Recompensa premios = n.Premios;
		if (premios != null)
		{
			string[] array = premios.Objetos ?? new string[0];
			foreach (string objeto in array)
			{
				Acciones.Ejecutar(Abierta, new List<Dcamp.Accion>
				{
					new Dcamp.Accion
					{
						Que = "giveItem",
						Objeto = objeto,
						Cantidad = 1
					}
				}, null);
			}
			if (premios.Materiales > 0)
			{
				Acciones.Ejecutar(Abierta, new List<Dcamp.Accion>
				{
					new Dcamp.Accion
					{
						Que = "giveMaterials",
						N = premios.Materiales
					}
				}, null);
			}
			if (premios.Oro > 0)
			{
				Acciones.Ejecutar(Abierta, new List<Dcamp.Accion>
				{
					new Dcamp.Accion
					{
						Que = "giveGold",
						N = premios.Oro
					}
				}, null);
			}
		}
	}
}
