using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.UI;
using NodeCanvas.DialogueTrees;
using NodeCanvas.Framework;
using TMPro;
using UnityEngine;

namespace DescentForge;

public static class GuionBase
{
	public enum Cola
	{
		Las_dos,
		Simple,
		Narrativa
	}

	private static readonly string[] OVERRIDES = new string[11]
	{
		"_endOfRoundTreeOverride", "_endOfQuestTreeOverride", "_heroAttackTreeOverride", "_enemyAttackLoopOverride", "_enemyAttackSelectionTreeOverride", "_enemyConfusionSelectionTreeOverride", "_timersTreeOverride", "_manualDefeatEnemyOverride", "_manualDefeatHeroOverride", "_afterSetupOverride",
		"_tacticsSelectionOverride"
	};

	private static bool _callado;

	private static readonly HashSet<string> TIEMPOS_DE_TODOS = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "DT Universal Timers", "DT Fire End of Round", "DT Tactic Selection", "DT Default After Setup" };

	private static FieldInfo _campoTiempos;

	private static string _ultimoAjeno;

	private static int _vecesAjeno;

	private static int _vecesVacio;

	private static int _vistoVacio;

	private static readonly string[] INTOCABLES = new string[9] { "END_ENCOUNTER", "END_OF_QUEST", "QUEST_WON", "QUEST_LOST", "UI_DEFEAT_HERO", "UI_WOUND_HERO", "HERO_DEFEATED_MESSAGE", "HERO_DEFATED_FLIP", "REMEMBRANCE_HILT_REVIVE" };

	private static readonly string[] RELLENOS = new string[1] { "CHAR_NAME" };

	// v0.1.14C.014: marcas del escenario base prestado («OBSTACLE COURSE», «circuito de obstáculos»).
	// Cuando un cuadro ya se ha mostrado el texto suele venir localizado, así que además de la
	// clave MAYÚSCULAS se reconoce por contenido; añade aquí marcadores de otros idiomas si hiciera falta.
	private static readonly string[] AJENAS = new string[3] { "OBSTACLE", "obstáculo", "obstaculo" };

	private static readonly HashSet<string> _crudosVistos = new HashSet<string>();

	private static float _proximoCrudo;

	private static float _proximo;

	public static void Reiniciar()
	{
		_callado = false;
		_vecesVacio = 0;
		_vistoVacio = 0;
		_vecesAjeno = 0;
		_ultimoAjeno = null;
		_crudosVistos.Clear();
	}

	public static int Callar()
	{
		if (!SingletonBehaviour<GameController>.IsInitialized)
		{
			return 0;
		}
		GameEncounter currentEncounter = SingletonBehaviour<GameController>.Instance.CurrentEncounter;
		if ((UnityEngine.Object)(object)currentEncounter == (UnityEngine.Object)null)
		{
			return 0;
		}
		int num = 0;
		num += Apartar(ref currentEncounter.SetupTree, "SetupTree");
		num += Apartar(ref currentEncounter.EndEncounterTree, "EndEncounterTree");
		Type type = ((object)currentEncounter).GetType();
		string[] oVERRIDES = OVERRIDES;
		foreach (string text in oVERRIDES)
		{
			FieldInfo field = type.GetField(text, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (!(field == null))
			{
				object? value = field.GetValue(currentEncounter);
				DialogueTreeController val = (DialogueTreeController)((value is DialogueTreeController) ? value : null);
				if (val != null)
				{
					Parar(val, text);
					field.SetValue(currentEncounter, null);
					num++;
				}
			}
		}
		num += CallarTiempos();
		CerrarMensaje();
		_callado = true;
		// v0.1.14C.014: encender ya el vigilante — los mensajes del escenario base prestado se
		// tiran también durante la carga/montaje, no solo cuando toque su texto exacto.
		Tablero.EsNuestra();
		if (num > 0)
		{
			Bootstrap.Log($"guion de la escena base callado: {num} árbol(es) apartados");
		}
		return num;
	}

	public static int CallarTiempos()
	{
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			DialogueTreeControllerTimingManager val = ((instance != null) ? instance.DtcTimingManager : null);
			if (val == null)
			{
				return 0;
			}
			if (_campoTiempos == null)
			{
				_campoTiempos = ((object)val).GetType().GetField("_allRegisteredDTCs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (!(_campoTiempos?.GetValue(val) is Dictionary<DialogueTreeControllerTimingWindows, List<DialogueTreeControllerTiming>> dictionary))
			{
				return 0;
			}
			foreach (KeyValuePair<DialogueTreeControllerTimingWindows, List<DialogueTreeControllerTiming>> item in dictionary)
			{
				for (int num2 = item.Value.Count - 1; num2 >= 0; num2--)
				{
					DialogueTreeControllerTiming val2 = item.Value[num2];
					if ((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
					{
						item.Value.RemoveAt(num2);
					}
					else
					{
						string text = (((UnityEngine.Object)val2).name ?? "").Trim();
						if (!TIEMPOS_DE_TODOS.Contains(text))
						{
							item.Value.RemoveAt(num2);
							DialogueTreeController component = ((Component)val2).GetComponent<DialogueTreeController>();
							if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
							{
								Parar(component, text);
							}
							Bootstrap.Log($"  · fuera de la ventana {item.Key}: «{text}» (de la misión prestada)");
							num++;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude callar las ventanas de tiempo: " + ex.Message);
		}
		return num;
	}

	private static int Apartar(ref DialogueTreeController campo, string nombre)
	{
		if ((UnityEngine.Object)(object)campo == (UnityEngine.Object)null)
		{
			return 0;
		}
		Parar(campo, nombre);
		campo = null;
		return 1;
	}

	private static void Parar(DialogueTreeController arbol, string nombre)
	{
		try
		{
			if ((UnityEngine.Object)(object)arbol != (UnityEngine.Object)null && ((GraphOwner)arbol).isRunning)
			{
				((GraphOwner)arbol).StopBehaviour(true);
				Bootstrap.Log("  · parado «" + nombre + "», que ya estaba en marcha");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  · no pude parar «" + nombre + "»: " + ex.Message);
		}
	}

	public static void CerrarMensaje()
	{
		CerrarMensaje(Cola.Las_dos);
	}

	public static void CerrarMensaje(Cola cual)
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if (!((UnityEngine.Object)(object)instance == (UnityEngine.Object)null))
			{
				if (cual != Cola.Narrativa && instance.Messages != null && instance.Messages.IsShowingMessage)
				{
					instance.Messages.Reset();
				}
				if (cual != Cola.Simple && instance.StoryMessages != null && instance.StoryMessages.IsShowingMessage)
				{
					instance.StoryMessages.Reset();
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude cerrar el mensaje: " + ex.Message);
		}
	}

	private static void TirarMensajeAjeno()
	{
		try
		{
			if (!SingletonBehaviour<UIGame>.IsInitialized)
			{
				return;
			}
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			// v0.1.14C.014: el cuadro de selección de héroes es nuestro — nunca se toca.
			if (((UnityEngine.Object)(object)instance.StoryMessageDialog != (UnityEngine.Object)null) && ((UIStoryMessageDialog)((UIDialogBase)instance.StoryMessageDialog)).IsHeroSelect)
			{
				return;
			}
			object obj = null;
			bool flag = false;
			if ((UnityEngine.Object)(object)instance.MessageDialog != (UnityEngine.Object)null && ((UIDialogBase)instance.MessageDialog).IsVisible)
			{
				obj = instance.MessageDialog;
			}
			else if ((UnityEngine.Object)(object)instance.StoryMessageDialog != (UnityEngine.Object)null && ((UIDialogBase)instance.StoryMessageDialog).IsVisible)
			{
				obj = instance.StoryMessageDialog;
				flag = true;
			}
			if (obj == null)
			{
				_vecesVacio = 0;
				_vistoVacio = 0;
				return;
			}
			string text = CuerpoDelCuadro(obj);
			if (text != null && string.IsNullOrWhiteSpace(text))
			{
				if (++_vistoVacio >= 2)
				{
					CuadroVacio();
				}
				return;
			}
			_vistoVacio = 0;
			string text2 = TextoDelCuadro(obj);
			if (string.IsNullOrEmpty(text2))
			{
				CuadroVacio();
			}
			else
			{
				// v0.1.14C.014: fuera de formato-CLAVE también se descarta lo que sea del escenario
				// prestado (se reconoce por contenido localizado); los INTocables pasan intactos.
				if (Intocable(text2) || (!EsUnaClave(text2) && !AjenoPorContenido(text2)))
				{
					return;
				}
				if (text2 == _ultimoAjeno && ++_vecesAjeno > 3)
				{
					if (_vecesAjeno == 4)
					{
						Bootstrap.Log("«" + text2 + "» insiste: se le deja pasar, el juego lo necesita para seguir");
					}
					return;
				}
				if (text2 != _ultimoAjeno)
				{
					_ultimoAjeno = text2;
					_vecesAjeno = 1;
				}
				Bootstrap.Log("cuadro de la misión prestada: «" + text2 + "»; se retira");
				CerrarMensaje((!flag) ? Cola.Simple : Cola.Narrativa);
				object obj2 = ((obj is UIDialogAlpha) ? obj : null);
				if (obj2 != null)
				{
					((UIDialogBase)obj2).SetVisibility(false, false);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("al tirar un cuadro ajeno: " + ex.Message);
		}
	}

	private static void CuadroVacio()
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if ((UnityEngine.Object)(object)instance == (UnityEngine.Object)null)
			{
				return;
			}
			UIGame instance2 = SingletonBehaviour<UIGame>.Instance;
			if (instance2 != null)
			{
				UIStoryMessageDialog storyMessageDialog = instance2.StoryMessageDialog;
				if (((storyMessageDialog != null) ? new bool?(storyMessageDialog.IsHeroSelect) : ((bool?)null)) == true)
				{
					return;
				}
			}
			if (++_vecesVacio > 3)
			{
				if (_vecesVacio == 4)
				{
					Bootstrap.Log("un cuadro vacío no se va al continuar; se deja estar");
				}
			}
			else if (instance.Messages != null && instance.Messages.IsShowingMessage)
			{
				instance.Messages.SubmitMessageFinish(false, 0, 0f);
				Bootstrap.Log("cuadro vacío del prefab: se continúa sin enseñarlo (el objeto hace su acción igual)");
			}
			else if (instance.StoryMessages != null && instance.StoryMessages.IsShowingMessage)
			{
				instance.StoryMessages.SubmitMessageFinish(false, 0, 0f);
				Bootstrap.Log("cuadro narrativo vacío: se continúa sin enseñarlo");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("al continuar un cuadro vacío: " + ex.Message);
		}
	}

	// v0.1.14C.014: ¿el texto pertenece al escenario base prestado? Además de la clave
	// MAYÚSCULAS (EsUnaClave), se reconoce por contenido localizado; sin localización del juego
	// a mano, añade aquí las marcas que falten en otros idiomas.
	private static bool AjenoPorContenido(string texto)
	{
		if (string.IsNullOrEmpty(texto))
		{
			return false;
		}
		string[] aJENAS = AJENAS;
		for (int i = 0; i < aJENAS.Length; i++)
		{
			if (texto.IndexOf(aJENAS[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static bool Intocable(string t)
	{
		t = t.Trim();
		string[] iNTOCABLES = INTOCABLES;
		foreach (string value in iNTOCABLES)
		{
			if (t.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static void CazarCrudos()
	{
		try
		{
			if (!SingletonBehaviour<UIGame>.IsInitialized)
			{
				return;
			}
			Component instance = (Component)(object)SingletonBehaviour<UIGame>.Instance;
			if ((UnityEngine.Object)(object)instance == (UnityEngine.Object)null)
			{
				return;
			}
			TMP_Text[] componentsInChildren = instance.GetComponentsInChildren<TMP_Text>(false);
			foreach (TMP_Text val in componentsInChildren)
			{
				string text = ((val != null) ? val.text : null);
				if (string.IsNullOrWhiteSpace(text))
				{
					continue;
				}
				text = text.Trim();
				if (!EsUnaClave(text))
				{
					continue;
				}
				if (FFGTools.Contains<string>(RELLENOS, text))
				{
					val.text = "";
					if (_crudosVistos.Add(text))
					{
						Bootstrap.Log("rótulo «" + ((UnityEngine.Object)val).name + "» traía el relleno «" + text + "» del prefab; se vacía");
					}
				}
				else if (_crudosVistos.Add(text))
				{
					Bootstrap.Log("NOMBRE EN CRUDO en pantalla: «" + text + "» (rótulo «" + ((UnityEngine.Object)val).name + "»). El juego no sabe traducir esa clave");
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("cazando nombres en crudo: " + ex.Message);
		}
	}

	public static bool EsClaveEnCrudo(string t)
	{
		return EsUnaClave(t);
	}

	private static bool EsUnaClave(string t)
	{
		t = t.Trim();
		if (t.Length < 4 || t.Length > 60)
		{
			return false;
		}
		string text = t;
		foreach (char c in text)
		{
			if (!char.IsUpper(c) && !char.IsDigit(c) && c != '_')
			{
				return false;
			}
		}
		return t.IndexOf('_') > 0;
	}

	private static string CuerpoDelCuadro(object cuadro)
	{
		object? obj = cuadro.GetType().GetField("TextMessage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(cuadro);
		TMP_Text val = (TMP_Text)((obj is TMP_Text) ? obj : null);
		if (val == null)
		{
			return null;
		}
		return val.text ?? "";
	}

	private static string TextoDelCuadro(object cuadro)
	{
		string[] array = new string[3] { "TextMessage", "TextTitle", "LabelMessage" };
		foreach (string name in array)
		{
			object? obj = cuadro.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(cuadro);
			TMP_Text val = (TMP_Text)((obj is TMP_Text) ? obj : null);
			if (val != null && !string.IsNullOrWhiteSpace(val.text))
			{
				return val.text;
			}
		}
		Component val2 = (Component)((cuadro is Component) ? cuadro : null);
		if (val2 != null)
		{
			TMP_Text[] componentsInChildren = val2.GetComponentsInChildren<TMP_Text>(true);
			foreach (TMP_Text val3 in componentsInChildren)
			{
				if (!string.IsNullOrWhiteSpace(val3.text))
				{
					return val3.text;
				}
			}
		}
		return null;
	}

	public static void Empezar()
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Invalid comparison between Unknown and I4
		try
		{
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			GameData instance2 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance2 != null) ? instance2.Data : null);
			if (!((UnityEngine.Object)(object)instance == (UnityEngine.Object)null) && val != null && (int)val.CurrentGamePhase != 1)
			{
				instance.SetGamePhase((GamePhase)1, true, true, false);
				Bootstrap.Log("fase de héroe: el encuentro es nuestro");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude poner la fase: " + ex.Message);
		}
	}

	public static void Latido()
	{
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Invalid comparison between Unknown and I4
		if (Tablero.EsNuestraEscena)
		{
			try
			{
				TirarMensajeAjeno();
			}
			catch (Exception ex)
			{
				Bootstrap.Log("al mirar los cuadros: " + ex.Message);
			}
			try
			{
				Guion.VigilarObjetivo();
			}
			catch (Exception ex2)
			{
				Bootstrap.Log("vigilando el objetivo: " + ex2.Message);
			}
		}
		if (Tablero.EsNuestraEscena && Time.unscaledTime >= _proximoCrudo)
		{
			_proximoCrudo = Time.unscaledTime + 2f;
			CazarCrudos();
		}
		if (!Tablero.Montado || !Guion.EnMarcha || !_callado || Time.unscaledTime < _proximo)
		{
			return;
		}
		_proximo = Time.unscaledTime + 1f;
		try
		{
			GameController instance = SingletonBehaviour<GameController>.Instance;
			GameEncounter val = ((instance != null) ? instance.CurrentEncounter : null);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && ((UnityEngine.Object)(object)val.SetupTree != (UnityEngine.Object)null || (UnityEngine.Object)(object)val.EndEncounterTree != (UnityEngine.Object)null))
			{
				Bootstrap.Log("al encuentro le ha vuelto a salir guion; se calla otra vez");
				Callar();
			}
			CallarTiempos();
			GameData instance2 = SingletonBehaviour<GameData>.Instance;
			SerializedGame val2 = ((instance2 != null) ? instance2.Data : null);
			if (val2 != null && (int)val2.CurrentGamePhase == 3)
			{
				Empezar();
			}
		}
		catch (Exception ex3)
		{
			Bootstrap.Log("vigilando el guion base: " + ex3.Message);
		}
	}

	public static int ApartarEnemigosSuyos()
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (val?.Enemies == null)
			{
				return 0;
			}
			List<SerializedEnemy> list = val.Enemies.Where((SerializedEnemy e) => e != null && !Guion.Nuestros.Contains(e.GUID)).ToList();
			foreach (SerializedEnemy item in list)
			{
				val.Enemies.Remove(item);
			}
			if (list.Count > 0)
			{
				Bootstrap.Log($"apartados {list.Count} enemigo(s) de la misión anfitriona");
			}
			return list.Count;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude apartar sus enemigos: " + ex.Message);
			return 0;
		}
	}
}
