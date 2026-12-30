using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DescentForge;

public class PanelMapas : MonoBehaviour
{
	private static PanelMapas _instancia;

	private bool _visible;

	private List<Dmap> _mapas = new List<Dmap>();

	private List<Dcamp> _campanas = new List<Dcamp>();

	private Vector2 _scroll;

	private int _elegido = -1;

	private string _aviso = "";

	private bool _verCampanas;

	private bool _verGaleria;

	private string _gTexto = "";

	private string _gIdioma = "";

	private string _gTipo = "";

	private string _gEtiqueta = "";

	private int _gHeroes;

	private int _gActo;

	private int _gOrden;

	private string _gAbierta;

	private Vector2 _gScroll;

	private EventSystem _dormido;

	private static readonly Color Tinta = Hex(856357);

	private static readonly Color TintaAlta = Hex(1317429);

	private static readonly Color TintaBaja = Hex(527128);

	private static readonly Color Oro = Hex(15918010);

	private static readonly Color OroVivo = Hex(15257482);

	private static readonly Color Linea = new Color(0.949f, 0.89f, 0.729f, 0.16f);

	private const float AltoDeReferencia = 720f;

	private const int CuerpoBase = 15;

	private static int _cuerpoDeLosEstilos;

	private static GUIStyle _titulo;

	private static GUIStyle _cuerpo;

	private static GUIStyle _boton;

	private static GUIStyle _fila;

	private static GUIStyle _filaElegida;

	private static readonly string[] IDIOMAS_GAL = new string[13]
	{
		"es", "en", "pt", "fr", "de", "it", "pl", "ru", "zh", "ko",
		"hu", "cs", "otro"
	};

	private static readonly Dictionary<string, string> NOMBRE_IDIOMA = new Dictionary<string, string>
	{
		["es"] = "Español",
		["en"] = "English",
		["pt"] = "Português",
		["fr"] = "Français",
		["de"] = "Deutsch",
		["it"] = "Italiano",
		["pl"] = "Polski",
		["ru"] = "Русский",
		["zh"] = "中文",
		["ko"] = "한국어",
		["hu"] = "Magyar",
		["cs"] = "Čeština",
		["otro"] = "…"
	};

	private static GUIStyle _plano;

	private static GUIStyle _planoTitulo;

	private static GUIStyle _planoSuave;

	private static GUIStyle _ficha;

	private static GUIStyle _campo;

	public static bool Abierto
	{
		get
		{
			if ((UnityEngine.Object)(object)_instancia != (UnityEngine.Object)null)
			{
				return _instancia._visible;
			}
			return false;
		}
	}

	private int Cuantos
	{
		get
		{
			if (!_verCampanas)
			{
				return _mapas.Count;
			}
			return _campanas.Count;
		}
	}

	private static float Escala => Mathf.Clamp((float)Screen.height / 720f, 1f, 2.2f);

	private static int CuerpoLetra => Mathf.RoundToInt(15f * Escala);

