using System;
using System.Collections.Generic;
using System.Linq;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class ModoPrueba
{
	private static Objetos.EnMesa _intentado;

	public static bool Encendido { get; private set; }

	public static string Ultimo { get; private set; } = "";

	private static bool Ctrl
	{
		get
		{
			if (!Input.GetKey((KeyCode)306))
			{
				return Input.GetKey((KeyCode)305);
			}
			return true;
		}
	}

	private static bool Mayus
	{
		get
		{
			if (!Input.GetKey((KeyCode)304))
			{
				return Input.GetKey((KeyCode)303);
			}
			return true;
		}
	}

	private static bool Listo
	{
		get
		{
			if (Encendido && Guion.EnMarcha)
			{
				return Tablero.Montado;
			}
			return false;
		}
	}

	public static void Teclas()
	{
		if (!Ctrl)
		{
			return;
		}
		if (Mayus && Input.GetKeyDown((KeyCode)100))
		{
			Encendido = !Encendido;
			Decir(Encendido ? "encendido" : "apagado");
		}
		else
		{
			if (!Listo)
			{
				return;
			}
			try
			{
				if (Input.GetKeyDown((KeyCode)110))
				{
					SiguienteSala();
				}
				else if (Input.GetKeyDown((KeyCode)107))
				{
					DerrotarTodos();
				}
				else if (Input.GetKeyDown((KeyCode)117))
				{
					UsarSiguiente();
				}
				else if (Input.GetKeyDown((KeyCode)119))
				{
					Guion.Completar(victoria: true);
					Decir("mapa ganado");
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("modo de prueba: " + ex.Message);
			}
		}
	}

	internal static void Paso(KeyCode tecla)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Invalid comparison between Unknown and I4
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Invalid comparison between Unknown and I4
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Invalid comparison between Unknown and I4
		if (Guion.EnMarcha && Tablero.Montado)
		{
			if ((int)tecla == 110)
			{
				SiguienteSala();
			}
			else if ((int)tecla == 107)
			{
				DerrotarTodos();
			}
			else if ((int)tecla == 117)
			{
				UsarSiguiente();
			}
			else if ((int)tecla == 119)
			{
				Guion.Completar(victoria: true);
				Decir("mapa ganado");
			}
		}
	}

	private static void Decir(string que)
	{
		Ultimo = que;
		Bootstrap.Log("[prueba] " + que);
	}

	private static int Numero(string grupo)
	{
		if (!int.TryParse(new string((grupo ?? "").Where(char.IsDigit).ToArray()), out var result))
		{
			return 9999;
		}
		return result;
	}

	private static void SiguienteSala()
	{
		string text = Tablero.GruposOcultos.OrderBy(Numero).ThenBy((string g) => g).FirstOrDefault();
		if (text == null)
		{
			Decir("no quedan salas por salir");
			return;
		}
		Dmap.Trigger trigger = Guion.TriggerQueRevela(text);
		if (trigger != null && Guion.RevelaSinRama(trigger, text))
		{
			Guion.Forzar(trigger);
			Decir("sala «" + text + "» por el disparador «" + (trigger.Nombre ?? trigger.Id) + "»");
		}
		else if (trigger != null)
		{
			Tablero.Revelar(text);
			Decir("sala «" + text + "» revelada (la abre una rama de «" + (trigger.Nombre ?? trigger.Id) + "»)");
		}
		else
		{
			Tablero.Revelar(text);
			Decir("sala «" + text + "» revelada (ningún disparador la abre)");
		}
	}

	private static void DerrotarTodos()
	{
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame obj = ((instance != null) ? instance.Data : null);
		int num = 0;
		foreach (SerializedEnemy item in (obj?.Enemies ?? new List<SerializedEnemy>()).ToList())
		{
			if (item != null)
			{
				AccionesMapa.Derrotar(item);
				num++;
			}
		}
		Decir($"{num} enemigo(s) derrotado(s)");
	}

	private static void UsarSiguiente()
	{
		Objetos.EnMesa enMesa = Objetos.Puestos.LastOrDefault((Objetos.EnMesa x) => x != null && !x.Usado && string.IsNullOrEmpty(x.Grupo) && x.Datos != null && x.Trigger == null);
		if (enMesa == null)
		{
			Decir("no quedan objetos por usar");
			return;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedPlayer heroe = ((instance == null) ? null : instance.Data?.ActivePlayers?.FirstOrDefault((SerializedPlayer h) => h != null));
		Objetos.Usar(enMesa, heroe);
		if (!enMesa.Usado && _intentado == enMesa)
		{
			// v0.1.14C.059: `Objetos.Usar` (arriba) ya disparó los eventos «interacted»/«doorOpened» de esta pieza;
			// no despacharlos otra vez aquí — run3-058 mostraba el trigger doble por una sola interacción.
			Objetos.DarPorUsado(enMesa, dispararEventos: false);
			Decir("«" + enMesa.Etiqueta + "» dado por usado");
		}
		else
		{
			Decir("usado «" + enMesa.Etiqueta + "»");
		}
		_intentado = enMesa;
	}
}
