using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.UI;
using Newtonsoft.Json.Linq;
using NodeCanvas.DialogueTrees;
using NodeCanvas.Framework;
using TMPro;
using UnityEngine;

namespace DescentForge;

public static class Guion
{
	public class Declarable
	{
		public string Etiqueta;

		public Dmap.Trigger Trigger;

		public bool EsObjetivo;

		public bool EsDerrota;

		public int Opcional = -1;
	}

	internal sealed class Contexto
	{
		internal Dmap.Trigger T;

		internal int Objeto = -1;

		internal bool EnAvance;

		internal bool AvisarAlFinal;

		internal bool EnCola;

		internal bool Terminado;

		internal Action AlTerminar;

		internal Contexto Padre;

		internal readonly List<string> Variables = new List<string>();
	}

	private class Cuenta
	{
		public string Id;

		public int Cada;

		public int Quedan;

		public int Proxima;
	}

	private static Dmap _mapa;

	private static readonly Dictionary<string, int> _vars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _disparados = new HashSet<string>();

	private static readonly HashSet<string> _apagados = new HashSet<string>();

	private static Dictionary<string, string> _vivos = new Dictionary<string, string>();

	private static readonly Dictionary<string, string> _modeloDe = new Dictionary<string, string>();

	private static readonly Dictionary<string, int> _derrotadosPorModelo = new Dictionary<string, int>();

	private static readonly Dictionary<string, int> _derrotadosPorGrupo = new Dictionary<string, int>();

	public static int ObjetoPreguntando = -1;

	public static int ObjetoDeLaPregunta = -1;

	public static readonly Dictionary<string, string> GrupoDe = new Dictionary<string, string>();

	public static readonly HashSet<string> Nuestros = new HashSet<string>();

	private static int _rondaAnterior = -1;

	private static int _derrotados;

	private static bool _enMarcha;

	private static float _proximoSondeo;

	private static Dmap.Objetivo _objetivo;

	private static readonly List<Dmap.Objetivo> _primarios = new List<Dmap.Objetivo>();

	private static int _cual;

	public static readonly Dictionary<string, string> EntradaDe = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static readonly List<Declarable> Declarables = new List<Declarable>();

	private static readonly HashSet<string> DERROTA_DE_MESA = new HashSet<string> { "npc_defeated", "object_destroyed", "enemy_reaches_area", "alarm_raised", "item_lost", "hero_seen" };

	private static readonly HashSet<string> DE_POSICION = new HashSet<string> { "heroEntersArea", "heroEntersCell", "allHeroesInArea", "heroLeavesArea", "specificHeroEnters" };

	private static readonly Dictionary<string, string> DE_MESA = new Dictionary<string, string>
	{
		["enemyActivated"] = "ev_enemy_activated",
		["enemyEntersArea"] = "ev_enemy_area",
		["heroOnFire"] = "ev_hero_fire",
		["itemObtained"] = "ev_item"
	};

	private static int _rondaPreguntada = -1;

	private static bool _preguntando;

	private static readonly Dictionary<int, Declarable> _pendientes = new Dictionary<int, Declarable>();

	private const int MAS = 1000;

	private static Declarable _porConfirmar;

	private static bool _empezandoObjetivo;

	private static bool _objetivoEmpezo;

	private static readonly HashSet<string> _niveles = new HashSet<string>();

	private static int _ejecuciones;

	private static readonly HashSet<string> _ejecutando = new HashSet<string>();

	private static readonly HashSet<string> _condicionesDesconocidas = new HashSet<string>();

	private static readonly Dictionary<string, Queue<Contexto>> _enCurso = new Dictionary<string, Queue<Contexto>>();

	private static readonly List<string> _variablesCambiadas = new List<string>();

	private static readonly List<Cuenta> _cuentas = new List<Cuenta>();

	internal static string VariableDeLaPregunta;

	private static readonly HashSet<string> _anunciadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, int> _rondaDelAnuncio = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private static bool _avanzando;

	private static readonly List<Dmap.Objetivo> _opcionales = new List<Dmap.Objetivo>();

	private static readonly HashSet<int> _opcionalesHechos = new HashSet<int>();

	private static readonly Dictionary<string, string> TIPO_DE_OBJETIVO = new Dictionary<string, string>
	{
		["search_shelves"] = "Shelf",
		["light_fires"] = "Fire",
		["extinguish_fires"] = "Fire"
	};

	private static readonly HashSet<string> POR_OBJETO = new HashSet<string>
	{
		"use_object", "open_chest", "read_lectern", "open_vault", "open_door", "ring_bell", "use_shrine", "draw_well", "brew_cauldron", "search_shelves",
		"ritual_stop", "discover_secret"
	};

	private static bool? _cerrarCon;

	private static float _cerrarDesde;

	private static bool _redDeSeguridad;

	private const float ESPERA_RED = 8f;

	private static bool _esperaGuardado;

	private static readonly Dictionary<string, HeroHealth> _saludHeroe = new Dictionary<string, HeroHealth>();

	private static bool _perdido;

	private static bool _todosPendiente;

	private static readonly Dictionary<string, HeroHealth> _saludVista = new Dictionary<string, HeroHealth>();

	private static readonly HashSet<string> _retirados = new HashSet<string>();

	public static int ObjetivoActual
	{
		get
		{
			if (_primarios.Count != 0)
			{
				return _cual + 1;
			}
			return 0;
		}
	}

	public static int CuantosObjetivos => _primarios.Count;

	public static bool EnMarcha => _enMarcha;

	internal static Dmap MapaEnCurso => _mapa;

	public static void Empezar(Dmap m)
	{
		Parar();
		_mapa = m;
		if (m == null)
		{
			return;
		}
		_enMarcha = true;
		_rondaAnterior = -1;
		_todosPendiente = false;
		foreach (Dmap.Trigger item in m.Triggers ?? new List<Dmap.Trigger>())
		{
			if (item != null && item.Apagado && !string.IsNullOrEmpty(item.Id))
			{
				_apagados.Add(item.Id);
			}
		}
		_derrotados = 0;
		_derrotadosPorGrupo.Clear();
		_derrotadosPorModelo.Clear();
		_vivos = new Dictionary<string, string>();
		Terminos.Reponer("END_ENCOUNTER", Textos.T("fin_encuentro"));
		_primarios.Clear();
		_primarios.AddRange(m.Guion?.Primarios ?? new List<Dmap.Objetivo>());
		_cual = 0;
		_objetivo = _primarios.FirstOrDefault();
		if (_primarios.Count > 1)
		{
			Bootstrap.Log($"objetivos principales encadenados: {_primarios.Count}");
		}
		_opcionales.Clear();
		_opcionalesHechos.Clear();
		OlvidarMisiones();
		foreach (Dmap.Objetivo item2 in m.Guion?.Opcionales ?? new List<Dmap.Objetivo>())
		{
			if (item2 != null)
			{
				_opcionales.Add(item2);
			}
		}
		MostrarObjetivo();
		Bloquear(m);
		if (!string.IsNullOrEmpty(m.Metadatos?.Intro))
		{
			Dcamp.Dialogo dialogo = new Dcamp.Dialogo
			{
				Id = "intro_" + (m.Metadatos.Id ?? "mapa"),
				Tipo = "normal",
				Texto = m.Metadatos.Intro,
				Titulo = m.NombreVisible
			};
			Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", m.Metadatos.Intro);
			Terminos.Clave("DLG_" + dialogo.Id + "_TITLE", m.NombreVisible);
			Terminos.Confirmar();
			Conversacion.Mostrar(null, dialogo, null);
		}
		PuntosDeInteres(m);
		Bootstrap.Log($"guion en marcha: {m.Triggers?.Count ?? 0} triggers, " + $"{(m.Guion?.Primarios?.Count).GetValueOrDefault()} objetivos" + ((_opcionales.Count > 0) ? $" y {_opcionales.Count} opcional(es)" : ""));
		_objetivoEmpezo = false;
		Disparar("mapStart");
		if (_enMarcha && _objetivo != null && !_objetivoEmpezo)
		{
			ObjetivoEmpieza();
		}
	}

	public static void Parar()
	{
		_enMarcha = false;
		_mapa = null;
		_objetivo = null;
		_primarios.Clear();
		_cual = 0;
		_opcionales.Clear();
		_opcionalesHechos.Clear();
		OlvidarMisiones();
		_vars.Clear();
		_disparados.Clear();
		_apagados.Clear();
		_niveles.Clear();
		_saludHeroe.Clear();
		_variablesCambiadas.Clear();
		_cuentas.Clear();
		_enCurso.Clear();
		AccionesMapa.OlvidarPreguntas();
		AccionesMapa.Pendientes.Clear();
		VariableDeLaPregunta = null;
		ObjetoDeLaPregunta = -1;
		_condicionesDesconocidas.Clear();
		_ejecutando.Clear();
		_avanzando = false;
		_perdido = false;
		_cerrarCon = null;
		_redDeSeguridad = false;
		_saludVista.Clear();
		_rondaPreguntada = -1;
		_preguntando = false;
		_pendientes.Clear();
		_vivos.Clear();
		_retirados.Clear();
		Declarables.Clear();
	}

	// v0.1.14C.051 (Fase 6): captura/restauración del estado narrativo para el botón «atrás» de los mensajes
	// de guion (`showMessage` en `AccionesMapa`: ruta principal y `DelGuion`). Se copian —sin referencias— las
	// cosas que un mensaje puede alterar, y la restauración devuelve cada colección a su instancia original
	// (`Clear` + recopia, porque los campos son `readonly`) antes de reconstruir la mesa con RefrescarDeclarables().
	internal sealed class EstadoGuion
	{
		public Dictionary<string, int> Vars;
		public HashSet<string> Disparados;
		public HashSet<string> Apagados;
		public List<Dmap.Objetivo> Primarios;
		public Dmap.Objetivo Objetivo;
		public int Cual; // v0.1.14C.051: _cual es entero (Guion.cs :103).
		public HashSet<string> Anunciadas;
		public HashSet<string> Niveles; // v0.1.14C.055: los niveles de trigger también se capturan para «Atrás».
	}

	internal static EstadoGuion CapturarEstado()
	{
		return new EstadoGuion
		{
			Vars = new Dictionary<string, int>(_vars),
			Disparados = new HashSet<string>(_disparados),
			Apagados = new HashSet<string>(_apagados),
			Primarios = new List<Dmap.Objetivo>(_primarios),
			Objetivo = _objetivo,
			Cual = _cual,
			Anunciadas = new HashSet<string>(_anunciadas),
			Niveles = new HashSet<string>(_niveles)
		};
	}

	internal static void RestaurarEstado(EstadoGuion estado)
	{
		if (estado == null) { return; }
		_vars.Clear();
		foreach (KeyValuePair<string, int> par in estado.Vars) { _vars[par.Key] = par.Value; }
		_disparados.Clear();
		foreach (string clave in estado.Disparados) { _disparados.Add(clave); }
		_apagados.Clear();
		foreach (string id in estado.Apagados) { _apagados.Add(id); }
		_primarios.Clear();
		_primarios.AddRange(estado.Primarios);
		_objetivo = estado.Objetivo;
		_cual = estado.Cual;
		_anunciadas.Clear();
		foreach (string mision in estado.Anunciadas) { _anunciadas.Add(mision); }
		// v0.1.14C.055: los niveles también se restauran; si no, un trigger «once» por nivel quedaría
		// gastado tras «Atrás» y no volvería a ejecutarse aunque su disparador sí estuviera intacto.
		_niveles.Clear();
		if (estado.Niveles != null)
		{
			foreach (string clave in estado.Niveles) { _niveles.Add(clave); }
		}
		RefrescarDeclarables(); // la mesa se reconstruye con lo restaurado, igual que al cambiar de mapa.
	}

	// v0.1.14C.055: registro de la acción que dispara el trigger de una ficha. Justo antes de mutar nada
	// (en `Objetos.Usar`) se captura aquí el estado narrativo y, con el transcurso del evento, lo demás
	// que ocurre a su alrededor: salas reveladas (`Tablero.Revelar` → `RegistrarRevelacion`), enemigos
	// colocados (`Enemigos` [047] → `RegistrarEnemigo`) y la propia ficha usada. Cerrar el mensaje con
	// «Continuar» o X consume el registro (`AccionAvanzada`); si al pulsar «Atrás» queda un registro vivo,
	// `DeshacerAccionActual` revierte TODO lo que hizo esa acción. Solo hay una acción viva a la vez: la
	// más nueva reemplaza (y consume) a la anterior.
	private sealed class RegistroAccion
	{
		public readonly EstadoGuion Anterior;
		public readonly int Epoca; // v0.1.14C.055: época en la que se hizo la acción (Partida.Epoca).
		public readonly List<string> GruposRevelados = new List<string>();
		public readonly List<RegistroEnemigo> EnemigosCreados = new List<RegistroEnemigo>();
		public readonly List<RegistroFicha> FichasUsadas = new List<RegistroFicha>();
		// v0.1.14C.059: triggers «una vez» que corrieron mientras esta acción estaba viva (los anota `Ejecutar`).
		// Sin esto, deshacer dejaba la puerta/trigger gastado y ya no podía volver a correr su efecto.
		public readonly List<string> Disparadas = new List<string>();
		public bool Consumida;

		// v0.1.14C.056: línea base del diario de misiones al registrarse (en qué ronda había entradas y cuántas).
		// Cada caja cerrada con «Continuar» escribe una entrada en MasterMessageCache y el registro anterior no la
		// retractaba; si hay acción viva, PodarCache resta hasta EntradasBase usando UndoLastMessage().
		public int Ronda = -1;   // RoundCount capturado por MarcarCache (la ronda de esta acción).
		public bool ConCache;    // Si se pudo tomar la línea base (si no, no se poda nada: mejor rancio que destructivo).
		public int EntradasBase; // Entradas que había en la pila de esa ronda al registrar la acción.

		public RegistroAccion(EstadoGuion anterior, int epoca)
		{
			Anterior = anterior;
			Epoca = epoca;
		}
	}

