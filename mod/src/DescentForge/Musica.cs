using System;
using System.Collections;
using System.IO;
using FFG.Core;
using FFG.D3;
using UnityEngine;
using UnityEngine.Networking;

namespace DescentForge;

public static class Musica
{
	private static readonly string[] FORMATOS = new string[3] { ".ogg", ".mp3", ".wav" };

	private static AudioSource _fuente;

	private static string _sonando;

	public static IEnumerator Sonar(Dmap m, MonoBehaviour anfitrion)
	{
		Dmap.Music musica = m.Metadatos?.Musica;
		if (musica == null)
		{
			yield break;
		}
		string origen = Origen(m, musica);
		if (origen == null)
		{
			if (EsYouTube(musica.Url))
			{
				Bootstrap.Log("el mapa trae un enlace de YouTube: no se puede reproducir desde el juego. Deja el audio junto al .dmap y ponlo en «file».");
			}
		}
		else
		{
			if (origen == _sonando)
			{
				yield break;
			}
			AudioType val = (AudioType)(origen.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ? 13 : (origen.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? 20 : 14));
			UnityWebRequest peticion = UnityWebRequestMultimedia.GetAudioClip(origen, val);
			try
			{
				peticion.timeout = 30;
				yield return peticion.SendWebRequest();
				if ((int)peticion.result != 1)
				{
					Bootstrap.Log("no he podido cargar la música (" + origen + "): " + peticion.error);
					yield break;
				}
				AudioClip content = DownloadHandlerAudioClip.GetContent(peticion);
				if ((UnityEngine.Object)(object)content == (UnityEngine.Object)null)
				{
					yield break;
				}
				Preparar(anfitrion);
				_fuente.clip = content;
				_fuente.loop = musica.Bucle;
				_fuente.Play();
				_sonando = origen;
				Bootstrap.Log("suena la música del mapa: " + (musica.Titulo ?? Path.GetFileName(origen)));
			}
			finally
			{
				((IDisposable)peticion)?.Dispose();
			}
		}
	}

	public static void Cambiar(string clave)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(clave))
		{
			return;
		}
		try
		{
			if (Enum.TryParse<QuestMusic>(clave, true, out QuestMusic result))
			{
				SingletonBehaviour<PersistentGameObject>.Instance.Audio.SwitchMusic(result, true);
			}
			else
			{
				SingletonBehaviour<PersistentGameObject>.Instance.Audio.PostEvent(clave);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo cambiar la música: " + ex.Message);
		}
	}

	public static void Parar()
	{
		if ((UnityEngine.Object)(object)_fuente != (UnityEngine.Object)null)
		{
			_fuente.Stop();
		}
		_sonando = null;
	}

	private static void Preparar(MonoBehaviour anfitrion)
	{
		if (!((UnityEngine.Object)(object)_fuente != (UnityEngine.Object)null))
		{
			_fuente = ((Component)anfitrion).gameObject.AddComponent<AudioSource>();
			_fuente.playOnAwake = false;
			_fuente.volume = 0.55f;
			_fuente.spatialBlend = 0f;
		}
	}

	private static string Origen(Dmap m, Dmap.Music musica)
	{
		string text = Path.GetDirectoryName(m.Ruta) ?? Bootstrap.MapsFolder;
		if (!string.IsNullOrEmpty(musica.Archivo))
		{
			string archivo = musica.Archivo;
			if (archivo != Path.GetFileName(archivo) || archivo.Contains("..") || Path.IsPathRooted(archivo))
			{
				Bootstrap.Log("la música del mapa no es un nombre de archivo suelto: " + archivo + "; se ignora");
			}
			else
			{
				string text2 = Path.Combine(text, archivo);
				if (File.Exists(text2))
				{
					return new Uri(text2).AbsoluteUri;
				}
				Bootstrap.Log("la música del mapa no está: " + text2);
			}
		}
		string url = musica.Url;
		bool flag = (Path.GetFileName(text) ?? "").StartsWith("galeria-", StringComparison.OrdinalIgnoreCase);
		if (!string.IsNullOrEmpty(url) && !EsYouTube(url))
		{
			if (flag)
			{
				Bootstrap.Log("el mapa es de la galería: su música por URL no se reproduce");
				return null;
			}
			if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				Bootstrap.Log("la música por URL tiene que ser https; se ignora");
				return null;
			}
			string[] fORMATOS = FORMATOS;
			foreach (string value in fORMATOS)
			{
				if (url.EndsWith(value, StringComparison.OrdinalIgnoreCase))
				{
					return url;
				}
			}
		}
		return null;
	}

	private static bool EsYouTube(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return false;
		}
		url = url.ToLowerInvariant();
		if (!url.Contains("youtube.com"))
		{
			return url.Contains("youtu.be");
		}
		return true;
	}
}
