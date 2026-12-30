using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FFG.Core;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class Tablero
{
	private static readonly string[] BUNDLES = new string[2] { "d3/coreset/tiles", "d3/dle04/tiles" };

	private static readonly Dictionary<string, string> TERRENO_LOSETA = new Dictionary<string, string>
	{
		["platform"] = "d3/terrain/platform&vault/platform.prefab",
		["vault"] = "d3/terrain/platform&vault/vault.prefab"
	};

	private const float ALTURA_NIVEL = 1f;

	private const float MARGEN_CAMARA = 6f;

	private const float MINIMO_CAMARA = 15f;

	private const float ESPERA_ENCUENTRO = 300f;

	private const string APARTADAS = "@LosetasDeLaEscenaBase";

	private static readonly List<GameTile> _puestas = new List<GameTile>();

	// v0.1.14C.074: losetas RETIRADAS de verdad por `Quitar`/`QuatarLoseta(s)` (removeRoom/removeTile/clearBoard) — esas no vuelven jamás. Se distingue así del plegado por «Atrás» (`DeshacerGrupo`/`DeshacerRevelacion`), que las deja como losetas ocultas válidas: los guards que leían `_puestas.Contains(t)` confundían ambos casos y, al reabrir una sala plegada, no salía («la loseta se quitó antes de salir»).
	private static readonly HashSet<GameTile> _retiradasDeLaMesa = new HashSet<GameTile>();
	// v0.1.14C.081 (#1): pieza que originó el lote del PRIMER paso de su revelación (la puerta «Opens Door 2») — un
	// fold completo (`DeshacerRevelacion`, lote plegado por entero) reabre su USO para poder volver a interactuarla
	// (antes la acción venía CONSUMIDA y `[055]` se negaba: la puerta quedaba abierta sin vuelta).
	private static Objetos.EnMesa _batchUsadoOrigen;

	// v0.1.14C.081 (#2): el lote de losetas del batch que dio origen al recorrido de TERRENO en curso — un «Atrás» sobre
	// el PRIMER paso (p.ej. Escalera, con la entrada anterior sellada .061) ya no re-presenta su propio cuadro (.080):
	// devuelve el control al paso de loseta anterior del lote (`UnaLoseta` de 13B), des-confirmando la última loseta
	// visible y re-abriendo su cuadro «poned_losetas» con el epoch vigente. `.077/.079` siguen valiendo: un plegado
	// entre medias mueve el epoch y aborta este cruce. `null` = sin lote al que volver (p.ej. standalone) → .080 intacto.
	private static List<GameTile> _batchPasoTerreno;


	// v0.1.14C.077: epoch de plegados por grupo. Cada DeshacerGrupo/DeshacerRevelacion la incrementa; RevelarUnaAUna y UnaLoseta capturan la suya al empezar y abortan si cambia (un «Atrás» caído a mitad de revelación). Los .057-.062 ya daban cuenta del plegado como entrada cerrada (.058), pero las COROUTINAS en vuelo no tenían referencia: esta es la garantía estructural.
	private static Dictionary<string, int> _epochGrupo = new Dictionary<string, int>();

	private static int EpochGrupo(string grupo)
	{
		int num;
		return (grupo == null) ? (-1) : ((!_epochGrupo.TryGetValue(grupo, out num)) ? 0 : num);
	}

	// v0.1.14C.077: si el plegado cayó con la revelación en marcha, cierra el cuadro «poned_losetas» huérfano para que UnaLoseta no quede esperando para siempre.
	private static void CerrarCuadroHuerfano(string grupo)
	{
		try
		{
			GuionBase.CerrarMensaje(GuionBase.Cola.Las_dos);
			Conversacion.Vaciar();
			Bootstrap.Log("[077] el plegado de \"" + grupo + "\" cerró el cuadro «poned_losetas» huérfano");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[077] no pude cerrar el cuadro huérfano: " + ex.Message);
		}
	}
	// v0.1.14C.023: sequence tracking for multi-tile batches (undo/back should go to previous tile)
	private static List<GameTile> _batchActual = null;
	private static int _indiceEnBatch = -1;
	private static bool hayDeshacerGlobal = false; // v0.1.14C.023: set by UnaLoseta when back pressed in batch
	// v0.1.14C.035: registro de revelación — un «back» durante la revelación de una sala (puerta / línea
	// de visión / ficha) despliega toda la revelación (losetas, callouts de texto, posiciones de bloqueo y
	// objetos revelados) en vez de reabrir el cuadro; cada revelación es un paso desandable.
	private static bool _batchEsRevelacion = false;
	private static string _revelacionGrupo = null;
	private static List<GameTile> _revelacionLote = null;

	private static readonly List<GameTile> _escaleras = new List<GameTile>();

	private static readonly List<GameTile> _puentes = new List<GameTile>();

	public static readonly Dictionary<(int, int), string> GrupoDeCasilla = new Dictionary<(int, int), string>();

	private static readonly Dictionary<(int, int, int), (string Grupo, bool Alfombra)> _salaPorPiso = new Dictionary<(int, int, int), (string, bool)>();

	private static readonly Dictionary<string, List<GameTile>> _ocultas = new Dictionary<string, List<GameTile>>();

	public static readonly List<string> PorColocar = new List<string>();

	public const float CAIDA = 1.45f;

	private static List<GameTile> _porCaer;

	// v0.1.14C.007: losetas que aún no les toca salir durante el reparto por etapas.
	// ReocultarPendientes() las reesconde si el juego las muestra sin ser su turno
	// (p.ej. al cerrar mensajes pendientes, en campañas se dispara «PerformUndo»
	// y el historial de visibilidad de cada GameVisibility restaura «visible»).
	private static List<GameTile> _repartiendo;

	private static float _ultimoAvisoReoculto;

	private static readonly Dictionary<string, List<Vector2Int>> _huellas = new Dictionary<string, List<Vector2Int>>();

	private static readonly Dictionary<GameTile, Dmap.TilePlacement> _fichaDe = new Dictionary<GameTile, Dmap.TilePlacement>();

	private static readonly Dictionary<GameTile, int> _numeroDe = new Dictionary<GameTile, int>();

	private static readonly HashSet<(int, int)> _quitadas = new HashSet<(int, int)>();

	private static readonly Dictionary<string, List<Dmap.Interactable>> _terrenoLuego = new Dictionary<string, List<Dmap.Interactable>>();

	private static readonly HashSet<(int, int)> _conLoseta = new HashSet<(int, int)>();

	public static bool Montado { get; private set; }

	public static bool EsNuestraEscena { get; private set; }

	public static IEnumerable<string> GruposOcultos => _ocultas.Keys.ToList();

	public static float AlturaDePiso(int piso)
	{
		return (float)((piso > 0) ? piso : 0) * 1f;
	}

	public static void Desmontado()
	{
		Montado = false;
	}

	public static void EsNuestra()
	{
		EsNuestraEscena = true;
	}

	public static void Fuera()
	{
		Montado = false;
		EsNuestraEscena = false;
	}

	private static List<Dmap.TilePlacement> EnOrdenDeMontaje(List<Dmap.TilePlacement> losetas, Dictionary<string, GameTile> catalogo)
	{
		if (losetas == null || losetas.Count == 0)
		{
			return losetas;
		}
		List<Dmap.TilePlacement> result = losetas.OrderBy(Etapa).ToList();
		int num = Enumerable.Count(losetas, (Dmap.TilePlacement l) => Etapa(l) == 0);
		int num2 = Enumerable.Count(losetas, (Dmap.TilePlacement l) => Etapa(l) == 1);
		Bootstrap.Log($"montaje por etapas, como el juego: {num} alfombra(s), " + $"{num2} loseta(s) de salida y {losetas.Count - num - num2} " + "en salas que aparecen luego");
		return result;
		int Etapa(Dmap.TilePlacement l)
		{
			string key = (l.Loseta ?? "").ToLowerInvariant();
			if (catalogo.TryGetValue(key, out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null && value.IsUnderlay)
			{
				return 0;
			}
			if (!string.IsNullOrEmpty(l.Grupo))
			{
				return 2;
			}
			return 1;
		}
	}

	public static IEnumerator Montar(Dmap m)
	{
		Montado = false;
		List<Dmap.TilePlacement> losetas = m.Tablero?.Losetas;
		if (losetas == null || losetas.Count == 0)
		{
			yield break;
		}
		float limite = Time.unscaledTime + 300f;
		float siguienteAviso = Time.unscaledTime + 15f;
		while (Time.unscaledTime < limite && !Listo())
		{
			if (Time.unscaledTime >= siguienteAviso)
			{
				siguienteAviso = Time.unscaledTime + 15f;
				Bootstrap.Log("esperando a que empiece el encuentro (¿hay una pantalla del juego pidiendo que pulses «Continuar»?)");
			}
			yield return null;
		}
		if (!Listo())
		{
			Bootstrap.Log("el encuentro no llegó a empezar; no monto el tablero del mapa");
			yield break;
		}
		// v0.1.14C.014: el encuentro ya es nuestro desde aquí — el vigilante (GuionBase.TirarMensajeAjeno)
		// debe empezar a trabajar también durante la carga del catálogo y el montaje, no solo al terminar.
		EsNuestra();
		Dictionary<string, GameTile> catalogo = new Dictionary<string, GameTile>();
		IEnumerator corrutina = Catalogo(catalogo);
		while (corrutina.MoveNext())
		{
			yield return corrutina.Current;
		}
		if (catalogo.Count == 0)
		{
			Bootstrap.Log("no he podido cargar ninguna loseta; dejo el tablero de la escena");
			yield break;
		}
		MedirHuellas(catalogo);
		List<Dmap.TilePlacement> list = losetas.ToList();
		losetas = EnOrdenDeMontaje(losetas, catalogo);
		GameController gc = SingletonBehaviour<GameController>.Instance;
		GameEncounter encuentro = gc.CurrentEncounter;
		Apartar(encuentro);
		List<GameTile> puestas = new List<GameTile>();
		_repartiendo = null;
		_ocultas.Clear();
		GrupoDeCasilla.Clear();
		_salaPorPiso.Clear();
		_conLoseta.Clear();
		_quitadas.Clear();
		_retiradasDeLaMesa.Clear(); // v0.1.14C.074: registro nuevo de retiros permanentes — se limpia con el resto del estado al (re)cargar el mapa.
		_terrenoLuego.Clear();
		_fichaDe.Clear();
		_numeroDe.Clear();
		foreach (Dmap.TilePlacement item in losetas)
		{
			GameTile val = Colocar(item, catalogo, ((Component)encuentro).transform);
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				continue;
			}
			puestas.Add(val);
			_fichaDe[val] = item;
			_numeroDe[val] = list.IndexOf(item);
			if (_huellas.TryGetValue((item.Loseta ?? "").ToLowerInvariant(), out var value))
			{
				int num = ((item.Pos != null && item.Pos.Length != 0) ? item.Pos[0] : 0);
				int num2 = ((item.Pos != null && item.Pos.Length > 1) ? item.Pos[1] : 0);
				foreach (Vector2Int item2 in value)
				{
					Vector2Int current2 = item2;
					Vector2Int val2 = GirarCelda(current2.x, current2.y, item.Rot);
					_conLoseta.Add((num + val2.x, num2 + val2.y));
					(int, int, int) key = (num + val2.x, num2 + val2.y, item.Altura);
					if (!_salaPorPiso.TryGetValue(key, out (string, bool) value2) || (value2.Item2 && !val.IsUnderlay))
					{
						_salaPorPiso[key] = (item.Grupo ?? "", val.IsUnderlay);
					}
				}
			}
			if (string.IsNullOrEmpty(item.Grupo))
			{
				continue;
			}
			Esconder(val);
			if (!_ocultas.TryGetValue(item.Grupo, out var value3))
			{
				value3 = (_ocultas[item.Grupo] = new List<GameTile>());
			}
			value3.Add(val);
			if (!_huellas.TryGetValue((item.Loseta ?? "").ToLowerInvariant(), out var value4))
			{
				continue;
			}
			int num3 = ((item.Pos != null && item.Pos.Length != 0) ? item.Pos[0] : 0);
			int num4 = ((item.Pos != null && item.Pos.Length > 1) ? item.Pos[1] : 0);
			foreach (Vector2Int item3 in value4)
			{
				Vector2Int current3 = item3;
				Vector2Int val3 = GirarCelda(current3.x, current3.y, item.Rot);
				GrupoDeCasilla[(num3 + val3.x, num4 + val3.y)] = item.Grupo;
			}
		}
		if (_ocultas.Count > 0)
		{
			Bootstrap.Log("losetas que aparecerán luego: " + string.Join(", ", _ocultas.Select((KeyValuePair<string, List<GameTile>> g) => $"{g.Key} ({g.Value.Count})")));
		}
		if (puestas.Count == 0)
		{
			Bootstrap.Log("ninguna loseta del mapa se pudo poner; el tablero se queda vacío");
			yield break;
		}
		Esconder(puestas);
		_porCaer = puestas;
		// v0.1.14C.007: pendientes (los que no son de sala oculta) para el barrido
		// ReocultarPendientes(); igual filtro que aplican Esconder/SoltarUnaAUna.
		_repartiendo = puestas.Where((GameTile x) => !EsDeSalaOculta(x)).ToList();
		EsNuestra();
		// v0.1.14C.013: Don't call SoltarUnaAUna here - let Encuentro control when tiles appear
		Montado = true;
		encuentro.AllTiles = puestas.ToArray();
		gc.ResetLineOfSightCoordinates();
		EsNuestra();
		MarcoTablero.Dibujar(puestas);
		_puestas.Clear();
		_puestas.AddRange(puestas);
		Correa(encuentro, puestas);
		Vector3 val4 = Centro(puestas);
		GameCamera cameraEncounter = SingletonBehaviour<GameSceneController>.Instance.CameraEncounter;
		if ((UnityEngine.Object)(object)cameraEncounter != (UnityEngine.Object)null)
		{
			cameraEncounter.FocusOn(val4);
		}
		Bootstrap.Log($"tablero del mapa montado: {puestas.Count} de {losetas.Count} losetas, " + $"{SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Count} casillas");
		// v0.1.14C.039: segunda pasada del barrido global a los 3 s de montado — si el vanilla
		// crea 'Border Line'/'QuestArea' después de empezar el encuentro, aquí ya existen.
		BarridoTardio();
		Comprobar(losetas, puestas);
	}

	private static void Correa(GameEncounter encuentro, List<GameTile> losetas)
	{
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)encuentro == (UnityEngine.Object)null)
		{
			return;
		}
		List<Vector3> list = (from c in losetas.Where((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null && ((Component)t).gameObject.activeSelf).SelectMany((GameTile t) => t.LocalGridCoords ?? new GameGridCoordinates[0])
			where (UnityEngine.Object)(object)c != (UnityEngine.Object)null
			select c).Select((GameGridCoordinates c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Component)c).transform.position;
		}).ToList();
		if (list.Count != 0)
		{
			float num = list.Min((Vector3 p) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return p.x;
			});
			float num2 = list.Max((Vector3 p) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return p.x;
			});
			float num3 = list.Min((Vector3 p) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return p.z;
			});
			float num4 = list.Max((Vector3 p) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return p.z;
			});
			Vector3 val = new Vector3((num + num2) / 2f, 0f, (num3 + num4) / 2f);
			float num5 = Mathf.Max(Mathf.Sqrt(Mathf.Pow((num2 - num) / 2f, 2f) + Mathf.Pow((num4 - num3) / 2f, 2f)) + 6f, 15f);
			encuentro.BoundsOrigin = val;
			encuentro.BoundsRadius = num5;
			Bootstrap.Log($"correa de la cámara: centro ({val.x:0.0}, {val.z:0.0}), " + $"radio {num5:0.0} (el tablero mide {num2 - num:0.0}×{num4 - num3:0.0})");
		}
	}

	private static void Comprobar(List<Dmap.TilePlacement> pedidas, List<GameTile> puestas)
	{
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < puestas.Count && i < pedidas.Count; i++)
			{
				Dmap.TilePlacement tilePlacement = pedidas[i];
				GameGridCoordinates[] localGridCoords = puestas[i].LocalGridCoords;
				if (localGridCoords == null || localGridCoords.Length == 0)
				{
					continue;
				}
				if (!_huellas.TryGetValue((tilePlacement.Loseta ?? "").ToLowerInvariant(), out var value) || value.Count == 0)
				{
					num2++;
					continue;
				}
				int num3 = ((tilePlacement.Pos != null && tilePlacement.Pos.Length != 0) ? tilePlacement.Pos[0] : 0);
				int num4 = ((tilePlacement.Pos != null && tilePlacement.Pos.Length > 1) ? tilePlacement.Pos[1] : 0);
				HashSet<Vector2Int> esperadas = new HashSet<Vector2Int>();
				foreach (Vector2Int item in value)
				{
					Vector2Int current = item;
					Vector2Int val = GirarCelda(current.x, current.y, tilePlacement.Rot);
					esperadas.Add(new Vector2Int(num3 + val.x, num4 + val.y));
				}
				HashSet<Vector2Int> reales = new HashSet<Vector2Int>();
				GameGridCoordinates[] array = localGridCoords;
				foreach (GameGridCoordinates val2 in array)
				{
					if (!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null) && !val2.OutOfBounds)
					{
						reales.Add(new Vector2Int(Mathf.RoundToInt(((Component)val2).transform.position.x), -Mathf.RoundToInt(((Component)val2).transform.position.z)));
					}
				}
				if (reales.SetEquals(esperadas))
				{
					continue;
				}
				num++;
				if (num <= 5)
				{
					List<Vector2Int> list = esperadas.Where((Vector2Int c) =>
					{
						//IL_0006: Unknown result type (might be due to invalid IL or missing references)
						return !reales.Contains(c);
					}).Take(4).ToList();
					List<Vector2Int> list2 = reales.Where((Vector2Int c) =>
					{
						//IL_0006: Unknown result type (might be due to invalid IL or missing references)
						return !esperadas.Contains(c);
					}).Take(4).ToList();
					Bootstrap.Log($"  âœ— «{tilePlacement.Loseta}» rot {tilePlacement.Rot} en {num3},{num4}: pedía {esperadas.Count} " + $"casillas y ocupa {reales.Count}; " + $"{list.Count} sin cubrir ({Lista(list)}) y " + $"{list2.Count} de más ({Lista(list2)})");
				}
			}
			if (num2 > 0)
			{
				Bootstrap.Log($"  {num2} loseta(s) sin huella medida: no se han podido comprobar");
			}
			if (num > 0)
			{
				Bootstrap.Log($"AVISO: {num} loseta(s) NO están donde dice el mapa. El tablero " + "no se parecerá al del editor y los objetos quedarán fuera de la rejilla.");
				Dmap.TilePlacement l0 = pedidas[0];
				int px = ((l0.Pos != null && l0.Pos.Length != 0) ? l0.Pos[0] : 0);
				int py = ((l0.Pos != null && l0.Pos.Length > 1) ? l0.Pos[1] : 0);
				List<Vector2Int> celdas = (puestas[0].LocalGridCoords ?? new GameGridCoordinates[0]).Where((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && !c.OutOfBounds).Select((Func<GameGridCoordinates, Vector2Int>)((GameGridCoordinates c) =>
				{
					//IL_0006: Unknown result type (might be due to invalid IL or missing references)
					//IL_001b: Unknown result type (might be due to invalid IL or missing references)
					//IL_002b: Unknown result type (might be due to invalid IL or missing references)
					return new Vector2Int(Mathf.RoundToInt(((Component)c).transform.position.x), -Mathf.RoundToInt(((Component)c).transform.position.z));
				})).ToList();
				_huellas.TryGetValue((l0.Loseta ?? "").ToLowerInvariant(), out var value2);
				List<Vector2Int> celdas2 = ((IEnumerable<Vector2Int>)(value2 ?? new List<Vector2Int>())).Select((Func<Vector2Int, Vector2Int>)((Vector2Int c) =>
				{
					//IL_0019: Unknown result type (might be due to invalid IL or missing references)
					//IL_001e: Unknown result type (might be due to invalid IL or missing references)
					//IL_003b: Unknown result type (might be due to invalid IL or missing references)
					Vector2Int val3 = GirarCelda(c.x, c.y, l0.Rot);
					return new Vector2Int(px + val3.x, py + val3.y);
				})).ToList();
				Bootstrap.Log($"«{l0.Loseta}» rot {l0.Rot} puesta en {px},{py}" + "\n    pedía: " + Lista(celdas2) + "\n    ocupa: " + Lista(celdas));
			}
			else
			{
				Bootstrap.Log("  las losetas están donde dice el mapa âœ“");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("comprobando el tablero: " + ex.Message);
		}
	}

	private static string Lista(IEnumerable<Vector2Int> celdas)
	{
		return string.Join(" ", from c in celdas
			orderby c.y, c.x
			select $"{c.x},{c.y}");
	}

	public static bool SalaEnPiso(int x, int y, int piso, out string sala)
	{
		sala = null;
		if (!_salaPorPiso.TryGetValue((x, y, piso), out (string, bool) value))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(value.Item1))
		{
			(sala, _) = value;
		}
		return true;
	}

	private static GameTile Colocar(Dmap.TilePlacement l, Dictionary<string, GameTile> catalogo, Transform padre)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		string key = (l.Loseta ?? "").ToLowerInvariant();
		if (!catalogo.TryGetValue(key, out var value))
		{
			Bootstrap.Log("  loseta desconocida: " + l.Loseta);
			return null;
		}
		GameObject val = UnityEngine.Object.Instantiate<GameObject>(((Component)value).gameObject, padre);
		((UnityEngine.Object)val).name = ((UnityEngine.Object)value).name;
		val.transform.rotation = Quaternion.Euler(0f, (float)l.Rot, 0f);
		val.SetActive(true);
		GameTile component = val.GetComponent<GameTile>();
		Alinear(component, l);
		Encender(val);
		// v0.1.14C.019: las losetas que pone el mod YA NO se excluyen del sistema de deshacer.
		// Se eliminó «IgnoreUndoSystem = true» para que «UndoController» registre los cambios de
		// visibilidad y el botón de deshacer del juego vuelva a funcionar para las losetas puestas
		// por el mod. Para evitar el bug antiguo (que «PerformUndo» revelara todas las losetas
		// ocultas de golpe al cerrar mensajes pendientes en campaña), «DescentForgeRuntime.Update»
		// ahora llama a «Tablero.ReocultarPendientes()» tras cada deshacer, que vuelve a esconder
		// cualquier loseta pendiente que se haya mostrado fuera de turno.
		foreach (GameVisibility vis in val.GetComponentsInChildren<GameVisibility>(true))
		{
			vis.IgnoreUndoSystem = false;
		}
		return component;
	}

	private static void Alinear(GameTile loseta, Dmap.TilePlacement l)
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		GameGridCoordinates[] localGridCoords = loseta.LocalGridCoords;
		if (localGridCoords == null || localGridCoords.Length == 0)
		{
			return;
		}
		int num = ((l.Pos != null && l.Pos.Length != 0) ? l.Pos[0] : 0);
		int num2 = ((l.Pos != null && l.Pos.Length > 1) ? l.Pos[1] : 0);
		GameGridCoordinates val = localGridCoords.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && c.LocalCoordinates.x == 0 && c.LocalCoordinates.y == 0) ?? localGridCoords.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null);
		if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null))
		{
			Vector2Int val2 = GirarCelda(val.LocalCoordinates.x, -val.LocalCoordinates.y, l.Rot);
			float num3 = num + val2.x;
			float num4 = -(num2 + val2.y);
			float num5 = (float)l.Altura * 1f;
			if (loseta.IsUnderlay)
			{
				num5 -= 0.1f;
				Bootstrap.Log($"  alfombra {((UnityEngine.Object)loseta).name} a Y={num5:0.00}");
			}
			Vector3 position = ((Component)val).transform.position;
			Transform transform = ((Component)loseta).transform;
			transform.position = new Vector3(transform.position.x + (num3 - position.x), num5, transform.position.z + (num4 - position.z));
			Vector3 position2 = ((Component)val).transform.position;
			transform.position += new Vector3(Mathf.Round(position2.x) - position2.x, 0f, Mathf.Round(position2.z) - position2.z);
		}
	}

	private static void Encender(GameObject loseta)
	{
		GameVisibility[] componentsInChildren = loseta.GetComponentsInChildren<GameVisibility>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].SetVisibility(true, false);
		}
	}

	private static bool EsDeSalaOculta(GameTile t)
	{
		return _ocultas.Values.Any((List<GameTile> g) => g?.Contains(t) ?? false);
	}

	private static void Esconder(List<GameTile> losetas)
	{
		foreach (GameTile loseta in losetas)
		{
			if (!((UnityEngine.Object)(object)loseta == (UnityEngine.Object)null) && !EsDeSalaOculta(loseta))
			{
				GameVisibility component = ((Component)loseta).GetComponent<GameVisibility>();
				if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
				{
					component.SetVisibility(false, false);
				}
				else
				{
					((Component)loseta).gameObject.SetActive(false);
				}
			}
		}
	}

	// v0.1.14C.007: barrido de seguridad durante el reparto por etapas: las losetas que aún no les
	// toca salir (_repartiendo) deben seguir ocultas. Si el juego muestra alguna fuera de turno —p.ej.
	// un «PerformUndo» del sistema de deshacer al cerrar mensajes pendientes— se vuelve a esconder.
	// Solo actúa sobre _repartiendo (ninguna loseta de sala oculta: quedan excluidas en Montar), así
	// que ni toca el reparto normal ni las revelaciones posteriores por salas/objetivos.
	public static void ReocultarPendientes()
	{
		if (_repartiendo == null || _repartiendo.Count == 0)
		{
			return;
		}
		List<GameTile> visibles = null;
		foreach (GameTile loseta in _repartiendo)
		{
			if ((UnityEngine.Object)(object)loseta == (UnityEngine.Object)null || EsDeSalaOculta(loseta))
			{
				continue;
			}
			GameVisibility component = ((Component)loseta).GetComponent<GameVisibility>();
			bool visibleo = ((UnityEngine.Object)(object)component != (UnityEngine.Object)null) ? component.IsVisible : ((Component)loseta).gameObject.activeInHierarchy;
			if (!visibleo)
			{
				continue;
			}
			if (visibles == null)
			{
				visibles = new List<GameTile>();
			}
			visibles.Add(loseta);
		}
		if (visibles == null)
		{
			return;
		}
		Esconder(visibles);
		if (Time.unscaledTime - _ultimoAvisoReoculto > 1f)
		{
			_ultimoAvisoReoculto = Time.unscaledTime;
			Bootstrap.Log("el juego mostró " + visibles.Count + " loseta(s) que aún no les tocaba; se vuelven a esconder");
		}
	}

		public static IEnumerator SoltarUnaAUna()
	{
		List<GameTile> porCaer = _porCaer;
		if (porCaer == null || porCaer.Count == 0)
		{
			_porCaer = null;
			yield break;
		}
		if ((UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion == (UnityEngine.Object)null)
		{
			yield return (object)new WaitForSeconds(Soltar());
			yield break;
		}
		_porCaer = null;
		int epoca = Partida.Epoca;
		
		// v0.1.14C.046 (Fase 4 del diario de colocaciones): el abandono pasa a ser PASOS DEL DIARIO — una loseta
		// por `PasoLoseta`, presentadas todas con `Diario.Recorrer` (la misma máquina que la Fase 3 para objetos).
		// «Continuar» confirma y avanza; «back» deshace la loseta actual (oculta, sin contorno) y —si hay paso
		// previo— la anterior se rehace con su cámara/sonido/contorno; en el primero solo deshace y vuelve a
		// presentar (.021 clásico). La guardia de época y el orden del lote los lleva ahora `Diario.Recorrer`,
		// por eso ya NO se toca `_batchActual` / `_indiceEnBatch` / `hayDeshacerGlobal`: esas banderas (.023/.035)
		// quedan SOLO para el camino de revelación de salas (`RevelarUnaAUna` + `UnaLoseta`), que las sigue usando
		// tal cual (misma decisión que tomó la Fase 3 con `_tandaActual`). El lote se limpia igual que antes
		// (`_repartiendo.Remove`) y el retardo final de 1,45 s se conserva después del `Recorrer`.
		List<GameTile> lote = new List<GameTile>();
		foreach (GameTile item in porCaer)
		{
			if (!((UnityEngine.Object)(object)item == (UnityEngine.Object)null) && !EsDeSalaOculta(item))
			{
				_repartiendo.Remove(item);
				lote.Add(item);
			}
		}
		List<Paso> pasos = new List<Paso>();
		for (int i = 0; i < lote.Count; i++)
		{
			pasos.Add(PasoLoseta(lote[i]));
		}
		Bootstrap.Log("[diario] abandono: presentando " + pasos.Count + " loseta(s) como pasos del diario");
		yield return Diario.Recorrer((MonoBehaviour)DescentForgeRuntime.Anfitrion, pasos, null);
		if (!Settings.SkipAnimations && epoca == Partida.Epoca)
		{
			yield return (object)new WaitForSeconds(1.45f);
		}
	}

	// v0.1.14C.046 (Fase 4 del diario de colocaciones): una loseta del abandono como PASO DEL DIARIO — espejo
	// fiel del tronco visible de `UnaLoseta` con `deSala:false` (:1238-1279: `ReocultarPendientes`, `Aparecer(t,
	// !Settings.SkipAnimations, false)`, `Correa(encuentro, _puestas)`, enfoque vía `CameraEncounter.FocusOn(
	// Centro(...))` con su try/catch, `Sonar()` y contorno con su try/catch .043), ahora en par
	// `Aplicar`/`Revertir` para `Diario.Recorrer`. «Back» repite el deshacer clásico (:1289-1307): quita el
	// contorno (try/catch vacío como el original) y oculta la loseta (`SetVisibility(false,false)` si tiene
	// `GameVisibility`, si no `SetActive(false)`). El paso se construye ANTES de presentar (contrato de Fase 3);
	// aquí no hay guardia de época porque `Diario.Recorrer` ya descarta lotes obsoletos (.041), y la captura del
	// nombre es la misma que usa el cuadro (`(((UnityEngine.Object)t).name ?? "").Trim()`).
	private static Paso PasoLoseta(GameTile t)
	{
		string nombre = ((UnityEngine.Object)(object)t == (UnityEngine.Object)null) ? "?" : ((((UnityEngine.Object)(object)t).name ?? "").Trim());
		Paso paso = new Paso();
		paso.Titulo = Textos.T("poned_losetas", nombre);
		paso.Aplicar = () =>
		{
			if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
			{
				return;
			}
			ReocultarPendientes(); // v0.1.14C.007: las demás pendientes siguen ocultas cuando sale esta loseta
			Aparecer(t, !Settings.SkipAnimations, false);
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			GameController instance2 = SingletonBehaviour<GameController>.Instance;
			Correa((instance2 != null) ? instance2.CurrentEncounter : null, _puestas);
			try
			{
				if (instance != null)
				{
					GameCamera cameraEncounter = instance.CameraEncounter;
					if (cameraEncounter != null)
					{
						cameraEncounter.FocusOn(Centro(new List<GameTile> { t }));
					}
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("[diario] enfocando la loseta " + nombre + ": " + ex.Message);
			}
			Sonar();
			try
			{
				if (instance != null)
				{
					instance.AddOutline(((Component)t).gameObject);
				}
			}
			catch (Exception ex2)
			{
				Bootstrap.Log("[diario] resaltando la loseta " + nombre + ": " + ex2.Message);
			}
			Bootstrap.Log("[diario] loseta " + nombre + " presentada");
		};
		paso.Confirmar = () => // Continuar: quita el contorno de la loseta; la loseta se queda visible
		{
			if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
			{
				return;
			}
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			if (instance != null)
			{
				try { instance.RemoveOutline(((Component)t).gameObject); }
				catch { }
			}
		};
		paso.Revertir = () =>
		{
			if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
			{
				return;
			}
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			try
			{
				if (instance != null)
				{
					instance.RemoveOutline(((Component)t).gameObject);
				}
			}
			catch
			{
			}
			GameVisibility visibilidad = ((Component)t).GetComponent<GameVisibility>();
			if ((UnityEngine.Object)(object)visibilidad != (UnityEngine.Object)null)
			{
				visibilidad.SetVisibility(false, false);
			}
			else
			{
				((Component)t).gameObject.SetActive(false);
			}
			Bootstrap.Log("[diario] loseta " + nombre + " deshecha (back)");
		};
		paso.Reanudable = true; // v0.1.14C.068: conmutación idempotente visible/oculta — «Atrás» puede cruzar hacia esta entrada aunque el paseo ya esté sellado (.061).
		return paso;
	}

	// v0.1.14C.046 (Fase 4 del diario de colocaciones): una pieza de terreno como PASO DEL DIARIO — espejo fiel
	// del cuerpo de `PonerTerreno(tipo, celda, altura, rot)` (:1821-1875): consumo de la reserva (aquí por
	// IDENTIDAD de la pieza, no por cabeza: es la misma semántica «consume una de esta reserva» pero permite al
	// revertir devolverla exactamente donde estaba), reparent al encuentro actual con worldPositionStays,
	// `SetActive(true)`, rotación Y = `rot`, `Esquina(val, rot)` + `Alinear(val, new Dmap.TilePlacement {...})`,
	// `Encender(...)`, contorno con try/catch (.043), `Caer(new List<GameTile> { val })` (captura en closure del
	// paso — `Paso.Aplicar` es un `Action` sin duración propia, así que la caída se presenta como parte de la
	// aplicación; el retardo global lo sigue gestionando el llamante) y registro con `Registrar(currentEncounter,
	// val)` + `ComprobarTerreno(tipo, val, celda, rot)`. El par `Aplicar`/`Revertir` vive en closures sobre la
	// pieza capturada; el revertir (`QuitarTerrenoDevuelto`) restaura reserva (reinsertando en su índice original),
	// contorno, AllTiles, visibilidad y rejilla. La firma bool original de `PonerTerreno` ya sin llamantes desde
	// v0.1.14C.053 se ELIMINÓ en v0.1.14C.054 (fix #3 D): los dos llamantes automáticos (`Objetos.Poner` y la
	// ruta del terreno pendiente) construyen sus pasos vía `PasoTerrenoPara` / `PasosTerrenoDe`, y el contorno
	// queda así únicamente en `PasoTerreno.Aplicar` (el `AddOutline` de `PonerTerreno` lo habría duplicado).
	private static Paso PasoTerreno(string tipo, GameTile val, int[] celda, int altura, int rot)
	{
		List<GameTile> reserva = ((tipo == "Bridge") ? _puentes : _escaleras);
		// Capturas de revertir: dónde se cogerá la pieza (para devolverla a su índice), su transform padre y su
		// rotación tal como estaban en la reserva. `indiceReserva` es mutable porque el consumo real ocurre en
		// `Aplicar` (aunque normalmente el llamante consume por cabeza antes de crear el paso).
		int indiceReserva = reserva.IndexOf(val);
		Transform padreReserva = ((UnityEngine.Object)(object)((Component)val).transform == (UnityEngine.Object)null) ? null : ((Component)val).transform.parent;
		Quaternion rotacionReserva = ((UnityEngine.Object)(object)((Component)val).transform == (UnityEngine.Object)null) ? Quaternion.identity : ((Component)val).transform.rotation;
		Paso paso = new Paso();
		paso.Titulo = Textos.T("poner_terreno", tipo);
		paso.Aplicar = () =>
		{
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null || celda == null || celda.Length < 2)
			{
				return;
			}
			int i = reserva.IndexOf(val);
			if (i >= 0)
			{
				reserva.RemoveAt(i);
				indiceReserva = i;
			}
			else
			{
				// v0.1.14C.054 (fix #3 E.2): la pieza ya no está en la reserva al presentarse — se colocaría sin
				// consumirla y un segundo paso del mismo lote podría reutilizar otra copia; que se vea en el log.
				Bootstrap.Log("[diario] «" + tipo + "» ya no estaba en la reserva al aplicarse (fuera de índice); se coloca igualmente");
			}
			try
			{
				GameEncounter currentEncounter = SingletonBehaviour<GameController>.Instance.CurrentEncounter;
				((Component)val).transform.SetParent(((Component)currentEncounter).transform, true);
				((Component)val).gameObject.SetActive(true);
				((Component)val).transform.rotation = Quaternion.Euler(0f, (float)rot, 0f);
				Vector2Int val2 = Esquina(val, rot);
				Alinear(val, new Dmap.TilePlacement
				{
					Pos = new int[2]
					{
						celda[0] - val2.x,
						celda[1] - val2.y
					},
					Altura = altura,
					Rot = rot
				});
				Encender(((Component)val).gameObject);
				try
				{
					GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
					if (instance != null)
					{
						instance.AddOutline(((Component)val).gameObject);
					}
				}
				catch (Exception exOutline)
				{
					Bootstrap.Log("[diario] contorno de " + tipo + ": " + exOutline.Message);
				}
				Caer(new List<GameTile> { val });
				Registrar(currentEncounter, val);
				ComprobarTerreno(tipo, val, celda, rot);
				Bootstrap.Log("[diario] " + tipo + " colocada en " + celda[0] + "," + celda[1] + (altura > 0 ? " (altura " + altura + ")" : ""));
			}
			catch (Exception ex)
			{
				Bootstrap.Log("[diario] no puedo colocar la pieza de terreno: " + ex.Message);
			}
		};
		paso.Confirmar = () => // Continuar: quita el contorno de la pieza; la pieza se queda colocada
		{
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				return;
			}
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			if (instance != null)
			{
				try { instance.RemoveOutline(((Component)val).gameObject); }
				catch { }
			}
		};
		paso.Revertir = () => QuitarTerrenoDevuelto(val, tipo, indiceReserva, padreReserva, rotacionReserva);
		paso.Reanudable = true; // v0.1.14C.068: Aplicar consume reserva (con guarda IndexOf) y Revertir la reintegra (con guarda Contains+índice); Registrar deduplica AllTiles — el par es reejecutable sin duplicar estado.
		return paso;
	}

	// v0.1.14C.046 (Fase 4 del diario de colocaciones): revertir la colocación de una pieza de terreno — el
	// «back» del `PasoTerreno`. Devuelve la pieza a su reserva en el índice original (`indiceReserva`: la
	// reserva se consume siempre por la cabeza en el camino clásico, así que reintegrarla al mismo lugar
	// mantiene ese contrato), quita el contorno (try/catch vacío como el deshacer de losetas .025/.043), la
	// borra de `CurrentEncounter.AllTiles` (mismo patrón que usa `AlDia()` :1808-1816 con `_puestas`), la
	// oculta (`SetVisibility(false,false)` si tiene `GameVisibility`, si no `SetActive(false)`) y la
	// re-parenta a su padre de reserva con su rotación original, restaurando el estado previo a la colocación.
	// La rejilla se sincroniza con `ResetLineOfSightCoordinates()` (la propia pieza ya deja de bloquear al
	// desactivarse). Todo envuelto en try/catch porque una demolición previa del encuentro puede haber
	// destruido la pieza (mismo patrón defensivo que `Objetos.PasoObjeto`).
	private static void QuitarTerrenoDevuelto(GameTile val, string tipo, int indiceReserva, Transform padreReserva, Quaternion rotacionReserva)
	{
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			List<GameTile> reserva = ((tipo == "Bridge") ? _puentes : _escaleras);
			if (!reserva.Contains(val))
			{
				if (indiceReserva >= 0 && indiceReserva < reserva.Count)
				{
					reserva.Insert(indiceReserva, val);
				}
				else
				{
					reserva.Add(val);
				}
			}
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			try
			{
				if (instance != null)
				{
					instance.RemoveOutline(((Component)val).gameObject);
				}
			}
			catch
			{
			}
			GameEncounter currentEncounter = SingletonBehaviour<GameController>.Instance.CurrentEncounter;
			List<GameTile> restauradas = new List<GameTile>();
			if (currentEncounter != null && currentEncounter.AllTiles != null)
			{
				foreach (GameTile item in currentEncounter.AllTiles)
				{
					if (!((UnityEngine.Object)(object)item == (UnityEngine.Object)null) && !ReferenceEquals((UnityEngine.Object)(object)item, (UnityEngine.Object)(object)val))
					{
						restauradas.Add(item);
					}
				}
				currentEncounter.AllTiles = restauradas.ToArray();
			}
			GameVisibility visibilidad = ((Component)val).GetComponent<GameVisibility>();
			if ((UnityEngine.Object)(object)visibilidad != (UnityEngine.Object)null)
			{
				visibilidad.SetVisibility(false, false);
			}
			else
			{
				((Component)val).gameObject.SetActive(false);
			}
			if ((UnityEngine.Object)(object)((Component)val).transform.parent == (UnityEngine.Object)null || padreReserva != null)
			{
				((Component)val).transform.SetParent(padreReserva, true);
			}
			((Component)val).transform.rotation = rotacionReserva;
			if (SingletonBehaviour<GameController>.Instance != null)
			{
				SingletonBehaviour<GameController>.Instance.ResetLineOfSightCoordinates();
			}
			Bootstrap.Log("[diario] " + tipo + " devuelta a la reserva (back)");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[diario] no puedo devolver la pieza de terreno: " + ex.Message);
		}
	}

	public static float Soltar()
	{
		List<GameTile> porCaer = _porCaer;
		_porCaer = null;
		// v0.1.14C.007: si no hay anfitrión se sueltan todas de golpe y el reparto
		// por etapas no existe; nada que vigilar.
		_repartiendo = null;
		if (porCaer == null || porCaer.Count == 0)
		{
			return 0f;
		}
		foreach (GameTile item in porCaer)
		{
			if (!((UnityEngine.Object)(object)item == (UnityEngine.Object)null) && !((Component)item).gameObject.activeSelf && !EsDeSalaOculta(item))
			{
				((Component)item).gameObject.SetActive(true);
			}
		}
		Anunciar(porCaer);
		return Caer(porCaer);
	}

	private static void Anunciar(List<GameTile> losetas)
	{
		try
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			foreach (GameTile loseta in losetas)
			{
				if (!((UnityEngine.Object)(object)loseta == (UnityEngine.Object)null) && ((Component)loseta).gameObject.activeSelf)
				{
					string text = (((UnityEngine.Object)loseta).name ?? "").Trim();
					if (text.Length != 0)
					{
						dictionary[text] = (dictionary.TryGetValue(text, out var value) ? value : 0) + 1;
					}
				}
			}
			if (dictionary.Count != 0)
			{
				IEnumerable<string> values = from kv in dictionary.OrderBy((KeyValuePair<string, int> kv) => kv.Key, StringComparer.OrdinalIgnoreCase)
					select (kv.Value <= 1) ? kv.Key : $"{kv.Value}× {kv.Key}";
				Conversacion.Aviso(Textos.T("poned_losetas", string.Join(", ", values)), null);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("anunciando las losetas: " + ex.Message);
		}
	}

	private static float Caer(List<GameTile> losetas)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		foreach (GameTile loseta in losetas)
		{
			if (!((UnityEngine.Object)(object)loseta == (UnityEngine.Object)null) && ((Component)loseta).gameObject.activeSelf)
			{
				GameVisibility component = ((Component)loseta).GetComponent<GameVisibility>();
				if (!((UnityEngine.Object)(object)component == (UnityEngine.Object)null))
				{
					component.AnimShow = (GameVisibility.VisibilityAnimationTypes)0;
					component.SetVisibility(true, true, GameVisibility.GetRandomAnimDelay());
					num++;
				}
			}
		}
		if (num == 0)
		{
			return 0f;
		}
		Sonar();
		if (!Settings.SkipAnimations)
		{
			return 1.45f;
		}
		return 0f;
	}

	private static void MedirHuellas(Dictionary<string, GameTile> catalogo)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		if (_huellas.Count > 0)
		{
			return;
		}
		try
		{
			GameObject val = new GameObject("@MidiendoHuellas");
			val.SetActive(false);
			foreach (KeyValuePair<string, GameTile> item in catalogo)
			{
				GameObject val2 = UnityEngine.Object.Instantiate<GameObject>(((Component)item.Value).gameObject, val.transform);
				val2.transform.localRotation = Quaternion.identity;
				GameGridCoordinates[] array = val2.GetComponent<GameTile>()?.LocalGridCoords;
				if (array == null || array.Length == 0)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)val2);
					continue;
				}
				GameGridCoordinates val3 = array.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && c.LocalCoordinates.x == 0 && c.LocalCoordinates.y == 0) ?? array.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null);
				if ((UnityEngine.Object)(object)val3 == (UnityEngine.Object)null)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)val2);
					continue;
				}
				Vector3 position = ((Component)val3).transform.position;
				List<Vector2Int> list = new List<Vector2Int>();
				GameGridCoordinates[] array2 = array;
				foreach (GameGridCoordinates val4 in array2)
				{
					if (!((UnityEngine.Object)(object)val4 == (UnityEngine.Object)null) && !val4.OutOfBounds)
					{
						list.Add(new Vector2Int(Mathf.RoundToInt(((Component)val4).transform.position.x - position.x), -Mathf.RoundToInt(((Component)val4).transform.position.z - position.z)));
					}
				}
				_huellas[item.Key] = list;
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)val2);
			}
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
			Bootstrap.Log($"huellas medidas: {_huellas.Count} losetas");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("midiendo las huellas: " + ex.Message);
		}
	}

	public static void VolcarHuellas()
	{
		if (_huellas.Count == 0)
		{
			Bootstrap.Log("todavía no hay huellas medidas: esto se pide dentro de un encuentro con el tablero de un mapa puesto");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder($"huellas reales de {_huellas.Count} losetas, medidas del juego:");
		foreach (KeyValuePair<string, List<Vector2Int>> item in _huellas.OrderBy((KeyValuePair<string, List<Vector2Int>> p) => p.Key))
		{
			stringBuilder.Append($"\nHUELLA {item.Key} {item.Value.Count} | " + string.Join(" ", item.Value.Select((Vector2Int c) => $"{c.x},{c.y}")));
		}
		Bootstrap.Log(stringBuilder.ToString());
	}

	// v0.1.14C.027: diagnóstico — vuelca TODOS los renderers del mundo (ordenados por huella
	// en el suelo, lo más grande primero) a descentforge_diag.txt, junto al log. Sirve para
	// cazar el rectángulo fantasma que aparece alrededor del tablero en los mapas sin campaña.
	public static void VolcarBordes()
	{
		try
		{
			string ruta = Path.Combine(Application.persistentDataPath, "descentforge_diag.txt");
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append($"=== volcado de renderers {DateTime.Now:yyyy-MM-dd HH:mm:ss} — {(Campana.JugandoUnDestino ? "campaña" : "SIN campaña")} ===\n");
			List<Renderer> lista = new List<Renderer>();
			Renderer[] array = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
			for (int i = 0; i < array.Length; i++)
			{
				if ((UnityEngine.Object)(object)array[i] != (UnityEngine.Object)null && !string.IsNullOrEmpty(array[i].gameObject.scene.name))
				{
					lista.Add(array[i]);
				}
			}
			lista = lista.OrderByDescending((Renderer r) => r.bounds.size.x * r.bounds.size.z).ToList();
			foreach (Renderer val in lista)
			{
				stringBuilder.Append(FilaDe(val));
			}
			stringBuilder.Append($"--- total: {lista.Count} renderers ---\n");
			File.WriteAllText(ruta, stringBuilder.ToString());
			Bootstrap.Log($"volcados {lista.Count} renderers en descentforge_diag.txt (el más grande primero)");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("volcando los renderers: " + ex.Message);
		}
	}

	private static string FilaDe(Renderer val)
	{
		try
		{
			Bounds bounds = val.bounds;
			List<string> cadena = new List<string>();
			cadena.Add(val.GetType().Name);
			cadena.Add($"'{val.name}'");
			string texto2 = null;
			Transform transform = val.transform;
			int num = 0;
			while (((UnityEngine.Object)(object)transform != (UnityEngine.Object)null) && (num < 25))
			{
				texto2 = (!string.IsNullOrEmpty(texto2) ? (transform.name + "/" + texto2) : transform.name);
				transform = transform.parent;
				num++;
			}
			cadena.Add("ruta: " + texto2);
			if (val.GetComponentInParent<GameTile>() != null)
			{
				cadena.Add("[loseta]");
			}
			cadena.Add($"capa {LayerMask.LayerToName(val.gameObject.layer)}({val.gameObject.layer})");
			cadena.Add((!val.gameObject.activeInHierarchy) ? "INACTIVO" : "activo");
			cadena.Add($"centro ({bounds.center.x:F1},{bounds.center.y:F1},{bounds.center.z:F1}) tamaño ({bounds.size.x:F1}×{bounds.size.y:F1}×{bounds.size.z:F1})");
			Material sharedMaterial = (((UnityEngine.Object)(object)val.sharedMaterials != (UnityEngine.Object)null) && val.sharedMaterials.Length > 0) ? val.sharedMaterials[0] : null;
			if (((UnityEngine.Object)(object)sharedMaterial != (UnityEngine.Object)null) && !string.IsNullOrEmpty(sharedMaterial.name))
			{
				string shader = "";
				try
				{
					shader = sharedMaterial.shader?.name;
				}
				catch
				{
				}
				cadena.Add($"mat '{sharedMaterial.name}'" + (!string.IsNullOrEmpty(shader) ? $" ({shader})" : ""));
			}
			if (val is LineRenderer val2)
			{
				cadena.Add($"LineRenderer: {val2.positionCount} puntos, bucle={val2.loop}, ancho={val2.widthMultiplier:F2}");
				try
				{
					cadena.Add($"colores {val2.startColor} → {val2.endColor}");
				}
				catch
				{
				}
			}
			return string.Join(" | ", cadena) + "\n";
		}
		catch (Exception ex)
		{
			return $"(fallo midiendo '{val?.name}': {ex.Message})\n";
		}
	}

	private static void Sonar()
	{
		try
		{
			SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent("Place_Generic");
		}
		catch
		{
		}
	}

	private static Vector3 Centro(List<GameTile> losetas)
	{
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		List<Vector3> list = (from c in losetas.SelectMany((GameTile t) => t.LocalGridCoords ?? new GameGridCoordinates[0])
			where (UnityEngine.Object)(object)c != (UnityEngine.Object)null
			select c).Select((GameGridCoordinates c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Component)c).transform.position;
		}).ToList();
		if (list.Count == 0)
		{
			return Vector3.zero;
		}
		return new Vector3(list.Average((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.x;
		}), 0f, list.Average((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.z;
		}));
	}

	private static void Esconder(GameTile t)
	{
		GameVisibility component = ((Component)t).GetComponent<GameVisibility>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			if (component.BlockingPositions != null && component.BlockingPositions.Length != 0)
			{
				SingletonBehaviour<GameSceneController>.Instance.RemoveDynamicBlockingPositions(component.BlockingPositions);
			}
			component.SetVisibility(false, false);
		}
		((Component)t).gameObject.SetActive(false);
	}

	public static int Revelar(string grupo)
	{
		if (string.IsNullOrEmpty(grupo) || !_ocultas.TryGetValue(grupo, out var value))
		{
			Bootstrap.Log("no hay ninguna loseta en el grupo «" + grupo + "»");
			return 0;
		}
		_ocultas.Remove(grupo);
		_deshacerRevelaciones[grupo] = value; // v0.1.14C.055: instantánea para que «Atrás» de una acción con trigger replegar la sala (DeshacerGrupo).
		Guion.RegistrarRevelacion(grupo);     // si hay acción viva, esta revelación queda en su registro.
		DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
		if ((UnityEngine.Object)(object)anfitrion != (UnityEngine.Object)null)
		{
			((MonoBehaviour)anfitrion).StartCoroutine(RevelarUnaAUna(grupo, value, Partida.Epoca));
			return value.Count;
		}
		foreach (GameTile item in value)
		{
			if (!_retiradasDeLaMesa.Contains(item) && !_puestas.Contains(item))
			{
				_puestas.Add(item); // v0.1.14C.075: re-registro tras un plegado — esta ruta no tiene cuadros, así que la loseta ya «está» en la mesa al aparecer (Correa usa `_puestas` para encuadrar).
			}
			Aparecer(item, caer: false);
		}
		LoDeLaSala(grupo);
		if (Listo())
		{
			SingletonBehaviour<GameController>.Instance.ResetLineOfSightCoordinates();
		}
		Guion.BloquearSala(grupo);
		GameController instance = SingletonBehaviour<GameController>.Instance;
		Correa((instance != null) ? instance.CurrentEncounter : null, _puestas);
		Bootstrap.Log($"reveladas {value.Count} losetas del grupo «{grupo}» (sin caída)");
		return value.Count;
	}

	public static IEnumerator RevelarParaEsperar(string grupo)
	{
		if ((UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion == (UnityEngine.Object)null || string.IsNullOrEmpty(grupo) || !_ocultas.TryGetValue(grupo, out var value))
		{
			Revelar(grupo);
			return null;
		}
		_ocultas.Remove(grupo);
		_deshacerRevelaciones[grupo] = value; // v0.1.14C.055: instantánea para que «Atrás» de una acción con trigger replegar la sala (DeshacerGrupo).
		Guion.RegistrarRevelacion(grupo);     // si hay acción viva, esta revelación queda en su registro.
		if (_batchUsadoOrigen == null && Guion.OrigenAccionVivo()) { _batchUsadoOrigen = Guion.OrigenAccion(); } // v0.1.14C.081 (#1): la ficha (puerta) que originó el lote — su fold lo devolverá a INTERACTUABLE.
		return RevelarUnaAUna(grupo, value, Partida.Epoca);
	}

	internal static IEnumerator RevelarUnaAUna(string grupo, List<GameTile> lista, int epoca)
	{
		// v0.1.14C.023: set up batch tracking so back can go to previous tile in sequence
		hayDeshacerGlobal = false;
		ConsumirPlegar(); // [042] descarta una marca vieja de un plegado anterior antes de empezar este lote
		int miEpoch077 = EpochGrupo(grupo); // v0.1.14C.077: si un «Atrás» pliega este grupo a mitad de revelación, la época NO cambia (.038) y sin esta referencia el lote seguiría corriendo hacia terreno/objetos/enemigos de una sala ya plegada.
		_batchEsRevelacion = true;
		_revelacionGrupo = grupo;
		_revelacionLote = lista; // v0.1.14C.035: instantánea del grupo, para que un «back» en el índice 0 despliegue toda la revelación
		_batchPasoTerreno = lista; // v0.1.14C.081 (#2): el lote completo vive mientras corre el recorrido de terreno — un «Atrás» sobre su PRIMER paso (.080) devuelve el control al paso de loseta anterior en vez de re-presentar su propio cuadro
		_batchActual = new List<GameTile>();
		foreach (GameTile listum in lista)
		{
			if (!((UnityEngine.Object)(object)listum == (UnityEngine.Object)null))
			{
				_batchActual.Add(listum);
			}
		}
		int indiceBatch = 0;
		while (indiceBatch < _batchActual.Count)
		{
			GameTile listum = _batchActual[indiceBatch];
			if (EpochGrupo(grupo) != miEpoch077) // v0.1.14C.079: el grupo fue plegado antes de soltar esta loseta — aborta y limpia; nunca tratarlo como «loseta terminada»
			{
				Bootstrap.Log("[079] la sala \"" + grupo + "\" fue plegada a mitad del lote (antes de soltar \"" + (((UnityEngine.Object)listum).name ?? "?").Trim() + "\"); se aborta y se limpia el registro");
				_batchActual = null;
				_indiceEnBatch = -1;
				hayDeshacerGlobal = false;
				LimpiarRegistroRevelacion();
				yield break;
			}
			if (epoca != Partida.Epoca)
			{
				_batchActual = null;
				_indiceEnBatch = -1;
				hayDeshacerGlobal = false;
				yield break;
			}
			_indiceEnBatch = indiceBatch;
			IEnumerator resultado = UnaLoseta(listum, epoca, true, miEpoch077); // v0.1.14C.079: el lote pasa SU epoch base — una loseta ya no puede «re-capturarlo» al entrar y colarse tras un pliegado
			yield return resultado;
			if (EpochGrupo(grupo) != miEpoch077) // v0.1.14C.079: plegado durante el paso de esta loseta — la salida temprana NO es «terminación normal»: aborta sin avanzar ni re-encadenar cuadros
			{
				Bootstrap.Log("[079] la sala \"" + grupo + "\" fue plegada durante el paso de \"" + (((UnityEngine.Object)listum).name ?? "?").Trim() + "\"; se aborta y se limpia el registro");
				_batchActual = null;
				_indiceEnBatch = -1;
				hayDeshacerGlobal = false;
				LimpiarRegistroRevelacion();
				yield break;
			}
			if (hayDeshacerGlobal)
			{
				hayDeshacerGlobal = false; // Reset flag
				if (_batchEsRevelacion && DeshacerRevelacion())
				{
					// v0.1.14C.035: un «back» en la primera loseta del grupo despliega la revelación entera:
					// las losetas vuelven a ocultarse y los objetos a la caja; no quedan pasos por procesar.
					_batchActual = null;
					_indiceEnBatch = -1;
					yield break;
				}
				indiceBatch--; // Go back one step and drop again the previous tile
				continue; // No avanza: el bucle volverá a soltar la loseta anterior
			}
			indiceBatch++; // Move to next tile
		}
		_batchActual = null;
		_indiceEnBatch = -1;
		LimpiarRegistroRevelacion(); // v0.1.14C.035: revelación terminada con normalidad, se olvida la instantánea
		if (epoca != Partida.Epoca)
		{
			yield break;
		}
		// v0.1.14C.075: el guard lee ahora el registro de retiros verdaderos en vez de `_puestas`: la sala solo aborta
		// cuando TODAS sus losetas fueron retiradas de verdad (removeRoom/removeTile/clearBoard). Un plegado por «Atrás»
		// ya no mata los pasos posteriores de la revelación, porque este guard dejó de depender del bookkeeping.
		if (!lista.Any((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null && !_retiradasDeLaMesa.Contains(t)))
		{
			Bootstrap.Log("la sala «" + grupo + "» se quitó antes de salir a la mesa; no sale");
			yield break;
		}
		if (EpochGrupo(grupo) != miEpoch077) // v0.1.14C.077: el grupo fue plegado después de confirmar las losetas (p.ej. durante la espera del conductor); no se avanza hacia terreno/objetos/enemigos de una sala muerta
		{
			Bootstrap.Log("[077] la revelación de \"" + grupo + "\" fue deshecha tras las confirmaciones; no sale a la mesa");
			yield break;
		}
		if (!Settings.SkipAnimations)
		{
			float t077 = Time.unscaledTime;
			while (Time.unscaledTime - t077 < 1.45f && epoca == Partida.Epoca && EpochGrupo(grupo) == miEpoch077) // v0.1.14C.077: espera viva — un plegado durante la animación debe abortar antes de los pasos posteriores (la espera muerta no observaba nada)
			{
				yield return (object)null;
			}
		}
		if (epoca == Partida.Epoca)
		{
			if (Listo())
			{
				SingletonBehaviour<GameController>.Instance.ResetLineOfSightCoordinates();
			}
			Guion.BloquearSala(grupo);
			// v0.1.14C.040: los objetos de la sala revelada se presentan UNO A UNO con contorno y cuadro de
			// confirmación (igual que en la colocación inicial) en vez de aparecer todos a la vez vía `LoDeLaSala`.
			// Orden conservado: primero el terreno, luego los objetos, después los enemigos; `LoDeLaSala` (la ruta
			// masiva) sigue aplicando el terreno directamente — ver la nota .053 de abajo.
			// v0.1.14C.053 (.048 cableado): el terreno de la sala se presenta ahora UNO A UNO como pasos del
			// diario (`PasoTerreno` + `Diario.Recorrer`) en vez de colocarse a la vez vía `SacarTerrenoDe`.
			// «Continuar» quita el contorno de la pieza y «back» la devuelve a la reserva. Los pasos se
			// construyen dentro del try/catch (C# no permite `yield` en un try con catch); si algo falla, como
			// antes solo se registra y se sigue con los objetos de la sala.
			// v0.1.14C.054 (fix #3 E.1): si un conductor del diario sigue vivo al llegar aquí (p.ej. una acción
			// que reveló la sala mientras corría otro recorrido), `Diario.Recorrer` se negaría a presentar estos
			// pasos — y `_terrenoLuego[grupo]` ya se habría drenado en su construcción (:1335): los pasos se
			// perderían. Se espera a que el conductor termine (con guardia de época) antes de construirlos; «a lo
			// sumo un conductor a la vez» es la invariant que fijó fix #4 (.053).
			while (Diario.Ocupado && epoca == Partida.Epoca)
			{
				yield return null;
			}
			if (epoca != Partida.Epoca)
			{
				yield break; // época nueva durante la espera: ni terreno, ni objetos, ni enemigos
			}
			yield return RevelarTerrenoObjetosEnemigos(grupo, lista, epoca, miEpoch077, null);
		}
	}

	// v0.1.14C.042: marca de «back» sobre la revelación de un grupo: si el lote se dobló, la
	// pausa «abrir sala» que espera su final debe descartar lo que quede de la acción en curso
	// (goToObjective, showMessage…) y Guion rearma los triggers «una vez» que enseñaban la sala.
	private static bool plegoRevelacion;

	// v0.1.14C.081 (#2): fase post-lote de la revelación (terreno → objetos → enemigos), extraída de
	// `RevelarUnaAUna` para que el «Atrás» de .080 pueda volver a reproducirla tras re-confirmar la loseta
	// anterior con la MISMA lista de pasos conservada (`pasosExistentes`; null = construirla con `PasosTerrenoDe`).
	private static IEnumerator RevelarTerrenoObjetosEnemigos(string grupo, List<GameTile> lista, int epoca, int miEpoch077, List<Paso> pasosExistentes)
	{
			List<Paso> pasosTerreno = pasosExistentes ?? new List<Paso>();
			if (pasosExistentes == null) // v0.1.14C.081 (#2): en la REPLAY tras un «Atrás» de .080 se reusan los MISMOS pasos conservados (_terrenoLuego ya está drenado)
			{
				try
				{
					pasosTerreno = PasosTerrenoDe(grupo);
				}
				catch (Exception exTerreno)
				{
					Bootstrap.Log("terreno de la sala: " + exTerreno.Message);
				}
			}
			if (pasosTerreno.Count > 0)
			{
				bool devolver081 = false;
				pasosTerreno[0].DevolverAlBatchPorAtras = () => { devolver081 = true; return true; }; // v0.1.14C.081 (#2): un «Atrás» en el cruce bloqueado (.061) cede el control al lote de losetas — más abajo
				yield return Diario.Recorrer(DescentForgeRuntime.Anfitrion, pasosTerreno, null);
				if (devolver081 && epoca == Partida.Epoca) // v0.1.14C.081 (#2): «Atrás» sobre el PRIMER paso de terreno con lote detrás — el control vuelve al paso de loseta anterior en vez de re-presentar su cuadro (.080 cede el paso)
				{
					List<GameTile> lote081 = _batchPasoTerreno ?? lista;
					GameTile ultima081 = null;
					foreach (GameTile t081 in lote081)
					{
						if ((UnityEngine.Object)(object)t081 == (UnityEngine.Object)null) { continue; }
						try { if (((Component)t081).gameObject.activeSelf && !_retiradasDeLaMesa.Contains(t081)) { ultima081 = t081; } } catch { }
					}
					if (ultima081 != null)
					{
						Esconder(ultima081); _puestas.Remove(ultima081);
						Bootstrap.Log("[081] «Atrás» del primer paso de terreno: el control vuelve a la loseta anterior («" + ((Component)ultima081).name.Trim() + "») en vez de re-presentar su propio cuadro (.080 cede el paso)");
						_revelacionGrupo = grupo; _revelacionLote = lote081; // restaura el registro que esperan las guardas de UnaLoseta (.077/.078 lo leen)
						yield return UnaLoseta(ultima081, epoca, true, miEpoch077);
						bool confirmada081 = false;
						try { confirmada081 = ((Component)ultima081).gameObject.activeSelf; } catch { }
						LimpiarRegistroRevelacion();
						if (confirmada081 && epoca == Partida.Epoca && EpochGrupo(grupo) == miEpoch077)
						{
							yield return RevelarTerrenoObjetosEnemigos(grupo, lista, epoca, miEpoch077, pasosTerreno); // «Continuar» re-presenta la escalera con la MISMA lista de pasos y continúa hacia objetos/enemigos
						}
					}
				}
				_batchPasoTerreno = null; // v0.1.14C.081 (#2): el recorrido terminó (o fue abortado) — ya no hay paso de terreno al que volver
				if (_batchUsadoOrigen != null && !Guion.OrigenAccionVivo()) { _batchUsadoOrigen = null; } // su fold completo pasó por `DeshacerRevelacion`
				if (epoca != Partida.Epoca)
				{
					yield break; // época nueva durante los cuadros de terreno: ni objetos ni enemigos
				}
			}
			yield return Objetos.RevelarPresentando(grupo, epoca);
			if (epoca != Partida.Epoca)
			{
				yield break; // época nueva durante los cuadros: ni enemigos ni cierre
			}
			// v0.1.14C.064 (defecto B): si un «Atrás» plegó esta sala en vuelo (`DeshacerRevelacion` ya la volvió a
			// ocultar), las emboscadas NO se liberan aquí: `SalaAbierta` haría pop de `_esperanSala[grupo]` y sus
			// spawns (con la acción ya consumida) quedarían sin registro ⇒ supervivientes a todo «Atrás» posterior.
			// Con el lote fuera de la mesa los ocupantes siguen aparcados y un despliegue futuro legítimo los
			// volverá a soltar (el aparcado solo se carga con el mapa: `Enemigos.SoloLosDelPrincipio`; por eso aquí
			// no puede invocarse `SalaDescartada`, que los destruiría para siempre).
			// desde `.076`: `salaDesplegada` lee la visibilidad REAL (`gameObject.activeSelf`) en vez del bookkeeping
			// `_puestas` — una loseta plegada en vuelo queda inactiva por `Esconder`, así que una sala plegada no puede
			// filtrar emboscadas ni estado (y un retiro verdadero tampoco cuenta: `_retiradasDeLaMesa`).
			bool salaDesplegada = false;
			foreach (GameTile tVida in lista)
			{
				if ((UnityEngine.Object)(object)tVida == (UnityEngine.Object)null) { continue; }
				try { if (((Component)tVida).gameObject.activeSelf && !_retiradasDeLaMesa.Contains(tVida)) { salaDesplegada = true; break; } }
				catch { }
			}
			if (!salaDesplegada)
			{
				Bootstrap.Log($"[064] la sala «{grupo}» se plegó en vuelo: sus emboscadas siguen aparcadas, no entran");
			}
			try
			{
				if (salaDesplegada) { Enemigos.SalaAbierta(grupo); }
			}
			catch (Exception exEnemigos)
			{
				Bootstrap.Log("enemigos de la sala: " + exEnemigos.Message);
			}
			float topeEnemigos = Time.unscaledTime + 30f;
			while (Enemigos.Generando > 0 && Time.unscaledTime < topeEnemigos && epoca == Partida.Epoca)
			{
				yield return null;
			}
			Bootstrap.Log($"reveladas {lista.Count} losetas del grupo «{grupo}»");
	}


	internal static bool ConsumirPlegar()
	{
		bool valor = plegoRevelacion;
		plegoRevelacion = false;
		return valor;
	}

	// v0.1.14C.035: «back» durante la revelación de una sala → doblar todo de vuelta al estado previo a
	// revelar, para que reabrir la puerta vuelva a enseñar exactamente lo mismo que antes.
	// v0.1.14C.055: instantánea por grupo revelado, para que un «Atrás» de una acción con trigger pueda
	// replegar la sala. Convive (sin pisarse) con el registro [035] de despliegue en curso: mientras una
	// revelación se está desplegando, ese caso se gestiona en vivo con DeshacerRevelacion; este
	// diccionario guarda grupos ya consumidos, para deshacerlos después.
	private static readonly Dictionary<string, List<GameTile>> _deshacerRevelaciones = new Dictionary<string, List<GameTile>>();

	public static bool DeshacerGrupo(string grupo)
	{
		if (string.IsNullOrEmpty(grupo) || !_deshacerRevelaciones.TryGetValue(grupo, out List<GameTile> lote)) { return false; }
		_deshacerRevelaciones.Remove(grupo);
		_epochGrupo[grupo] = EpochGrupo(grupo) + 1; // v0.1.14C.077: epoch de plegado — aborta cualquier revelación en vuelo de este grupo
		CerrarCuadroHuerfano(grupo); // v0.1.14C.077: el cuadro «poned_losetas» huérfano ya no deja a UnaLoseta esperando para siempre
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		int puestas = 0;
		foreach (GameTile t in lote)
		{
			if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null) { continue; }
			try
			{
				if ((UnityEngine.Object)(object)t.TextTileId != (UnityEngine.Object)null && instance != null)
				{
					instance.RemoveTextCallout(t.TextTileId);
				}
			}
			catch
			{
			}
			// v0.1.14C.076 (cleanup): el pliegue SIEMPRE oculta la loseta (`Esconder` sobre una ya oculta es un no-op)
			// y solo se cuenta en el log lo que de verdad salió del registro (`_puestas.Remove` devuelve si hubo algo).
			Esconder(t); // quita sus posiciones de bloqueo dinámico y vuelve a ocultar la loseta (igual que [035]).
			if (_puestas.Remove(t)) { puestas++; }
		}
		// las losetas vuelven a «salas ocultas» para que una puerta futura las vuelva a revelar igual.
		if (!_ocultas.TryGetValue(grupo, out List<GameTile> lista))
		{
			lista = new List<GameTile>();
			_ocultas[grupo] = lista;
		}
		foreach (GameTile t2 in lote)
		{
			if ((UnityEngine.Object)(object)t2 != (UnityEngine.Object)null && !lista.Contains(t2)) { lista.Add(t2); }
		}
		int objetos = Objetos.Reocultar(grupo);
		if (_batchUsadoOrigen != null && ReferenceEquals(_revelacionLote, lote)) // v0.1.14C.081 (#1): este plegado ES el del lote originado por la puerta — devolver su uso (ver `DeshacerRevelacion`)
		{
			Guion.ReabrirUsoDeFicha(_batchUsadoOrigen.Indice);
			Guion.ConsumirOrigenAccion();
			_batchUsadoOrigen = null;
		}
		_batchPasoTerreno = null; // v0.1.14C.081 (#2): lote deshecho — sin paso de terreno al que volver
		Bootstrap.Log($"[055] «Atrás» plegó la sala «{grupo}»: {puestas} loseta(s) ocultas de nuevo, {objetos} objeto(s) vuelven a la caja");
		Guion.RearmarRevelacionesDelGrupo(grupo); // v0.1.14C.073: igual que `DeshacerRevelacion` — si el trigger que revelaba esta sala no quedó anotado en `_accionActual.Disparadas` (p.ej. corrió bajo la acción implícita del .064), su «una vez» seguiría gastado y un futuro re-interacción de la puerta no volvería a revelar nada.
		Enemigos.ReAparcar(grupo); // v0.1.14C.065: si su emboscada seguía en vuelo (popped pero sin entrar), se reaparca y se anula el despliegue.
		return true;
	}

	private static bool DeshacerRevelacion()
	{
		string grupo = _revelacionGrupo;
		List<GameTile> lote = _revelacionLote;
		_epochGrupo[grupo] = EpochGrupo(grupo) + 1; // v0.1.14C.077: epoch de plegado
		CerrarCuadroHuerfano(grupo); // v0.1.14C.077: cuadro huérfano por un «back» en plena revelación
		if (string.IsNullOrEmpty(grupo) || lote == null)
		{
			LimpiarRegistroRevelacion();
			return false;
		}
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		int puestas = 0;
		foreach (GameTile t in lote)
		{
			if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
			{
				continue;
			}
			try
			{
				if ((UnityEngine.Object)(object)t.TextTileId != (UnityEngine.Object)null && instance != null)
				{
					instance.RemoveTextCallout(t.TextTileId);
				}
			}
			catch
			{
			}
			// v0.1.14C.076 (cleanup): idem `DeshacerGrupo` — siempre `Esconder`; el recuento solo cuenta lo que salió del registro.
			Esconder(t); // quita sus posiciones de bloqueo dinámico y vuelve a ocultar la loseta
			if (_puestas.Remove(t))
			{
				puestas++;
			}
		}
		// las losetas vuelven a «salas ocultas» para que una puerta futura las vuelva a revelar igual
		if (!_ocultas.TryGetValue(grupo, out List<GameTile> lista))
		{
			lista = new List<GameTile>();
			_ocultas[grupo] = lista;
		}
		foreach (GameTile t2 in lote)
		{
			if ((UnityEngine.Object)(object)t2 != (UnityEngine.Object)null && !lista.Contains(t2))
			{
				lista.Add(t2);
			}
		}
				int objetos = Objetos.Reocultar(grupo);
		if (_batchUsadoOrigen != null && _revelacionLote != null && lote.Count > 0 && ReferenceEquals(_revelacionLote[0], lote[0])) // v0.1.14C.081 (#1): fold del lote ORIGINADO por su puerta — revivir el uso de la ficha origen (antes: acción consumida => `[055]` negado => puerta sin vuelta)
		{
			Guion.ReabrirUsoDeFicha(_batchUsadoOrigen.Indice);
			Guion.ConsumirOrigenAccion();
			_batchUsadoOrigen = null;
		}
		_batchPasoTerreno = null; // v0.1.14C.081 (#2): el lote ya no existe — el cruce .080 hacia 13B tampoco tiene a dónde volver
		LimpiarRegistroRevelacion();
		Bootstrap.Log($"[035] revelación de «{grupo}» desplegada: {puestas} loseta(s) ocultas de nuevo, {objetos} objeto(s) vuelven a la caja");
		plegoRevelacion = true; // [042] Pausa descartará el resto de acciones del trigger en curso
		Guion.RearmarRevelacionesDelGrupo(grupo); // [042] los triggers «una vez» que enseñaban la sala pueden volver a dispararse
		Enemigos.ReAparcar(grupo); // v0.1.14C.065: idem `DeshacerGrupo` — plegado en vivo de una sala con emboscada posible en vuelo.
		return true;
	}

	private static void LimpiarRegistroRevelacion()
	{
		_revelacionGrupo = null;
		_revelacionLote = null;
		_batchEsRevelacion = false;
	}

	private static void LoDeLaSala(string grupo)
	{
		try
		{
			SacarTerrenoDe(grupo);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("terreno de la sala: " + ex.Message);
		}
		try
		{
			Objetos.Revelar(grupo);
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("objetos de la sala: " + ex2.Message);
		}
		try
		{
			Enemigos.SalaAbierta(grupo);
		}
		catch (Exception ex3)
		{
			Bootstrap.Log("enemigos de la sala: " + ex3.Message);
		}
	}

	private static List<Transform> CollectTileTransforms(GameTile t)
	{
		List<Transform> list = new List<Transform>();
		if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
		{
			return list;
		}
		GameGridCoordinates[] array = t.LocalGridCoords ?? new GameGridCoordinates[0];
		foreach (GameGridCoordinates val in array)
		{
			if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && !val.OutOfBounds)
			{
				list.Add(((Component)val).transform);
			}
		}
		return list;
	}

	// v0.1.14C.021: el «back» deshace la colocación (se quita el contorno y la losa vuelve a quedar oculta)
	// pero NO avanza el flujo: el cuadro se reabre con la misma instrucción. Al confirmar, si hubo un
	// deshacer pendiente la losa se vuelve a poner en la mesa y se le añade el contorno de nuevo; así
	// ninguna losa queda «saltada» tras un back (bug reportado por el usuario).
	private static IEnumerator UnaLoseta(GameTile t, int epoca, bool deSala = true, int epochGrupo079 = -2)
	{
		int miEpoch077 = (deSala && _revelacionGrupo != null) ? ((epochGrupo079 >= 0) ? epochGrupo079 : EpochGrupo(_revelacionGrupo)) : -1; // v0.1.14C.079: el lote pasa SU epoch base (el .077 lo capturaba aquí y una loseta posteri-or al pliegado lo «reiniciaba» — justo el agujero de 13B); sin parámetro se captura el actual como respaldo
		// v0.1.14C.003: sin tope de 120s; se espera a que el usuario cierre los cuadros abiertos.
		while (Conversacion.HayCuadro && epoca == Partida.Epoca)
		{
			ReocultarPendientes();
			yield return null;
		}
		if (epoca != Partida.Epoca || (UnityEngine.Object)(object)t == (UnityEngine.Object)null)
		{
			yield break;
		}
		if (deSala && _retiradasDeLaMesa.Contains(t))
		{
			Bootstrap.Log("la loseta " + (((UnityEngine.Object)t).name ?? "?").Trim() + " se quitó antes de salir; no sale");
			yield break;
		}
		if (deSala && EpochGrupo(_revelacionGrupo) != miEpoch077)
		{
			Bootstrap.Log("[077] la sala «" + _revelacionGrupo + "» fue plegada por «Atrás» a mitad del paso de la loseta \"" + (((UnityEngine.Object)t).name ?? "?").Trim() + "\"; no sale");
			yield break;
		}
		// v0.1.14C.075: el registro en `_puestas` YA NO ocurre aquí. El intento `.074` pre-registraba la loseta al entrar en `UnaLoseta` — antes de que el cuadro «poned_losetas» hubiera sido confirmado — y una loseta no confirmada quedaba en el registro: un «Atrás» posterior la plegaba otra vez (dobles pliegados con recuentos desfasados: «2 loseta(s) ocultas de nuevo» / «0 loseta(s)»). Desde `.075` el registro ocurre solo al confirmar el cuadro (más abajo); aquí se conserva únicamente la comprobación de retiro verdadero (`_retiradasDeLaMesa`).
		// v0.1.14C.007: antes de que salga la loseta, asegurar que las demás pendientes siguen ocultas
		// (el «PerformUndo» de cerrar mensajes puede haberlas revelado; ver Colocar/ReocultarPendientes).
		if (!deSala)
		{
			ReocultarPendientes();
		}
		Aparecer(t, !Settings.SkipAnimations, deSala);
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		GameController instance2 = SingletonBehaviour<GameController>.Instance;
		Correa((instance2 != null) ? instance2.CurrentEncounter : null, _puestas);
		// v0.1.14F: enfoque de cámara sobre la loseta restaurado («Focuson Cline Directions»).
		// El «paneo hacia arriba» queda corregido: Centro(...) fija Y = 0f (nivel del tablero),
		// igual que el vanilla en AccionesMapa.cs caso «focusCamera»: new Vector3(x, 0f, -y).
		try
		{
			if (instance != null)
			{
				GameCamera cameraEncounter = instance.CameraEncounter;
				if (cameraEncounter != null)
				{
					cameraEncounter.FocusOn(Centro(new List<GameTile> { t }));
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("enfocando la loseta: " + ex.Message);
		}
		Sonar();
		try
		{
			if (instance != null)
			{
				instance.AddOutline(((Component)t).gameObject);
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("resaltando la loseta: " + ex2.Message);
		}
		bool cerrado = false;
		string text = (((UnityEngine.Object)t).name ?? "").Trim();
		// v0.1.14C.021: el «back» deshace este paso (la loseta vuelve a quedar oculta y se quita su contorno)
		// PERO el flujo no avanza: tras cada deshacer se reabre el cuadro con la misma instrucción, y solo al
		// confirmar de nuevo la losa se vuelve a poner en la mesa con su contorno (bug reportado por el usuario).
		bool hayDeshacer = false;
		bool outlineReaplicado = false; // v0.1.14C.021: evita que el finally quite el contorno que acabamos de re-aplicar
		Action deshacer = () =>
		{
			try
			{
				if (instance != null)
				{
					instance.RemoveOutline(((Component)t).gameObject);
				}
			}
			catch
			{
			}
			GameVisibility visibilidad = ((Component)t).GetComponent<GameVisibility>();
			if ((UnityEngine.Object)(object)visibilidad != (UnityEngine.Object)null)
			{
				visibilidad.SetVisibility(false, false);
			}
			else
			{
				((Component)t).gameObject.SetActive(false);
			}
			hayDeshacer = true;
			// v0.1.14C.023/035: señal de «back» pulsado; un lote de revelación se despliega entero desde el
			// índice 0 incluido, los demás lotes retroceden al tile anterior cuando hay paso previo
			if (_batchActual != null && (_indiceEnBatch > 0 || _batchEsRevelacion))
			{
				hayDeshacerGlobal = true;
				Bootstrap.Log("deshecha la loseta " + text + ": retrocediendo al paso anterior en el lote");
			}
			else
			{
				Bootstrap.Log("deshecha la loseta " + text + ": vuelve a quedar oculta; el cuadro pide confirmar de nuevo");
			}
		};
		try
		{
			for (;;)
			{
				cerrado = false;
				bool deshacerPulsado = false;
				Action alDeshacer = () =>
				{
					deshacer();
					deshacerPulsado = true;
				};
				if (!Conversacion.Aviso(Textos.T("poned_losetas", text), () =>
				{
					cerrado = true;
				}, alDeshacer))
				{
					cerrado = true;
				}
				while (!cerrado && !deshacerPulsado && epoca == Partida.Epoca && (!deSala || EpochGrupo(_revelacionGrupo) == miEpoch077)) // v0.1.14C.077: un plegado externo cierra el cuadro (CerrarCuadroHuerfano) o mueve el epoch — se sale limpiamente en vez de esperar un «Continuar» que nunca llegará
				{ // v0.1.14C.078: CUERPO RESTAURADO — el parche .077 lo omitió y el `if` siguiente quedó como cuerpo del bucle (spin infinito sin yield = cuelgue)
					ReocultarPendientes();
					yield return null;
				}
				if (epoca != Partida.Epoca || (UnityEngine.Object)(object)t == (UnityEngine.Object)null)
				{
					break;
				}
				if (!cerrado)
				{
					if (deSala && EpochGrupo(_revelacionGrupo) != miEpoch077) // v0.1.14C.078: la sala fue plegada con el cuadro abierto — no se reabre para una sala muerta; el lote aborta limpiamente
					{
						Bootstrap.Log("[078] la sala «" + _revelacionGrupo + "» fue plegada con el cuadro de \"" + text + "\" abierto; se cierra el lote sin reabrir");
						break;
					}
					// v0.1.14C.024: back en medio de un lote → NO reabrimos nuestro propio cuadro; salimos
					// con la loseta oculta y devolvemos el control al bucle padre (SoltarUnaAUna / RevelarUnaAUno),
					// que retrocederá al paso anterior. Solo en el primer tile del lote se reabre el cuadro propio.
					if (hayDeshacerGlobal)
					{
						Bootstrap.Log("back durante un lote: la loseta " + text + " devuelve el control para retroceder un paso");
						break;
					}
					// El «back» se pulsó: la loseta quedó oculta; el bucle reabre el cuadro con la misma
					// instrucción y el usuario decide (confirmar → redo abajo; deshacer otra vez → más atrás).
					continue;
				}
				if (hayDeshacer)
				{
					// v0.1.14C.021: confirmación tras un deshacer → la losa vuelve a quedar en la mesa
					// y recupera su contorno antes de continuar con el flujo.
					hayDeshacer = false;
					Aparecer(t, !Settings.SkipAnimations, deSala);
					try
					{
						if (instance != null)
						{
							instance.AddOutline(((Component)t).gameObject);
							outlineReaplicado = true;
						}
					}
					catch (Exception exRedo)
					{
						Bootstrap.Log("resaltando de nuevo la losa: " + exRedo.Message);
					}
					Sonar();
					try
					{
						if (instance != null)
						{
							GameCamera cameraEncounter = instance.CameraEncounter;
							if (cameraEncounter != null)
							{
								cameraEncounter.FocusOn(Centro(new List<GameTile> { t }));
							}
						}
					}
					catch (Exception exFocus)
					{
						Bootstrap.Log("enfocando de nuevo la losa: " + exFocus.Message);
					}
					Bootstrap.Log("la losa " + text + " vuelve a quedar en la mesa tras el deshacer; se confirma su colocación");
				}
				// v0.1.14C.075: la loseta entra al registro de la mesa SOLO cuando su cuadro queda CONFIRMADO (este
				// `break` solo se alcanza al confirmar; el «back» en medio de lote y el cambio de época salen antes).
				// Así, abrir o descartar el cuadro «poned_losetas» no muta `_puestas`, y una sala plegada por `.074` se
				// re-registra al reabrirse para que los guards posteriores vuelvan a verla.
				if (deSala && !_retiradasDeLaMesa.Contains(t) && !_puestas.Contains(t))
				{
					bool plegadaEnVuelo = false;
					try { plegadaEnVuelo = !((Component)t).gameObject.activeInHierarchy; } catch { }
					if (!plegadaEnVuelo)
					{
						_puestas.Add(t);
						Bootstrap.Log("[075] la loseta «" + text + "» confirmada: vuelve a entrar al registro de la mesa tras un plegado previo");
					}
					else
					{
						Bootstrap.Log("[075] la loseta «" + text + "» fue plegada mientras su cuadro estaba abierto: no vuelve a entrar al registro");
					}
				}
				break;
			}
		}

		finally
		{
			if (instance != null)
			{
				try
				{
					if (!outlineReaplicado)
					{
						instance.RemoveOutline(((Component)t).gameObject);
					}
				}
				catch
				{
				}
			}
		}
	}

	private static void Aparecer(GameTile t, bool caer, bool deSala = true)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
		{
			return;
		}
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		((Component)t).gameObject.SetActive(true);
		GameVisibility component = ((Component)t).GetComponent<GameVisibility>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			if (caer)
			{
				component.AnimShow = (GameVisibility.VisibilityAnimationTypes)0;
				component.SetVisibility(true, true);
			}
			else
			{
				component.SetVisibility(true, false);
			}
			if (deSala && component.BlockingPositions != null && component.BlockingPositions.Length != 0 && instance != null)
			{
				instance.AddDynamicBlockingPositions(component.BlockingPositions);
			}
		}
		if (deSala)
		{
			if ((UnityEngine.Object)(object)t.TextTileId != (UnityEngine.Object)null && instance != null)
			{
				instance.AddTextCallout(t.TextTileId, true);
			}
			if (!PorColocar.Contains(((UnityEngine.Object)t).name))
			{
				PorColocar.Add(((UnityEngine.Object)t).name);
			}
		}
	}

	private static IEnumerator RehacerRejilla(string grupo)
	{
		yield return (object)new WaitForSeconds(1.45f);
		if (Listo())
		{
			SingletonBehaviour<GameController>.Instance.ResetLineOfSightCoordinates();
			Guion.BloquearSala(grupo);
		}
	}

	private static bool Listo()
	{
		if (!SingletonBehaviour<GameController>.IsInitialized)
		{
			return false;
		}
		if (!SingletonBehaviour<GameSceneController>.IsInitialized)
		{
			return false;
		}
		return (UnityEngine.Object)(object)SingletonBehaviour<GameController>.Instance.CurrentEncounter != (UnityEngine.Object)null;
	}

	private static IEnumerator Catalogo(Dictionary<string, GameTile> catalogo)
	{
		AssetBundleLoader ab = SingletonBehaviour<PersistentGameObject>.Instance.ABLoader;
		string[] bUNDLES = BUNDLES;
		foreach (string bundle in bUNDLES)
		{
			yield return Bundles.Asegurar(bundle);
			List<GameTile> list = ab.LoadAllAssets<GameTile>(bundle);
			if (list == null)
			{
				continue;
			}
			foreach (GameTile item in list)
			{
				if ((UnityEngine.Object)(object)item != (UnityEngine.Object)null)
				{
					catalogo[((UnityEngine.Object)item).name.ToLowerInvariant()] = item;
				}
			}
		}
		foreach (KeyValuePair<string, string> kv in TERRENO_LOSETA)
		{
			if (catalogo.ContainsKey(kv.Key))
			{
				continue;
			}
			GameObject prefab = null;
			try
			{
				prefab = ab.LoadAsset<GameObject>(kv.Value);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("«" + kv.Key + "»: " + ex.Message);
			}
			if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
			{
				yield return Bundles.AsegurarPara<GameObject>(kv.Value, 15f);
				try
				{
					prefab = ab.LoadAsset<GameObject>(kv.Value);
				}
				catch (Exception ex2)
				{
					Bootstrap.Log("«" + kv.Key + "» tras cargar: " + ex2.Message);
				}
			}
			GameTile val = (((UnityEngine.Object)(object)prefab != (UnityEngine.Object)null) ? prefab.GetComponent<GameTile>() : null);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				catalogo[kv.Key] = val;
			}
			else
			{
				Bootstrap.Log("la loseta «" + kv.Key + "» no se pudo cargar de " + kv.Value);
			}
		}
		Bootstrap.Log($"catálogo de losetas: {catalogo.Count}");
	}

	private static void Apartar(GameEncounter encuentro)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Expected Obj, but got Unknown
		OcultarMueblesDeEscenaBase();
		ApartarLosetas(encuentro);
	}

	private static void BarridoTardio()
	{
		// v0.1.14C.039: segunda pasada del barrido global a los 3 s de montado — si el vanilla
		// crea 'Border Line'/'QuestArea' después de empezar el encuentro, aquí ya existen.
		MonoBehaviour anfitrion = DescentForgeRuntime.Anfitrion;
		if (((UnityEngine.Object)(object)anfitrion != (UnityEngine.Object)null))
		{
			anfitrion.StartCoroutine(TarareBarrido());
		}
	}

	private static IEnumerator TarareBarrido()
	{
		yield return new WaitForSecondsRealtime(3f);
		OcultarMueblesDeEscenaBase();
	}

	// v0.1.14C.039: el barrido de .038 (dentro del subárbol de 'encuentro') no encontró nada —
	// la bitácora no registró ni una línea 'apartando mueble' y F12 sigue mostrando 'Border Line'
	// / 'QuestArea' activos: viven FUERA del subárbol del encuentro (la F12 dump recorre TODO el
	// mundo con FindObjectsOfType, por eso los ve). Ahora el barrido es GLOBAL (todas las escenas
	// cargadas), registra la ruta completa de jerarquía para saber dónde cuelgan exactamente, y
	// Montar lo repite más tarde porque el vanilla puede crear estos muebles después del montaje.
	private static void OcultarMueblesDeEscenaBase()
	{
		int muebles = 0;
		Transform[] array = UnityEngine.Object.FindObjectsOfType<Transform>();
		for (int i = 0; i < array.Length; i++)
		{
			Transform t = array[i];
			if (((UnityEngine.Object)(object)t == (UnityEngine.Object)null))
			{
				continue;
			}
			string nombreMueble = t.name;
			if (!string.Equals(nombreMueble, "Border Line", StringComparison.OrdinalIgnoreCase) && !string.Equals(nombreMueble, "QuestArea", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (t.gameObject.activeSelf)
			{
				t.gameObject.SetActive(false);
				muebles++;
			}
			Bootstrap.Log("apartando mueble de escena base: '" + nombreMueble + "' ruta: " + RutaDe(t));
		}
		if (muebles > 0)
		{
			Bootstrap.Log($"ocultado(s) {muebles} mueble(s) de la escena base vanilla ('Border Line'/'QuestArea'); el borde del tablero es solo el del Mod");
		}
	}

	private static string RutaDe(Transform t)
	{
		List<string> cadena = new List<string>();
		int num = 0;
		while (((UnityEngine.Object)(object)t != (UnityEngine.Object)null) && (num < 25))
		{
			cadena.Add(t.name);
			t = t.parent;
			num++;
		}
		return string.Join("/", cadena.ToArray());
	}

	private static void ApartarLosetas(GameEncounter encuentro)
	{
		GameTile[] componentsInChildren = ((Component)encuentro).GetComponentsInChildren<GameTile>(true);
		if (componentsInChildren.Length == 0)
		{
			return;
		}
		_escaleras.Clear();
		_puentes.Clear();
		GameObject val = new GameObject("@LosetasDeLaEscenaBase");
		val.SetActive(false);
		int num = 0;
		GameTile[] array = componentsInChildren;
		foreach (GameTile val2 in array)
		{
			string text = (((UnityEngine.Object)val2).name ?? "").ToLowerInvariant();
			if (val2.isTerrain && text.Contains("stair"))
			{
				_escaleras.Add(val2);
				continue;
			}
			if (val2.isTerrain && text.Contains("bridge"))
			{
				_puentes.Add(val2);
				continue;
			}
			((Component)val2).transform.SetParent(val.transform, true);
			num++;
		}
		foreach (GameTile item in _escaleras.Concat(_puentes))
		{
			((Component)item).transform.SetParent(val.transform, true);
		}
		Bootstrap.Log($"apartadas {num} losetas de la escena base; " + $"reservadas {_escaleras.Count} escalera(s) y {_puentes.Count} puente(s)");
	}

	public static bool EstaOculta(string grupo)
	{
		if (!string.IsNullOrEmpty(grupo))
		{
			return _ocultas.ContainsKey(grupo);
		}
		return false;
	}

	public static bool CasillaQuitada(int x, int y)
	{
		return _quitadas.Contains((x, y));
	}

	public static void Quitar(string grupo)
	{
		if (string.IsNullOrEmpty(grupo))
		{
			return;
		}
		if (_ocultas.TryGetValue(grupo, out var value))
		{
			_ocultas.Remove(grupo);
			_terrenoLuego.Remove(grupo);
			foreach (var item in (from kv in GrupoDeCasilla
				where kv.Value == grupo
				select kv.Key).ToList())
			{
				GrupoDeCasilla.Remove(item);
				_quitadas.Add(item);
			}
			foreach (GameTile item2 in value)
			{
				_retiradasDeLaMesa.Add(item2); // v0.1.14C.074: descartada antes de salir — retirada permanente, no un plegado.
				_puestas.Remove(item2);
			}
			Enemigos.SalaDescartada(grupo);
			Objetos.RetirarEn(new HashSet<(int, int)>(), grupo);
			AlDia();
			Bootstrap.Log("sala «" + grupo + "» descartada antes de salir");
		}
		else
		{
			List<GameTile> list = _puestas.Where((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null && _fichaDe.TryGetValue(t, out var value2) && string.Equals(value2.Grupo, grupo, StringComparison.OrdinalIgnoreCase)).ToList();
			if (list.Count == 0)
			{
				Bootstrap.Log("«removeRoom»: no hay losetas de la sala «" + grupo + "» en la mesa");
			}
			else
			{
				QuitarLosetas(list, grupo);
			}
		}
	}

	public static void QuitarLoseta(int numero)
	{
		GameTile key = _numeroDe.FirstOrDefault((KeyValuePair<GameTile, int> kv) => kv.Value == numero && (UnityEngine.Object)(object)kv.Key != (UnityEngine.Object)null && _puestas.Contains(kv.Key)).Key;
		if ((UnityEngine.Object)(object)key == (UnityEngine.Object)null)
		{
			Bootstrap.Log($"«removeTile»: la loseta #{numero} no está en el tablero");
		}
		else if (!((Component)key).gameObject.activeSelf)
		{
			foreach (List<GameTile> value in _ocultas.Values)
			{
				value.Remove(key);
			}
			_retiradasDeLaMesa.Add(key); // v0.1.14C.074: retirada permanente («ya no saldrá»).
			_puestas.Remove(key);
			AlDia();
			Bootstrap.Log($"la loseta #{numero} ya no saldrá");
		}
		else
		{
			QuitarLosetas(new List<GameTile> { key }, null);
		}
	}

	public static void QuitarTodo(string salvo)
	{
		HashSet<string> guardar = new HashSet<string>(from g in (salvo ?? "").Split(',')
			select g.Trim() into g
			where g.Length > 0
			select g, StringComparer.OrdinalIgnoreCase);
		List<GameTile> list = _puestas.Where((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null && ((Component)t).gameObject.activeSelf && (!_fichaDe.TryGetValue(t, out var value) || string.IsNullOrEmpty(value.Grupo) || !guardar.Contains(value.Grupo))).ToList();
		if (list.Count == 0)
		{
			Bootstrap.Log("«clearBoard»: no hay losetas que retirar");
		}
		else
		{
			QuitarLosetas(list, null);
		}
	}

	private static void QuitarLosetas(List<GameTile> losetas, string grupo)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		foreach (GameTile loseta in losetas)
		{
			if (loseta.LocalGridCoords == null)
			{
				continue;
			}
			GameGridCoordinates[] localGridCoords = loseta.LocalGridCoords;
			foreach (GameGridCoordinates val in localGridCoords)
			{
				if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
				{
					hashSet.Add((Mathf.RoundToInt(((Component)val).transform.position.x), -Mathf.RoundToInt(((Component)val).transform.position.z)));
				}
			}
		}
		_quitadas.UnionWith(hashSet);
		// v0.1.14C.035: si este grupo se estaba revelando y ya se retira, su registro de revelación no aplica
		if (_revelacionGrupo == grupo)
		{
			LimpiarRegistroRevelacion();
		}
		List<string> list = Objetos.RetirarEn(hashSet, grupo);
		list.AddRange(Enemigos.RetirarEn(hashSet, grupo));
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		foreach (GameTile loseta2 in losetas)
		{
			try
			{
				if ((UnityEngine.Object)(object)loseta2.TextTileId != (UnityEngine.Object)null)
				{
					instance.RemoveTextCallout(loseta2.TextTileId);
				}
			}
			catch
			{
			}
			Esconder(loseta2);
			_retiradasDeLaMesa.Add(loseta2); // v0.1.14C.074: retirada permanente vía removeRoom/removeTile/clearBoard.
			_puestas.Remove(loseta2);
		}
		foreach (var item in hashSet)
		{
			GrupoDeCasilla.Remove(item);
		}
		AlDia();
		Sonar();
		List<string> values = losetas.Select((GameTile t) => (((UnityEngine.Object)t).name ?? "?").Trim()).ToList();
		string text = Textos.T("retira_losetas", string.Join(", ", values));
		if (list.Count > 0)
		{
			text = text + "\n" + string.Join(", ", list);
		}
		Bootstrap.Log(string.Format("retiradas {0} loseta(s){1} ", losetas.Count, (grupo != null) ? (" de «" + grupo + "»") : "") + string.Format("y {0} objeto(s): {1}", list.Count, string.Join(", ", values)));
		if (!Conversacion.Aviso(text, null))
		{
			Bootstrap.Log("no hay cuadro donde decirlo; queda solo en el log");
		}
	}

	private static void AlDia()
	{
		if (Listo())
		{
			GameController instance = SingletonBehaviour<GameController>.Instance;
			instance.CurrentEncounter.AllTiles = _puestas.Where((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null).ToArray();
			instance.ResetLineOfSightCoordinates();
			Correa(instance.CurrentEncounter, _puestas);
		}
	}

	// v0.1.14C.054 (fix #3 D): aquí vivía `public static bool PonerTerreno(string tipo, int[] celda, int altura,
	// int rot)` — ELIMINADO en este ciclo. Sin llamantes desde .053 (`Objetos.Poner` y la ruta del terreno
	// pendiente ya construyen sus pasos con `PasoTerrenoPara` / `PasosTerrenoDe`) y su `AddOutline` duplicaba el
	// contorno que añade `PasoTerreno.Aplicar` (:804) y quita `Confirmar` (:830). Comprobado por grep: ningún
	// otro llamante en el ensamblado.

	public static bool HayLoseta(int x, int y)
	{
		return _conLoseta.Contains((x, y));
	}

	public static string SalaDelTerreno(Dmap.Interactable o)
	{
		if (o?.Pos == null || o.Pos.Length < 2)
		{
			return null;
		}
		int[] array = ObjetosTam.De(o.Tipo, o.Rot);
		string text = null;
		for (int i = -1; i <= array[0]; i++)
		{
			for (int j = -1; j <= array[1]; j++)
			{
				bool flag = i >= 0 && j >= 0 && i < array[0] && j < array[1];
				if (GrupoDeCasilla.TryGetValue((o.Pos[0] + i, o.Pos[1] + j), out var value) && !string.IsNullOrEmpty(value) && _ocultas.ContainsKey(value) && ((text == null) | flag))
				{
					text = value;
				}
			}
		}
		return text;
	}

	public static bool TerrenoParaLuego(Dmap.Interactable o)
	{
		if (o?.Pos == null || o.Pos.Length < 2)
		{
			return false;
		}
		int[] array = ObjetosTam.De(o.Tipo, o.Rot);
		string text = null;
		for (int i = -1; i <= array[0]; i++)
		{
			for (int j = -1; j <= array[1]; j++)
			{
				bool flag = i >= 0 && j >= 0 && i < array[0] && j < array[1];
				if (GrupoDeCasilla.TryGetValue((o.Pos[0] + i, o.Pos[1] + j), out var value) && !string.IsNullOrEmpty(value) && _ocultas.ContainsKey(value) && ((text == null) | flag))
				{
					text = value;
				}
			}
		}
		if (text == null)
		{
			return false;
		}
		if (!_terrenoLuego.TryGetValue(text, out var value2))
		{
			value2 = (_terrenoLuego[text] = new List<Dmap.Interactable>());
		}
		value2.Add(o);
		Bootstrap.Log("  " + o.Tipo + " espera a que salga la sala «" + text + "»");
		return true;
	}

	// v0.1.14C.054 (fix #3 D eliminada / fix #3 A): ¿hay una pieza de reserva para este tipo? Sin ella, la
	// escalera o el puente va como ficha de mesa (fallback). `PasoTerrenoPara` la usa de guardia rápida; los
	// llamantes pueden consultarla directamente para decidir el camino ANTES de construir pasos.
	internal static bool HayTerrenoDisponible(string tipo)
	{
		List<GameTile> list = ((tipo == "Bridge") ? _puentes : _escaleras);
		return list.Count > 0;
	}

	// v0.1.14C.053 (.048 cableado): entrega UNA pieza de reserva para un item de terreno construyendo su
	// `PasoTerreno`, con las mismas guardias que la firma bool original de `PonerTerreno` (devuelve null ante
	// `!Listo()` o reserva agotada → el llamante aplica el mismo fallback que tenía ante un `false`). El
	// parámetro `yaEntregadas` registra las piezas ya entregadas dentro del lote: como el consumo real ocurre en
	// `Aplicar` (momento de presentación), sin él dos pasos del mismo lote cogerían la MISMA pieza de cabeza.
	internal static Paso PasoTerrenoPara(Dmap.Interactable item, List<GameTile> yaEntregadas)
	{
		if (!Listo())
		{
			return null;
		}
		if (!HayTerrenoDisponible(item.Tipo))
		{
			return null; // v0.1.14C.054 (fix #3 A): reserva vacía → el llamante aplica su fallback (con su propio log)
		}
		List<GameTile> reserva = ((item.Tipo == "Bridge") ? _puentes : _escaleras);
		foreach (GameTile val in reserva)
		{
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && !yaEntregadas.Contains(val))
			{
				yaEntregadas.Add(val);
				return PasoTerreno(item.Tipo, val, item.Pos, item.Altura, item.Rot);
			}
		}
		return null;
	}

	// v0.1.14C.053 (.048 cableado): drena `_terrenoLuego[grupo]` construyendo UN `PasoTerreno` por item (en vez
	// de llamar a `PonerTerreno` directamente). Cada paso muestra su cuadro «poner_terreno», «Continuar» quita
	// el contorno y «back» devuelve la pieza a la reserva en su índice original. Si no hay piezas para un tipo,
	// conserva el mensaje legacy «va como ficha de mesa» (mismo efecto que el `false` anterior: no se coloca).
	private static List<Paso> PasosTerrenoDe(string grupo)
	{
		List<Paso> pasos = new List<Paso>();
		if (!_terrenoLuego.TryGetValue(grupo, out var value))
		{
			return pasos;
		}
		_terrenoLuego.Remove(grupo);
		List<GameTile> yaEntregadas = new List<GameTile>();
		foreach (Dmap.Interactable item in value)
		{
			Paso pasoTerreno = PasoTerrenoPara(item, yaEntregadas);
			if (pasoTerreno == null)
			{
				Bootstrap.Log("  no quedan piezas de " + item.Tipo + " para la sala «" + grupo + "»; va como ficha de mesa");
				continue;
			}
			pasos.Add(pasoTerreno);
		}
		return pasos;
	}

	private static void SacarTerrenoDe(string grupo)
	{
		// v0.1.14C.053: la ruta masiva `LoDeLaSala` no tiene anfitrión (`Revelar` solo llega aquí con
		// `Anfitrion == null`), así que el diario no puede presentar cuadros: los pasos se APLICAN y CONFIRMAN
		// directamente — mismo efecto colocador que antes vía `PonerTerreno`, pero ahora el contorno queda
		// apagado al colocar (antes se encendía y esperaba a un cuadro que nunca llegaría). La ruta con
		// anfitrión (`RevelarUnaAUna`) presenta los pasos de `PasosTerrenoDe` con `Diario.Recorrer`.
		foreach (Paso paso in PasosTerrenoDe(grupo))
		{
			paso.Aplicar?.Invoke();
			paso.Confirmar?.Invoke();
		}
	}

	private static void Registrar(GameEncounter encuentro, GameTile pieza)
	{
		try
		{
			GameTile[] array = encuentro.AllTiles ?? new GameTile[0];
			if (!FFGTools.Contains<GameTile>(array, pieza))
			{
				encuentro.AllTiles = ((IEnumerable<GameTile>)array).Concat((IEnumerable<GameTile>)new GameTile[1] { pieza }).ToArray();
			}
			if ((UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion != (UnityEngine.Object)null && !Settings.SkipAnimations)
			{
				((MonoBehaviour)DescentForgeRuntime.Anfitrion).StartCoroutine(RehacerRejilla(null));
			}
			else
			{
				SingletonBehaviour<GameController>.Instance.ResetLineOfSightCoordinates();
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo registrar el terreno en la rejilla: " + ex.Message);
		}
	}

	private static void ComprobarTerreno(string tipo, GameTile pieza, int[] celda, int rot)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			GameGridCoordinates[] array = pieza?.LocalGridCoords;
			if (array == null || array.Length == 0)
			{
				return;
			}
			int[] array2 = ObjetosTam.De(tipo, rot);
			HashSet<Vector2Int> esperadas = new HashSet<Vector2Int>();
			for (int i = 0; i < array2[0]; i++)
			{
				for (int j = 0; j < array2[1]; j++)
				{
					esperadas.Add(new Vector2Int(celda[0] + i, celda[1] + j));
				}
			}
			HashSet<Vector2Int> reales = new HashSet<Vector2Int>();
			GameGridCoordinates[] array3 = array;
			foreach (GameGridCoordinates val in array3)
			{
				if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && !val.OutOfBounds)
				{
					reales.Add(new Vector2Int(Mathf.RoundToInt(((Component)val).transform.position.x), -Mathf.RoundToInt(((Component)val).transform.position.z)));
				}
			}
			if (reales.SetEquals(esperadas))
			{
				Bootstrap.Log($"    âœ“ {tipo} rot {rot}: ocupa las {reales.Count} casillas " + $"que el editor reservó ({array2[0]}×{array2[1]} desde " + $"{celda[0]},{celda[1]})");
				return;
			}
			List<Vector2Int> values = esperadas.Where((Vector2Int c) =>
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				return !reales.Contains(c);
			}).Take(4).ToList();
			List<Vector2Int> values2 = reales.Where((Vector2Int c) =>
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				return !esperadas.Contains(c);
			}).Take(4).ToList();
			Bootstrap.Log($"    âœ— {tipo} rot {rot} en {celda[0]},{celda[1]}: el editor " + $"reservó {esperadas.Count} casillas ({array2[0]}×{array2[1]}) y " + string.Format("ocupa {0}; faltan [{1}], ", reales.Count, string.Join(" ", values)) + "sobran [" + string.Join(" ", values2) + "]");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("comprobando el terreno: " + ex.Message);
		}
	}

	private static Vector2Int Esquina(GameTile pieza, int rot)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		GameGridCoordinates[] array = pieza?.LocalGridCoords;
		if (array == null || array.Length == 0)
		{
			return Vector2Int.zero;
		}
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		GameGridCoordinates[] array2 = array;
		foreach (GameGridCoordinates val in array2)
		{
			if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null))
			{
				Vector2Int val2 = GirarCelda(val.LocalCoordinates.x, -val.LocalCoordinates.y, rot);
				if (val2.x < num)
				{
					num = val2.x;
				}
				if (val2.y < num2)
				{
					num2 = val2.y;
				}
			}
		}
		if (num != int.MaxValue)
		{
			return new Vector2Int(num, num2);
		}
		return Vector2Int.zero;
	}

	private static Vector2Int GirarCelda(int x, int y, int rot)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		return ((rot % 360 + 360) % 360) switch
		{
			90 => new Vector2Int(-y, x), 
			180 => new Vector2Int(-x, -y), 
			270 => new Vector2Int(y, -x), 
			_ => new Vector2Int(x, y), 
		};
	}
}