	private sealed class RegistroEnemigo
	{
		public string Guid;
		public string RegistroColocado; // cadena exacta en `Enemigos.Colocados`; null si no hubo colocación.
	}

	private sealed class RegistroFicha
	{
		public int Indice;
		public int VecesAnterior;
		public bool LogradoAnterior;
	}

	private static readonly List<RegistroAccion> _acciones = new List<RegistroAccion>();
	private static RegistroAccion _accionActual;

	// Se invoca desde `Objetos.Usar` justo antes de tocar nada: captura el estado narrativo para que
	// «Atrás» pueda devolver la partida exactamente a como estaba antes de dispararse el trigger.
	internal static void RegistrarAccion()
	{
		if (_accionActual != null)
		{
			_accionActual.Consumida = true; // la acción anterior ya no está viva: un «Atrás» posterior sobre ella es historia.
		}
		// v0.1.14C.056: la línea base del diario se toma AQUÍ y no en el deshacer, porque las entradas del flujo
		// ya pudieron escribirse mientras la acción estaba viva (cada «Continuar» cachea su caja).
		_accionActual = new RegistroAccion(CapturarEstado(), Partida.Epoca);
		MarcarCache(_accionActual);
		_acciones.Add(_accionActual);
		while (_acciones.Count > 4)
		{
			_acciones.RemoveAt(0); // tope de memoria: solo interesa lo último que se hizo.
		}
		Bootstrap.Log("[055] acción registrada (ficha con trigger usada)");
	}

	// v0.1.14C.064 (defecto A): los tres `Registrar*` se llamaban desde fuera de cualquier acción viva cuando
	// «Continuar» ya había consumido la anterior (`_accionActual.Consumida == true`) — p.ej. al re-revelar una
	// puerta rearmada por [042] — y descartaban el registro en silencio: la sala salía aplicada sin nada que
	// deshacer y el siguiente «Atrás» no encontraba acción (`[059] sin acción viva`) ⇒ colocación «saltada».
	// Ahora, si no hay acción abierta se abre una IMPLÍCITA (mismo mecanismo que `RegistrarAccion`: captura del
	// estado narrativo + línea base del diario) para que lo registrado sea siempre reversible por completo.
	// El deshacer de tablero NO depende de aquí (usa las instantáneas `_deshacerRevelaciones` y los GUID), pero
	// el podado del diario (`PodarCache`) sí: sin acción abierta esas entradas quedaban huérfanas también.
	private static RegistroAccion GarantirAccionViva(string motivo)
	{
		if (_accionActual != null && !_accionActual.Consumida) { return _accionActual; }
		RegistroAccion registro = new RegistroAccion(CapturarEstado(), Partida.Epoca);
		MarcarCache(registro); // la misma línea base del diario que una acción normal.
		_acciones.Add(registro);
		while (_acciones.Count > 4) { _acciones.RemoveAt(0); } // el mismo tope de memoria que `RegistrarAccion`.
		_accionActual = registro;
		Bootstrap.Log($"[064] acción implícita abierta para registrar {motivo}");
		return registro;
	}

	// v0.1.14C.081 (#1): entrada pública del «revivir el uso de la ficha origen» — Tablero la invoca al plegar por
	// completo el lote que originó una puerta (DeshacerRevelacion/DeshacerGrupo). La lógica vive en Objetos
	// (`ReabrirUsoDeFicha`: Abrir/Enseñar/GenUso con los valores capturados), esto sólo expone el punto de entrada.
	public static void ReabrirUsoDeFicha(int indice)
	{
		Objetos.ReabrirUnUso(indice);
	}

	internal static void RegistrarFichaUsada(int indice, int vecesAnterior, bool logradoAnterior)
	{
		GarantirAccionViva("ficha usada").FichasUsadas.Add(new RegistroFicha { Indice = indice, VecesAnterior = vecesAnterior, LogradoAnterior = logradoAnterior }); // v0.1.14C.064: ya no se descarta tras «Continuar».
	}

	// v0.1.14C.081 (#1): la ficha que EMPEZÓ a vivir la acción actual — `Objetos.Usar` la registra justo tras
	// `RegistrarAccion`, y solo mientras esa acción sigue VIVA (Consumida == false). Así, cuando el lote de su
	// revelación se pliega por completo (`DeshacerRevelacion`), Tablero sabe qué puerta hay que reabrir — antes, la
	// acción ya venía consumida y ningún `[055]` posterior podía devolverla.
	private static Objetos.EnMesa _origenAccion;

	public static void RegistrarOrigenAccion(Objetos.EnMesa p)
	{
		if (_accionActual != null && !_accionActual.Consumida) { _origenAccion = p; }
	}

	public static bool OrigenAccionVivo()
	{
		return _accionActual != null && !_accionActual.Consumida;
	}

	public static Objetos.EnMesa OrigenAccion()
	{
		return _origenAccion;
	}

	public static void ConsumirOrigenAccion()
	{
		_origenAccion = null; // [035] un plegado que SÍ devuelve la acción a consumida olvida también el origen.
	}

	public static void RegistrarRevelacion(string grupo)
	{
		if (string.IsNullOrEmpty(grupo)) { return; }
		RegistroAccion registro = GarantirAccionViva("revelación de la sala «" + grupo + "»"); // v0.1.14C.064: nunca se descarta aunque no hubiera acción viva («Continuar» previo).
		if (!registro.GruposRevelados.Contains(grupo)) { registro.GruposRevelados.Add(grupo); }
	}

	public static void RegistrarEnemigo(string guid, string registroColocado)
	{
		if (string.IsNullOrEmpty(guid)) { return; }
		GarantirAccionViva("enemigo " + guid).EnemigosCreados.Add(new RegistroEnemigo { Guid = guid, RegistroColocado = registroColocado }); // v0.1.14C.064: idem — las emboscadas quedan siempre reversibles por «Atrás».
	}

	public static void AccionAvanzada()
	{
		// v0.1.14C.055: cerrar el mensaje con «Continuar» o X cierra la ventana: lo hecho ya se jugó hacia
		// adelante y ningún «Atrás» posterior debe deshacerlo.
		if (_accionActual != null) { _accionActual.Consumida = true; }
	}

	public static bool DeshacerAccionActual()
	{
		RegistroAccion r = _accionActual;
		if (r == null || r.Consumida) { Bootstrap.Log("[055] «Atrás» sin acción viva que deshacer (" + (r == null ? "no se registró ninguna acción" : "ya consumida por «Continuar»") + ")."); return false; } // v0.1.14C.059: diagnóstico de por qué el undo puede negarse.
		// v0.1.14C.055: guarda de época — si la partida se cambió de mapa o se abandonó entre medias, la
		// acción registrada pertenece a una partida distinta y no debe deshacerse; devuelve false para que
		// el llamador caiga en su restauración completa propia (fail-safe).
		if (r.Epoca != Partida.Epoca) { Bootstrap.Log($"[055] «Atrás» de otra época ({r.Epoca} ≠ {Partida.Epoca}): no se deshace."); return false; } // v0.1.14C.059: diagnóstico de por qué el undo puede negarse.
		r.Consumida = true;

		// v0.1.14C.056: también se deshace lo que el flujo acumula en el diario de misiones (ver PodarCache).
		PodarCache(r);
		RestaurarEstado(r.Anterior); // v0.1.14C.051 (Fase 6): primero el estado narrativo, igual que el «back» del mensaje.

		int salas = 0;
		for (int i = r.GruposRevelados.Count - 1; i >= 0; i--)
		{
			if (Tablero.DeshacerGrupo(r.GruposRevelados[i])) { salas++; } // el mundo primero: volver a plegar losetas y devolver los objetos a la caja.
		}

		int enemigos = 0;
		for (int i = r.EnemigosCreados.Count - 1; i >= 0; i--)
		{
			if (Enemigos.QuitarPorGuid(r.EnemigosCreados[i].Guid, r.EnemigosCreados[i].RegistroColocado)) { enemigos++; }
		}

		foreach (RegistroFicha ficha in r.FichasUsadas)
		{
			Objetos.DesandarUso(ficha.Indice, ficha.VecesAnterior, ficha.LogradoAnterior); // la ficha vuelve a poder usarse con su recuento anterior.
		}

		// v0.1.14C.059: rearmar los triggers «una vez» que corrieron mientras la acción vivía (anotados en `Ejecutar`):
		// sin esto una puerta deshecha quedaría gastada y no podría volver a abrirse con su mismo efecto.
		int rearmados = 0;
		foreach (string id in r.Disparadas)
		{
			if (_disparados.Remove(id)) { rearmados++; }
			_niveles.RemoveWhere((string k) => k == id || k.StartsWith(id + "|")); // v0.1.14C.073: como `enableTrigger` y `RearmarRevelacionesDelGrupo` — sin esto, un «una vez» que corrió por nivel queda gastado para siempre y el segundo interactúo sobre la puerta no vuelve a revelar la sala.
			Enemigos.AnularDisparo(id); // v0.1.14C.067: corta cualquier paso pendiente de estas Corridas (p.ej. un spawnGroup que aún no llegó a correr) — el disparo legítimo siguiente limpia la marca vía `Ejecutar`.
		}

		RepintarObjetivo();
		Bootstrap.Log($"[055] acción deshecha: {salas} sala(s), {enemigos} enemigo(s), {r.FichasUsadas.Count} ficha(s), {rearmados} trigger(s) rearmado(s)");
		return true;
	}

	// v0.1.14C.056: toma la línea base del diario de misiones al registrar la acción (en qué ronda estaba y cuántas
	// entradas tenía su pila). Sin esta marca PodarCache no puede saber cuánto sobra, y UndoLastMessage() a secas
	// solo retiraría UNA entrada arbitraria. Todo en try/catch: sin juego en pantalla no hay línea base y no se poda.
	private static void MarcarCache(RegistroAccion registro)
	{
		try
		{
			GameController controller = SingletonBehaviour<GameController>.Instance;
			MasterMessageCache cache = SingletonBehaviour<GameData>.Instance?.Data?.MessageCache;
			if (controller == null || cache == null) { return; }
			registro.Ronda = controller.RoundCount;
			if (cache.GetRounds().TryGetValue(registro.Ronda, out Stack<QuestLogEntry> pila))
			{
				registro.EntradasBase = pila.Count;
			}
			registro.ConCache = true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log($"[056] No se pudo marcar el diario al registrar la acción: {ex.Message}");
		}
	}

