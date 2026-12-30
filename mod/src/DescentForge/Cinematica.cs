using System;
using System.Collections;
using FFG.Core;
using FFG.Core.UI;
using FFG.D3;
using FFG.D3.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DescentForge;

public static class Cinematica
{
	public static bool EnMarcha { get; private set; }

	public static bool Poner(string id, MonoBehaviour anfitrion)
	{
		if (string.IsNullOrEmpty(id) || (UnityEngine.Object)(object)anfitrion == (UnityEngine.Object)null)
		{
			return false;
		}
		try
		{
			CutsceneModel cutscene = UserCollectionManager.GetCutscene(id, true);
			if ((UnityEngine.Object)(object)cutscene == (UnityEngine.Object)null)
			{
				Bootstrap.Log("la cinemática «" + id + "» no la tiene el jugador");
				return false;
			}
			if (EnMarcha)
			{
				Bootstrap.Log("ya hay una cinemática en marcha; se salta");
				return false;
			}
			anfitrion.StartCoroutine(Correr(cutscene));
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no pude poner la cinemática: " + ex.Message);
			return false;
		}
	}

	private static IEnumerator Correr(CutsceneModel modelo)
	{
		EnMarcha = true;
		WaitForSeconds espera = new WaitForSeconds(0.5f);
		PersistentGameObject pgo = SingletonBehaviour<PersistentGameObject>.Instance;
		UIGame ui = SingletonBehaviour<UIGame>.Instance;
		UICutscene cuadro = ui.Cutscene;
		cuadro.Reset();
		ui.LoadingScreen.SetLoadingInfo(false, (SerializedGame)null);
		ui.FadeUI(true, 0.5f);
		yield return espera;
		AssetBundleLoader ab = pgo.ABLoader;
		string bundle = modelo.GetCutsceneAssetBundlePath().ToLower();
		yield return Bundles.Asegurar(bundle);
		ui.OnAdjustAspectRatioFitter(((Component)cuadro).GetComponent<AspectRatioFitter>(), true);
		((UIDialogBase)cuadro).Show(false);
		cuadro.SetVideoClip(ab.LoadAsset<VideoClip>(modelo.VideoAssetPath), true);
		cuadro.SetSubtitles(modelo.Subtitles);
		pgo.Audio.PauseMusic();
		AkBankManager.LoadBankAsync(modelo.MusicSoundbank, (AkCallbackManager.BankCallback)null);
		AkBankManager.LoadBankAsync(modelo.VoiceSoundbank, (AkCallbackManager.BankCallback)null);
		float limite = Time.unscaledTime + 20f;
		while (!cuadro.VideoIsPrepared && Time.unscaledTime < limite)
		{
			yield return null;
		}
		ui.FadeUI(false, 0.5f);
		yield return espera;
		pgo.IsPlayingCutscene = true;
		pgo.Audio.PostEvent(modelo.SoundEventName, ((Component)cuadro).gameObject);
		cuadro.PlayCutscene();
		while (pgo.IsPlayingCutscene)
		{
			if (Input.anyKeyDown || Input.GetMouseButtonDown(0))
			{
				cuadro.SetContinueVisibility(true);
			}
			yield return null;
		}
		yield return (object)new WaitForSeconds(0.8f);
		Recoger(bundle, modelo);
		((UIDialogBase)cuadro).Hide(true);
		EnMarcha = false;
	}

	private static void Recoger(string bundle, CutsceneModel modelo)
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			UIGame instance2 = SingletonBehaviour<UIGame>.Instance;
			instance.Audio.PostEvent("Music_Cutscene_Stop", ((Component)instance2.Cutscene).gameObject);
			instance2.Cutscene.Reset();
			if (!string.IsNullOrEmpty(bundle))
			{
				instance.ABLoader.UnloadBundle(bundle);
			}
			AkBankManager.UnloadBank(modelo.MusicSoundbank);
			AkBankManager.UnloadBank(modelo.VoiceSoundbank);
			AkBankManager.DoUnloadBanks();
			instance.Audio.ResumeMusic();
			instance2.FadeUI(false, 0.5f);
			instance.IsPlayingCutscene = false;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("recogiendo la cinemática: " + ex.Message);
		}
	}
}
