using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DescentForge;

public static class AutoPrueba
{
	private static bool _mirado;

	private static float _proximoCuadro;

	private static int _rondas;

	// v0.1.14C.033 (test O8 automático): cuántos «deshacer» quedan por probar (directiva «undo=N»).
	// El presupuesto solo baja cuando la confirmación llega (Conversacion.HayDeshacer se apaga);
	// el clic se delega en OnButtonBackClicked() del propio cuadro vanilla, sin reimplementar nada.
	private static int _undos;

	// v0.1.14C.035 (O8b): cuando el presupuesto viene de «undoenemigos=N», el arnés solo clica la flecha en
	// cuadros con instrucción de colocación de enemigo («pon_esta» → "… here."), para que no se gaste antes
	// en losetas/puertas del inicio del mapa y llegue de verdad a las señales de tanda (prueba §12.2/§12.3).
	private static bool _soloEnemigos;

	// v0.1.14C.033: seguimiento del último clic de flecha a la espera de confirmación. En el cuadro
	// narrativo un primer clic con revelado en curso solo termina el revelado, así que cada 3 s se
	// rearma para reintentar (un humano volvería a clicar). A los 12 s sin confirmación se registra
	// el fallo y se libera la plaza. Ver FlechaDeshacerPendiente().
	private static bool _deshacerClic;

	private static float _deshacerDesde;

	private static int _deshacerClics;

	public static bool Activa { get; private set; }

	private static string Encargo => Path.Combine(Application.persistentDataPath, "descentforge-auto.txt");

	private static void Di(string que)
	{
		Bootstrap.Log("AUTO: " + que);
	}