	// v0.1.14C.056: en un «Atrás» retira del diario lo que ESTA acción acumuló (las cajas cerradas con «Continuar»
	// antes de él). UndoLastMessage() resta la pila de la ronda y su línea pendiente juntas — así el save no se
	// desincroniza; por eso aquí no se toca nada más. Degradado seguro: si la ronda avanzó durante la acción, las
	// entradas viven en otra pila y podar aquí se comería lo que le siga; si una entrada no es Standard (p.ej. un
	// GamePhase ajeno al flujo), tampoco. En ambos casos el diario queda rancio pero consistente con su save.
	private static void PodarCache(RegistroAccion registro)
	{
		try
		{
			if (!registro.ConCache) { Bootstrap.Log("[056] Acción sin línea base del diario (¿sin juego en pantalla?): no se poda"); return; }
			int rondaActual = SingletonBehaviour<GameController>.Instance?.RoundCount ?? -1;
			if (rondaActual != registro.Ronda)
			{
				Bootstrap.Log($"[056] Ronda {registro.Ronda} → {rondaActual} durante la acción: diario intacto a propósito");
				return;
			}
			MasterMessageCache cache = SingletonBehaviour<GameData>.Instance?.Data?.MessageCache;
			if (cache == null || !cache.GetRounds().TryGetValue(registro.Ronda, out Stack<QuestLogEntry> pila)) { return; }
			int exceso = pila.Count - registro.EntradasBase;
			if (exceso <= 0) { return; } // el flujo no cacheó nada: nada que retirar.
			QuestLogEntry[] tope = pila.ToArray(); // índice 0 = cabeza de la pila (Stack<T>.ToArray enumera de arriba).
			for (int i = 0; i < exceso && i < tope.Length; i++)
			{
				if (tope[i].EntryType != QuestEntryType.Standard)
				{
					Bootstrap.Log($"[056] La ventana del undo incluye una entrada {tope[i].EntryType}: diario intacto a propósito");
					return;
				}
			}
			int solicitadas = exceso;
			for (int i = 0; i < exceso; i++)
			{
				cache.UndoLastMessage(); // undo silencioso si HeroAttackDialog está visible: se comprueba abajo.
			}
			if (pila.Count == registro.EntradasBase)
			{
				Bootstrap.Log($"[056] Diario podado: {solicitadas} entrada(s) retiradas en el «Atrás»");
			}
			else
			{
				Bootstrap.Log($"[056] Poda parcial ({solicitadas - (pila.Count - registro.EntradasBase)} de {solicitadas}; ¿HeroAttackDialog visible?): quedan {pila.Count - registro.EntradasBase}");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log($"[056] Error al podar el diario: {ex.Message}");
		}
	}

	// ── v0.1.14C.058 (defecto B): huellas del diario de quests para podar en «atrás» DE PASO ───────────────
	// PodarCache ([056]) poda el diario al deshacer la acción VIVA entera, pero `Diario.Recorrer` presenta sus
	// pasos como cuadros propios (Conversacion.Aviso con «atrás» por paso): cuando un grupo multi-enemigo se
	// revierte paso a paso con repetición, cada cuadro viejo dejaba su entrada Standard en la pila de la ronda
	// sin podarse, y deshacer más veces pedía más enemigos de los colocados. La marca vive al lado del paso
	// (_historial) que la escribió: antes de Aplicar/presentar se guarda el estado de la pila y, si «atrás»
	// revierte un paso, se poda hasta LA MARCA DEL PASO EN QUE SE ATERRIZÓ (el cruzado hacia atrás también se
	// re-presenta desde cero al reentrar en el bucle). MarcarCache/PodarCache quedan intactos: misma técnica,
	// línea base arbitraria. El registro [058] es diagnóstico puro.
	internal struct HuellaDiario
	{
		public bool Valida;      // false = no había partida en pantalla al marcarla → PodarHuella no poda nada
		public int Ronda;       // RoundCount de la ronda al marcar (si cambia durante el recorrido, no se poda) — sin inicializador: C# 7.3 exige constructor explícito para eso (CS8983); Valida=false cubre el caso inválido
		public int EntradasBase; // pila de quests de ESA ronda al marcar (solo entradas Standard — política [056])
	}

	internal static HuellaDiario MarcarHuella()
	{
		HuellaDiario huella = default(HuellaDiario);
		try
		{
			GameController controller = SingletonBehaviour<GameController>.Instance;
			MasterMessageCache cache = SingletonBehaviour<GameData>.Instance?.Data?.MessageCache;
			if (controller == null || cache == null)
			{
				return huella; // sin partida en pantalla: marca inválida, no se podará nada
			}
			huella.Ronda = controller.RoundCount;
			if (cache.GetRounds().TryGetValue(huella.Ronda, out Stack<QuestLogEntry> pila))
			{
				huella.EntradasBase = pila.Count;
			}
			huella.Valida = true; // si la ronda no tiene pila todavía, EntradasBase=0 es correcto (pila vacía)
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[058] no pude marcar el diario antes de un paso: " + ex.Message);
		}
		return huella;
	}

	internal static void PodarHuella(HuellaDiario huella, string que)
	{
		if (!huella.Valida)
		{
			Bootstrap.Log("[058] «atrás» sin línea base del diario (sin partida en pantalla?): no se poda");
			return;
		}
		try
		{
			int rondaActual = SingletonBehaviour<GameController>.Instance?.RoundCount ?? -1;
			if (rondaActual != huella.Ronda)
			{
				Bootstrap.Log($"[058] la ronda cambió {huella.Ronda} → {rondaActual} durante el recorrido del diario: no se poda");
				return; // política PodarCache [056]: si cambió la ronda, la pila de la marca ya no es comparable
			}
			MasterMessageCache cache = SingletonBehaviour<GameData>.Instance?.Data?.MessageCache;
			if (cache == null || !cache.GetRounds().TryGetValue(huella.Ronda, out Stack<QuestLogEntry> pila))
			{
				return;
			}
			int exceso = pila.Count - huella.EntradasBase;
			if (exceso <= 0)
			{
				return; // el paso no dejó nada escrito en el diario: nada que borrar (entrada vieja ya podada antes)
			}
			QuestLogEntry[] tope = pila.ToArray();
			for (int i = 0; i < exceso && i < tope.Length; i++)
			{
				if (tope[i].EntryType != QuestEntryType.Standard)
				{
					Bootstrap.Log($"[058] «atrás» de {que} incluye una entrada {tope[i].EntryType} en la marca: no se poda (política [056])");
					return; // solo se puedan entradas Standard, como PodarCache
				}
			}
			for (int i = 0; i < exceso; i++)
			{
				cache.UndoLastMessage();
			}
			Bootstrap.Log($"[058] «atrás» de {que}: podadas {exceso} entrada(s) del diario, quedan {pila.Count - huella.EntradasBase} sobre la marca");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("[058] no pude podar el diario en «atrás»: " + ex.Message);
		}
	}

	public static void OlvidarGrupos()
	{
		GrupoDe.Clear();
		EntradaDe.Clear();
		Nuestros.Clear();
		_modeloDe.Clear();
	}

	internal static void BloquearSala(string grupo)
	{
		if (_mapa != null && !string.IsNullOrEmpty(grupo))
		{
			Bloquear(_mapa, grupo);
		}
	}

	private static void Bloquear(Dmap m, string soloSala = null)
	{
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		List<int[]> list = m.Tablero?.Bloqueadas;
		if (list == null || list.Count == 0)
		{
			return;
		}
		try
		{
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			foreach (int[] c in list)
			{
				if (c == null || c.Length < 2 || (soloSala != null && (!Tablero.GrupoDeCasilla.TryGetValue((c[0], c[1]), out var value) || value != soloSala)))
				{
					continue;
				}
				foreach (Vector3Int item in instance.AllGameGridCoords.Keys.Where((Vector3Int k) => k.x == c[0] && k.z == -c[1]).ToList())
				{
					Vector3Int current = item;
					instance.AddDynamicBlockingPosition(new Vector3((float)current.x, (float)current.y, (float)current.z));
				}
			}
			Bootstrap.Log($"bloqueadas {list.Count} casillas del mapa");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo bloquear casillas: " + ex.Message);
		}
	}

	private static void RefrescarDeclarables()
	{
		Declarables.Clear();
		if (_mapa == null)
		{
			return;
		}
		foreach (Dmap.Trigger item in _mapa.Triggers ?? new List<Dmap.Trigger>())
		{
			string text = item.Evento?.Id;
			if (text != null && DE_MESA.TryGetValue(text, out var value) && !Gastado(item))
			{
				Declarables.Add(new Declarable
				{
					Etiqueta = Textos.T(value),
					Trigger = item
				});
			}
		}
		foreach (Dmap.Objetivo item2 in _mapa.Guion?.Derrota ?? new List<Dmap.Objetivo>())
		{
			if (DERROTA_DE_MESA.Contains(item2.Id))
			{
				Declarables.Add(new Declarable
				{
					Etiqueta = Textos.T("derrota_" + item2.Id),
					EsDerrota = true
				});
			}
		}
		if (_objetivo != null && Anunciado(_objetivo) && !ObjetivosAuto.LoJuzgaElMod(_objetivo.Id))
		{
			Declarables.Add(new Declarable
			{
				Etiqueta = Textos.T("objetivo_cumplido", TextoDe(_objetivo)),
				EsObjetivo = true
			});
		}
		for (int i = 0; i < _opcionales.Count; i++)
		{
			if (!_opcionalesHechos.Contains(i) && !ObjetivosAuto.LoJuzgaElMod(_opcionales[i].Id) && Anunciado(_opcionales[i]))
			{
				Declarables.Add(new Declarable
				{
					Etiqueta = Textos.T("opcional_cumplido", TextoDe(_opcionales[i])),
					Opcional = i
				});
			}
		}
	}

	private static void PuntosDeInteres(Dmap m)
	{
		foreach (Dmap.Trigger item in m.Triggers ?? new List<Dmap.Trigger>())
		{
			string text = item.Evento?.Id;
			if (text != null && DE_POSICION.Contains(text))
			{
				int[] array = CasillaDelEvento(item.Evento);
				if (array == null)
				{
					Bootstrap.Log("«" + (item.Nombre ?? item.Id) + "» espera a los héroes pero no dice dónde; no puedo poner la ficha");
				}
				else
				{
					Objetos.PuntoDeInteres(array, item.Nombre ?? Textos.T("obj_sighttoken"), item);
				}
			}
		}
	}

	private static int[] CasillaDelEvento(Dmap.Evento e)
	{
		List<int> list = Lista(e?.Params, "cell");
		if (list != null && list.Count >= 2)
		{
			return new int[2]
			{
				list[0],
				list[1]
			};
		}
		List<int> list2 = Lista(e?.Params, "area");
		if (list2 != null && list2.Count >= 4)
		{
			return new int[2]
			{
				(list2[0] + list2[2]) / 2,
				(list2[1] + list2[3]) / 2
			};
		}
		return null;
	}

	private static void PreguntarDeMesa(int ronda)
	{
		if (!_preguntando && ronda >= 1 && ronda != _rondaPreguntada && Declarables.Count != 0)
		{
			_rondaPreguntada = ronda;
			PreguntarDesde(ronda, 0);
		}
	}

	public static void DeclararAhora()
	{
		if (_enMarcha && !_preguntando)
		{
			RefrescarDeclarables();
			if (Declarables.Count == 0)
			{
				Conversacion.Aviso(Textos.T("nada_que_declarar"), null);
				return;
			}
			Bootstrap.Log("el jugador pide declarar algo de la mesa (F6)");
			PreguntarDesde(Math.Max(0, _rondaAnterior), 0);
		}
	}

	private static void PreguntarDesde(int ronda, int desde)
	{
		List<Declarable> list = Declarables.OrderBy((Declarable x) => (!x.EsObjetivo) ? ((x.Opcional >= 0) ? 1 : ((!x.EsDerrota) ? 2 : 3)) : 0).ToList();
		if (desde >= list.Count)
		{
			return;
		}
		List<Declarable> list2 = list.Skip(desde).ToList();
		bool flag = list2.Count > 4;
		if (flag)
		{
			list2 = list2.Take(3).ToList();
		}
		_pendientes.Clear();
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "mesa_" + ronda + "_" + desde,
			Tipo = "choice",
			Texto = Textos.T("ha_pasado"),
			Opciones = new List<Dcamp.Opcion>()
		};
		List<Declarable> list3 = list2.Take(4).ToList();
		foreach (Declarable item in list3)
		{
			dialogo.Opciones.Add(new Dcamp.Opcion
			{
				Texto = Etiquetar(item)
			});
		}
		if (flag)
		{
			dialogo.Opciones.Add(new Dcamp.Opcion
			{
				Texto = Textos.T("otra_cosa"),
				Entonces = new List<Dcamp.Accion>
				{
					new Dcamp.Accion
					{
						Que = "declararMesa",
						N = 1000 + desde + 3
					}
				}
			});
		}
		dialogo.Opciones.Add(new Dcamp.Opcion
		{
			Texto = Textos.T("nada_de_eso")
		});
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", dialogo.Texto);
		for (int num = 0; num < dialogo.Opciones.Count; num++)
		{
			Terminos.Clave($"DLG_{dialogo.Id}_OPT{num}", dialogo.Opciones[num].Texto);
		}
		Terminos.Confirmar();
		for (int num2 = 0; num2 < list3.Count; num2++)
		{
			Declarable value = list3[num2];
			dialogo.Opciones[num2].Entonces = new List<Dcamp.Accion>
			{
				new Dcamp.Accion
				{
					Que = "declararMesa",
					N = num2
				}
			};
			_pendientes[num2] = value;
		}
		_preguntando = true;
		if (!Conversacion.Mostrar(null, dialogo, () =>
		{
			_preguntando = false;
		}))
		{
			_preguntando = false;
		}
	}

	private static string Etiquetar(Declarable d)
	{
		if (d.EsDerrota)
		{
			return Textos.T("marca_derrota") + " · " + d.Etiqueta;
		}
		if (d.EsObjetivo)
		{
			return Textos.T("marca_objetivo") + " · " + d.Etiqueta;
		}
		if (d.Opcional >= 0)
		{
			return Textos.T("marca_opcional") + " · " + d.Etiqueta;
		}
		return d.Etiqueta;
	}

	public static void DeclararMesa(int n)
	{
		_preguntando = false;
		Declarable value;
		if (n >= 1000)
		{
			PreguntarDesde(_rondaPreguntada, n - 1000);
		}
		else if (_pendientes.TryGetValue(n, out value))
		{
			if (value.EsDerrota || value.EsObjetivo)
			{
				Confirmar(value);
			}
			else
			{
				Declarar(value);
			}
		}
	}

