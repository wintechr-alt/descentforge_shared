using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FFG.Core;
using FFG.D3;
using FFG.D3.UI;
using UnityEngine;

namespace DescentForge;

public static class Reparto
{
	private const int MIN_HEROES = 2;

	private const int MAX_HEROES = 4;

	private const StoryMessageBackgroundType FONDO = (StoryMessageBackgroundType)3;

	private static bool _terminado;

	public static IEnumerator Elegir(Dmap m)
	{
		int puestos = (m?.Contenido?.InicioHeroes?.Count).GetValueOrDefault();
		if (puestos < 2)
		{
			Bootstrap.Log($"reparto: el mapa trae {puestos} puesto(s) de salida; " + "no se pregunta y se juega con el grupo de siempre");
			yield break;
		}
		UIIntroSequenceHeroSelect val = null;
		try
		{
			val = SingletonBehaviour<UIGame>.Instance?.IntroSequenceHeroSelectDialog;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("reparto: no encuentro la pantalla: " + ex.Message);
		}
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			yield break;
		}
		List<HeroModel> list = UserCollectionManager.GetHeroes(true)?.ToList();
		if (list == null || list.Count < 2)
		{
			Bootstrap.Log("reparto: no hay héroes suficientes para preguntar");
			yield break;
		}
		_terminado = false;
		bool flag = false;
		try
		{
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			PersistentGameObject instance2 = SingletonBehaviour<PersistentGameObject>.Instance;
			string texto = Textos.T("reparto_elige", Math.Min(puestos, 4));
			MessageRequest val2 = new MessageRequest
			{
				Key = Terminos.Clave("REPARTO_ELIGE", texto),
				CallbackContinue = () =>
				{
				}
			};
			StoryMessageSettings val3 = new StoryMessageSettings
			{
				BackgroundType = (StoryMessageBackgroundType)3,
				CloseOnFinish = true
			};
			instance.StoryMessageDialog.IsHeroSelect = true;
			instance2.StoryMessages.DisplayMessage((IMessageRequest)(object)val2, val3, false);
			((MonoBehaviour)instance2).StartCoroutine(Conversacion.AsegurarFondo((StoryMessageBackgroundType)3));
			val.SyncTo(list, false, false, (Action)AlConfirmar);
			flag = true;
			Bootstrap.Log("reparto: preguntando con qué héroes se entra " + $"({puestos} puesto(s) de salida, {list.Count} héroes disponibles)");
		}
		catch (Exception ex2)
		{
			Bootstrap.Log("reparto: no pude abrir la selección: " + ex2.Message);
		}
		if (!flag)
		{
			yield break;
		}
		float sinCuadro = 0f;
		while (!_terminado)
		{
			sinCuadro = (Ocupado() ? 0f : (sinCuadro + Time.unscaledDeltaTime));
			if (sinCuadro > 3f)
			{
				Bootstrap.Log("reparto: el cuadro de selección desapareció sin confirmar; se sigue con el grupo que hay");
				break;
			}
			yield return null;
		}
		float limite = Time.unscaledTime + 5f;
		while (Time.unscaledTime < limite && Ocupado())
		{
			yield return null;
		}
		if (Ocupado())
		{
			Bootstrap.Log("reparto: el cuadro de la selección no se cerró solo; se cierra");
			GuionBase.CerrarMensaje();
		}
		Recortar(puestos);
	}

	private static bool Ocupado()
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
				StoryMessageController storyMessages = instance.StoryMessages;
				flag = ((storyMessages != null) ? new bool?(storyMessages.IsShowingMessage) : ((bool?)null));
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
					MessageController messages = instance.Messages;
					flag3 = ((messages != null) ? new bool?(messages.IsShowingMessage) : ((bool?)null));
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

	private static void AlConfirmar()
	{
		try
		{
			UIGame instance = SingletonBehaviour<UIGame>.Instance;
			instance.StoryMessageDialog.IsHeroSelect = false;
			instance.StoryMessageDialog.OnContinueButtonClicked();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("reparto: al cerrar la selección: " + ex.Message);
		}
		_terminado = true;
	}

	private static void Recortar(int puestos)
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (val?.ActivePlayers == null)
			{
				return;
			}
			int num = val.ActivePlayers.Count - Math.Min(puestos, 4);
			if (num <= 0)
			{
				Bootstrap.Log("reparto: entran " + string.Join(", ", val.ActivePlayers.Select((SerializedPlayer h) =>
				{
					if (h == null)
					{
						return (string)null;
					}
					HeroModel model = h.Model;
					return (model == null) ? null : ((ModelBase)model).Id;
				})));
				return;
			}
			for (int num2 = 0; num2 < num; num2++)
			{
				SerializedPlayer val2 = val.ActivePlayers[val.ActivePlayers.Count - 1];
				if (val2 != null)
				{
					val2.Index = -1;
				}
				val.ActivePlayers.RemoveAt(val.ActivePlayers.Count - 1);
			}
			SingletonBehaviour<UIGame>.Instance.HeroMenu.SyncTo(val.ActivePlayers);
			Bootstrap.Log($"reparto: el mapa solo tiene {puestos} puesto(s) de salida, " + $"así que se quedan fuera {num} héroe(s). Entran " + string.Join(", ", val.ActivePlayers.Select((SerializedPlayer h) =>
			{
				if (h == null)
				{
					return (string)null;
				}
				HeroModel model = h.Model;
				return (model == null) ? null : ((ModelBase)model).Id;
			})));
		}
		catch (Exception ex)
		{
			Bootstrap.Log("reparto: al ajustar el grupo: " + ex.Message);
		}
	}
}