	private static Color Hex(int rgb)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f);
	}

	private static Color Con(Color c, float a)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return new Color(c.r, c.g, c.b, a);
	}

	private static Color Sobre(Color c, Color encima, float parte)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		return new Color(Mathf.Lerp(c.r, encima.r, parte), Mathf.Lerp(c.g, encima.g, parte), Mathf.Lerp(c.b, encima.b, parte));
	}

	public static void Alternar()
	{
		if (!((UnityEngine.Object)(object)_instancia == (UnityEngine.Object)null))
		{
			if (!_instancia._visible)
			{
				_instancia.Refrescar();
			}
			_instancia.Ver(!_instancia._visible);
		}
	}

	private void Awake()
	{
		_instancia = this;
	}

	private void Bloquear(bool si)
	{
		try
		{
			if (si)
			{
				if (!((UnityEngine.Object)(object)_dormido != (UnityEngine.Object)null))
				{
					_dormido = EventSystem.current;
					if ((UnityEngine.Object)(object)_dormido != (UnityEngine.Object)null)
					{
						((Behaviour)_dormido).enabled = false;
					}
				}
			}
			else if (!((UnityEngine.Object)(object)_dormido == (UnityEngine.Object)null))
			{
				((Behaviour)_dormido).enabled = true;
				_dormido = null;
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo bloquear la interfaz: " + ex.Message);
		}
	}

	private void Ver(bool v)
	{
		_visible = v;
		Bloquear(v);
	}

	private void OnDisable()
	{
		Bloquear(si: false);
	}

	public void Refrescar()
	{
		_mapas = Dmap.CargarTodos(Bootstrap.MapsFolder);
		_campanas = Dcamp.CargarTodas(Bootstrap.MapsFolder);
		if (_campanas.Count > 0 && _mapas.Count == 0)
		{
			_verCampanas = true;
		}
		_elegido = ((Cuantos <= 0) ? (-1) : 0);
		_aviso = "";
	}

	private static float E(float px)
	{
		return Mathf.Round(px * Escala);
	}

	private void Update()
	{
		if (_visible && Input.GetKeyDown((KeyCode)27))
		{
			Ver(v: false);
		}
	}

	private void OnGUI()
	{
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_047a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0497: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0879: Unknown result type (might be due to invalid IL or missing references)
		if (!_visible)
		{
			return;
		}
		RevisarEscala();
		float num = Mathf.Min(E(1000f), (float)Screen.width - E(40f));
		float num2 = Mathf.Min(E(620f), (float)Screen.height - E(40f));
		Rect val = new Rect(((float)Screen.width - num) / 2f, ((float)Screen.height - num2) / 2f, num, num2);
		Color color = GUI.color;
		GUI.color = Con(TintaBaja, 0.72f);
		GUI.DrawTexture(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), (Texture)(object)Texture2D.whiteTexture);
		GUI.color = Con(Tinta, 0.97f);
		GUI.DrawTexture(val, (Texture)(object)Texture2D.whiteTexture);
		GUI.color = Con(OroVivo, 0.85f);
		float num3 = E(2f);
		Rect[] array = new Rect[4]
		{
			new Rect(val.x, val.y, val.width, num3),
			new Rect(val.x, val.yMax - num3, val.width, num3),
			new Rect(val.x, val.y, num3, val.height),
			new Rect(val.xMax - num3, val.y, num3, val.height)
		};
		for (int i = 0; i < array.Length; i++)
		{
			GUI.DrawTexture(array[i], (Texture)(object)Texture2D.whiteTexture);
		}
		GUI.color = color;
		GUILayout.BeginArea(new Rect(val.x + E(16f), val.y + E(14f), val.width - E(32f), val.height - E(28f)));
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("<b>" + Textos.T("titulo") + "</b>", Titulo(), Array.Empty<GUILayoutOption>());
		GUILayout.FlexibleSpace();
		DibujarActualizacion();
		GUILayout.EndHorizontal();
		GUILayout.Space(E(6f));
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (GUILayout.Toggle(!_verCampanas && !_verGaleria, string.Format("{0} ({1})", Textos.T("mapas_sueltos"), _mapas.Count), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(32f)) }) && (_verCampanas || _verGaleria))
		{
			_verCampanas = (_verGaleria = false);
			_elegido = ((Cuantos <= 0) ? (-1) : 0);
		}
		if (GUILayout.Toggle(_verCampanas && !_verGaleria, string.Format("{0} ({1})", Textos.T("campanas"), _campanas.Count), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(32f)) }) && (!_verCampanas || _verGaleria))
		{
			_verCampanas = true;
			_verGaleria = false;
			_elegido = ((Cuantos <= 0) ? (-1) : 0);
		}
		string text = ((Galeria.Estado == Galeria.Situacion.Lista) ? $" ({Galeria.Lista.Count})" : "");
		if (GUILayout.Toggle(_verGaleria, Textos.T("gal_pestana") + text, Boton(), new GUILayoutOption[1] { GUILayout.Height(E(32f)) }) && !_verGaleria)
		{
			_verGaleria = true;
			_aviso = "";
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(E(4f));
		if (_verGaleria)
		{
			DibujarGaleria();
		}
		else if (Cuantos == 0)
		{
			GUILayout.Label(Textos.T("sin_mapas") + "\n" + Bootstrap.MapsFolder, Cuerpo(), Array.Empty<GUILayoutOption>());
		}
		else
		{
			_scroll = GUILayout.BeginScrollView(_scroll, new GUILayoutOption[1] { GUILayout.Height(E(360f)) });
			for (int j = 0; j < Cuantos; j++)
			{
				string text2 = ((j == _elegido) ? "▸ " : "   ");
				string text3 = (_verCampanas ? _campanas[j].NombreVisible : _mapas[j].NombreVisible);
				string text4 = (_verCampanas ? _campanas[j].Resumen : _mapas[j].Resumen);
				if (GUILayout.Button(text2 + text3 + "\n     " + text4, Fila(j == _elegido), new GUILayoutOption[1] { GUILayout.Height(E(52f)) }))
				{
					_elegido = j;
					_aviso = "";
				}
			}
			GUILayout.EndScrollView();
			if (_elegido >= 0 && _elegido < Cuantos)
			{
				string text5 = ((!_verCampanas) ? _mapas[_elegido].Metadatos?.Descripcion : _campanas[_elegido].Metadatos?.Descripcion);
				if (!string.IsNullOrEmpty(text5))
				{
					GUILayout.Space(E(4f));
					GUILayout.Label(text5, Plano(), Array.Empty<GUILayoutOption>());
				}
			}
		}
		GUILayout.FlexibleSpace();
		if (!string.IsNullOrEmpty(_aviso))
		{
			GUILayout.Label(_aviso, Plano(), Array.Empty<GUILayoutOption>());
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (_verGaleria)
		{
			if (GUILayout.Button(Textos.T("gal_subir"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				Application.OpenURL("https://xeyz15.github.io/descentforge/escenarios.html#subir");
			}
			if (GUILayout.Button(Textos.T("gal_web"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				Application.OpenURL("https://xeyz15.github.io/descentforge/escenarios.html" + ((_gAbierta != null) ? ("#" + _gAbierta) : ""));
			}
			if (GUILayout.Button(Textos.T("cerrar"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				Ver(v: false);
			}
		}
		else
		{
			if (GUILayout.Button(Textos.T("jugar"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }) && _elegido >= 0)
			{
				if (_verCampanas)
				{
					AbrirCampana(_campanas[_elegido]);
				}
				else
				{
					Jugar(_mapas[_elegido]);
				}
			}
			if (GUILayout.Button(Textos.T("actualizar"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				Refrescar();
			}
			if (GUILayout.Button(Textos.T("carpeta"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				AbrirCarpeta();
			}
			if (GUILayout.Button(Textos.T("cerrar"), Boton(), new GUILayoutOption[1] { GUILayout.Height(E(34f)) }))
			{
				Ver(v: false);
			}
		}
		GUILayout.EndHorizontal();
		GUILayout.EndArea();
		if (Event.current != null && Event.current.isMouse && !val.Contains(Event.current.mousePosition))
		{
			Event.current.Use();
		}
	}

	private static void RevisarEscala()
	{
		if (CuerpoLetra != _cuerpoDeLosEstilos)
		{
			_cuerpoDeLosEstilos = CuerpoLetra;
			_titulo = (_cuerpo = (_boton = (_fila = (_filaElegida = null))));
			_plano = (_planoTitulo = (_planoSuave = (_ficha = (_campo = null))));
		}
	}

	private static GUIStyle Titulo()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected Obj, but got Unknown
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		if (_titulo != null)
		{
			return _titulo;
		}
		_titulo = new GUIStyle(GUI.skin.label)
		{
			fontSize = Mathf.RoundToInt((float)CuerpoLetra * 1.35f),
			richText = true
		};
		_titulo.normal.textColor = OroVivo;
		return _titulo;
	}

	private static GUIStyle Cuerpo()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		if (_cuerpo != null)
		{
			return _cuerpo;
		}
		_cuerpo = new GUIStyle(GUI.skin.label)
		{
			fontSize = CuerpoLetra,
			richText = true,
			wordWrap = true
		};
		_cuerpo.normal.textColor = Oro;
		return _cuerpo;
	}

	private static Texture2D Parche(Color fondo, Color filo)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(8, 8, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			filterMode = (FilterMode)0,
			wrapMode = (TextureWrapMode)1
		};
		for (int i = 0; i < 8; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				val.SetPixel(j, i, (j == 0 || i == 0 || j == 7 || i == 7) ? filo : fondo);
			}
		}
		val.Apply();
		return val;
	}

	private static GUIStyle Boton()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected Obj, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected Obj, but got Unknown
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		if (_boton != null)
		{
			return _boton;
		}
		_boton = new GUIStyle(GUI.skin.button)
		{
			border = new RectOffset(1, 1, 1, 1),
			fontSize = CuerpoLetra,
			fixedHeight = 0f
		};
		Vestir(_boton, TintaAlta, Sobre(TintaAlta, Oro, 0.07f));
		return _boton;
	}

	private static GUIStyle Fila(bool elegida)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected Obj, but got Unknown
		//IL_0069: Expected Obj, but got Unknown
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		if (elegida && _filaElegida != null)
		{
			return _filaElegida;
		}
		if (!elegida && _fila != null)
		{
			return _fila;
		}
		GUIStyle val = new GUIStyle(Boton())
		{
			alignment = (TextAnchor)3,
			padding = new RectOffset((int)E(10f), (int)E(10f), (int)E(6f), (int)E(6f))
		};
		if (elegida)
		{
			Vestir(val, Sobre(TintaAlta, Oro, 0.12f), Sobre(TintaAlta, Oro, 0.18f), OroVivo);
			_filaElegida = val;
		}
		else
		{
			_fila = val;
		}
		return val;
	}

	private static void Vestir(GUIStyle e, Color fondo, Color encima, Color letra = default(Color))
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		if (letra == default(Color))
		{
			letra = Oro;
		}
		GUIStyleState normal = e.normal;
		Texture2D background = (e.focused.background = Parche(fondo, Linea));
		normal.background = background;
		e.hover.background = Parche(encima, Con(Oro, 0.3f));
		GUIStyleState active = e.active;
		GUIStyleState onNormal = e.onNormal;
		GUIStyleState onHover = e.onHover;
		GUIStyleState onActive = e.onActive;
		Texture2D val2 = (e.onFocused.background = Parche(Oro, Oro));
		Texture2D val4 = (onActive.background = val2);
		Texture2D val6 = (onHover.background = val4);
		background = (onNormal.background = val6);
		active.background = background;
		GUIStyleState normal2 = e.normal;
		Color textColor = (e.focused.textColor = letra);
		normal2.textColor = textColor;
		e.hover.textColor = OroVivo;
		GUIStyleState active2 = e.active;
		GUIStyleState onNormal2 = e.onNormal;
		GUIStyleState onHover2 = e.onHover;
		GUIStyleState onActive2 = e.onActive;
		Color val10 = (e.onFocused.textColor = Tinta);
		Color val11 = (onActive2.textColor = val10);
		Color val13 = (onHover2.textColor = val11);
		textColor = (onNormal2.textColor = val13);
		active2.textColor = textColor;
	}

	private void DibujarActualizacion()
	{
		GUILayoutOption val = GUILayout.Height(E(30f));
		switch (Actualizador.Estado)
		{
		case Actualizador.Situacion.SinMirar:
		case Actualizador.Situacion.AlDia:
		case Actualizador.Situacion.Error:
			if (Actualizador.Estado == Actualizador.Situacion.AlDia)
			{
				GUILayout.Label(Textos.T("act_al_dia", Bootstrap.Version), Cuerpo(), Array.Empty<GUILayoutOption>());
			}
			else if (Actualizador.Estado == Actualizador.Situacion.Error)
			{
				GUILayout.Label(Textos.T(Actualizador.FalloAlInstalar ? "act_error_instalar" : "act_error", Actualizador.Fallo ?? "?"), Plano(), new GUILayoutOption[1] { GUILayout.MaxWidth(E(420f)) });
			}
			if (GUILayout.Button(Textos.T("act_buscar"), Boton(), new GUILayoutOption[1] { val }))
			{
				((MonoBehaviour)this).StartCoroutine(Actualizador.Mirar());
			}
			break;
		case Actualizador.Situacion.Mirando:
			GUILayout.Label(Textos.T("act_mirando"), Cuerpo(), Array.Empty<GUILayoutOption>());
			break;
		case Actualizador.Situacion.HayNueva:
			GUILayout.Label(Textos.T("act_hay", Actualizador.Nueva, Bootstrap.Version), Cuerpo(), Array.Empty<GUILayoutOption>());
			if (GUILayout.Button(Textos.T("act_notas"), Boton(), new GUILayoutOption[1] { val }))
			{
				Application.OpenURL("https://github.com/Xeyz15/descentforge/releases/tag/v" + Actualizador.Nueva);
			}
			if (GUILayout.Button(Textos.T("act_instalar", Actualizador.Nueva), Boton(), new GUILayoutOption[1] { val }))
			{
				((MonoBehaviour)this).StartCoroutine(Actualizador.Instalar());
			}
			break;
		case Actualizador.Situacion.Instalando:
			GUILayout.Label(Textos.T("act_instalando", Actualizador.Nueva), Cuerpo(), Array.Empty<GUILayoutOption>());
			break;
		case Actualizador.Situacion.Instalada:
			GUILayout.Label(Textos.T("act_hecho", Actualizador.Nueva) + ((Actualizador.NotaLanzador != null) ? ("  " + Actualizador.NotaLanzador) : ""), Cuerpo(), new GUILayoutOption[1] { GUILayout.MaxWidth(E(560f)) });
			if (GUILayout.Button(Textos.T("act_salir"), Boton(), new GUILayoutOption[1] { val }))
			{
				Application.Quit();
			}
			break;
		}
	}

	private void DibujarGaleria()
	{
		//IL_0487: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		switch (Galeria.Estado)
		{
		case Galeria.Situacion.SinBuscar:
			GUILayout.Label(Textos.T("gal_intro"), Cuerpo(), Array.Empty<GUILayoutOption>());
			GUILayout.Space(E(8f));
			if (GUILayout.Button(Textos.T("gal_buscar_btn"), Boton(), new GUILayoutOption[2]
			{
				GUILayout.Height(E(34f)),
				GUILayout.Width(E(260f))
			}))
			{
				((MonoBehaviour)this).StartCoroutine(Galeria.Buscar());
			}
			return;
		case Galeria.Situacion.Buscando:
			GUILayout.Label(Textos.T("gal_cargando"), Cuerpo(), Array.Empty<GUILayoutOption>());
			return;
		case Galeria.Situacion.Error:
			GUILayout.Label(Textos.T("gal_error", Galeria.Fallo ?? "?"), Plano(), Array.Empty<GUILayoutOption>());
			if (GUILayout.Button(Textos.T("gal_reintentar"), Boton(), new GUILayoutOption[2]
			{
				GUILayout.Height(E(34f)),
				GUILayout.Width(E(200f))
			}))
			{
				((MonoBehaviour)this).StartCoroutine(Galeria.Buscar());
			}
			return;
		}
		if (Galeria.Lista.Count == 0)
		{
			GUILayout.Label(Textos.T("gal_vacia"), Cuerpo(), Array.Empty<GUILayoutOption>());
			return;
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label(Textos.T("gal_buscar"), Cuerpo(), new GUILayoutOption[1] { GUILayout.Width(E(70f)) });
		_gTexto = GUILayout.TextField(_gTexto ?? "", 60, Campo(), new GUILayoutOption[1] { GUILayout.Height(E(28f)) });
		if (GUILayout.Button(Textos.T("gal_recargar"), Boton(), new GUILayoutOption[2]
		{
			GUILayout.Height(E(28f)),
			GUILayout.Width(E(170f))
		}))
		{
			((MonoBehaviour)this).StartCoroutine(Galeria.Buscar());
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		List<string> list = new List<string> { "" };
		list.AddRange(IDIOMAS_GAL.Where((string k) => Galeria.Lista.Any((Galeria.Entrada e) => e.Idioma == k)));
		_gIdioma = Rueda(_gIdioma, list, (string k) => (!(k == "")) ? NombreIdioma(k) : Textos.T("gal_todos_idiomas"));
		_gTipo = Rueda(_gTipo, new List<string> { "", "escenario", "campana" }, (string k) => (!(k == "")) ? Textos.T((k == "campana") ? "gal_campana" : "gal_escenario") : Textos.T("gal_todos_tipos"));
		_gHeroes = Rueda(_gHeroes, new List<int> { 0, 2, 3, 4 }, (int n) => (n != 0) ? Textos.T("gal_para_n", n) : Textos.T("gal_cualquier_grupo"));
		_gActo = Rueda(_gActo, new List<int> { 0, 1, 2 }, (int n) => (n != 0) ? Textos.T((n == 1) ? "gal_solo_base" : "gal_acto2") : Textos.T("gal_cualquier_caja"));
		List<string> list2 = new List<string> { "" };
		list2.AddRange(Galeria.Lista.SelectMany((Galeria.Entrada e) => e.Etiquetas ?? new List<string>()).Distinct());
		if (list2.Count > 1)
		{
			_gEtiqueta = Rueda(_gEtiqueta, list2, (string k) => (!(k == "")) ? Etiqueta(k) : Textos.T("gal_cualquier_estilo"));
		}
		_gOrden = Rueda(_gOrden, new List<int> { 0, 1 }, (int n) => Textos.T((n == 0) ? "gal_recientes" : "gal_por_titulo"));
		GUILayout.EndHorizontal();
		GUILayout.Space(E(4f));
		List<Galeria.Entrada> list3 = Filtrados();
		_gScroll = GUILayout.BeginScrollView(_gScroll, new GUILayoutOption[1] { GUILayout.Height(E(300f)) });
		if (list3.Count == 0)
		{
			GUILayout.Label(Textos.T("gal_nada"), Cuerpo(), Array.Empty<GUILayoutOption>());
		}
		foreach (Galeria.Entrada item in list3)
		{
			Tarjeta(item);
		}
		GUILayout.EndScrollView();
	}

	private List<Galeria.Entrada> Filtrados()
	{
		string q = (_gTexto ?? "").Trim().ToLowerInvariant();
		IEnumerable<Galeria.Entrada> source = Galeria.Lista.Where((Galeria.Entrada e) =>
		{
			Galeria.Ficha datos = e.Datos;
			if (_gIdioma != "" && e.Idioma != _gIdioma)
			{
				return false;
			}
			if (_gTipo != "" && e.Tipo != _gTipo)
			{
				return false;
			}
			if (_gActo != 0 && datos.Acto != _gActo)
			{
				return false;
			}
			if (_gEtiqueta != "" && !(e.Etiquetas ?? new List<string>()).Contains(_gEtiqueta))
			{
				return false;
			}
			if (_gHeroes != 0 && datos.Heroes != null && datos.Heroes.Length == 2 && (datos.Heroes[0] > _gHeroes || datos.Heroes[1] < _gHeroes))
			{
				return false;
			}
			return (q.Length <= 0 || (e.Titulo + " " + e.Autor + " " + e.Descripcion).ToLowerInvariant().Contains(q)) ? true : false;
		});
		return ((_gOrden == 1) ? source.OrderBy((Galeria.Entrada e) => e.Titulo, StringComparer.CurrentCultureIgnoreCase) : source.OrderByDescending((Galeria.Entrada e) => e.Creado)).ToList();
	}

	private void Tarjeta(Galeria.Entrada e)
	{
		Galeria.Ficha datos = e.Datos;
		bool flag = _gAbierta == e.Id;
		GUILayout.BeginHorizontal(Ficha(), Array.Empty<GUILayoutOption>());
		Miniatura(datos.Silueta);
		GUILayout.Space(E(10f));
		GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
		GUILayout.Label(e.Titulo ?? "", PlanoTitulo(), Array.Empty<GUILayoutOption>());
		GUILayout.Label(Textos.T("gal_de", e.Autor ?? ""), PlanoSuave(), Array.Empty<GUILayoutOption>());
		List<string> list = new List<string>();
		list.Add(e.EsCampana ? (Textos.T("gal_campana") + " · " + Textos.T("gal_n_escenarios", datos.Escenarios)) : Textos.T("gal_escenario"));
		List<string> list2 = list;
		if (datos.Heroes != null && datos.Heroes.Length == 2)
		{
			list2.Add(Textos.T("gal_heroes", (datos.Heroes[0] == datos.Heroes[1]) ? datos.Heroes[0].ToString() : $"{datos.Heroes[0]}–{datos.Heroes[1]}"));
		}
		list2.Add(NombreIdioma(e.Idioma));
		if (e.Duracion > 0)
		{
			list2.Add(Textos.T("gal_min", (e.Duracion >= 180) ? "180+" : e.Duracion.ToString()));
		}
		list2.Add(Textos.T((datos.Acto == 2) ? "gal_caja_acto2" : "gal_caja_base"));
		foreach (string item in e.Etiquetas ?? new List<string>())
		{
			list2.Add(Etiqueta(item));
		}
		GUILayout.Label(string.Join("  ·  ", list2), PlanoSuave(), Array.Empty<GUILayoutOption>());
		string text = e.Descripcion ?? "";
		if (!flag && text.Length > 230)
		{
			text = text.Substring(0, 220).TrimEnd() + "…";
		}
		GUILayout.Label(text, Plano(), Array.Empty<GUILayoutOption>());
		if (datos.Acto == 2 && !Galeria.TieneActo2)
		{
			GUILayout.Label("⚠ " + Textos.T("gal_sin_acto2"), Cuerpo(), Array.Empty<GUILayoutOption>());
		}
		if (Galeria.PideModMasNuevo(e))
		{
			GUILayout.Label("⚠ " + Textos.T("gal_mod_viejo", datos.Mod), Cuerpo(), Array.Empty<GUILayoutOption>());
		}
		if (flag)
		{
			FichaAbierta(e);
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		Galeria.Tengo tengo = Galeria.Que(e);
		bool flag2 = Galeria.Bajando.Contains(e.Id);
		string text2 = (flag2 ? Textos.T("gal_bajando") : (tengo switch
		{
			Galeria.Tengo.Anticuado => Textos.T("gal_actualizar"), 
			Galeria.Tengo.AlDia => Textos.T("gal_tengo"), 
			_ => Textos.T("gal_bajar"), 
		}));
		bool enabled = GUI.enabled;
		GUI.enabled = enabled && !flag2 && tengo != Galeria.Tengo.AlDia;
		if (GUILayout.Button(text2, Boton(), new GUILayoutOption[2]
		{
			GUILayout.Height(E(30f)),
			GUILayout.Width(E(170f))
		}))
		{
			((MonoBehaviour)this).StartCoroutine(Galeria.Bajar(e, (string fallo) =>
			{
				if (fallo != null)
				{
					_aviso = Textos.T("gal_no_bajado", e.Titulo, fallo);
				}
				else
				{
					bool verCampanas = _verCampanas;
					Refrescar();
					_verCampanas = verCampanas;
					_elegido = ((Cuantos <= 0) ? (-1) : 0);
					_aviso = Textos.T("gal_bajado", e.Titulo, Textos.T(e.EsCampana ? "campanas" : "mapas_sueltos"));
				}
			}));
		}
		GUI.enabled = enabled;
		if (GUILayout.Button(Textos.T(flag ? "gal_cerrar_ficha" : "gal_ver_ficha"), Boton(), new GUILayoutOption[2]
		{
			GUILayout.Height(E(30f)),
			GUILayout.Width(E(150f))
		}))
		{
			_gAbierta = (flag ? null : e.Id);
		}
		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();
		GUILayout.EndVertical();
		GUILayout.EndHorizontal();
		GUILayout.Space(E(6f));
	}

	private static void FichaAbierta(Galeria.Entrada e)
	{
		Galeria.Ficha datos = e.Datos;
		List<(string, string)> lineas = new List<(string, string)>();
		if (e.EsCampana)
		{
			Dato("gal_destinos", datos.Destinos);
			Dato("gal_dialogos", datos.Dialogos);
			Dato("gal_enemigos", datos.Enemigos);
			if (datos.InventarioInicial)
			{
				Dato("gal_inventario", Textos.T("gal_si"));
			}
		}
		else
		{
			string text;
			if (datos.Dificultad == "easy")
			{
				text = "gal_facil";
			}
			else if (datos.Dificultad == "normal")
			{
				text = "gal_normal";
			}
			else if (datos.Dificultad == "hard")
			{
				text = "gal_dificil";
			}
			else
			{
				text = ((datos.Dificultad == "warfare") ? "gal_guerra" : null);
			}
			Dato("gal_dificultad", (text != null) ? Textos.T(text) : datos.Dificultad);
			Dato("gal_losetas", datos.Losetas + ((datos.Pisos > 1) ? (" · " + Textos.T("gal_pisos", datos.Pisos)) : ""));
			if (datos.Salas > 1)
			{
				Dato("gal_salas", datos.Salas);
			}
			if (datos.Mesa != null && datos.Mesa.Length == 2)
			{
				Dato("gal_mesa", Textos.T("gal_casillas", datos.Mesa[0], datos.Mesa[1]));
			}
			Dato("gal_enemigos", datos.Enemigos);
			Dato("gal_objetos", datos.Objetos);
			Dato("gal_objetivos", (datos.Objetivos?.Count ?? 0) + ((datos.Opcionales > 0) ? (" + " + Textos.T("gal_opcionales", datos.Opcionales)) : ""));
			Dato("gal_disparadores", datos.Disparadores);
			if (datos.Musica)
			{
				Dato("gal_musica", Textos.T("gal_si"));
			}
		}
		if (datos.MonstruosPropios > 0)
		{
			Dato("gal_propios", datos.MonstruosPropios);
		}
		Dato("gal_mod", "≥ " + (string.IsNullOrEmpty(datos.Mod) ? "0.1.6" : datos.Mod));
		Dato("gal_probado", (e.Probado > 0) ? Textos.T("gal_probado_con", e.Probado) : Textos.T("gal_probado_no"));
		Dato("gal_version", e.Version);
		Dato("gal_publicado", Fecha(e.Creado));
		if (e.Actualizado - e.Creado > 3600)
		{
			Dato("gal_actualizado", Fecha(e.Actualizado));
		}
		Dato("gal_por", "@" + e.Usuario);
		GUILayout.Space(E(4f));
		foreach (var (text2, text3) in lineas)
		{
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label(text2, PlanoSuave(), new GUILayoutOption[1] { GUILayout.Width(E(170f)) });
			GUILayout.Label(text3, Plano(), Array.Empty<GUILayoutOption>());
			GUILayout.EndHorizontal();
		}
		if (!string.IsNullOrEmpty(e.Notas))
		{
			GUILayout.Space(E(4f));
			GUILayout.Label(Textos.T("gal_notas"), PlanoSuave(), Array.Empty<GUILayoutOption>());
			GUILayout.Label(e.Notas, Plano(), Array.Empty<GUILayoutOption>());
		}
		GUILayout.Space(E(4f));
		void Dato(string clave, object valor)
		{
			string text4 = valor?.ToString();
			if (!string.IsNullOrEmpty(text4))
			{
				lineas.Add((Textos.T(clave), text4));
			}
		}
	}

	private static string Fecha(long segundos)
	{
		try
		{
			return DateTimeOffset.FromUnixTimeSeconds(segundos).LocalDateTime.ToString("yyyy-MM-dd");
		}
		catch
		{
			return "";
		}
	}

	private static string NombreIdioma(string k)
	{
		string text;
		if (k == null || !NOMBRE_IDIOMA.TryGetValue(k, out var value))
		{
			text = k;
			if (text == null)
			{
				return "";
			}
		}
		else
		{
			text = value;
		}
		return text;
	}

	private static string Etiqueta(string k)
	{
		string text = Textos.T("etq_" + k);
		if (!(text == "etq_" + k))
		{
			return text;
		}
		return k;
	}

	private T Rueda<T>(T actual, List<T> opciones, Func<T, string> rotulo)
	{
		int num = Math.Max(0, opciones.IndexOf(actual));
		if (GUILayout.Button(rotulo(opciones[num]) + " ▾", Boton(), new GUILayoutOption[1] { GUILayout.Height(E(28f)) }))
		{
			return opciones[(num + 1) % opciones.Count];
		}
		return opciones[num];
	}

	private static void Miniatura(List<int[]> silueta)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Invalid comparison between Unknown and I4
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = GUILayoutUtility.GetRect(E(150f), E(102f), new GUILayoutOption[2]
		{
			GUILayout.Width(E(150f)),
			GUILayout.Height(E(102f))
		});
		if ((int)Event.current.type != 7)
		{
			return;
		}
		Color color = GUI.color;
		GUI.color = Con(TintaBaja, 0.9f);
		GUI.DrawTexture(rect, (Texture)(object)Texture2D.whiteTexture);
		if (silueta != null && silueta.Count > 0)
		{
			int num = 0;
			int num2 = 0;
			foreach (int[] siluetum in silueta)
			{
				if (siluetum.Length >= 2)
				{
					num = Math.Max(num, siluetum[0]);
					num2 = Math.Max(num2, siluetum[1]);
				}
			}
			float num3 = Mathf.Max(2f, Mathf.Floor(Mathf.Min((rect.width - 10f) / (float)(num + 1), (rect.height - 10f) / (float)(num2 + 1))));
			float num4 = rect.x + Mathf.Round((rect.width - (float)(num + 1) * num3) / 2f);
			float num5 = rect.y + Mathf.Round((rect.height - (float)(num2 + 1) * num3) / 2f);
			float num6 = ((num3 > 3f) ? 1f : 0f);
			foreach (int[] item in from c in silueta
				where c.Length >= 5
				orderby c[2], c[3] descending
				select c)
			{
				Color color2 = ((item[3] == 0) ? Con(Math.Min(2, Math.Max(0, item[2])) switch
				{
					1 => new Color(226f / 255f, 205f / 255f, 160f / 255f), 
					0 => new Color(201f / 255f, 178f / 255f, 138f / 255f), 
					_ => new Color(244f / 255f, 232f / 255f, 200f / 255f), 
				}, (item[4] != 0) ? 0.42f : 1f) : new Color(74f / 255f, 130f / 255f, 2f / 3f, (item[4] != 0) ? 0.45f : 0.8f));
				GUI.color = color2;
				GUI.DrawTexture(new Rect(num4 + (float)item[0] * num3, num5 + (float)item[1] * num3, num3 - num6, num3 - num6), (Texture)(object)Texture2D.whiteTexture);
			}
		}
		GUI.color = color;
	}

	private static GUIStyle Plano()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		if (_plano != null)
		{
			return _plano;
		}
		_plano = new GUIStyle(Cuerpo())
		{
			richText = false
		};
		return _plano;
	}

	private static GUIStyle PlanoTitulo()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		if (_planoTitulo != null)
		{
			return _planoTitulo;
		}
		_planoTitulo = new GUIStyle(Plano())
		{
			fontSize = Mathf.RoundToInt((float)CuerpoLetra * 1.2f),
			fontStyle = (FontStyle)1
		};
		_planoTitulo.normal.textColor = OroVivo;
		return _planoTitulo;
	}

	private static GUIStyle PlanoSuave()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected Obj, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		if (_planoSuave != null)
		{
			return _planoSuave;
		}
		_planoSuave = new GUIStyle(Plano())
		{
			fontSize = Mathf.RoundToInt((float)CuerpoLetra * 0.9f)
		};
		_planoSuave.normal.textColor = Con(Oro, 0.7f);
		return _planoSuave;
	}

	private static GUIStyle Ficha()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected Obj, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Expected Obj, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		//IL_0080: Expected Obj, but got Unknown
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		if (_ficha != null)
		{
			return _ficha;
		}
		_ficha = new GUIStyle(GUI.skin.box)
		{
			border = new RectOffset(1, 1, 1, 1),
			padding = new RectOffset((int)E(10f), (int)E(10f), (int)E(10f), (int)E(10f)),
			margin = new RectOffset(0, (int)E(8f), 0, 0)
		};
		_ficha.normal.background = Parche(TintaAlta, Linea);
		return _ficha;
	}

	private static GUIStyle Campo()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Expected Obj, but got Unknown
		//IL_0042: Expected Obj, but got Unknown
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		if (_campo != null)
		{
			return _campo;
		}
		_campo = new GUIStyle(GUI.skin.textField)
		{
			fontSize = CuerpoLetra,
			richText = false,
			border = new RectOffset(1, 1, 1, 1)
		};
		GUIStyleState normal = _campo.normal;
		GUIStyleState focused = _campo.focused;
		Texture2D val = (_campo.hover.background = Parche(TintaAlta, Con(Oro, 0.3f)));
		Texture2D background = (focused.background = val);
		normal.background = background;
		GUIStyleState normal2 = _campo.normal;
		GUIStyleState focused2 = _campo.focused;
		Color val4 = (_campo.hover.textColor = Oro);
		Color textColor = (focused2.textColor = val4);
		normal2.textColor = textColor;
		return _campo;
	}

	private void Jugar(Dmap m)
	{
		Bootstrap.Log("«Jugar» pulsado en " + m.NombreVisible + " (" + m.Ruta + ")");
		try
		{
			string text = Encuentro.Lanzar(m, (MonoBehaviour)(object)this);
			if (text == null)
			{
				Ver(v: false);
				return;
			}
			_aviso = Textos.T("no_arranca", text);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("fallo al lanzar el encuentro: " + ex);
			_aviso = Textos.T("fallo", ex.Message);
		}
		Bootstrap.Log("aviso al jugador: " + _aviso);
	}

	private void AbrirCampana(Dcamp c)
	{
		Bootstrap.Log("«Jugar» pulsado en la campaña " + c.NombreVisible + " (" + c.Ruta + ")");
		try
		{
			string text = Campana.EmpezarPartida(c, (MonoBehaviour)(object)this);
			if (text == null)
			{
				Ver(v: false);
				return;
			}
			_aviso = Textos.T("no_arranca", text);
		}
		catch (Exception ex)
		{
			Bootstrap.Log("fallo al abrir la campaña: " + ex);
			_aviso = Textos.T("fallo", ex.Message);
		}
	}

	private static string SinPisar(string destino)
	{
		if (!File.Exists(destino) && !Directory.Exists(destino))
		{
			return destino;
		}
		string path = Path.GetDirectoryName(destino) ?? "";
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(destino);
		string extension = Path.GetExtension(destino);
		for (int i = 2; i < 1000; i++)
		{
			string text = Path.Combine(path, $"{fileNameWithoutExtension} ({i}){extension}");
			if (!File.Exists(text) && !Directory.Exists(text))
			{
				return text;
			}
		}
		throw new IOException("ya hay mil copias de " + fileNameWithoutExtension);
	}

	private void AbrirCarpeta()
	{
		try
		{
			Directory.CreateDirectory(Bootstrap.MapsFolder);
			Process.Start(Bootstrap.MapsFolder);
		}
		catch
		{
			_aviso = Textos.T("no_carpeta", Bootstrap.MapsFolder);
		}
	}

	static PanelMapas()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
	}
}