	private static void Confirmar(Declarable d)
	{
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "conf_" + Math.Abs(d.Etiqueta.GetHashCode()),
			Tipo = "choice",
			Texto = Textos.T(d.EsDerrota ? "confirmar_derrota" : "confirmar_objetivo") + "\n\n" + d.Etiqueta,
			Opciones = new List<Dcamp.Opcion>
			{
				new Dcamp.Opcion
				{
					Texto = Textos.T("si_seguro"),
					Entonces = new List<Dcamp.Accion>
					{
						new Dcamp.Accion
						{
							Que = "confirmarMesa",
							N = 1
						}
					}
				},
				new Dcamp.Opcion
				{
					Texto = Textos.T("no_volver")
				}
			}
		};
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", dialogo.Texto);
		for (int i = 0; i < dialogo.Opciones.Count; i++)
		{
			Terminos.Clave($"DLG_{dialogo.Id}_OPT{i}", dialogo.Opciones[i].Texto);
		}
		Terminos.Confirmar();
		_porConfirmar = d;
		_preguntando = true;
		if (!Conversacion.Mostrar(null, dialogo, () =>
		{
			_preguntando = false;
		}))
		{
			_preguntando = false;
			_porConfirmar = null;
		}
	}

	public static void ConfirmarMesa()
	{
		_preguntando = false;
		Declarable porConfirmar = _porConfirmar;
		_porConfirmar = null;
		if (porConfirmar != null)
		{
			Declarar(porConfirmar);
		}
	}

	public static void Declarar(Declarable d)
	{
		if (d != null)
		{
			if (d.Opcional >= 0)
			{
				ApuntarOpcional(d.Opcional);
				RefrescarDeclarables();
			}
			else if (d.EsObjetivo)
			{
				Bootstrap.Log("el jugador da el objetivo por cumplido");
				Avanzar();
			}
			else if (d.EsDerrota)
			{
				Bootstrap.Log("el jugador declara una condición de derrota");
				Completar(victoria: false);
			}
			else if (d.Trigger != null)
			{
				Bootstrap.Log("el jugador declara: " + (d.Trigger.Nombre ?? d.Trigger.Id));
				Ejecutar(d.Trigger);
				RefrescarDeclarables();
			}
		}
	}

	public static void Interactuado(int indice, string tipo)
	{
		Interactuado(indice, tipo, abierto: true);
	}

	public static void Interactuado(int indice, string tipo, bool abierto)
	{
		Disparar("interacted", ("interactable", indice));
		if (abierto)
		{
			switch ((tipo ?? "").ToLowerInvariant())
			{
			case "chest":
			case "vault":
				Disparar("chestOpened", ("interactable", indice));
				break;
			case "door":
			case "gate":
				Disparar("doorOpened", ("interactable", indice));
				break;
			}
			ComprobarObjetoUsado(indice);
		}
	}

	// v0.1.14C.059: ¿existe algún trigger vivo de este mapa ligado a esta interacción? Las puertas/cajas que vienen
	// del mapa no llevan `Trigger` directo (`p.Trigger == null`): su efecto sale por `Interactuado` con los eventos
	// «interacted»/«doorOpened»/«chestOpened». Hasta ahora `Objetos.Usar` no podía saber que la pieza tenía efecto
	// guionizado — nunca abría acción y «Atrás» no deshacía el uso (undo-test.dmap, run3-058). Misma semántica que
	// el despacho real: solo cuentan los triggers que coinciden con el evento y pasan por `Casa` (vía `Triggers`,
	// que ya excluye disparados/apagados). Se usa además para rearmar `_disparados` al deshacer.
	internal static bool TieneTriggerParaEvento(int indice, string tipo)
	{
		if (_mapa == null) { return false; }
		List<string> eventos = new List<string> { "interacted" };
		switch ((tipo ?? "").ToLowerInvariant())
		{
			case "door":
			case "gate":
				eventos.Add("doorOpened");
				break;
			case "chest":
			case "vault":
				eventos.Add("chestOpened");
				break;
		}
		(string clave, object valor)[] datos = new (string clave, object valor)[1] { ("interactable", indice) };
		foreach (string evento in eventos)
		{
			foreach (Dmap.Trigger t in Triggers(evento).ToList())
			{
				if (Casa(t, datos)) { return true; }
			}
		}
		return false;
	}

	private static IEnumerable<Dmap.Trigger> Triggers(string evento)
	{
		return (_mapa?.Triggers ?? new List<Dmap.Trigger>()).Where((Dmap.Trigger t) => t.Evento?.Id == evento && !Gastado(t));
	}

	private static bool Gastado(Dmap.Trigger t)
	{
		if (!_apagados.Contains(t.Id))
		{
			if (t.UnaVez)
			{
				return _disparados.Contains(t.Id);
			}
			return false;
		}
		return true;
	}

	private static void Disparar(string evento, params (string clave, object valor)[] datos)
	{
		foreach (Dmap.Trigger item in Triggers(evento).ToList())
		{
			if (Casa(item, datos))
			{
				Ejecutar(item);
			}
		}
	}

	private static bool Casa(Dmap.Trigger t, (string clave, object valor)[] datos)
	{
		Dictionary<string, object> dictionary = t.Evento?.Params;
		if (dictionary == null)
		{
			return true;
		}
		for (int i = 0; i < datos.Length; i++)
		{
			var (key, obj) = datos[i];
			if (dictionary.ContainsKey(key))
			{
				string text = dictionary[key]?.ToString();
				if (!string.IsNullOrEmpty(text) && !string.Equals(text, obj?.ToString(), StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
			}
		}
		if (t.Evento?.Id == "choiceMade" && dictionary.TryGetValue("interactable", out var value) && value != null && value.ToString().Length > 0 && !datos.Any(((string clave, object valor) d) => d.clave == "interactable"))
		{
			return false;
		}
		return true;
	}

	public static void ObjetivoCumplido()
	{
		Disparar("objectiveComplete");
	}

	public static void ObjetivoEmpieza()
	{
		if (_empezandoObjetivo)
		{
			Bootstrap.Log("«objectiveStart» dentro de otro: no se repite");
			return;
		}
		_empezandoObjetivo = true;
		_objetivoEmpezo = true;
		try
		{
			Disparar("objectiveStart");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("objectiveStart: " + ex.Message);
		}
		finally
		{
			_empezandoObjetivo = false;
		}
	}

	private static IEnumerable<SerializedEnemy> EnemigosVivos(string id, string grupo)
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val?.Enemies == null)
		{
			yield break;
		}
		foreach (SerializedEnemy enemy in val.Enemies)
		{
			if (enemy == null)
			{
				continue;
			}
			if (!string.IsNullOrEmpty(id))
			{
				EnemyModel model = enemy.Model;
				if (((model != null) ? ((ModelBase)model).Id : null) != id)
				{
					continue;
				}
			}
			if (string.IsNullOrEmpty(grupo) || (GrupoDe.TryGetValue(enemy.GUID, out var value) && !(value != grupo)))
			{
				yield return enemy;
			}
		}
	}

	private static bool TieneEstado(SerializedEnemy e, string estado)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(estado))
		{
			return false;
		}
		if (!Enum.TryParse<SerializedEnemy.BoolFields>("Is" + estado, true, out SerializedEnemy.BoolFields result) && !Enum.TryParse<SerializedEnemy.BoolFields>(estado, true, out result))
		{
			return false;
		}
		return SerializedEnemy.GetBoolField(e, result);
	}

	private static bool HayFuego(List<int> zona = null)
	{
		try
		{
			if ((UnityEngine.Object)(object)SingletonBehaviour<GameSceneController>.Instance == (UnityEngine.Object)null)
			{
				return false;
			}
			IEnumerable<GameVisibility> source = from v in UnityEngine.Object.FindObjectsOfType<GameVisibility>()
				where (UnityEngine.Object)(object)v != (UnityEngine.Object)null && v.IsOnFire
				select v;
			if (zona == null || zona.Count < 4)
			{
				return source.Any();
			}
			return source.Any((GameVisibility v) =>
			{
				//IL_0050: Unknown result type (might be due to invalid IL or missing references)
				GameTile component = ((Component)v).GetComponent<GameTile>();
				return (component?.LocalGridCoords != null && component.LocalGridCoords.Length != 0) ? component.LocalGridCoords.Any((GameGridCoordinates g) =>
				{
					//IL_0010: Unknown result type (might be due to invalid IL or missing references)
					return (UnityEngine.Object)(object)g != (UnityEngine.Object)null && Dentro(((Component)g).transform.position);
				}) : Dentro(((Component)v).transform.position);
			});
		}
		catch
		{
			return false;
		}
		bool Dentro(Vector3 w)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			int num = Mathf.RoundToInt(w.x);
			int num2 = -Mathf.RoundToInt(w.z);
			if (num >= zona[0] && num <= zona[2] && num2 >= zona[1])
			{
				return num2 <= zona[3];
			}
			return false;
		}
	}

	public static void Eligio(int n, string ficha = null)
	{
		Bootstrap.Log($"el jugador elige la opción {n}");
		_vars["ultimaEleccion"] = n;
		if (!string.IsNullOrEmpty(ficha))
		{
			AccionesMapa.Pregunta pregunta = AccionesMapa.Tomar(ficha);
			if (pregunta != null)
			{
				try
				{
					pregunta.AlResponder?.Invoke(n);
				}
				catch (Exception ex)
				{
					Bootstrap.Log("al responder: " + ex.Message);
				}
				if (!string.IsNullOrEmpty(pregunta.Variable))
				{
					_vars[pregunta.Variable] = ((n == 0) ? 1 : 0);
					Contexto contexto = pregunta.Corrida?.Contexto;
					if (contexto != null)
					{
						if (!contexto.Variables.Contains(pregunta.Variable))
						{
							contexto.Variables.Add(pregunta.Variable);
						}
					}
					else
					{
						VariableCambiada(pregunta.Variable);
					}
				}
				AccionesMapa.Responder(pregunta, n);
				if (pregunta.Objeto >= 0)
				{
					Disparar("choiceMade", ("option", n), ("interactable", pregunta.Objeto));
				}
				else
				{
					Disparar("choiceMade", ("option", n));
				}
				return;
			}
		}
		if (!string.IsNullOrEmpty(VariableDeLaPregunta))
		{
			string variableDeLaPregunta = VariableDeLaPregunta;
			VariableDeLaPregunta = null;
			_vars[variableDeLaPregunta] = ((n == 0) ? 1 : 0);
			VariableCambiada(variableDeLaPregunta);
		}
		if (ObjetoDeLaPregunta >= 0)
		{
			Disparar("choiceMade", ("option", n), ("interactable", ObjetoDeLaPregunta));
		}
		else
		{
			Disparar("choiceMade", ("option", n));
		}
	}

	public static void Encender(string id, bool encendido)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		Dmap.Trigger trigger = TriggerPorId(id);
		if (trigger == null)
		{
			Bootstrap.Log("«" + (encendido ? "enable" : "disable") + "Trigger»: no existe el trigger «" + id + "»");
			return;
		}
		id = trigger.Id ?? id;
		if (encendido)
		{
			_apagados.Remove(id);
			_disparados.Remove(id);
			_niveles.RemoveWhere((string k) => k == id || k.StartsWith(id + "|"));
		}
		else
		{
			_apagados.Add(id);
		}
		Bootstrap.Log("trigger «" + (trigger.Nombre ?? id) + "» " + (encendido ? "encendido" : "apagado"));
		RefrescarDeclarables();
	}

	// v0.1.14C.042: «back» dobló la revelación de una sala; los triggers «una vez» que la
	// disparaban no deben quedar gastados, o al reabrir la puerta la sala nunca volvería a salir.
	public static void RearmarRevelacionesDelGrupo(string grupo)
	{
		if (_mapa == null || string.IsNullOrEmpty(grupo))
		{
			return;
		}
		bool algo = false;
		foreach (Dmap.Trigger t in _mapa.Triggers ?? new List<Dmap.Trigger>())
		{
			string id = (t != null) ? (t.Id ?? "") : "";
			if (string.IsNullOrEmpty(id) || !_disparados.Contains(id))
			{
				continue; // solo se rearma lo que de verdad quedó gastado por dispararse
			}
			bool toca = false;
			foreach (Dmap.Accion a in AccionesMapa.TodasLasAcciones(t))
			{
				if ((a.Id == "revealTiles" || a.Id == "revealRoom") && string.Equals(Guion.Texto(a.Params, "group"), grupo, StringComparison.OrdinalIgnoreCase))
				{
					toca = true;
					break;
				}
			}
			if (toca)
			{
				_disparados.Remove(id);
				_niveles.RemoveWhere((string k) => k == id || k.StartsWith(id + "|"));
				// _apagados no se toca: si alguien apagó el trigger a propósito, sigue apagado
				Bootstrap.Log("trigger «" + (t.Nombre ?? id) + "» rearmado: su revelación se dobló con «back»");
				algo = true;
			}
		}
		if (algo)
		{
			RefrescarDeclarables();
		}
	}

	public static void Disparar(Dmap.Trigger t)
	{
		if (t != null && Gastado(t))
		{
			// v0.1.14C.073: diagnóstico pedido por el informe «el 2º interactúo no coloca la loseta» — ahora el motivo
			// exacto del bloqueo queda en el log, en vez de un rechazo silencioso imposible de interpretar.
			Bootstrap.Log("trigger «" + (t.Nombre ?? t.Id) + "» no se dispara: " + (_apagados.Contains(t.Id) ? "está apagado por guion" : "sigue gastado en _disparados («Atrás» no lo rearmó o su disparo nunca se registró en la acción)"));
		}
		else if (t != null)
		{
			Ejecutar(t);
			RefrescarDeclarables();
		}
	}

	private static void Nivel(Dmap.Trigger t, bool vale, string de = null)
	{
		string item = t.Id + ((de == null) ? "" : ("|" + de));
		if (!vale)
		{
			_niveles.Remove(item);
		}
		else if (!_niveles.Contains(item))
		{
			int ejecuciones = _ejecuciones;
			Ejecutar(t);
			if (_ejecuciones != ejecuciones)
			{
				_niveles.Add(item);
			}
		}
	}

	private static Contexto Ejecutar(Dmap.Trigger t)
	{
		if (Gastado(t))
		{
			return null;
		}
		if (_ejecutando.Contains(t.Id ?? ""))
		{
			Bootstrap.Log("trigger «" + (t.Nombre ?? t.Id) + "» se llama a sí mismo; se ignora");
			return null;
		}
		if (!CondicionesOk(t))
		{
			if (t.SiNo != null && t.SiNo.Count > 0)
			{
				Bootstrap.Log("trigger «" + (t.Nombre ?? t.Id) + "»: no se cumple el requisito; corre el «si no»");
				Contexto contexto = ContextoDe(t, avisar: false);
				AccionesMapa.Empezar(_mapa, t.SiNo, _vars, contexto);
				return contexto;
			}
			return null;
		}
		_disparados.Add(t.Id);
		Enemigos.LimpiarDisparo(t.Id); // v0.1.14C.067: disparo legítimo nuevo — borra la anulación que dejara un «Atrás» anterior (si la sala sigue plegada, el pop guardado decide).
		if (_accionActual != null) { _accionActual.Disparadas.Add(t.Id); } // v0.1.14C.059: para rearmar al deshacer la acción viva.
		_ejecuciones++;
		Bootstrap.Log("trigger «" + (t.Nombre ?? t.Id) + "» (" + t.Evento?.Id + ")");
		Contexto contexto2 = ContextoDe(t, avisar: true);
		Arrancar(contexto2);
		return contexto2;
	}

	internal static bool LlevaObjeto(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}
		if (Var("item-" + id) > 0)
		{
			return true;
		}
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			object obj;
			if (instance == null)
			{
				obj = null;
			}
			else
			{
				SerializedGame data = instance.Data;
				obj = ((data != null) ? data.GetItem(id) : null);
			}
			return obj != null;
		}
		catch
		{
			return false;
		}
	}

	private static void Arrancar(Contexto c)
	{
		string text = c.T?.Id ?? "";
		if (_enCurso.TryGetValue(text, out var value))
		{
			value.Enqueue(c);
			Bootstrap.Log("trigger «" + (c.T?.Nombre ?? text) + "» en cola: el anterior aún no ha terminado");
		}
		else
		{
			_enCurso[text] = new Queue<Contexto>();
			c.EnCola = true;
			AccionesMapa.Empezar(_mapa, c.T?.Acciones, _vars, c);
		}
	}

	private static void Siguiente(Contexto c)
	{
		if (c == null || !c.EnCola)
		{
			return;
		}
		string text = c.T?.Id ?? "";
		if (_enCurso.TryGetValue(text, out var value))
		{
			if (value.Count == 0 || !_enMarcha)
			{
				_enCurso.Remove(text);
				return;
			}
			Contexto contexto = value.Dequeue();
			contexto.EnCola = true;
			Bootstrap.Log("trigger «" + (contexto.T?.Nombre ?? text) + "» (le tocaba en la cola)");
			AccionesMapa.Empezar(_mapa, contexto.T?.Acciones, _vars, contexto);
		}
	}

	private static Contexto ContextoDe(Dmap.Trigger t, bool avisar)
	{
		return new Contexto
		{
			T = t,
			Objeto = ((t.Evento?.Params != null && t.Evento.Params.ContainsKey("interactable")) ? Entero(t.Evento.Params, "interactable", -1) : (-1)),
			EnAvance = _avanzando,
			AvisarAlFinal = avisar
		};
	}

	internal static bool Tramo(Contexto c, Func<bool> cuerpo)
	{
		if (c == null)
		{
			return cuerpo();
		}
		string item = c.T?.Id ?? "";
		int objetoPreguntando = ObjetoPreguntando;
		bool avanzando = _avanzando;
		ObjetoPreguntando = c.Objeto;
		if (c.EnAvance)
		{
			_avanzando = true;
		}
		bool flag = _ejecutando.Count == 0;
		bool flag2 = _ejecutando.Add(item);
		bool flag3 = true;
		try
		{
			flag3 = cuerpo();
			if (flag3 && c.AvisarAlFinal && _enMarcha)
			{
				Disparar("afterTrigger", ("trigger", c.T?.Id));
			}
		}
		finally
		{
			ObjetoPreguntando = objetoPreguntando;
			_avanzando = avanzando;
			if (flag2)
			{
				_ejecutando.Remove(item);
			}
		}
		if (!flag3 & flag)
		{
			c.Variables.AddRange(_variablesCambiadas);
			_variablesCambiadas.Clear();
		}
		if (flag3 && c.Variables.Count > 0)
		{
			foreach (string variable in c.Variables)
			{
				if (!_variablesCambiadas.Contains(variable))
				{
					_variablesCambiadas.Add(variable);
				}
			}
			c.Variables.Clear();
		}
		SoltarVariables();
		if (flag3)
		{
			c.Terminado = true;
			Siguiente(c);
			Action alTerminar = c.AlTerminar;
			c.AlTerminar = null;
			alTerminar?.Invoke();
		}
		return flag3;
	}

	internal static void Abandonar(Contexto c)
	{
		if (c != null)
		{
			c.Variables.Clear();
			if (c.EnCola)
			{
				_enCurso.Remove(c.T?.Id ?? "");
			}
		}
	}

	internal static Dmap.Trigger TriggerPorId(string id)
	{
		object obj;
		if (!string.IsNullOrEmpty(id))
		{
			obj = (_mapa?.Triggers ?? new List<Dmap.Trigger>()).FirstOrDefault((Dmap.Trigger t) => t.Id == id);
			if (obj == null)
			{
				obj = _mapa?.Triggers?.FirstOrDefault((Dmap.Trigger t) => t.Nombre == id);
				if (obj == null)
				{
					obj = _mapa?.Triggers?.FirstOrDefault((Dmap.Trigger t) => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
					if (obj == null)
					{
						return _mapa?.Triggers?.FirstOrDefault((Dmap.Trigger t) => string.Equals(t.Nombre, id, StringComparison.OrdinalIgnoreCase));
					}
				}
			}
		}
		else
		{
			obj = null;
		}
		return (Dmap.Trigger)obj;
	}

	internal static Dmap.Trigger TriggerQueRevela(string grupo)
	{
		return (_mapa?.Triggers ?? new List<Dmap.Trigger>()).FirstOrDefault((Dmap.Trigger t) => AccionesMapa.TodasLasAcciones(t).Any((Dmap.Accion a) => a != null && (a.Id == "revealTiles" || a.Id == "revealRoom") && Texto(a.Params, "group") == grupo));
	}

	internal static bool RevelaSinRama(Dmap.Trigger t, string grupo)
	{
		return (t?.Acciones ?? new List<Dmap.Accion>()).Any((Dmap.Accion a) => a != null && (a.Id == "revealTiles" || a.Id == "revealRoom") && Texto(a.Params, "group") == grupo);
	}

	internal static void Forzar(Dmap.Trigger t)
	{
		if (t != null && _enMarcha)
		{
			_disparados.Add(t.Id);
			Bootstrap.Log("trigger «" + (t.Nombre ?? t.Id) + "» forzado por el modo de prueba");
			Arrancar(ContextoDe(t, avisar: true));
			RefrescarDeclarables();
		}
	}

	public static void Lanzar(string id)
	{
		LanzarYEsperar(id, null, null);
	}

	internal static bool LanzarYEsperar(string id, Contexto padre, Action seguir)
	{
		Dmap.Trigger trigger = TriggerPorId(id);
		if (trigger == null)
		{
			Bootstrap.Log("«runTrigger»: no existe el trigger «" + id + "»");
			return true;
		}
		for (Contexto contexto = padre; contexto != null; contexto = contexto.Padre)
		{
			if (contexto.T?.Id == trigger.Id)
			{
				Bootstrap.Log("«runTrigger»: «" + (trigger.Nombre ?? trigger.Id) + "» ya está esperando en esta cadena; no se vuelve a lanzar");
				return true;
			}
		}
		Contexto contexto2 = Ejecutar(trigger);
		if (contexto2 != null)
		{
			contexto2.Padre = padre;
		}
		RefrescarDeclarables();
		if (contexto2 == null || contexto2.Terminado || seguir == null)
		{
			return true;
		}
		contexto2.AlTerminar = seguir;
		Bootstrap.Log("  «" + (trigger.Nombre ?? trigger.Id) + "» sigue en marcha: el que lo lanzó espera");
		return false;
	}

	public static void VariableCambiada(string v)
	{
		if (!string.IsNullOrEmpty(v) && _enMarcha)
		{
			if (!_variablesCambiadas.Contains(v))
			{
				_variablesCambiadas.Add(v);
			}
			if (_ejecutando.Count == 0)
			{
				SoltarVariables();
			}
		}
	}

	private static void SoltarVariables()
	{
		if (_ejecutando.Count > 0)
		{
			return;
		}
		for (int i = 0; i < 20; i++)
		{
			if (_variablesCambiadas.Count <= 0)
			{
				break;
			}
			List<string> list = _variablesCambiadas.ToList();
			_variablesCambiadas.Clear();
			foreach (string item in list)
			{
				Disparar("varChanged", ("var", item));
			}
		}
		_variablesCambiadas.Clear();
	}

	public static void EmpezarCuenta(string id, int cada, int veces)
	{
		if (!string.IsNullOrEmpty(id))
		{
			cada = Math.Max(1, cada);
			_cuentas.RemoveAll((Cuenta c) => c.Id == id);
			int num = Math.Max(0, _rondaAnterior);
			_cuentas.Add(new Cuenta
			{
				Id = id,
				Cada = cada,
				Quedan = Math.Max(0, veces),
				Proxima = num + cada
			});
			Bootstrap.Log($"cuenta «{id}»: cada {cada} ronda(s)" + ((veces > 0) ? $", {veces} vez/veces" : ", hasta el final") + $"; la próxima, en la ronda {num + cada}");
		}
	}

	public static void PararCuenta(string id)
	{
		_cuentas.RemoveAll((Cuenta c) => c.Id == id);
	}

	private static void Cuentas(int ronda)
	{
		foreach (Cuenta item in _cuentas.Where((Cuenta c) => ronda >= c.Proxima).ToList())
		{
			item.Proxima = ronda + item.Cada;
			if (item.Quedan > 0 && --item.Quedan == 0)
			{
				_cuentas.Remove(item);
			}
			Bootstrap.Log($"cuenta «{item.Id}» en la ronda {ronda}");
			Disparar("roundTimer", ("timer", item.Id));
		}
	}

	private static List<Dmap.Evento> Dentro(Dmap.Evento c)
	{
		try
		{
			if (c?.Params != null && c.Params.TryGetValue("conditions", out var value))
			{
				JArray val = (JArray)((value is JArray) ? value : null);
				if (val != null)
				{
					return ((JToken)val).ToObject<List<Dmap.Evento>>() ?? new List<Dmap.Evento>();
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("condición «" + c?.Id + "» mal escrita: " + ex.Message);
		}
		return new List<Dmap.Evento>();
	}

	private static bool CondicionesOk(Dmap.Trigger t)
	{
		return Todas(t.Condiciones);
	}

	internal static bool Cumplen(List<Dmap.Evento> condiciones)
	{
		return Todas(condiciones);
	}

	private static List<string> Textos_(Dictionary<string, object> p, string clave)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return new List<string>();
		}
		JArray val = (JArray)((value is JArray) ? value : null);
		IEnumerable<string?> source;
		if (val == null)
		{
			IEnumerable<string> enumerable = value.ToString().Split(',');
			source = enumerable;
		}
		else
		{
			source = ((IEnumerable<JToken>)val).Select((JToken x) => ((object)x)?.ToString() ?? "");
		}
		return (from x in source
			select x.Trim() into x
			where x.Length > 0
			select x).ToList();
	}

	private static bool GrupoCaido(string g)
	{
		if (_derrotadosPorGrupo.TryGetValue(g ?? "", out var value) && value > 0 && !EnemigosVivos(null, g).Any())
		{
			return !Enemigos.EsperanDelGrupo(g);
		}
		return false;
	}

	private static bool Todas(List<Dmap.Evento> lista)
	{
		if (lista == null || lista.Count == 0)
		{
			return true;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame datos = ((instance != null) ? instance.Data : null);
		foreach (Dmap.Evento listum in lista)
		{
			if (listum != null)
			{
				bool flag;
				try
				{
					flag = Una(listum, datos);
				}
				catch (Exception ex)
				{
					Bootstrap.Log("la condición «" + listum.Id + "» ha fallado (" + ex.Message + "); se da por no cumplida");
					flag = false;
				}
				if (!flag)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool Una(Dmap.Evento c, SerializedGame datos)
	{
		//IL_0dd7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dec: Unknown result type (might be due to invalid IL or missing references)
		switch (c.Id)
		{
		case "not":
			return !Todas(Dentro(c));
		case "allOf":
			return Todas(Dentro(c));
		case "anyOf":
		{
			List<Dmap.Evento> list = Dentro(c);
			return list.Count == 0 || list.Any((Dmap.Evento x) => Todas(new List<Dmap.Evento> { x }));
		}
		case "varBelow":
			return Var(Texto(c.Params, "var")) < Entero(c.Params, "value", 1);
		case "varNotEquals":
			return Var(Texto(c.Params, "var")) != Entero(c.Params, "value", 1);
		case "varBetween":
		{
			int num = Var(Texto(c.Params, "var"));
			return num >= Entero(c.Params, "min", 0) && num <= Entero(c.Params, "max", 0);
		}
		case "triggerFired":
			return _disparados.Contains(TriggerPorId(Texto(c.Params, "trigger"))?.Id ?? "");
		case "triggerNotFired":
			return !_disparados.Contains(TriggerPorId(Texto(c.Params, "trigger"))?.Id ?? "");
		case "heroCount":
			return (datos?.ActivePlayers?.Count).GetValueOrDefault() == Entero(c.Params, "n", 2);
		case "heroCountAtLeast":
			return (datos?.ActivePlayers?.Count).GetValueOrDefault() >= Entero(c.Params, "n", 2);
		case "enemyCountAtLeast":
			return (datos?.Enemies?.Count).GetValueOrDefault() >= Entero(c.Params, "n", 1);
		case "defeatedAtLeast":
			return _derrotados >= Entero(c.Params, "n", 1);
		case "groupAlive":
			return EnemigosVivos(null, Texto(c.Params, "group")).Any() || Enemigos.EsperanDelGrupo(Texto(c.Params, "group"));
		case "groupDefeated":
		{
			string text = Texto(c.Params, "group") ?? "";
			int value;
			return _derrotadosPorGrupo.TryGetValue(text, out value) && value > 0 && !EnemigosVivos(null, text).Any() && !Enemigos.EsperanDelGrupo(text);
		}
		case "groupsDefeated":
		{
			List<string> list2 = Textos_(c.Params, "groups");
			return list2.Count > 0 && list2.All(GrupoCaido);
		}
		case "goldAtLeast":
			return datos == null || datos.Gold >= Entero(c.Params, "amount", 1);
		case "partyHasItem":
		case "hasItem":
			return LlevaObjeto(Texto(c.Params, "item") ?? Texto(c.Params, "loot"));
		case "objectVisible":
			return Objetos.Visible(Entero(c.Params, "interactable", -1));
		case "roomRevealed":
			return !Tablero.EstaOculta(Texto(c.Params, "group"));
		case "roomHidden":
			return Tablero.EstaOculta(Texto(c.Params, "group"));
		case "campaignVar":
			return (Campana.Estado?.Var(Texto(c.Params, "var")) ?? 0) == Entero(c.Params, "value", 1);
		case "varEquals":
			return Var(Texto(c.Params, "var")) == Entero(c.Params, "value", 0);
		case "varAbove":
			return Var(Texto(c.Params, "var")) > Entero(c.Params, "value", 0);
		case "roundAtLeast":
			return _rondaAnterior >= Entero(c.Params, "round", 1);
		case "roundBefore":
			return _rondaAnterior < Entero(c.Params, "round", 1);
		case "enemyInPlay":
			return EnemigosVivos(Texto(c.Params, "enemy"), Texto(c.Params, "group")).Any();
		case "enemyNotInPlay":
			return !EnemigosVivos(Texto(c.Params, "enemy"), Texto(c.Params, "group")).Any();
		case "enemyCountBelow":
			return (datos?.Enemies?.Count).GetValueOrDefault() < Entero(c.Params, "n", 3);
		case "chance":
			return UnityEngine.Random.Range(0, 100) < Entero(c.Params, "pct", 50);
		case "heroVirtueIs":
			return VirtudDe(Texto(c.Params, "hero")) >= Entero(c.Params, "value", 1);
		case "enemyHasCondition":
		{
			string estado = Texto(c.Params, "condition") ?? "";
			return EnemigosVivos(Texto(c.Params, "enemy"), Texto(c.Params, "group")).Any((SerializedEnemy e) => TieneEstado(e, estado));
		}
		case "enemyHasTrait":
		{
			string rasgo = Texto(c.Params, "trait") ?? "";
			return EnemigosVivos(Texto(c.Params, "enemy"), null).Any((SerializedEnemy e) => TieneRasgo(e, rasgo));
		}
		case "heroHasTrinket":
		{
			string id = Texto(c.Params, "trinket");
			string quien2 = Texto(c.Params, "hero");
			GameData instance2 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val2 = ((instance2 != null) ? instance2.Data : null);
			return val2?.ActivePlayers != null && val2.ActivePlayers.Any((SerializedPlayer h) => h != null && !string.IsNullOrEmpty(h.EquippedTrinketId) && (string.IsNullOrEmpty(quien2) || h.HeroId == quien2) && (string.IsNullOrEmpty(id) || h.EquippedTrinketId == id));
		}
		case "objectiveIs":
			return ObjetivoActual == Entero(c.Params, "n", 1);
		case "objectiveDone":
			return ObjetivoActual > Entero(c.Params, "n", 1);
		case "objectUsed":
			return Objetos.Usado(Entero(c.Params, "interactable", -1));
		case "objectNotUsed":
			return !Objetos.Usado(Entero(c.Params, "interactable", -1));
		case "doorLocked":
			return Objetos.EstaBloqueada(Entero(c.Params, "interactable", -1));
		case "doorUnlocked":
			return !Objetos.EstaBloqueada(Entero(c.Params, "interactable", -1));
		case "difficultyIs":
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			return val != null && val.GameDifficulty == Encuentro.DificultadDe(Texto(c.Params, "difficulty"));
		}
		case "isOnFire":
			return HayFuego(Lista(c.Params, "area"));
		case "heroInArea":
			Bootstrap.Log("«" + c.Id + "» pasa sobre la mesa: se da por cumplida");
			return true;
		case "heroInPlay":
		{
			string quien = Texto(c.Params, "hero");
			return datos?.ActivePlayers?.Any((SerializedPlayer x) =>
			{
				//IL_0024: Unknown result type (might be due to invalid IL or missing references)
				//IL_002a: Invalid comparison between Unknown and I4
				return x != null && (string.IsNullOrEmpty(quien) || x.HeroId == quien) && (int)x.HealthState != 3;
			}) == true;
		}
		default:
			if (_condicionesDesconocidas.Add(c.Id ?? ""))
			{
				Bootstrap.Log("condición «" + c.Id + "» desconocida: no se cumple");
			}
			return false;
		}
	}

	private static bool TieneRasgo(SerializedEnemy e, string rasgo)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		EnemyModel val = ((e != null) ? e.Model : null);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null || string.IsNullOrEmpty(rasgo))
		{
			return false;
		}
		if (Enum.TryParse<EnemyMechanicalTraits>(rasgo, true, out EnemyMechanicalTraits result) && Enum.IsDefined(typeof(EnemyMechanicalTraits), result))
		{
			return val.HasAny(result);
		}
		if (Enum.TryParse<EnemyThemeTraits>(rasgo, true, out EnemyThemeTraits result2) && Enum.IsDefined(typeof(EnemyThemeTraits), result2))
		{
			return val.HasAny(result2);
		}
		Bootstrap.Log("«enemyHasTrait»: el juego no tiene el rasgo «" + rasgo + "»");
		return false;
	}

	internal static bool Anunciado(Dmap.Objetivo o)
	{
		if (o != null && o.Oculto)
		{
			if (!string.IsNullOrEmpty(o.Mision))
			{
				return _anunciadas.Contains(o.Mision);
			}
			return false;
		}
		return true;
	}

	public static void AnunciarMision(string clave)
	{
		if (string.IsNullOrEmpty(clave) || !_anunciadas.Add(clave))
		{
			return;
		}
		Bootstrap.Log("misión anunciada: «" + clave + "»");
		_rondaDelAnuncio[clave] = _rondaAnterior;
		if (!_enMarcha)
		{
			return;
		}
		MostrarObjetivo();
		for (int i = 0; i < _opcionales.Count; i++)
		{
			if (!_opcionalesHechos.Contains(i) && string.Equals(_opcionales[i]?.Mision, clave, StringComparison.OrdinalIgnoreCase) && YaEstaba(_opcionales[i]))
			{
				ApuntarOpcional(i);
			}
		}
		if (_objetivo != null && string.Equals(_objetivo.Mision, clave, StringComparison.OrdinalIgnoreCase) && YaEstaba(_objetivo))
		{
			Bootstrap.Log("  «" + TextoDe(_objetivo) + "» ya estaba hecho al anunciarse");
			Avanzar();
		}
	}

	private static void MisionCumplida(Dmap.Objetivo o)
	{
		if (o == null || string.IsNullOrEmpty(o.Mision))
		{
			return;
		}
		try
		{
			_vars["mission-" + o.Mision] = 1;
			Bootstrap.Log("misión cumplida: «" + o.Mision + "»");
			Disparar("missionComplete", ("mission", o.Mision));
		}
		catch (Exception ex)
		{
			Bootstrap.Log("misión cumplida: " + ex.Message);
		}
	}

	private static void OlvidarMisiones()
	{
		_anunciadas.Clear();
		_rondaDelAnuncio.Clear();
	}

	internal static int LimiteDeRondas(Dmap.Objetivo o)
	{
		int num = Entero(o?.Params, "rounds", 0);
		if (num <= 0 || o == null || !o.Oculto)
		{
			return num;
		}
		if (!_rondaDelAnuncio.TryGetValue(o.Mision ?? "", out var value))
		{
			return num;
		}
		return Math.Max(0, value) + num;
	}

	public static void Objetivo(string texto, bool final)
	{
		if (string.IsNullOrEmpty(texto))
		{
			return;
		}
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (val != null)
			{
				val.CurrentObjectiveData.CurrentObjective = texto;
				val.CurrentObjectiveData.IsFinalObjective = final;
				val.CurrentObjectiveData.Key = null;
				val.CurrentObjectiveData.Arguments = null;
			}
			SingletonBehaviour<UIGame>.Instance.SetObjectiveText(texto, final, (string)null, (List<MessageArgument>)null);
			OlvidarClaveAjena();
			SingletonBehaviour<UIGame>.Instance.SetDirty();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude poner el objetivo: " + ex.Message);
		}
	}

	private static void OlvidarClaveAjena()
	{
		try
		{
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			Type type = ((object)instance).GetType();
			type.GetField("_lastObjectiveKey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(instance, null);
			type.GetField("_LastObjectiveArguments", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(instance, null);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude soltar la clave del objetivo: " + ex.Message);
		}
	}

	public static void VigilarObjetivo()
	{
		if (_objetivo == null && _opcionales.Count == 0)
		{
			return;
		}
		try
		{
			TextMeshProUGUI val = SingletonBehaviour<UIGame>.Instance?.LabelCurrentObjective;
			if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null) && ((Component)val).gameObject.activeInHierarchy)
			{
				string text = (((TMP_Text)val).text ?? "").Trim();
				if (text.Length != 0 && GuionBase.EsClaveEnCrudo(text))
				{
					Bootstrap.Log("el renglón del objetivo lo había pisado «" + text + "»; se repone el nuestro");
					MostrarObjetivo();
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("vigilando el objetivo: " + ex.Message);
		}
	}

	private static void MostrarObjetivo()
	{
		string text = TextoObjetivo();
		if (text == null)
		{
			return;
		}
		try
		{
			Objetivo(text, _primarios.Count == 0 || _cual >= _primarios.Count - 1);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo poner el objetivo: " + ex.Message);
		}
	}

	private static string TextoObjetivo()
	{
		if (_objetivo == null && _opcionales.Count == 0)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (_objetivo != null)
		{
			stringBuilder.Append(Anunciado(_objetivo) ? TextoDe(_objetivo) : Textos.T("mision_por_revelar"));
		}
		for (int i = 0; i < _opcionales.Count; i++)
		{
			if (Anunciado(_opcionales[i]))
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append('\n');
				}
				string value = TextoDe(_opcionales[i]);
				if (_opcionalesHechos.Contains(i))
				{
					stringBuilder.Append("✓ <s>").Append(value).Append("</s>");
				}
				else
				{
					stringBuilder.Append("· ").Append(value);
				}
			}
		}
		return stringBuilder.ToString();
	}

	private static string TextoDe(Dmap.Objetivo o)
	{
		if (o == null)
		{
			return "";
		}
		if (!string.IsNullOrEmpty(o.Texto))
		{
			return o.Texto;
		}
		Bootstrap.Log("el objetivo «" + o.Id + "» no trae texto; se pone el genérico");
		return Textos.T("objetivo_generico");
	}

	private static void ComprobarObjetivo(SerializedGame datos, int enemigosVivos)
	{
		for (int i = 0; i < _opcionales.Count; i++)
		{
			if (!_opcionalesHechos.Contains(i) && Anunciado(_opcionales[i]) && Cumple(_opcionales[i], datos))
			{
				ApuntarOpcional(i);
			}
		}
		if (_objetivo != null && Anunciado(_objetivo) && Cumple(_objetivo, datos))
		{
			Avanzar();
		}
	}

	private static void Avanzar()
	{
		if (_avanzando)
		{
			return;
		}
		_avanzando = true;
		try
		{
			AvanzarUno();
		}
		finally
		{
			_avanzando = false;
		}
	}

	private static int VidaPorCiento(SerializedEnemy e)
	{
		if (e.StartingHealth <= 0)
		{
			if (e.Health <= 0)
			{
				return 0;
			}
			return 100;
		}
		return e.Health * 100 / e.StartingHealth;
	}

	public static void CumplirObjetivo()
	{
		if (_enMarcha)
		{
			if (_avanzando)
			{
				Bootstrap.Log("«completeObjective» dentro de «objetivo cumplido»: se ignora");
				return;
			}
			Bootstrap.Log("el guion da el objetivo por cumplido");
			Avanzar();
		}
	}

	public static void RepintarObjetivo()
	{
		if (_enMarcha && _objetivo != null)
		{
			MostrarObjetivo();
		}
	}

	public static void IrAObjetivo(int n)
	{
		if (_enMarcha)
		{
			if (n < 1 || n > _primarios.Count)
			{
				Bootstrap.Log($"«goToObjective»: el objetivo {n} no existe (hay {_primarios.Count})");
				return;
			}
			_cual = n - 1;
			_objetivo = _primarios[_cual];
			Bootstrap.Log($"el guion salta al objetivo {n}: «{TextoDe(_objetivo)}»");
			MostrarObjetivo();
			ObjetivoEmpieza();
		}
	}

	private static void AvanzarUno()
	{
		for (int i = 0; i <= _primarios.Count; i++)
		{
			Dmap.Objetivo objetivo = _objetivo;
			MisionCumplida(objetivo);
			if (_cual + 1 < _primarios.Count)
			{
				try
				{
					ObjetivoCumplido();
				}
				catch
				{
				}
			}
			_cual++;
			if (_cual >= _primarios.Count)
			{
				Completar(victoria: true);
				return;
			}
			_objetivo = _primarios[_cual];
			Bootstrap.Log($"objetivo {_cual} de {_primarios.Count} cumplido: " + TextoDe(objetivo) + " → ahora «" + TextoDe(_objetivo) + "»");
			MostrarObjetivo();
			ObjetivoEmpieza();
			if (!YaEstaba(_objetivo))
			{
				return;
			}
			Bootstrap.Log("  «" + TextoDe(_objetivo) + "» ya estaba hecho; se pasa al siguiente");
		}
		Completar(victoria: true);
	}

	private static bool YaEstaba(Dmap.Objetivo o)
	{
		if (o == null || !POR_OBJETO.Contains(o.Id) || !Anunciado(o))
		{
			return false;
		}
		if (o.Id == "brew_cauldron" && !string.IsNullOrEmpty(Texto(o.Params, "loot")))
		{
			return false;
		}
		try
		{
			if (o.Params != null && o.Params.ContainsKey("n"))
			{
				GameData instance = SingletonBehaviour<GameData>.Instance;
				return Cumple(o, (instance != null) ? instance.Data : null);
			}
			int num = Entero(o.Params, "interactable", -1);
			if (num < 0)
			{
				return false;
			}
			return Objetos.Usado(num);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("mirando si el objetivo ya estaba: " + ex.Message);
		}
		return false;
	}

	private static void ApuntarOpcional(int i)
	{
		if (i >= 0 && i < _opcionales.Count && _opcionalesHechos.Add(i))
		{
			MisionCumplida(_opcionales[i]);
			string text = TextoDe(_opcionales[i]);
			Bootstrap.Log("objetivo opcional cumplido: " + text);
			MostrarObjetivo();
			Conversacion.Aviso(Textos.T("opcional_cumplido", text), null);
		}
	}

	private static bool Cumple(Dmap.Objetivo objetivo, SerializedGame datos)
	{
		if (objetivo == null)
		{
			return false;
		}
		string text = ObjetivosAuto.Forma(objetivo.Id);
		if (text == null)
		{
			return false;
		}
		Dictionary<string, object> p = objetivo.Params;
		bool flag;
		switch (text)
		{
		case "todos":
		{
			int num = ((objetivo.Id == "defeat_all_before_rounds") ? LimiteDeRondas(objetivo) : 0);
			flag = _vivos.Count == 0 && _derrotados > 0 && !Enemigos.HayEsperando && AccionesMapa.BajasPendientes == 0 && (num <= 0 || _rondaAnterior <= num);
			break;
		}
		case "grupo":
		{
			string text3 = Texto(p, "group");
			flag = !string.IsNullOrEmpty(text3) && _derrotadosPorGrupo.TryGetValue(text3, out var value2) && value2 > 0 && !_vivos.Values.Contains(text3) && !Enemigos.EsperanDelGrupo(text3);
			string jefe = Texto(p, "enemy");
			if (flag && !string.IsNullOrEmpty(jefe))
			{
				flag = CaidosDe(jefe) > 0 && !_modeloDe.Any((KeyValuePair<string, string> kv) => _vivos.ContainsKey(kv.Key) && kv.Value == jefe);
			}
			break;
		}
		case "cuenta":
		{
			string text2 = Texto(p, "group");
			flag = (string.IsNullOrEmpty(text2) ? _derrotados : (_derrotadosPorGrupo.TryGetValue(text2, out var value) ? value : 0)) >= Entero(p, "n", 1);
			break;
		}
		case "mitad":
			flag = _derrotados > 0 && _derrotados >= _vivos.Count + Enemigos.CuantosPorSalir();
			break;
		case "jefe":
		{
			string id = Texto(p, "enemy");
			flag = !string.IsNullOrEmpty(id) && CaidosDe(id) > 0 && !(datos.Enemies?.Any((SerializedEnemy e) => e.ModelId == id) ?? false);
			break;
		}
		case "variable":
			flag = Var(Texto(p, "var")) >= Entero(p, "value", 1);
			break;
		case "salud":
		{
			string id2 = Texto(p, "enemy");
			List<SerializedEnemy> list3 = datos.Enemies?.Where((SerializedEnemy x) => x.ModelId == id2).ToList() ?? new List<SerializedEnemy>();
			int umbral = Entero(p, "hp", 50);
			flag = !string.IsNullOrEmpty(id2) && ((list3.Count == 0) ? (CaidosDe(id2) > 0) : list3.Any((SerializedEnemy e) => VidaPorCiento(e) <= umbral));
			break;
		}
		case "expuesto":
		{
			string text4 = Texto(p, "enemy");
			flag = !string.IsNullOrEmpty(text4) && EnemigosVivos(text4, null).Any((SerializedEnemy e) => TieneEstado(e, "Exposed"));
			break;
		}
		case "tipo_n":
		{
			string tipo3 = (TIPO_DE_OBJETIVO.TryGetValue(objetivo.Id, out var value3) ? value3 : null);
			flag = Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => o.UsadoAlgunaVez && o.Datos?.Tipo == tipo3) >= Entero(p, "n", 1);
			break;
		}
		case "cofres":
		{
			List<Objetos.EnMesa> list2 = Objetos.Puestos.Where((Objetos.EnMesa o) => (o.Datos?.Tipo == "Chest" || o.Datos?.Tipo == "Vault") && (!o.Retirado || o.UsadoAlgunaVez)).ToList();
			flag = list2.Count > 0 && list2.All((Objetos.EnMesa o) => o.UsadoAlgunaVez);
			break;
		}
		case "rondas":
			flag = _rondaAnterior >= Entero(p, "rounds", 8);
			break;
		case "llaves":
		{
			string text5 = Texto(p, "var");
			if (!string.IsNullOrEmpty(text5))
			{
				flag = Var(text5) >= Entero(p, "n", 1);
				break;
			}
			string tipo2 = Texto(p, "type");
			flag = Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => o.UsadoAlgunaVez && (string.IsNullOrEmpty(tipo2) || o.Datos?.Tipo == tipo2)) >= Entero(p, "n", 1);
			break;
		}
		case "apagados":
			flag = Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => o.Datos?.Tipo == "Fire" && o.UsadoAlgunaVez && !o.Retirado && (UnityEngine.Object)(object)o.Vista != (UnityEngine.Object)null && !o.Vista.IsVisible) >= Entero(p, "n", 1);
			break;
		case "objetos_n":
		{
			string tipo = Texto(p, "type");
			flag = Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => o.UsadoAlgunaVez && (string.IsNullOrEmpty(tipo) || o.Datos?.Tipo == tipo)) >= Entero(p, "n", 1);
			break;
		}
		case "contador":
			flag = Var(Texto(p, "var")) >= Entero(p, "n", 1);
			break;
		case "grupos":
		{
			List<string> list = ListaDeTextos(p, "groups");
			flag = list.Count > 0 && list.All((string g) => !_vivos.Values.Contains(g) && !Enemigos.EsperanDelGrupo(g)) && list.Any((string g) => _derrotadosPorGrupo.TryGetValue(g, out var value4) && value4 > 0);
			break;
		}
		case "objeto":
		case "rito":
			return false;
		default:
			return false;
		}
		return flag;
	}

	private static List<string> ListaDeTextos(Dictionary<string, object> p, string clave)
	{
		List<string> list = new List<string>();
		try
		{
			if (p == null || !p.TryGetValue(clave, out var value) || value == null)
			{
				return list;
			}
			JArray val = (JArray)((value is JArray) ? value : null);
			if (val != null)
			{
				list.AddRange(((IEnumerable<JToken>)val).Select((JToken x) => ((object)x)?.ToString()));
			}
			else if (value is IEnumerable enumerable && !(value is string))
			{
				foreach (object item in enumerable)
				{
					list.Add(item?.ToString());
				}
			}
			else
			{
				list.AddRange(value.ToString().Split(','));
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("leyendo la lista «" + clave + "»: " + ex.Message);
		}
		return (from x in list
			select x?.Trim() into x
			where !string.IsNullOrEmpty(x)
			select x).Distinct().ToList();
	}

	private static int CaidosDe(string modelo)
	{
		if (!_derrotadosPorModelo.TryGetValue(modelo ?? "", out var value))
		{
			return 0;
		}
		return value;
	}

	private static void ComprobarObjetoUsado(int indice)
	{
		for (int i = 0; i < _opcionales.Count; i++)
		{
			if (!_opcionalesHechos.Contains(i) && Anunciado(_opcionales[i]) && CierraObjeto(_opcionales[i], indice))
			{
				ApuntarOpcional(i);
			}
		}
		if (Anunciado(_objetivo) && CierraObjeto(_objetivo, indice))
		{
			Avanzar();
		}
	}

	private static bool CierraObjeto(Dmap.Objetivo objetivo, int indice)
	{
		if (objetivo == null || !POR_OBJETO.Contains(objetivo.Id))
		{
			return false;
		}
		if (objetivo.Params != null && objetivo.Params.ContainsKey("n"))
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			return Cumple(objetivo, (instance != null) ? instance.Data : null);
		}
		int num = Entero(objetivo.Params, "interactable", -1);
		if (num >= 0 && num != indice)
		{
			return false;
		}
		if (objetivo.Id == "brew_cauldron")
		{
			string text = Texto(objetivo.Params, "loot");
			if (!string.IsNullOrEmpty(text) && !LlevaObjeto(text))
			{
				Bootstrap.Log("  el caldero se ha usado sin «" + text + "»: no cuenta");
				return false;
			}
		}
		return true;
	}

	public static void Completar(bool victoria)
	{
		if (!_enMarcha)
		{
			return;
		}
		if (victoria)
		{
			try
			{
				ObjetivoCumplido();
			}
			catch
			{
			}
		}
		_enMarcha = false;
		Bootstrap.Log(victoria ? "objetivo cumplido: victoria" : "misión perdida");
		Tablero.Desmontado();
		_cerrarCon = victoria;
		_cerrarDesde = Time.unscaledTime;
		Bootstrap.Log($"  cierre encolado (cola ocupada: {ColaOcupada()})");
	}

	private static void RedDeSeguridad()
	{
		_redDeSeguridad = true;
	}

	private static bool JuegoCierraSolo()
	{
		try
		{
			GameDefaultDialogueTrees obj = (SingletonBehaviour<GameDefaultDialogueTrees>.IsInitialized ? SingletonBehaviour<GameDefaultDialogueTrees>.Instance : null);
			DialogueTreeController val = obj?.EndOfQuestTree;
			DialogueTreeController val2 = obj?.HeroInjuredTree;
			if (((UnityEngine.Object)(object)val != (UnityEngine.Object)null && ((GraphOwner)val).isRunning) || ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null && ((GraphOwner)val2).isRunning))
			{
				return true;
			}
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			ProcessingStack obj2 = ((instance != null) ? instance.ProcessStack : null);
			IProcess val3 = ((obj2 != null) ? obj2.CurrentProcess : null);
			if (val3 != null && ((object)val3 == val || (object)val3 == val2))
			{
				return true;
			}
			UIQuestSummary val4 = SingletonBehaviour<UIGame>.Instance?.QuestSummaryDialog;
			return (UnityEngine.Object)(object)val4 != (UnityEngine.Object)null && ((UIDialogBase)val4).IsVisible;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  (no pude mirar si el juego cierra solo: " + ex.Message + ")");
			return false;
		}
	}

	private static bool ColaOcupada()
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			bool? flag;
			if (instance == null)
			{
				flag = null;
			}
			else
			{
				MessageController messages = instance.Messages;
				flag = ((messages != null) ? new bool?(messages.IsShowingMessage) : ((bool?)null));
			}
			bool? flag2 = flag;
			int result;
			if (flag2 != true)
			{
				bool? flag3;
				if (instance == null)
				{
					flag3 = null;
				}
				else
				{
					StoryMessageController storyMessages = instance.StoryMessages;
					flag3 = ((storyMessages != null) ? new bool?(storyMessages.IsShowingMessage) : ((bool?)null));
				}
				flag2 = flag3;
				result = ((flag2 == true) ? 1 : 0);
			}
			else
			{
				result = 1;
			}
			return (byte)result != 0;
		}
		catch
		{
			return false;
		}
	}

	public static void CerrarSiToca()
	{
		if (!_cerrarCon.HasValue || Time.unscaledTime - _cerrarDesde < 0.5f)
		{
			return;
		}
		if (_redDeSeguridad)
		{
			if (JuegoCierraSolo())
			{
				_cerrarCon = null;
				_redDeSeguridad = false;
				Bootstrap.Log("  el juego cierra la partida él solo por el héroe caído: no cerramos nosotros (si no, salen dos cuadros de fin)");
				return;
			}
			if (Time.unscaledTime - _cerrarDesde < 8f)
			{
				return;
			}
			Bootstrap.Log($"  {8f:0} s sin señales de que el juego cierre: " + "cerramos nosotros (red de seguridad)");
		}
		bool flag = ColaOcupada();
		if (flag && Time.unscaledTime - _cerrarDesde < 10f)
		{
			return;
		}
		bool value = _cerrarCon.Value;
		_cerrarCon = null;
		_redDeSeguridad = false;
		if (flag)
		{
			Bootstrap.Log("  la cola sigue ocupada tras 10 s; se cierra igual");
		}
		try
		{
			AntesDeCerrar();
			DialogueTreeController val = (SingletonBehaviour<GameDefaultDialogueTrees>.IsInitialized ? SingletonBehaviour<GameDefaultDialogueTrees>.Instance.EndOfQuestTree : null);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && ((GraphOwner)val).isRunning)
			{
				Bootstrap.Log("  el juego ya está cerrando la partida por su cuenta: no le llamamos encima (si no, se pierde el mensaje)");
				return;
			}
			SingletonBehaviour<GameController>.Instance.EndQuest(value);
			DespuesDeCerrar(value);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo cerrar el encuentro: " + ex.Message);
		}
	}

	private static void AntesDeCerrar()
	{
		try
		{
			GameDefaultDialogueTrees val = (SingletonBehaviour<GameDefaultDialogueTrees>.IsInitialized ? SingletonBehaviour<GameDefaultDialogueTrees>.Instance : null);
			DialogueTreeController val2 = val?.EndOfQuestTree;
			Bootstrap.Log("  fin de partida: GameDefaultDialogueTrees=" + ((UnityEngine.Object)(object)val != (UnityEngine.Object)null ? "sí" : "NO") + ", EndOfQuestTree=" + ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null ? "sí" : "NO") + (((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null) ? $", ya corriendo={((GraphOwner)val2).isRunning}" : ""));
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val3 = ((instance != null) ? instance.Data : null);
			Bootstrap.Log($"  QuestId=«{val3?.QuestId}», héroes={((val3 != null) ? new int?(val3.ActivePlayerCount) : ((int?)null))}");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  (no pude mirar el árbol de fin: " + ex.Message + ")");
		}
	}

	private static void DespuesDeCerrar(bool victoria)
	{
		try
		{
			DialogueTreeController val = SingletonBehaviour<GameDefaultDialogueTrees>.Instance?.EndOfQuestTree;
			UIQuestSummary val2 = SingletonBehaviour<UIGame>.Instance?.QuestSummaryDialog;
			string text = $"  EndQuest({victoria}) llamado. Árbol corriendo={((val != null) ? new bool?(((GraphOwner)val).isRunning) : ((bool?)null))}, ";
			string text2;
			if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
			{
				text2 = "NO EXISTE";
			}
			else
			{
				text2 = (((UIDialogBase)val2).IsVisible ? "visible" : "todavía no");
			}
			Bootstrap.Log(text + "cuadro de resumen=" + text2);
			Bootstrap.Log("  (si el árbol no corre, el mensaje de victoria/derrota no va a salir: el fallo está antes de nuestro código)");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  (no pude mirar el cierre: " + ex.Message + ")");
		}
	}

	public static void Latido()
	{
		if (Partida.Guardando())
		{
			if (!_esperaGuardado)
			{
				Bootstrap.Log("el juego está guardando: el guion espera");
			}
			_esperaGuardado = true;
			return;
		}
		if (_esperaGuardado)
		{
			Bootstrap.Log("el juego ha terminado de guardar: el guion sigue");
		}
		_esperaGuardado = false;
		try
		{
			CerrarSiToca();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("al cerrar la partida: " + ex.Message);
		}
		if (!_enMarcha || Time.unscaledTime < _proximoSondeo)
		{
			return;
		}
		_proximoSondeo = Time.unscaledTime + 0.35f;
		try
		{
			Mirar();
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("el guion falló al mirar: " + ex2.Message);
		}
		try
		{
			Taller.EnlazarLogica();
		}
		catch (Exception ex3)
		{
			Bootstrap.Log("enlazando la lógica del taller: " + ex3.Message);
		}
		try
		{
			Escolta.Latido(_rondaAnterior);
		}
		catch (Exception ex4)
		{
			Bootstrap.Log("la escolta falló: " + ex4.Message);
		}
	}

	private static int Salud(SerializedPlayer h)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected I4, but got Unknown
		HeroHealth healthState = h.HealthState;
		return (int)healthState switch
		{
			0 => 100, 
			1 => 66, 
			2 => 33, 
			_ => 0, 
		};
	}

	private static void MirarHeroes(SerializedGame datos)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Invalid comparison between Unknown and I4
		List<SerializedPlayer> list = datos.ActivePlayers?.Where((SerializedPlayer h) => h != null).ToList();
		if (list == null || list.Count == 0)
		{
			return;
		}
		foreach (SerializedPlayer item in list)
		{
			string text = item.HeroId ?? "?";
			if (!_saludHeroe.TryGetValue(text, out var value))
			{
				_saludHeroe[text] = item.HealthState;
				continue;
			}
			if (value != item.HealthState)
			{
				_saludHeroe[text] = item.HealthState;
				Bootstrap.Log($"  {text}: {value} → {item.HealthState}");
				if ((int)item.HealthState == 3)
				{
					Disparar("heroDefeated", ("hero", text));
				}
			}
			foreach (Dmap.Trigger item2 in Triggers("heroHealthBelow").ToList())
			{
				string text2 = Texto(item2.Evento?.Params, "hero");
				if (string.IsNullOrEmpty(text2) || !(text2 != text))
				{
					Nivel(item2, Salud(item) < Entero(item2.Evento?.Params, "pct", 50), text);
				}
			}
		}
		int num = (int)((IEnumerable<SerializedPlayer>)list).Average((Func<SerializedPlayer, double>)((SerializedPlayer h) => Salud(h)));
		foreach (Dmap.Trigger item3 in Triggers("partyHealthBelow").ToList())
		{
			Nivel(item3, num < Entero(item3.Evento?.Params, "pct", 50));
		}
	}

	private static void Mirar()
	{
		if (!SingletonBehaviour<GameController>.IsInitialized)
		{
			return;
		}
		GameController instance = SingletonBehaviour<GameController>.Instance;
		GameData instance2 = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance2 != null) ? instance2.Data : null);
		if (val == null)
		{
			return;
		}
		int roundCount = instance.RoundCount;
		if (roundCount != _rondaAnterior && roundCount >= 0)
		{
			if (_rondaAnterior >= 0)
			{
				Disparar("roundEnd", ("round", _rondaAnterior));
				foreach (Dmap.Trigger item in Triggers("everyNRounds"))
				{
					int num = Entero(item.Evento?.Params, "n", 2);
					if (num > 0 && roundCount % num == 0)
					{
						Ejecutar(item);
					}
				}
			}
			if (_rondaAnterior >= 0)
			{
				AccionesMapa.QuitarDestinos();
			}
			_rondaAnterior = roundCount;
			Cuentas(roundCount);
			Disparar("roundStart", ("round", roundCount));
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (SerializedEnemy item2 in val.Enemies ?? new List<SerializedEnemy>())
		{
			if (item2 != null)
			{
				GrupoDe.TryGetValue(item2.GUID, out var value);
				dictionary[item2.GUID] = value ?? "";
				if (!string.IsNullOrEmpty(item2.ModelId))
				{
					_modeloDe[item2.GUID] = item2.ModelId;
				}
			}
		}
		HashSet<string> hashSet = null;
		foreach (KeyValuePair<string, string> vivo in _vivos)
		{
			if (dictionary.ContainsKey(vivo.Key))
			{
				continue;
			}
			if (_retirados.Remove(vivo.Key))
			{
				Bootstrap.Log("enemigo retirado del tablero (no derrotado)");
				continue;
			}
			_derrotados++;
			if (!string.IsNullOrEmpty(vivo.Value))
			{
				_derrotadosPorGrupo[vivo.Value] = (_derrotadosPorGrupo.TryGetValue(vivo.Value, out var value2) ? value2 : 0) + 1;
			}
			_modeloDe.TryGetValue(vivo.Key, out var value3);
			if (!string.IsNullOrEmpty(value3))
			{
				_derrotadosPorModelo[value3] = (_derrotadosPorModelo.TryGetValue(value3, out var value4) ? value4 : 0) + 1;
			}
			EntradaDe.TryGetValue(vivo.Key, out var value5);
			Disparar("enemyDefeated", ("enemy", value3 ?? ""), ("guid", vivo.Key), ("slot", value5 ?? ""));
			Disparar("enemiesDefeatedCount", ("n", _derrotados));
			if (!string.IsNullOrEmpty(vivo.Value) && !dictionary.Values.Contains(vivo.Value) && !Enemigos.EsperanDelGrupo(vivo.Value) && (hashSet ?? (hashSet = new HashSet<string>())).Add(vivo.Value))
			{
				Disparar("groupDefeated", ("group", vivo.Value));
			}
		}
		if (_vivos.Count > 0 && dictionary.Count == 0)
		{
			_todosPendiente = true;
		}
		else if (dictionary.Count > 0)
		{
			_todosPendiente = false;
		}
		if (_todosPendiente && dictionary.Count == 0 && Enemigos.Generando == 0 && !Enemigos.HayEsperando)
		{
			_todosPendiente = false;
			Disparar("allEnemiesDefeated");
		}
		_vivos = dictionary;
		foreach (Dmap.Trigger item3 in Triggers("enemyHealthBelow").ToList())
		{
			string id = Texto(item3.Evento?.Params, "enemy");
			int pct = Entero(item3.Evento?.Params, "pct", 50);
			Nivel(item3, EnemigosVivos(id, null).Any((SerializedEnemy e) => e.StartingHealth > 0 && e.Health * 100 / e.StartingHealth < pct));
		}
		MirarHeroes(val);
		foreach (Dmap.Trigger item4 in Triggers("enemyCountAbove").ToList())
		{
			Nivel(item4, dictionary.Count > Entero(item4.Evento?.Params, "n", 3));
		}
		foreach (Dmap.Trigger item5 in Triggers("variableEquals").ToList())
		{
			Nivel(item5, Var(Texto(item5.Evento?.Params, "var")) == Entero(item5.Evento?.Params, "value", 0));
		}
		foreach (Dmap.Trigger item6 in Triggers("variableAbove").ToList())
		{
			Nivel(item6, Var(Texto(item6.Evento?.Params, "var")) > Entero(item6.Evento?.Params, "value", 0));
		}
		foreach (Dmap.Trigger item7 in Triggers("threatAbove").ToList())
		{
			int num2 = Entero(item7.Evento?.Params, "n", 5);
			int num3 = val.Enemies?.Where((SerializedEnemy e) => e?.ThreatValues != null).Sum((SerializedEnemy e) => (e.ThreatValues.Length != 0) ? e.ThreatValues.Max() : 0) ?? 0;
			Nivel(item7, num3 > num2);
		}
		RefrescarDeclarables();
		if (Enemigos.Generando <= 0)
		{
			ComprobarObjetivo(val, dictionary.Count);
			ComprobarDerrota(val, dictionary.Count, roundCount);
			PreguntarDeMesa(roundCount);
		}
	}

	private static bool AlgunHeroeCaido(SerializedGame datos)
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Invalid comparison between Unknown and I4
		List<SerializedPlayer> list = datos?.ActivePlayers;
		if (list == null)
		{
			return false;
		}
		foreach (SerializedPlayer item in list)
		{
			if (item != null)
			{
				object obj = item.HeroId;
				if (obj == null)
				{
					HeroModel model = item.Model;
					obj = ((model != null) ? ((ModelBase)model).Id : null) ?? "?";
				}
				string text = (string)obj;
				if (!_saludVista.TryGetValue(text, out var value) || value != item.HealthState)
				{
					_saludVista[text] = item.HealthState;
					Bootstrap.Log($"  {text}: {value} → {item.HealthState}");
				}
			}
		}
		foreach (SerializedPlayer item2 in list)
		{
			if (item2 != null && (int)item2.HealthState == 3)
			{
				return true;
			}
		}
		return false;
	}

	private static void ComprobarDerrota(SerializedGame datos, int enemigos, int ronda)
	{
		if (_perdido)
		{
			return;
		}
		if (AlgunHeroeCaido(datos))
		{
			_perdido = true;
			Bootstrap.Log("un héroe ha caído: misión perdida (regla del juego)");
			RedDeSeguridad();
			Completar(victoria: false);
		}
		else
		{
			if (RitoCumplido(ronda) || _mapa?.Guion?.Derrota == null)
			{
				return;
			}
			foreach (Dmap.Objetivo derrotum in _mapa.Guion.Derrota)
			{
				bool flag = false;
				switch (derrotum.Id)
				{
				case "all_heroes_defeated":
					flag = datos.ActivePlayers != null && datos.ActivePlayers.Count > 0 && datos.ActivePlayers.All((SerializedPlayer h) =>
					{
						//IL_0004: Unknown result type (might be due to invalid IL or missing references)
						//IL_000a: Invalid comparison between Unknown and I4
						return h == null || (int)h.HealthState == 3;
					});
					break;
				case "hero_defeated":
				{
					string quien = Texto(derrotum.Params, "hero");
					flag = datos.ActivePlayers != null && datos.ActivePlayers.Any((SerializedPlayer h) =>
					{
						//IL_0004: Unknown result type (might be due to invalid IL or missing references)
						//IL_000a: Invalid comparison between Unknown and I4
						return h != null && (int)h.HealthState == 3 && (string.IsNullOrEmpty(quien) || h.HeroId == quien);
					});
					break;
				}
				case "round_limit":
					flag = ronda > Entero(derrotum.Params, "rounds", 12);
					break;
				case "party_health_below":
				{
					int num = Entero(derrotum.Params, "hp", Entero(derrotum.Params, "pct", 50));
					List<SerializedPlayer> list = datos.ActivePlayers?.Where((SerializedPlayer h) => h != null).ToList();
					if (list != null && list.Count > 0)
					{
						flag = (int)((IEnumerable<SerializedPlayer>)list).Average((Func<SerializedPlayer, double>)((SerializedPlayer h) => Salud(h))) < num;
					}
					break;
				}
				case "enemies_exceed":
					flag = enemigos > Entero(derrotum.Params, "n", 8);
					break;
				case "ritual_completed":
					flag = ronda > Entero(derrotum.Params, "rounds", 8);
					break;
				}
				if (flag)
				{
					_perdido = true;
					Bootstrap.Log("condición de derrota cumplida: " + derrotum.Id);
					Completar(victoria: false);
					break;
				}
			}
		}
	}

	private static bool RitoCumplido(int ronda)
	{
		try
		{
			if (_objetivo == null || (_objetivo.Id != "ritual_stop" && _objetivo.Id != "defeat_all_before_rounds"))
			{
				return false;
			}
			if (!Anunciado(_objetivo))
			{
				return false;
			}
			int num = LimiteDeRondas(_objetivo);
			if (num <= 0 || ronda <= num)
			{
				return false;
			}
			_perdido = true;
			Bootstrap.Log((_objetivo.Id == "ritual_stop") ? $"el ritual se ha completado (ronda {ronda}, tenía {num}): misión perdida" : $"no se ha derrotado a todos antes de la ronda {num} (estamos en la {ronda}): misión perdida");
			Completar(victoria: false);
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("mirando el ritual: " + ex.Message);
			return false;
		}
	}

	public static void Retirado(string guid)
	{
		if (!string.IsNullOrEmpty(guid))
		{
			_retirados.Add(guid);
		}
	}

	internal static void Apuntar(string nombre, int valor)
	{
		if (!string.IsNullOrEmpty(nombre) && _enMarcha)
		{
			_vars[nombre] = valor;
			VariableCambiada(nombre);
		}
	}

	internal static string ConContadores(string t)
	{
		if (!string.IsNullOrEmpty(t) && t.IndexOf("{#", StringComparison.Ordinal) >= 0)
		{
			return Regex.Replace(t, "\\{#([^}]+)\\}", (Match m) => Var(m.Groups[1].Value.Trim()).ToString());
		}
		return t;
	}

	public static int Var(string nombre)
	{
		if (string.IsNullOrEmpty(nombre) || !_vars.TryGetValue(nombre, out var value))
		{
			return 0;
		}
		return value;
	}

	private static int VirtudDe(string heroe)
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (val?.ActivePlayers == null)
			{
				return 0;
			}
			foreach (SerializedPlayer activePlayer in val.ActivePlayers)
			{
				if (activePlayer != null && (string.IsNullOrEmpty(heroe) || !(activePlayer.HeroId != heroe)))
				{
					return Math.Max(activePlayer.VirtueOneValue, activePlayer.VirtueTwoValue);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo leer la virtud: " + ex.Message);
		}
		return 0;
	}

	internal static string Texto(Dictionary<string, object> p, string clave)
	{
		if (p == null || !p.TryGetValue(clave, out var value))
		{
			return null;
		}
		return value?.ToString();
	}

	internal static int Entero(Dictionary<string, object> p, string clave, int porDefecto)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return porDefecto;
		}
		if (value is bool result)
		{
			return result ? 1 : 0;
		}
		if (!int.TryParse(value.ToString(), out var result2))
		{
			return porDefecto;
		}
		return result2;
	}

	internal static bool Bool(Dictionary<string, object> p, string clave, bool porDefecto)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return porDefecto;
		}
		if (value is bool)
		{
			return (bool)value;
		}
		string text = value.ToString().Trim();
		if (text.Length == 0)
		{
			return porDefecto;
		}
		if (int.TryParse(text, out var result))
		{
			return result != 0;
		}
		if (bool.TryParse(text, out var result2))
		{
			return result2;
		}
		if (!text.Equals("sí", StringComparison.OrdinalIgnoreCase) && !text.Equals("si", StringComparison.OrdinalIgnoreCase))
		{
			return text.Equals("yes", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	internal static List<int> Lista(Dictionary<string, object> p, string clave)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return null;
		}
		JArray val = (JArray)((value is JArray) ? value : null);
		if (val != null)
		{
			List<int> list = new List<int>();
			{
				foreach (JToken item in val)
				{
					if (int.TryParse(((object)item)?.ToString(), out var result))
					{
						list.Add(result);
					}
				}
				return list;
			}
		}
		return null;
	}
}
