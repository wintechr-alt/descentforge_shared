using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FFG.D3;
using Newtonsoft.Json;

namespace DescentForge;

public class Progreso
{
	[JsonProperty("campaign")]
	public string Campana;

	[JsonProperty("unlocked")]
	public List<string> Desbloqueados = new List<string>();

	[JsonProperty("completed")]
	public List<string> Completados = new List<string>();

	[JsonProperty("vars")]
	public Dictionary<string, int> Variables = new Dictionary<string, int>();

	[JsonIgnore]
	private string _ruta;

	public bool EstaDesbloqueado(string id)
	{
		return Desbloqueados.Contains(id);
	}

	public bool EstaCompletado(string id)
	{
		return Completados.Contains(id);
	}

	public bool Vale(Dcamp.Condicion e)
	{
		if (e != null && !string.IsNullOrEmpty(e.Variable))
		{
			return Var(e.Variable) == e.Valor;
		}
		return true;
	}

	public int Var(string nombre)
	{
		if (!Variables.TryGetValue(nombre ?? "", out var value))
		{
			return 0;
		}
		return value;
	}

	public void PonerVar(string nombre, int valor)
	{
		if (!string.IsNullOrEmpty(nombre))
		{
			Variables[nombre] = valor;
			Guardar();
		}
	}

	public void Desbloquear(string id)
	{
		if (!string.IsNullOrEmpty(id) && !Desbloqueados.Contains(id))
		{
			Desbloqueados.Add(id);
			Bootstrap.Log("desbloqueado el nodo «" + id + "»");
			Guardar();
		}
	}

	public void Completar(string id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			if (!Completados.Contains(id))
			{
				Completados.Add(id);
			}
			if (!Desbloqueados.Contains(id))
			{
				Desbloqueados.Add(id);
			}
			Bootstrap.Log("completado el nodo «" + id + "»");
			Guardar();
		}
	}

	public bool DebeAparecer(Dcamp c, Dcamp.Nodo n)
	{
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		if (n == null)
		{
			return false;
		}
		if (EstaCompletado(n.Id))
		{
			return false;
		}
		if ((n.Aparece?.OcultaTrasNodos ?? new string[0]).Any(EstaCompletado))
		{
			return false;
		}
		if (EstaDesbloqueado(n.Id))
		{
			return true;
		}
		Dcamp.Aparicion aparece = n.Aparece;
		if (!aparece.Auto)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(aparece.VarDesbloqueo) && Var(aparece.VarDesbloqueo) == 0)
		{
			return false;
		}
		if (!Vale(aparece.Eleccion))
		{
			return false;
		}
		if (aparece.TrasNodos.Any((string id) => !EstaCompletado(id)))
		{
			return false;
		}
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame datos = ((instance != null) ? instance.Data : null);
			if (datos != null)
			{
				if (aparece.TrasMisiones.Any((string q) => !datos.CompletedDestinationIds.Contains(q)))
				{
					return false;
				}
				if (aparece.MisionesDelActo > 0 && datos.GetCompletedQuestsByAct(datos.CurrentAct).Count < aparece.MisionesDelActo)
				{
					return false;
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo mirar el progreso del juego: " + ex.Message);
		}
		return true;
	}

	private static string RutaDe(Dcamp c, int ranura)
	{
		return Path.Combine(c.Carpeta ?? ".", $"progreso-{ranura}.json");
	}

	public static bool HayProgreso(Dcamp c, int ranura)
	{
		return File.Exists(RutaDe(c, ranura));
	}

	private static string RutaAntigua(Dcamp c)
	{
		return Path.Combine(c.Carpeta ?? ".", "progreso.json");
	}

	public static Progreso Cargar(Dcamp c, int ranura, bool nueva)
	{
		string text = RutaDe(c, ranura);
		Progreso progreso = null;
		if (!nueva)
		{
			progreso = Leer(text);
			if (progreso == null)
			{
				progreso = Leer(RutaAntigua(c));
				if (progreso != null)
				{
					Bootstrap.Log($"progreso: la ranura {ranura} no tenía el suyo; se parte del " + "progreso.json antiguo de la campaña");
				}
			}
			if (progreso == null)
			{
				progreso = DeLaPartida(c, ranura);
			}
		}
		if (progreso == null)
		{
			progreso = new Progreso();
		}
		if (progreso.Desbloqueados == null)
		{
			progreso.Desbloqueados = new List<string>();
		}
		if (progreso.Completados == null)
		{
			progreso.Completados = new List<string>();
		}
		if (progreso.Variables == null)
		{
			progreso.Variables = new Dictionary<string, int>();
		}
		progreso.Campana = c.Metadatos?.Id;
		progreso._ruta = text;
		if (nueva || !File.Exists(text))
		{
			progreso.Guardar();
		}
		Bootstrap.Log(string.Format("progreso de la ranura {0}{1}: ", ranura, nueva ? " (partida nueva)" : "") + $"{progreso.Completados.Count} completado(s), {progreso.Variables.Count} variable(s)");
		return progreso;
	}

	private static Progreso DeLaPartida(Dcamp c, int ranura)
	{
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			SerializedGame val = ((instance != null) ? instance.Data : null);
			if (val == null)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(c.Nodos.Select((Dcamp.Nodo n) => n.Id));
			List<string> list = (val.CompletedDestinationIds ?? new List<string>()).Where(hashSet.Contains).Distinct().ToList();
			List<string> second = (val.ActiveDestinationIds ?? new List<string>()).Where(hashSet.Contains).ToList();
			if (list.Count == 0)
			{
				return null;
			}
			Progreso result = new Progreso
			{
				Completados = list,
				Desbloqueados = list.Concat(second).Distinct().ToList()
			};
			Bootstrap.Log($"progreso: la ranura {ranura} no tenía el suyo; se parte de la partida guardada " + $"({list.Count} destino(s) completado(s))");
			return result;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("progreso desde la partida: " + ex.Message);
			return null;
		}
	}

	private static Progreso Leer(string ruta)
	{
		try
		{
			if (File.Exists(ruta))
			{
				return JsonConvert.DeserializeObject<Progreso>(File.ReadAllText(ruta));
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("progreso ilegible en " + Path.GetFileName(ruta) + " (" + ex.Message + ")");
		}
		return null;
	}

	public void Guardar()
	{
		if (string.IsNullOrEmpty(_ruta))
		{
			return;
		}
		try
		{
			File.WriteAllText(_ruta, JsonConvert.SerializeObject((object)this, (Formatting)1));
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo guardar el progreso: " + ex.Message);
		}
	}

	public void Reiniciar()
	{
		Desbloqueados.Clear();
		Completados.Clear();
		Variables.Clear();
		Guardar();
	}
}
