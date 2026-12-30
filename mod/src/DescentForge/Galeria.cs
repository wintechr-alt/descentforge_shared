using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FFG.D3;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace DescentForge;

public static class Galeria
{
	public class Huella
	{
		[JsonProperty("sha256")]
		public string Sha256;

		[JsonProperty("bytes")]
		public long Bytes;
	}

	public class Ficha
	{
		[JsonProperty("heroes")]
		public int[] Heroes;

		[JsonProperty("dificultad")]
		public string Dificultad;

		[JsonProperty("acto")]
		public int Acto = 1;

		[JsonProperty("mod")]
		public string Mod;

		[JsonProperty("losetas")]
		public int Losetas;

		[JsonProperty("pisos")]
		public int Pisos;

		[JsonProperty("salas")]
		public int Salas;

		[JsonProperty("mesa")]
		public int[] Mesa;

		[JsonProperty("enemigos")]
		public int Enemigos;

		[JsonProperty("objetos")]
		public int Objetos;

		[JsonProperty("objetivos")]
		public List<string> Objetivos = new List<string>();

		[JsonProperty("opcionales")]
		public int Opcionales;

		[JsonProperty("disparadores")]
		public int Disparadores;

		[JsonProperty("monstruos_propios")]
		public int MonstruosPropios;

		[JsonProperty("musica")]
		public bool Musica;

		[JsonProperty("silueta")]
		public List<int[]> Silueta = new List<int[]>();

		[JsonProperty("escenarios")]
		public int Escenarios;

		[JsonProperty("destinos")]
		public int Destinos;

		[JsonProperty("dialogos")]
		public int Dialogos;

		[JsonProperty("inventario_inicial")]
		public bool InventarioInicial;
	}

