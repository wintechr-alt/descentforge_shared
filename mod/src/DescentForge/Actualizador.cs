using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace DescentForge;

public static class Actualizador
{
	public class Archivo
	{
		[JsonProperty("nombre")]
		public string Nombre;

		[JsonProperty("sha256")]
		public string Sha256;

		[JsonProperty("bytes")]
		public long Bytes;
	}

	public class Manifiesto
	{
		[JsonProperty("formato")]
		public string Formato;

		[JsonProperty("version")]
		public string Version;

		[JsonProperty("dll")]
		public Archivo Dll;

		[JsonProperty("lanzador")]
		public Archivo Lanzador;
	}

	public enum Situacion
	{
		SinMirar,
		Mirando,
		AlDia,
		HayNueva,
		Instalando,
		Instalada,
		Error
	}

	private const string Releases = "https://github.com/Xeyz15/descentforge/releases/";

	private const int TopeDll = 16777216;

	private const int TopeLanzador = 67108864;

	private static Manifiesto _manifiesto;

	public static Situacion Estado { get; private set; }

	public static string Nueva { get; private set; }

	public static string Fallo { get; private set; }

	public static bool FalloAlInstalar { get; private set; }

	public static string NotaLanzador { get; private set; }

	private static string Prueba
	{
		get
		{
			try
			{
				string path = Path.Combine(Application.persistentDataPath, "descentforge-actualizacion.txt");
				if (!File.Exists(path))
				{
					return null;
				}
				string text = File.ReadAllText(path).Trim();
				string result;
				if (text.Length != 0)
				{
					result = (text.EndsWith("/") ? text : (text + "/"));
				}
				else
				{
					result = null;
				}
				return result;
			}
			catch
			{
				return null;
			}
		}
	}

	private static string UrlManifiesto => (Prueba ?? "https://github.com/Xeyz15/descentforge/releases/latest/download/") + "actualizacion.json";

	private static string RutaDll => Path.Combine(Application.dataPath, "Managed", "DescentForge.dll");

	private static string UrlArchivo(string version, string nombre)
	{
		return (Prueba ?? ("https://github.com/Xeyz15/descentforge/releases/download/v" + version + "/")) + Uri.EscapeDataString(nombre);
	}

	public static IEnumerator Mirar()
	{
		if (Estado == Situacion.Mirando || Estado == Situacion.Instalando)
		{
			yield break;
		}
		Estado = Situacion.Mirando;
		Fallo = null;
		FalloAlInstalar = false;
		try
		{
			Bootstrap.Log("actualizar: mirando " + UrlManifiesto);
			UnityWebRequest p = UnityWebRequest.Get(UrlManifiesto);
			try
			{
				p.timeout = 20;
				yield return p.SendWebRequest();
				if ((int)p.result != 1)
				{
					Fallo = p.error;
					Estado = Situacion.Error;
					Bootstrap.Log("actualizar: no se pudo leer el manifiesto: " + p.error);
					yield break;
				}
				try
				{
					Manifiesto manifiesto = JsonConvert.DeserializeObject<Manifiesto>(p.downloadHandler.text);
					if (manifiesto == null || manifiesto.Formato != "descentforge-actualizacion" || !VersionValida(manifiesto.Version) || manifiesto.Dll == null || string.IsNullOrEmpty(manifiesto.Dll.Sha256))
					{
						throw new Exception("el manifiesto no es válido");
					}
					_manifiesto = manifiesto;
					Nueva = manifiesto.Version;
					Estado = ((Comparar(manifiesto.Version, "0.1.14") > 0) ? Situacion.HayNueva : Situacion.AlDia);
					Bootstrap.Log("actualizar: la última es la " + manifiesto.Version + " (esta es la 0.1.14)");
				}
				catch (Exception ex)
				{
					Fallo = ex.Message;
					Estado = Situacion.Error;
					Bootstrap.Log("actualizar: " + ex.Message);
				}
			}
			finally
			{
				((IDisposable)p)?.Dispose();
			}
		}
		finally
		{
			if (Estado == Situacion.Mirando)
			{
				Fallo = Fallo ?? "error inesperado";
				Estado = Situacion.Error;
			}
		}
	}

