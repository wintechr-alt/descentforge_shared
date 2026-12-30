using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.D3;
using FFG.D3.UI;
using Newtonsoft.Json.Linq;
using NodeCanvas.DialogueTrees;
using NodeCanvas.Framework;
using UnityEngine;

namespace DescentForge;

public static class AccionesMapa
{
	internal sealed class Corrida
	{
		internal sealed class Marco
		{
			internal List<Dmap.Accion> Lista;

			internal int Pos;
		}

		internal readonly Dmap Mapa;

		internal readonly Dictionary<string, int> Vars;

		internal readonly Guion.Contexto Contexto;

		internal readonly int Epoca = Partida.Epoca;

		internal readonly List<Marco> Pila = new List<Marco>();

		internal Corrida(Dmap m, Dictionary<string, int> vars, Guion.Contexto ctx)
		{
			Mapa = m;
			Vars = vars;
			Contexto = ctx;
		}

		internal void Meter(List<Dmap.Accion> lista)
		{
			if (lista != null && lista.Count > 0)
			{
				Pila.Add(new Marco
				{
					Lista = lista
				});
			}
		}
	}

	private sealed class Generacion
	{
		internal readonly List<string> Grupos = new List<string>();

		internal int N;
	}

	internal sealed class Pregunta
	{
		internal string Ficha;

		internal Corrida Corrida;

		internal List<List<Dmap.Accion>> Ramas = new List<List<Dmap.Accion>>();

		internal string Variable;

		internal int Objeto = -1;

		internal Action<int> AlResponder;
	}

	public static readonly List<string> Pendientes = new List<string>();

	private static Corrida _actual;

	private static readonly Queue<SerializedEnemy> _bajas = new Queue<SerializedEnemy>();

	private static bool _dandoBajas;

	private static readonly HashSet<string> PREGUNTAS = new HashSet<string> { "showChoice", "showVirtueChoice", "askYesNo", "showChallenge" };

	internal static readonly Dictionary<string, Pregunta> PreguntasAbiertas = new Dictionary<string, Pregunta>();

	private static Pregunta _preguntaNueva;

	private static int _fichas;

