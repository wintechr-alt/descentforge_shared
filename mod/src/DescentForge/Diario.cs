using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DescentForge;

// Un paso del diario: aplica su efecto, muestra su cuadro, y sabe revertir exactamente lo que aplicó.
public sealed class Paso
{
	public string Titulo;
	// v0.1.14C.052 (ver §17 de UndoBackSystem.md): corrutina opcional que corre antes de Aplicar — p.ej.
	// el enemigo: PrepararYCrear lo crea una sola vez y espera a IsEnemyTypeLoaded (sin esperas fijas; .050/.051).
	public Func<IEnumerator> Preparar;
	public Action Aplicar;
	public Action Revertir;
	// visual only: quita contorno y casillas al pulsar Continuar; el objeto se queda
	public Action Confirmar;
	// v0.1.14C.068: «reanudable» — el par Aplicar/Revertir de este paso es una conmutación idempotente (loseta,
	// objeto, terreno): re-Aplicar tras un Revertir no duplica estado ni resucita nada. Un «Atrás» MAY entonces
	// cruzar hacia una entrada SELLADA ([061]) si su paso es reanudable; los pasos que mutan estado (enemigos:
	// AddEnemy/Colocados/Guion.Nuestros) dejan esto en false y siguen protegidos por el sello y el skip [062].
	public bool Reanudable;
	// v0.1.14C.081 (#2): gancho opcional para el «Atrás» en cruce bloqueado (entrada anterior sellada y no cruzable).
	// Si existe y devuelve true, el paseo abandona su entrada actual SIN re-presentarla (.080) ni omitirla (.062):
	// sella lo ya recorrido y termina — el llamador (p.ej. `Tablero.RevelarUnaAUna`) retoma el control para devolverlo
	// al lote de losetas que originó este paseo (re-abre el cuadro «poned_losetas» de la loseta anterior).
	public Func<bool> DevolverAlBatchPorAtras;
}

public static class Diario
{
	// v0.1.14C.053 (fix #4 del lote de «back cruza disparadores»): una sola historia compartida por TODOS los
	// recorridos, en vez de un `Recorrer` aislado por llamada. Cada recorrido añade sus pasos al final de
	// `_historial` y arranca en el primero de ellos; como mucho un conductor corre a la vez (`_enCurso`).
	// «Atrás» ya no tiene muro en el primer paso del grupo propio: cruza a la entrada anterior de la historia
	// (puede ser de otro disparador — objetos, losetas, enemigos, terreno…), corre su `Revertir` y su cuadro
	// reaparece. El conductor se detiene en la posición 0 de `_historial`: atrás ahí solo se vuelve a mostrar
	// ese cuadro. Continuar conserva la semántica clásica: el paso queda aplicado/confirmado y el cursor avanza;
	// `alTerminar` corre solo si el paseo completó normal (época intacta).
	// La época (`Partida.Epoca`, que avanza en VaAMontarse/Abandonar) descarta la historia previa de forma
	// perezosa al empezar un recorrido: un abandono o cambio de mapa deja pasos huérfanos que no deben revivirse.
	private static readonly List<Paso> _historial = new List<Paso>();
	// v0.1.14C.058 (defecto B): marca del diario de quests por paso, paralela a `_historial` — se registra ANTES de
	// Aplicar/presentar cada paso y «atrás» poda hasta la marca del paso en que aterriza (Guion.PodarHuella), para
	// que deshacer con repetición sobre un grupo multi-enemigo no acumule entradas Standard huérfanas.
	private static readonly List<Guion.HuellaDiario> _huellas = new List<Guion.HuellaDiario>();
	// v0.1.14C.061 (defecto 2): sello por entrada, paralelo a `_historial`/`_huellas` — «este paso pertenece a un paseo
	// que YA completó y cerró». El cierre se sella al terminar el conductor con normalidad; como `_enCurso` serializa
	// los recorridos, un tour terminado antes de que empiece otro está COMPLETO por definición. «Atrás» sigue cruzando
	// hacia entradas VIVAS (.053), pero jamás aterriza sobre una sellada: re-presentar su cuadro volvía a ejecutar su
	// Aplicar y revivía enemigos/objetos ya retirados (undo #4/#6 — Room 1 «Place Bandit here.» @(5,-15) reaplicado
	// desde Room 2, `enemigos` 1→2→3). Sólo se abre otra vez con el cambio de época (se vacía junto a `_historial`).
	private static readonly List<bool> _cerradas = new List<bool>();
	private static int _cursor = 0;           // posición absoluta en `_historial` del paso que se está presentando
	private static int _epocaHistorial = -1;  // época a la que pertenece `_historial`; si cambia, se vacía
	private static bool _enCurso = false;     // solo un conductor a la vez

