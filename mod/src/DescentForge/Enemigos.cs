using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.D3;
using I2.Loc;
using UnityEngine;

namespace DescentForge;

public static class Enemigos
{
	private const float SENAL = 2.5f;

	public static readonly List<string> Colocados = new List<string>();

	private static readonly Dictionary<string, List<Dmap.EnemySpawn>> _esperanSala = new Dictionary<string, List<Dmap.EnemySpawn>>();

	private static readonly Dictionary<object, List<string>> _retenidos = new Dictionary<object, List<string>>();

	private static readonly Dictionary<object, int> _retenidosCuantos = new Dictionary<object, int>();

	private static Dmap _mapaEnMontaje;

	public static bool HayEsperando
	{
		get
		{
			if (_esperanSala.Count <= 0)
			{
				return _retenidos.Count > 0;
			}
			return true;
		}
	}

	public static int Generando { get; private set; }

	// v0.1.14C.049: una emboscada a la vez. Un grupo nuevo espera a que termine el diario del anterior.
	private static bool _emboscadaEnCurso = false;

	// v0.1.14C.065 (defecto B reproducido sobre .064): cuando «Atrás» pliega una sala YA revelada, la emboscada
	// puede estar aun «en vuelo» — pop hecho en `SalaAbierta` pero spawns aún sin salir (ventanas de espera de
	// `PoblarAhoraRutina`: turno `_emboscadaEnCurso`, pantalla abierta :499, guardando :504). Ese defecto dejaba
	// entrar a los bandidos DESPUÉS del «Atrás», sin registro y supervivientes a todo lo posterior. Estos dos
	// estados lo cierran: `_reaparcables` guarda el clon de lo que se popped (para reaparcar al plegar) y
	// `_anulados` marca los grupos cuyo despliegue en vuelo debe abortarse (se limpia con un pop nuevo legítimo).
	private static readonly Dictionary<string, List<Dmap.EnemySpawn>> _reaparcables = new Dictionary<string, List<Dmap.EnemySpawn>>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _anulados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	// v0.1.14C.067: nombres de trigger cuyo disparo fue ANULADO por un «Atrás» (los marca `AnularDisparo` al
	// rearmar, y `Ejecutar` los borra en cada disparo legítimo nuevo). `AccionesMapa.Avanzar` comprueba esto antes
	// de ejecutar CADA paso pendiente de la Corrida: si el trigger dueño fue deshecho, sus pasos restantes —
	// incluido un futuro `spawnGroup`— no se ejecutan ni llegan a `PoblarAhora`.
	private static readonly HashSet<string> _disparosAnulados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static List<Dmap.EnemySpawn> SoloLosDelPrincipio(Dmap m)
	{
		OlvidarPendientes();
		List<Dmap.EnemySpawn> list = m.Contenido?.Enemigos;
		if (list == null || list.Count == 0)
		{
			return list;
		}
		HashSet<string> luego = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> enCasilla = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (Dmap.Trigger item in m.Triggers ?? new List<Dmap.Trigger>())
		{
			foreach (Dmap.Accion item2 in AccionesMapa.TodasLasAcciones(item))
			{
				if (item2 == null)
				{
					continue;
				}
				if (item2.Id == "spawnGroup")
				{
					string text = Guion.Texto(item2.Params, "group");
					if (!string.IsNullOrEmpty(text))
					{
						luego.Add(text);
					}
				}
				else if (item2.Id == "spawnEnemyAt")
				{
					List<int> list2 = Guion.Lista(item2.Params, "cell");
					string text2 = Guion.Texto(item2.Params, "enemy");
					if (list2 != null && list2.Count >= 2 && !string.IsNullOrEmpty(text2))
					{
						enCasilla.Add($"{text2}@{list2[0]},{list2[1]}");
					}
				}
			}
		}
		List<Dmap.EnemySpawn> list3 = list.Where((Dmap.EnemySpawn e) => e != null && !Despues(e)).ToList();
		_esperanSala.Clear();
		_retenidos.Clear();
		_reaparcables.Clear(); // v0.1.14C.065: montaje nuevo de mapa = estado de plegado anterior, olvidado.
		_anulados.Clear();
		foreach (Dmap.EnemySpawn item3 in list3.ToList())
		{
			if (item3.Pos == null || item3.Pos.Length < 2)
			{
				continue;
			}
			if (!Tablero.SalaEnPiso(item3.Pos[0], item3.Pos[1], item3.Altura, out var sala))
			{
				Tablero.GrupoDeCasilla.TryGetValue((item3.Pos[0], item3.Pos[1]), out sala);
			}
			if (!string.IsNullOrEmpty(sala) && Tablero.GruposOcultos.Contains(sala))
			{
				if (!_esperanSala.TryGetValue(sala, out var value))
				{
					value = (_esperanSala[sala] = new List<Dmap.EnemySpawn>());
				}
				value.Add(item3);
				list3.Remove(item3);
			}
		}
		if (_esperanSala.Count > 0)
		{
			Bootstrap.Log("enemigos que esperan a que salga su sala: " + string.Join(", ", _esperanSala.Select((KeyValuePair<string, List<Dmap.EnemySpawn>> kv) => $"{kv.Key} ({kv.Value.Count})").ToArray()));
		}
		if (list3.Count != list.Count && (luego.Count > 0 || enCasilla.Count > 0))
		{
			Bootstrap.Log("llegan con un disparador y no al empezar: " + string.Join(", ", luego.Concat(enCasilla).ToArray()) + $" ({list.Count - list3.Count} enemigo(s) se quedan fuera del montaje)");
		}
		return list3;
		bool Despues(Dmap.EnemySpawn e)
		{
			if (string.IsNullOrEmpty(e.Grupo) || !luego.Contains(e.Grupo))
			{
				if (e.Pos != null && e.Pos.Length >= 2)
				{
					return enCasilla.Contains($"{e.Enemigo}@{e.Pos[0]},{e.Pos[1]}");
				}
				return false;
			}
			return true;
		}
	}

	internal static void Retener(object pausa, List<string> grupos, int cuantos)
	{
		if (pausa != null && grupos != null && grupos.Count != 0)
		{
			_retenidos[pausa] = grupos;
			_retenidosCuantos[pausa] = Math.Max(0, cuantos);
		}
	}

	internal static void Soltar(object pausa)
	{
		if (pausa != null)
		{
			_retenidos.Remove(pausa);
			_retenidosCuantos.Remove(pausa);
		}
	}

	public static void OlvidarPendientes()
	{
		_esperanSala.Clear();
		_retenidos.Clear();
		_retenidosCuantos.Clear();
		_reaparcables.Clear(); // v0.1.14C.065: mismo criterio que `_esperanSala` — pendientes olvidados del todo.
		_anulados.Clear();
	}

