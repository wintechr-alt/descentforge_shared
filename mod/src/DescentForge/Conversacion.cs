using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.UI;
using NodeCanvas.DialogueTrees;
using UnityEngine;

namespace DescentForge;

public static class Conversacion
{
	private class ActorPropio : IDialogueActor
	{
		private readonly string _nombre;

		private readonly Sprite _retrato;

		public string name => _nombre;

		public Texture2D portrait
		{
			get
			{
				if (!((UnityEngine.Object)(object)_retrato != (UnityEngine.Object)null))
				{
					return null;
				}
				return _retrato.texture;
			}
		}

		public Sprite portraitSprite => _retrato;

		public Color dialogueColor
		{
			get
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return Color.white;
			}
		}

		public Vector3 dialoguePosition
		{
			get
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				return Vector3.zero;
			}
		}

		public Transform transform => null;

		public ActorPropio(string nombre, Sprite retrato)
		{
			_nombre = nombre;
			_retrato = retrato;
		}
	}

	private const int MAX_ENCADENADOS = 24;

	private static readonly Queue<Action> _cola = new Queue<Action>();

	private static bool _ocupado;

	private static float _desde;

	private static Action _pendiente;

	// v0.1.14C.036 (defecto 2 de O8b): el callback de «deshacer» de los paneles de colocación
	// (losetas/objetos/enemigos) ya NO vive en un slot estático compartido (_alDeshacer, eliminado); viaja como
	// parámetro `deshacer` desde Aviso(…) hasta el cuadro concreto que lo muestra. Antes se escribía al llamar a
	// Aviso y solo se drenaba cuando el cuadro SE MOSTRABA: con la cola de Conversacion otro Aviso podía pisarlo
	// mientras tanto (una narración encadenada lo dejaba a null) o un cuadro distinto podía heredarlo — «back»
	// fantasma sobre bandas ya muertas (§12.5, hallazgo 2).

	// v0.1.14C.033: copia viva del «CallbackUndo» cableado, para que el arnés de autoprueba (O8)
	// sepa si la flecha de atras del cuadro visible ejecuta un deshacer real antes de pulsarla.
	private static Action _deshacerVivo;

	public static bool HayDeshacer
	{
		get
		{
			return _deshacerVivo != null;
		}
	}

	private const float PACIENCIA = 6f;

	private static bool _avisadoEspera;

	private static float _cerradoEn = -10f;

	private const StoryMessageBackgroundType FONDO_POR_DEFECTO = (StoryMessageBackgroundType)7;

	public static bool HayCuadro
	{
		get
		{
			if (_ocupado || _cola.Count > 0)
			{
				return true;
			}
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
	}

	public static bool RecienCerrado => Time.unscaledTime - _cerradoEn < 0.5f;

	// v0.1.14C.036: el «deshacer» viaja con el cuadro propio hasta el privado que lo muestra (antes: slot estático _alDeshacer).
	public static bool Mostrar(Dcamp c, Dcamp.Dialogo d, Action alTerminar, Action deshacer = null)
	{
		return Encolar(() => Mostrar(c, d, alTerminar, 0, deshacer), alTerminar);
	}

	private static bool JuegoConCuadro()
	{
		if (_ocupado)
		{
			return false;
		}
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
				if (flag2 != true)
				{
					result = ((OtraPantalla() != null) ? 1 : 0);
					goto IL_0089;
				}
			}
			result = 1;
			goto IL_0089;
			IL_0089:
			return (byte)result != 0;
		}
		catch
		{
			return false;
		}
	}

	public static string OtraPantalla()
	{
		try
		{
			if (!SingletonBehaviour<UIGame>.IsInitialized)
			{
				return null;
			}
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			if ((UnityEngine.Object)(object)instance == (UnityEngine.Object)null)
			{
				return null;
			}
			(string, UIDialogBase)[] array = new (string, UIDialogBase)[10]
			{
				("inventario", (UIDialogBase)(object)instance.InventoryDialog),
				("registro", (UIDialogBase)(object)instance.QuestLog),
				("diario de campaña", (UIDialogBase)(object)instance.CampaignLog),
				("ficha de enemigo", (UIDialogBase)(object)instance.EnemyInfoDialog),
				("carta de héroe", (UIDialogBase)(object)instance.HeroDialog),
				("hazañas", (UIDialogBase)(object)instance.FeatsDialog),
				("ajustes", (UIDialogBase)(object)instance.SettingsDialog),
				("elegir arma", (UIDialogBase)(object)instance.HeroWeaponSelectDialog),
				("glosario", (UIDialogBase)(object)instance.Glossary),
				("vista de héroe", (UIDialogBase)(object)instance.HeroMenu?.DialogHeroView)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (result, val) = array[i];
				if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && val.IsVisible)
				{
					return result;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool Encolar(Func<bool> mostrar, Action alTerminar)
	{
		if (_ocupado || _cola.Count > 0 || JuegoConCuadro())
		{
			if (!_ocupado && !_avisadoEspera)
			{
				_avisadoEspera = true;
				string text = OtraPantalla();
				Bootstrap.Log((text != null) ? ("el jugador tiene abierto «" + text + "»: el nuestro espera a que lo cierre") : "hay un mensaje del juego a la vista: el nuestro espera a que termine");
			}
			_cola.Enqueue(() =>
			{
				_pendiente = alTerminar;
				if (!mostrar())
				{
					Suelta();
					alTerminar?.Invoke();
				}
			});
			return true;
		}
		_ocupado = true;
		_desde = Time.unscaledTime;
		_pendiente = alTerminar;
		if (mostrar())
		{
			return true;
		}
		Suelta();
		return false;
	}

	private static void Suelta()
	{
		_cerradoEn = Time.unscaledTime;
		_ocupado = false;
		_pendiente = null;
		_deshacerVivo = null; // v0.1.14C.033: el cuadro que llevaba el deshacer ya no existe
		if (_cola.Count != 0)
		{
			Action action = _cola.Dequeue();
			_ocupado = true;
			_desde = Time.unscaledTime;
			action();
		}
	}

	public static void Latido()
	{
		if (!_ocupado && _cola.Count > 0 && !JuegoConCuadro())
		{
			_avisadoEspera = false;
			Action action = _cola.Dequeue();
			_ocupado = true;
			_desde = Time.unscaledTime;
			try
			{
				action();
				return;
			}
			catch (Exception ex)
			{
				Bootstrap.Log("sacando un cuadro que esperaba: " + ex.Message);
				Suelta();
				return;
			}
		}
		if (!_ocupado || Time.unscaledTime - _desde < 6f)
		{
			return;
		}
		/* DIAGNÓSTICO-LATIDO: while a cutscene plays, neither Messages.IsShowingMessage
		   nor StoryMessages.IsShowingMessage is true (it uses UICutscene), so the
		   watchdog below would false-trigger after PACIENCIA seconds: it closes our box,
		   advances the queue via Suelta(), and alTerminar runs a second time when the
		   cutscene ends. Keep the timer refreshed while a cutscene is in progress. */
		if (Cinematica.EnMarcha)
		{
			_desde = Time.unscaledTime;
			return;
		}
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
				if (flag2 != true)
				{
					Action pendiente = _pendiente;
					_pendiente = null;
					Bootstrap.Log($"un cuadro se cerró sin avisar ({6f:0}s sin ninguno a la " + "vista); se sigue" + ((pendiente != null) ? " y se cierra lo suyo" : ""));
					try
					{
						pendiente?.Invoke();
					}
					catch (Exception ex2)
					{
						Bootstrap.Log("cerrando lo del cuadro perdido: " + ex2.Message);
					}
					Suelta();
					return;
				}
			}
			_desde = Time.unscaledTime;
		}
		catch
		{
			_ocupado = false;
			_pendiente = null;
			_deshacerVivo = null; // v0.1.14C.033: espejo descartado con todo lo demás
		}
	}

	public static void Vaciar()
	{
		_avisadoEspera = false;
		_cola.Clear();
		_ocupado = false;
		_pendiente = null;
		_deshacerVivo = null; // v0.1.14C.033: el arnés no debe ver deshacer ya montado
	}

	public static bool Aviso(string texto, Action alCerrar)
	{
		return Aviso(texto, alCerrar, null);
	}

	// v0.1.14C.020: versión con callback de deshacer. Cuando «deshacer» no es nulo, el cuadro
	// deja activa la flecha de arriba a la izquierda; al pulsarla se ejecuta «Suelta()» (libera
	// la cola propia) y después «deshacer», igual que el vanilla en MessageController invoca a
	// «CallbackUndo» al cerrar un mensaje por «back».
	public static bool Aviso(string texto, Action alCerrar, Action deshacer)
	{
		Dcamp.Dialogo dialogo = new Dcamp.Dialogo
		{
			Id = "mini_" + Math.Abs((texto ?? "").GetHashCode()),
			Tipo = "normal",
			Texto = texto
		};
		Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", texto);
		Terminos.Confirmar();
		// v0.1.14C.036: el deshacer se enlaza al cuadro concreto que va a mostrarse (antes: _alDeshacer estático).
		return Mostrar(null,dialogo, alCerrar, deshacer);
	}

	private static IEnumerator TrasCinematica(Action seguir)
	{
		yield return null;
		float hasta = Time.unscaledTime + 600f;
		while (Cinematica.EnMarcha && Time.unscaledTime < hasta)
		{
			yield return null;
		}
		seguir?.Invoke();
	}

	private static bool Mostrar(Dcamp c, Dcamp.Dialogo d, Action alTerminar, int hondura, Action deshacer = null)
	{
		if (d == null)
		{
			_deshacerVivo = null; // v0.1.14C.036: cuadro inexistente → nada que rebobine (antes el slot estático seguía prendido).
			return false;
		}
		if (d.SoloSi != null)
		{
			Progreso estado = Acciones.Estado;
			if (estado != null && !estado.Vale(d.SoloSi))
			{
				Dcamp.Dialogo dialogo = c?.Dialogo_(d.SaltarA);
				Bootstrap.Log($"«{d.Id}» no sale: «{d.SoloSi.Variable}» no vale {d.SoloSi.Valor}" + ((dialogo != null) ? ("; se salta a «" + dialogo.Id + "»") : ""));
				if (dialogo != null && dialogo != d && hondura < 24)
				{
					return Mostrar(c, dialogo, alTerminar, hondura + 1, deshacer); // v0.1.14C.036: el salto conserva el deshacer del aviso original.
				}
				alTerminar?.Invoke();
				return true;
			}
		}
		Dcamp.Dialogo siguiente = c?.Dialogo_(d.Siguiente);
		if (siguiente != null && hondura < 24)
		{
			Action resto = alTerminar;
			alTerminar = () =>
			{
				Encolar(() => Mostrar(c, siguiente, resto, hondura + 1), resto);
			};
		}
		else if (siguiente != null)
		{
			Bootstrap.Log("«" + d.Id + "» encadena demasiados diálogos seguidos; se corta");
		}
		if (d.Acciones != null && d.Acciones.Count > 0)
		{
			Action tras = alTerminar;
			List<Dcamp.Accion> suyas = d.Acciones;
			alTerminar = () =>
			{
				Acciones.Ejecutar(c, suyas, tras);
			};
		}
		if (d.Tipo == "cutscene")
		{
			DescentForgeRuntime anfitrion = DescentForgeRuntime.Anfitrion;
			Action action = alTerminar;
			if ((UnityEngine.Object)(object)anfitrion != (UnityEngine.Object)null && Cinematica.Poner(d.Cinematica, (MonoBehaviour)(object)anfitrion))
			{
				((MonoBehaviour)anfitrion).StartCoroutine(TrasCinematica(action));
				return true;
			}
			Bootstrap.Log("«" + d.Id + "»: la cinemática «" + d.Cinematica + "» no se puede poner; se sigue");
			action?.Invoke();
			return true;
		}
		try
		{
			PrepararVirtud(d);
			if (TieneReparto(d))
			{
				MostrarNarrativo(c, d, alTerminar, siguiente == null, deshacer); // v0.1.14C.036: el deshacer del aviso llega hasta este cuadro terminal.
				return true;
			}
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			MessageController val = ((instance != null) ? instance.Messages : null);
			UIMessageViewer val2 = (SingletonBehaviour<UIGame>.IsInitialized ? SingletonBehaviour<UIGame>.Instance.MessageDialog : null);
			if (val == null || (UnityEngine.Object)(object)val2 == (UnityEngine.Object)null)
			{
				if (((instance != null) ? instance.StoryMessages : null) != null)
				{
					MostrarNarrativo(c, d, alTerminar, siguiente == null, deshacer); // v0.1.14C.036: ídem por la ruta de MessageController directo.
					return true;
				}
				Bootstrap.Log("«" + d.Id + "» no tiene dónde salir ahora; se intentará más tarde");
				return false;
			}
			if (EsEleccion(d) && d.Opciones != null && d.Opciones.Count > 0)
			{
				MostrarEleccion(c, d, val, val2, alTerminar);
			}
			else
			{
				MostrarSimple(c, d, val, val2, alTerminar, deshacer); // v0.1.14C.036: el deshacer del aviso llega hasta este cuadro terminal.
			}
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo mostrar el diálogo «" + d.Id + "»: " + ex.Message);
			return false;
		}
	}

	private static SerializedPlayer VirtudDe(Dcamp.Dialogo d, out HeroModel modelo)
	{
		modelo = null;
		if (d?.Tipo != "virtue" || string.IsNullOrEmpty(d.Heroe))
		{
			return null;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		object obj;
		if (instance == null)
		{
			obj = null;
		}
		else
		{
			SerializedGame data = instance.Data;
			obj = ((data != null) ? data.GetPlayer(d.Heroe, false) : null);
		}
		SerializedPlayer result = (SerializedPlayer)obj;
		modelo = UserCollectionManager.GetHero(d.Heroe, false);
		if (!((UnityEngine.Object)(object)modelo == (UnityEngine.Object)null))
		{
			return result;
		}
		return null;
	}

	private static void PrepararVirtud(Dcamp.Dialogo d)
	{
		if (VirtudDe(d, out var modelo) == null)
		{
			if (d?.Tipo == "virtue" && !string.IsNullOrEmpty(d.Heroe))
			{
				Bootstrap.Log("virtud de «" + d.Heroe + "»: no va en el grupo; sale como elección normal");
			}
			return;
		}
		if (d.Opciones == null)
		{
			d.Opciones = new List<Dcamp.Opcion>();
		}
		while (d.Opciones.Count < 2)
		{
			d.Opciones.Add(new Dcamp.Opcion());
		}
		Terminos.Clave("DLG_" + d.Id + "_OPT0", FFGLocalization.Get(modelo.VirtueOneKey));
		Terminos.Clave("DLG_" + d.Id + "_OPT1", FFGLocalization.Get(modelo.VirtueTwoKey));
		Terminos.Confirmar();
	}

	private static void SumarVirtud(Dcamp.Dialogo d, int elegida)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		if (elegida == 0 || elegida == 1)
		{
			SerializedPlayer val = VirtudDe(d, out var _);
			if (val != null)
			{
				int num = Math.Max(1, d.Peso);
				SerializedPlayer.IntFields val2 = (SerializedPlayer.IntFields)((elegida == 0) ? 3 : 4);
				int num2 = ((elegida == 0) ? val.VirtueOneValue : val.VirtueTwoValue);
				SerializedPlayer.SetIntField(val, val2, num2 + num);
				Bootstrap.Log($"virtud {elegida + 1} de {d.Heroe}: {num2} → {num2 + num}");
			}
		}
	}

	private static bool EsEleccion(Dcamp.Dialogo d)
	{
		if (!(d.Tipo == "choice"))
		{
			return d.Tipo == "virtue";
		}
		return true;
	}

	private static bool TieneReparto(Dcamp.Dialogo d)
	{
		if (string.IsNullOrEmpty(d.Personaje))
		{
			if (d.Reparto != null)
			{
				return d.Reparto.Length != 0;
			}
			return false;
		}
		return true;
	}

	private static void MostrarNarrativo(Dcamp c, Dcamp.Dialogo d, Action alTerminar, bool ultimo, Action deshacer = null)
	{
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Expected Obj, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Expected Obj, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected Obj, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Expected Obj, but got Unknown
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		IMessageRequest val2;
		if (EsEleccion(d) && d.Opciones != null && d.Opciones.Count > 0)
		{
			List<Dcamp.Opcion> opciones = d.Opciones.Take(5).ToList();
			MultipleChoiceMessageRequest val = new MultipleChoiceMessageRequest
			{
				Key = ClaveDeEleccion(d)
			};
			for (int i = 0; i < opciones.Count; i++)
			{
				val.Choices.Add(new MessageChoice(Terminos.DeOpcion(d, i)));
			}
			val.CallbackChoice = (int elegida) =>
			{
				Suelta();
				SumarVirtud(d, elegida);
				if (elegida >= 0 && elegida < opciones.Count)
				{
					Acciones.Ejecutar(c, opciones[elegida].Entonces, alTerminar);
				}
				else
				{
					alTerminar?.Invoke();
				}
			};
			val2 = (IMessageRequest)(object)val;
		}
		else
		{
			val2 = (IMessageRequest)new MessageRequest
			{
				Key = Terminos.DeDialogo(d, titulo: false),
				CallbackContinue = () =>
				{
					Suelta();
					alTerminar?.Invoke();
				}
			};
		}
		// v0.1.14C.036: el «deshacer» llega como parámetro propio de este cuadro (antes: slot estático _alDeshacer, que cualquier Aviso posterior podía pisar o drenar antes de tiempo — defecto 2 de O8b).
		Action deshacerPendiente = deshacer;
		if (deshacerPendiente != null)
		{
			val2.CallbackUndo = () =>
			{
				Suelta();
				try
				{
					deshacerPendiente.Invoke();
				}
				catch (Exception exUndo)
				{
					Bootstrap.Log("deshacer de «" + d.Id + "»: " + exUndo.GetType().Name + ": " + exUndo.Message); // v0.1.14C.037: tipo + rastro completo, para localizar el cast sin adivinar
					if (exUndo.StackTrace != null)
					{
						Bootstrap.Log("deshacer de «" + d.Id + "» pila: " + exUndo.StackTrace.Replace("\n", " ~ "));
					}
				}
			};
			val2.Settings.BackDisabled = false;
			_deshacerVivo = deshacerPendiente; // v0.1.14C.033: espejo para el arnés (HayDeshacer)
			Bootstrap.Log("[060] cuadro «" + d.Id + "»: deshacer REAL cableado a la flecha de «Atrás»"); // v0.1.14C.060: discriminación O8 — este sitio solo se alcanza con parámetro deshacer != null
		}
		else
		{
			// v0.1.14C.035: los cuadros narrativos sin deshacer pendiente también muestran la flecha de
			// atras; pulsarla hace lo que haría «Continuar» (cerrar y seguir), nunca deja un undo roto.
			Action cerrarComoContinuar = () =>
			{
				Suelta();
				alTerminar?.Invoke();
			};
			val2.CallbackUndo = cerrarComoContinuar;
			val2.Settings.BackDisabled = false;
			Bootstrap.Log("[060] cuadro «" + d.Id + "»: sin deshacer pendiente → la flecha actúa como «Continuar» (rebobinado falso)"); // v0.1.14C.060: discriminación O8 — caja narrativa que NO puede retroceder la partida
			_deshacerVivo = null; // v0.1.14C.036: cuadro sin deshacer → el espejo se APAGA aquí mismo (antes se «dejaba en null» suponiendo que nada lo había prendido; una banda muerta podía dejarlo encendido — §12.5, hallazgo 2).
			// La flecha sigue activa pero como «Continuar», y «HayDeshacer» vuelve a significar solo rebobinados verdaderos (contrato de AutoPrueba).
		}
		StoryMessageSettings val3 = new StoryMessageSettings();
		StoryMessageCharacterSettings[] array = new StoryMessageCharacterSettings[4] { val3.Character_1, val3.Character_2, val3.Character_3, val3.Character_4 };
		List<string> list = new List<string>();
		if (!string.IsNullOrEmpty(d.Personaje))
		{
			list.Add(d.Personaje);
		}
		string[] array2 = d.Reparto ?? new string[0];
		foreach (string text in array2)
		{
			if (!string.IsNullOrEmpty(text) && !list.Contains(text))
			{
				list.Add(text);
			}
		}
		for (int num2 = 0; num2 < list.Count && num2 < array.Length; num2++)
		{
			StoryCharacterModel storyCharacter = UserCollectionManager.GetStoryCharacter(list[num2], true);
			if ((UnityEngine.Object)(object)storyCharacter == (UnityEngine.Object)null)
			{
				Bootstrap.Log("«" + list[num2] + "» no lo tiene el jugador; sale sin él");
				continue;
			}
			array[num2].Character = storyCharacter;
			array[num2].IsSpeaking = num2 == 0 && !string.IsNullOrEmpty(d.Personaje);
		}
		val3.BackgroundType = Fondo(d);
		val3.CloseOnFinish = true;
		PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
		instance.StoryMessages.DisplayMessage(val2, val3, false);
		((MonoBehaviour)instance).StartCoroutine(AsegurarFondo(val3.BackgroundType));
		if (d.Arte != null && d.Arte.Count > 0)
		{
			((MonoBehaviour)instance).StartCoroutine(AsegurarArte(d, list));
		}
	}

	private static IEnumerator AsegurarArte(Dcamp.Dialogo d, List<string> enEscena)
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
		List<string> rutas = new List<string>();
		foreach (string item in enEscena)
		{
			string value = null;
			if (item != null && d.Arte != null)
			{
				d.Arte.TryGetValue(item, out value);
			}
			if (string.IsNullOrEmpty(value))
			{
				rutas.Add(null);
				continue;
			}
			StoryCharacterModel storyCharacter = UserCollectionManager.GetStoryCharacter(item, true);
			if ((UnityEngine.Object)(object)storyCharacter == (UnityEngine.Object)null)
			{
				rutas.Add(null);
			}
			else
			{
				rutas.Add((value == "II") ? storyCharacter.TextureAssetPathActII : storyCharacter.TextureAssetPathActI);
			}
		}
		foreach (string item2 in rutas)
		{
			if (!string.IsNullOrEmpty(item2))
			{
				yield return Bundles.AsegurarPara<Texture>(item2, 15f);
			}
		}
		for (int i = 0; i < 3; i++)
		{
			yield return null;
		}
		try
		{
			UIStoryMessageDialog val = SingletonBehaviour<UIGame>.Instance?.StoryMessageDialog;
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				yield break;
			}
			UIStoryMessageCharacter[] array = new UIStoryMessageCharacter[4] { val.Character_1, val.Character_2, val.Character_3, val.Character_4 };
			int num = 0;
			for (int j = 0; j < rutas.Count && j < array.Length; j++)
			{
				if (!string.IsNullOrEmpty(rutas[j]))
				{
					Texture val2 = ab.LoadAsset<Texture>(rutas[j]);
					if (!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null) && !((UnityEngine.Object)(object)array[j]?.ImageCharacter == (UnityEngine.Object)null))
					{
						array[j].ImageCharacter.texture = val2;
						num++;
					}
				}
			}
			if (num > 0)
			{
				Bootstrap.Log($"retrato elegido por el autor puesto a {num} personaje(s)");
			}
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("no puedo poner el retrato: " + ex2.Message);
		}
	}

	public static bool Desafio(string texto, List<int> umbrales, Action<int> alResolver, Action alPerderse = null)
	{
		return Encolar(() => DesafioYa(texto, umbrales, alResolver), alPerderse);
	}

	private static bool DesafioYa(string texto, List<int> umbrales, Action<int> alResolver)
	{
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Expected Obj, but got Unknown
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Expected Obj, but got Unknown
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if (((instance != null) ? instance.StoryMessages : null) == null)
			{
				return false;
			}
			List<int> ordenados = (from u in (umbrales ?? new List<int>()).Where((int u) => u > 0).Distinct()
				orderby u
				select u).ToList();
			if (ordenados.Count == 0)
			{
				ordenados.Add(1);
			}
			Dcamp.Dialogo dialogo = new Dcamp.Dialogo
			{
				Id = "prueba_" + Math.Abs((texto ?? "").GetHashCode()),
				Tipo = "normal",
				Texto = (texto ?? "")
			};
			ChallengeMessageRequest val = new ChallengeMessageRequest
			{
				Key = Terminos.Clave("DLG_" + dialogo.Id + "_TEXT", texto ?? "")
			};
			Terminos.Confirmar();
			val.Settings.BackDisabled = true;
			int amuleto = -1;
			SerializedPlayer val2 = HeroeQueActua();
			if (val2 != null && val2.HasTrinketEquipped((TrinketModel.TrinketAbilityType)40))
			{
				amuleto = UnityEngine.Random.Range(0, ((UnityEngine.Object)(object)val2.EquippedTrinket != (UnityEngine.Object)null && ((ItemModel)val2.EquippedTrinket).IsUpgrade) ? 4 : 3);
				HeroModel model = val2.Model;
				Bootstrap.Log($"amuleto de la suerte de {((model != null) ? ((UnityEngine.Object)model).name : null)}: +{amuleto} éxito(s)");
			}
			val.LuckyCharmAdditionalSuccesses = amuleto;
			val.CallbackSubmitResult = (int exitos) =>
			{
				Suelta();
				int num = exitos + ((amuleto > 0) ? amuleto : 0);
				int num2 = 0;
				for (int num3 = ordenados.Count; num3 > 0; num3--)
				{
					if (num >= ordenados[num3 - 1])
					{
						num2 = num3;
						break;
					}
				}
				Bootstrap.Log($"la prueba se resuelve con {num} éxito(s) " + string.Format("(umbrales {0}) → grado {1}", string.Join("/", ordenados), num2));
				alResolver?.Invoke(num2);
			};
			StoryMessageSettings val3 = new StoryMessageSettings
			{
				BackgroundType = (StoryMessageBackgroundType)7,
				CloseOnFinish = true
			};
			instance.StoryMessages.DisplayMessage((IMessageRequest)(object)val, val3, false);
			((MonoBehaviour)instance).StartCoroutine(AsegurarFondo(val3.BackgroundType));
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo sacar el cuadro de la tirada: " + ex.Message);
			return false;
		}
	}

	private static SerializedPlayer HeroeQueActua()
	{
		try
		{
			if (!SingletonBehaviour<UIGame>.IsInitialized)
			{
				return null;
			}
			int selectedIndex = SingletonBehaviour<UIGame>.Instance.HeroMenu.SelectedIndex;
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (selectedIndex < 0 || val?.ActivePlayers == null || selectedIndex >= val.ActivePlayers.Count)
			{
				return null;
			}
			return val.ActivePlayers[selectedIndex];
		}
		catch
		{
			return null;
		}
	}

	private static string ClaveDeEleccion(Dcamp.Dialogo d)
	{
		return Terminos.Clave("DLG_" + d.Id + "_CHOICE", d.Texto + "\n \n" + Textos.T("grupo_elige"));
	}

	private static StoryMessageBackgroundType Fondo(Dcamp.Dialogo d)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		StoryMessageBackgroundType val = (StoryMessageBackgroundType)d.Fondo;
		if ((int)val != 0 && Enum.IsDefined(typeof(StoryMessageBackgroundType), val))
		{
			return val;
		}
		Bootstrap.Log($"«{d.Id}» no dice qué fondo lleva ({d.Fondo}); " + $"se pone {(object)(StoryMessageBackgroundType)7} para no dejar el cuadro en blanco");
		return (StoryMessageBackgroundType)7;
	}

	internal static IEnumerator AsegurarFondo(StoryMessageBackgroundType f)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		string ruta = "d3/textures/story message backgrounds/StoryBG_" + ((object)f/*cast due to constrained. prefix*/).ToString() + ".png";
		AssetBundleLoader ab = Bundles.Cargador();
		if (ab == null)
		{
			yield break;
		}
		if ((UnityEngine.Object)(object)ab.LoadAsset<Texture>(ruta) == (UnityEngine.Object)null)
		{
			Bootstrap.Log($"el fondo «{f}» no está en esta escena; montando su bundle");
			yield return Bundles.AsegurarPara<Texture>(ruta, 15f);
		}
		for (int i = 0; i < 3; i++)
		{
			yield return null;
		}
		try
		{
			UIStoryMessageDialog val = (SingletonBehaviour<UIGame>.IsInitialized ? SingletonBehaviour<UIGame>.Instance.StoryMessageDialog : null);
			if ((UnityEngine.Object)(object)val?.ImageBackground != (UnityEngine.Object)null && (UnityEngine.Object)(object)val.ImageBackground.texture == (UnityEngine.Object)null)
			{
				val.ImageBackground.texture = ab.LoadAsset<Texture>(ruta);
				Bootstrap.Log(((UnityEngine.Object)(object)val.ImageBackground.texture != (UnityEngine.Object)null) ? $"fondo «{f}» puesto a mano" : $"el fondo «{f}» no aparece por ningún lado; el cuadro saldrá en blanco");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log($"no puedo poner el fondo «{f}»: {ex.Message}");
		}
	}

	private static void MostrarSimple(Dcamp c, Dcamp.Dialogo d, MessageController mensajes, object cuadro, Action alTerminar, Action deshacer = null)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Expected Obj, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Expected Obj, but got Unknown
		MessageRequest val = new MessageRequest
		{
			Key = Terminos.DeDialogo(d, titulo: false),
			TitleKey = (string.IsNullOrEmpty(d.Titulo) ? null : Terminos.DeDialogo(d, titulo: true))
		};
		val.CallbackContinue = () =>
		{
			Suelta();
			alTerminar?.Invoke();
		};
		// v0.1.14C.036: el «deshacer» llega como parámetro propio de este cuadro (antes: slot estático _alDeshacer, que cualquier Aviso posterior podía pisar o drenar antes de tiempo — defecto 2 de O8b).
		Action deshacerPendiente = deshacer;
		if (deshacerPendiente != null)
		{
			val.CallbackUndo = () =>
			{
				Suelta();
				try
				{
					deshacerPendiente.Invoke();
				}
				catch (Exception exUndo)
				{
					Bootstrap.Log("deshacer de «" + d.Id + "»: " + exUndo.GetType().Name + ": " + exUndo.Message); // v0.1.14C.037: tipo + rastro completo, para localizar el cast sin adivinar
					if (exUndo.StackTrace != null)
					{
						Bootstrap.Log("deshacer de «" + d.Id + "» pila: " + exUndo.StackTrace.Replace("\n", " ~ "));
					}
				}
			};
			val.Settings.BackDisabled = false;
			_deshacerVivo = deshacerPendiente; // v0.1.14C.033: espejo para el arnés (HayDeshacer)
			Bootstrap.Log("[060] cuadro «" + d.Id + "»: deshacer REAL cableado a la flecha de «Atrás»"); // v0.1.14C.060: discriminación O8 — este sitio solo se alcanza con parámetro deshacer != null
		}
		else
		{
			// v0.1.14C.035: los cuadros sin deshacer pendiente también muestran la flecha de atras;
			// pulsarla hace lo que haría «Continuar» (cerrar y seguir), nunca deja un undo roto.
			Action cerrarComoContinuar = () =>
			{
				Suelta();
				alTerminar?.Invoke();
			};
			val.CallbackUndo = cerrarComoContinuar;
			val.Settings.BackDisabled = false;
			Bootstrap.Log("[060] cuadro «" + d.Id + "»: sin deshacer pendiente → la flecha actúa como «Continuar» (rebobinado falso)"); // v0.1.14C.060: discriminación O8 — caja narrativa que NO puede retroceder la partida
			_deshacerVivo = null; // v0.1.14C.036: cuadro sin deshacer → el espejo se APAGA aquí mismo (antes se «dejaba en null» suponiendo que nada lo había prendido; una banda muerta podía dejarlo encendido — §12.5, hallazgo 2).
			// La flecha sigue activa pero como «Continuar», y «HayDeshacer» vuelve a significar solo rebobinados verdaderos (contrato de AutoPrueba).
		}
		Retrato(d, (IMessageRequest)(object)val);
		mensajes.DisplayMessage((IMessageRequest)(object)val, (IUIMessageViewer)cuadro);
	}

	private static void MostrarEleccion(Dcamp c, Dcamp.Dialogo d, MessageController mensajes, object cuadro, Action alTerminar)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Expected Obj, but got Unknown
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected Obj, but got Unknown
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Expected Obj, but got Unknown
		List<Dcamp.Opcion> opciones = d.Opciones.Take(5).ToList();
		MultipleChoiceMessageRequest val = new MultipleChoiceMessageRequest
		{
			Key = Terminos.DeDialogo(d, titulo: false),
			TitleKey = (string.IsNullOrEmpty(d.Titulo) ? null : Terminos.DeDialogo(d, titulo: true))
		};
		for (int i = 0; i < opciones.Count; i++)
		{
			val.Choices.Add(new MessageChoice(Terminos.DeOpcion(d, i)));
		}
		val.CallbackChoice = (int elegida) =>
		{
			Suelta();
			SumarVirtud(d, elegida);
			if (elegida >= 0 && elegida < opciones.Count)
			{
				Acciones.Ejecutar(c, opciones[elegida].Entonces, alTerminar);
			}
			else
			{
				alTerminar?.Invoke();
			}
		};
		Retrato(d, (IMessageRequest)(object)val);
		val.Settings.BackDisabled = true;
		mensajes.DisplayMessage((IMessageRequest)(object)val, (IUIMessageViewer)cuadro);
	}

	private static void Retrato(Dcamp.Dialogo d, IMessageRequest req)
	{
		if (string.IsNullOrEmpty(d.Personaje))
		{
			return;
		}
		try
		{
			Sprite val = Personajes.Retrato(d.Personaje);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				req.Actor = (IDialogueActor)(object)new ActorPropio(d.Personaje, val);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("sin retrato para «" + d.Personaje + "»: " + ex.Message);
		}
	}
}
