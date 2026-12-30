using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace DescentForge;

public static class Informe
{
	private static float _hasta;

	public static string UltimoMapa;

	public static string UltimaCampana;

	private const int TOPE_REGISTRO = 1536000;

	public static string Aviso { get; private set; }

	public static bool HayAviso
	{
		get
		{
			if (!string.IsNullOrEmpty(Aviso))
			{
				return Time.unscaledTime < _hasta;
			}
			return false;
		}
	}

	public static string Carpeta => Path.Combine(Application.persistentDataPath, "Informes");

	public static void Decir(string texto, float segundos = 10f)
	{
		Aviso = texto;
		_hasta = Time.unscaledTime + segundos;
	}

	public static void Recordar()
	{
		try
		{
			string text = Guion.MapaEnCurso?.Ruta;
			if (!string.IsNullOrEmpty(text))
			{
				UltimoMapa = text;
			}
		}
		catch
		{
		}
		try
		{
			string text2 = Campana.Abierta?.Ruta;
			if (!string.IsNullOrEmpty(text2))
			{
				UltimaCampana = text2;
			}
		}
		catch
		{
		}
	}

	public static void Guardar()
	{
		Recordar();
		try
		{
			Directory.CreateDirectory(Carpeta);
			string text = "informe-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip";
			string text2 = Path.Combine(Carpeta, text);
			List<string> list = new List<string>();
			using (FileStream stream = new FileStream(text2, FileMode.Create))
			{
				using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create);
				Texto(zip, "LEEME.txt", Cabecera());
				list.Add("LEEME.txt");
				foreach (var (text3, origen) in Registros())
				{
					if (Cola(zip, text3, origen))
					{
						list.Add(text3);
					}
				}
				string[] array = new string[2] { UltimoMapa, UltimaCampana };
				foreach (string text4 in array)
				{
					if (Copia(zip, text4))
					{
						list.Add(Path.GetFileName(text4));
					}
				}
			}
			Bootstrap.Log("informe guardado: " + text2 + " (" + string.Join(", ", list.ToArray()) + ")");
			Decir(Textos.T("informe_guardado", text));
			try
			{
				Application.OpenURL("file:///" + Carpeta.Replace('\\', '/'));
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no se pudo guardar el informe: " + ex.Message);
			Decir(Textos.T("informe_fallo", ex.Message));
		}
	}

	private static string Cabecera()
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("DescentForge " + Bootstrap.Version);
		stringBuilder.AppendLine("Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
		stringBuilder.AppendLine("Unity: " + Application.unityVersion + " · " + ((object)Application.platform/*cast due to constrained. prefix*/).ToString());
		stringBuilder.AppendLine("Juego: " + Application.version);
		stringBuilder.AppendLine("Mapa: " + (string.IsNullOrEmpty(UltimoMapa) ? "(ninguno)" : Path.GetFileName(UltimoMapa)));
		stringBuilder.AppendLine("Campaña: " + (string.IsNullOrEmpty(UltimaCampana) ? "(ninguna)" : Path.GetFileName(UltimaCampana)));
		stringBuilder.AppendLine("Guion en marcha: " + (Guion.EnMarcha ? "sí" : "no"));
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("Adjunta este .zip al contar el fallo y di qué hiciste, qué esperabas y qué pasó.");
		stringBuilder.AppendLine("Attach this .zip when reporting the problem and say what you did, what you expected and what happened.");
		return stringBuilder.ToString();
	}

	private static IEnumerable<(string, string)> Registros()
	{
		string datos = Application.persistentDataPath;
		yield return ("descentforge.log", Path.Combine(datos, "descentforge.log"));
		yield return ("Player.log", Path.Combine(datos, "Player.log"));
		yield return ("Player-prev.log", Path.Combine(datos, "Player-prev.log"));
	}

	private static void Texto(ZipArchive zip, string nombre, string contenido)
	{
		using Stream stream = zip.CreateEntry(nombre, System.IO.Compression.CompressionLevel.Optimal).Open();
		byte[] bytes = Encoding.UTF8.GetBytes(contenido);
		stream.Write(bytes, 0, bytes.Length);
	}

	private static bool Cola(ZipArchive zip, string nombre, string origen)
	{
		try
		{
			if (string.IsNullOrEmpty(origen) || !File.Exists(origen))
			{
				return false;
			}
			string texto;
			using (FileStream fileStream = new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			{
				long offset = Math.Max(0L, fileStream.Length - 1536000);
				fileStream.Seek(offset, SeekOrigin.Begin);
				using StreamReader streamReader = new StreamReader(fileStream, Encoding.UTF8);
				texto = streamReader.ReadToEnd();
			}
			Texto(zip, nombre, SinUsuario(texto));
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("informe: no pude leer " + nombre + ": " + ex.Message);
			return false;
		}
	}

	private static bool Copia(ZipArchive zip, string origen)
	{
		try
		{
			if (string.IsNullOrEmpty(origen) || !File.Exists(origen))
			{
				return false;
			}
			Texto(zip, Path.GetFileName(origen), File.ReadAllText(origen));
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("informe: no pude copiar " + origen + ": " + ex.Message);
			return false;
		}
	}

	internal static string SinUsuario(string texto)
	{
		if (string.IsNullOrEmpty(texto))
		{
			return texto;
		}
		try
		{
			string userName = Environment.UserName;
			if (!string.IsNullOrEmpty(userName) && userName.Length >= 3)
			{
				texto = texto.Replace("\\Users\\" + userName, "\\Users\\%USUARIO%").Replace("/Users/" + userName, "/Users/%USUARIO%").Replace("/home/" + userName, "/home/%USUARIO%")
					.Replace("/users/" + userName, "/users/%USUARIO%");
			}
		}
		catch
		{
		}
		return texto;
	}
}