	public static int CuantosPorSalir()
	{
		return _esperanSala.Values.Sum((List<Dmap.EnemySpawn> l) => l.Count) + _retenidosCuantos.Values.Sum();
	}

	public static bool EsperanDelGrupo(string grupo)
	{
		if (!string.IsNullOrEmpty(grupo))
		{
			if (!_esperanSala.Values.Any((List<Dmap.EnemySpawn> l) => l.Any((Dmap.EnemySpawn e) => e != null && e.Grupo == grupo)))
			{
				return _retenidos.Values.Any((List<string> l) => l.Contains(grupo));
			}
			return true;
		}
		return false;
	}

	public static void SalaDescartada(string grupo)
	{
		if (!string.IsNullOrEmpty(grupo) && _esperanSala.Remove(grupo))
		{
			Bootstrap.Log("los enemigos de la sala «" + grupo + "» ya no entrarán");
		}
		// v0.1.14C.065: descarte definitivo (retirar sala / `Tablero.Quitar`): nada de reaparcados ni anulaciones colgando.
		if (!string.IsNullOrEmpty(grupo))
		{
			LimpiarAnulacion(grupo, _reaparcables.TryGetValue(grupo, out var stash) ? stash : null); // v0.1.14C.066: clave de sala Y sus claves <Grupo>.
			_reaparcables.Remove(grupo);
			_anulados.Remove(grupo);
		}
	}

