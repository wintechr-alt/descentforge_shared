using System;
using System.IO;
using UnityEngine;

namespace DescentForge;

public static class Bootstrap
{
	// Nuevo esquema de versiones (desde v0.1.14C.080): base «0.1.14C» + contador «.NNN».
		public const string Version = "0.1.14C.081";

	private static bool _started;

	private static bool _avisadoLog;

	public static string MapsFolder => Path.Combine(Application.persistentDataPath, "CustomMaps");

	public static bool ModoDesarrollo { get; private set; }

	public static string LogPath => Path.Combine(Application.persistentDataPath, "descentforge.log");

	private static void MirarModoDesarrollo()
	{
		try
		{
			ModoDesarrollo = File.Exists(Path.Combine(Application.persistentDataPath, "descentforge-dev.txt"));
			if (ModoDesarrollo)
			{
				Log("modo desarrollo: las teclas de volcado (F7, F9, F10, F11) y F12 (renderers del mundo → descentforge_diag.txt) están activas");
			}
		}
		catch
		{
			ModoDesarrollo = false;
		}
	}

	[RuntimeInitializeOnLoadMethod(/*Could not decode attribute arguments.*/)]
	public static void Init()
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		if (_started)
		{
			return;
		}
		_started = true;
		try
		{
			Directory.CreateDirectory(MapsFolder);
			Log("DescentForge " + Version + " en marcha.");
			Log("  Unity " + Application.unityVersion + " · " + Application.productName);
			Log("  mapas: " + MapsFolder);
			MirarModoDesarrollo();
			Actualizador.Limpiar();
			GameObject val = new GameObject("@DescentForge");
			UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object)val);
			val.AddComponent<DescentForgeRuntime>();
			val.AddComponent<PanelMapas>();
			val.AddComponent<BotonComunidad>();
		}
		catch (Exception ex)
		{
			Log("fallo al iniciar: " + ex);
		}
	}

	// v0.1.14C.026: la fecha acompaña a la hora en cada línea del log.
	public static void Log(string msg)
	{
		string text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}";
		Debug.Log((object)("[DescentForge] " + msg));
		try
		{
			File.AppendAllText(LogPath, text + Environment.NewLine);
		}
		catch (Exception ex)
		{
			if (!_avisadoLog)
			{
				_avisadoLog = true;
				Debug.LogWarning((object)("[DescentForge] no se puede escribir " + LogPath + ": " + ex.Message));
			}
		}
	}
}
