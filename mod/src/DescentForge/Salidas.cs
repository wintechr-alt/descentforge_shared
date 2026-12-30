using System;
using System.Collections;
using System.Collections.Generic;
using FFG.Core;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class Salidas
{
	public static readonly List<string> Casillas = new List<string>();

	private const float SENAL = 2f;

	private const float PACIENCIA = 120f;

	public static Vector3? Primera { get; private set; }

	public static IEnumerator Señalar(Dmap m)
	{
		Casillas.Clear();
		Primera = null;
		List<int[]> list = m.Contenido?.InicioHeroes;
		if (list == null || list.Count == 0)
		{
			yield break;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		SerializedGame val = ((instance != null) ? instance.Data : null);
		int val2 = val?.ActivePlayers?.Count ?? list.Count;
		List<Transform> marcadas = new List<Transform>(); // v0.1.14C.071: objetivos del resaltado — se pintan en Aplicar del Paso, no aquí
		List<GameTile> conCallout = new List<GameTile>();
		List<string> list2 = new List<string>();
		Vector3 val4 = Vector3.zero;
		int num = 0;
		for (int i = 0; i < Math.Min(val2, list.Count); i++)
		{
			int[] array = list[i];
			if (array != null && array.Length >= 2)
			{
				object obj;
				if (val == null || i >= val.ActivePlayers.Count)
				{
					obj = $"#{i + 1}";
				}
				else
				{
					HeroModel model = val.ActivePlayers[i].Model;
					obj = ((model != null) ? ((UnityEngine.Object)model).name : null) ?? $"#{i + 1}";
				}
				string text = (string)obj;
				Vector3 val5 = new Vector3((float)array[0], 0f, (float)(-array[1]));
				if (!Primera.HasValue)
				{
					Primera = val5;
				}
				val4 += val5;
				num++;
				GameTile val6 = LosetaDe(array[0], array[1], out var casilla);
				string text2 = Nombre(val6);
				if (text2 != null && !list2.Contains(text2))
				{
					list2.Add(text2);
				}
				Casillas.Add((text2 != null) ? $"{text}  →  {text2}  ({array[0]}, {array[1]})" : $"{text}  →  {array[0]}, {array[1]}");
				Bootstrap.Log($"  salida de {text}: casilla {array[0]},{array[1]}" + ((text2 != null) ? (" (loseta " + text2 + ")") : " — fuera de toda loseta"));
				// v0.1.14C.071: los resaltados y callouts YA NO se pintan aquí — viven en Aplicar del Paso para que el cruce-back los repinte sin duplicar estado; este cálculo sólo recoge sus objetivos.
				if ((UnityEngine.Object)(object)casilla != (UnityEngine.Object)null) { marcadas.Add(casilla); }
				if ((UnityEngine.Object)(object)val6 != (UnityEngine.Object)null && (UnityEngine.Object)(object)val6.TextTileId != (UnityEngine.Object)null) { conCallout.Add(val6); }
			}
		}
		if (num == 0)
		{
			yield break;
		}
		val4 /= (float)num;
		Vector3 centro = val4; // v0.1.14C.071: el foco de cámara pasa al Aplicar del Paso (mismo orden que antes: pintar y enfocar ANTES del cuadro).

		// v0.1.14C.071: pon_heroes deja de ser un coroutine aislado con su propio Aviso y pasa a ser UN PASO MÁS
		// de la historia compartida del Diario (entre los objetos y los enemigos). Así «Atrás» desde la colocación
		// de enemigos aterriza DIRECTAMENTE en esta casilla — entrada sellada pero `Reanudable` (gate .068) — en
		// vez de tener que cruzar por todas las entradas anteriores o perderse. El cruce (.053/.058/.061/.062/.068)
		// la gobierna con las mismas reglas que a cualquier otro paso, y el «back» propio de su cuadro ya no necesita
		// el desvío externo de `.069/.070`: es el branch `atras` del propio `Recorrer`. Los resaltados y callouts se
		// pintan en Aplicar (no durante el cálculo) para que un cruce-back los repinte sin duplicar estado.
		Paso paso = new Paso();
		paso.Titulo = Texto(list2);
		Action limpiar = () => // Confirmar y Revertir comparten limpieza: quitan los resaltados (los callouts, como en el flujo clásico, se quedan)
		{
			GameSceneController gscLimpia = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
			if ((UnityEngine.Object)(object)gscLimpia == (UnityEngine.Object)null) { return; }
			foreach (Transform cas in marcadas)
			{
				try { gscLimpia.RemovePersitentHighlight(cas); }
				catch (Exception exCasilla) { Bootstrap.Log("[071] quitando el resaltado de una salida: " + exCasilla.Message); }
			}
		};
		paso.Aplicar = () => // pinta resaltados, callouts y foco; re-Aplicar tras limpiar no duplica nada (altas idempotentes del motor)
		{
			GameSceneController gsc2 = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance : null);
			if ((UnityEngine.Object)(object)gsc2 == (UnityEngine.Object)null) { return; }
			foreach (Transform cas in marcadas)
			{
				try { gsc2.AddPersistentHighlight(cas); }
				catch (Exception exCasilla) { Bootstrap.Log("[071] resaltando una casilla de salida: " + exCasilla.Message); }
			}
			foreach (GameTile t in conCallout)
			{
				try
				{
					if ((UnityEngine.Object)(object)t != (UnityEngine.Object)null && (UnityEngine.Object)(object)t.TextTileId != (UnityEngine.Object)null) { gsc2.AddTextCallout(t.TextTileId, true); }
				}
				catch (Exception exCallout) { Bootstrap.Log("[071] callout de una loseta de salida: " + exCallout.Message); }
			}
			GameCamera cam = gsc2.CameraEncounter;
			if ((UnityEngine.Object)(object)cam != (UnityEngine.Object)null)
			{
				try { cam.FocusOn(centro); }
				catch (Exception exFoco) { Bootstrap.Log("[071] enfocando las salidas: " + exFoco.Message); }
			}
		};
		paso.Confirmar = limpiar;
		paso.Revertir = limpiar;
		paso.Reanudable = true; // resaltar/limpiar es conmutación limpia: cruzar hacia esta entrada (.068) re-pinta sus resaltados sin duplicar estado

		MonoBehaviour anfitrion = DescentForgeRuntime.Anfitrion;
		if ((UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null) // sin anfitrión no hay conductor: respaldo clásico de siempre (pintar, avisar y esperar)
		{
			paso.Aplicar();
			bool seguir = false;
			if (!Conversacion.Aviso(paso.Titulo, () => { seguir = true; }))
			{
				yield return (object)new WaitForSeconds(2f);
				seguir = true;
			}
			float limite = Time.unscaledTime + float.MaxValue; // v0.1.14C.003: se espera para siempre al usuario («Continuar»); sin tope de 120s.
			while (!seguir && Time.unscaledTime < limite)
			{
				yield return null;
			}
			limpiar();
			yield break;
		}
		// El propio Recorrer presenta el cuadro con su flecha de back/Continuar y espera indefinidamente: al confirmar,
		// Confirmar limpia los resaltados (igual que el flujo clásico) y Preparar continúa después con Enemigos.Poblar.
		yield return anfitrion.StartCoroutine(Encuentro.Seguro("salidas-paso", Diario.Recorrer(anfitrion, new List<Paso> { paso }, null)));
	}

	private static string Texto(List<string> losetas)
	{
		if (losetas.Count == 0)
		{
			return Textos.T("pon_heroes");
		}
		if (losetas.Count == 1)
		{
			return Textos.T("pon_heroes_loseta", losetas[0]);
		}
		return Textos.T("pon_heroes_losetas", string.Join(", ", losetas));
	}

	private static GameTile LosetaDe(int x, int y, out Transform casilla)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		casilla = null;
		if (!SingletonBehaviour<GameSceneController>.IsInitialized)
		{
			return null;
		}
		foreach (GameGridCoordinates value in SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Values)
		{
			if (!((UnityEngine.Object)(object)value == (UnityEngine.Object)null) && !value.OutOfBounds && Mathf.RoundToInt(((Component)value).transform.position.x) == x && -Mathf.RoundToInt(((Component)value).transform.position.z) == y)
			{
				casilla = ((Component)value).transform;
				return ((Component)value).GetComponentInParent<GameTile>(true);
			}
		}
		return null;
	}

	private static string Nombre(GameTile t)
	{
		if ((UnityEngine.Object)(object)t == (UnityEngine.Object)null)
		{
			return null;
		}
		string text = ((UnityEngine.Object)t).name ?? "";
		int num = text.IndexOf("(Clone)", StringComparison.Ordinal);
		if (num > 0)
		{
			text = text.Substring(0, num);
		}
		text = text.Trim();
		if (text.Length != 0)
		{
			return text;
		}
		return null;
	}
}