	public static void Latido(MonoBehaviour anfitrion, Scene? donde)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Invalid comparison between Unknown and I4
		if (Activa)
		{
			CerrarCuadros();
		}
		else
		{
			if (_mirado || !Bootstrap.ModoDesarrollo || (int)donde.GetValueOrDefault() != 1)
			{
				return;
			}
			_mirado = true;
			try
			{
				if (!File.Exists(Encargo))
				{
					return;
				}
				string[] array = File.ReadAllLines(Encargo);
				File.Delete(Encargo);
				string text = ((array.Length != 0) ? array[0].Trim() : "");
				float result = 12f;
				if (array.Length > 1)
				{
					float.TryParse(array[1].Trim(), out result);
				}
				bool quedarse = array.Skip(2).Any((string l) => l.Trim() == "quedarse");
				foreach (string item in array.Skip(2))
				{
					if (item.Trim().StartsWith("rondas=") && int.TryParse(item.Trim().Substring(7), out var result2))
					{
						_rondas = result2;
					}
					else if (item.Trim().StartsWith("undo=") && int.TryParse(item.Trim().Substring(5), out var result3))
					{
						_undos = Math.Max(result3, 0);
					}
					else if (item.Trim().StartsWith("undoenemigos=") && int.TryParse(item.Trim().Substring(13), out var result4))
					{
						_undos = Math.Max(result4, 0);
						_soloEnemigos = true; // O8b: la flecha solo se clica en cuadros de aviso de enemigo
					}
				}
				if (!string.IsNullOrEmpty(text))
				{
					Activa = true;
					anfitrion.StartCoroutine(Recorrer(text, Mathf.Clamp(result, 3f, 120f), quedarse, anfitrion));
				}
			}
			catch (Exception ex)
			{
				Di("no pude leer el encargo: " + ex.Message);
			}
		}
	}

	private static IEnumerator Recorrer(string archivo, float espera, bool quedarse, MonoBehaviour anfitrion)
	{
		Di($"recorrido de «{archivo}» (espera {espera}s)");
		if (_undos > 0)
		{
			Di("undo armados: " + _undos + " (O8 automático: flecha de atras en cuadros con deshacer cableado)"
				+ "; la flecha se activa solo cuando el guion arranca — los cuadros del mapa base/selección previos se cierran con «Continuar», como en un mapa único"
				+ (_soloEnemigos ? "; solo-enemigos: se clica únicamente en avisos «… here.»" : ""));
		}
		yield return (object)new WaitForSecondsRealtime(8f);
		Dmap dmap = null;
		try
		{
			dmap = Dmap.Cargar(Path.Combine(Bootstrap.MapsFolder, archivo));
		}
		catch (Exception ex)
		{
			Di("no pude cargar el mapa: " + ex.Message);
		}
		if (dmap == null)
		{
			Acabar(quedarse, "SIN MAPA");
			yield break;
		}
		string text;
		try
		{
			text = Encuentro.Lanzar(dmap, anfitrion);
		}
		catch (Exception ex2)
		{
			text = ex2.Message;
		}
		if (text != null)
		{
			Di("no arranca: " + text);
			Acabar(quedarse, "NO ARRANCA");
			yield break;
		}
		float tope = Time.unscaledTime + 240f;
		while (Time.unscaledTime < tope && (!Tablero.Montado || !Guion.EnMarcha))
		{
			yield return null;
		}
		if (!Tablero.Montado || !Guion.EnMarcha)
		{
			Di($"a los 240s: montado={Tablero.Montado} guion={Guion.EnMarcha}");
			Acabar(quedarse, "NO MONTA");
			yield break;
		}
		Di("montado y con el guion en marcha");
		Foto();
		yield return (object)new WaitForSecondsRealtime(espera);
		Foto();
		for (int vuelta = 0; vuelta < 12; vuelta++)
		{
			if (!Guion.EnMarcha)
			{
				break;
			}
			if (!Tablero.GruposOcultos.Any())
			{
				break;
			}
			Di("siguiente sala");
			try
			{
				ModoPrueba.Paso((KeyCode)110);
			}
			catch (Exception ex3)
			{
				Di("fallo: " + ex3.Message);
			}
			yield return (object)new WaitForSecondsRealtime(9f);
			Foto();
		}
		if (Guion.EnMarcha)
		{
			Di("derrotar a todos");
			try
			{
				ModoPrueba.Paso((KeyCode)107);
			}
			catch (Exception ex4)
			{
				Di("fallo: " + ex4.Message);
			}
			yield return (object)new WaitForSecondsRealtime(10f);
			Foto();
		}
		for (int vuelta = 0; vuelta < _rondas; vuelta++)
		{
			if (!Guion.EnMarcha)
			{
				break;
			}
			Di($"terminar ronda ({vuelta + 1} de {_rondas})");
			try
			{
				SingletonBehaviour<GameController>.Instance.EndRound();
			}
			catch (Exception ex5)
			{
				Di("fallo: " + ex5.Message);
			}
			float tope2 = Time.unscaledTime + 60f;
			int antes = SingletonBehaviour<GameController>.Instance.RoundCount;
			while (Guion.EnMarcha && Time.unscaledTime < tope2 && SingletonBehaviour<GameController>.Instance.RoundCount == antes)
			{
				yield return null;
			}
			yield return (object)new WaitForSecondsRealtime(4f);
			Foto();
		}
		for (int vuelta = 0; vuelta < 12; vuelta++)
		{
			if (!Guion.EnMarcha)
			{
				break;
			}
			_ = ModoPrueba.Ultimo;
			try
			{
				ModoPrueba.Paso((KeyCode)117);
			}
			catch (Exception ex6)
			{
				Di("fallo: " + ex6.Message);
			}
			if (ModoPrueba.Ultimo == "no quedan objetos por usar")
			{
				break;
			}
			yield return (object)new WaitForSecondsRealtime(7f);
		}
		Foto();
		if (Guion.EnMarcha)
		{
			Di("ganar el mapa");
			try
			{
				ModoPrueba.Paso((KeyCode)119);
			}
			catch (Exception ex7)
			{
				Di("fallo: " + ex7.Message);
			}
		}
		else
		{
			Di("el mapa ya había terminado por su cuenta");
		}
		yield return (object)new WaitForSecondsRealtime(15f);
		Foto();
		Acabar(quedarse, "FIN");
	}

	private static void Foto()
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			GameController val2 = (SingletonBehaviour<GameController>.IsInitialized ? SingletonBehaviour<GameController>.Instance : null);
			int num = ((val2 == null) ? ((int?)null) : val2.CurrentEncounter?.AllTiles?.Count((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null && ((Component)t).gameObject.activeSelf)) ?? (-1);
			int num2 = (SingletonBehaviour<GameSceneController>.IsInitialized ? SingletonBehaviour<GameSceneController>.Instance.AllGameGridCoords.Count : (-1));
			Di($"foto · guion={Guion.EnMarcha} objetivo={Guion.ObjetivoActual} " + $"losetas a la vista={num} casillas={num2} " + "salas por salir=[" + string.Join(",", Tablero.GruposOcultos.ToArray()) + "] " + $"enemigos={val?.Enemies?.Count ?? (-1)} héroes={val?.ActivePlayers?.Count ?? (-1)} " + $"objetos={Objetos.Puestos.Count} (usados {Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => o.Usado)}, " + $"a la vista {Enumerable.Count(Objetos.Puestos, (Objetos.EnMesa o) => (UnityEngine.Object)(object)o.Vista != (UnityEngine.Object)null && ((Component)o.Vista).gameObject.activeSelf)}) " + $"ronda={((val2 != null) ? val2.RoundCount : (-1))}");
		}
		catch (Exception ex)
		{
			Di("foto: " + ex.Message);
		}
	}

	private static void Acabar(bool quedarse, string como)
	{
		Di(como);
		Activa = false;
		if (!quedarse)
		{
			Application.Quit();
		}
	}

	private static void CerrarCuadros()
	{
		if (Time.unscaledTime < _proximoCuadro)
		{
			return;
		}
		_proximoCuadro = Time.unscaledTime + 1.2f;
		if (_deshacerClic)
		{
			FlechaDeshacerPendiente();
		}
		try
		{
			if (!SingletonBehaviour<UIGame>.IsInitialized)
			{
				return;
			}
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			UILoadingScreen loadingScreen = instance.LoadingScreen;
			if ((UnityEngine.Object)(object)loadingScreen != (UnityEngine.Object)null && loadingScreen.IsWaitingForInput && (UnityEngine.Object)(object)loadingScreen.ButtonLoadingContinue != (UnityEngine.Object)null && ((Component)loadingScreen.ButtonLoadingContinue).gameObject.activeInHierarchy)
			{
				Di("pulsa «Continuar» en la pantalla de carga");
				((UnityEvent)loadingScreen.ButtonLoadingContinue.onClick).Invoke();
				return;
			}
			UIStoryMessageDialog storyMessageDialog = instance.StoryMessageDialog;
			if ((UnityEngine.Object)(object)storyMessageDialog != (UnityEngine.Object)null && ((UIDialogBase)storyMessageDialog).IsVisible)
			{
				// v0.1.14C.041: la flecha solo se clica cuando el guion ya corre («montado y con el guion en marcha»).
				// Antes de eso los cuadros visibles son los del mapa base/selección que acompaña a cualquier .dmap
				// (intro narrada + «Place these tiles…», puertas, héroes): un humano los pasa con «Continuar» —
				// mismos pasos que un mapa único. El recorrido del 20/12 15:28 clica «atrás» en ellos (53 clics),
				// consume/rebobina el montaje y el guion nunca arranca → NO MONTA; los reveals [040] y los avisos
				// de tanda (§12.2/§12.3) aparecen siempre DESPUÉS del arranque del guion, nada se pierde.
				if (_undos > 0 && Guion.EnMarcha && Conversacion.HayDeshacer && (!_soloEnemigos || EsAvisoDeEnemigo(TextoDel((Component)(object)storyMessageDialog))) && (!_deshacerClic || Time.unscaledTime - _deshacerDesde >= 3f) && !((UIDialogBase)storyMessageDialog).IsTweening)
				{
					_deshacerClics++;
					Di("undo #" + _deshacerClics + ": flecha de atras del cuadro narrativo" + (_soloEnemigos ? " (solo-enemigos)" : ""));
					storyMessageDialog.OnButtonBackClicked();
					// v0.1.14C.041: timer solo en el primer clic del intento — si los reintentos cada 3 s lo
					// reinician, el abandono de los 12 s nunca llega y el presupuesto deja de acotar los clics.
					if (!_deshacerClic)
					{
						_deshacerDesde = Time.unscaledTime;
					}
					_deshacerClic = true;
					return;
				}
				Leer((Component)(object)storyMessageDialog);
				if (storyMessageDialog.IsMultipleChoiceMessage)
				{
					Button val = Primera(storyMessageDialog.ButtonChoices);
					if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
					{
						Di("elige la primera opción (cuadro narrativo)");
						storyMessageDialog.OnButtonOptionClicked(val);
					}
				}
				else
				{
					storyMessageDialog.OnContinueButtonClicked();
				}
				return;
			}
			UIMessageViewer messageDialog = instance.MessageDialog;
			if ((UnityEngine.Object)(object)messageDialog != (UnityEngine.Object)null && ((UIDialogBase)messageDialog).IsVisible)
			{
				// v0.1.14C.041: misma puerta que en el cuadro narrativo (ver más arriba).
				if (_undos > 0 && Guion.EnMarcha && Conversacion.HayDeshacer && (!_soloEnemigos || EsAvisoDeEnemigo(TextoDel((Component)(object)messageDialog))) && (!_deshacerClic || Time.unscaledTime - _deshacerDesde >= 3f) && !((UIDialogBase)messageDialog).IsTweening)
				{
					_deshacerClics++;
					Di("undo #" + _deshacerClics + ": flecha de atras del cuadro simple" + (_soloEnemigos ? " (solo-enemigos)" : ""));
					messageDialog.OnButtonBackClicked();
					// v0.1.14C.041: timer solo en el primer clic del intento (ver comentario de la rama narrativa).
					if (!_deshacerClic)
					{
						_deshacerDesde = Time.unscaledTime;
					}
					_deshacerClic = true;
					return;
				}
				Leer((Component)(object)messageDialog);
				Button val2 = Primera(messageDialog.ButtonChoices);
				if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
				{
					Di("elige la primera opción (cuadro simple)");
					messageDialog.OnButtonOptionClicked(val2);
				}
				else
				{
					messageDialog.OnButtonContinueClicked();
				}
			}
		}
		catch (Exception ex)
		{
			Di("cerrando un cuadro: " + ex.Message);
		}
	}

	private static void Leer(Component cuadro)
	{
		try
		{
			IEnumerable<string> values = from t in cuadro.GetComponentsInChildren<TMP_Text>()
				where (UnityEngine.Object)(object)t != (UnityEngine.Object)null && ((Component)t).gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text)
				select t.text.Replace("\n", " ").Trim();
			Di("el cuadro dice: " + string.Join(" | ", values));
		}
		catch (Exception ex)
		{
			Di("leyendo el cuadro: " + ex.Message);
		}
	}

	// v0.1.14C.035 O8b: mismo texto que Leer(), pero devuelto para poder filtrar qué clases de cuadro
	// clican la flecha cuando el presupuesto viene de «undoenemigos=».
	private static string TextoDel(Component cuadro)
	{
		try
		{
			IEnumerable<string> values = from t in cuadro.GetComponentsInChildren<TMP_Text>()
				where (UnityEngine.Object)(object)t != (UnityEngine.Object)null && ((Component)t).gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text)
				select t.text.Replace("\n", " ").Trim();
			return string.Join(" | ", values);
		}
		catch (Exception ex)
		{
			Di("leyendo el cuadro: " + ex.Message);
			return "";
		}
	}

	// v0.1.14C.035 O8b: aviso de colocación de enemigo («pon_esta» → "Place <X> here."); las losetas dicen
	// «Place these tiles: …» y las puertas «And also: • …», ninguno lleva «here.» — filtro suficiente en prueba.
	private static bool EsAvisoDeEnemigo(string texto)
	{
		return !string.IsNullOrEmpty(texto) && texto.IndexOf("here.", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static Button Primera(Button[] botones)
	{
		return botones?.FirstOrDefault((Button b) => (UnityEngine.Object)(object)b != (UnityEngine.Object)null && ((Component)b).gameObject.activeInHierarchy && ((Selectable)b).interactable);
	}

	// v0.1.14C.033: vigía del clic de deshacer en curso. Devuelve true cuando el arnés puede
	// clicar otra vez la flecha: mientras no haya confirmación, re-cliquear cada 3 s cubre el caso
	// del cuadro narrativo cuyo primer clic solo terminó el revelado; a los 12 s se da el undo por
	// fallón (registro de posible colgadura) y se consume una plaza — sin esto, un cuadro colgado
	// con HayDeshacer encendido re-clicaría indefinidamente. La confirmación es que el espejo
	// Conversacion.HayDeshacer se apague: llegó a ejecutarse Suelta() → el cuadro retrocedió.
	private static void FlechaDeshacerPendiente()
	{
		if (!Conversacion.HayDeshacer)
		{
			_deshacerClic = false;
			_undos--;
			Di("undo confirmado: el cuadro retrocedió (O8 OK); quedan " + _undos);
			return;
		}
		if (Time.unscaledTime - _deshacerDesde > 12f)
		{
			_deshacerClic = false;
			_undos--;
			Di("undo SIN CONFIRMAR tras 12 s: el retroceso no se resolvió (posible colgadura, revisar O8); quedan " + _undos);
		}
	}
}
