using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using FFG.Core;
using FFG.D3;
using FFG.D3.UI;
using NodeCanvas.DialogueTrees;
using NodeCanvas.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DescentForge;

public static class Objetos
{
	public class EnMesa
	{
		public int Indice;

		public Dmap.Trigger Trigger;

		public Dmap.Interactable Datos;

		public string Casilla;

		public bool Usado;

		public bool EnElTablero;

		public GameVisibility Vista;

		public float? Reposo;

		public Collider Toque;

		public bool Oficial;

		public GameInteractable Suyo;

		public int Veces;

		public bool Logrado;

		public bool Retirado;

		public bool Bloqueada;

		// v0.1.14C.055: último estado de visibilidad conocido del objeto (lo mantiene `Enseñar`) para que
		// «Atrás» sepa si debe hacer reaparecerlo sin depender de los tweens del motor.
		public bool VistaVisible = true;

		// v0.1.14C.072: token de la última interacción registrada con esta pieza. Cada uso con trigger lo
		// incrementa y su `alCerrar` captura el valor; si «Atrás» pasa antes (`DesandarUnUso` también lo
		// incrementa), un ocultamiento diferido pendiente — p.ej. la puerta que se oculta al cerrar una
		// narración encolada — queda invalidado y ya no vuelve a esconder la pieza.
		public int GenUso;

		public string Grupo;

		public bool UsadoAlgunaVez => Logrado;

		public string Etiqueta
		{
			get
			{
				if (!string.IsNullOrEmpty(Datos?.Nombre))
				{
					return Datos.Nombre;
				}
				return Nombre(Datos?.Tipo);
			}
		}
	}

	public class Pulsable : MonoBehaviour, IClickable
	{
		public EnMesa Puesto;

		private static bool _dicho;