	public static IEnumerator Instalar()
	{
		Manifiesto m = _manifiesto;
		if (m == null || Estado != Situacion.HayNueva)
		{
			yield break;
		}
		Estado = Situacion.Instalando;
		Fallo = null;
		FalloAlInstalar = true;
		NotaLanzador = null;
		try
		{
			byte[] dll = null;
			byte[] lanzador = null;
			yield return Bajar(m.Version, m.Dll, 16777216, (byte[] b) =>
			{
				dll = b;
			});
			if (dll == null)
			{
				Estado = Situacion.Error;
				Bootstrap.Log("actualizar: no se instala: " + Fallo);
				yield break;
			}
			string rutaLanzador = RutaDelLanzador();
			if (m.Lanzador != null && rutaLanzador != null)
			{
				yield return Bajar(m.Version, m.Lanzador, 67108864, (byte[] b) =>
				{
					lanzador = b;
				});
				if (lanzador == null)
				{
					Estado = Situacion.Error;
					Bootstrap.Log("actualizar: no se instala: " + Fallo);
					yield break;
				}
			}
			try
			{
				bool flag = PonerDll(dll);
				string text;
				if (rutaLanzador == null)
				{
					text = Textos.T("act_sin_lanzador");
				}
				else
				{
					text = ((lanzador == null) ? null : PonerLanzador(rutaLanzador, lanzador));
				}
				if (!flag && (rutaLanzador == null || text != null))
				{
					Fallo = Textos.T("act_no_cambia");
					Estado = Situacion.Error;
					Bootstrap.Log("actualizar: el DLL no se pudo cambiar y no hay lanzador que lo ponga");
					yield break;
				}
				NotaLanzador = (flag ? text : Textos.T("act_pendiente"));
				Estado = Situacion.Instalada;
				Bootstrap.Log("actualizar: instalada la " + m.Version + (flag ? "" : " (la pondrá el lanzador)") + "; reiniciar el juego para usarla");
			}
			catch (Exception ex)
			{
				Fallo = ex.Message;
				Estado = Situacion.Error;
				Bootstrap.Log("actualizar: no se pudo poner: " + ex);
			}
		}
		finally
		{
			if (Estado == Situacion.Instalando)
			{
				Fallo = Fallo ?? "error inesperado";
				Estado = Situacion.Error;
			}
		}
	}

	private static IEnumerator Bajar(string version, Archivo a, int tope, Action<byte[]> fin)
	{
		if (a == null || string.IsNullOrEmpty(a.Nombre) || a.Nombre.IndexOfAny(new char[2] { '/', '\\' }) >= 0)
		{
			Fallo = "nombre de archivo no válido";
			yield break;
		}
		string text = UrlArchivo(version, a.Nombre);
		Bootstrap.Log("actualizar: bajando " + text);
		UnityWebRequest p = UnityWebRequest.Get(text);
		try
		{
			p.timeout = 120;
			yield return p.SendWebRequest();
			if ((int)p.result != 1)
			{
				Fallo = a.Nombre + ": " + p.error;
				yield break;
			}
			byte[] data = p.downloadHandler.data;
			if (data == null || data.Length == 0 || data.Length > tope)
			{
				Fallo = a.Nombre + ": tamaño no válido";
				yield break;
			}
			if (a.Bytes > 0 && a.Bytes != data.Length)
			{
				Fallo = a.Nombre + ": no mide lo que dice el manifiesto";
				yield break;
			}
			if (!string.Equals(Sha256(data), a.Sha256, StringComparison.OrdinalIgnoreCase))
			{
				Fallo = a.Nombre + ": la huella no coincide";
				yield break;
			}
			fin(data);
		}
		finally
		{
			((IDisposable)p)?.Dispose();
		}
	}

	private static bool PonerDll(byte[] datos)
	{
		string rutaDll = RutaDll;
		string text = rutaDll + ".nuevo";
		string text2 = rutaDll + ".viejo";
		File.WriteAllBytes(text, datos);
		if (!string.Equals(Sha256(File.ReadAllBytes(text)), Sha256(datos), StringComparison.Ordinal))
		{
			throw new IOException("el DLL escrito no es el bajado");
		}
		try
		{
			if (File.Exists(text2))
			{
				File.Delete(text2);
			}
			File.Move(rutaDll, text2);
			File.Move(text, rutaDll);
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("actualizar: no se puede cambiar el DLL en marcha (" + ex.Message + "); queda como .nuevo para el lanzador");
			if (!File.Exists(rutaDll) && File.Exists(text2))
			{
				File.Move(text2, rutaDll);
			}
			return false;
		}
	}