	// v0.1.14C.054 (fix #3 E.1): ¿hay algún recorrido en marcha? Los conductores anidados (p.ej. la revelación
	// de una sala que arranca mientras otro recorrido sigue presentando cuadros) pueden consultar esto para
	// esperar en vez de llamar a `Recorrer` y ver cómo se les deniegan los pasos.
	internal static bool Ocupado => _enCurso;

	public static IEnumerator Recorrer(MonoBehaviour anfitrion, List<Paso> pasos, Action alTerminar)
	{
		return Recorrer(anfitrion, pasos, alTerminar, false); // v0.1.14C.069: los llamantes clásicos no cambian; el modo externo llega por `Atras` abajo.
	}

	// v0.1.14C.069: «back» EXTERNO a cualquier recorrido — p.ej. la casilla de confirmación «pon_heroes» de `Salidas.Señalar`,
	// que no es un Paso de `_historial` pero debe poder cruzar hacia la última entrada de la historia compartida (loseta,
	// objeto, terreno…). Aplica las mismas reglas que el cruce interno: sello `.061` salvo paso `Reanudable` (.068), aterrizaje
	// con su `Revertir` y poda de huella (.053/.058). SIEMPRE invoca `alRegresar` al terminar —aunque el paseo se complete,
	// cambie la época o se bloquee— para que el cuadro del llamante reaparezca y su espera muera con la caja abierta.
	internal static IEnumerator Atras(MonoBehaviour anfitrion, Action alRegresar)
	{
		if (_enCurso)
		{
			Bootstrap.Log("[069] back externo ignorado: ya hay un recorrido presentando cuadros");
			alRegresar?.Invoke();
			yield break;
		}
		if (Partida.Epoca != _epocaHistorial || _historial.Count == 0)
		{
			Bootstrap.Log("[069] back externo sin historia que cruzar (época nueva o sin pasos previos): el cuadro del llamante reaparece");
			alRegresar?.Invoke();
			yield break;
		}
		int indice = _historial.Count - 1; // la casilla del llamante no está en `_historial`: «anterior» es la última entrada de la historia
		bool sellada = _cerradas.Count > indice && _cerradas[indice];
		if (sellada && !_historial[indice].Reanudable)
		{
			Bootstrap.Log("[069] back externo bloqueado: «" + _historial[indice].Titulo + "» pertenece a un paseo cerrado y no es reanudable — no se re-abre");
			alRegresar?.Invoke(); // la caja reaparece por el camino corto: el jugador podrá pulsar Continuar como siempre
			yield break;
		}
		Bootstrap.Log("[069] back externo: cruzando hacia «" + _historial[indice].Titulo + "» (última entrada de la historia compartida)");
		_historial[indice].Revertir?.Invoke(); // espejo del aterrizaje interno (.053/.068): se aterriza sobre la entrada revertida y el conductor la re-aplica/la re-presenta
		if (_huellas.Count > indice) { Guion.PodarHuella(_huellas[indice], "«" + _historial[indice].Titulo + "»"); } // espejo .058: poda hasta la marca del paso en que se ATERRIZÓ
		int epocaAntes = Partida.Epoca; // v0.1.14C.070: diagnóstico — la época antes/después del cruce revela si un `yield break` por cambio de partida explica un cuadro que no reaparece
		yield return Recorrer(anfitrion, null, null, true); // conductor de UN paso sobre [última..fin) sin volver a sellar ni narrar cierre: el alRegresar vive aquí, no dentro. `fin` lo calcula Recorrer tras sus guardas — nada puede añadir pasos entre medias (_enCurso serializa los recorridos y todo corre en el hilo principal), así que no hay obsolescencia posible
		Bootstrap.Log("[070] cruce terminado: época " + epocaAntes + " → " + Partida.Epoca + "; re-presentando el cuadro del llamante");
		alRegresar?.Invoke(); // siempre al final del cruce (completado, época rota o abortado): la caja del llamante vuelve y su espera no queda huérfana
	}

