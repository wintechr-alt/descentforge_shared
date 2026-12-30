using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace DescentForge;

public class Dcamp
{
	public class Comienzo
	{
		[JsonProperty("gold")]
		public int Oro;

		// v0.1.14C.026: el editor exporta xp, ShopExtraSlots y FeatRerollsRemaining
		// en «start»; ahora se leen y Campana los aplica a la partida nueva.
		[JsonProperty("xp")]
		public int Experiencia;

		[JsonProperty("ShopExtraSlots")]
		public int PlazasTienda;

		[JsonProperty("FeatRerollsRemaining")]
		public int RepeticionesProezas;

		[JsonProperty("items")]
		public List<ObjetoInicial> Objetos = new List<ObjetoInicial>();

		[JsonProperty("skills")]
		public List<string> Habilidades = new List<string>();
	}

	public class ObjetoInicial
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("qty")]
		public int Cantidad = 1;

		[JsonProperty("item")]
		public string Item
		{
			set
			{
				if (string.IsNullOrEmpty(Id))
				{
					Id = value;
				}
			}
		}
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

		[JsonProperty("act")]
		public string Acto = "I";

		[JsonProperty("heroCount")]
		public int[] Heroes;

		[JsonProperty("requiresAct2")]
		public bool ExigeActo2;

		[JsonProperty("created")]
		public string Creado;
	}

	public class Nodo
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("name")]
		public string Nombre;

		[JsonProperty("description")]
		public string Descripcion;

		[JsonProperty("coords")]
		public float[] Coords = new float[2];

		[JsonProperty("marker")]
		public string Marcador = "side";

		[JsonProperty("kind")]
		public string Tipo = "scenario";

		[JsonProperty("map")]
		public string Mapa;

		[JsonProperty("onArrive")]
		public string AlLlegar;

		[JsonProperty("onTravel")]
		public string AlViajar;

		[JsonProperty("onComplete")]
		public string AlCompletar;

		[JsonProperty("spawn")]
		public Aparicion Aparece = new Aparicion();

		[JsonProperty("rewards")]
		public Recompensa Premios = new Recompensa();

		public bool EsEscenario => Tipo != "dialogue";

		public bool EnLaCiudad => Marcador == "city";
	}

	public class Aparicion
	{
		[JsonProperty("auto")]
		public bool Auto = true;

		[JsonProperty("afterNodes")]
		public string[] TrasNodos = new string[0];

		[JsonProperty("hideAfterNodes")]
		public string[] OcultaTrasNodos = new string[0];

		[JsonProperty("afterQuests")]
		public string[] TrasMisiones = new string[0];

		[JsonProperty("questsThisAct")]
		public int MisionesDelActo;

		[JsonProperty("unlockVar")]
		public string VarDesbloqueo;

		[JsonProperty("choice")]
		public Condicion Eleccion;
	}

	public class Recompensa
	{
		[JsonProperty("items")]
		public string[] Objetos = new string[0];

		[JsonProperty("materials")]
		public int Materiales;

		[JsonProperty("gold")]
		public int Oro;
	}

	public class Condicion
	{
		[JsonProperty("var")]
		public string Variable;

		[JsonProperty("value")]
		public int Valor = 1;
	}

	public class Dialogo
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("type")]
		public string Tipo = "normal";

		[JsonProperty("speaker")]
		public string Personaje;

		[JsonProperty("cast")]
		public string[] Reparto = new string[0];

		[JsonProperty("art")]
		public Dictionary<string, string> Arte;

		[JsonProperty("background")]
		public int Fondo;

		[JsonProperty("title")]
		public string Titulo;

		[JsonProperty("text")]
		public string Texto;

		[JsonProperty("next")]
		public string Siguiente;

		[JsonProperty("onlyIf")]
		public Condicion SoloSi;

		[JsonProperty("skipTo")]
		public string SaltarA;

		[JsonProperty("actions")]
		public List<Accion> Acciones = new List<Accion>();

		[JsonProperty("cutscene")]
		public string Cinematica;

		[JsonProperty("options")]
		public List<Opcion> Opciones = new List<Opcion>();

		[JsonProperty("hero")]
		public string Heroe;

		[JsonProperty("weight")]
		public int Peso = 1;
	}

	public class Opcion
	{
		[JsonProperty("text")]
		public string Texto;

		[JsonProperty("then")]
		public List<Accion> Entonces = new List<Accion>();
	}

	public class Accion
	{
		[JsonProperty("action")]
		public string Que;

		[JsonProperty("node")]
		public string Nodo;

		[JsonProperty("dialogue")]
		public string Dialogo;

		[JsonProperty("map")]
		public string Mapa;

		[JsonProperty("item")]
		public string Objeto;

		[JsonProperty("recipe")]
		public string Receta;

		[JsonProperty("material")]
		public string Material;

		[JsonProperty("qty")]
		public int Cantidad = 1;

		[JsonProperty("n")]
		public int N;

		[JsonProperty("var")]
		public string Variable;

		[JsonProperty("value")]
		public int Valor;
	}

	public class Tienda
	{
		[JsonProperty("replace")]
		public bool Sustituye;

		[JsonProperty("items")]
		public List<Articulo> Articulos = new List<Articulo>();
	}

	public class Articulo
	{
		[JsonProperty("id")]
		public string Id;

		[JsonProperty("qty")]
		public int Cantidad = 1;
	}

	[JsonProperty("format")]
	public string Format;

	[JsonProperty("version")]
	public int Version;

	public const int VERSION = 1;

	[JsonProperty("meta")]
	public Meta Metadatos = new Meta();

	[JsonProperty("nodes")]
	public List<Nodo> Nodos = new List<Nodo>();

	[JsonProperty("dialogues")]
	public List<Dialogo> Dialogos = new List<Dialogo>();

	[JsonProperty("shop")]
	public Tienda Comercio;

	[JsonProperty("start")]
	public Comienzo Inicio;

	[JsonProperty("intro")]
	public string Intro;

	// Las recetas que la campaña ofrece al empezar: el editor las exporta aquí
	// (raíz del .dcamp, clave "AvailableRecipeIds") y Campana las vuelca a la partida.
	[JsonProperty("AvailableRecipeIds")]
	public List<string> RecetasDisponibles = new List<string>();

	// Los objetos que la campaña ofrece al empezar: mismo esquema que las recetas
	// (raíz del .dcamp, clave "AvailableItemIds"); Campana los vuelca a partida.AvailableItemIds.
	[JsonProperty("AvailableItemIds")]
	public List<string> ObjetosDisponibles = new List<string>();

	[JsonIgnore]
	public string Carpeta;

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
			list.Add(Textos.T("nodos", Nodos?.Count ?? 0));
			Meta metadatos = Metadatos;
			if (metadatos != null && metadatos.ExigeActo2)
			{
				list.Add(Textos.T("exige_acto2"));
			}
			return string.Join(" · ", list);
		}
	}

	public Nodo Nodo_(string id)
	{
		return Nodos?.FirstOrDefault((Nodo n) => n.Id == id);
	}

	public Dialogo Dialogo_(string id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return Dialogos?.FirstOrDefault((Dialogo d) => d.Id == id);
		}
		return null;
	}

	public string RutaMapa(Nodo n)
	{
		if (n == null || string.IsNullOrEmpty(n.Mapa))
		{
			return null;
		}
		string text = Path.Combine(Carpeta ?? "", n.Mapa);
		if (!File.Exists(text))
		{
			return null;
		}
		return text;
	}

	public static Dcamp Cargar(string ruta)
	{
		Dcamp dcamp = JsonConvert.DeserializeObject<Dcamp>(File.ReadAllText(ruta));
		if (dcamp == null)
		{
			throw new Exception("el archivo está vacío");
		}
		if (dcamp.Format != "dcamp")
		{
			throw new Exception("no es un .dcamp");
		}
		dcamp.Ruta = ruta;
		dcamp.Carpeta = Path.GetDirectoryName(ruta);
		if (dcamp.Version > 1)
		{
			Bootstrap.Log($"«{Path.GetFileName(ruta)}» es de la versión {dcamp.Version} del formato y este mod " + $"entiende la {1}: lo que sea nuevo no se hará");
		}
		if (dcamp.RecetasDisponibles == null)
		{
			dcamp.RecetasDisponibles = new List<string>();
		}
		foreach (Nodo nodo in dcamp.Nodos)
		{
			if (nodo.Aparece == null)
			{
				nodo.Aparece = new Aparicion();
			}
			if (nodo.Premios == null)
			{
				nodo.Premios = new Recompensa();
			}
			if (nodo.Coords == null || nodo.Coords.Length < 2)
			{
				nodo.Coords = new float[2];
			}
			if (nodo.Aparece.TrasNodos == null)
			{
				nodo.Aparece.TrasNodos = new string[0];
			}
			if (nodo.Aparece.TrasMisiones == null)
			{
				nodo.Aparece.TrasMisiones = new string[0];
			}
		}
		return dcamp;
	}

	public static List<Dcamp> CargarTodas(string carpeta)
	{
		List<Dcamp> list = new List<Dcamp>();
		if (!Directory.Exists(carpeta))
		{
			return list;
		}
		foreach (string item in from x in Directory.GetFiles(carpeta, "*.dcamp").Concat(Directory.GetDirectories(carpeta).SelectMany((string d) => Directory.GetFiles(d, "*.dcamp")))
			orderby x
			select x)
		{
			try
			{
				list.Add(Cargar(item));
			}
			catch (Exception ex)
			{
				Bootstrap.Log("campaña ilegible " + Path.GetFileName(item) + ": " + ex.Message);
			}
		}
		return list;
	}
}