		public bool Click()
		{
			if (Puesto == null || Puesto.Usado)
			{
				return false;
			}
			if (!_dicho)
			{
				_dicho = true;
				Bootstrap.Log("los objetos se pulsan por la vía del juego (IClickable)");
			}
			if (SingletonBehaviour<GameController>.IsInitialized && SingletonBehaviour<GameController>.Instance.IsEndingRound)
			{
				return false;
			}
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if (((instance != null) ? instance.Messages : null) != null && instance.Messages.IsShowingMessage)
			{
				return false;
			}
			if (((instance != null) ? instance.StoryMessages : null) != null && instance.StoryMessages.IsShowingMessage)
			{
				return false;
			}
			UIHeroStatusDialog val = (SingletonBehaviour<UIGame>.IsInitialized ? SingletonBehaviour<UIGame>.Instance.HeroMenu : null);
			int num = (((UnityEngine.Object)(object)val != (UnityEngine.Object)null) ? val.SelectedIndex : (-1));
			if (num < 0 && _heroeAntes >= 0 && Time.unscaledTime - _heroeSalioEn < 0.6f)
			{
				num = _heroeAntes;
				Bootstrap.Log("  (el juego había desmarcado al héroe al apretar; vale el que estaba elegido)");
			}
			_heroeAntes = -1;
			if (num < 0)
			{
				Bootstrap.Log("vista previa de «" + Puesto.Etiqueta + "» (sin héroe elegido)");
				Ojear(Puesto);
				return true;
			}
			SerializedPlayer val2 = null;
			try
			{
				GameData instance2 = SingletonBehaviour<GameData>.Instance;
				SerializedGame val3 = ((instance2 != null) ? instance2.Data : null);
				if (val3 != null && num < val3.ActivePlayers.Count)
				{
					val2 = val3.ActivePlayers[num];
				}
			}
			catch
			{
			}
			string etiqueta = Puesto.Etiqueta;
			string text;
			if (val2 == null)
			{
				text = "";
			}
			else
			{
				HeroModel model = val2.Model;
				text = " con " + ((model != null) ? ((UnityEngine.Object)model).name : null);
			}
			Bootstrap.Log("el jugador pulsa «" + etiqueta + "»" + text);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				val.SelectedIndex = -1;
			}
			Usar(Puesto, val2);
			return true;
		}
	}

	public class Toques : MonoBehaviour
	{
		private Vector3 _empezo;

		private bool _empezoEnVentana;

		private const float ARRASTRE = 10f;

		private static string _deDonde;

		private static bool SobreVentana()
		{
			EventSystem current = EventSystem.current;
			if ((UnityEngine.Object)(object)current != (UnityEngine.Object)null)
			{
				return current.IsPointerOverGameObject();
			}
			return false;
		}

		private void Update()
		{
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_0124: Unknown result type (might be due to invalid IL or missing references)
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				if (PanelMapas.Abierto || Partida.Guardando())
				{
					return;
				}
				if (Input.GetMouseButtonDown(0))
				{
					_empezo = Input.mousePosition;
					_empezoEnVentana = SobreVentana();
				}
				if (!Input.GetMouseButtonUp(0) || _empezoEnVentana || SobreVentana())
				{
					return;
				}
				Vector3 val = Input.mousePosition - _empezo;
				if (val.magnitude > 10f || !SingletonBehaviour<GameSceneController>.IsInitialized)
				{
					return;
				}
				Camera val2 = Camara();
				if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
				{
					return;
				}
				PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
				if ((((instance != null) ? instance.Messages : null) != null && instance.Messages.IsShowingMessage) || (((instance != null) ? instance.StoryMessages : null) != null && instance.StoryMessages.IsShowingMessage))
				{
					return;
				}
				RaycastHit[] array = Physics.RaycastAll(val2.ScreenPointToRay(Input.mousePosition), 200f);
				Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
				RaycastHit[] array2 = array;
				for (int num = 0; num < array2.Length; num++)
				{
					RaycastHit val3 = array2[num];
					if (!((UnityEngine.Object)(object)val3.collider == (UnityEngine.Object)null))
					{
						Pulsable componentInParent = ((Component)val3.collider).GetComponentInParent<Pulsable>();
						if (componentInParent?.Puesto != null && !componentInParent.Puesto.Usado)
						{
							componentInParent.Click();
							break;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("mirando los toques: " + ex.Message);
			}
		}

		private static Camera Camara()
		{
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			InputController inputSystem = instance.InputSystem;
			GameCamera val = ((inputSystem != null) ? inputSystem.InputCamera : null) ?? instance.CameraEncounter;
			Camera val2 = null;
			string text = "no hay";
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				if ((UnityEngine.Object)(object)val.Camera != (UnityEngine.Object)null)
				{
					val2 = val.Camera;
					text = "GameCamera.Camera";
				}
				else
				{
					val2 = ((Component)val).GetComponentInChildren<Camera>();
					if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
					{
						text = "un hijo del aparejo";
					}
				}
			}
			if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
			{
				val2 = Camera.main;
				text = (((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null) ? "Camera.main" : "no hay");
			}
			if (text != _deDonde)
			{
				_deDonde = text;
				Bootstrap.Log("vigilante de clics: cámara desde «" + text + "»");
			}
			return val2;
		}
	}

	private const int POR_TANDA = 3;

	private const float PACIENCIA_TANDA = 120f;

	private static List<Dmap.Interactable> _terrenoDelMapa = new List<Dmap.Interactable>();

	private static readonly List<GameInteractable> _reserva = new List<GameInteractable>();

	public static readonly List<EnMesa> Puestos = new List<EnMesa>();

	private static readonly Dictionary<string, string> RUTAS = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["Chest"] = "d3/terrain/chest/chest.prefab",
		["Shelf"] = "d3/terrain/bookshelf/bookshelf.prefab",
		["Lectern"] = "d3/terrain/altar/altar.prefab",
		["Well"] = "d3/terrain/well/well.prefab",
		["Cauldron"] = "d3/terrain/cauldron/terrain_cauldron.prefab",
		["Door"] = "d3/terrain/door/door.prefab",
		["SightToken"] = "d3/tokens/exploration token/exploration token.prefab",
		["InteractToken"] = "d3/tokens/interact token/interact token.prefab",
		["Bell"] = "d3/terrain/bell/bell.prefab",
		["BloodShrine"] = "d3/terrain/bloodshrine/blood shrine.prefab",
		["Fire"] = "d3/terrain/fire/fire.prefab",
		["Ladder"] = "d3/terrain/ladder/short/ladder_short.prefab",
		["Statue"] = "d3/terrain/statue/statue.prefab",
		["Wagon"] = "d3/terrain/wagon/wagon.prefab",
		["Vault"] = "d3/terrain/platform&vault/vault.prefab",
		["Platform"] = "d3/terrain/platform&vault/platform.prefab",
		["Archway"] = "d3/terrain/archway/archway.prefab",
		["Barricade"] = "d3/terrain/spiked barricade/spiked barricade.prefab",
		["Bridge"] = "d3/terrain/bridge/bridge.prefab",
		["DragonArch"] = "d3/terrain/dragonarch/terrain_dragonarch.prefab",
		["DragonHead"] = "d3/terrain/dragonhead/terrain_dragonhead.prefab",
		["Gate"] = "d3/terrain/gate/gate.prefab",
		["Pillar"] = "d3/terrain/pillar/medium/pillar.prefab",
		["PillarShort"] = "d3/terrain/pillar/short/pillar_short.prefab",
		["PillarTall"] = "d3/terrain/pillar/tall/pillar_tall.prefab",
		["PillarPush"] = "d3/terrain/pillar/medium/pillar (pushable).prefab",
		["PillarPushShort"] = "d3/terrain/pillar/short/pillar_short.prefab",
		["LadderMedium"] = "d3/terrain/ladder/medium/ladder_medium.prefab",
		["RoundTable"] = "d3/terrain/round table/round table.prefab",
		["Staircase"] = "d3/terrain/staircase/staircase.prefab",
		["StoneTable"] = "d3/terrain/stone table/stone table.prefab",
		["Tree"] = "d3/terrain/tree/tree.prefab"
	};

	private static readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

	public static readonly List<string> Colocados = new List<string>();

	// v0.1.14C.028 → .045 (Fase 3 del undo por diario): estado del lote de objetos — análogo al de las losetas
	// (Tablero._batchActual, .023/.024). `Poner` pasó a pasos de diario (`PasoObjeto` + `Diario.Recorrer`) y ya NO
	// usa estas banderas; las siguen usando `Presentar`/`RevelarPresentando`, el camino propio de revelación de
	// salas. En la revelación, el «back» en un objeto que no es el primero marca `hayDeshacerObjetos` y
	// `Presentar` sale sin reabrir su cuadro, de modo que el bucle padre retrocede al objeto anterior y reabre SU
	// cuadro (los ya confirmados se conservan). El lote se limpia al salir.
	private static List<EnMesa> _tandaActual = null;
	private static int _indiceEnTanda = -1;
	private static bool hayDeshacerObjetos = false;
	// v0.1.14C.040: lo marca `Presentar` cuando sale por el «back» del cuadro del objeto (en cualquier índice).
	// Lo lee `RevelarPresentando`, para poder retroceder también en el primer objeto de su tanda (índice 0), donde
	// `hayDeshacerObjetos` no marca nada. `Poner` (.045, pasos de diario) ya no consulta ninguna de las dos.
	private static bool salioPorDeshacer = false;

	private static int _heroeAhora = -1;

	private static int _heroeAntes = -1;

	private static float _heroeSalioEn;

	public static IEnumerable<EnMesa> Disponibles => Puestos.Where((EnMesa p) => !p.Usado);

	public static IEnumerator Poner(Dmap m)
	{
		Bootstrap.Log("[029] objetos: Empiezo a poner");
		Limpiar();
		List<Dmap.Interactable> lista = m?.Contenido?.Objetos;
		if (lista == null || lista.Count == 0)
		{
			Bootstrap.Log("[029] el mapa no declara objetos interactivos");
			yield break;
		}
		_terrenoDelMapa = lista.Where((Dmap.Interactable o) => o != null && EsTerreno(o.Tipo)).ToList();
		for (int i = 0; i < 40; i++)
		{
			if (RejillaLista())
			{
				break;
			}
			yield return null;
		}
		yield return CargarPrefabs((from o in lista
			where o != null
			select o.Tipo).Concat(new string[1] { "SightToken" }));
		ReunirReserva();
		List<EnMesa> iniciales = new List<EnMesa>();
		HashSet<int> hashSet = EscondidosAlEmpezar(m);
		// v0.1.14C.053 (.048 cableado): el terreno del mapa ya no se coloca directamente con `PonerTerreno` —
		// se construyen sus pasos de diario (`Tablero.PasoTerrenoPara`). v0.1.14C.054 (fix #3 B): esos pasos van
		// EN LA MISMA lista que los objetos iniciales, en el orden del mapa (un solo `Diario.Recorrer` al final);
		// `indicesTerreno` guarda la posición de mapa de cada paso de terreno para poder entrelazarlos.
		// `piezasTerrenoEntregadas` reparte piezas distintas de reserva dentro del lote: como el consumo real
		// ocurre en `Aplicar` (momento de presentación), sin él dos pasos cogerían la misma pieza.
		List<GameTile> piezasTerrenoEntregadas = new List<GameTile>();
		List<Paso> pasosTerreno = new List<Paso>();
		List<int> indicesTerreno = new List<int>();
		for (int num = 0; num < lista.Count; num++)
		{
			Dmap.Interactable interactable = lista[num];
			if (interactable == null)
			{
				continue;
			}
			string text = ((interactable.Pos != null && interactable.Pos.Length >= 2) ? $"{interactable.Pos[0]}, {interactable.Pos[1]}" : "—");
			if (EsTerreno(interactable.Tipo) && Tablero.TerrenoParaLuego(interactable))
			{
				Colocados.Add(Nombre(interactable.Tipo) + "  →  " + text + "  (" + Textos.T("ya_puesta") + ")");
				continue;
			}
			// v0.1.14C.053 (.048 cableado): construye el paso del diario de la pieza en vez de llamar a
			// `Tablero.PonerTerreno` (eliminado en .054, fix #3 D). Sin piezas de reserva disponibles, cae —como
			// el antiguo `false`— al ficha-de-mesa de más abajo, ahora CON su mensaje en el log (fix #3 E.2).
			if (EsTerreno(interactable.Tipo))
			{
				Paso pasoTerreno = Tablero.PasoTerrenoPara(interactable, piezasTerrenoEntregadas);
				if (pasoTerreno != null)
				{
					pasosTerreno.Add(pasoTerreno);
					indicesTerreno.Add(num); // posición de mapa para entrelazar con los objetos (.054 fix #3 B)
					Colocados.Add(Nombre(interactable.Tipo) + "  →  " + text + "  (" + Textos.T("ya_puesta") + ")");
					continue;
				}
				Bootstrap.Log("  no quedan piezas de reserva de " + Nombre(interactable.Tipo) + "; «" + Nombre(interactable.Tipo) + "» en " + text + " va como ficha de mesa");
			}
			EnMesa enMesa = new EnMesa
			{
				Indice = num,
				Datos = interactable,
				Casilla = text,
				Bloqueada = (interactable.Bloqueada && EsPuerta(interactable.Tipo))
			};
			Puestos.Add(enMesa);
			GameObject val = ((interactable.Pos != null && interactable.Pos.Length >= 2) ? Cuerpo(interactable.Tipo) : null);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && Plantar(val, enMesa, interactable))
			{
				enMesa.EnElTablero = true;
				// v0.1.14C.032: acotación de la regla .031 — sólo las puertas que REVELAN SU PROPIA SALA al interactuar con ellas
				// son imposibles de esconder (el guion las abre y muchas salas salen precisamente al interactuar con su puerta;
				// ver §11.6 de UndoBackSystem). El resto conserva el comportamiento anterior a .031: espera en la mesa
				// («… espera a que salga la sala …») hasta que Objetos.Revelar(grupo) la saque con animación.
				if (SalaDe(interactable, out var sala) && !(EsPuerta(interactable.Tipo) && RevelaSuPropiaSala(m, num, sala)))
				{
					enMesa.Grupo = sala;
					Enseñar(enMesa, visible: false);
					Bootstrap.Log("  «" + interactable.Tipo + "» espera a que salga la sala «" + sala + "»");
				}
				else
				{
					Enseñar(enMesa, visible: false, animar: false);
					if (!hashSet.Contains(num))
					{
						iniciales.Add(enMesa);
					}
				}
				Colocados.Add(Nombre(interactable.Tipo) + "  →  " + text + "  (" + Textos.T("ya_puesta") + ")");
			}
			else
			{
				Colocados.Add(Nombre(interactable.Tipo) + "  →  " + text + ((interactable.Altura > 0) ? $"  (altura {interactable.Altura})" : ""));
				if (!SalaDe(interactable, out var _) && !hashSet.Contains(num))
				{
					iniciales.Add(enMesa);
				}
			}
		}
		Bootstrap.Log($"objetos del mapa: {Puestos.Count} " + string.Join(" · ", Colocados));
		// v0.1.14C.045 (Fase 3) + v0.1.14C.054 (fix #3 B): los objetos iniciales se presentan UNO A UNO como
		// pasos del diario (`Diario.Recorrer`), en vez del bucle propio de .028. Cada objeto es un `PasoObjeto`:
		// «Continuar» lo deja aplicado y avanza; el «back» deshace el objeto actual y —si no es el primero—
		// rehace el cuadro del anterior con todo su realce; en el primer objeto solo lo deshace y lo vuelve a
		// presentar (.021 clásico). La guardia de época la lleva `Diario.Recorrer`. `_tandaActual`/`_indiceEnTanda`/
		// `hayDeshacerObjetos` quedan para el camino de revelación de salas (`Presentar`/`RevelarPresentando`,
		// con su propia fase posterior).
		List<Paso> pasosObjetos = new List<Paso>();
		for (int indice = 0; indice < iniciales.Count; indice++)
		{
			pasosObjetos.Add(PasoObjeto(iniciales[indice], indice, iniciales.Count));
		}
		// v0.1.14C.054 (fix #3 B): UNA sola presentación (`Diario.Recorrer`) con los pasos de terreno del mapa
		// ENTRELAZADOS por orden de mapa — antes: todas las piezas primero y después los objetos, en dos `Recorrer`
		// separados. Ambas listas ya vienen por índice de mapa ascendente (terreno: añadidos en el bucle; objetos:
		// `iniciales[].Indice`), así que la mezcla es una sola pasada sin necesidad de ordenar.
		List<Paso> pasos = new List<Paso>();
		int iTerreno = 0;
		int iObjeto = 0;
		while (iTerreno < pasosTerreno.Count || iObjeto < pasosObjetos.Count)
		{
			bool terminaTerreno = (iTerreno >= pasosTerreno.Count)
				|| (iObjeto < pasosObjetos.Count && indicesTerreno[iTerreno] > iniciales[iObjeto].Indice);
			if (!terminaTerreno)
			{
				pasos.Add(pasosTerreno[iTerreno++]);
			}
			else
			{
				pasos.Add(pasosObjetos[iObjeto++]);
			}
		}
		if (pasos.Count == 0)
		{
			yield break; // ni terreno ni objetos iniciales que presentar: no se toca el diario
		}
		Bootstrap.Log("[diario] presentando " + pasos.Count + " paso(s): " + pasosTerreno.Count + " pieza(s) de terreno y " + pasosObjetos.Count + " objeto(s), en orden de mapa");
		yield return Diario.Recorrer(DescentForgeRuntime.Anfitrion, pasos, null);
	}

	// v0.1.14C.045 (Fase 3 del undo por diario): un objeto inicial como paso de diario, modelado en el bloque de
	// la ficha de visión (Fase 2) pero con el huella de `ObjetosTam`, la cámara y el sonido que ya tenía
	// `Presentar`. Aplicar: muestra el objeto, le añade contorno y casillas resaltadas, enfoca la cámara
	// (.v0.1.14F: la Y del promedio fijada a 0f), reproduce «Place_Generic» y lo apunta en `Colocados`.
	// Revertir («back»): oculta sin animar (.025/.028), quita resaltado y contorno, y borra su entrada de
	// `Colocados` (espejo del retroceso de Enemigos .036). Titulo: «pon_objeto» si es el único, «pon_objetos»
	// en el primero de varios, «y_tambien» después (.028), seguido de «• nombre».
	private static Paso PasoObjeto(EnMesa objeto, int indice, int total)
	{
		EnMesa tandum = objeto;
		Dmap.Interactable datos = (tandum != null ? tandum.Datos : null);
		string tipo = (datos != null && datos.Tipo != null) ? datos.Tipo : "?";
		string nombre = string.IsNullOrEmpty(datos?.Nombre) ? Nombre(tipo) : datos.Nombre;
		bool conPos = ((datos != null) && (datos.Pos != null) && (datos.Pos.Length >= 2));
		string casilla = conPos ? ($"{datos.Pos[0]}, {datos.Pos[1]}") : "—";
		string titulo;
		if (total <= 1)
		{
			titulo = Textos.T("pon_objeto"); // único objeto del lote
		}
		else if (indice <= 0)
		{
			titulo = Textos.T("pon_objetos"); // primero de varios (.028)
		}
		else
		{
			titulo = Textos.T("y_tambien");
		}
		titulo += "\n• " + nombre + (((datos != null && datos.Altura > 0)) ? (" (" + Textos.T("piso", datos.Altura) + ")") : "");
		string colocado = (Nombre(tipo) + "  →  " + casilla
			+ ((datos != null && datos.Altura > 0) ? ("  (altura " + datos.Altura + ")") : ""));
		List<Transform> marcadas = new List<Transform>();
		List<GameObject> contornos = new List<GameObject>();
		List<Vector3> posiciones = new List<Vector3>();

		Paso paso = new Paso
		{
			Titulo = titulo,
			Aplicar = () =>
			{
				if (tandum == null || datos == null)
				{
					return;
				}
				GameSceneController gsc = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
				if (tandum.EnElTablero)
				{
					Enseñar(tandum, visible: true);
					// v0.1.14C.010: contorno del objeto mientras está en su cuadro de colocación.
					if (gsc != null && tandum.Vista != null)
					{
						try
						{
							gsc.AddOutline(((Component)tandum.Vista).gameObject);
							contornos.Add(((Component)tandum.Vista).gameObject);
						}
						catch (Exception exContorno)
						{
							Bootstrap.Log("  contorno del objeto «" + nombre + "»: " + exContorno.Message);
						}
					}
				}
				if (!conPos)
				{
					return; // sin casilla declarada: se muestra, pero no hay huella que marcar ni cámara que enfocar
				}
				posiciones.Add(((UnityEngine.Object)(object)tandum.Vista != (UnityEngine.Object)null) ? ((Component)tandum.Vista).transform.position : new Vector3((float)datos.Pos[0], (float)datos.Altura, (float)(-datos.Pos[1])));
				if (gsc == null || ObjetosTam.EnElCruce.Contains(datos.Tipo ?? ""))
				{
					return; // sin controlador o tipo en cruce: no se marcan casillas
				}
				int[] huella = ObjetosTam.De(datos.Tipo, datos.Rot);
				for (int i = 0; i < huella[0]; i++)
				{
					for (int j = 0; j < huella[1]; j++)
					{
						Transform cas = CasillaDe(datos.Pos[0] + i, datos.Pos[1] + j, datos.Altura);
						if ((UnityEngine.Object)(object)cas != (UnityEngine.Object)null && !marcadas.Contains(cas))
						{
							try
							{
								gsc.AddPersistentHighlight(cas);
								marcadas.Add(cas);
							}
							catch (Exception exCasilla)
							{
								Bootstrap.Log("  casilla resaltada del objeto «" + nombre + "»: " + exCasilla.Message);
							}
						}
					}
				}
				try
				{
					if (posiciones.Count > 0 && gsc.CameraEncounter != null)
					{
						gsc.CameraEncounter.FocusOn(new Vector3(posiciones.Average((Vector3 c) => c.x), 0f, posiciones.Average((Vector3 c) => c.z)));
					}
					SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent("Place_Generic");
				}
				catch
				{
				}
				if (!Colocados.Contains(colocado))
				{
					Colocados.Add(colocado);
				}
				Bootstrap.Log("[diario] objeto «" + tipo + "» aplicado (" + (indice + 1) + "/" + total + ")");
			},
			Confirmar = () =>
			{
				GameSceneController gsc = SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null;
				if (gsc != null)
				{
					foreach (Transform t in marcadas) { try { gsc.RemovePersitentHighlight(t); } catch { } }
					foreach (GameObject o in contornos) { try { if (o != null) gsc.RemoveOutline(o); } catch { } }
				}
				marcadas.Clear();
				contornos.Clear();
			},
			Revertir = () =>
			{
				GameSceneController gsc = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
				try
				{
					Enseñar(tandum, visible: false, animar: false); // .025/.028: sin animar — la de ocultar mataría al objeto ya re-presentado por el redo
				}
				catch (Exception exUndo)
				{
					Bootstrap.Log("  deshaciendo objeto «" + nombre + "»: " + exUndo.Message + "\n" + exUndo.StackTrace);
				}
				if (gsc != null)
				{
					foreach (Transform cas in marcadas)
					{
						try { gsc.RemovePersitentHighlight(cas); } // .025: el fallo debe verse en descentforge.log
						catch (Exception exCasilla) { Bootstrap.Log("  quitando la casilla marcada del deshacer: " + exCasilla.Message + "\n" + exCasilla.StackTrace); }
					}
					foreach (GameObject obj in contornos)
					{
						try { if (obj != null) gsc.RemoveOutline(obj); } // .025: ídem con el contorno
						catch (Exception exContorno) { Bootstrap.Log("  quitando el contorno del deshacer: " + exContorno.Message + "\n" + exContorno.StackTrace); }
					}
				}
				marcadas.Clear();
				contornos.Clear();
				posiciones.Clear();
				Colocados.Remove(colocado); // espejo de Enemigos .036: el retroceso deja el registro limpio
				Bootstrap.Log("[diario] objeto «" + tipo + "» deshecho (back)");
			},
		};
		paso.Reanudable = true; // v0.1.14C.068: Aplicar marca Colocados con guarda Contains y Revertir lo retira — conmutación limpia atravies back/forward repetidos.
		return paso;
	}

	// v0.1.14C.028: un cuadro por objeto. `indice` es su posición dentro de la tanda actual
	// (`_tandaActual`); el último elemento usa «y_tambien» como cabecera, igual que las tandas .025.
	private static IEnumerator Presentar(EnMesa objeto, int indice)
	{
		// v0.1.14C.030: EnMesa es una clase normal (no hereda de UnityEngine.Object), así que el chequeo con
		// «castclass UnityEngine.Object» reventaba con InvalidCastException en cuanto se entraba aquí: el cuadro
		// moría sin abrirse y todo el flujo se quedaba parado en silencio. Chequeo de referencia normal.
		if (objeto == null || objeto.Datos == null)
		{
			yield break;
		}
		Bootstrap.Log("[029] objetos: cuadro " + (indice + 1) + ": " + Nombre(objeto.Datos.Tipo));
		// v0.1.14C.028: época al abrir el cuadro; si cambia en medio (partida nueva), no se confirma nada.
		int epocaObjetos = Partida.Epoca;
		GameSceneController gsc = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
		List<Transform> marcadas = new List<Transform>();
		List<Vector3> list = new List<Vector3>();
		List<string> list2 = new List<string>();
		List<GameObject> resaltados = new List<GameObject>(); // v0.1.14C.010: track object GameObjects for outline removal
		EnMesa tandum = objeto;
		Dmap.Interactable datos = tandum.Datos;
			try
			{
				if (tandum.EnElTablero)
				{
					Enseñar(tandum, visible: true);
					// v0.1.14C.010: add outline to object when revealed during placement phase
					if (gsc != null && tandum.Vista != null)
					{
						try
						{
							gsc.AddOutline(((Component)tandum.Vista).gameObject);
							resaltados.Add(((Component)tandum.Vista).gameObject);
						}
						catch (Exception exOutline)
						{
							Bootstrap.Log("  outline objeto «" + datos?.Tipo + "»: " + exOutline.Message);
						}
					}
				}
				string text = (string.IsNullOrEmpty(datos.Nombre) ? Nombre(datos.Tipo) : datos.Nombre);
				list2.Add("• " + text + ((datos.Altura > 0) ? (" (" + Textos.T("piso", datos.Altura) + ")") : ""));
				if (datos.Pos == null || datos.Pos.Length < 2)
				{
					// objeto sin casilla: no se puede posicionar ni resaltar
				}
				else
				{
					if ((UnityEngine.Object)(object)tandum.Vista != (UnityEngine.Object)null)
				{
					list.Add(((Component)tandum.Vista).transform.position);
				}
				else
				{
					list.Add(new Vector3((float)datos.Pos[0], (float)datos.Altura, (float)(-datos.Pos[1])));
				}
				if ((UnityEngine.Object)(object)gsc == (UnityEngine.Object)null || ObjetosTam.EnElCruce.Contains(datos.Tipo ?? ""))
				{
					// sin controlador o tipo en cruce: no se marcan casillas
				}
				else
				{
					int[] array = ObjetosTam.De(datos.Tipo, datos.Rot);
				for (int i = 0; i < array[0]; i++)
				{
					for (int j = 0; j < array[1]; j++)
					{
						Transform val = CasillaDe(datos.Pos[0] + i, datos.Pos[1] + j, datos.Altura);
						if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && !marcadas.Contains(val))
						{
							gsc.AddPersistentHighlight(val);
							marcadas.Add(val);
						}
					}
				}
			}
			}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("  presentando «" + datos?.Tipo + "»: " + ex.Message);
			}
		try
		{
			if (list.Count > 0)
			{
				if (gsc != null)
				{
					GameCamera cameraEncounter = gsc.CameraEncounter;
					if (cameraEncounter != null)
					{
						// v0.1.14F: enfoque de cámara sobre los objetos restaurado; la Y del promedio
						// se fija a 0f (nivel del tablero, como el vanilla en AccionesMapa.cs caso
						// «focusCamera») para corregir el «paneo hacia arriba» al colocar objetos.
						cameraEncounter.FocusOn(new Vector3(list.Average((Vector3 c) =>
						{
							//IL_0000: Unknown result type (might be due to invalid IL or missing references)
							return c.x;
						}), 0f, list.Average((Vector3 c) =>
						{
							//IL_0000: Unknown result type (might be due to invalid IL or missing references)
							return c.z;
						})));
					}
				}
			}
			SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent("Place_Generic");
		}
		catch
		{
		}
		string text2;
		if (indice <= 0)
		{
			// primer objeto: cabecera propia («pon_objeto» si es el único de la tanda).
			text2 = ((_tandaActual != null && _tandaActual.Count == 1) ? Textos.T("pon_objeto") : Textos.T("pon_objetos"));
		}
		else
		{
			text2 = Textos.T("y_tambien");
		}
		bool seguir = false;
		// v0.1.14C.021: el «back» deshace la tanda (los objetos vuelven a quedar ocultos y se quitan su contorno
		// y sus casillas marcadas) y el cuadro pide confirmar de nuevo; solo entonces los objetos se muestran de
		// nuevo con todo su realce. El deshacer nunca ejecuta el «PerformUndo» del vanilla (parche .007).
		bool deshacerPulsado = false;
		Action deshacer = () =>
		{
			deshacerPulsado = true;
			// v0.1.14C.028: el «back» afecta SOLO al objeto de este cuadro (antes: la tanda entera).
			{
				try
				{
					Enseñar(tandum, visible: false, animar: false); // v0.1.14C.025/.028: sin animar — la animación de ocultar anterior mataría al objeto ya re-presentado
				}
				catch (Exception exUndo)
				{
					Bootstrap.Log("  deshaciendo objeto «" + datos?.Tipo + "»: " + exUndo.Message + "\n" + exUndo.StackTrace);
				}
			}
			if (gsc != null)
			{
				foreach (Transform item in marcadas)
				{
					try
					{
						gsc.RemovePersitentHighlight(item);
					}
				catch (Exception exCasilla) // v0.1.14C.025: el fallo ya no queda silenciado, debe verse en descentforge.log
				{
					Bootstrap.Log("  quitando la casilla marcada del deshacer: " + exCasilla.Message + "\n" + exCasilla.StackTrace);
				}
				}
				foreach (GameObject obj in resaltados)
				{
					try
					{
						if (obj != null)
						{
							gsc.RemoveOutline(obj);
						}
					}
				catch (Exception exContorno) // v0.1.14C.025: el fallo ya no queda silenciado, debe verse en descentforge.log
				{
					Bootstrap.Log("  quitando el contorno del deshacer: " + exContorno.Message + "\n" + exContorno.StackTrace);
				}
				}
			}
			marcadas.Clear();
			resaltados.Clear();
			list.Clear();
			list2.Clear();
			if (_tandaActual != null && indice > 0)
			{
				hayDeshacerObjetos = true; // Presentar sale sin reabrir y Poner retrocede al objeto anterior
			}
			Bootstrap.Log("deshecho el objeto «" + datos?.Tipo + "»: " + ((indice > 0) ? "retrocediendo al paso anterior en la tanda" : "vuelve a quedar oculto; el cuadro pide confirmar de nuevo"));
		};
		if (!Conversacion.Aviso(text2 + "\n" + string.Join("\n", list2), () =>
		{
			seguir = true;
		}, deshacer))
		{
			yield return (object)new WaitForSeconds(2f);
			seguir = true;
		}
		// v0.1.14C.003: se espera para siempre al usuario («Continuar»); sin tope de 120s.
		float limite = Time.unscaledTime + float.MaxValue;
		// v0.1.14C.029: sondeo del cuadro en curso — si a los 6 s no se ve ningún cuadro abierto, o «Continuar»
		// sigue vivo pasados 30 s, queda anotado en descentforge.log para localizar dónde se queda el flujo.
		float avisoVistoEn = Time.unscaledTime + 6f;
		bool avisoVisto = false;
		float confirmadoVivoEn = Time.unscaledTime + 30f;
		bool confirmadoVivoAvisado = false;
		while (!seguir && !deshacerPulsado && Time.unscaledTime < limite)
		{
			if (Partida.Epoca != epocaObjetos)
			{
				break; // v0.1.14C.028: época nueva durante el cuadro -> no confirmar nada
			}
			if (!avisoVisto && Time.unscaledTime > avisoVistoEn)
			{
				avisoVisto = Conversacion.HayCuadro;
				Bootstrap.Log("[029] objetos: tras 6 s esperando el cuadro de «" + datos?.Tipo + "», hay cuadro visible: " + avisoVisto);
			}
			if (!confirmadoVivoAvisado && Time.unscaledTime > confirmadoVivoEn)
			{
				confirmadoVivoAvisado = true;
				Bootstrap.Log("[029] objetos: el cuadro de «" + datos?.Tipo + "» lleva 30 s esperando confirmación y sigue sin cerrarse");
			}
			yield return new WaitForSeconds(1.5f);
		}
		if (Partida.Epoca != epocaObjetos)
		{
			// v0.1.14C.028: partida nueva / época distinta en medio del cuadro: no se confirma nada.
			Bootstrap.Log("la época cambió durante el cuadro de un objeto: no se confirma su colocación");
			yield break;
		}
		if (deshacerPulsado)
		{
			salioPorDeshacer = true; // v0.1.14C.040: señal para `RevelarPresentando` — cubre el índice 0, donde `hayDeshacerObjetos` no marca nada (`Poner` la ignora)
			// v0.1.14C.028: hubo un «back»: el objeto quedó oculto y el cuadro se cerró.
			//  - Objeto NO primero: `hayDeshacerObjetos` ya está marcado por el callback -> salimos sin
			//    reabrir y el bucle de Poner retrocede al anterior, conservando los confirmados.
			//  - Objeto primero (.021 clásico): el bucle reabre ESTE mismo cuadro (confirmar = redo con todo
			//    su realce; volver a deshacer lo oculta de nuevo). Desaparece la recursión «tanda completa».
			if (_tandaActual != null && indice > 0)
			{
				yield break;
			}
			// objeto primero (.021 clásico): salir sin reabrir; Poner volverá a presentar este mismo índice
			yield break;
		}
		if (!seguir)
		{
			// el cuadro nunca llegó a abrirse (Aviso devolvió false): no se confirma nada.
			yield break;
		}
		if (!((UnityEngine.Object)(object)gsc != (UnityEngine.Object)null))
		{
			yield break;
		}
		foreach (Transform item in marcadas)
		{
			try
			{
				gsc.RemovePersitentHighlight(item);
			}
			catch
			{
			}
		}
		// v0.1.14C.010: remove object outlines after Continue click
		foreach (GameObject obj in resaltados)
		{
			try
			{
				if (obj != null)
				{
					gsc.RemoveOutline(obj);
				}
			}
			catch (Exception exOutline)
			{
				Bootstrap.Log("  quitando outline objeto: " + exOutline.Message);
			}
		}
		Bootstrap.Log("objeto «" + datos?.Tipo + "» colocado y confirmado");
	}

	private static Transform CasillaDe(int x, int y, int piso)
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		if (!SingletonBehaviour<GameSceneController>.IsInitialized)
		{
			return null;
		}
		Transform result = null;
		float num = float.MaxValue;
		foreach (GameGridCoordinates value in SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Values)
		{
			if ((UnityEngine.Object)(object)value == (UnityEngine.Object)null || value.OutOfBounds)
			{
				continue;
			}
			Vector3 position = ((Component)value).transform.position;
			if (Mathf.RoundToInt(position.x) == x && -Mathf.RoundToInt(position.z) == y)
			{
				float num2 = Mathf.Abs(position.y - (float)piso);
				if (num2 < num)
				{
					num = num2;
					result = ((Component)value).transform;
				}
			}
		}
		return result;
	}

	private static HashSet<int> EscondidosAlEmpezar(Dmap m)
	{
		HashSet<int> hashSet = new HashSet<int>();
		foreach (Dmap.Trigger item in m?.Triggers ?? new List<Dmap.Trigger>())
		{
			if (item == null || item.Apagado || item.Evento?.Id != "mapStart" || (item.Condiciones?.Count ?? 0) > 0)
			{
				continue;
			}
			foreach (Dmap.Accion item2 in item.Acciones ?? new List<Dmap.Accion>())
			{
				if (item2?.Id == "hideObject")
				{
					hashSet.Add(Guion.Entero(item2.Params, "interactable", -1));
				}
			}
		}
		return hashSet;
	}

	// v0.1.14C.032: true si en el mapa hay ALGÚN trigger cuyo evento se dispara sobre este interactuable (interacted / doorOpened
	// con su nº de «interactable») y entre sus acciones —incluidas las ramas SiNo y las anidadas, vía TodasLasAcciones— revela
	// la sala «sala». Sólo esas puertas no pueden esperar a su sala: abrirlas es lo que la hace salir; esconderlas esperando
	// esa misma revelación deja el guion en deadlock (§11.3 de UndoBackSystem). El resto de puertas siguen el ciclo normal.
	private static bool RevelaSuPropiaSala(Dmap m, int indice, string sala)
	{
		if (string.IsNullOrEmpty(sala))
		{
			return false;
		}
		List<Dmap.Trigger> triggers = m?.Triggers ?? new List<Dmap.Trigger>();
		foreach (Dmap.Trigger disparador in triggers)
		{
			if (disparador == null || disparador.Evento == null || disparador.Apagado)
			{
				continue;
			}
			string idEvento = disparador.Evento.Id ?? "";
			if (!string.Equals(idEvento, "interacted", StringComparison.OrdinalIgnoreCase) && !string.Equals(idEvento, "doorOpened", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (Guion.Entero(disparador.Evento.Params, "interactable", -1) != indice)
			{
				continue;
			}
			foreach (Dmap.Accion accion in AccionesMapa.TodasLasAcciones(disparador))
			{
				if ((accion?.Id == "revealTiles" || accion?.Id == "revealRoom") && Guion.Texto(accion.Params, "group") == sala)
				{
					Bootstrap.Log("  la puerta no espera a su sala: el disparador «" + (disparador.Nombre ?? disparador.Id) + "» («" + idEvento + "») revela su propia sala «" + sala + "» al interactuar con ella");
					return true;
				}
			}
		}
		return false;
	}

	private static bool SalaDe(Dmap.Interactable o, out string sala)
	{
		sala = null;
		int num = o.Pos[0];
		int num2 = o.Pos[1];
		if (!ObjetosTam.EnElCruce.Contains(o.Tipo ?? ""))
		{
			if (Tablero.SalaEnPiso(num, num2, o.Altura, out sala))
			{
				return !string.IsNullOrEmpty(sala);
			}
			if (Tablero.GrupoDeCasilla.TryGetValue((num, num2), out sala) && !string.IsNullOrEmpty(sala))
			{
				return true;
			}
			if (Tablero.HayLoseta(num, num2))
			{
				return false;
			}
			foreach (Dmap.Interactable item in _terrenoDelMapa)
			{
				if (item == o || item.Pos == null || item.Pos.Length < 2)
				{
					continue;
				}
				int[] array = ObjetosTam.De(item.Tipo, item.Rot);
				if (num >= item.Pos[0] && num2 >= item.Pos[1] && num < item.Pos[0] + array[0] && num2 < item.Pos[1] + array[1])
				{
					string text = Tablero.SalaDelTerreno(item);
					if (!string.IsNullOrEmpty(text))
					{
						Bootstrap.Log("  «" + o.Tipo + "» va sobre " + item.Tipo + " sin loseta debajo: sale con la sala «" + text + "»");
						sala = text;
						return true;
					}
				}
			}
			return false;
		}
		bool flag = false;
		(int, int)[] array2 = new (int, int)[4]
		{
			(0, 0),
			(-1, 0),
			(0, -1),
			(-1, -1)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (num3, num4) = array2[i];
			if (Tablero.SalaEnPiso(num + num3, num2 + num4, o.Altura, out var sala2))
			{
				flag = true;
				if (!string.IsNullOrEmpty(sala2))
				{
					sala = sala2;
					return true;
				}
			}
		}
		if (flag)
		{
			return false;
		}
		array2 = new (int, int)[4]
		{
			(0, 0),
			(-1, 0),
			(0, -1),
			(-1, -1)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (num5, num6) = array2[i];
			if (Tablero.GrupoDeCasilla.TryGetValue((num + num5, num2 + num6), out var value) && !string.IsNullOrEmpty(value))
			{
				sala = value;
				return true;
			}
		}
		return false;
	}

	internal static bool EsFicha(string tipo)
	{
		if (!(tipo == "SightToken"))
		{
			return tipo == "InteractToken";
		}
		return true;
	}

	private static bool EsTerreno(string tipo)
	{
		if (!(tipo == "Staircase"))
		{
			return tipo == "Bridge";
		}
		return true;
	}

	private static void ReunirReserva()
	{
		_reserva.Clear();
		try
		{
			GameInteractable[] array = UnityEngine.Object.FindObjectsOfType<GameInteractable>(true);
			foreach (GameInteractable val in array)
			{
				if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
				{
					_reserva.Add(val);
				}
			}
			Bootstrap.Log($"objetos reaprovechables de la escena: {_reserva.Count}");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo reunir los objetos de la escena: " + ex.Message);
		}
	}

	private static GameObject Cuerpo(string tipo)
	{
		if (_prefabs.TryGetValue(tipo ?? "", out var value) && (UnityEngine.Object)(object)value != (UnityEngine.Object)null)
		{
			GameObject val = UnityEngine.Object.Instantiate<GameObject>(value);
			((UnityEngine.Object)val).name = "@" + (tipo ?? "objeto");
			return val;
		}
		if (_reserva.Count == 0)
		{
			return null;
		}
		string clave = (tipo ?? "").ToLowerInvariant();
		GameInteractable val2 = _reserva.FirstOrDefault((GameInteractable i) => !string.IsNullOrEmpty(clave) && (((UnityEngine.Object)i).name ?? "").ToLowerInvariant().Contains(clave));
		if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
		{
			Bootstrap.Log("  «" + tipo + "»: ni prefab propio ni nada parecido en la escena; se queda como ficha que pone el jugador");
			return null;
		}
		_reserva.Remove(val2);
		return ((Component)val2).gameObject;
	}

	private static bool Plantar(GameObject cuerpo, EnMesa puesto, Dmap.Interactable o)
	{
		try
		{
			Situar(cuerpo, o);
			bool flag = AtarLogica(cuerpo, puesto, o);
			Soltar(cuerpo, puesto);
			if (flag)
			{
				ContarLoQueTrae(cuerpo, puesto.Suyo, o);
				return true;
			}
			PonerNuestroClic(cuerpo, puesto, o);
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo plantar «" + o.Tipo + "»: " + ex.Message);
			return false;
		}
	}

	private static void Situar(GameObject cuerpo, Dmap.Interactable o)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = cuerpo.transform;
		Transform transform2 = ((Component)SingletonBehaviour<GameController>.Instance.CurrentEncounter).transform;
		transform.SetParent(transform2, true);
		cuerpo.SetActive(true);
		transform.rotation = Quaternion.Euler(0f, (float)o.Rot, 0f);
		int[] array = ObjetosTam.De(o.Tipo, o.Rot);
		Vector2 val = ObjetosTam.Centro(o.Tipo, o.Pos, o.Rot);
		float x = val.x;
		float y = val.y;
		float y2 = transform.position.y + ((o.Tipo == "PillarPush") ? 2.4f : 0f);
		transform.position = new Vector3(x, y2 + (float)o.Altura * 1f, 0f - y);
		if (o.Tipo == "Pillar" || o.Tipo == "PillarShort" || o.Tipo == "PillarTall")
		{
			transform.localScale = new Vector3(1f, 0.9f, 1f);
		}
		if (array[0] > 1 || array[1] > 1)
		{
			Bootstrap.Log($"  «{o.Tipo}» ocupa {array[0]}×{array[1]}: centrado en " + $"{x:0.0},{y:0.0} (su casilla es {o.Pos[0]},{o.Pos[1]})");
		}
	}

	private static bool AtarLogica(GameObject cuerpo, EnMesa puesto, Dmap.Interactable o)
	{
		GameInteractable val = Interactuable(cuerpo);
		bool flag = (puesto.Oficial = EsOficial(val, o));
		puesto.Suyo = val;
		ApartarGuionDeLaMision(cuerpo, o.Tipo);
		if (flag)
		{
			val.BlockActionIcon = o.AccionGratis;
			val.OnlyInteractWithClick = false;
			Enganchar(val, puesto);
		}
		else
		{
			DialogueTreeController[] componentsInChildren = cuerpo.GetComponentsInChildren<DialogueTreeController>(true);
			foreach (DialogueTreeController val2 in componentsInChildren)
			{
				try
				{
					if (((GraphOwner)val2).isRunning)
					{
						((GraphOwner)val2).StopBehaviour(true);
					}
				}
				catch
				{
				}
				((Behaviour)val2).enabled = false;
			}
			GameInteractable[] componentsInChildren2 = cuerpo.GetComponentsInChildren<GameInteractable>(true);
			foreach (GameInteractable obj2 in componentsInChildren2)
			{
				obj2.DTController = null;
				obj2.DTControllerPreview = null;
				obj2.DefaultPreview = false;
				obj2.OnlyInteractWithClick = false;
			}
		}
		return flag;
	}

	private static void Soltar(GameObject cuerpo, EnMesa puesto)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		GameVisibility val = (puesto.Vista = cuerpo.GetComponent<GameVisibility>());
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			val.AnimShow = (GameVisibility.VisibilityAnimationTypes)0;
			val.SetVisibility(true, true, GameVisibility.GetRandomAnimDelay());
			Bloquear(val, tapa: true);
		}
	}

	private static void ContarLoQueTrae(GameObject cuerpo, GameInteractable suyo, Dmap.Interactable o)
	{
		int num = Enumerable.Count(cuerpo.GetComponentsInChildren<Collider>(true), (Collider c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && !c.isTrigger);
		Bootstrap.Log("  «" + o.Tipo + "»: lógica del juego intacta " + $"({cuerpo.GetComponentsInChildren<DialogueTreeController>(true).Length}" + $" árbol(es), {num} collider(s), vista previa " + "«" + (string.IsNullOrEmpty(suyo.PreviewKey) ? "la genérica" : suyo.PreviewKey) + "»" + (o.AccionGratis ? ", no gasta acción" : "") + ")");
	}

	private static void PonerNuestroClic(GameObject cuerpo, EnMesa puesto, Dmap.Interactable o)
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected Obj, but got Unknown
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = cuerpo.transform;
		int num = 0;
		Collider val = null;
		Collider[] componentsInChildren = cuerpo.GetComponentsInChildren<Collider>(true);
		foreach (Collider val2 in componentsInChildren)
		{
			if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null || val2.isTrigger)
			{
				continue;
			}
			num++;
			GameObject val3 = new GameObject("@DescentForge-Pulsable");
			val3.layer = ((Component)val2).gameObject.layer;
			val3.transform.SetParent(((Component)val2).transform, false);
			val3.transform.localPosition = Vector3.zero;
			val3.transform.localRotation = Quaternion.identity;
			val3.transform.localScale = Vector3.one;
			Collider val4 = Clonar(val2, val3);
			val2.enabled = false;
			if ((UnityEngine.Object)(object)val4 == (UnityEngine.Object)null)
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)val3);
				val2.enabled = true;
				continue;
			}
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				val = val4;
			}
			val3.AddComponent<Pulsable>().Puesto = puesto;
		}
		puesto.Toque = val;
		Bootstrap.Log($"  «{o.Tipo}» de «{((UnityEngine.Object)transform).name}»: {num} collider(s), " + "capa " + LayerMask.LayerToName(((Component)transform).gameObject.layer) + $" ({((Component)transform).gameObject.layer})" + ((num == 0) ? "  ← SIN COLLIDER: no se podrá pulsar" : ""));
		if ((UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion != (UnityEngine.Object)null && (UnityEngine.Object)(object)((Component)DescentForgeRuntime.Anfitrion).GetComponent<Toques>() == (UnityEngine.Object)null)
		{
			((Component)DescentForgeRuntime.Anfitrion).gameObject.AddComponent<Toques>();
		}
	}

	private static IEnumerator CargarPrefabs(IEnumerable<string> tipos)
	{
		AssetBundleLoader ab = null;
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			ab = ((instance != null) ? instance.ABLoader : null);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("sin cargador de bundles: " + ex.Message);
		}
		if (ab == null)
		{
			yield break;
		}
		foreach (string tipo in tipos.Distinct(StringComparer.OrdinalIgnoreCase).ToList())
		{
			if (string.IsNullOrEmpty(tipo) || _prefabs.ContainsKey(tipo) || !RUTAS.TryGetValue(tipo, out var ruta))
			{
				continue;
			}
			GameObject prefab = null;
			try
			{
				prefab = ab.LoadAsset<GameObject>(ruta);
			}
			catch (Exception ex2)
			{
				Bootstrap.Log("«" + tipo + "»: " + ex2.Message);
			}
			if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
			{
				yield return Bundles.AsegurarPara<GameObject>(ruta, 15f);
				try
				{
					prefab = ab.LoadAsset<GameObject>(ruta);
				}
				catch (Exception ex3)
				{
					Bootstrap.Log("«" + tipo + "» tras cargar: " + ex3.Message);
				}
			}
			if ((UnityEngine.Object)(object)prefab != (UnityEngine.Object)null)
			{
				_prefabs[tipo] = prefab;
			}
			Bootstrap.Log("  prefab de «" + tipo + "»: " + (((UnityEngine.Object)(object)prefab != (UnityEngine.Object)null) ? "cargado" : "NO se pudo cargar"));
			ruta = null;
		}
	}

	public static void PuntoDeInteres(int[] celda, string nombre, Dmap.Trigger t)
	{
		Dmap.Interactable interactable = new Dmap.Interactable
		{
			Tipo = "SightToken", Nombre = nombre, Pos = celda, Rot = 0, Altura = 0
		};
		EnMesa enMesa = new EnMesa
		{
			Indice = -1, Trigger = t, Datos = interactable, Casilla = $"{celda[0]}, {celda[1]}"
		};
		Puestos.Add(enMesa);

		GameObject val = Cuerpo("SightToken");
		if (val == null || !Plantar(val, enMesa, interactable))
		{
			Colocados.Add(string.Format("{0}  →  {1}, {2}  ({3})", Nombre("SightToken"), celda[0], celda[1], nombre));
			return;
		}
		enMesa.EnElTablero = true;
		Enseñar(enMesa, visible: false, animar: false);

		string colocado = Nombre("SightToken") + "  →  " + celda[0] + ", " + celda[1] + "  (" + nombre + ")";
		List<Transform> marcadas = new List<Transform>();
		List<GameObject> contornos = new List<GameObject>();

		Paso paso = new Paso
		{
			Titulo = Textos.T("pon_objeto") + "\n• " + nombre,
			Aplicar = () =>
			{
				GameSceneController gsc = SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null;
				Enseñar(enMesa, visible: true);
				if (gsc != null && enMesa.Vista != null)
				{
					try { gsc.AddOutline(((Component)enMesa.Vista).gameObject); contornos.Add(((Component)enMesa.Vista).gameObject); }
					catch (Exception e) { Bootstrap.Log("  contorno de «" + nombre + "»: " + e.Message); }
				}
				if (gsc != null)
				{
					Transform casilla = CasillaDe(celda[0], celda[1], 0);
					if (casilla != null) { gsc.AddPersistentHighlight(casilla); marcadas.Add(casilla); }
				}
				if (!Colocados.Contains(colocado)) { Colocados.Add(colocado); }
			},
			Confirmar = () =>
			{
				GameSceneController gsc = SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null;
				if (gsc != null)
				{
					foreach (Transform t in marcadas) { try { gsc.RemovePersitentHighlight(t); } catch { } }
					foreach (GameObject o in contornos) { try { if (o != null) gsc.RemoveOutline(o); } catch { } }
				}
				marcadas.Clear();
				contornos.Clear();
			},
			Revertir = () =>
			{
				GameSceneController gsc = SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null;
				Enseñar(enMesa, visible: false, animar: false);
				if (gsc != null)
				{
					foreach (Transform c in marcadas) { try { gsc.RemovePersitentHighlight(c); } catch { } }
					foreach (GameObject o in contornos) { try { if (o != null) gsc.RemoveOutline(o); } catch { } }
				}
				marcadas.Clear();
				contornos.Clear();
				Colocados.Remove(colocado);
			},
		};
		paso.Reanudable = true; // v0.1.14C.068: mismo par conmutación-clean que el paso de colocación de lotes (ficha de visión incluida).

		DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
		if (anfitrion != null)
		{
			anfitrion.StartCoroutine(Diario.Recorrer(anfitrion, new List<Paso> { paso }, null));
		}
		else
		{
			Colocados.Add(colocado + "  (" + Textos.T("ya_puesta") + ")");
		}
	}

	// v0.1.14C.043: presenta un único objeto (ficha de visión u otro) con su propio cuadro de
	// confirmación, contorno y deshacer (back). Desde v0.1.14C.044 ya no se invoca desde
	// PuntoDeInteres (que ahora usa Diario.Recorrer); pendiente de retiro en fase posterior.
	private static IEnumerator PresentarConDeshacer(EnMesa objeto, int indice)
	{
		if (objeto == null || objeto.Datos == null)
		{
			yield break;
		}
		Bootstrap.Log("[043] presenteando «" + Nombre(objeto.Datos.Tipo) + "» con cuadro de confirmación");
		GameSceneController gsc = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
		List<Transform> marcadas = new List<Transform>();
		List<Vector3> list = new List<Vector3>();
		List<string> list2 = new List<string>();
		List<GameObject> resaltados = new List<GameObject>();
		EnMesa tandum = objeto;
		Dmap.Interactable datos = tandum.Datos;
		string text = null;
		try
		{
			if (tandum.EnElTablero)
			{
				Enseñar(tandum, visible: true);
				if (gsc != null && tandum.Vista != null)
				{
					try
					{
						gsc.AddOutline(((Component)tandum.Vista).gameObject);
						resaltados.Add(((Component)tandum.Vista).gameObject);
					}
					catch (Exception exOutline)
					{
						Bootstrap.Log("  outline «" + datos?.Tipo + "»: " + exOutline.Message);
					}
				}
			}
			text = (string.IsNullOrEmpty(datos.Nombre) ? Nombre(datos.Tipo) : datos.Nombre);
			list2.Add("• " + text + ((datos.Altura > 0) ? (" (" + Textos.T("piso", datos.Altura) + ")") : ""));
			if (datos.Pos != null && datos.Pos.Length >= 2)
			{
				if ((UnityEngine.Object)(object)tandum.Vista != (UnityEngine.Object)null)
				{
					list.Add(((Component)tandum.Vista).transform.position);
				}
				else
				{
					list.Add(new Vector3((float)datos.Pos[0], (float)datos.Altura, (float)(-datos.Pos[1])));
				}
				if ((UnityEngine.Object)(object)gsc != (UnityEngine.Object)null && !ObjetosTam.EnElCruce.Contains(datos.Tipo ?? ""))
				{
					int[] array = ObjetosTam.De(datos.Tipo, datos.Rot);
					for (int i = 0; i < array[0]; i++)
					{
						for (int j = 0; j < array[1]; j++)
						{
							Transform val = CasillaDe(datos.Pos[0] + i, datos.Pos[1] + j, datos.Altura);
							if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && !marcadas.Contains(val))
							{
								gsc.AddPersistentHighlight(val);
								marcadas.Add(val);
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  presentando «" + datos?.Tipo + "»: " + ex.Message);
		}
		try
		{
			if (list.Count > 0 && gsc != null)
			{
				GameCamera cameraEncounter = gsc.CameraEncounter;
				if (cameraEncounter != null)
				{
					cameraEncounter.FocusOn(new Vector3(list.Average((Vector3 c) => c.x), 0f, list.Average((Vector3 c) => c.z)));
				}
			}
			SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent("Place_Generic");
		}
		catch
		{
		}
		string text2 = Textos.T("pon_objeto");
		bool seguir = false;
		bool deshacerPulsado = false;
		Action deshacer = () =>
		{
			deshacerPulsado = true;
			try
			{
				Enseñar(tandum, visible: false, animar: false);
			}
			catch (Exception exUndo)
			{
				Bootstrap.Log("  deshaciendo «" + datos?.Tipo + "»: " + exUndo.Message + "\n" + exUndo.StackTrace);
			}
			if (gsc != null)
			{
				foreach (Transform item in marcadas)
				{
					try { gsc.RemovePersitentHighlight(item); }
					catch (Exception exCasilla) { Bootstrap.Log("  quitando casilla del deshacer: " + exCasilla.Message); }
				}
				foreach (GameObject obj in resaltados)
				{
					try { if (obj != null) gsc.RemoveOutline(obj); }
					catch (Exception exContorno) { Bootstrap.Log("  quitando contorno del deshacer: " + exContorno.Message); }
				}
			}
			marcadas.Clear();
			resaltados.Clear();
			list.Clear();
			list2.Clear();
			Bootstrap.Log("deshecho «" + datos?.Tipo + "»: vuelve a quedar oculto; el cuadro pide confirmar de nuevo");
		};
		if (!Conversacion.Aviso(text2 + "\n" + string.Join("\n", list2), () =>
		{
			seguir = true;
		}, deshacer))
		{
			yield return (object)new WaitForSeconds(2f);
			seguir = true;
		}
		float limite = Time.unscaledTime + float.MaxValue;
		float avisoVistoEn = Time.unscaledTime + 6f;
		bool avisoVisto = false;
		float confirmadoVivoEn = Time.unscaledTime + 30f;
		bool confirmadoVivoAvisado = false;
		while (!seguir && !deshacerPulsado && Time.unscaledTime < limite)
		{
			if (!avisoVisto && Time.unscaledTime > avisoVistoEn)
			{
				avisoVisto = Conversacion.HayCuadro;
				Bootstrap.Log("[043] objetos: tras 6 s esperando el cuadro de «" + datos?.Tipo + "», hay cuadro visible: " + avisoVisto);
			}
			if (!confirmadoVivoAvisado && Time.unscaledTime > confirmadoVivoEn)
			{
				confirmadoVivoAvisado = true;
				Bootstrap.Log("[043] objetos: el cuadro de «" + datos?.Tipo + "» lleva 30 s esperando confirmación y sigue sin cerrarse");
			}
			yield return new WaitForSeconds(1.5f);
		}
		if (deshacerPulsado)
		{
			Bootstrap.Log("«back»: «" + datos?.Tipo + "» no se coloca (deshecho)");
			yield break;
		}
		if (!seguir)
		{
			yield break;
		}
		if (gsc != null)
		{
			foreach (Transform item in marcadas)
			{
				try { gsc.RemovePersitentHighlight(item); }
				catch { }
			}
			foreach (GameObject obj in resaltados)
			{
				try { if (obj != null) gsc.RemoveOutline(obj); }
				catch (Exception exOutline) { Bootstrap.Log("  quitando outline objeto: " + exOutline.Message); }
			}
		}
		Colocados.Add(string.Format("{0}  →  {1}, {2}  ({3})  ({4})", Nombre("SightToken"), objeto.Casilla.Split(',')[0].Trim(), objeto.Casilla.Split(',')[1].Trim(), text, Textos.T("ya_puesta")));
		Bootstrap.Log("objeto «" + datos?.Tipo + "» colocado y confirmado");
		// Mensaje visible de colocación para que el jugador sepa que se colocó.
		Conversacion.Aviso(Textos.T("objeto_colocado", Nombre(datos.Tipo)), null);
	}

	public static void Limpiar()
	{
		Puestos.Clear();
		Colocados.Clear();
	}

	private static void ApartarGuionDeLaMision(GameObject cuerpo, string tipo)
	{
		try
		{
			DialogueTreeController[] componentsInChildren = cuerpo.GetComponentsInChildren<DialogueTreeController>(true);
			foreach (DialogueTreeController val in componentsInChildren)
			{
				if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null || !EsGuionDeLaMision(val))
				{
					continue;
				}
				try
				{
					if (((GraphOwner)val).isRunning)
					{
						((GraphOwner)val).StopBehaviour(true);
					}
				}
				catch
				{
				}
				((Behaviour)val).enabled = false;
				GameInteractable[] componentsInChildren2 = cuerpo.GetComponentsInChildren<GameInteractable>(true);
				foreach (GameInteractable val2 in componentsInChildren2)
				{
					if (!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null))
					{
						if (val2.DTController == val)
						{
							val2.DTController = null;
						}
						if (val2.DTControllerPreview == val)
						{
							val2.DTControllerPreview = null;
						}
					}
				}
				Bootstrap.Log("  «" + tipo + "»: apartado un árbol que era del guion de la misión prestada, no del objeto");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("mirando los árboles de «" + tipo + "»: " + ex.Message);
		}
	}

	private static bool EsGuionDeLaMision(DialogueTreeController arbol)
	{
		try
		{
			string text = Serializado(arbol, "boundGraphSerialization") ?? Serializado(((GraphOwner)arbol).graph, "_serializedGraph");
			if (string.IsNullOrEmpty(text))
			{
				return false;
			}
			return text.IndexOf("FFG.D3.Tasks.SetObjective", StringComparison.Ordinal) >= 0;
		}
		catch
		{
			return false;
		}
	}

	private static string Serializado(object donde, string campo)
	{
		if (donde == null)
		{
			return null;
		}
		FieldInfo field = donde.GetType().GetField(campo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
		Type type = donde.GetType();
		while (field == null && type != null)
		{
			field = type.GetField(campo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			type = type.BaseType;
		}
		return field?.GetValue(donde) as string;
	}

	private static GameInteractable Interactuable(GameObject cuerpo)
	{
		GameInteractable component = cuerpo.GetComponent<GameInteractable>();
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
		{
			return component;
		}
		return cuerpo.GetComponentsInChildren<GameInteractable>(true).FirstOrDefault();
	}

	private static bool EsOficial(GameInteractable suyo, Dmap.Interactable o)
	{
		if ((UnityEngine.Object)(object)suyo == (UnityEngine.Object)null || (UnityEngine.Object)(object)suyo.DTController == (UnityEngine.Object)null)
		{
			return false;
		}
		if (EsPuerta(o?.Tipo))
		{
			Bootstrap.Log("  «" + o?.Tipo + "»: su árbol del juego viene en blanco; va con la lógica del mod (las puertas las abre el guion)");
			return false;
		}
		string text = (o?.Comportamiento ?? "").Trim().ToLowerInvariant();
		switch (text)
		{
		case "custom":
		case "propio":
			return false;
		case "official":
		case "oficial":
			return true;
		default:
		{
			if (text != "")
			{
				Bootstrap.Log("  «" + o?.Tipo + "»: no sé qué es el comportamiento «" + text + "»; se deduce de lo que traiga escrito");
			}
			bool flag = !string.IsNullOrWhiteSpace(o?.Texto);
			Dmap.Botin botin = o?.Botin;
			bool flag2 = botin != null && ((!string.IsNullOrEmpty(botin.Modo) && botin.Modo != "none") || botin.Oro > 0 || botin.Materiales > 0 || botin.Recetas > 0 || botin.Equipo > 0);
			if (!flag)
			{
				return !flag2;
			}
			return false;
		}
		}
	}

	private static void Enganchar(GameInteractable suyo, EnMesa puesto)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected Obj, but got Unknown
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		try
		{
			IProcess dTController = (IProcess)(object)suyo.DTController;
			if (dTController != null)
			{
				dTController.OnProcessFinishedCallback = (OnFinishedDelegate)Delegate.Combine((Delegate?)(object)dTController.OnProcessFinishedCallback, (Delegate?)(OnFinishedDelegate)((IProcess proceso) =>
				{
					Terminado(puesto, proceso);
				}));
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude escuchar el final de «" + puesto.Etiqueta + "»: " + ex.Message);
		}
	}

	private static void VolcarPizarra(EnMesa p, IProcess proceso)
	{
		try
		{
			IProcess obj = ((proceso is DialogueTreeController) ? proceso : null);
			IBlackboard val = ((obj != null) ? ((GraphOwner)obj).blackboard : null);
			if (val == null)
			{
				return;
			}
			Dictionary<string, Variable> variables = val.variables;
			if (variables == null || variables.Count == 0)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder("    pizarra de «" + p.Etiqueta + "»:");
			foreach (KeyValuePair<string, Variable> item in variables)
			{
				string key = item.Key;
				Variable value = item.Value;
				stringBuilder.Append(string.Format(" {0}={1};", key, ((value != null) ? value.value : null) ?? "null"));
			}
			Bootstrap.Log(stringBuilder.ToString());
		}
		catch (Exception ex)
		{
			Bootstrap.Log("    (no pude leer la pizarra: " + ex.Message + ")");
		}
	}

	private static bool EsCofre(string tipo)
	{
		if (!string.Equals(tipo, "Chest", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(tipo, "Vault", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool CofreAbierto(IProcess proceso)
	{
		try
		{
			IProcess obj = ((proceso is DialogueTreeController) ? proceso : null);
			object obj2;
			if (obj == null)
			{
				obj2 = null;
			}
			else
			{
				IBlackboard blackboard = ((GraphOwner)obj).blackboard;
				obj2 = ((blackboard != null) ? blackboard.variables : null);
			}
			Dictionary<string, Variable> dictionary = (Dictionary<string, Variable>)obj2;
			if (dictionary == null || !dictionary.TryGetValue("Give Treasure", out var value) || value == null || value.value == null)
			{
				return true;
			}
			return !(value.value is bool flag) || flag;
		}
		catch
		{
			return true;
		}
	}

	private static void Terminado(EnMesa p, IProcess proceso)
	{
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		if (p == null)
		{
			return;
		}
		try
		{
			// v0.1.14C.058 (defecto A): las piezas OFICIALES (un «sight token» sin texto es oficial — EsOficial :1729-1736)
			// delegan el uso al vanilla en `Usar`, que retorna en :2234 ANTES del bloque de registro (:2291-2295); su trigger
			// disparaba desde aquí sin acción registrada ([055]), así que «Atrás» sobre el cuadro posterior no tenía acción
			// viva que deshacer y caía a la restauración clásica. Se registra AQUÍ, antes de tocar nada (Veces/Logrado), con
			// la MISMA puerta que `Usar`: pieza SIN trigger sigue siendo narración simple (.055/.057). Doble registro imposible:
			// esta vía y el bloque :2291 son mutuamente excluyentes por llamada (la oficial retorna en :2234).
			if (p.Trigger != null)
			{
				try
				{
					Guion.RegistrarAccion(); // marca la anterior como Consumida, captura estado+época y pinta la línea base del diario (MarcarCache [056])
					Guion.RegistrarFichaUsada(p.Indice, p.Veces, p.Logrado);
					Guion.RegistrarOrigenAccion(p); // v0.1.14C.081 (#1): esta pieza es el ORIGEN de la acción viva — su plegado la devolverá a usarse // DesandarUso devuelve contador/logrado al deshacer
				}
				catch (Exception exReg)
				{
					Bootstrap.Log("no pude registrar el uso de «" + p.Etiqueta + "» para deshacer: " + exReg.Message);
				}
			}
			p.Veces++;
			object obj = ((proceso != null) ? proceso.Context : null);
			SerializedPlayer val = (SerializedPlayer)((obj is SerializedPlayer) ? obj : null);
			Bootstrap.Log("«" + p.Etiqueta + "» usado" + (((UnityEngine.Object)(object)((val != null) ? val.Model : null) != (UnityEngine.Object)null) ? (" por " + ((UnityEngine.Object)val.Model).name) : "") + $" (vez {p.Veces})");
			VolcarPizarra(p, proceso);
			try
			{
				Bootstrap.Log("    tras usarlo: interactuable=" + (((UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null) ? ((object)p.Suyo.Flags/*cast due to constrained. prefix*/).ToString() : "—") + ", " + $"a la vista={(UnityEngine.Object)(object)p.Vista != (UnityEngine.Object)null && ((Component)p.Vista).gameObject.activeInHierarchy}");
			}
			catch
			{
			}
			if (Gastado(p))
			{
				Cerrar(p);
			}
			bool flag = !p.Oficial || !EsCofre(p.Datos?.Tipo) || CofreAbierto(proceso);
			if (flag)
			{
				p.Logrado = true;
			}
			else
			{
				Bootstrap.Log("    «" + p.Etiqueta + "» sigue cerrado: ha sido un intento");
			}
			if (p.Trigger != null)
			{
				Guion.Disparar(p.Trigger);
			}
			else
			{
				Guion.Interactuado(p.Indice, p.Datos?.Tipo, flag);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("tras usar el objeto: " + ex.Message);
		}
	}

	private static bool Gastado(EnMesa p)
	{
		string text = (p.Datos?.Usos ?? "").Trim().ToLowerInvariant();
		switch (text)
		{
		case "once":
		case "una":
			return p.Veces >= 1;
		case "always":
		case "siempre":
			return false;
		default:
		{
			if (int.TryParse(text, out var result))
			{
				if (result > 0)
				{
					return p.Veces >= result;
				}
				return false;
			}
			if (!p.Oficial)
			{
				return p.Veces >= 1;
			}
			return false;
		}
		}
	}

	private static void Cerrar(EnMesa p)
	{
		p.Usado = true;
		try
		{
			if ((UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null)
			{
				p.Suyo.Flags = (InteractFlags)0;
			}
			else if ((UnityEngine.Object)(object)p.Toque != (UnityEngine.Object)null)
			{
				p.Toque.enabled = false;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("cerrando el objeto: " + ex.Message);
		}
	}

	private static void Abrir(EnMesa p)
	{
		p.Usado = false;
		p.Veces = 0;
		try
		{
			if ((UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null)
			{
				p.Suyo.Flags = (InteractFlags)1;
			}
			else if ((UnityEngine.Object)(object)p.Toque != (UnityEngine.Object)null)
			{
				p.Toque.enabled = true;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("reponiendo el objeto: " + ex.Message);
		}
	}

	public static void VolcarHuellas()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected Obj, but got Unknown
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (_prefabs.Count == 0)
		{
			Bootstrap.Log("F9: todavía no hay prefabs cargados. Entra en un mapa que tenga objetos y vuelve a pulsar.");
			return;
		}
		GameObject val = new GameObject("@MidiendoObjetos");
		val.transform.position = new Vector3(0f, -500f, 0f);
		Bootstrap.Log("");
		Bootstrap.Log("═══ huella real de los objetos, medida en el juego ═══");
		Bootstrap.Log("  objeto            casillas   fuente        caja completa");
		foreach (KeyValuePair<string, GameObject> item in _prefabs.OrderBy((KeyValuePair<string, GameObject> p) => p.Key))
		{
			try
			{
				MedirUno(item.Key, item.Value, val.transform);
			}
			catch (Exception ex)
			{
				Bootstrap.Log($"  {item.Key,-16}  no se ha podido medir: {ex.Message}");
			}
		}
		UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
		Bootstrap.Log("═══ fin ═══");
		Bootstrap.Log("Lleva esto a tools/huellas-objetos.txt y pasa tools/comprobar_huellas_objetos.py");
	}

	private static void MedirUno(string tipo, GameObject prefab, Transform cajon)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = UnityEngine.Object.Instantiate<GameObject>(prefab, cajon);
		val.transform.localPosition = Vector3.zero;
		val.transform.localRotation = Quaternion.identity;
		val.SetActive(true);
		List<Vector2Int> list = new List<Vector2Int>();
		GameGridCoordinates[] array = (val.GetComponent<GameTile>() ?? val.GetComponentInChildren<GameTile>(true))?.LocalGridCoords;
		if (array != null && array.Length != 0)
		{
			Vector3 position = ((Component)(array.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && c.LocalCoordinates.x == 0 && c.LocalCoordinates.y == 0) ?? array.FirstOrDefault((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null))).transform.position;
			GameGridCoordinates[] array2 = array;
			foreach (GameGridCoordinates val2 in array2)
			{
				if (!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null) && !val2.OutOfBounds)
				{
					list.Add(new Vector2Int(Mathf.RoundToInt(((Component)val2).transform.position.x - position.x), -Mathf.RoundToInt(((Component)val2).transform.position.z - position.z)));
				}
			}
			string text = "GameTile";
			int num2 = list.Min((Vector2Int c) => c.x);
			int num3 = list.Max((Vector2Int c) => c.x);
			int num4 = list.Min((Vector2Int c) => c.y);
			int num5 = list.Max((Vector2Int c) => c.y);
			string text2 = string.Join(" ", from c in list
				orderby c.y, c.x
				select $"{c.x},{c.y}");
			Bootstrap.Log($"  {tipo,-16} {num3 - num2 + 1}x{num5 - num4 + 1,-8} {text,-13} " + $"x {num2}..{num3}, y {num4}..{num5}");
			Bootstrap.Log("      casillas: " + text2);
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
			return;
		}
		Collider[] componentsInChildren = val.GetComponentsInChildren<Collider>(true);
		Collider[] array3 = componentsInChildren.Where((Collider c) => !c.isTrigger).ToArray();
		Collider[] array4 = ((array3.Length != 0) ? array3 : componentsInChildren);
		if (array4.Length == 0)
		{
			Bootstrap.Log($"  {tipo,-16}  sin colisionadores: no se puede medir");
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
			return;
		}
		Bounds bounds = array4[0].bounds;
		Collider[] array5 = array4;
		foreach (Collider val3 in array5)
		{
			bounds.Encapsulate(val3.bounds);
		}
		int num6 = Mathf.Max(1, Mathf.RoundToInt(bounds.size.x));
		int num7 = Mathf.Max(1, Mathf.RoundToInt(bounds.size.z));
		Bootstrap.Log(string.Format("  {0,-16} {1}x{2,-8} {3,-13} ", tipo, num6, num7, "collider") + $"{bounds.size.x:0.00}x{bounds.size.z:0.00}  " + $"({array3.Length} sólido(s), {componentsInChildren.Length - array3.Length} disparador(es))");
		UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
	}

	public static void VigilarHeroe()
	{
		if (!SingletonBehaviour<UIGame>.IsInitialized)
		{
			return;
		}
		int num = -1;
		try
		{
			UIHeroStatusDialog heroMenu = SingletonBehaviour<UIGame>.Instance.HeroMenu;
			num = (((UnityEngine.Object)(object)heroMenu != (UnityEngine.Object)null) ? heroMenu.SelectedIndex : (-1));
		}
		catch
		{
			return;
		}
		if (num != _heroeAhora)
		{
			if (num < 0 && _heroeAhora >= 0)
			{
				_heroeAntes = _heroeAhora;
				_heroeSalioEn = Time.unscaledTime;
			}
			_heroeAhora = num;
		}
	}

	private static Collider Clonar(Collider original, GameObject destino)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		BoxCollider val = (BoxCollider)(object)((original is BoxCollider) ? original : null);
		if (val == null)
		{
			SphereCollider val2 = (SphereCollider)(object)((original is SphereCollider) ? original : null);
			if (val2 == null)
			{
				CapsuleCollider val3 = (CapsuleCollider)(object)((original is CapsuleCollider) ? original : null);
				if (val3 == null)
				{
					MeshCollider val4 = (MeshCollider)(object)((original is MeshCollider) ? original : null);
					if (val4 != null)
					{
						MeshCollider val5 = destino.AddComponent<MeshCollider>();
						val5.sharedMesh = val4.sharedMesh;
						val5.convex = val4.convex;
						return (Collider)(object)val5;
					}
					Bootstrap.Log("collider de tipo " + ((object)original).GetType().Name + ": no sé copiarlo");
					return null;
				}
				CapsuleCollider val6 = destino.AddComponent<CapsuleCollider>();
				val6.center = val3.center;
				val6.radius = val3.radius;
				val6.height = val3.height;
				val6.direction = val3.direction;
				return (Collider)(object)val6;
			}
			SphereCollider val7 = destino.AddComponent<SphereCollider>();
			val7.center = val2.center;
			val7.radius = val2.radius;
			return (Collider)(object)val7;
		}
		BoxCollider val8 = destino.AddComponent<BoxCollider>();
		val8.center = val.center;
		val8.size = val.size;
		return (Collider)(object)val8;
	}

	private static void Bloquear(GameVisibility vis, bool tapa)
	{
		try
		{
			if (vis?.BlockingPositions == null || vis.BlockingPositions.Length == 0)
			{
				return;
			}
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			if (!((UnityEngine.Object)(object)instance == (UnityEngine.Object)null))
			{
				if (tapa)
				{
					instance.AddDynamicBlockingPositions(vis.BlockingPositions);
				}
				else
				{
					instance.RemoveDynamicBlockingPositions(vis.BlockingPositions);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("bloqueos del objeto: " + ex.Message);
		}
	}

	private static void Enseñar(EnMesa p, bool visible, bool animar = true)
	{
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)p?.Vista == (UnityEngine.Object)null)
		{
			return;
		}
		p.VistaVisible = visible; // v0.1.14C.055: registro del último estado de visibilidad para «Atrás».
		try
		{
			if ((UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null)
			{
				p.Suyo.Flags = (InteractFlags)((visible && !p.Usado) ? 1 : 0);
			}
			if ((UnityEngine.Object)(object)p.Toque != (UnityEngine.Object)null)
			{
				p.Toque.enabled = visible;
			}
			Transform transform = ((Component)p.Vista).transform;
			bool flag = true;
			try
			{
				flag = !p.Vista.IsTweening;
			}
			catch
			{
			}
			if ((!visible && ((Component)p.Vista).gameObject.activeSelf) & flag)
			{
				p.Reposo = transform.position.y;
			}
			else if (visible && p.Reposo.HasValue && !((Component)p.Vista).gameObject.activeSelf)
			{
				Vector3 position = transform.position;
				position.y = p.Reposo.Value;
				transform.position = position;
			}
			p.Vista.SetVisibility(visible, animar);
			Bloquear(p.Vista, visible);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("enseñando el objeto: " + ex.Message);
		}
	}

	private static bool RejillaLista()
	{
		try
		{
			return SingletonBehaviour<GameSceneController>.IsInitialized && SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Count > 0;
		}
		catch
		{
			return false;
		}
	}

	public static void Usar(EnMesa p)
	{
		Usar(p, null);
	}

	public static void Usar(EnMesa p, SerializedPlayer heroe)
	{
		if (p == null || p.Usado)
		{
			return;
		}
		if (p.Oficial && (UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null)
		{
			try
			{
				if (heroe != null && SingletonBehaviour<UIGame>.IsInitialized)
				{
					SingletonBehaviour<UIGame>.Instance.HeroMenu.SelectedIndex = heroe.Index;
				}
				if (!p.Suyo.Click())
				{
					Bootstrap.Log("«" + p.Etiqueta + "» no admitió el uso ahora mismo");
				}
				return;
			}
			catch (Exception ex)
			{
				Bootstrap.Log("usando «" + p.Etiqueta + "»: " + ex.Message);
				return;
			}
		}
		string tipo = p.Datos?.Tipo ?? "";
		// v0.1.14C.057 (tareas #1/#2/#6): «Atrás» también en el cuadro del USO de pieza. Mapas como undo-test.dmap
		// disparan revelaciones/apariciones directamente desde los triggers «interacted»/«doorOpened» sin acción
		// «showMessage»: hasta ahora su único cuadro se cerraba como «Continuar» al pulsar «back» (Conversacion
		// [035]) y no había manera de devolver la partida. Se captura el estado narrativo ANTES de tocar nada,
		// queda viva la acción registrada ([055], podada en el diario por [056]) y «Atrás» la deshace entera; si
		// no hubiera acción viva, restauración clásica [051]. Las piezas sin trigger no pierden nada.
		bool conTrigger = p.Trigger != null || Guion.TieneTriggerParaEvento(p.Indice, tipo); // v0.1.14C.059: las puertas del mapa sin `Trigger` directo también disparan «interacted»/«doorOpened»; ahora su uso abre acción y «Atrás» la deshace (undo-test.dmap).
		Guion.EstadoGuion captura = Guion.CapturarEstado(); // v0.1.14C.057: mismo patrón que el host showMessage ([051] Fase 6).
		Action deshacerUso = () => // v0.1.14C.057: «Atrás» completo del uso con trigger (mismo patrón que AccionesMapa L602-606).
		{
			if (!Guion.DeshacerAccionActual())
			{
				Guion.RestaurarEstado(captura); // «back» clásico si no había acción viva que deshacer.
			}
			Bootstrap.Log("[057] «Atrás» sobre el uso de «" + p.Etiqueta + "» (objeto #" + p.Indice + ")");
		};
		if (p.Bloqueada && EsPuerta(tipo))
		{
			bool flag = !string.IsNullOrWhiteSpace(p.Datos?.TextoCerrada);
			Bootstrap.Log($"«{p.Etiqueta}» está cerrada con llave (objeto #{p.Indice}): " + (flag ? "su texto de cerrada" : "el aviso genérico"));
			Apuntar(heroe, p);
			Mirar(p);
			if (conTrigger)
			{
				// v0.1.14C.057: aunque la puerta esté cerrada, «interactuado» dispara sus triggers («abierto: false») y pueden
				// revelar/aparecer cosas; el registro se toma AQUÍ para que «Atrás» también deshaga eso (#2).
			Guion.RegistrarAccion();
			Guion.RegistrarFichaUsada(p.Indice, p.Veces, p.Logrado);
			Guion.RegistrarOrigenAccion(p); // v0.1.14C.081 (#1): esta pieza es el ORIGEN de la acción viva — su plegado la devolverá a usarse
			Narrar(p.Etiqueta, flag ? Guion.ConContadores(p.Datos.TextoCerrada) : Textos.T("puerta_cerrada"), () =>
				{
					Guion.AccionAvanzada(); // v0.1.14C.057: «Continuar» cierra la ventana; lo hecho ya se jugó hacia adelante.
					Soltar(p);
				}, deshacerUso);
			}
			else
			{
				Narrar(p.Etiqueta, flag ? Guion.ConContadores(p.Datos.TextoCerrada) : Textos.T("puerta_cerrada"), () =>
					{
						Soltar(p);
					});
			}
			Guion.Interactuado(p.Indice, tipo, abierto: false);
			return;
		}
		// v0.1.14C.055: último instante en que todo está intacto — antes de tocar `Veces`/`Logrado`, capturo
		// la acción viva (para salas/enemigos) y el estado propio de esta ficha, de modo que «Atrás» pueda
		// devolver la partida exactamente a este punto mientras el mensaje sigue abierto. Solo con trigger:
		// un uso sin evento es narrativa simple y no entra en el registro.
		if (conTrigger) // v0.1.14C.059: `conTrigger` ya incluye los triggers guionizados por evento («interacted»/«doorOpened»): antes solo con `p.Trigger != null` se registraba una mitad de las puertas del mapa y «Atrás» no podía deshacerlas.
		{
			Guion.RegistrarAccion();
			Guion.RegistrarFichaUsada(p.Indice, p.Veces, p.Logrado);
			Guion.RegistrarOrigenAccion(p); // v0.1.14C.081 (#1): esta pieza es el ORIGEN de la acción viva — su plegado la devolverá a usarse
		}
		p.Veces++;
		p.Logrado = true;
		Bootstrap.Log($"el jugador usa «{p.Etiqueta}» (objeto #{p.Indice})");
		Apuntar(heroe, p);
		if (EsPuerta(tipo))
		{
			Mirar(p);
			if (conTrigger)
			{
				int gen = ++p.GenUso; // v0.1.14C.072: token de ESTA interacción — si «Atrás» pasa antes, el ocultamiento diferido de abajo se descarta.
				Narrar(p.Etiqueta, TextoDeAbrir(p), () =>
					{
						Guion.AccionAvanzada(); // v0.1.14C.057: «Continuar» cierra la ventana; lo hecho ya se jugó hacia adelante.
						if (p.GenUso == gen) { Enseñar(p, visible: false); } // v0.1.14C.072: nunca ocultar la puerta tras un «Atrás» de esta misma interacción (carrera del alCerrar).
						Soltar(p);
					}, deshacerUso); // v0.1.14C.057 (#2): «Atrás» devuelve la puerta y deshace su trigger entero.
			}
			else
			{
				Narrar(p.Etiqueta, TextoDeAbrir(p), () =>
					{
						Enseñar(p, visible: false);
						Soltar(p);
					});
			}
		}
		else if (!string.IsNullOrEmpty(p.Datos?.Texto))
		{
			if (conTrigger)
			{
				Narrar(p.Etiqueta, p.Datos.Texto, () => Guion.AccionAvanzada(), deshacerUso); // v0.1.14C.057 (#1): p.ej. «SightToken» con texto.
			}
			else
			{
				Narrar(p.Etiqueta, p.Datos.Texto);
			}
		}
		else if (conTrigger)
		{
			// v0.1.14C.057 (#6): las piezas disparadas SIN texto y que no son puertas (p.ej. «InteractToken») no
			// tenian cuadro alguno — sin flecha sobre la que pulsar «Atras». Ahora se presenta un cuadro minimo
			// (titulo + nombre del tipo) cuyo «Atras» deshace el uso entero como los demas.
			Narrar(p.Etiqueta, Nombre(tipo), () => Guion.AccionAvanzada(), deshacerUso);
		}
		if (Gastado(p))
		{
			Cerrar(p);
			if (EsFicha(tipo) && !EsPuerta(tipo))
			{
				Enseñar(p, visible: false);
			}
		}
		if (p.Trigger != null)
		{
			Guion.Disparar(p.Trigger);
			return;
		}
		Entregar(p.Datos?.Botin);
		Guion.Interactuado(p.Indice, p.Datos?.Tipo);
	}

	// v0.1.14C.057: «Atrás» deshace un uso de pieza: devuelve el contador al valor capturado, reabre el
	// objeto si ese uso lo consumió y lo hace reaparecer si ese uso lo ocultó (puerta abierta o ficha acabada).
	// Nota honesta: los efectos del trigger en sí NO se deshacen aquí — van por `Guion.DeshacerAccionActual`,
	// que restaura el estado narrativo, las salas y los enemigos antes de llamar a este método. v0.1.14C.072: la
	// carrera entre «Atrás» y un cierre diferido de la narración YA NO es límite conocido — `GenUso` invalida el
	// ocultamiento pendiente (el alCerrar de la puerta lo comprueba) y la reaparición se decide con la visibilidad
	// REAL del objeto, no solo con la bandera `VistaVisible`.
	public static void DesandarUso(int indice, int vecesAnterior, bool logradoAnterior)
	{
		try
		{
			foreach (EnMesa p in Puestos)
			{
				if (p != null && p.Indice == indice)
				{
					DesandarUnUso(p, vecesAnterior, logradoAnterior);
					return;
				}
			}
			Bootstrap.Log("[055] aviso: no encontré la pieza #" + indice + " en la mesa para deshacer su uso");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[055] no pude deshacer el uso de la pieza #" + indice + ": " + ex.Message);
		}
	}

	// v0.1.14C.081: envoltorio público del deshacer privado por ÍNDICE (el mismo que usa `[055]`, con la visibilidad
	// REAL de `.072`): `ReabrirUsoDeFicha` lo llama al plegar el lote originado por la pieza, para que la puerta
	// vuelva a poder INTERACTUARSE con su recuento capturado — no solo a re-mostrarse como hacía el camino viejo.
	public static void ReabrirUnUso(int indice)
	{
		DesandarUso(indice, -1, false); // valores neutros: `DesandarRevelacion` NO conserva los usos de la pieza; lo
		                                // importante aquí es Abrir/Enseñar/GenUso (re-interacción disponible ya).
	}

	private static void DesandarUnUso(EnMesa p, int vecesAnterior, bool logradoAnterior)
	{
		if (p.Usado)
		{
			Abrir(p); // reactiva collider e interacción; deja `Veces` a 0, por eso se restauran justo debajo.
		}
		p.Veces = vecesAnterior;
		p.Logrado = logradoAnterior;
		p.GenUso++; // v0.1.14C.072: invalida cualquier ocultamiento diferido pendiente de este uso (el alCerrar de la puerta lo comprobará).
		bool visibleAhora = p.VistaVisible;
		if ((UnityEngine.Object)(object)p.Vista != (UnityEngine.Object)null)
		{
			try { visibleAhora = visibleAhora && ((Component)p.Vista).gameObject.activeInHierarchy; } // v0.1.14C.072: la bandera sola puede quedar rancia (ocultamiento encolado o tween a medias); manda el estado real.
			catch
			{
			}
		}
		if (!visibleAhora || EsPuerta(p.Datos?.Tipo))
		{
			Enseñar(p, visible: true); // si ese uso la ocultó (puerta abierta o pieza acabada), reaparece. Las puertas se re-muestran SIEMPRE: su ocultamiento vive en el alCerrar y `Reocultar` las excluye del plegado de sala — esta es su única vía de regreso tras «Atrás».
		}
		Bootstrap.Log("[055] «Atrás» deshizo el uso de " + p.Etiqueta + " (#" + p.Indice + "): recuento devuelto a " + vecesAnterior);
	}
	// v0.1.14C.081 (#1): la ACCIÓN de interactuar queda CONSUMIDA al confirmar («Continuar» → `AccionAvanzada`), así
	// que el «deshacer» clásico `[055]` se negaba después — plegar la sala no traía de vuelta la puerta: quedaba
	// abierta para siempre. Este gancho permite a `Tablero.DeshacerRevelacion` (fold del lote originado por una
	// puerta) REVIVIR el uso de su ficha origen con los valores capturados entonces (`_accionActual.FichasUsadas`),
	// reaplicando la misma lógica que usa `[055]` (Abrir/Enseñar + GenUso).
	public static void ReabrirUsoDeFicha(int indice)
	{
		try
		{
			ReabrirUnUso(indice);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[081] no pude reabrir el uso de la ficha #" + indice + ": " + ex.Message);
		}
	}


	private static bool EsPuerta(string tipo)
	{
		if (!string.Equals(tipo, "Door", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(tipo, "Gate", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static void Mirar(EnMesa p)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = (((UnityEngine.Object)(object)p?.Vista != (UnityEngine.Object)null) ? ((Component)p.Vista).gameObject : null);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			if (!((UnityEngine.Object)(object)instance == (UnityEngine.Object)null))
			{
				GameCamera cameraEncounter = instance.CameraEncounter;
				if (cameraEncounter != null)
				{
					cameraEncounter.FocusOn(val.transform.position);
				}
				instance.AddOutline(val);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("enfocando el objeto: " + ex.Message);
		}
	}

	private static void Soltar(EnMesa p)
	{
		GameObject val = (((UnityEngine.Object)(object)p?.Vista != (UnityEngine.Object)null) ? ((Component)p.Vista).gameObject : null);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			if (instance != null)
			{
				instance.RemoveOutline(val);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("soltando el objeto: " + ex.Message);
		}
	}

	private static string TextoDeAbrir(EnMesa p)
	{
		if (!string.IsNullOrWhiteSpace(p?.Datos?.Texto))
		{
			return p.Datos.Texto;
		}
		try
		{
			string text = FFGLocalization.Get("REMOVE_DOOR", false);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("leyendo REMOVE_DOOR: " + ex.Message);
		}
		return Textos.T("puerta_abierta");
	}

	private static void Ojear(EnMesa p)
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			string text = p.Datos?.Previa;
			if (!string.IsNullOrWhiteSpace(text))
			{
				string text2 = Terminos.Clave("PREVIA_" + p.Indice + "_" + Math.Abs(text.GetHashCode()), Guion.ConContadores(text));
				Terminos.Confirmar();
				if (instance != null)
				{
					MessageController messages = instance.Messages;
					if (messages != null)
					{
						messages.DisplayQuickMessage(text2, true);
					}
				}
				return;
			}
			string[] array = ((!p.Oficial) ? new string[0] : new string[2]
			{
				((UnityEngine.Object)(object)p.Suyo != (UnityEngine.Object)null) ? p.Suyo.PreviewKey : null,
				"DEFAULT_EXPLORE_PREVIEW"
			});
			foreach (string text3 in array)
			{
				if (string.IsNullOrEmpty(text3) || string.IsNullOrEmpty(FFGLocalization.Get(text3, false)))
				{
					continue;
				}
				if (instance != null)
				{
					MessageController messages2 = instance.Messages;
					if (messages2 != null)
					{
						messages2.DisplayQuickMessage(text3, true);
					}
				}
				return;
			}
			string text4 = ((p.Datos?.Tipo == "SightToken") ? Textos.T("ojear_punto", p.Etiqueta) : Textos.T("ojear", p.Etiqueta));
			string text5 = Terminos.Clave("OJEAR_" + Math.Abs(text4.GetHashCode()), text4);
			Terminos.Confirmar();
			if (instance != null)
			{
				MessageController messages3 = instance.Messages;
				if (messages3 != null)
				{
					messages3.DisplayQuickMessage(text5, true);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude enseñar la vista previa: " + ex.Message);
		}
	}

	private static void Apuntar(SerializedPlayer heroe, EnMesa p)
	{
		if ((UnityEngine.Object)(object)((heroe != null) ? heroe.Model : null) == (UnityEngine.Object)null || (p?.Datos != null && p.Datos.AccionGratis))
		{
			return;
		}
		try
		{
			SingletonBehaviour<UIGame>.Instance.HeroMenu.OnMiniViewActionIconChange((ActionIconType)1, heroe.Model);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude marcar el icono de acción: " + ex.Message);
		}
	}

	// v0.1.14C.059: `dispararEventos` evita el doble despacho visto en el modo de prueba: `ModoPrueba.UsarSiguiente`
	// llama a `Objetos.Usar` (que ya dispara «interacted»/«doorOpened» vía `Guion.Interactuado`, L2371) y, como la
	// pieza sigue sin marcarse usada, vuelve a llamar aquí — resultando en dos veces el mismo trigger por una
	// sola interacción (run3-058: «Opens Door 4» dos veces en el mismo segundo). El único llamante actual es
	// `ModoPrueba`; queda por defecto en `true` para cualquier uso futuro.
	internal static void DarPorUsado(EnMesa p, bool dispararEventos = true)
	{
		if (p == null || p.Usado)
		{
			return;
		}
		p.Veces++;
		p.Logrado = true;
		Cerrar(p);
		if (!dispararEventos)
		{
			return;
		}
		try
		{
			Guion.Interactuado(p.Indice, p.Datos?.Tipo ?? "", abierto: true);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("dando por usado: " + ex.Message);
		}
	}

	public static void Usar(int indice)
	{
		Usar(Puestos.FirstOrDefault((EnMesa p) => p.Indice == indice));
	}

	public static void Ocultar(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa != null)
		{
			Cerrar(enMesa);
			Enseñar(enMesa, visible: false);
		}
	}

	public static GameObject Cuerpo3D(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (!((UnityEngine.Object)(object)enMesa?.Vista != (UnityEngine.Object)null))
		{
			return null;
		}
		return ((Component)enMesa.Vista).gameObject;
	}

	public static bool Usado(int indice)
	{
		return Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice)?.UsadoAlgunaVez ?? false;
	}

	public static void Bloquear(int indice, bool conLlave)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa == null)
		{
			Bootstrap.Log($"no hay ningún objeto #{indice} que bloquear");
			return;
		}
		if (!EsPuerta(enMesa.Datos?.Tipo))
		{
			Bootstrap.Log("«" + enMesa.Etiqueta + "» no es una puerta: la llave no le afecta");
			return;
		}
		enMesa.Bloqueada = conLlave;
		Bootstrap.Log("«" + enMesa.Etiqueta + "» " + (conLlave ? "queda cerrada con llave" : "ya no tiene llave"));
	}

	public static bool EstaBloqueada(int indice)
	{
		return Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice)?.Bloqueada ?? false;
	}

	// v0.1.14C.035: objetos revelados por grupo, para que Tablero pueda devolverlos a la caja en un «back»
	private static readonly Dictionary<string, List<EnMesa>> _revelados = new Dictionary<string, List<EnMesa>>();

	public static int Revelar(string grupo)
	{
		if (string.IsNullOrEmpty(grupo))
		{
			return 0;
		}
		int num = 0;
		List<EnMesa> revelados = new List<EnMesa>();
		foreach (EnMesa puesto in Puestos)
		{
			if (puesto != null && !(puesto.Grupo != grupo) && !puesto.Usado)
			{
				puesto.Grupo = null;
				Enseñar(puesto, visible: true);
				revelados.Add(puesto);
				num++;
			}
		}
		if (num > 0)
		{
			_revelados[grupo] = revelados;
			Bootstrap.Log($"  salen también {num} objeto(s) de «{grupo}»");
		}
		return num;
	}

	// v0.1.14C.040: la revelación de una sala presenta sus objetos UNO A UNO con el mismo realce que la colocación
	// inicial (`Presentar`): contorno persistente + cuadro «poned el/los objeto(s) aquí» («y también» desde el
	// segundo), con el contorno borrado al confirmar. El «back» deshace solo el último objeto presentado; en el
	// primero reabre su propio cuadro (misma semántica que `.021` para losetas). Cada objeto confirmado queda
	// registrado igual que en `Revelar` (Grupo = null + `_revelados`) para que el «back» de sala del `.035`
	// (`Tablero.DeshacerRevelacion` → `Reocultar`) siga funcionando sobre lo ya presentado. Los objetos que no
	// se confirmaron conservan su Grupo y volverán a presentarse en la próxima revelación de la sala.
	public static IEnumerator RevelarPresentando(string grupo, int epoca)
	{
		if (string.IsNullOrEmpty(grupo))
		{
			yield break;
		}
		List<EnMesa> cola = new List<EnMesa>();
		foreach (EnMesa puesto in Puestos)
		{
			if (puesto != null && !(puesto.Grupo != grupo) && !puesto.Usado)
			{
				cola.Add(puesto);
			}
		}
		if (cola.Count == 0)
		{
			yield break;
		}
		salioPorDeshacer = false;
		hayDeshacerObjetos = false;
		Bootstrap.Log("[040] sala «" + grupo + "»: presentando " + cola.Count + " objeto(s) uno a uno");
		List<EnMesa> revelados = new List<EnMesa>();
		int pendiente = 0;
		while (pendiente < cola.Count)
		{
			if (Partida.Epoca != epoca)
			{
				break;
			}
			_tandaActual = cola; // para `Presentar`: cabecera «pon_objeto(s)»/«y también» y «back» cableado (.028)
			_indiceEnTanda = pendiente;
			yield return Presentar(cola[pendiente], pendiente);
			_tandaActual = null;
			_indiceEnTanda = -1;
			if (Partida.Epoca != epoca)
			{
				break; // época nueva en medio del cuadro: aquí no se confirma nada
			}
			if (hayDeshacerObjetos || salioPorDeshacer)
			{
				hayDeshacerObjetos = false;
				salioPorDeshacer = false;
				if (pendiente > 0)
				{
					pendiente--; // «back»: rehaz el cuadro del objeto anterior (los confirmados se conservan, .028)
				}
				else
				{
					Bootstrap.Log("[040] «back» en el primer objeto de la revelación: se reabre su cuadro");
				}
				continue; // re-presenta sin avanzar ni registrar
			}
			salioPorDeshacer = false;
			EnMesa confirmado = cola[pendiente];
			if (confirmado != null && confirmado.Grupo == grupo)
			{
				confirmado.Grupo = null; // mismo registro que hace `Revelar` al enseñarlo
				revelados.Add(confirmado);
				Bootstrap.Log("[040] sala «" + grupo + "»: objeto «" + confirmado.Etiqueta + "» presentado y confirmado");
			}
			pendiente++;
		}
		_tandaActual = null;
		_indiceEnTanda = -1;
		if (Partida.Epoca != epoca || revelados.Count == 0)
		{
			yield break; // interrumpido: los pendientes conservan su Grupo y saldrán la próxima vez
		}
		if (_revelados.TryGetValue(grupo, out List<EnMesa> previos))
		{
			foreach (EnMesa revelado in revelados)
			{
				if (!previos.Contains(revelado))
				{
					previos.Add(revelado);
				}
			}
		}
		else
		{
			_revelados[grupo] = revelados;
		}
	}

	public static int Reocultar(string grupo)
	{
		if (string.IsNullOrEmpty(grupo) || !_revelados.TryGetValue(grupo, out List<EnMesa> revelados))
		{
			return 0;
		}
		int num = 0;
		foreach (EnMesa puesto in revelados)
		{
			if (puesto != null && !puesto.Usado)
			{
				puesto.Grupo = grupo;
				Enseñar(puesto, visible: false);
				num++;
			}
		}
		_revelados.Remove(grupo);
		return num;
	}

	public static void Reponer(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa != null)
		{
			bool flag = false;
			try
			{
				flag = (UnityEngine.Object)(object)enMesa.Vista != (UnityEngine.Object)null && enMesa.Vista.IsTweening;
			}
			catch
			{
			}
			DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
			if (!flag || (UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null)
			{
				ReponerYa(enMesa);
				return;
			}
			Bootstrap.Log("«" + enMesa.Etiqueta + "» se está ocultando; se repone al terminar");
			((MonoBehaviour)anfitrion).StartCoroutine(ReponerCuandoPare(enMesa));
		}
	}

	private static IEnumerator ReponerCuandoPare(EnMesa p)
	{
		float hasta = Time.realtimeSinceStartup + 2f;
		while (Time.realtimeSinceStartup < hasta)
		{
			bool flag;
			try
			{
				flag = (UnityEngine.Object)(object)p.Vista != (UnityEngine.Object)null && p.Vista.IsTweening;
			}
			catch
			{
				break;
			}
			if (!flag)
			{
				break;
			}
			yield return null;
		}
		ReponerYa(p);
	}

	private static void ReponerYa(EnMesa p)
	{
		Abrir(p);
		Enseñar(p, visible: true);
	}

	// v0.1.14C.057: «deshacer» se reenvia a Conversacion.Mostrar para que la flecha («Atras») pueda
	// revertir lo hecho por el callback alCerrar — p.ej. el USO de una pieza con trigger.

	private static void Narrar(string titulo, string texto, Action alCerrar = null, Action deshacer = null)
	{
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "obj_" + Math.Abs((titulo + texto).GetHashCode()),
			Tipo = "normal",
			Titulo = titulo,
			Texto = texto
		};
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", texto);
		Terminos.Clave("DLG_" + dialogo.Id + "_TITLE", titulo ?? "");
		Terminos.Confirmar();
		if (!Conversacion.Mostrar(null, dialogo, alCerrar, deshacer))
		{
			alCerrar?.Invoke();
		}
	}

	public static void Entregar(Dmap.Botin b)
	{
		string text = Botin.Repartir(b);
		if (!string.IsNullOrEmpty(text))
		{
			Botin.Contar(Textos.T("botin_titulo"), text, (string titulo, string texto, Action cerrar) =>
			{
				Narrar(titulo, texto, cerrar);
			});
		}
	}

	public static string Nombre(string tipo)
	{
		if (string.IsNullOrEmpty(tipo))
		{
			return "?";
		}
		string text = Textos.T("obj_" + tipo.ToLowerInvariant());
		if (!(text == "obj_" + tipo.ToLowerInvariant()))
		{
			return text;
		}
		return tipo;
	}

	public static bool Visible(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa == null || !string.IsNullOrEmpty(enMesa.Grupo))
		{
			return false;
		}
		try
		{
			return (UnityEngine.Object)(object)enMesa.Vista == (UnityEngine.Object)null || ((Component)enMesa.Vista).gameObject.activeSelf;
		}
		catch
		{
			return false;
		}
	}

	public static void Reabrir(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa == null)
		{
			Bootstrap.Log($"  reopenObject: no hay ningún objeto #{indice}");
		}
		else if (!string.IsNullOrEmpty(enMesa.Grupo))
		{
			enMesa.Usado = false;
			enMesa.Veces = 0;
		}
		else
		{
			Reponer(indice);
			Bootstrap.Log("  «" + enMesa.Etiqueta + "» vuelve a poder usarse");
		}
	}

	public static void Gastar(int indice)
	{
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa x) => x.Indice == indice);
		if (enMesa == null)
		{
			Bootstrap.Log($"  spendObject: no hay ningún objeto #{indice}");
			return;
		}
		Cerrar(enMesa);
		Bootstrap.Log("  «" + enMesa.Etiqueta + "» queda gastado");
	}

	public static void Mover(int indice, int x, int y, int nivel)
	{
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		EnMesa enMesa = Puestos.FirstOrDefault((EnMesa q) => q.Indice == indice);
		if (enMesa?.Datos == null)
		{
			Bootstrap.Log($"  moveObject: no hay ningún objeto #{indice}");
			return;
		}
		Dmap.Interactable datos = enMesa.Datos;
		int altura = datos.Altura;
		datos.Pos = new int[2] { x, y };
		datos.Altura = nivel;
		enMesa.Casilla = $"{x}, {y}";
		Bootstrap.Log($"  «{enMesa.Etiqueta}» va a {x}, {y}");
		if (!((UnityEngine.Object)(object)enMesa.Vista == (UnityEngine.Object)null))
		{
			Transform transform = ((Component)enMesa.Vista).transform;
			Vector2 val = ObjetosTam.Centro(datos.Tipo, datos.Pos, datos.Rot);
			bool activeSelf = ((Component)enMesa.Vista).gameObject.activeSelf;
			float num = ((!activeSelf && enMesa.Reposo.HasValue) ? enMesa.Reposo.Value : transform.position.y);
			Vector3 val2 = new Vector3(val.x, num + (float)(nivel - altura) * 1f, 0f - val.y);
			if (!activeSelf)
			{
				enMesa.Reposo = val2.y;
			}
			DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
			if (!activeSelf || (UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null)
			{
				transform.position = (Vector3)(activeSelf ? val2 : new Vector3(val2.x, transform.position.y, val2.z));
			}
			else
			{
				((MonoBehaviour)anfitrion).StartCoroutine(Deslizar(transform, val2, Partida.Epoca));
			}
		}
	}

	private static IEnumerator Deslizar(Transform cuerpo, Vector3 destino, int epoca)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		if ((UnityEngine.Object)(object)cuerpo == (UnityEngine.Object)null)
		{
			yield break;
		}
		Vector3 desde = cuerpo.position;
		for (float k = 0f; k < 0.6f; k += Time.deltaTime)
		{
			if ((UnityEngine.Object)(object)cuerpo == (UnityEngine.Object)null || epoca != Partida.Epoca)
			{
				yield break;
			}
			cuerpo.position = Vector3.Lerp(desde, destino, Mathf.SmoothStep(0f, 1f, k / 0.6f));
			yield return null;
		}
		if ((UnityEngine.Object)(object)cuerpo != (UnityEngine.Object)null && epoca == Partida.Epoca)
		{
			cuerpo.position = destino;
		}
	}

	internal static List<string> RetirarEn(HashSet<(int, int)> casillas, string grupo)
	{
		List<string> list = new List<string>();
		foreach (EnMesa puesto in Puestos)
		{
			if (puesto?.Datos?.Pos != null && puesto.Datos.Pos.Length >= 2 && (casillas.Contains((puesto.Datos.Pos[0], puesto.Datos.Pos[1])) || (!string.IsNullOrEmpty(grupo) && puesto.Grupo == grupo)))
			{
				bool flag = string.IsNullOrEmpty(puesto.Grupo);
				puesto.Grupo = null;
				puesto.Retirado = true;
				Cerrar(puesto);
				if (flag)
				{
					Enseñar(puesto, visible: false);
					list.Add(puesto.Etiqueta);
				}
			}
		}
		return list;
	}
}