	private static IEnumerator Recorrer(MonoBehaviour anfitrion, List<Paso> pasos, Action alTerminar, bool aLaUltima)
	{
		if (_enCurso)
		{
			// Los llamantes recorren en secuencia (`yield return`); si esto salta es que un conductor ya está vivo
			// (p.ej. el recorrido de un único paso lanzado a mano desde Objetos.cs). No se presenta nada y
			// `alTerminar` NO corre, para no narrar un cierre que no ha ocurrido.
			Bootstrap.Log("[diario] hay un recorrido en curso: los " + (pasos == null ? 0 : pasos.Count) + " paso(s) no se presentan");
			yield break;
		}
		if (Partida.Epoca != _epocaHistorial)
		{
			_historial.Clear(); // época nueva: la historia anterior ya no aplica (sus pasos se descartan sin revertir)
			_huellas.Clear(); // v0.1.14C.058: las marcas son de la época vieja; si se reusaran podarían sobre pilas ajenas
			_cerradas.Clear(); // v0.1.14C.061: los sellos son del tour viejo; la historia arranca limpia y sólo se sella al cerrar cada paseo
		}
		_epocaHistorial = Partida.Epoca;
		int inicio = _historial.Count;
		if (pasos != null)
		{
			for (int n = 0; n < pasos.Count; n++) { _historial.Add(pasos[n]); _huellas.Add(default(Guion.HuellaDiario)); _cerradas.Add(false); } // v0.1.14C.058/.061: marcas y sellos paralelos, inválidos/sueltos hasta que se registren/sellen
		}
		int fin = _historial.Count;
		_cursor = aLaUltima ? Math.Max(0, _historial.Count - 1) : inicio; // .069: el modo externo arranca en la ÚLTIMA entrada (su «siguiente paso» es el fin de la historia); los tours clásicos siguen en su primera (.053). Como no se añaden pasos, `inicio == fin` y el sellado del cierre queda inofensivo.
		_enCurso = true;
		try
		{
			int epoca = Partida.Epoca;
			bool reapertura080 = false; // v0.1.14C.080: pase que NO re-aplica — solo re-presenta el cuadro propio tras un "Atrás" sin anterior viva (semántica .021 para pasos Reanudable)
			while (_cursor < fin)
			{
				if (epoca != Partida.Epoca) { yield break; }

				reapertura080 = false; // v0.1.14C.080: cada iteración decide por su cuenta si re-presenta sin aplicar
				Paso paso = _historial[_cursor];

				// v0.1.14C.051: precalentado opcional del paso (antes del cuadro y de Aplicar); la época se re-checa tras esperar.
				if (paso.Preparar != null && !reapertura080) // v0.1.14C.080: el pase de reapertura no precalienta otra vez
				{
					yield return anfitrion.StartCoroutine(paso.Preparar());
					if (epoca != Partida.Epoca) { yield break; }
				}

				// v0.1.14C.058 (defecto B): marca del diario ANTES de aplicar/presentar este paso; si «atrás» aterriza aquí
				// (o al cruzar hacia atrás a este mismo paso), PodarHuella borra todo lo escrito desde la marca.
				while (_huellas.Count <= _cursor) { _huellas.Add(default(Guion.HuellaDiario)); }
				while (_cerradas.Count <= _cursor) { _cerradas.Add(false); } // v0.1.14C.061: extensión defensiva en paralelo — nunca desincronizar las listas
				_huellas[_cursor] = Guion.MarcarHuella();

				if (!reapertura080) // v0.1.14C.080: en el pase de reapertura la pieza NO se vuelve a poner: sigue en reserva y "Continuar" la devuelve al tablero (.021)
			{
				paso.Aplicar?.Invoke();
			}

				bool cerrado = false;
				bool atras = false;
				if (!Conversacion.Aviso(paso.Titulo, () => { cerrado = true; }, () => { atras = true; }))
				{
					cerrado = true;
				}
				while (!cerrado && !atras && epoca == Partida.Epoca) { yield return null; }
				if (epoca != Partida.Epoca) { yield break; }

				if (atras)
				{
					paso.Revertir?.Invoke();
					// v0.1.14C.061 (defecto 2): el límite de «Atrás» (.053 fix #4) pasa a ser la CERRADURA del paseo — sólo se pisa
					// la entrada anterior si sigue VIVA; si su sello dice «cerrado», no se cruza, no se revierte y NO se reaplica su
					// cuadro: hacerlo volvía a ejecutar su Aplicar y revivía enemigos/objetos dados de baja. El cruce hacia entradas
					// vivas del recorrido vigente se conserva intacto (.053/.058).
					bool anteriorFueraDeSellos = _cursor > 0 && _cerradas.Count <= _cursor - 1; // suelo defensivo .061: índice más allá de `_cerradas` → se trata como sellado y se frena, nunca se rompe
					bool anteriorSellada = _cursor > 0 && (anteriorFueraDeSellos || _cerradas[_cursor - 1]);
					// v0.1.14C.068: una entrada SELLADA pero con paso REANUDABLE (loseta/objeto/terreno — conmutación
					// idempotente, ver `Paso.Reanudable`) sí se cruza: su cuadro se re-presenta y «Continuar» la vuelve a
					// confirmar sin revivir nada. Los pasos que mutan estado (enemigos) siguen bloqueados por el sello .061.
					bool cruzable = !anteriorSellada || (!anteriorFueraDeSellos && _historial[_cursor - 1].Reanudable);
					if (anteriorSellada && !cruzable)
					{
						Bootstrap.Log("[061] atrás bloqueado: «" + _historial[_cursor - 1].Titulo + "» pertenece a un paseo ya cerrado — no se re-abre ni se reaplica");
					}
					else if (_cursor > 0) // v0.1.14C.053 (fix #4): entrada anterior VIVA (o sellada pero reanudable, .068) — se cruza venga del disparador que sea; al rehacerse (encima del bucle) su Aplicar re-entra desde cero
					{
						bool destinoDelPaseoCerrado = anteriorSellada; // describe la entrada en la que se ATERRIZA (aún sin decrementar)
						_cursor--;
						_historial[_cursor].Revertir?.Invoke();
						Bootstrap.Log("[diario] atrás: rehaciendo «" + _historial[_cursor].Titulo + "»" + (destinoDelPaseoCerrado ? " (entrada de un paseo cerrado, reanudable — .068)" : ""));
					}
					// v0.1.14C.058 (defecto B): poda el diario hasta la marca del paso en que se ATERRIZÓ — borra lo escrito
					// desde entonces: entrada vieja del paso cruzado (que reaparece abajo y se re-presenta), narración intermedia…
					if (_huellas.Count > _cursor) { Guion.PodarHuella(_huellas[_cursor], "«" + _historial[_cursor].Titulo + "»"); }
					// v0.1.14C.062 (defecto O8): «atrás» SIN entrada viva hacia la que cruzar dejaba el cursor sobre un paso ya
					// REVERTIDO: caer al bucle de abajo re-ejecutaba su Aplicar y volvía a presentar/confirmar su cuadro sobre la
					// misma celda (el test O8 repetía «[047] enemigo confirmado» tras «back»). Se omite el paso avanzando el cursor —
					// el undo se queda hecho, el paseo sigue con el siguiente (si lo hay) y, al completar, el sello cubre también la
					// entrada omitida: un «Atrás» posterior no puede aterrizar sobre ella re-aplicándola. El paso en el suelo (cursor 0)
					// conserva el comportamiento .053 de re-presentar su propio cuadro.
					if (anteriorSellada && !cruzable) // v0.1.14C.068: el skip .062 solo se aplica al cruce REALMENTE bloqueado (sello sin reanudable); el de una entrada reanudable sí aterriza
					{
							// v0.1.14C.081 (#2): si el llamador quiere el control de vuelta (p.ej. el primer paso de terreno de una revelación con lote detrás), se sella el paseo abandonado y termina limpiamente — el .080 de abajo queda SOLO como fallback cuando no hay lote al que volver.
							if (paso.DevolverAlBatchPorAtras != null && paso.DevolverAlBatchPorAtras())
							{
								for (int mSella = inicio; mSella < fin && mSella < _cerradas.Count; mSella++) { _cerradas[mSella] = true; } // el paseo abandonado no se re-abre nunca más
								Bootstrap.Log("[081] «Atrás» con lote detrás: el paseo cede el control al llamador (no se re-presenta ni se omite su entrada)");
								yield break;
							}
							// v0.1.14C.080: si el PASO ACTUAL es Reanudable (terreno/objeto — conmutación idempotente), se queda en él y re-presenta su cuadro SIN re-aplicar (la pieza sigue en reserva): «Continuar» la vuelve a poner, como .021 en las losetas. Los pasos que mutan estado (enemigos) siguen con el skip .062.
							if (paso.Reanudable)
								{
									reapertura080 = true;
									Bootstrap.Log("[080] «Atrás» sin anterior viva — el cuadro de \"" + paso.Titulo + "\" se re-presenta (la pieza sigue en reserva; \"Continuar\" la vuelve a poner)");
								continue;
							}
						_cursor++;
						Bootstrap.Log("[062] atrás sin cruce: entrada " + (_cursor - 1) + " revertida omitida — no se reaplica");
					}
					continue;
				}
				if (!atras) // solo en Continuar (en Back ya se encarga Revertir): quita las ayudas visuales del paso confirmado; el efecto se queda
				{
					paso.Confirmar?.Invoke();
				}
				_cursor++;
			}
			// v0.1.14C.061 (defecto 2): se salió del bucle con el cursor en/tras `fin` = todo el grupo se presentó y la época
			// llegó intacta: el paseo COMPLETÓ con éxito, así que se sella [inicio..fin) para que un «Atrás» posterior ya no
			// pueda aterrizar sobre sus entradas. Los `yield break` por cambio de época saltan por delante de esta línea y el
			// sello NO se pone (además la época nueva vacía las listas en la próxima entrada).
			for (int m = inicio; m < fin && m < _cerradas.Count; m++) { _cerradas[m] = true; }
			if (fin > inicio)
			{
				Bootstrap.Log("[061] paseo cerrado: " + (fin - inicio) + " entrada(s) [" + inicio + ".." + (fin - 1) + "] sellada(s) — «Atrás» ya no las re-abre");
			}
			alTerminar?.Invoke();
		}
		finally
		{
			_enCurso = false; // también en los `yield break` por cambio de época: el conductor siguiente debe poder entrar
		}
	}
}