	private static string RutaDelLanzador()
	{
		try
		{
			string path = Path.Combine(Application.persistentDataPath, "descentforge-lanzador.txt");
			if (!File.Exists(path))
			{
				return null;
			}
			string text = File.ReadAllText(path).Trim();
			return EsNuestroLanzador(text) ? text : null;
		}
		catch
		{
			return null;
		}
	}

	private static bool EsNuestroLanzador(string ruta)
	{
		try
		{
			if (string.IsNullOrEmpty(ruta) || !Path.IsPathRooted(ruta) || !File.Exists(ruta))
			{
				return false;
			}
			string fileName = Path.GetFileName(ruta);
			if (!string.Equals(fileName, "Jugar con DescentForge.exe", StringComparison.OrdinalIgnoreCase) && !string.Equals(fileName, "Jugar-con-DescentForge.exe", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			if ((File.GetAttributes(ruta) & FileAttributes.ReparsePoint) != 0)
			{
				return false;
			}
			string directoryName = Path.GetDirectoryName(ruta);
			if (directoryName != null && (File.GetAttributes(directoryName) & FileAttributes.ReparsePoint) != 0)
			{
				return false;
			}
			if (new FileInfo(ruta).Length > 67108864)
			{
				return false;
			}
			byte[] bytes = Encoding.ASCII.GetBytes("DescentForge.Lanzador");
			return Contiene(File.ReadAllBytes(ruta), bytes);
		}
		catch
		{
			return false;
		}
	}

	private static bool Contiene(byte[] datos, byte[] marca)
	{
		for (int i = 0; i + marca.Length <= datos.Length; i++)
		{
			int j;
			for (j = 0; j < marca.Length && datos[i + j] == marca[j]; j++)
			{
			}
			if (j == marca.Length)
			{
				return true;
			}
		}
		return false;
	}

	private static string PonerLanzador(string ruta, byte[] datos)
	{
		string text = ruta + ".nuevo";
		string text2 = ruta + ".viejo";
		bool flag = false;
		try
		{
			File.WriteAllBytes(text, datos);
			if (!string.Equals(Sha256(File.ReadAllBytes(text)), Sha256(datos), StringComparison.Ordinal))
			{
				throw new IOException("el lanzador escrito no es el bajado");
			}
			if (File.Exists(text2))
			{
				File.Delete(text2);
			}
			File.Move(ruta, text2);
			flag = true;
			File.Move(text, ruta);
			try
			{
				File.Delete(text2);
			}
			catch
			{
			}
			Bootstrap.Log("actualizar: lanzador puesto en " + ruta);
			return null;
		}
		catch (Exception ex)
		{
			try
			{
				if (flag && !File.Exists(ruta) && File.Exists(text2))
				{
					File.Move(text2, ruta);
				}
			}
			catch
			{
			}
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			catch
			{
			}
			Bootstrap.Log("actualizar: no se pudo poner el lanzador: " + ex.Message);
			return Textos.T("act_lanzador_fallo", ex.Message);
		}
	}

	public static void Limpiar()
	{
		try
		{
			string path = RutaDll + ".viejo";
			if (File.Exists(path))
			{
				File.Delete(path);
				Bootstrap.Log("actualizar: borrado el DLL de la versión anterior");
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("actualizar: no se pudo borrar el DLL viejo: " + ex.Message);
		}
	}

	private static bool VersionValida(string v)
	{
		if (!string.IsNullOrEmpty(v))
		{
			return Regex.IsMatch(v, "^\\d{1,6}(\\.\\d{1,6}){1,3}$");
		}
		return false;
	}

	private static int Comparar(string a, string b)
	{
		if (!Version.TryParse(a, out Version result) || !Version.TryParse(b, out Version result2))
		{
			return 0;
		}
		return result.CompareTo(result2);
	}

	private static string Sha256(byte[] b)
	{
		using SHA256 sHA = SHA256.Create();
		StringBuilder stringBuilder = new StringBuilder(64);
		byte[] array = sHA.ComputeHash(b);
		foreach (byte b2 in array)
		{
			stringBuilder.Append(b2.ToString("x2"));
		}
		return stringBuilder.ToString();
	}
}