	public class Entrada
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("issue")]
		public int Issue;

		[JsonProperty("usuario")]
		public string Usuario;

		[JsonProperty("creado")]
		public long Creado;

		[JsonProperty("actualizado")]
		public long Actualizado;

		[JsonProperty("titulo")]
		public string Titulo;

		[JsonProperty("autor")]
		public string Autor;

		[JsonProperty("descripcion")]
		public string Descripcion;

		[JsonProperty("idioma")]
		public string Idioma;

		[JsonProperty("etiquetas")]
		public List<string> Etiquetas = new List<string>();

		[JsonProperty("duracion")]
		public int Duracion;

		[JsonProperty("probado")]
		public int Probado;

		[JsonProperty("notas")]
		public string Notas;

		[JsonProperty("version")]
		public string Version;

		[JsonProperty("tipo")]
		public string Tipo;

		[JsonProperty("archivos")]
		public List<string> Archivos = new List<string>();

		[JsonProperty("huellas")]
		public Dictionary<string, Huella> Huellas = new Dictionary<string, Huella>();

		[JsonProperty("ficha")]
		public Ficha Datos = new Ficha();

		public bool EsCampana => Tipo == "campana";
	}

	public enum Situacion
	{
		SinBuscar,
		Buscando,
		Lista,
		Error
	}

	private class Instalado
	{
		[JsonProperty("actualizado")]
		public long Actualizado;

		[JsonProperty("carpeta")]
		public string Carpeta;

		[JsonProperty("archivos")]
		public List<string> Archivos = new List<string>();
	}

	public enum Tengo
	{
		No,
		AlDia,
		Anticuado
	}

	public const string Web = "https://xeyz15.github.io/descentforge/";

	private const int TopeArchivo = 2097152;

	private const int TopeArchivos = 40;

	private static readonly Regex NombreOk = new Regex("^[A-Za-z0-9._\\-]{1,80}\\.(dmap|dcamp)$");

	private static readonly Regex IdOk = new Regex("^e\\d{1,7}$");

	public static readonly HashSet<string> Bajando = new HashSet<string>();

	private static Dictionary<string, Instalado> _instalados;

	public static Situacion Estado { get; private set; } = Situacion.SinBuscar;

	public static List<Entrada> Lista { get; private set; } = new List<Entrada>();

	public static string Fallo { get; private set; }

	private static string Base
	{
		get
		{
			try
			{
				string path = Path.Combine(Application.persistentDataPath, "descentforge-galeria.txt");
				if (File.Exists(path))
				{
					string text = File.ReadAllText(path).Trim();
					if (text.Length > 0)
					{
						return text.EndsWith("/") ? text : (text + "/");
					}
				}
			}
			catch
			{
			}
			return "https://xeyz15.github.io/descentforge/";
		}
	}

	private static string RutaRegistro => Path.Combine(Application.persistentDataPath, "galeria-instalados.json");

	private static Dictionary<string, Instalado> Instalados
	{
		get
		{
			if (_instalados != null)
			{
				return _instalados;
			}
			string[] array = new string[2]
			{
				RutaRegistro,
				RutaRegistro + ".bak"
			};
			foreach (string path in array)
			{
				try
				{
					if (File.Exists(path))
					{
						_instalados = JsonConvert.DeserializeObject<Dictionary<string, Instalado>>(File.ReadAllText(path));
						if (_instalados != null)
						{
							break;
						}
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("galería: registro ilegible (" + Path.GetFileName(path) + "): " + ex.Message);
				}
			}
			return _instalados ?? (_instalados = new Dictionary<string, Instalado>());
		}
	}

	public static bool TieneActo2
	{
		get
		{
			try
			{
				return UserCollectionManager.GetIsOwned("PRODUCT_ACT_2");
			}
			catch
			{
				return true;
			}
		}
	}

	public static IEnumerator Buscar()
	{
		if (Estado == Situacion.Buscando)
		{
			yield break;
		}
		Estado = Situacion.Buscando;
		Fallo = null;
		try
		{
			string text = Base + "mapas/indice.json" + (Base.StartsWith("http") ? ("?v=" + DateTime.UtcNow.Ticks) : "");
			Bootstrap.Log("galería: buscando en " + Base);
			UnityWebRequest p = UnityWebRequest.Get(text);
			try
			{
				p.timeout = 20;
				yield return p.SendWebRequest();
				if ((int)p.result != 1)
				{
					Fallo = p.error;
					Estado = Situacion.Error;
					Bootstrap.Log("galería: no se pudo leer el índice: " + p.error);
					yield break;
				}
				Leer(p.downloadHandler.text);
			}
			finally
			{
				((IDisposable)p)?.Dispose();
			}
		}
		finally
		{
			if (Estado == Situacion.Buscando)
			{
				Fallo = Fallo ?? "error inesperado";
				Estado = Situacion.Error;
			}
		}
	}

	private static void Leer(string texto)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			JObject val = JObject.Parse(texto);
			List<Entrada> list = new List<Entrada>();
			JToken val2 = val["escenarios"];
			foreach (JToken item in (JArray)(((object)((val2 is JArray) ? val2 : null)) ?? ((object)new JArray())))
			{
				try
				{
					Entrada entrada = item.ToObject<Entrada>();
					if (entrada != null && !string.IsNullOrEmpty(entrada.Id) && IdOk.IsMatch(entrada.Id) && !string.IsNullOrEmpty(entrada.Titulo))
					{
						Sanear(entrada);
						list.Add(entrada);
						if (list.Count >= 2000)
						{
							break;
						}
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("galería: una ficha ilegible: " + ex.Message);
				}
			}
			Lista = list;
			Estado = Situacion.Lista;
			Bootstrap.Log($"galería: {list.Count} escenario(s) y campaña(s)");
		}
		catch (Exception ex2)
		{
			Fallo = ex2.Message;
			Estado = Situacion.Error;
			Bootstrap.Log("galería: el índice no se entiende: " + ex2.Message);
		}
	}

	private static string Corta(string s, int tope)
	{
		if (!string.IsNullOrEmpty(s))
		{
			if (s.Length <= tope)
			{
				return s;
			}
			return s.Substring(0, tope);
		}
		return s ?? "";
	}

	private static void Sanear(Entrada e)
	{
		e.Titulo = Corta(e.Titulo, 120);
		e.Autor = Corta(e.Autor, 60);
		e.Descripcion = Corta(e.Descripcion, 2500);
		e.Notas = Corta(e.Notas, 800);
		e.Version = Corta(e.Version, 30);
		e.Usuario = Corta(e.Usuario, 60);
		e.Idioma = Corta(e.Idioma, 10);
		e.Tipo = Corta(e.Tipo, 20);
		e.Etiquetas = (from x in e.Etiquetas ?? new List<string>()
			where !string.IsNullOrEmpty(x)
			select Corta(x, 30)).Take(8).ToList();
		e.Archivos = (e.Archivos ?? new List<string>()).Where((string x) => x != null).Take(41).ToList();
		e.Huellas = (e.Huellas ?? new Dictionary<string, Huella>()).Where((KeyValuePair<string, Huella> kv) => kv.Key != null && kv.Value != null && !string.IsNullOrEmpty(kv.Value.Sha256)).ToDictionary((KeyValuePair<string, Huella> kv) => kv.Key, (KeyValuePair<string, Huella> kv) => kv.Value);
		Ficha ficha = e.Datos ?? (e.Datos = new Ficha());
		ficha.Mod = Corta(ficha.Mod, 20);
		ficha.Dificultad = Corta(ficha.Dificultad, 20);
		ficha.Objetivos = (ficha.Objetivos ?? new List<string>()).Where((string x) => x != null).Take(200).ToList();
		if (ficha.Heroes != null && ficha.Heroes.Length != 2)
		{
			ficha.Heroes = null;
		}
		if (ficha.Mesa != null && ficha.Mesa.Length != 2)
		{
			ficha.Mesa = null;
		}
		ficha.Silueta = (ficha.Silueta ?? new List<int[]>()).Where((int[] c) => c != null && c.Length >= 5 && c[0] >= 0 && c[1] >= 0 && c[0] < 200 && c[1] < 200).Take(6000).ToList();
	}

	private static void GuardarRegistro()
	{
		string text = RutaRegistro + ".tmp";
		File.WriteAllText(text, JsonConvert.SerializeObject((object)Instalados, (Formatting)1));
		if (File.Exists(RutaRegistro))
		{
			if (File.Exists(RutaRegistro + ".bak"))
			{
				File.Delete(RutaRegistro + ".bak");
			}
			File.Move(RutaRegistro, RutaRegistro + ".bak");
		}
		File.Move(text, RutaRegistro);
	}

	public static string CarpetaDe(string id)
	{
		return Path.Combine(Bootstrap.MapsFolder, "galeria-" + id);
	}

	public static Tengo Que(Entrada e)
	{
		if (!Instalados.TryGetValue(e.Id, out var value) || value == null)
		{
			return Tengo.No;
		}
		string carpeta = CarpetaDe(e.Id);
		if (!Directory.Exists(carpeta) || (value.Archivos ?? new List<string>()).Any((string n) => !NombreOk.IsMatch(n) || !File.Exists(Path.Combine(carpeta, n))))
		{
			return Tengo.No;
		}
		if (e.Actualizado <= value.Actualizado)
		{
			return Tengo.AlDia;
		}
		return Tengo.Anticuado;
	}

	public static IEnumerator Bajar(Entrada e, Action<string> fin)
	{
		if (e == null || Bajando.Contains(e.Id))
		{
			yield break;
		}
		Bajando.Add(e.Id);
		string fallo = "error inesperado";
		Dictionary<string, byte[]> datos = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
		try
		{
			List<string> list = e.Archivos ?? new List<string>();
			fallo = Revisar(e, list);
			if (fallo == null)
			{
				foreach (string n in list)
				{
					string text = Base + "mapas/" + Uri.EscapeDataString(e.Id) + "/" + Uri.EscapeDataString(n);
					UnityWebRequest p = UnityWebRequest.Get(text);
					try
					{
						p.timeout = 30;
						yield return p.SendWebRequest();
						if ((int)p.result != 1)
						{
							fallo = n + ": " + p.error;
							break;
						}
						fallo = Comprobar(n, p.downloadHandler.data, e.Huellas[n]);
						if (fallo == null)
						{
							datos[n] = p.downloadHandler.data;
							continue;
						}
					}
					finally
					{
						((IDisposable)p)?.Dispose();
					}
					break;
				}
			}
			if (fallo == null)
			{
				fallo = Guardar(e, datos);
			}
		}
		finally
		{
			Bajando.Remove(e.Id);
			Bootstrap.Log((fallo == null) ? $"galería: «{e.Titulo}» ({e.Id}) bajado: {datos.Count} archivo(s) en {CarpetaDe(e.Id)}" : ("galería: «" + e.Titulo + "» (" + e.Id + ") no se ha bajado: " + fallo));
			try
			{
				fin?.Invoke(fallo);
			}
			catch (Exception ex)
			{
				Bootstrap.Log("galería: " + ex.Message);
			}
		}
	}

	private static string Revisar(Entrada e, List<string> nombres)
	{
		if (nombres.Count == 0 || nombres.Count > 40)
		{
			return "lista de archivos rara";
		}
		if (nombres.Any((string n) => !NombreOk.IsMatch(n)))
		{
			return "un nombre de archivo no permitido";
		}
		if (nombres.Distinct(StringComparer.OrdinalIgnoreCase).Count() != nombres.Count)
		{
			return "archivos repetidos";
		}
		if (nombres.Any((string n) => !e.Huellas.ContainsKey(n)))
		{
			return "la galería no da la huella de algún archivo";
		}
		return null;
	}

	private static string Comprobar(string n, byte[] b, Huella h)
	{
		if (b == null || b.Length == 0 || b.Length > 2097152)
		{
			return n + ": tamaño no válido";
		}
		if (h.Bytes > 0 && h.Bytes != b.Length)
		{
			return n + ": no mide lo que dice la galería";
		}
		if (!string.Equals(Sha256(b), h.Sha256, StringComparison.OrdinalIgnoreCase))
		{
			return n + ": la huella no coincide";
		}
		return null;
	}

	private static bool EsEnlace(string ruta)
	{
		try
		{
			return (File.GetAttributes(ruta) & FileAttributes.ReparsePoint) != 0;
		}
		catch
		{
			return false;
		}
	}

	private static string Guardar(Entrada e, Dictionary<string, byte[]> datos)
	{
		string text = CarpetaDe(e.Id);
		string text2 = text + ".nueva";
		string text3 = text + ".vieja";
		Instalados.TryGetValue(e.Id, out var value);
		try
		{
			if (EsEnlace(Bootstrap.MapsFolder) || EsEnlace(text))
			{
				return "la carpeta de destino es un enlace";
			}
			if (Directory.Exists(text) && value == null)
			{
				return "ya hay una carpeta «" + Path.GetFileName(text) + "» que no es de la galería";
			}
			string[] array = new string[2] { text2, text3 };
			foreach (string path in array)
			{
				if (Directory.Exists(path))
				{
					Directory.Delete(path, recursive: true);
				}
			}
			Directory.CreateDirectory(text2);
			foreach (KeyValuePair<string, byte[]> dato in datos)
			{
				File.WriteAllBytes(Path.Combine(text2, dato.Key), dato.Value);
			}
			int num = 0;
			foreach (string key in datos.Keys)
			{
				string ruta = Path.Combine(text2, key);
				if (key.EndsWith(".dcamp", StringComparison.OrdinalIgnoreCase))
				{
					Dcamp.Cargar(ruta);
					num++;
				}
				else
				{
					Dmap.Cargar(ruta);
				}
			}
			if (e.EsCampana != (num == 1))
			{
				return "no trae lo que dice (campaña o escenario)";
			}
			if (Directory.Exists(text))
			{
				HashSet<string> hashSet = new HashSet<string>(value?.Archivos ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
				array = Directory.GetFiles(text);
				foreach (string text4 in array)
				{
					string fileName = Path.GetFileName(text4);
					if (!hashSet.Contains(fileName) && !datos.ContainsKey(fileName) && !EsEnlace(text4))
					{
						File.Copy(text4, Path.Combine(text2, fileName));
					}
				}
			}
			bool flag = false;
			try
			{
				if (Directory.Exists(text))
				{
					Directory.Move(text, text3);
					flag = true;
				}
				Directory.Move(text2, text);
			}
			catch
			{
				if (flag && !Directory.Exists(text))
				{
					Directory.Move(text3, text);
				}
				throw;
			}
			Instalado value2 = new Instalado
			{
				Actualizado = e.Actualizado,
				Carpeta = "galeria-" + e.Id,
				Archivos = datos.Keys.ToList()
			};
			Instalados[e.Id] = value2;
			try
			{
				GuardarRegistro();
			}
			catch (Exception ex)
			{
				if (value != null)
				{
					Instalados[e.Id] = value;
				}
				else
				{
					Instalados.Remove(e.Id);
				}
				Directory.Delete(text, recursive: true);
				if (Directory.Exists(text3))
				{
					Directory.Move(text3, text);
				}
				return "no se pudo guardar el registro: " + ex.Message;
			}
			try
			{
				if (Directory.Exists(text3))
				{
					Directory.Delete(text3, recursive: true);
				}
			}
			catch
			{
			}
			return null;
		}
		catch (Exception ex2)
		{
			return ex2.Message;
		}
		finally
		{
			try
			{
				if (Directory.Exists(text2))
				{
					Directory.Delete(text2, recursive: true);
				}
			}
			catch
			{
			}
		}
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

	public static bool PideModMasNuevo(Entrada e)
	{
		if (Version.TryParse(e?.Datos?.Mod ?? "", out Version result) && Version.TryParse("0.1.14", out Version result2))
		{
			return result > result2;
		}
		return false;
	}
}