	public static List<string> RetirarEn(HashSet<(int, int)> casillas, string grupo)
	{
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		List<string> list = new List<string>();
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<SerializedEnemy> list2 = ((instance == null) ? null : instance.Data?.Enemies);
			if (list2 != null && casillas != null && casillas.Count > 0)
			{
				foreach (SerializedEnemy item in list2.ToList())
				{
					if (item?.SpawnPositions == null)
					{
						continue;
					}
					bool flag = false;
					foreach (Vector3 spawnPosition in item.SpawnPositions)
					{
						if (casillas.Contains((Mathf.RoundToInt(spawnPosition.x), -Mathf.RoundToInt(spawnPosition.z))))
						{
							flag = true;
							break;
						}
					}
					if (flag)
					{
						list.Add(NombreDe(item));
						Guion.Retirado(item.GUID);
						try
						{
							SingletonBehaviour<GameController>.Instance.RemoveEnemy(item);
						}
						catch (Exception ex)
						{
							Bootstrap.Log("  no pude retirar «" + item.ModelId + "»: " + ex.Message);
						}
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("retirando los enemigos de la sala: " + ex2.Message);
		}
		if (list.Count > 0)
		{
			Bootstrap.Log(string.Format("  se van también {0} enemigo(s): {1}", list.Count, string.Join(", ", list)));
		}
		SalaDescartada(grupo);
		return list;
	}

	private static string NombreDe(SerializedEnemy e)
	{
		try
		{
			string text = ((e == null) ? null : e.Model?.KeyNameSingular);
			string text2 = default;
			if (!string.IsNullOrEmpty(text) && LocalizationManager.TryGetTranslation(text, out text2, true, 0, true, false, (GameObject)null, (string)null, true) && !string.IsNullOrEmpty(text2))
			{
				return text2;
			}
		}
		catch
		{
		}
		object obj2;
		if (e == null)
		{
			obj2 = null;
		}
		else
		{
			EnemyModel model = e.Model;
			obj2 = ((model != null) ? ((ModelBase)model).Id : null);
		}
		if (obj2 == null)
		{
			obj2 = e?.ModelId ?? "?";
		}
		return (string)obj2;
	}

	public static void SalaAbierta(string grupo)
	{
		// v0.1.14C.065 (endurecimiento): si la sala sigue entre «salas ocultas» (`Tablero._ocultas`), su revelación
		// no llegó a la mesa (o la plegó un «Atrás»): no se hace pop de `_esperanSala` y los ocupantes quedan aparcados.
		// Sin falsos positivos: los dos llamadores legítimos quitan el grupo de `_ocultas` antes de este punto
		// (`Tablero.Revelar` :1226 y `RevelarParaEsperar` :1258, ambas antes de `LoDeLaSala`/`RevelarUnaAUna`).
		if (!string.IsNullOrEmpty(grupo) && Tablero.GruposOcultos.Contains(grupo))
		{
			Bootstrap.Log($"[065] la sala «{grupo}» sigue oculta: sus emboscadas no entran (quedan aparcadas)");
			return;
		}
		if (!string.IsNullOrEmpty(grupo) && _esperanSala.TryGetValue(grupo, out var value))
		{
			_esperanSala.Remove(grupo);
			LimpiarAnulacion(grupo, _reaparcables.TryGetValue(grupo, out var previos) ? previos : null); // v0.1.14C.066: despliegue nuevo y legítimo — la anulación de un «Atrás» previo queda sin efecto (clave de sala Y claves <Grupo> de los spawns).
			_reaparcables[grupo] = new List<Dmap.EnemySpawn>(value); // clon para reaparcar si un futuro «Atrás» pliega la sala (.065).
			Bootstrap.Log($"entran {value.Count} enemigo(s) de la sala «{grupo}»");
			PoblarAhora(value);
		}
		else if (!string.IsNullOrEmpty(grupo) && _esperanSala.Count > 0 && Bootstrap.ModoDesarrollo)
		{
			// v0.1.14C.066 (paso 3): diagnóstico de emparejamiento — si una revelación pide soltar emboscadas que
			// nunca aparecen, aquí se ve si su clave existe en `_esperanSala` o el mapa aparca bajo otra cadena.
			Bootstrap.Log($"[066] aviso: sin emboscadas aparcadas para «{grupo}» (claves activas: {string.Join(", ", _esperanSala.Keys)})");
		}
	}

	// v0.1.14C.065: lo invoca el plegado por «Atrás» (`Tablero.DeshacerGrupo` y `DeshacerRevelacion`) sobre una sala
	// que ya se había revelado y cuya emboscada pudo haberse popped en su momento pero aún no ha terminado de entrar.
	// Reaparcar devuelve la lista a `_esperanSala` (un despliegue futuro legítimo la volverá a soltar) y marca el grupo
	// como anulado para que el despliegue EN VUELO aborte — es justo la ventana que `.064` no cubría: sus guardas
	// actúan antes del pop, pero este defecto vive DESPUÉS (ventanas de espera de `PoblarAhoraRutina`).
	public static void ReAparcar(string grupo)
	{
		if (string.IsNullOrEmpty(grupo) || !_reaparcables.TryGetValue(grupo, out var origina))
		{
			// v0.1.14C.066 (paso 3): diagnóstico de emparejamiento «Room 3» vs «<g3>» — si el grupo plegado nunca
			// tuvo un pop que reapcar, aquí se ven las claves que sí tienen pop pendiente de reaparcar.
			if (!string.IsNullOrEmpty(grupo) && Bootstrap.ModoDesarrollo)
			{
				Bootstrap.Log($"[066] «{grupo}» sin pop previo que reapcar (claves con pop: {string.Join(", ", _reaparcables.Keys)})");
			}
			return; // sin pop previo: nada que reaparcar.
		}
		if (!_esperanSala.ContainsKey(grupo))
		{
			_esperanSala[grupo] = new List<Dmap.EnemySpawn>(origina);
		}
		MarcarAnulacion(grupo, origina); // v0.1.14C.066: clave de sala Y los <Grupo> propios de sus spawns (el mapa puede usar claves distintas).
		Bootstrap.Log($"[065] sala «{grupo}» plegada tras el «Atrás»: emboscadas reaparcadas y despliegue en vuelo anulado");
	}

	// v0.1.14C.067: anulación por DISPARO — la marca que el «Atrás» deja al rearmar un trigger (ver `DesahacerAccionActual`
	// de Guion). Cubre también el caso en que la sala del despliegue nunca tuvo un pop de puerta (el primer spawn corre
	// por una acción `spawnGroup` y los enemigos ya creados quedan registrados vía .059/.064): lo que resta de pasos
	// pendientes se corta, no solo lo ya spawned.
	public static void AnularDisparo(string disparadora)
	{
		if (!string.IsNullOrEmpty(disparadora))
		{
			_disparosAnulados.Add(disparadora);
			Bootstrap.Log($"[067] el «Atrás» anuló el despliegue del trigger «{disparadora}»: sus pasos pendientes no se harán");
		}
	}

	// Un disparo legítimo nuevo (puerta reabierta, token usado de verdad) borra la anulación anterior: a partir de ahí
	// todo corre con normalidad; si la sala sigue plegada, el pop guardado de .065 es quien decide que no entren.
	public static void LimpiarDisparo(string disparadora)
	{
		if (!string.IsNullOrEmpty(disparadora)) { _disparosAnulados.Remove(disparadora); }
	}

	public static bool EstaCanceladaPor(string disparadora)
	{
		return !string.IsNullOrEmpty(disparadora) && _disparosAnulados.Contains(disparadora);
	}

	private static void MarcarAnulacion(string grupo, List<Dmap.EnemySpawn> spawns)
	{
		if (!string.IsNullOrEmpty(grupo)) { _anulados.Add(grupo); }
		foreach (Dmap.EnemySpawn e in spawns ?? Enumerable.Empty<Dmap.EnemySpawn>())
		{
			if (e != null && !string.IsNullOrEmpty(e.Grupo)) { _anulados.Add(e.Grupo); }
		}
	}

	public static void LimpiarAnulacion(string grupo, List<Dmap.EnemySpawn> spawns)
	{
		if (!string.IsNullOrEmpty(grupo)) { _anulados.Remove(grupo); }
		foreach (Dmap.EnemySpawn e in spawns ?? Enumerable.Empty<Dmap.EnemySpawn>())
		{
			if (e != null && !string.IsNullOrEmpty(e.Grupo)) { _anulados.Remove(e.Grupo); }
		}
	}

	// v0.1.14C.067: lo llama `AccionesMapa.Avanzar` antes de ejecutar CADA paso pendiente de una Corrida. Devuelve
	// true (y limpia la pila + libera la plaza del trigger) si el «Atrás» anuló el disparo dueño de esta Corrida —
	// así un `spawnGroup` en cola nunca llega a `PoblarAhora` después de un deshacer.
	internal static bool CorridaAnulada(AccionesMapa.Corrida c)
	{
		string id = (c != null && c.Contexto != null && c.Contexto.T != null) ? c.Contexto.T.Id : null;
		if (!EstaCanceladaPor(id)) { return false; }
		int restantes = 0;
		foreach (AccionesMapa.Corrida.Marco marco in c.Pila) { restantes += Math.Max(0, marco.Lista.Count - marco.Pos); }
		Bootstrap.Log($"[067] el «Atrás» anuló la Corrida del trigger «{id}»: {restantes} acción(es) restantes no se hacen");
		c.Pila.Clear();
		Guion.Abandonar(c.Contexto);
		return true;
	}

	// v0.1.14C.055: versión del deshacer [047] invocable desde el registro vivo de Guion (cuando «Atrás»
	// revierte una acción en curso). Quita al enemigo colocado por su GUID y su string de registro, sin tocar
	// figura/pool (eso lo gestiona Confirmar/Revertir antes de que esta llamada llegue a él): la pieza física
	// ya toma el control tras Confirmar, así que bastamos con sacarlo de la partida y del guion.
	public static bool QuitarPorGuid(string guid, string registroColocado)
	{
		if (string.IsNullOrEmpty(guid)) { return false; }
		try
		{
			Guion.Retirado(guid);
		}
		catch (Exception exRet)
		{
			Bootstrap.Log("  [055] no pude retirar «" + guid + "» del guion: " + exRet.Message);
		}
		try
		{
			List<SerializedEnemy> lista = ((SingletonBehaviour<GameData>.Instance == null) ? null : SingletonBehaviour<GameData>.Instance.Data?.Enemies);
			SerializedEnemy vivo = (lista != null) ? lista.FirstOrDefault((SerializedEnemy x) => x != null && x.GUID == guid) : null;
			if (vivo != null && SingletonBehaviour<GameController>.IsInitialized)
			{
				SingletonBehaviour<GameController>.Instance.RemoveEnemy(vivo);
			}
		}
		catch (Exception exGc)
		{
			Bootstrap.Log("  [055] no pude sacar al enemigo de la partida: " + exGc.Message);
		}
		Guion.Nuestros.Remove(guid);
		Guion.GrupoDe.Remove(guid);
		Guion.EntradaDe.Remove(guid);
		if (!string.IsNullOrEmpty(registroColocado) && !Colocados.Remove(registroColocado))
		{
			Bootstrap.Log("[055] aviso: «" + registroColocado + "» no estaba en Colocados");
		}
		Bootstrap.Log("[055] «Atrás» sacó de la mesa al enemigo con GUID «" + guid + "»");
		return true;
	}

	private static string EntradaDelMapa(Dmap.EnemySpawn e)
	{
		List<Dmap.EnemySpawn> list = (Guion.MapaEnCurso ?? _mapaEnMontaje)?.Contenido?.Enemigos;
		if (e == null || list == null)
		{
			return null;
		}
		int num = list.IndexOf(e);
		if (num < 0)
		{
			return null;
		}
		string text = e.Grupo ?? "";
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			if (string.Equals(list[i]?.Grupo ?? "", text, StringComparison.OrdinalIgnoreCase))
			{
				num2++;
			}
		}
		return text + "#" + num2;
	}

	private static void ApuntarEntrada(Dmap.EnemySpawn e, SerializedEnemy enemigo)
	{
		string text = EntradaDelMapa(e);
		if (text != null && enemigo != null)
		{
			Guion.EntradaDe[enemigo.GUID] = text;
		}
	}

	public static IEnumerator Poblar(Dmap m)
	{
		Bootstrap.Log("[029] enemigos: Empiezo a poblar");
		_mapaEnMontaje = m;
		Colocados.Clear();
		List<Dmap.EnemySpawn> lista = SoloLosDelPrincipio(m);
		if (lista == null || lista.Count == 0)
		{
			Bootstrap.Log("[029] enemigos: el mapa no declara encuentros de inicio; nada que colocar");
			yield break;
		}
		float limite = Time.unscaledTime + 60f;
		while (Time.unscaledTime < limite && !Listo())
		{
			yield return null;
		}
		if (!Listo())
		{
			Bootstrap.Log("me he cansado de esperar al encuentro; no pongo enemigos");
			yield break;
		}
		List<Vector3> casillas = CasillasLibres();
		if (casillas.Count == 0)
		{
			Bootstrap.Log("el tablero no declara ninguna casilla; no pongo enemigos");
			yield break;
		}
		Bootstrap.Log($"colocando {lista.Count} enemigos sobre {casillas.Count} casillas");
		// v0.1.14C.047 (Fase 5): poblar ya no corre Colocar por enemigo; cada spawn válido se convierte en un
		// paso reversible del diario (`PasoEnemigo`), y `Diario.Recorrer` los confirma uno a uno con «back» real.
		// La creación se difiere: nada toca la mesa hasta que su `Aplicar` corre, así «Atrás» deshace solo el
		// paso i sin desmontar pasos pendientes (todavía no existen). Pre-vuelo previo al recorrido: modelo/
		// miniatura resueltos aquí y los pools de figuras garantizados por tipo, para que `Aplicar` solo tenga
		// que crear. Se espera un máximo de 30s a que no esté guardando (como el antiguo Colocar :844-848) y se
		// continúa pase lo que pase, sin registro.
		List<Paso> pasos = new List<Paso>();
		foreach (Dmap.EnemySpawn e in lista)
		{
			if (!QuienEs(e, out EnemyModel modeloPaso, out EnemyTier nivelPaso) || !HayMiniatura(modeloPaso))
			{
				Bootstrap.Log("[029] enemigos: sin modelo o miniatura para «" + e.Enemigo + "»; no se coloca ni se pregunta"); // el antiguo Colocar :836
				continue;
			}
			pasos.Add(PasoEnemigo(e, modeloPaso, nivelPaso, m, casillas)); // v0.1.14C.052: sin precalentamiento aquí — CreateEnemy (dentro de PrepararYCrear) dispara la carga propia del juego.
		}
		float esperaGuardado = Time.unscaledTime + 30f;
		while (Guardando() && Time.unscaledTime < esperaGuardado)
		{
			yield return null; // antiguo Colocar :844-848: espera hasta 30s a que termine de guardar.
		}
		int epocaPaseo = Partida.Epoca;
		int antesColocados = Colocados.Count;
		yield return Diario.Recorrer((MonoBehaviour)DescentForgeRuntime.Anfitrion, pasos, null);
		if (epocaPaseo != Partida.Epoca)
		{
			yield break; // recorrido obsoleto: Recorrer ya lo descartó (:26/:38) — no se cuenta ni se narra.
		}
		int puestos = Colocados.Count - antesColocados; // la diferencia cuenta solo lo que está en la mesa ahora: «back» también quita su entrada (el viejo puesto[] desaparece).
		if (puestos < 0) { puestos = 0; }
		Bootstrap.Log($"enemigos colocados: {puestos} de {lista.Count}");
		Narrar(lista);
	}

	private static void Narrar(IEnumerable<Dmap.EnemySpawn> lista)
	{
		foreach (string item in (from e in lista ?? Enumerable.Empty<Dmap.EnemySpawn>()
			select e?.Texto?.Trim() into t
			where !string.IsNullOrEmpty(t)
			select t).Distinct())
		{
			if (!Decir(item, null))
			{
				Bootstrap.Log("texto de un enemigo sin cuadro donde decirlo: " + item);
			}
		}
	}

	public static void PoblarAhora(List<Dmap.EnemySpawn> lista)
	{
		Bootstrap.Log("[029] enemigos: se pidió colocar ya " + (lista?.Count ?? 0));
		if (lista != null && lista.Count != 0 && Listo())
		{
			// v0.1.14C.066 (paso 2): puerta de ENTRADA — un `spawnGroup` encolado por un trigger cuyo «Atrás» ya
			// anuló su grupo no llega ni a `Generando++`: se descartan aquí los spawns anulados y, si no queda nada,
			// ni se arranca `PoblarAhoraRutina`. El filtro de `.065` dentro de la rutina sigue siendo la autoridad
			// para lo que se pliegue MIENTRAS la emboscada ya está en marcha; esta puerta cubre lo que llega DESPUÉS.
			List<Dmap.EnemySpawn> vivas = lista.Where((Dmap.EnemySpawn e) => e == null || string.IsNullOrEmpty(e.Grupo) || !_anulados.Contains(e.Grupo)).ToList();
			if (vivas.Count < lista.Count)
			{
				foreach (Dmap.EnemySpawn anulada in lista.Where((Dmap.EnemySpawn e) => e != null && !string.IsNullOrEmpty(e.Grupo) && _anulados.Contains(e.Grupo)))
				{
					Bootstrap.Log($"[066] {anulada.Enemigo} descartado en la entrada de PoblarAhora: su grupo «{anulada.Grupo}» fue anulado por un «Atrás»");
				}
				lista = vivas;
				if (lista.Count == 0)
				{
					Bootstrap.Log("[066] nada que colocar: todos los spawns de la lista fueron anulados por un «Atrás»");
					return;
				}
			}
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if (!((UnityEngine.Object)(object)instance == (UnityEngine.Object)null))
			{
				Generando++;
				((MonoBehaviour)instance).StartCoroutine(PoblarAhoraRutina(lista));
			}
		}
	}

	private static IEnumerator PoblarAhoraRutina(List<Dmap.EnemySpawn> lista)
	{
		try
		{
			// v0.1.14C.049: esperar turno; el grupo anterior libera la puerta al terminar o al cambiar de época.
			while (_emboscadaEnCurso)
			{
				yield return null;
			}
			_emboscadaEnCurso = true;

			List<Vector3> casillas = CasillasLibres();
			if (casillas.Count == 0)
			{
				yield break;
			}
			int epoca = Partida.Epoca;
			GameController gc = SingletonBehaviour<GameController>.Instance;
			List<(Dmap.EnemySpawn Spawn, EnemyModel Modelo, EnemyTier Nivel)> entran = new List<(Dmap.EnemySpawn, EnemyModel, EnemyTier)>();
			foreach (Dmap.EnemySpawn listum in lista)
			{
				EnemyModel modelo = null;
				EnemyTier val = null;
				try
				{
					modelo = UserCollectionManager.GetEnemy(listum.Enemigo, false);
					if ((UnityEngine.Object)(object)modelo == (UnityEngine.Object)null)
					{
						Bootstrap.Log("  enemigo desconocido: " + listum.Enemigo);
					}
					else
					{
						if ((UnityEngine.Object)(object)UserCollectionManager.GetEnemy(listum.Enemigo, true) == (UnityEngine.Object)null)
						{
							Bootstrap.Log("  «" + listum.Enemigo + "» es de una caja que no tienes: entra en la partida, pero no habrá miniatura que poner");
						}
						val = modelo.GetEnemyTierInfo(listum.Nivel) ?? modelo.Tiers.FirstOrDefault();
						if (val == null)
						{
							Bootstrap.Log("  " + listum.Enemigo + " no declara ningún nivel");
						}
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("  no puedo mirar " + listum.Enemigo + ": " + ex.Message);
				}
				if (!((UnityEngine.Object)(object)modelo == (UnityEngine.Object)null) && val != null)
				{
					entran.Add((listum, modelo, val));
					AsegurarNombre(modelo); // v0.1.14C.052: ya no se precalientan bundles — CreateEnemy dispara la carga propia del juego.
				}
			}
			if (entran.Count == 0 || epoca != Partida.Epoca)
			{
				yield break;
			}
			string text = Conversacion.OtraPantalla();
			if (text != null)
			{
				Bootstrap.Log("  la emboscada espera a que se cierre «" + text + "»");
			}
			while (epoca == Partida.Epoca && Conversacion.OtraPantalla() != null)
			{
				yield return null;
			}
			float limite = Time.unscaledTime + 30f;
			while (Guardando() && Time.unscaledTime < limite)
			{
				yield return null;
			}
			if (Guardando())
			{
				Bootstrap.Log("  el juego lleva 30s guardando; entran igual (puede quedarse el cartel de guardado)");
			}
			if (epoca != Partida.Epoca || !Listo())
			{
				Bootstrap.Log("  el mapa cambió mientras entraban: no entran");
				yield break;
			}
			// v0.1.14C.047 (Fase 5): la emboscada ya no crea enemigos aquí ni lanza SeñalarTanda: cada spawn válido
			// se convierte en un paso reversible del diario que genera a su enemigo cuando corre `Aplicar`
			// (`Diario.Recorrer`). «Atrás» deshace solo el paso i (maquinaria .035/.036 retirada: _tandaActual/
			// SeñalarTanda/DesarmarTanda/DesarmarLista/OlvidarMarcadores ya no existen) y nunca toca pasos pendientes:
			// sin aplicar todavía no existen, así que no hay nada que desmontar. El pre-vuelo (miniatura/casilla) es
			// el mismo que el antiguo :456-464; la creación vive ahora en PasoEnemigo (m == null = origen emboscada).
			List<Paso> pasosEmboscada = new List<Paso>();
			foreach (var (enemySpawn, val2, val3) in entran)
			{
				// v0.1.14C.065: filtro EN VUELO — si un «Atrás» plegó la sala mientras esta rutina esperaba (turno,
				// pantalla abierta o guardado), los spawns de ese grupo no entran: quedan reaparcados por `ReAparcar`
				// para un despliegue futuro. Antes entraban igualmente (solo se comprobaba época/`Listo()`) y el enemigo
				// salía DESPUÉS del deshacer, sin registro y superviviente a todo «Atrás» posterior — el defecto reproducido.
				if (enemySpawn != null && !string.IsNullOrEmpty(enemySpawn.Grupo) && _anulados.Contains(enemySpawn.Grupo))
				{
					Bootstrap.Log($"[065] {enemySpawn.Enemigo} no entra: la sala «{enemySpawn.Grupo}» se plegó en el «Atrás»; esperará un despliegue futuro");
					continue;
				}
				if (!HayMiniatura(val2))
				{
					continue;
				}
				if (enemySpawn.Pos != null && enemySpawn.Pos.Length >= 2 && Tablero.CasillaQuitada(enemySpawn.Pos[0], enemySpawn.Pos[1]))
				{
					Bootstrap.Log($"  {enemySpawn.Enemigo} no entra: su casilla {enemySpawn.Pos[0]}, {enemySpawn.Pos[1]} ya no está en la mesa"); // antiguo :462, literal.
					continue;
				}
				pasosEmboscada.Add(PasoEnemigo(enemySpawn, val2, val3, null, casillas)); // m = null: Destino(spawn, null, casillas), como el antiguo :467. V0.1.14C.052: sin precalentamiento; lo dispara CreateEnemy dentro del paso.
			}
			if (pasosEmboscada.Count == 0)
			{
				yield break; // nada que presentar: como antes, no se lanza corrutina alguna (el finally{} corre igual).
			}
			Bootstrap.Log($"[047] emboscada: {pasosEmboscada.Count} enemigo(s) como pasos del diario (se confirman uno a uno)");
			yield return Diario.Recorrer((MonoBehaviour)DescentForgeRuntime.Anfitrion, pasosEmboscada, () => Narrar(lista)); // alTerminar solo corre si el paseo completó normal (época intacta); el antiguo :650-653 narraba justo tras la última confirmación.
		}
		finally
		{
			if (Generando > 0)
			{
				Generando--;
			}
			_emboscadaEnCurso = false;
		}
	}

	// v0.1.14C.052 — creación del enemigo en `Preparar`, espera de pool sola y sin precalentamiento manual.
	// Pre-vuelo garantizado por los llamantes: modelo/nivel ya resueltos con QuienEs y miniatura disponible —
	// aquí no hay Decir/confirmación intermedia (ese papel lo cumple `Diario.Recorrer`). La creación vive en el
	// iterador local `PrepararYCrear`: `CreateEnemy` dispara la carga propia del juego (deduplicada con
	// `PendingEnemyLogicLoads`) y aquí solo se espera a `IsEnemyTypeLoaded` (máx. 30 s). El enemigo se crea UNA
	// sola vez (`creado != null → yield break`): «Atrás» retira el paso de la mesa pero CONSERVA el objeto, así
	// que un redo reutiliza el mismo `SerializedEnemy` — sin pool duplicado ni segunda carga. El antiguo
	// precalentamiento manual (.051 EsperarPool/AsegurarBundles) queda retirado: los bundles los carga el propio
	// juego al pedir figuras. Si al confirmar no está listo, el enemigo entra sin miniatura y se registra igual.
	// `Aplicar` solo registra el enemigo ya creado y saca su figura; `Revertir` deshace (figura a reserva, retiro del
	// guion/partida, casillas devueltas) y deja `creado` intacto para el redo. «Atrás» corre `Revertir`: deshace exactamente lo aplicado
	// (figura a la reserva, enemigo fuera del guion y de la partida, entradas de Guion fuera, casillas devueltas,
	// registro `Colocados` limpiado — .036: el texto debe coincidir carácter a carácter).
	private static Paso PasoEnemigo(Dmap.EnemySpawn spawn, EnemyModel modelo, EnemyTier nivel, Dmap m, List<Vector3> casillas)
	{
		string nombre = NombreDe(modelo);
		PrefabPool pool = null;
		GameVisibility figura = null;
		SerializedEnemy creado = null; // v0.1.14C.052: se crea una sola vez en PrepararYCrear; se reutiliza si se rehace el paso.
		bool enRuta = false;           // true mientras el enemigo está dentro de la partida (AddEnemy ya corrió).
		List<Vector3> previo = null;
		string registrado = null;

		// v0.1.14C.052: crear el enemigo ANTES de esperar — CreateEnemy es quien pone en marcha la carga propia del
		// pool (el juego deduplica con `PendingEnemyLogicLoads`), y aquí solo se espera a IsEnemyTypeLoaded (máx. 30 s).
		IEnumerator PrepararYCrear()
		{
			if (creado != null) { yield break; } // ya creado en una pasada anterior: el paso se rehace con el mismo objeto.
			if (!SingletonBehaviour<GameController>.IsInitialized) { yield break; }
			GameController gc = SingletonBehaviour<GameController>.Instance;
			try
			{
				AsegurarNombre(modelo);
				creado = gc.CreateEnemy(modelo, nivel);
			}
			catch (Exception exCrear)
			{
				Bootstrap.Log("  no puedo crear " + spawn.Enemigo + ": " + exCrear.Message);
				creado = null; // que el próximo Aplicar reintente la creación.
				yield break;
			}
			float inicio = Time.unscaledTime;
			float limite = inicio + 30f;
			while (!gc.IsEnemyTypeLoaded(modelo.Type) && Time.unscaledTime < limite)
			{
				yield return null;
			}
			bool listo = gc.IsEnemyTypeLoaded(modelo.Type);
			Bootstrap.Log($"[052] pool de {modelo.Type}: {(listo ? "cargado" : "NO cargado")} tras {Time.unscaledTime - inicio:0.00} s");
		}

		return new Paso
		{
			Titulo = Textos.T("pon_esta", nombre),
			Preparar = PrepararYCrear, // v0.1.14C.052: crea el enemigo una vez y espera su carga propia antes de Aplicar.

			Aplicar = () =>
			{
				if (creado == null || enRuta || !SingletonBehaviour<GameController>.IsInitialized) { return; } // sin creación previa o ya aplicado.
				GameController gc = SingletonBehaviour<GameController>.Instance;
				Vector3 pos = Destino(spawn, m, casillas);

				FFGTools.AddUniqueItem<Vector3>((ICollection<Vector3>)creado.SpawnPositions, pos); // dedup: un redo no duplica la posición.
				creado.PlasticId = ColorDe(modelo.Type);

				gc.AddEnemy(creado);
				enRuta = true; // v0.1.14C.052: el enemigo ya está dentro de la partida.

				pool = gc.EnemyPlasticPools.ContainsKey(modelo.Type) ? gc.EnemyPlasticPools[modelo.Type] : null;
				Guion.Nuestros.Add(creado.GUID);
				if (!string.IsNullOrEmpty(spawn.Grupo))
				{
					Guion.GrupoDe[creado.GUID] = spawn.Grupo;
				}
				ApuntarEntrada(spawn, creado);

				// v0.1.14C.054: si `Aplicar` se re-ejecuta con la figura viva (re-entrada sin Confirmar/Revertir),
				// se reutiliza y no se duplica en el pool; el redo normal de «back» entra con figura == null y crea otra.
				if (figura == null && pool != null)
				{
					figura = pool.Spawn<GameVisibility>(pos, true); // el pool ya existe: Preparar esperó a IsEnemyTypeLoaded.
					Pintar(figura, creado.PlasticId);
					figura.AnimShow = (GameVisibility.VisibilityAnimationTypes)0;
					figura.SetVisibility(true, true);
					try { SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent("Place_Generic"); }
					catch { }
				}
				else if (figura == null)
				{
					Bootstrap.Log("  sin figura de aviso para " + modelo.Type + ": " + spawn.Enemigo + " entra sin miniatura"); // respaldo §5.2.
				}

				string text = Casilla(pos);
				registrado = ((UnityEngine.Object)modelo).name + "  →  " + text;
				Colocados.Add(registrado);
				Guion.RegistrarEnemigo(creado.GUID, registrado); // v0.1.14C.055: si hay acción viva, esta colocación queda en su registro (para «Atrás»).

				previo = new List<Vector3>(casillas);
				QuitarCasilla(casillas, spawn.Enemigo, pos);

				Bootstrap.Log($"[047] enemigo confirmado: {spawn.Enemigo} en ({pos.x:0.00}, {pos.y:0.00}, {pos.z:0.00}) (casilla {text}), a pedir confirmación");

				GameSceneController gsc = SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null;
				GameCamera cam = gsc != null ? gsc.CameraEncounter : null;
				if ((UnityEngine.Object)(object)cam != (UnityEngine.Object)null)
				{
					cam.FocusOn(pos); // se conserva el foco de cámara que ya tenía .047 (next.txt lo omitía).
				}
			},

			// v0.1.14C.054: confirmación EXPLÍCITA de la colocación — antes no había `Confirmar` y, si al pulsar
			// «Continuar» desaparecía la figura, era cosa del juego y no nuestra (riesgo de figura fantasma).
			// El jugador confirma: la figura de aviso se oculta y vuelve a la reserva. La pieza física toma el
			// control; la app ya no gestiona la posición del enemigo. `Revertir` sigue retirando al enemigo en «back».
			Confirmar = () =>
			{
				if (figura != null)
				{
					try
					{
						figura.SetVisibility(false, true);
						if (pool != null) { pool.Return(((Component)figura).gameObject); }
					}
					catch (Exception ex) { Bootstrap.Log("  no puedo devolver la figura: " + ex.Message); }
					figura = null;
				}
				Bootstrap.Log("[047] confirmado: " + spawn.Enemigo + " pasa a la pieza física");
			},

			Revertir = () =>
			{
				if (!enRuta) { return; } // nada que deshacer (paso aún no aplicado o ya revertido).

				if (figura != null)
				{
					try
					{
						figura.SetVisibility(false, true);
						if (pool != null) { pool.Return(((Component)figura).gameObject); }
					}
					catch (Exception exFigura)
					{
						Bootstrap.Log("  no puedo devolver la figura: " + exFigura.Message);
					}
					figura = null;
				}

				try
				{
					Guion.Retirado(creado.GUID);
					if (SingletonBehaviour<GameController>.IsInitialized)
					{
						SingletonBehaviour<GameController>.Instance.RemoveEnemy(creado);
					}
				}
				catch (Exception exUndo)
				{
					Bootstrap.Log("  no pude retirar «" + creado.PlasticId + "»: " + exUndo.Message);
				}
				Guion.Nuestros.Remove(creado.GUID);
				Guion.GrupoDe.Remove(creado.GUID);
				Guion.EntradaDe.Remove(creado.GUID);

				if (registrado != null && !Colocados.Remove(registrado))
				{
					Bootstrap.Log("[047] aviso: «" + registrado + "» no estaba en Colocados");
				}

				if (previo != null)
				{
					casillas.Clear();
					casillas.AddRange(previo); // devuelve las casillas tal cual estaban.
					previo = null;
				}

				enRuta = false;
				pool = null;
				registrado = null;
				// `creado` se CONSERVA a propósito (v0.1.14C.052): al rehacer el paso, PrepararYCrear no lo recrea y
				// Aplicar vuelve a entrar con `gc.AddEnemy(creado)` — sin pool duplicado ni segunda carga.
				Bootstrap.Log("[047] «back»: " + spawn.Enemigo + " no entra en la mesa (colocación deshecha)");
			}
		};
	}


	private static bool Guardando()
	{
		return Partida.Guardando();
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
		if ((UnityEngine.Object)(object)SingletonBehaviour<GameController>.Instance.CurrentEncounter != (UnityEngine.Object)null)
		{
			return SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Count > 0;
		}
		return false;
	}

	private static bool QuienEs(Dmap.EnemySpawn e, out EnemyModel modelo, out EnemyTier nivel)
	{
		nivel = null;
		modelo = UserCollectionManager.GetEnemy(e.Enemigo, false);
		if ((UnityEngine.Object)(object)modelo == (UnityEngine.Object)null)
		{
			Bootstrap.Log("  enemigo desconocido: " + e.Enemigo);
			return false;
		}
		if ((UnityEngine.Object)(object)UserCollectionManager.GetEnemy(e.Enemigo, true) == (UnityEngine.Object)null)
		{
			Bootstrap.Log("  «" + e.Enemigo + "» es de una caja que no tienes: entra en la partida, pero no habrá miniatura que poner");
		}
		nivel = modelo.GetEnemyTierInfo(e.Nivel) ?? modelo.Tiers.FirstOrDefault();
		if (nivel == null)
		{
			Bootstrap.Log("  " + e.Enemigo + " no declara ningún nivel");
			return false;
		}
		return true;
	}

	private static bool HayMiniatura(EnemyModel modelo)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		int num2;
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			int num;
			try
			{
				num = UserCollectionManager.GetEnemyTypeLimits(modelo.Type);
			}
			catch (KeyNotFoundException)
			{
				num = 0;
			}
			num2 = num - ((val != null) ? val.GetInPlayCount(modelo.Type) : 0) - ((val != null) ? val.GetReservedCount(modelo.Type) : 0);
		}
		catch (Exception ex2)
		{
			Bootstrap.Log($"  no puedo contar las miniaturas de {modelo?.Type}: {ex2.Message}");
			return true;
		}
		if (num2 > 0)
		{
			return true;
		}
		Bootstrap.Log($"  {((ModelBase)modelo).Id}: no queda ninguna miniatura libre de {modelo.Type}; no entra");
		Decir(Textos.T("sin_miniatura", NombreDe(modelo)), null);
		return false;
	}

