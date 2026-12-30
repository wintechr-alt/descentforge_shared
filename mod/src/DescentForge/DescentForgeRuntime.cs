using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using FFG.Core;
using FFG.D3;
using NodeCanvas.Framework;
using UnityEngine;

namespace DescentForge;

public class DescentForgeRuntime : MonoBehaviour
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static UndoController.UndoFinishedDelegate _003C_003E9__12_0;

		internal void _003CUpdate_003Eb__12_0()
		{
			try
			{
				string text = new StackTrace(1, fNeedFileInfo: false).ToString().Replace("\n", " | ");
				Bootstrap.Log("el juego ha DESHECHO (restaurada la copia anterior de la partida); desde: " + text.Substring(0, Math.Min(900, text.Length)));
			}
			catch
			{
			}
		}
	}

	private bool _show = true;

	private string _maps = "";

	private float _proximoVolcado;

	private float _proximoVigilar;

	private float _proximaLocalizacion;

	private int _pintadoEn = -1;

	private Scene? _dondeAnterior;

	private static int _epocaDeshacer = -1;

	// v0.1.14C.063: controlador UndoController al que estamos suscritos, para poder desuscribirnos antes de la próxima suscripción.
	private static UndoController _undoSuscrito;

	private bool _eraMapaMundo;

	private static GameObject _pizarra;

	public static DescentForgeRuntime Anfitrion { get; private set; }

	private void Start()
	{
		Anfitrion = this;
		RefreshMaps();
	}

	// v0.1.14C.063: al desactivar o destruir el runtime, nos desuscribimos de UndoFinished y olvidamos la época
	// vigilada para que un futuro Enable vuelva a suscribirse desde cero en el siguiente Update.
	private void OnDisable()
	{
		DesuscribirUndo();
		_epocaDeshacer = -1;
	}

	// v0.1.14C.063: desuscripción del manejador UndoFinished cacheado, hacia el controlador que lo originó.
	private static void DesuscribirUndo()
	{
		if (_undoSuscrito != null) // usa el == de Unity: ignora un controlador ya destruido (no hay nada que desuscribir)
		{
			_undoSuscrito.UndoFinished -= _003C_003Ec._003C_003E9__12_0;
			_undoSuscrito = null;
		}
	}

	public void RefreshMaps()
	{
		try
		{
			string[] files = Directory.GetFiles(Bootstrap.MapsFolder, "*.dmap");
			_maps = Textos.T("mapas_n", files.Length);
		}
		catch (Exception ex)
		{
			_maps = Textos.T("no_lee_carpeta", ex.Message);
		}
	}

	private void Update()
	{
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Invalid comparison between Unknown and I4
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Invalid comparison between Unknown and I4
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Invalid comparison between Unknown and I4
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected Obj, but got Unknown
		if (Time.unscaledTime >= _proximoVolcado)
		{
			_proximoVolcado = Time.unscaledTime + 3f;
			try
			{
				Encuentro.VolcarTableroSiEsNuevo();
			}
			catch (Exception ex)
			{
				Bootstrap.Log("no se pudo volcar el tablero: " + ex.Message);
			}
		}
		if (Time.unscaledTime >= _proximoVigilar)
		{
			_proximoVigilar = Time.unscaledTime + 1f;
			try
			{
				VigilarCampana();
			}
			catch (Exception ex2)
			{
				Bootstrap.Log("vigilando la campaña: " + ex2.Message);
			}
		}
		if (Campana.Abierta != null && _eraMapaMundo)
		{
			try
			{
				MapaMundo.VigilarFicha();
			}
			catch (Exception ex3)
			{
				Bootstrap.Log("vigilando la ficha: " + ex3.Message);
			}
		}
		if (Time.unscaledTime >= _proximaLocalizacion)
		{
			_proximaLocalizacion = Time.unscaledTime + 1f;
			try
			{
				Terminos.Revisar();
			}
			catch (Exception ex4)
			{
				Bootstrap.Log("revisando los textos: " + ex4.Message);
			}
			if (_pintadoEn != Textos.Cambio)
			{
				_pintadoEn = Textos.Cambio;
				RefreshMaps();
			}
		}
		Scene? donde = Donde();
		if ((int)donde.GetValueOrDefault() == 3 || (int)donde.GetValueOrDefault() == 4 || (int)donde.GetValueOrDefault() == 2)
		{
			try
			{
				Campana.ReabrirSiHaceFalta((MonoBehaviour)(object)this);
			}
			catch (Exception ex5)
			{
				Bootstrap.Log("reconociendo la partida: " + ex5.Message);
			}
			AsegurarPizarraActo1();
		}
		AutoPrueba.Latido((MonoBehaviour)(object)this, donde);
		if (SingletonBehaviour<UndoController>.IsInitialized && Partida.Epoca != _epocaDeshacer)
		{
			_epocaDeshacer = Partida.Epoca;
			DesuscribirUndo(); // v0.1.14C.063: desuscribe el manejador de la época anterior — antes cada cambio de época acumulaba uno y el juego se disparaba varias veces
			UndoController instance = SingletonBehaviour<UndoController>.Instance;
			UndoController.UndoFinishedDelegate val = _003C_003Ec._003C_003E9__12_0;
			if (val == null)
			{
				UndoController.UndoFinishedDelegate val2 = () =>
				{
					try
					{
						string text = new StackTrace(1, fNeedFileInfo: false).ToString().Replace("\n", " | ");
						// v0.1.14C.019: tras un deshacer, volver a esconder cualquier loseta pendiente que
						// se haya mostrado fuera de turno (evita el bug antiguo de que PerformUndo
						// revelara todas las losetas ocultas de golpe al cerrar mensajes en campa�a).
						Tablero.ReocultarPendientes();
						Bootstrap.Log("el juego ha DESHECHO (restaurada la copia anterior de la partida); desde: " + text.Substring(0, Math.Min(900, text.Length)));
					}
					catch
					{
					}
				};
				_003C_003Ec._003C_003E9__12_0 = val2;
				val = val2;
			}
			if (instance != null) // v0.1.14C.063: el singleton puede aún no existir — en ese caso no hay nada que suscribir
			{
				instance.UndoFinished += val;
				_undoSuscrito = instance; // recordado para desuscribirnos antes de la próxima suscripción o en OnDisable
			}
		}
		try
		{
			Clics.Latido();
			Objetos.VigilarHeroe();
		}
		catch (Exception ex6)
		{
			Bootstrap.Log("clics: " + ex6.Message);
		}
		Guion.Latido();
		try
		{
			Fichas.Latido();
		}
		catch (Exception ex7)
		{
			Bootstrap.Log("fichas: " + ex7.Message);
		}
		Conversacion.Latido();
		GuionBase.Latido();
		if (Input.GetKeyDown((KeyCode)290) && (!Bootstrap.ModoDesarrollo || Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303)))
		{
			Informe.Guardar();
		}
		ModoPrueba.Teclas();
		if (Input.GetKeyDown((KeyCode)287) && !Partida.Guardando())
		{
			Guion.DeclararAhora();
		}
		if (Input.GetKeyDown((KeyCode)289))
		{
			_show = !_show;
			if (_show)
			{
				RefreshMaps();
			}
		}
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)291))
		{
			try
			{
				Encuentro.VolcarTablero();
			}
			catch (Exception ex8)
			{
				Bootstrap.Log("no se pudo volcar el tablero: " + ex8.Message);
			}
		}
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)290) && !Input.GetKey((KeyCode)304) && !Input.GetKey((KeyCode)303))
		{
			try
			{
				Objetos.VolcarHuellas();
			}
			catch (Exception ex9)
			{
				Bootstrap.Log("no se pudieron medir los objetos: " + ex9.Message);
			}
		}
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)292))
		{
			try
			{
				Tablero.VolcarHuellas();
			}
			catch (Exception ex10)
			{
				Bootstrap.Log("no se pudieron volcar las huellas: " + ex10.Message);
			}
		}
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)293))
		{
			try
			{
				Tablero.VolcarBordes();
			}
			catch (Exception ex12)
			{
				Bootstrap.Log("no se pudieron volcar los renderers: " + ex12.Message);
			}
		}
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)288))
		{
			try
			{
				Armas.VolcarNombres();
			}
			catch (Exception ex11)
			{
				Bootstrap.Log("no se pudieron volcar las armas: " + ex11.Message);
			}
		}
	}

	private void VigilarCampana()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Invalid comparison between Unknown and I4
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Invalid comparison between Unknown and I4
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Invalid comparison between Unknown and I4
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Invalid comparison between Unknown and I4
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Invalid comparison between Unknown and I4
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Invalid comparison between Unknown and I4
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Invalid comparison between Unknown and I4
		Scene? val = Donde();
		if (!val.HasValue)
		{
			return;
		}
		bool flag = (int)val.GetValueOrDefault() == 3 || (int)val.GetValueOrDefault() == 4;
		bool flag2 = (int)val.GetValueOrDefault() == 2;
		if ((int)val.GetValueOrDefault() == 1)
		{
			MapaMundo.RegistrarTodas();
		}
		if (flag)
		{
			MapaMundo.RepararDestinos();
		}
		if (val != _dondeAnterior)
		{
			bool flag3 = (int)_dondeAnterior.GetValueOrDefault() == 2;
			_dondeAnterior = val;
			_eraMapaMundo = flag;
			if ((int)val.GetValueOrDefault() == 1)
			{
				Campana.Cerrar();
			}
			if (!flag2)
			{
				Partida.Abandonar();
			}
			if (flag2)
			{
				Campana.AlEntrarEnEncuentro();
			}
			if (flag)
			{
				if (flag3)
				{
					Campana.AlVolverDelEncuentro(Victoria());
				}
				Campana.Sincronizar();
			}
			return;
		}
		if (flag)
		{
			Campana.Sincronizar();
		}
		if ((int)val.GetValueOrDefault() == 4)
		{
			try
			{
				Campana.EnLaCiudad();
			}
			catch (Exception ex)
			{
				Bootstrap.Log("visita a la ciudad: " + ex.Message);
			}
		}
		if (flag2)
		{
			Campana.AlEntrarEnEncuentro();
		}
	}

	private static void AsegurarPizarraActo1()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected Obj, but got Unknown
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		if (Campana.Abierta == null || (UnityEngine.Object)(object)_pizarra != (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			if (!((UnityEngine.Object)(object)GlobalBlackboard.Find("@Act_1_BB") != (UnityEngine.Object)null))
			{
				GameObject val = new GameObject("DescentForge_Pizarras");
				GameObject val2 = new GameObject("@Act_1");
				val2.transform.SetParent(val.transform);
				val2.AddComponent<GlobalBlackboard>().name = "@Act_1_BB";
				bool flag = (UnityEngine.Object)(object)GlobalBlackboard.Find("@Act_1_BB") != (UnityEngine.Object)null;
				_pizarra = (flag ? val : null);
				Bootstrap.Log(flag ? "puesta la pizarra «@Act_1_BB», que la escena prestada no trae: sin ella el juego revienta al validar la partida y se queda en la pantalla de carga" : "he creado la pizarra «@Act_1_BB» y el juego sigue sin encontrarla; cargar una partida guardada dentro de una misión va a fallar");
				if (!flag)
				{
					UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo poner la pizarra del acto: " + ex.Message);
		}
	}

	private static Scene? Donde()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!SingletonBehaviour<LevelLoader>.IsInitialized)
			{
				return null;
			}
			return SingletonBehaviour<LevelLoader>.Instance.CurrentScene;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo saber en qué escena estamos: " + ex.Message);
			return null;
		}
	}

	private static bool Victoria()
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			return val != null && string.IsNullOrEmpty(val.QuestId);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo saber si se ganó: " + ex.Message);
			return false;
		}
	}

	private void OnGUI()
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected Obj, but got Unknown
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		bool hayAviso = Informe.HayAviso;
		bool encendido = ModoPrueba.Encendido;
		if (_show || hayAviso || encendido)
		{
			GUIStyle val = new GUIStyle(GUI.skin.label)
			{
				fontSize = 13
			};
			GUI.color = new Color(1f, 0.78f, 0.35f, 0.95f);
			float num = 10f;
			if (_show)
			{
				GUI.Label(new Rect(12f, num, 720f, 22f), Textos.T("overlay", Bootstrap.Version, _maps), val);
				num += 20f;
			}
			if (encendido)
			{
				GUI.Label(new Rect(12f, num, 1100f, 22f), Textos.T("prueba_ayuda") + (string.IsNullOrEmpty(ModoPrueba.Ultimo) ? "" : ("   › " + ModoPrueba.Ultimo)), val);
				num += 20f;
			}
			if (hayAviso)
			{
				GUI.Label(new Rect(12f, num, 1100f, 22f), Informe.Aviso, val);
			}
		}
	}
}
