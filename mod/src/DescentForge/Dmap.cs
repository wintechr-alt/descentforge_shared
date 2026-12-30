using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DescentForge;

public class Dmap
{
	public class Taller_
	{
		[JsonProperty("enemies")]
		public List<JObject> Enemigos = new List<JObject>();
	}

	public class Meta
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("name")]
		public string Nombre;

		[JsonProperty("author")]
		public string Autor;

		[JsonProperty("description")]
		public string Descripcion;

		[JsonProperty("difficulty")]
		public string Dificultad;

		[JsonProperty("heroCount")]
		public int[] Heroes;

		[JsonProperty("estimatedMinutes")]
		public int Minutos;

		[JsonProperty("music")]
		public Music Musica;

		[JsonProperty("intro")]
		public string Intro;
	}

	public class Music
	{
		[JsonProperty("file")]
		public string Archivo;

		[JsonProperty("url")]
		public string Url;

		[JsonProperty("title")]
		public string Titulo;

		[JsonProperty("when")]
		public string Cuando;

		[JsonProperty("loop")]
		public bool Bucle = true;

		[JsonProperty("videoId")]
		public string VideoId;
	}

	public class Board
	{
		[JsonProperty("tiles")]
		public List<TilePlacement> Losetas = new List<TilePlacement>();

		[JsonProperty("blocked")]
		public List<int[]> Bloqueadas = new List<int[]>();

		[JsonProperty("baseScene")]
		public string EscenaBase;

		[JsonProperty("floor")]
		public string Suelo;

		[JsonProperty("levels")]
		public int Niveles = 1;
	}

	public class TilePlacement
	{
		[JsonProperty("tile")]
		public string Loseta;

		[JsonProperty("pos")]
		public int[] Pos;

		[JsonProperty("rot")]
		public int Rot;

		[JsonProperty("level")]
		public int Altura;

		[JsonProperty("reveal")]
		public string Grupo;
	}

	public class Spawns
	{
		[JsonProperty("enemies")]
		public List<EnemySpawn> Enemigos = new List<EnemySpawn>();

		[JsonProperty("heroStart")]
		public List<int[]> InicioHeroes = new List<int[]>();

		[JsonProperty("interactables")]
		public List<Interactable> Objetos = new List<Interactable>();
	}

	public class EnemySpawn
	{
		[JsonProperty("enemy")]
		public string Enemigo;

		[JsonProperty("pos")]
		public int[] Pos;

		[JsonProperty("group")]
		public string Grupo;

		[JsonProperty("tier")]
		public int Nivel;

		[JsonProperty("level")]
		public int Altura;

		[JsonProperty("text")]
		public string Texto;
	}

	public class Interactable
	{
		[JsonProperty("type")]
		public string Tipo;

		[JsonProperty("pos")]
		public int[] Pos;

		[JsonProperty("level")]
		public int Altura;

		[JsonProperty("rot")]
		public int Rot;

		[JsonProperty("name")]
		public string Nombre;

		[JsonProperty("text")]
		public string Texto;

		[JsonProperty("preview")]
		public string Previa;

		[JsonProperty("lockedText")]
		public string TextoCerrada;

		[JsonProperty("loot")]
		public Botin Botin;

		[JsonProperty("behavior")]
		public string Comportamiento;

		[JsonProperty("uses")]
		public string Usos;

		[JsonProperty("freeAction")]
		public bool AccionGratis;

		[JsonProperty("locked")]
		public bool Bloqueada;
	}

	public class Botin
	{
		[JsonProperty("mode")]
		public string Modo = "none";

		[JsonProperty("items")]
		public List<string> Objetos = new List<string>();

		[JsonProperty("traits")]
		public List<string> Rasgos = new List<string>();

		[JsonProperty("points")]
		public int Puntos;

		[JsonProperty("count")]
		public int Cuantas;

		[JsonProperty("gold")]
		public int Oro;

		[JsonProperty("materials")]
		public int Materiales;

		[JsonProperty("recipes")]
		public int Recetas;

		[JsonProperty("gear")]
		public int Equipo;
	}

	public class Objetivos
	{
		[JsonProperty("primary")]
		public List<Objetivo> Primarios = new List<Objetivo>();

		[JsonProperty("optional")]
		public List<Objetivo> Opcionales = new List<Objetivo>();

		[JsonProperty("failConditions")]
		public List<Objetivo> Derrota = new List<Objetivo>();
	}

	public class Objetivo
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("params")]
		public Dictionary<string, object> Params = new Dictionary<string, object>();

		[JsonProperty("text")]
		public string Texto;

		[JsonProperty("hidden")]
		public bool Oculto;

		[JsonProperty("mission")]
		public string Mision;
	}

	public class Trigger
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("name")]
		public string Nombre;

		[JsonProperty("once")]
		public bool UnaVez = true;

		[JsonProperty("event")]
		public Evento Evento;

		[JsonProperty("conditions")]
		public List<Evento> Condiciones = new List<Evento>();

		[JsonProperty("actions")]
		public List<Accion> Acciones = new List<Accion>();

		[JsonProperty("else")]
		public List<Accion> SiNo = new List<Accion>();

		[JsonProperty("disabled")]
		public bool Apagado;
	}

	public class Evento
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("params")]
		public Dictionary<string, object> Params = new Dictionary<string, object>();
	}

	public class Accion
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("params")]
		public Dictionary<string, object> Params = new Dictionary<string, object>();
	}

	[JsonProperty("format")]
	public string Format;

	[JsonProperty("version")]
	public int Version;

	[JsonProperty("meta")]
	public Meta Metadatos = new Meta();

	[JsonProperty("board")]
	public Board Tablero = new Board();

	[JsonProperty("spawns")]
	public Spawns Contenido = new Spawns();

	[JsonProperty("objectives")]
	public Objetivos Guion = new Objetivos();

	[JsonProperty("triggers")]
	public List<Trigger> Triggers = new List<Trigger>();

	[JsonProperty("custom")]
	public Taller_ Propio;

	[JsonIgnore]
	public string Ruta;

	public string NombreVisible
	{
		get
		{
			if (!string.IsNullOrEmpty(Metadatos?.Nombre))
			{
				return Metadatos.Nombre;
			}
			return Path.GetFileNameWithoutExtension(Ruta);
		}
	}

	public string Resumen
	{
		get
		{
			List<string> list = new List<string>();
			if (!string.IsNullOrEmpty(Metadatos?.Autor))
			{
				list.Add(Textos.T("autor", Metadatos.Autor));
			}
			list.Add(Textos.T("losetas", (Tablero?.Losetas?.Count).GetValueOrDefault()));
			list.Add(Textos.T("enemigos", (Contenido?.Enemigos?.Count).GetValueOrDefault()));
			if (Metadatos?.Heroes != null && Metadatos.Heroes.Length == 2)
			{
				list.Add(Textos.T("heroes", Metadatos.Heroes[0], Metadatos.Heroes[1]));
			}
			Meta metadatos = Metadatos;
			if (metadatos != null && metadatos.Minutos > 0)
			{
				list.Add(Textos.T("minutos", Metadatos.Minutos));
			}
			return string.Join(" · ", list);
		}
	}

	public static Dmap Cargar(string ruta)
	{
		Dmap dmap = JsonConvert.DeserializeObject<Dmap>(File.ReadAllText(ruta));
		if (dmap == null)
		{
			throw new Exception("el archivo está vacío");
		}
		if (dmap.Format != "dmap")
		{
			throw new Exception("no es un .dmap");
		}
		dmap.Ruta = ruta;
		if (dmap.Guion == null)
		{
			dmap.Guion = new Objetivos();
		}
		if (dmap.Triggers == null)
		{
			dmap.Triggers = new List<Trigger>();
		}
		foreach (Trigger trigger in dmap.Triggers)
		{
			if (trigger.Evento == null)
			{
				trigger.Evento = new Evento();
			}
			if (trigger.Condiciones == null)
			{
				trigger.Condiciones = new List<Evento>();
			}
			if (trigger.Acciones == null)
			{
				trigger.Acciones = new List<Accion>();
			}
			if (string.IsNullOrEmpty(trigger.Id))
			{
				trigger.Id = "t" + Math.Abs((trigger.Nombre ?? "").GetHashCode());
			}
		}
		return dmap;
	}

	public static List<Dmap> CargarTodos(string carpeta)
	{
		List<Dmap> list = new List<Dmap>();
		if (!Directory.Exists(carpeta))
		{
			return list;
		}
		List<string> list2 = new List<string>();
		string[] directories = Directory.GetDirectories(carpeta, "galeria-*");
		foreach (string path in directories)
		{
			try
			{
				if (Directory.GetFiles(path, "*.dcamp").Length == 0)
				{
					list2.AddRange(Directory.GetFiles(path, "*.dmap"));
				}
			}
			catch (Exception ex)
			{
				Bootstrap.Log("no puedo leer " + Path.GetFileName(path) + ": " + ex.Message);
			}
		}
		foreach (string item in (from x in Directory.GetFiles(carpeta, "*.dmap")
			orderby x
			select x).Concat(list2.OrderBy((string x) => x)))
		{
			try
			{
				list.Add(Cargar(item));
			}
			catch (Exception ex2)
			{
				Bootstrap.Log("mapa ilegible " + Path.GetFileName(item) + ": " + ex2.Message);
			}
		}
		return list;
	}
}