	private static bool Decir(string texto, Action alCerrar)
	{
		return Conversacion.Aviso(texto, alCerrar);
	}

	// v0.1.14C.020: versión con «back» activo (callback de deshacer para el cuadro de colocación).
	private static bool Decir(string texto, Action alCerrar, Action deshacer)
	{
		return Conversacion.Aviso(texto, alCerrar, deshacer);
	}

	private static PlasticIds ColorDe(EnemyTypes tipo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return ColorLibre(tipo, soloUna: false);
	}

	private static PlasticIds ColorLibre(EnemyTypes tipo, bool soloUna)
	{
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Invalid comparison between Unknown and I4
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Invalid comparison between Unknown and I4
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		GameData instance = SingletonBehaviour<GameData>.Instance;
		List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies) ?? new List<SerializedEnemy>();
		foreach (PlasticIds value in Enum.GetValues(typeof(PlasticIds)))
		{
			if ((int)value == -1 || (int)value == 4)
			{
				continue;
			}
			bool flag = false;
			int num = 0;
			int num2;
			try
			{
				num2 = UserCollectionManager.GetPlasticIdLimits(value);
			}
			catch
			{
				num2 = 4;
			}
			foreach (SerializedEnemy item in list)
			{
				if (item != null && item.PlasticId == value)
				{
					num += EnemyModel.GetNumberOfPlasticIdsUsedByType(item.Model.Type);
					if (item.Model.Type == tipo)
					{
						flag = true;
						break;
					}
				}
			}
			int num3 = (soloUna ? 1 : EnemyModel.GetNumberOfPlasticIdsUsedByType(tipo));
			if (num + num3 > num2)
			{
				flag = true;
			}
			if (!flag)
			{
				return value;
			}
		}
		if (soloUna)
		{
			return (PlasticIds)4;
		}
		if (EnemyModel.GetNumberOfPlasticIdsUsedByType(tipo) <= 1)
		{
			Bootstrap.Log($"no quedan peanas libres para {tipo}: sale sin color");
			return (PlasticIds)4;
		}
		return ColorLibre(tipo, soloUna: true);
	}

	private static void Pintar(GameVisibility figura, PlasticIds id)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		Material plasticIdMaterial = SingletonBehaviour<GameSceneController>.Instance.GetPlasticIdMaterial(id);
		if (!((UnityEngine.Object)(object)plasticIdMaterial == (UnityEngine.Object)null))
		{
			GameDynamicColor component = ((Component)figura).GetComponent<GameDynamicColor>();
			if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
			{
				component.SetColor(plasticIdMaterial.color);
			}
			GameDynamicMaterials component2 = ((Component)figura).GetComponent<GameDynamicMaterials>();
			if ((UnityEngine.Object)(object)component2 != (UnityEngine.Object)null)
			{
				component2.SetMaterial(plasticIdMaterial);
			}
			GameEnemiesOutline component3 = ((Component)figura).GetComponent<GameEnemiesOutline>();
			if ((UnityEngine.Object)(object)component3 != (UnityEngine.Object)null)
			{
				component3.SetOutlineColor(plasticIdMaterial.color);
				((GameObjectOutline)component3).SetOutline((GameOutlineType)1);
			}
		}
	}

	public static void RellenarNombresDelCatalogo()
	{
		int num = 0;
		int num2 = 0;
		try
		{
			foreach (KeyValuePair<string, string[]> texto in TextosEnemigos.Textos)
			{
				num2++;
				Dictionary<string, string> dictionary = new Dictionary<string, string>();
				for (int i = 0; i < TextosEnemigos.Idiomas.Length && i < texto.Value.Length; i++)
				{
					dictionary[TextosEnemigos.Idiomas[i]] = texto.Value[i];
				}
				dictionary[""] = ((texto.Value.Length != 0) ? texto.Value[0] : null);
				if (Terminos.ReponerEnSusIdiomas(texto.Key, dictionary))
				{
					num++;
				}
			}
			if (num > 0)
			{
				Terminos.Confirmar();
				Bootstrap.Log($"textos de enemigo repuestos: {num} de {num2} claves que " + "esta escena no carga (nombres y reglas defensivas, 13 idiomas)");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("al reponer los textos de enemigo: " + ex.Message);
		}
	}

	private static void AsegurarNombre(EnemyModel modelo)
	{
		if ((UnityEngine.Object)(object)modelo == (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			bool flag = false;
			string[] array = new string[4] { modelo.KeyNameSingular, modelo.KeyNamePlural, modelo.KeyNameDescription, modelo.DefensiveKey };
			foreach (string text in array)
			{
				if (!string.IsNullOrEmpty(text) && TextosEnemigos.Textos.TryGetValue(text, out var value) && value != null)
				{
					Dictionary<string, string> dictionary = new Dictionary<string, string>();
					for (int j = 0; j < TextosEnemigos.Idiomas.Length && j < value.Length; j++)
					{
						dictionary[TextosEnemigos.Idiomas[j]] = value[j];
					}
					dictionary[""] = ((value.Length != 0) ? value[0] : null);
					if (Terminos.ReponerEnSusIdiomas(text, dictionary))
					{
						flag = true;
					}
				}
			}
			if (flag)
			{
				Terminos.Confirmar();
				Bootstrap.Log("  «" + ((ModelBase)modelo).Id + "»: repuestos sus textos, que esta escena no carga");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("al poner el nombre del enemigo: " + ex.Message);
		}
	}

	private static string NombreDe(EnemyModel modelo)
	{
		try
		{
			string text = modelo?.KeyNameSingular;
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = FFGLocalization.Get(text, false);
				if (!string.IsNullOrEmpty(text2))
				{
					return text2;
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("sin nombre traducido: " + ex.Message);
		}
		return ((modelo != null) ? ((UnityEngine.Object)modelo).name : null) ?? "?";
	}

	private static List<Vector3> CasillasLibres()
	{
		return SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Values.Where((GameGridCoordinates c) => (UnityEngine.Object)(object)c != (UnityEngine.Object)null && !c.OutOfBounds).Select((GameGridCoordinates c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Component)c).transform.position;
		}).ToList();
	}

	private static Vector3 Destino(Dmap.EnemySpawn e, Dmap m, List<Vector3> casillas)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		int num = ((e.Pos != null && e.Pos.Length != 0) ? e.Pos[0] : 0);
		int num2 = ((e.Pos != null && e.Pos.Length > 1) ? e.Pos[1] : 0);
		if (Tablero.Montado || m == null)
		{
			Vector3 exacta = new Vector3((float)num, 0f, (float)(-num2));
			Vector3 val = casillas.OrderBy((Vector3 c) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				//IL_0017: Unknown result type (might be due to invalid IL or missing references)
				//IL_001c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0021: Unknown result type (might be due to invalid IL or missing references)
				Vector3 val4 = new Vector3(c.x, 0f, c.z) - exacta;
				return val4.sqrMagnitude;
			}).First();
			float num3 = Tablero.AlturaDePiso(e.Altura);
			if (val.y > num3 + 2f)
			{
				val.y = num3;
			}
			return Centrar(e.Enemigo, val);
		}
		Vector2Int val2 = EsquinaDelMapa(m);
		Vector3 val3 = new Vector3(casillas.Min((Vector3 c) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return c.x;
		}), 0f, casillas.Min((Vector3 c) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return c.z;
		}));
		float num4 = val3.x + (float)(num - val2.x);
		float num5 = val3.z + (float)(num2 - val2.y);
		Vector3 buscada = new Vector3(num4, 0f, num5);
		return Centrar(e.Enemigo, casillas.OrderBy((Vector3 c) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			Vector3 val4 = new Vector3(c.x, 0f, c.z) - buscada;
			return val4.sqrMagnitude;
		}).First());
	}

	private static Vector3 Centrar(string enemigo, Vector3 celda)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		int num = EnemigosTam.De(enemigo);
		if (num <= 1)
		{
			return celda;
		}
		float num2 = (float)(num - 1) / 2f;
		return new Vector3(celda.x + num2, celda.y, celda.z - num2);
	}

	private static void QuitarCasilla(List<Vector3> casillas, string enemigo, Vector3 pos)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		int num = EnemigosTam.De(enemigo);
		float num2 = ((num <= 1) ? 0f : ((float)(num - 1) / 2f));
		int x = Mathf.RoundToInt(pos.x - num2);
		int z = Mathf.RoundToInt(pos.z + num2);
		casillas.RemoveAll((Vector3 c) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			return Mathf.RoundToInt(c.x) == x && Mathf.RoundToInt(c.z) == z;
		});
	}

	private static Vector2Int EsquinaDelMapa(Dmap m)
	{
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		List<int[]> list = new List<int[]>();
		if (m.Contenido?.Enemigos != null)
		{
			list.AddRange(from e in m.Contenido.Enemigos
				select e.Pos into p
				where p != null && p.Length > 1
				select p);
		}
		if (m.Tablero?.Losetas != null)
		{
			list.AddRange(from t in m.Tablero.Losetas
				select t.Pos into p
				where p != null && p.Length > 1
				select p);
		}
		if (list.Count == 0)
		{
			return Vector2Int.zero;
		}
		return new Vector2Int(list.Min((int[] p) => p[0]), list.Min((int[] p) => p[1]));
	}

	private static string Casilla(Vector3 pos)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		Vector3Int gridCoords = GameGridCoordinates.GetGridCoords(pos);
		return $"{gridCoords.x}, {-gridCoords.z}";
	}
}
