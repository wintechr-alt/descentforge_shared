using System;
using System.Collections;
using System.Collections.Generic;
using FFG.Core;
using UnityEngine;

namespace DescentForge;

public static class Bundles
{
	private static readonly HashSet<string> _enCurso = new HashSet<string>(StringComparer.Ordinal);

	public static AssetBundleLoader Cargador()
	{
		try
		{
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			return (instance != null) ? instance.ABLoader : null;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("sin cargador de bundles: " + ex.Message);
			return null;
		}
	}

	public static bool Montado(string bundle)
	{
		if (string.IsNullOrEmpty(bundle))
		{
			return false;
		}
		AssetBundleLoader val = Cargador();
		if (val == null)
		{
			return false;
		}
		try
		{
			return val.IsLoaded(bundle);
		}
		catch
		{
			return false;
		}
	}

	public static string De(string ruta)
	{
		if (string.IsNullOrEmpty(ruta))
		{
			return null;
		}
		AssetBundleLoader val = Cargador();
		if (val == null)
		{
			return null;
		}
		try
		{
			return val.GetBundleName(ruta);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no sé de qué bundle sale «" + ruta + "»: " + ex.Message);
			return null;
		}
	}

	public static IEnumerator Asegurar(string bundle, float segundos = 15f)
	{
		if (string.IsNullOrEmpty(bundle))
		{
			yield break;
		}
		AssetBundleLoader val = Cargador();
		if (val == null || Montado(bundle))
		{
			yield break;
		}
		if (_enCurso.Contains(bundle))
		{
			float hasta = Time.unscaledTime + segundos;
			while (_enCurso.Contains(bundle) && Time.unscaledTime < hasta)
			{
				yield return null;
			}
			yield break;
		}
		_enCurso.Add(bundle);
		try
		{
			yield return ((MonoBehaviour)SingletonBehaviour<PersistentGameObject>.Instance).StartCoroutine(ConTope("bundle «" + bundle + "»", val.CoroutineLoadBundles(new string[1] { bundle }), segundos));
		}
		finally
		{
			_enCurso.Remove(bundle);
		}
		Bootstrap.Log("  bundle «" + bundle + "»: " + (Montado(bundle) ? "montado" : "NO se ha podido montar"));
	}

	public static IEnumerator AsegurarPara<T>(string ruta, float segundos = 15f) where T : UnityEngine.Object
	{
		if (string.IsNullOrEmpty(ruta))
		{
			yield break;
		}
		AssetBundleLoader val = Cargador();
		if (val != null)
		{
			bool flag;
			try
			{
				flag = (UnityEngine.Object)(object)val.LoadAsset<T>(ruta) != (UnityEngine.Object)null;
			}
			catch
			{
				flag = false;
			}
			if (!flag)
			{
				yield return Asegurar(De(ruta), segundos);
			}
		}
	}

	internal static IEnumerator ConTope(string que, IEnumerator rutina, float segundos)
	{
		if (rutina == null)
		{
			yield break;
		}
		float limite = Time.unscaledTime + segundos;
		while (true)
		{
			object current;
			try
			{
				if (!rutina.MoveNext())
				{
					yield break;
				}
				current = rutina.Current;
			}
			catch (Exception ex)
			{
				Bootstrap.Log("  " + que + ": " + ex.Message);
				yield break;
			}
			if (Time.unscaledTime > limite)
			{
				break;
			}
			yield return current;
		}
		Bootstrap.Log($"  {que}: tarda más de {segundos:0}s, sigo sin ello");
	}
}