	private static readonly Dictionary<string, int> DIFICULTADES = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		["easy"] = 5,
		["standard"] = 6,
		["hard"] = 7,
		["extreme"] = 8
	};

	private static readonly List<Transform> _resaltadas = new List<Transform>();

	private static readonly List<Transform> _destinos = new List<Transform>();

	public static int BajasPendientes => _bajas.Count + (_dandoBajas ? 1 : 0);

	private static bool DeLaAmpliacion(Dmap m, Dmap.Accion a, Dictionary<string, int> vars)
	{
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "if":
		{
			List<Dmap.Evento> condiciones = Clausulas<Dmap.Evento>(p, "conditions");
			List<Dmap.Accion> list = Clausulas<Dmap.Accion>(p, "then") ?? Clausulas<Dmap.Accion>(p, "actions");
			List<Dmap.Accion> list2 = Clausulas<Dmap.Accion>(p, "else");
			bool flag = Guion.Cumplen(condiciones);
			Bootstrap.Log("  si… → " + (flag ? "entonces" : "si no"));
			List<Dmap.Accion> list3 = (flag ? list : list2);
			if (list3 != null && list3.Count > 0)
			{
				if (_actual != null)
				{
					_actual.Meter(list3);
				}
				else
				{
					Empezar(m, list3, vars, null);
				}
			}
			return true;
		}
		case "initVariable":
		{
			string text = Guion.Texto(p, "var") ?? "";
			vars[text] = Guion.Entero(p, "value", 0);
			Bootstrap.Log($"  {text} empieza en {vars[text]}");
			Guion.VariableCambiada(text);
			return true;
		}
		case "setCampaignVar":
		{
			string text7 = Guion.Texto(p, "var");
			Progreso estado = Campana.Estado;
			if (string.IsNullOrEmpty(text7) || estado == null)
			{
				Bootstrap.Log("  setCampaignVar: no hay campaña abierta; no se apunta nada");
				return true;
			}
			estado.PonerVar(text7, Guion.Entero(p, "value", 1));
			Bootstrap.Log($"  campaña: {text7} = {estado.Var(text7)}");
			return true;
		}
		case "goToObjective":
			Guion.IrAObjetivo(Guion.Entero(p, "n", 1));
			return true;
		case "log":
			Bootstrap.Log("  [mapa] " + Guion.Texto(p, "text"));
			return true;
		case "tableNote":
		{
			string text4 = Guion.Texto(p, "text");
			if (!string.IsNullOrEmpty(text4))
			{
				Anotar(text4);
			}
			return true;
		}
		case "announceMission":
		{
			string text8 = Guion.Texto(p, "text");
			Guion.AnunciarMision(Guion.Texto(p, "mission"));
			if (!string.IsNullOrEmpty(text8))
			{
				Decir(text8);
			}
			Guion.RepintarObjetivo();
			Bootstrap.Log("  misión anunciada: " + (Guion.Texto(p, "mission") ?? text8 ?? "?"));
			return true;
		}
		case "additionalAction":
		{
			string text5 = null;
			try
			{
				text5 = FFGLocalization.Get("UI_ADDITIONAL_ACTION");
			}
			catch
			{
			}
			if (string.IsNullOrEmpty(text5) || text5 == "UI_ADDITIONAL_ACTION")
			{
				text5 = Textos.T("accion_extra");
			}
			Decir(text5);
			return true;
		}
		case "askYesNo":
			PreguntarSiNo(Guion.Texto(p, "text"), Guion.Texto(p, "var"), Guion.Texto(p, "yes"), Guion.Texto(p, "no"));
			return true;
		case "playScene":
			TocarEscena(m, p);
			return true;
		case "revealRoom":
			Tablero.Revelar(Guion.Texto(p, "group"));
			return true;
		case "removeRoom":
			Tablero.Quitar(Guion.Texto(p, "group"));
			return true;
		case "removeTile":
			Tablero.QuitarLoseta(Guion.Entero(p, "tile", -1));
			return true;
		case "clearBoard":
			Tablero.QuitarTodo(Guion.Texto(p, "keep"));
			return true;
		case "reopenObject":
			Objetos.Reabrir(Guion.Entero(p, "interactable", -1));
			return true;
		case "spendObject":
			Objetos.Gastar(Guion.Entero(p, "interactable", -1));
			return true;
		case "moveObject":
		{
			int[] array = Celda(p, "cell");
			if (array == null)
			{
				Bootstrap.Log("  moveObject: falta la casilla");
				return true;
			}
			Objetos.Mover(Guion.Entero(p, "interactable", -1), array[0], array[1], Guion.Entero(p, "level", 0));
			return true;
		}
		case "giveGold":
			Objetos.Entregar(new Dmap.Botin
			{
				Modo = "none",
				Oro = Math.Max(0, Guion.Entero(p, "amount", 10))
			});
			return true;
		case "removeGold":
		{
			string text6 = Botin.QuitarOro(Guion.Entero(p, "amount", 10));
			if (text6 == null)
			{
				Pedir(a);
			}
			else
			{
				Decir(text6);
			}
			return true;
		}
		case "removeRandomMaterial":
		{
			string text3 = Botin.QuitarMaterialesAlAzar(Guion.Entero(p, "amount", 1));
			if (text3 == null)
			{
				Pedir(a);
			}
			else
			{
				Decir(text3);
			}
			return true;
		}
		case "giveRandomItem":
		{
			int num4 = Math.Max(1, Guion.Entero(p, "count", 1));
			string text2 = Botin.DeLaReserva(num4);
			int num5 = Math.Max(0, Guion.Entero(p, "gold", 0));
			if (text2 != null)
			{
				Botin.Contar(Textos.T("botin_titulo"), text2, (string t, string x, Action cerrar) =>
				{
					Decir(t + "\n\n" + x, cerrar);
				});
				if (num5 > 0)
				{
					Objetos.Entregar(new Dmap.Botin
					{
						Modo = "none",
						Oro = num5
					});
				}
			}
			else
			{
				Objetos.Entregar(new Dmap.Botin
				{
					Modo = "none",
					Equipo = num4,
					Oro = num5
				});
			}
			return true;
		}
		case "addItemToPool":
			Botin.CambiarReserva(Guion.Texto(p, "item") ?? Guion.Texto(p, "loot"), quitar: false);
			return true;
		case "removeItemFromPool":
			Botin.CambiarReserva(Guion.Texto(p, "item") ?? Guion.Texto(p, "loot"), quitar: true);
			return true;
		case "enemyBonus":
		{
			int num = Guion.Entero(p, "attack", 0);
			int num2 = Guion.Entero(p, "defense", 0);
			int num3 = 0;
			foreach (SerializedEnemy item in EnemigosDe(Guion.Texto(p, "enemy"), Guion.Texto(p, "group")).ToList())
			{
				item.BaseAttack = Math.Max(0, item.BaseAttack + num);
				item.Defense = Math.Max(0, item.Defense + num2);
				RefrescarEnemigo(item);
				Bootstrap.Log($"  <{item.ModelId}>: ataque {item.BaseAttack}, defensa {item.Defense}");
				num3++;
			}
			if (num3 == 0)
			{
				Bootstrap.Log("  enemyBonus: no hay ningún enemigo así en juego");
			}
			return true;
		}
		case "escort":
			Escolta.Empezar(Guion.Texto(p, "name"), Guion.Entero(p, "chance", 25), Lista(p, "hunters"));
			return true;
		case "escortEnd":
			Escolta.Terminar();
			return true;
		default:
			return false;
		}
	}

	private static List<T> Clausulas<T>(Dictionary<string, object> p, string clave) where T : class
	{
		try
		{
			if (p != null && p.TryGetValue(clave, out var value))
			{
				JArray val = (JArray)((value is JArray) ? value : null);
				if (val != null)
				{
					return (((JToken)val).ToObject<List<T>>() ?? new List<T>()).Where((T x) => x != null).ToList();
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("<" + clave + "> mal escrito: " + ex.Message);
		}
		return null;
	}

	private static void PreguntarSiNo(string texto, string variable, string si, string no)
	{
		if (string.IsNullOrEmpty(variable))
		{
			variable = "respuesta";
		}
		if (string.IsNullOrEmpty(si))
		{
			si = Textos.T("si");
		}
		if (string.IsNullOrEmpty(no))
		{
			no = Textos.T("no");
		}
		if (string.IsNullOrEmpty(texto))
		{
			texto = "?";
		}
		string text = Registrar(variable);
		if (text == null)
		{
			Guion.ObjetoDeLaPregunta = Guion.ObjetoPreguntando;
		}
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "sino_" + Math.Abs((texto + variable).GetHashCode()),
			Tipo = "choice",
			Texto = texto,
			Opciones = new List<Dcamp.Opcion>
			{
				new Dcamp.Opcion
				{
					Texto = si
				},
				new Dcamp.Opcion
				{
					Texto = no
				}
			}
		};
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", dialogo.Texto);
		for (int i = 0; i < 2; i++)
		{
			Terminos.Clave($"DLG_{dialogo.Id}_OPT{i}", dialogo.Opciones[i].Texto);
			dialogo.Opciones[i].Entonces = new List<Dcamp.Accion>
			{
				new Dcamp.Accion
				{
					Que = "choiceMade",
					N = i,
					Dialogo = text
				}
			};
		}
		Terminos.Confirmar();
		if (text == null)
		{
			Guion.VariableDeLaPregunta = variable;
		}
		if (!Conversacion.Mostrar(null, dialogo, SinRespuesta(text)))
		{
			if (text == null)
			{
				Guion.VariableDeLaPregunta = null;
			}
			NoSalio(text);
			Anotar(texto);
		}
	}

	private static void TocarEscena(Dmap m, Dictionary<string, object> p)
	{
		List<Dcamp.Dialogo> list = Clausulas<Dcamp.Dialogo>(p, "dialogues") ?? new List<Dcamp.Dialogo>();
		if (list.Count == 0)
		{
			Bootstrap.Log("  playScene: la escena no tiene cuadros");
			return;
		}
		int num = 0;
		foreach (Dcamp.Dialogo item in list)
		{
			if (string.IsNullOrEmpty(item.Id))
			{
				item.Id = "escena_" + Math.Abs((item.Texto ?? "").GetHashCode()) + "_" + num;
			}
			item.Opciones = item.Opciones ?? new List<Dcamp.Opcion>();
			item.Opciones.RemoveAll((Dcamp.Opcion o) => o == null);
			num++;
		}
		Dcamp dcamp = new Dcamp
		{
			Dialogos = list
		};
		foreach (Dcamp.Dialogo item2 in list)
		{
			Terminos.Clave("DLG_" + item2.Id + "_TITLE", item2.Titulo);
			Terminos.Clave("DLG_" + item2.Id + "_TEXT", item2.Texto);
			for (int num2 = 0; num2 < item2.Opciones.Count; num2++)
			{
				Terminos.Clave($"DLG_{item2.Id}_OPT{num2}", item2.Opciones[num2].Texto);
			}
		}
		Terminos.Confirmar();
		Dcamp.Dialogo dialogo = dcamp.Dialogo_(Guion.Texto(p, "start")) ?? list[0];
		Bootstrap.Log($"  escena propia: {list.Count} cuadro(s), empieza en <{dialogo.Id}>");
		if (!Conversacion.Mostrar(dcamp, dialogo, null))
		{
			Anotar(dialogo.Texto ?? "");
		}
	}

	internal static bool Empezar(Dmap m, List<Dmap.Accion> lista, Dictionary<string, int> vars, Guion.Contexto ctx)
	{
		Corrida corrida = new Corrida(m, vars, ctx);
		corrida.Meter(lista);
		return Seguir(corrida);
	}

	private static bool Seguir(Corrida c)
	{
		return Guion.Tramo(c.Contexto, () => Avanzar(c));
	}

	private static bool Avanzar(Corrida c)
	{
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected Obj, but got Unknown
		while (c.Pila.Count > 0)
		{
			if (Enemigos.CorridaAnulada(c)) { return false; } // v0.1.14C.067: si un «Atrás» anuló el disparo dueño de esta Corrida, los pasos restantes (p.ej. un `spawnGroup`) no se ejecutan ni llegan a `PoblarAhora`.
			Corrida.Marco marco = c.Pila[c.Pila.Count - 1];
			if (marco.Pos >= marco.Lista.Count)
			{
				c.Pila.RemoveAt(c.Pila.Count - 1);
				continue;
			}
			Dmap.Accion accion = marco.Lista[marco.Pos++];
			if (accion == null)
			{
				continue;
			}
			if (accion.Id == "wait")
			{
				DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
				if ((UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null)
				{
					continue;
				}
				float num = Guion.Entero(accion.Params, "seconds", 1);
				Contar();
				((MonoBehaviour)anfitrion).StartCoroutine(Pausa(c, (object)new WaitForSeconds(num), "esperar"));
				return false;
			}
			if (accion.Id == "revealTiles" || accion.Id == "revealRoom")
			{
				IEnumerator enumerator = null;
				try
				{
					enumerator = Tablero.RevelarParaEsperar(Guion.Texto(accion.Params, "group"));
				}
				catch (Exception ex)
				{
					Bootstrap.Log("la acción <" + accion.Id + "> falló: " + ex.Message);
				}
				if (enumerator == null)
				{
					continue;
				}
				Contar();
				((MonoBehaviour)DescentForgeRuntime.Anfitrion).StartCoroutine(Pausa(c, enumerator, "abrir sala"));
				return false;
			}
			if (accion.Id == "runTrigger" || accion.Id == "fireTrigger")
			{
				Corrida corrida = c;
				bool flag = true;
				try
				{
					flag = Guion.LanzarYEsperar(Guion.Texto(accion.Params, "trigger"), c.Contexto, () =>
					{
						Enemigos.Soltar(corrida);
						if (corrida.Epoca != Partida.Epoca || !Guion.EnMarcha || Guion.MapaEnCurso != corrida.Mapa)
						{
							Guion.Abandonar(corrida.Contexto);
						}
						else
						{
							Seguir(corrida);
						}
					});
				}
				catch (Exception ex2)
				{
					Bootstrap.Log("la acción <" + accion.Id + "> falló: " + ex2.Message);
				}
				if (flag)
				{
					Cortar(c, accion.Id);
					continue;
				}
				Contar();
				Retener(c);
				return false;
			}
			if (accion.Id == "focusCamera" || accion.Id == "resetCamera")
			{
				try
				{
					DeLaEscena(accion);
				}
				catch (Exception exCam)
				{
					Bootstrap.Log("la acción <" + accion.Id + "> falló: " + exCam.Message);
				}
				Contar();
				if ((UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion != (UnityEngine.Object)null)
				{
					Retener(c, null);
					((MonoBehaviour)DescentForgeRuntime.Anfitrion).StartCoroutine(Pausa(c, (object)new WaitForSeconds(0.5f), "camara"));
					return false;
				}
				continue;
			}
			if (accion.Id == "showMessage" && (UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion != (UnityEngine.Object)null)
			{
				Corrida corrida2 = c;
				bool enLaLlamada = true;
				bool yaCerrado = false;
				Guion.EstadoGuion captura = Guion.CapturarEstado(); // v0.1.14C.051 (Fase 6): estado narrativo previo al cuadro; «Atrás» lo restaura.
				try
				{
					Decir(Guion.Texto(accion.Params, "text"), () =>
					{
						Guion.AccionAvanzada(); // v0.1.14C.055: ficha usada → abre/renueva el registro vivo de acciones; «Atrás» la deshacerá entera.
						if (enLaLlamada)
						{
							yaCerrado = true;
						}
						else
						{
							Enemigos.Soltar(corrida2);
							if (corrida2.Epoca != Partida.Epoca || !Guion.EnMarcha || Guion.MapaEnCurso != corrida2.Mapa)
							{
								Guion.Abandonar(corrida2.Contexto);
							}
							else
							{
								Seguir(corrida2);
							}
						}
					}, () =>
					{
						if (!Guion.DeshacerAccionActual()) { Guion.RestaurarEstado(captura); } // v0.1.14C.055: deshacer completo si hay acción viva; si no, restaura clásico [051]
						Bootstrap.Log("<back>: mensaje deshecho");
					});
				}
				catch (Exception ex3)
				{
					Bootstrap.Log("la acción <" + accion.Id + "> falló: " + ex3.Message);
					yaCerrado = true;
				}
				finally
				{
					enLaLlamada = false;
				}
				if (yaCerrado)
				{
					continue;
				}
				Contar();
				Retener(c);
				return false;
			}
			if (PREGUNTAS.Contains(accion.Id) && (UnityEngine.Object)(object)DescentForgeRuntime.Anfitrion != (UnityEngine.Object)null)
			{
				Pregunta pregunta = new Pregunta();
				int num2 = ++_fichas;
				pregunta.Ficha = "p" + num2;
				pregunta.Corrida = c;
				pregunta.Ramas = Ramas(accion.Params);
				pregunta.Objeto = Guion.ObjetoPreguntando;
				Pregunta pregunta2 = pregunta;
				Corrida actual = _actual;
				Pregunta preguntaNueva = _preguntaNueva;
				_actual = c;
				_preguntaNueva = pregunta2;
				try
				{
					Una(c.Mapa, accion, c.Vars);
				}
				catch (Exception ex4)
				{
					Bootstrap.Log("la acción <" + accion.Id + "> falló: " + ex4.Message);
				}
				finally
				{
					_actual = actual;
					_preguntaNueva = preguntaNueva;
				}
				if (!PreguntasAbiertas.ContainsKey(pregunta2.Ficha))
				{
					continue;
				}
				Contar();
				Retener(c, pregunta2.Ramas);
				return false;
			}
			Corrida actual2 = _actual;
			_actual = c;
			try
			{
				Una(c.Mapa, accion, c.Vars);
			}
			catch (Exception ex5)
			{
				Bootstrap.Log("la acción <" + accion.Id + "> falló: " + ex5.Message);
			}
			finally
			{
				_actual = actual2;
			}
			Cortar(c, accion.Id);
		}
		Contar();
		return true;
	}

	private static void Cortar(Corrida c, string porQue)
	{
		if (!Guion.EnMarcha)
		{
			int num = c.Pila.Sum((Corrida.Marco m) => Math.Max(0, m.Lista.Count - m.Pos));
			if (num > 0)
			{
				Bootstrap.Log($"la partida ha acabado (<{porQue}>): {num} acción(es) detrás no se hacen");
			}
			c.Pila.Clear();
		}
	}

	private static void Contar()
	{
		if (Pendientes.Count != 0)
		{
			string texto = Textos.T("en_la_mesa") + "\n\n" + string.Join("\n", Pendientes);
			Pendientes.Clear();
			if (!Conversacion.Aviso(texto, null))
			{
				Bootstrap.Log("no hay cuadro donde decirlo; queda solo en el log");
			}
		}
	}

	private static IEnumerator Pausa(Corrida c, object espera, string que)
	{
		Retener(c);
		try
		{
			yield return espera;
		}
		finally
		{
			Enemigos.Soltar(c);
		}
		if (Partida.Guardando())
		{
			Bootstrap.Log("<" + que + ">: el juego está guardando; lo que queda espera");
			while (Partida.Guardando())
			{
				yield return null;
			}
		}
		if (que == "abrir sala" && Tablero.ConsumirPlegar()) // [042] <back> dobló la revelación que esperábamos
		{
			int num = c.Pila.Sum((Corrida.Marco m) => Math.Max(0, m.Lista.Count - m.Pos));
			Bootstrap.Log("<" + que + ">: <back> dobló la revelación; las " + num + " acción(es) restantes no se hacen");
			c.Pila.Clear(); // mismo protocolo que Cortar cuando el juego termina
			Guion.Abandonar(c.Contexto); // [042] libera la plaza <en curso> del trigger; sin esto, un nuevo disparo se queda <en cola: el anterior aún no ha terminado> para siempre
		}
		else if (c.Epoca != Partida.Epoca || !Guion.EnMarcha || Guion.MapaEnCurso != c.Mapa)
		{
			Bootstrap.Log("<" + que + ">: el mapa ya no es el mismo; el resto no se hace");
			Guion.Abandonar(c.Contexto);
		}
		else
		{
			Seguir(c);
		}
	}

	internal static IEnumerable<Dmap.Accion> TodasLasAcciones(Dmap.Trigger t)
	{
		Stack<(Dmap.Accion A, int Hondo)> pila = new Stack<(Dmap.Accion, int)>();
		List<Dmap.Accion>[] array = new List<Dmap.Accion>[2]
		{
			t?.SiNo,
			t?.Acciones
		};
		for (int i = 0; i < array.Length; i++)
		{
			foreach (Dmap.Accion item in Enumerable.Reverse(array[i] ?? new List<Dmap.Accion>()))
			{
				pila.Push((item, 0));
			}
		}
		while (pila.Count > 0)
		{
			var (a, hondo) = pila.Pop();
			if (a == null)
			{
				continue;
			}
			yield return a;
			if (hondo > 8)
			{
				continue;
			}
			List<Dmap.Accion> list = new List<Dmap.Accion>();
			if (a.Id == "if")
			{
				list.AddRange(Clausulas<Dmap.Accion>(a.Params, "then") ?? new List<Dmap.Accion>());
				list.AddRange(Clausulas<Dmap.Accion>(a.Params, "actions") ?? new List<Dmap.Accion>());
				list.AddRange(Clausulas<Dmap.Accion>(a.Params, "else") ?? new List<Dmap.Accion>());
			}
			else if (PREGUNTAS.Contains(a.Id))
			{
				foreach (List<Dmap.Accion> item2 in Ramas(a.Params))
				{
					list.AddRange(item2);
				}
			}
			for (int num = list.Count - 1; num >= 0; num--)
			{
				pila.Push((list[num], hondo + 1));
			}
		}
	}

	private static void Retener(Corrida c, IEnumerable<List<Dmap.Accion>> ramas = null)
	{
		Generacion generacion = new Generacion();
		HashSet<string> vistos = new HashSet<string>();
		foreach (Corrida.Marco item in c.Pila)
		{
			Generados(item.Lista.Skip(item.Pos), generacion, vistos, 0, c.Mapa);
		}
		foreach (List<Dmap.Accion> item2 in ramas ?? Enumerable.Empty<List<Dmap.Accion>>())
		{
			Generados(item2, generacion, vistos, 1, c.Mapa);
		}
		Enemigos.Retener(c, generacion.Grupos, generacion.N);
	}

	private static void Generados(IEnumerable<Dmap.Accion> lista, Generacion r, HashSet<string> vistos, int hondo, Dmap m)
	{
		if (lista == null || hondo > 8)
		{
			return;
		}
		foreach (Dmap.Accion listum in lista)
		{
			if (listum == null)
			{
				continue;
			}
			switch (listum.Id)
			{
			case "spawnGroup":
			{
				string g = Guion.Texto(listum.Params, "group") ?? "";
				r.Grupos.Add(g);
				r.N += Enumerable.Count(m?.Contenido?.Enemigos ?? new List<Dmap.EnemySpawn>(), (Dmap.EnemySpawn e) => e != null && string.Equals(e.Grupo ?? "", g, StringComparison.OrdinalIgnoreCase));
				break;
			}
			case "spawnEnemyAt":
				r.Grupos.Add(Guion.Texto(listum.Params, "group") ?? "");
				r.N += Math.Max(1, Guion.Entero(listum.Params, "count", 1));
				break;
			case "spawnRandom":
				r.Grupos.Add(Guion.Texto(listum.Params, "group") ?? "");
				r.N += Math.Max(0, Guion.Entero(listum.Params, "count", Guion.Entero(listum.Params, "n", 1)));
				break;
			case "showChoice":
			case "askYesNo":
			case "showChallenge":
			case "showVirtueChoice":
				foreach (List<Dmap.Accion> item in Ramas(listum.Params))
				{
					Generados(item, r, vistos, hondo + 1, m);
				}
				break;
			case "if":
				Generados(Clausulas<Dmap.Accion>(listum.Params, "then"), r, vistos, hondo + 1, m);
				Generados(Clausulas<Dmap.Accion>(listum.Params, "actions"), r, vistos, hondo + 1, m);
				Generados(Clausulas<Dmap.Accion>(listum.Params, "else"), r, vistos, hondo + 1, m);
				break;
			case "runTrigger":
			case "fireTrigger":
			{
				Dmap.Trigger trigger = Guion.TriggerPorId(Guion.Texto(listum.Params, "trigger"));
				if (trigger != null && vistos.Add(trigger.Id ?? ""))
				{
					Generados(trigger.Acciones, r, vistos, hondo + 1, m);
					Generados(trigger.SiNo, r, vistos, hondo + 1, m);
				}
				break;
			}
			}
		}
	}

	private static void Una(Dmap m, Dmap.Accion a, Dictionary<string, int> vars)
	{
		if (!DeEnemigos(m, a) && !DelTablero(a) && !DeObjetos(a) && !DeHeroes(a) && !DeLaEscena(a) && !DePreguntas(a) && !DelGuion(a, vars) && !DeLaAmpliacion(m, a, vars))
		{
			if (AccionesDeMesa.Ids.Contains(a.Id))
			{
				Pedir(a);
			}
			else
			{
				Bootstrap.Log("acción <" + a.Id + "> desconocida: se salta");
			}
		}
	}

	private static bool DeEnemigos(Dmap m, Dmap.Accion a)
	{
		//IL_0a8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c6a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c5a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aaa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aae: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f65: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f6a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f74: Expected Obj, but got Unknown
		//IL_0f7d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f83: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a03: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a06: Invalid comparison between Unknown and I4
		//IL_0a08: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a0c: Invalid comparison between Unknown and I4
		//IL_0a0e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a12: Invalid comparison between Unknown and I4
		//IL_0d47: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a16: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "spawnGroup":
		{
			string grupo = Guion.Texto(p, "group");
			List<Dmap.EnemySpawn> list7 = (m.Contenido?.Enemigos ?? new List<Dmap.EnemySpawn>()).Where((Dmap.EnemySpawn e) => e.Grupo == grupo).ToList();
			if (list7.Count == 0)
			{
				Bootstrap.Log("grupo <" + grupo + "> vacío");
				return true;
			}
			Bootstrap.Log($"generando el grupo <{grupo}> ({list7.Count} enemigos)");
			Enemigos.PoblarAhora(list7);
			return true;
		}
		case "spawnEnemyAt":
		{
			string id = Guion.Texto(p, "enemy");
			if (string.IsNullOrEmpty(id))
			{
				return true;
			}
			int num5 = Math.Max(1, Guion.Entero(p, "count", 1));
			List<Dmap.EnemySpawn> list2 = new List<Dmap.EnemySpawn>();
			int[] celdaPedida = Celda(p, "cell");
			Dmap.EnemySpawn enemySpawn = ((celdaPedida == null) ? null : (m.Contenido?.Enemigos ?? new List<Dmap.EnemySpawn>()).FirstOrDefault((Dmap.EnemySpawn e) => e != null && e.Enemigo == id && e.Pos != null && e.Pos.Length >= 2 && e.Pos[0] == celdaPedida[0] && e.Pos[1] == celdaPedida[1]));
			for (int num6 = 0; num6 < num5; num6++)
			{
				list2.Add((num6 == 0 && enemySpawn != null) ? enemySpawn : new Dmap.EnemySpawn
				{
					Enemigo = id,
					Pos = celdaPedida,
					Grupo = Guion.Texto(p, "group")
				});
			}
			Enemigos.PoblarAhora(list2);
			return true;
		}
		case "spawnRandom":
		{
			int num9 = Guion.Entero(p, "count", Guion.Entero(p, "n", 1));
			List<Dmap.EnemySpawn> list3 = new List<Dmap.EnemySpawn>();
			GameData instance3 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val7 = ((instance3 != null) ? instance3.Data : null);
			List<EnemyTypes> reserva = val7?.EnemyReserveList;
			List<EnemyTypes> vetadosPorTipo = val7?.EnemyRandSpawnBlockList;
			List<string> vetados = val7?.EnemyModelRandSpawnBlockList;
			HashSet<string> delMapa = new HashSet<string>(from e in m.Contenido?.Enemigos ?? new List<Dmap.EnemySpawn>()
				select e?.Enemigo into x
				where !string.IsNullOrEmpty(x)
				select x);
			bool hayReserva = reserva != null && reserva.Count > 0;
			List<EnemyModel> list4 = (from e in (from e in UserCollectionManager.GetEnemies(true)
					where hayReserva || delMapa.Count == 0 || delMapa.Contains(((ModelBase)e).Id)
					select e).Where((EnemyModel e) =>
				{
					//IL_001c: Unknown result type (might be due to invalid IL or missing references)
					return reserva == null || reserva.Count == 0 || reserva.Contains(e.Type);
				}).Where((EnemyModel e) =>
				{
					//IL_000f: Unknown result type (might be due to invalid IL or missing references)
					return vetadosPorTipo == null || !vetadosPorTipo.Contains(e.Type);
				})
				where vetados == null || !vetados.Contains(((ModelBase)e).Id)
				select e).ToList();
			if (list4.Count == 0)
			{
				Bootstrap.Log("generación al azar: no queda ningún enemigo que pueda salir");
			}
			List<int[]> list5 = CasillasDe(p).Select((Transform t) =>
			{
				//IL_0009: Unknown result type (might be due to invalid IL or missing references)
				//IL_001c: Unknown result type (might be due to invalid IL or missing references)
				return new int[2]
				{
					Mathf.RoundToInt(t.position.x),
					-Mathf.RoundToInt(t.position.z)
				};
			}).ToList();
			for (int num10 = 0; num10 < num9; num10++)
			{
				if (list4.Count <= 0)
				{
					break;
				}
				EnemyModel val8 = list4[UnityEngine.Random.Range(0, list4.Count)];
				list3.Add(new Dmap.EnemySpawn
				{
					Enemigo = ((ModelBase)val8).Id,
					Grupo = Guion.Texto(p, "group"),
					Pos = ((list5.Count > 0) ? list5[UnityEngine.Random.Range(0, list5.Count)] : null)
				});
			}
			Enemigos.PoblarAhora(list3);
			return true;
		}
		case "removeGroup":
		{
			string text = Guion.Texto(p, "group");
			_ = SingletonBehaviour<GameController>.Instance;
			foreach (SerializedEnemy item in (SingletonBehaviour<GameData>.Instance.Data.Enemies ?? new List<SerializedEnemy>()).ToList())
			{
				if (Guion.GrupoDe.TryGetValue(item.GUID, out var value) && value == text)
				{
					Quitar(item);
				}
			}
			return true;
		}
		case "removeAllEnemies":
			_ = SingletonBehaviour<GameController>.Instance;
			foreach (SerializedEnemy item2 in (SingletonBehaviour<GameData>.Instance.Data.Enemies ?? new List<SerializedEnemy>()).ToList())
			{
				Quitar(item2);
			}
			return true;
		case "removeEnemy":
			Guion.Texto(p, "enemy");
			foreach (SerializedEnemy item3 in EnemigosDe(p).ToList())
			{
				Quitar(item3);
			}
			return true;
		case "damageEnemy":
		case "healEnemy":
		{
			int num3 = Guion.Entero(p, "amount", Guion.Entero(p, "n", 1));
			bool flag = a.Id == "healEnemy";
			List<SerializedEnemy> list = (from x in EnemigosDe(p)
				orderby x.Health
				select x).ThenBy((SerializedEnemy x) => x.GUID, StringComparer.Ordinal).ToList();
			if (list.Count == 0)
			{
				Bootstrap.Log("  " + a.Id + ": no hay ningún enemigo así");
				return true;
			}
			foreach (SerializedEnemy item4 in list)
			{
				int health = item4.Health;
				int num4 = Mathf.Clamp(health + (flag ? num3 : (-num3)), -99, item4.StartingHealth);
				if (num4 != health)
				{
					SingletonBehaviour<GameData>.Instance.SetDirty();
					item4.Health = num4;
				}
				object[] array = new object[4] { a.Id, null, null, null };
				EnemyModel model = item4.Model;
				array[1] = ((model != null) ? ((ModelBase)model).Id : null) ?? item4.ModelId;
				array[2] = health;
				array[3] = num4;
				Bootstrap.Log(string.Format("  {0} <{1}>: {2} → {3}", array) + $" (de {item4.StartingHealth})");
				if (item4.Health <= 0)
				{
					Morir(item4);
				}
				else
				{
					RefrescarEnemigo(item4);
				}
			}
			return true;
		}
		case "applyConditionEnemy":
		case "applyConditionGroup":
		{
			string estado = Guion.Texto(p, "condition");
			foreach (SerializedEnemy item5 in EnemigosDe(p))
			{
				Estado(item5, estado, valor: true);
			}
			return true;
		}
		case "clearConditions":
			foreach (SerializedEnemy item6 in EnemigosDe(p))
			{
				foreach (SerializedEnemy.BoolFields value2 in Enum.GetValues(typeof(SerializedEnemy.BoolFields)))
				{
					if (((object)value2/*cast due to constrained. prefix*/).ToString().StartsWith("Is") && (int)value2 != 6 && (int)value2 != 105 && (int)value2 != 107)
					{
						SerializedEnemy.SetBoolField(item6, value2, false);
					}
				}
			}
			return true;
		case "addWeakness":
		case "addResistance":
		{
			if (!Enum.TryParse<DamageTraits>(Guion.Texto(p, "trait"), true, out DamageTraits result))
			{
				Pedir(a);
				return true;
			}
			EnemyTraitType val4 = (EnemyTraitType)((a.Id == "addWeakness") ? 1 : (-1));
			foreach (SerializedEnemy item7 in EnemigosDe(p))
			{
				item7.AdditionalWeaknessesAndResistances.Add(new AppliedDamageTrait(val4, result));
			}
			return true;
		}
		case "renameEnemy":
		{
			string texto = Guion.Texto(p, "name");
			foreach (SerializedEnemy item8 in EnemigosDe(p))
			{
				item8.KeyName = Terminos.Clave("ENEMIGO_" + item8.GUID, texto);
				item8.IsNamed = true;
			}
			SingletonBehaviour<UIGame>.Instance.SetDirty();
			return true;
		}
		case "enemyDropsLoot":
		{
			string text2 = Guion.Texto(p, "enemy");
			int puntos = Guion.Entero(p, "points", 3);
			SerializedEnemy val10 = EnemigosDe(p).FirstOrDefault();
			Bootstrap.Log("  botín de <" + (text2 ?? "?") + ">");
			string text3 = ((val10 != null) ? Botin.DeEnemigo(val10, puntos) : null);
			if (text3 == null)
			{
				text3 = Botin.Repartir(new Dmap.Botin
				{
					Modo = "random",
					Puntos = puntos
				});
			}
			if (!string.IsNullOrEmpty(text3))
			{
				Botin.Contar(Textos.T("botin_titulo"), text3, (string t, string x, Action cerrar) =>
				{
					Decir(t + "\n\n" + x, cerrar);
				});
			}
			return true;
		}
		case "addEnemyToReserve":
		case "removeEnemyFromReserve":
		{
			EnemyModel enemy2 = UserCollectionManager.GetEnemy(Guion.Texto(p, "enemy"), true);
			GameData instance5 = SingletonBehaviour<GameData>.Instance;
			List<EnemyTypes> list6 = ((instance5 == null) ? null : instance5.Data?.EnemyReserveList);
			if ((UnityEngine.Object)(object)enemy2 == (UnityEngine.Object)null || list6 == null)
			{
				Pedir(a);
				return true;
			}
			if (a.Id == "addEnemyToReserve")
			{
				list6.Add(enemy2.Type);
			}
			else
			{
				list6.Remove(enemy2.Type);
			}
			return true;
		}
		case "blockRandomSpawn":
		case "unblockRandomSpawn":
		{
			GameData instance4 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val9 = ((instance4 != null) ? instance4.Data : null);
			EnemyModel enemy = UserCollectionManager.GetEnemy(Guion.Texto(p, "enemy"), false);
			if (val9?.EnemyModelRandSpawnBlockList == null || (UnityEngine.Object)(object)enemy == (UnityEngine.Object)null)
			{
				Pedir(a);
				return true;
			}
			if (a.Id == "blockRandomSpawn")
			{
				FFGTools.AddUniqueItem<string>((ICollection<string>)val9.EnemyModelRandSpawnBlockList, ((ModelBase)enemy).Id);
				Bootstrap.Log("  <" + ((ModelBase)enemy).Id + "> ya no sale en las generaciones al azar");
			}
			else if (val9.EnemyModelRandSpawnBlockList.Remove(((ModelBase)enemy).Id))
			{
				Bootstrap.Log("  <" + ((ModelBase)enemy).Id + "> vuelve a poder salir al azar");
			}
			else
			{
				List<EnemyTypes> enemyRandSpawnBlockList = val9.EnemyRandSpawnBlockList;
				if (enemyRandSpawnBlockList != null && enemyRandSpawnBlockList.Contains(enemy.Type))
				{
					Bootstrap.Log("  <" + ((ModelBase)enemy).Id + "> sigue sin poder salir: el veto no es suyo, es de todo su tipo de figura y no lo puso este mapa");
				}
				else
				{
					Bootstrap.Log("  <" + ((ModelBase)enemy).Id + "> no estaba vetado; no hay nada que levantar");
				}
			}
			return true;
		}
		case "reduceThreat":
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val3 = ((instance != null) ? instance.Data : null);
			if (val3 == null)
			{
				Pedir(a);
				return true;
			}
			int num = Guion.Entero(p, "amount", 0);
			int activePlayerCount = val3.ActivePlayerCount;
			foreach (SerializedEnemy item9 in EnemigosDe(p))
			{
				if (item9?.ThreatValues != null)
				{
					for (int num2 = 0; num2 < activePlayerCount && num2 < item9.ThreatValues.Length; num2++)
					{
						item9.ThreatValues[num2] = ((num > 0) ? Math.Max(0, item9.ThreatValues[num2] - num) : (item9.ThreatValues[num2] / 2));
					}
				}
			}
			return true;
		}
		case "setEnemyTarget":
		{
			GameData instance2 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val5 = ((instance2 != null) ? instance2.Data : null);
			if (val5?.ActivePlayers == null)
			{
				Pedir(a);
				return true;
			}
			string heroe = Guion.Texto(p, "hero");
			int num7 = val5.ActivePlayers.FindIndex((SerializedPlayer h) => h != null && h.HeroId == heroe);
			if (num7 < 0)
			{
				num7 = 0;
			}
			foreach (SerializedEnemy item10 in EnemigosDe(p))
			{
				if (item10?.ThreatValues != null && num7 < item10.ThreatValues.Length)
				{
					int num8 = item10.ThreatValues.Max();
					item10.ThreatValues[num7] = num8 + 1;
					item10.TargetPlayerIndex = num7;
				}
			}
			return true;
		}
		case "showEnemyActivation":
		{
			SerializedEnemy val = EnemigosDe(p).FirstOrDefault((SerializedEnemy x) => x != null && x.Health > 0);
			if (val == null)
			{
				Pedir(a);
				return true;
			}
			try
			{
				EnemyActivationRequest val2 = new EnemyActivationRequest
				{
					Enemy = val
				};
				SingletonBehaviour<UIGame>.Instance.ShowEnemyActivation(val2, default(EnemyActivationSettings));
			}
			catch (Exception ex)
			{
				Bootstrap.Log("carta de activación: " + ex.Message);
				Pedir(a);
			}
			return true;
		}
		default:
			return false;
		}
	}

	private static IEnumerable<SerializedEnemy> EnemigosDe(Dictionary<string, object> p)
	{
		string slot = Guion.Texto(p, "slot");
		if (string.IsNullOrEmpty(slot))
		{
			return EnemigosDe(Guion.Texto(p, "enemy"), Guion.Texto(p, "group"));
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		List<SerializedEnemy> list = (((instance != null) ? instance.Data : null)?.Enemies ?? new List<SerializedEnemy>()).Where((SerializedEnemy e) => e != null && Guion.EntradaDe.TryGetValue(e.GUID, out var value) && string.Equals(value, slot, StringComparison.OrdinalIgnoreCase)).ToList();
		if (list.Count == 0)
		{
			Bootstrap.Log("  el enemigo <" + slot + "> no está en juego: nada que hacer");
		}
		return list;
	}

	private static IEnumerable<SerializedEnemy> EnemigosDe(string id, string grupo)
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		if (val?.Enemies == null)
		{
			yield break;
		}
		foreach (SerializedEnemy item in val.Enemies.ToList())
		{
			if (item == null)
			{
				continue;
			}
			if (!string.IsNullOrEmpty(id))
			{
				EnemyModel model = item.Model;
				if (((model != null) ? ((ModelBase)model).Id : null) != id)
				{
					continue;
				}
			}
			if (string.IsNullOrEmpty(grupo) || (Guion.GrupoDe.TryGetValue(item.GUID, out var value) && !(value != grupo)))
			{
				yield return item;
			}
		}
	}

	private static void Quitar(SerializedEnemy e)
	{
		if (e == null)
		{
			return;
		}
		try
		{
			Guion.Retirado(e.GUID);
			SingletonBehaviour<GameController>.Instance.RemoveEnemy(e);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo quitar el enemigo: " + ex.Message);
		}
	}

	public static void Derrotar(SerializedEnemy e)
	{
		Morir(e);
	}

	private static void Morir(SerializedEnemy e)
	{
		if (e == null || _bajas.Any((SerializedEnemy x) => x != null && x.GUID == e.GUID))
		{
			return;
		}
		_bajas.Enqueue(e);
		EnemyModel model = e.Model;
		Bootstrap.Log("  ha caído: <" + (((model != null) ? ((ModelBase)model).Id : null) ?? e.ModelId) + ">");
		if (_dandoBajas)
		{
			return;
		}
		DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
		if ((UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null)
		{
			while (_bajas.Count > 0)
			{
				MorirYa(_bajas.Dequeue());
			}
		}
		else
		{
			_dandoBajas = true;
			((MonoBehaviour)anfitrion).StartCoroutine(DarBajas(Partida.Epoca));
		}
	}

	private static IEnumerator DarBajas(int epoca)
	{
		try
		{
			while (_bajas.Count > 0)
			{
				if (epoca != Partida.Epoca)
				{
					_bajas.Clear();
					break;
				}
				float antes = Time.unscaledTime;
				float avisoEn = 30f;
				string quien;
				while (epoca == Partida.Epoca && (PilaOcupada(out quien) || Conversacion.HayCuadro || Partida.Guardando()))
				{
					if (Time.unscaledTime - antes > avisoEn)
					{
						Bootstrap.Log($"  la baja sigue esperando a que el juego termine ({avisoEn:0}s): {quien}");
						avisoEn += 30f;
					}
					yield return null;
				}
				if (epoca != Partida.Epoca)
				{
					_bajas.Clear();
					break;
				}
				SerializedEnemy e = _bajas.Dequeue();
				SerializedEnemy val = Actual(e);
				if (val == null)
				{
					EnemyModel model = e.Model;
					Bootstrap.Log("  baja: <" + (((model != null) ? ((ModelBase)model).Id : null) ?? e.ModelId) + "> ya no estaba en juego; nada que hacer");
					continue;
				}
				e = val;
				object[] array = new object[4];
				EnemyModel model2 = e.Model;
				array[0] = ((model2 != null) ? ((ModelBase)model2).Id : null) ?? e.ModelId;
				array[1] = e.GUID;
				array[2] = Enemigos_();
				array[3] = _bajas.Count;
				Bootstrap.Log(string.Format("  baja: <{0}> ({1}); en juego {2}, quedan {3} en cola", array));
				MorirYa(e);
				float desde = Time.unscaledTime;
				float sacadoEn = -1f;
				bool avisado = false;
				bool avisado120 = false;
				while (epoca == Partida.Epoca)
				{
					float num = Time.unscaledTime - desde;
					bool flag = PilaOcupada(out var quien2);
					bool flag2 = SigueEnJuego(e);
					if (!flag2 && !flag)
					{
						break;
					}
					if (flag2 && !flag && num > 1.5f)
					{
						if (sacadoEn < 0f)
						{
							EnemyModel model3 = e.Model;
							Bootstrap.Log("  <" + (((model3 != null) ? ((ModelBase)model3).Id : null) ?? e.ModelId) + "> sigue en la lista y el juego ya ha terminado; se le saca de la partida, como hace el juego");
							try
							{
								SingletonBehaviour<GameController>.Instance.RemoveEnemy(Actual(e) ?? e);
							}
							catch (Exception ex)
							{
								Bootstrap.Log("sacándolo de la partida: " + ex.Message);
							}
							sacadoEn = Time.unscaledTime;
							Bootstrap.Log($"  tras sacarlo: sigue en la lista={SigueEnJuego(e)}, en juego {Enemigos_()}");
						}
						else if (Time.unscaledTime - sacadoEn > 1f)
						{
							Bootstrap.Log("  no sale de la lista ni sacándolo; se sigue con la siguiente baja");
							break;
						}
					}
					if (flag && !avisado && num > 5f)
					{
						avisado = true;
						Bootstrap.Log("  la baja espera a que el juego termine: " + quien2);
					}
					if (num > 120f && !avisado120)
					{
						avisado120 = true;
						Bootstrap.Log($"  la baja lleva 120s sin resolverse (ocupado={flag}, sigue={flag2}); se sigue esperando");
					}
					yield return null;
				}
				bool flag3 = false;
				try
				{
					GameData instance = SingletonBehaviour<GameData>.Instance;
					flag3 = ((instance == null) ? ((bool?)null) : instance.Data?.Enemies?.Any((SerializedEnemy x) => x != null && x.GUID == e.GUID)) == true;
				}
				catch
				{
				}
				string[] array2 = new string[5] { "  baja resuelta: <", null, null, null, null };
				EnemyModel model4 = e.Model;
				array2[1] = ((model4 != null) ? ((ModelBase)model4).Id : null) ?? e.ModelId;
				array2[2] = ">; en juego ";
				array2[3] = Enemigos_();
				array2[4] = (flag3 ? " — OJO: su GUID sigue en la lista (¿partida restaurada?)" : "");
				Bootstrap.Log(string.Concat(array2));
				yield return null;
			}
		}
		finally
		{
			_dandoBajas = false;
		}
	}

	private static string Enemigos_()
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies);
			int num = -1;
			try
			{
				num = SingletonBehaviour<UIGame>.Instance?.EnemyMenu?.MiniTabs?.Count ?? (-1);
			}
			catch
			{
			}
			return (list == null) ? "?" : string.Format("{0} [fichas {1}] ({2})", list.Count, num, string.Join(", ", list.Select((SerializedEnemy x) => (x?.ModelId ?? "?") + "#" + (((x != null) ? x.GUID : null) ?? "").Substring(0, Math.Min(4, (((x != null) ? x.GUID : null) ?? "").Length)))));
		}
		catch
		{
			return "?";
		}
	}

	private static bool SigueEnJuego(SerializedEnemy e)
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies);
			return list != null && e != null && list.Any((SerializedEnemy x) => x != null && x.GUID == e.GUID);
		}
		catch
		{
			return false;
		}
	}

	private static SerializedEnemy Actual(SerializedEnemy e)
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies);
			return (list == null || e == null) ? null : list.FirstOrDefault((SerializedEnemy x) => x != null && x.GUID == e.GUID);
		}
		catch
		{
			return null;
		}
	}

	private static bool PilaOcupada(out string quien)
	{
		quien = "";
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			ProcessingStack val = ((instance != null) ? instance.ProcessStack : null);
			if (val == null || !val.IsProcessing)
			{
				return false;
			}
			IProcess currentProcess = val.CurrentProcess;
			IProcess obj = ((currentProcess is UnityEngine.Object) ? currentProcess : null);
			quien = ((obj != null) ? ((UnityEngine.Object)obj).name : null) ?? ((object)currentProcess)?.GetType().Name ?? "?";
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static DialogueTreeController MorirYa(SerializedEnemy e)
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			GameController instance2 = SingletonBehaviour<GameController>.Instance;
			try
			{
				if (instance != null)
				{
					FeatsController featController = instance.FeatController;
					if (featController != null)
					{
						featController.ProgressEnemyDefeated(e, (SerializedPlayer)null, false);
					}
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("hazañas: " + ex.Message);
			}
			DialogueTreeController enemyDefeatedDT = instance2.GetEnemyDefeatedDT(e);
			if ((UnityEngine.Object)(object)enemyDefeatedDT != (UnityEngine.Object)null)
			{
				((GraphOwner)enemyDefeatedDT).blackboard.SetValue("EnemyGUID", (object)e.GUID);
				((IProcess)enemyDefeatedDT).Context = e;
				instance.ProcessStack.Schedule((IProcess)(object)enemyDefeatedDT, (Component)(object)enemyDefeatedDT, true);
				return enemyDefeatedDT;
			}
			Bootstrap.Log("  sin árbol de derrota; se usa la derrota manual del juego");
			instance2.PerformManualEnemyDefeat(e);
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("no puedo darlo por muerto: " + ex2.Message);
		}
		return null;
	}

	private static void RefrescarEnemigo(SerializedEnemy e)
	{
		try
		{
			EnemyView instance = SingletonBehaviour<EnemyView>.Instance;
			if (instance != null)
			{
				EnemyPreview preview = instance.GetPreview(e);
				if (preview != null)
				{
					preview.SyncTo(e);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("peana del enemigo: " + ex.Message);
		}
		try
		{
			UIGame instance2 = SingletonBehaviour<UIGame>.Instance;
			if (instance2 == null)
			{
				return;
			}
			UIEnemyMenu enemyMenu = instance2.EnemyMenu;
			if (enemyMenu != null)
			{
				UIEnemyMiniTab miniTab = enemyMenu.GetMiniTab(e);
				if (miniTab != null)
				{
					miniTab.SyncTo(e);
				}
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("pestaña del enemigo: " + ex2.Message);
		}
	}

	private static void Estado(SerializedEnemy e, string estado, bool valor)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (!string.IsNullOrEmpty(estado))
		{
			if (!Enum.TryParse<SerializedEnemy.BoolFields>("Is" + estado, true, out SerializedEnemy.BoolFields result) && !Enum.TryParse<SerializedEnemy.BoolFields>(estado, true, out result))
			{
				Bootstrap.Log("estado desconocido: " + estado);
			}
			else
			{
				SerializedEnemy.SetBoolField(e, result, valor);
			}
		}
	}

	private static bool DeLaEscena(Dmap.Accion a)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "focusCamera":
		{
			int[] array = Celda(p, "cell");
			if (array == null)
			{
				return true;
			}
			GameCamera cameraEncounter = SingletonBehaviour<GameSceneController>.Instance.CameraEncounter;
			if (cameraEncounter != null)
			{
				cameraEncounter.FocusOn(new Vector3((float)array[0], 0f, (float)(-array[1])));
			}
			return true;
		}
		case "resetCamera":
		{
			Vector3? primera = Salidas.Primera;
			GameCamera cameraEncounter2 = SingletonBehaviour<GameSceneController>.Instance.CameraEncounter;
			if ((UnityEngine.Object)(object)cameraEncounter2 != (UnityEngine.Object)null && primera.HasValue)
			{
				cameraEncounter2.FocusOn(primera.Value);
			}
			return true;
		}
		case "playSound":
		{
			string text = Guion.Texto(p, "sound");
			if (string.IsNullOrEmpty(text))
			{
				return true;
			}
			SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent(text);
			return true;
		}
		case "playMusic":
			Musica.Cambiar(Guion.Texto(p, "track") ?? Guion.Texto(p, "music"));
			return true;
		case "playCutscene":
			if (!Cinematica.Poner(Guion.Texto(p, "cutscene") ?? Guion.Texto(p, "id"), (MonoBehaviour)(object)DescentForgeRuntime.Anfitrion))
			{
				Pedir(a);
			}
			return true;
		default:
			return false;
		}
	}

	private static bool DelGuion(Dmap.Accion a, Dictionary<string, int> vars)
	{
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "showMessage":
			Guion.EstadoGuion captura = Guion.CapturarEstado(); // v0.1.14C.051 (Fase 6)
			Decir(Guion.Texto(p, "text"), () => Guion.AccionAvanzada(), deshacer: () => // v0.1.14C.055
				{
					if (!Guion.DeshacerAccionActual())
					{
						Guion.RestaurarEstado(captura); // «back» clásico si no había acción viva que deshacer.
					}
				});
			return true;
		case "setObjectiveText":
			Guion.Objetivo(Guion.Texto(p, "text") ?? "", Guion.Bool(p, "final", porDefecto: false));
			return true;
		case "setVariable":
			vars[Guion.Texto(p, "var") ?? ""] = Guion.Entero(p, "value", 0);
			Guion.VariableCambiada(Guion.Texto(p, "var"));
			return true;
		case "addVariable":
		{
			string text2 = Guion.Texto(p, "var") ?? "";
			vars[text2] = (vars.TryGetValue(text2, out var value) ? value : 0) + Guion.Entero(p, "value", 1);
			Guion.VariableCambiada(text2);
			return true;
		}
		case "subVariable":
		{
			string text3 = Guion.Texto(p, "var") ?? "";
			vars[text3] = (vars.TryGetValue(text3, out var value2) ? value2 : 0) - Guion.Entero(p, "value", 1);
			Guion.VariableCambiada(text3);
			return true;
		}
		case "randomVariable":
		{
			string text = Guion.Texto(p, "var") ?? "";
			int num = Guion.Entero(p, "min", 1);
			int num2 = Guion.Entero(p, "max", 6);
			if (num2 < num)
			{
				int num3 = num;
				num = num2;
				num2 = num3;
			}
			vars[text] = UnityEngine.Random.Range(num, num2 + 1);
			Bootstrap.Log($"  {text} = {vars[text]} (al azar entre {num} y {num2})");
			Guion.VariableCambiada(text);
			return true;
		}
		case "fireTrigger":
		case "runTrigger":
			Guion.Lanzar(Guion.Texto(p, "trigger"));
			return true;
		case "startRoundTimer":
			Guion.EmpezarCuenta(Guion.Texto(p, "timer"), Guion.Entero(p, "every", 2), Guion.Entero(p, "times", 0));
			return true;
		case "stopRoundTimer":
			Guion.PararCuenta(Guion.Texto(p, "timer"));
			return true;
		case "completeObjective":
			Guion.CumplirObjetivo();
			return true;
		case "winEncounter":
			Guion.Completar(victoria: true);
			return true;
		case "failMission":
		case "loseEncounter":
			Guion.Completar(victoria: false);
			return true;
		case "enableTrigger":
			Guion.Encender(Guion.Texto(p, "trigger"), encendido: true);
			return true;
		case "disableTrigger":
			Guion.Encender(Guion.Texto(p, "trigger"), encendido: false);
			return true;
		default:
			return false;
		}
	}

	private static bool DeHeroes(Dmap.Accion a)
	{
		_ = a.Id;
		return false;
	}

	private static bool DeObjetos(Dmap.Accion a)
	{
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "giveLoot":
		{
			string text2 = Guion.Texto(p, "loot") ?? Guion.Texto(p, "item");
			if (string.IsNullOrEmpty(text2))
			{
				return true;
			}
			Guion.Apuntar("item-" + text2, 1);
			Objetos.Entregar(new Dmap.Botin
			{
				Modo = "explicit",
				Objetos = new List<string> { text2 },
				Puntos = 3 * Math.Max(1, Guion.Entero(p, "n", 1))
			});
			return true;
		}
		case "giveRandomLoot":
			Objetos.Entregar(new Dmap.Botin
			{
				Modo = "random",
				Puntos = Guion.Entero(p, "points", 2),
				Rasgos = Lista(p, "traits")
			});
			return true;
		case "giveMaterials":
		{
			string text = Acciones.EntregarMateriales(Guion.Entero(p, "n", Guion.Entero(p, "amount", 1)));
			if (!string.IsNullOrEmpty(text))
			{
				Botin.Contar(Textos.T("botin_titulo"), text, (string t, string x, Action cerrar) =>
				{
					Decir(t + "\n\n" + x, cerrar);
				});
			}
			return true;
		}
		case "giveRecipe":
			if (!Acciones.EnseñarReceta(Guion.Texto(p, "recipe"), alCartel: false))
			{
				Pedir(a);
			}
			return true;
		case "removeMaterials":
			if (Acciones.QuitarMateriales(Guion.Texto(p, "material"), Math.Max(1, Guion.Entero(p, "amount", Guion.Entero(p, "n", 1)))) < 0)
			{
				Pedir(a);
			}
			return true;
		case "removeItem":
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val2 = ((instance != null) ? instance.Data : null);
			string text3 = Guion.Texto(p, "item") ?? Guion.Texto(p, "loot");
			if (!string.IsNullOrEmpty(text3))
			{
				Guion.Apuntar("item-" + text3, 0);
			}
			if (val2 == null || string.IsNullOrEmpty(text3))
			{
				Pedir(a);
				return true;
			}
			SerializedItem item = val2.GetItem(text3);
			if (item == null)
			{
				Bootstrap.Log("  <" + text3 + "> no está en el inventario; se le dice al jugador");
				Pedir(a);
				return true;
			}
			val2.RemoveTreasureDuringQuest((ISerializationCallbackReceiver)(object)item, true);
			try
			{
				SerializedQuestSummary questSummary = val2.QuestSummary;
				if (questSummary != null)
				{
					questSummary.RemoveFromObtainedItems(text3, 1);
				}
			}
			catch
			{
			}
			Bootstrap.Log("  quitado <" + text3 + "> del inventario");
			return true;
		}
		case "openDoor":
		{
			int indice2 = Guion.Entero(p, "interactable", -1);
			Objetos.Bloquear(indice2, conLlave: false);
			Objetos.Usar(indice2);
			return true;
		}
		case "lockDoor":
			Objetos.Bloquear(Guion.Entero(p, "interactable", -1), conLlave: true);
			return true;
		case "unlockDoor":
			Objetos.Bloquear(Guion.Entero(p, "interactable", -1), conLlave: false);
			return true;
		case "setInteractable":
		{
			int indice = Guion.Entero(p, "interactable", -1);
			if (Guion.Bool(p, "enabled", porDefecto: true))
			{
				Objetos.Reponer(indice);
			}
			else
			{
				Objetos.Ocultar(indice);
			}
			return true;
		}
		case "showObject":
			Objetos.Reponer(Guion.Entero(p, "interactable", -1));
			return true;
		case "hideObject":
			Objetos.Ocultar(Guion.Entero(p, "interactable", -1));
			return true;
		case "closeDoor":
			Objetos.Reponer(Guion.Entero(p, "interactable", -1));
			return true;
		case "outlineObject":
		{
			GameObject val = Objetos.Cuerpo3D(Guion.Entero(p, "interactable", -1));
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				Pedir(a);
				return true;
			}
			SingletonBehaviour<GameSceneController>.Instance.AddOutline(val);
			Bootstrap.Log("  señalado <" + ((UnityEngine.Object)val).name + ">");
			return true;
		}
		default:
			return false;
		}
	}

	internal static void OlvidarPreguntas()
	{
		PreguntasAbiertas.Clear();
	}

	private static List<List<Dmap.Accion>> Ramas(Dictionary<string, object> p)
	{
		List<List<Dmap.Accion>> list = new List<List<Dmap.Accion>>();
		try
		{
			if (p != null && p.TryGetValue("outcomes", out var value))
			{
				JArray val = (JArray)((value is JArray) ? value : null);
				if (val != null)
				{
					foreach (JToken item in val)
					{
						JArray val2 = (JArray)(object)((item is JArray) ? item : null);
						list.Add((val2 != null) ? (((JToken)val2).ToObject<List<Dmap.Accion>>() ?? new List<Dmap.Accion>()).Where((Dmap.Accion y) => y != null).ToList() : new List<Dmap.Accion>());
					}
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("<outcomes> mal escrito: " + ex.Message);
		}
		return list;
	}

	private static string Registrar(string variable = null)
	{
		Pregunta preguntaNueva = _preguntaNueva;
		if (preguntaNueva == null)
		{
			return null;
		}
		preguntaNueva.Variable = variable;
		PreguntasAbiertas[preguntaNueva.Ficha] = preguntaNueva;
		return preguntaNueva.Ficha;
	}

	private static Action SinRespuesta(string ficha)
	{
		if (ficha != null)
		{
			return () =>
			{
				Pregunta pregunta = Tomar(ficha);
				if (pregunta != null)
				{
					Bootstrap.Log("una pregunta se cerró sin respuesta: el disparador sigue sin su rama");
					Responder(pregunta, -1);
				}
			};
		}
		return null;
	}

	private static void NoSalio(string ficha)
	{
		if (ficha != null)
		{
			PreguntasAbiertas.Remove(ficha);
		}
	}

	internal static Pregunta Tomar(string ficha)
	{
		if (string.IsNullOrEmpty(ficha) || !PreguntasAbiertas.TryGetValue(ficha, out var value))
		{
			return null;
		}
		PreguntasAbiertas.Remove(ficha);
		return value;
	}

	internal static void Responder(Pregunta pr, int n)
	{
		Corrida corrida = pr?.Corrida;
		if (corrida == null)
		{
			return;
		}
		Enemigos.Soltar(corrida);
		if (corrida == null || corrida.Epoca != Partida.Epoca || !Guion.EnMarcha || Guion.MapaEnCurso != corrida.Mapa)
		{
			Bootstrap.Log("respuesta de una pregunta de otro mapa: no sigue");
			Guion.Abandonar(corrida.Contexto);
			return;
		}
		if (n >= 0 && n < pr.Ramas.Count && pr.Ramas[n].Count > 0)
		{
			Bootstrap.Log($"  la respuesta {n} trae {pr.Ramas[n].Count} acción(es)");
			corrida.Meter(pr.Ramas[n]);
		}
		pr.Corrida = null;
		Seguir(corrida);
	}

	private static bool DePreguntas(Dmap.Accion a)
	{
		switch (a.Id)
		{
		case "showChoice":
		case "showVirtueChoice":
			Preguntar(a);
			return true;
		case "showChallenge":
			Probar(a);
			return true;
		default:
			return false;
		}
	}

	private static void Preguntar(Dmap.Accion a)
	{
		Dictionary<string, object> p = a.Params;
		List<string> list = (from x in Lista(p, "options").SelectMany((string x) => (x ?? "").Split('|'))
			select x.Trim() into x
			where x.Length > 0
			select x).ToList();
		Action<int> action = null;
		if (a.Id == "showVirtueChoice" && !string.IsNullOrEmpty(Guion.Texto(p, "hero")))
		{
			string id = Guion.Texto(p, "hero");
			GameData instance = SingletonBehaviour<GameData>.Instance;
			object obj;
			if (instance == null)
			{
				obj = null;
			}
			else
			{
				SerializedGame data = instance.Data;
				obj = ((data != null) ? data.GetPlayer(id, false) : null);
			}
			SerializedPlayer jugador = (SerializedPlayer)obj;
			HeroModel hero = UserCollectionManager.GetHero(id, false);
			if (jugador != null && (UnityEngine.Object)(object)hero != (UnityEngine.Object)null)
			{
				list = new List<string>
				{
					FFGLocalization.Get(hero.VirtueOneKey),
					FFGLocalization.Get(hero.VirtueTwoKey)
				};
				int peso = Math.Max(1, Guion.Entero(p, "weight", 1));
				action = (int n) =>
				{
					//IL_000f: Unknown result type (might be due to invalid IL or missing references)
					//IL_0032: Unknown result type (might be due to invalid IL or missing references)
					if (n == 0 || n == 1)
					{
						SerializedPlayer.IntFields val = (SerializedPlayer.IntFields)((n == 0) ? 3 : 4);
						int num4 = ((n == 0) ? jugador.VirtueOneValue : jugador.VirtueTwoValue);
						SerializedPlayer.SetIntField(jugador, val, num4 + peso);
						Bootstrap.Log($"  virtud {n + 1} de {id}: {num4} → {num4 + peso}");
					}
				};
			}
			else
			{
				Bootstrap.Log("  elección de virtud: <" + id + "> no está en la partida; se dice el texto");
			}
		}
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "preg_" + Math.Abs((Guion.Texto(p, "text") ?? a.Id).GetHashCode()),
			Tipo = ((a.Id == "showVirtueChoice") ? "virtue" : "choice"),
			Texto = (Guion.Texto(p, "text") ?? ""),
			Opciones = new List<Dcamp.Opcion>()
		};
		for (int num = 0; num < list.Count; num++)
		{
			dialogo.Opciones.Add(new Dcamp.Opcion
			{
				Texto = list[num]
			});
		}
		if (dialogo.Opciones.Count == 0)
		{
			Anotar(Guion.Texto(p, "text") ?? Textos.T("accion_" + a.Id));
			return;
		}
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", dialogo.Texto);
		for (int num2 = 0; num2 < dialogo.Opciones.Count; num2++)
		{
			Terminos.Clave($"DLG_{dialogo.Id}_OPT{num2}", dialogo.Opciones[num2].Texto);
		}
		Terminos.Confirmar();
		string text = Registrar();
		if (text != null && action != null)
		{
			PreguntasAbiertas[text].AlResponder = action;
		}
		if (text == null)
		{
			Guion.ObjetoDeLaPregunta = Guion.ObjetoPreguntando;
		}
		for (int num3 = 0; num3 < dialogo.Opciones.Count; num3++)
		{
			dialogo.Opciones[num3].Entonces = new List<Dcamp.Accion>
			{
				new Dcamp.Accion
				{
					Que = "choiceMade",
					N = num3,
					Dialogo = text
				}
			};
		}
		if (!Conversacion.Mostrar(null, dialogo, SinRespuesta(text)))
		{
			NoSalio(text);
			Anotar(dialogo.Texto);
		}
	}

	private static void Probar(Dmap.Accion a)
	{
		Dictionary<string, object> p = a.Params;
		string text = Guion.Texto(p, "text") ?? "";
		int num = Dificultad(Guion.Texto(p, "difficulty"));
		int num2 = Dificultad(Guion.Texto(p, "difficulty2"), 0);
		string text2 = Textos.T("prueba_exitos", num);
		string texto = (string.IsNullOrEmpty(text) ? text2 : (text + "\n \n" + text2));
		List<int> list = new List<int> { num };
		if (num2 > num)
		{
			list.Add(num2);
		}
		string ficha = Registrar();
		if (ficha == null)
		{
			Guion.ObjetoDeLaPregunta = Guion.ObjetoPreguntando;
		}
		if (!Conversacion.Desafio(texto, list, (int grado) =>
		{
			Guion.Eligio(grado, ficha);
		}, SinRespuesta(ficha)))
		{
			NoSalio(ficha);
			Anotar(texto);
		}
	}

	private static int Dificultad(string id, int siNoHay = 6)
	{
		if (string.IsNullOrEmpty(id))
		{
			return siNoHay;
		}
		string text = id.Trim();
		if (int.TryParse(text, out var result) && result > 0)
		{
			return result;
		}
		if (!DIFICULTADES.TryGetValue(text, out var value))
		{
			Bootstrap.Log("no sé qué dificultad es <" + text + ">; se usa la normal");
			value = 6;
		}
		try
		{
			GlobalBlackboard val = GlobalBlackboard.Find("@Global_BB") ?? GlobalBlackboard.Find("Global_BB");
			Variable<int> val2 = ((val != null) ? ((Blackboard)val).GetVariable<int>("Test_" + Nombrar(text)) : null);
			if (val2 != null)
			{
				return val2.value;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("leyendo la dificultad del juego: " + ex.Message);
		}
		return value;
	}

	private static bool DelTablero(Dmap.Accion a)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<string, object> p = a.Params;
		switch (a.Id)
		{
		case "blockCells":
		case "unblockCells":
		{
			GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
			int num2 = 0;
			foreach (Transform item in CasillasDe(p))
			{
				Vector3 val = new Vector3(Mathf.Round(item.position.x), Mathf.Round(item.position.y), Mathf.Round(item.position.z));
				if (a.Id == "blockCells")
				{
					instance.AddDynamicBlockingPosition(val);
				}
				else
				{
					instance.RemoveDynamicBlockingPosition(val);
				}
				num2++;
			}
			if (num2 == 0)
			{
				int[] array = Celda(p, "cell") ?? Celda(p, "area");
				if (array == null)
				{
					return true;
				}
				Vector3 val2 = new Vector3((float)array[0], 0f, (float)(-array[1]));
				if (a.Id == "blockCells")
				{
					instance.AddDynamicBlockingPosition(val2);
				}
				else
				{
					instance.RemoveDynamicBlockingPosition(val2);
				}
				num2 = 1;
			}
			Bootstrap.Log($"  {a.Id}: {num2} casilla(s)");
			return true;
		}
		case "revealTiles":
			Tablero.Revelar(Guion.Texto(p, "group"));
			return true;
		case "highlightArea":
			foreach (Transform item2 in CasillasDe(p))
			{
				Resaltar(item2, si: true);
			}
			return true;
		case "clearHighlights":
			QuitarResaltes();
			SingletonBehaviour<GameSceneController>.Instance.ClearAllOutlines();
			SingletonBehaviour<GameSceneController>.Instance.ClearAllTextCallouts();
			return true;
		case "startFire":
		{
			int num = 0;
			foreach (Transform item3 in CasillasDe(p))
			{
				if (Fuego(item3))
				{
					num++;
				}
			}
			Bootstrap.Log($"  startFire: {num} pieza(s) en llamas");
			if (num == 0)
			{
				Pedir(a);
			}
			return true;
		}
		default:
			return false;
		}
	}

	private static IEnumerable<Transform> CasillasDe(Dictionary<string, object> p)
	{
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		if (instance?.AllGameGridCoords == null)
		{
			yield break;
		}
		List<int> zona = Guion.Lista(p, "area");
		int[] celda = Celda(p, "cell");
		foreach (GameGridCoordinates value in instance.AllGameGridCoords.Values)
		{
			if ((UnityEngine.Object)(object)value == (UnityEngine.Object)null || value.OutOfBounds)
			{
				continue;
			}
			int num = Mathf.RoundToInt(((Component)value).transform.position.x);
			int num2 = -Mathf.RoundToInt(((Component)value).transform.position.z);
			if (zona != null && zona.Count >= 4)
			{
				if (num < zona[0] || num > zona[2] || num2 < zona[1] || num2 > zona[3])
				{
					continue;
				}
			}
			else
			{
				if (celda == null)
				{
					yield break;
				}
				if (num != celda[0] || num2 != celda[1])
				{
					continue;
				}
			}
			yield return ((Component)value).transform;
		}
	}

	private static void Resaltar(Transform t, bool si)
	{
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		if (si)
		{
			instance.AddPersistentHighlight(t);
			if (!_resaltadas.Contains(t))
			{
				_resaltadas.Add(t);
			}
		}
		else
		{
			instance.RemovePersitentHighlight(t);
			_resaltadas.Remove(t);
		}
	}

	public static void QuitarResaltes()
	{
		GameSceneController instance = SingletonBehaviour<GameSceneController>.Instance;
		foreach (Transform item in _resaltadas.ToList())
		{
			if ((UnityEngine.Object)(object)item != (UnityEngine.Object)null)
			{
				instance.RemovePersitentHighlight(item);
			}
		}
		if (_resaltadas.Count > 0)
		{
			Bootstrap.Log($"  apagados {_resaltadas.Count} resalte(s)");
		}
		_resaltadas.Clear();
	}

	private static bool Fuego(Transform t)
	{
		GameVisibility val = (((UnityEngine.Object)(object)t != (UnityEngine.Object)null) ? ((Component)t).GetComponentInParent<GameVisibility>() : null);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null || (UnityEngine.Object)(object)val.FX_Fire == (UnityEngine.Object)null)
		{
			return false;
		}
		if (!val.IsOnFire)
		{
			val.SetFire(true);
		}
		return true;
	}

	private static string Nombrar(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();
		}
		return s;
	}

	private static void Decir(string texto, Action alCerrar = null, Action deshacer = null)
	{
		texto = Guion.ConContadores(texto);
		if (string.IsNullOrEmpty(texto))
		{
			alCerrar?.Invoke();
			return;
		}
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "guion_" + Math.Abs(texto.GetHashCode()),
			Tipo = "normal",
			Texto = texto
		};
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", texto);
		Terminos.Confirmar();
		if (!Conversacion.Mostrar(null, dialogo, alCerrar, deshacer))
		{
			Anotar(texto);
			alCerrar?.Invoke();
		}
	}

	private static void Pedir(Dmap.Accion a)
	{
		string text = Textos.T("accion_" + a.Id);
		if (text == "accion_" + a.Id)
		{
			text = a.Id + " " + string.Join(" ", (a.Params ?? new Dictionary<string, object>()).Select((KeyValuePair<string, object> kv) => $"{kv.Key}={kv.Value}"));
		}
		try
		{
			Dictionary<string, object> dictionary = a.Params;
			if (dictionary != null && dictionary.ContainsKey("amount"))
			{
				text = text + ": " + Math.Max(1, Guion.Entero(dictionary, "amount", 1));
			}
			string text2 = NombreHeroe(Guion.Texto(dictionary, "hero"));
			if (a.Id == "damageRandomHero")
			{
				GameData instance = SingletonBehaviour<GameData>.Instance;
				List<SerializedPlayer> list = ((instance == null) ? null : instance.Data?.ActivePlayers?.Where((SerializedPlayer h) =>
				{
					//IL_0004: Unknown result type (might be due to invalid IL or missing references)
					//IL_000a: Invalid comparison between Unknown and I4
					return h != null && (int)h.HealthState != 3;
				}).ToList());
				if (list != null && list.Count > 0)
				{
					text2 = NombreHeroe(list[UnityEngine.Random.Range(0, list.Count)].HeroId);
				}
			}
			if (!string.IsNullOrEmpty(text2))
			{
				text = text + " · " + text2;
			}
			int[] array = Celda(dictionary, "cell");
			List<int> list2 = Guion.Lista(dictionary, "area");
			if (array != null)
			{
				text += $" → {array[0]}, {array[1]}";
			}
			else if (list2 != null && list2.Count >= 4)
			{
				text += $" → {list2[0]}, {list2[1]} – {list2[2]}, {list2[3]}";
			}
			if (array != null || (list2 != null && list2.Count >= 4))
			{
				foreach (Transform item in CasillasDe(dictionary))
				{
					Resaltar(item, si: true);
					_destinos.Add(item);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("detallando la petición: " + ex.Message);
		}
		Anotar(text);
	}

	public static void QuitarDestinos()
	{
		foreach (Transform item in _destinos.ToList())
		{
			if ((UnityEngine.Object)(object)item != (UnityEngine.Object)null && _resaltadas.Contains(item))
			{
				Resaltar(item, si: false);
			}
		}
		_destinos.Clear();
	}

	private static string NombreHeroe(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "";
		}
		try
		{
			HeroModel hero = UserCollectionManager.GetHero(id, false);
			string text = (((UnityEngine.Object)(object)hero != (UnityEngine.Object)null) ? FFGLocalization.Get(hero.KeyName) : null);
			if (!string.IsNullOrEmpty(text) && text != hero.KeyName)
			{
				return text;
			}
		}
		catch
		{
		}
		return id;
	}

	private static void Anotar(string texto)
	{
		texto = Guion.ConContadores(texto);
		Bootstrap.Log("→ al jugador: " + texto);
		if (!Pendientes.Contains(texto))
		{
			Pendientes.Add(texto);
		}
		if (Pendientes.Count > 6)
		{
			Pendientes.RemoveAt(0);
		}
	}

	private static List<string> Lista(Dictionary<string, object> p, string clave)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return new List<string>();
		}
		JArray val = (JArray)((value is JArray) ? value : null);
		if (val != null)
		{
			return (from x in (IEnumerable<JToken>)val
				select ((object)x)?.ToString() into x
				where x != null
				select x).ToList();
		}
		return new List<string> { value.ToString() };
	}

	private static int[] Celda(Dictionary<string, object> p, string clave)
	{
		if (p == null || !p.TryGetValue(clave, out var value) || value == null)
		{
			return null;
		}
		JArray val = (JArray)((value is JArray) ? value : null);
		if (val != null && ((JContainer)val).Count >= 2)
		{
			return new int[2]
			{
				(int)val[0],
				(int)val[1]
			};
		}
		return null;
	}
}
