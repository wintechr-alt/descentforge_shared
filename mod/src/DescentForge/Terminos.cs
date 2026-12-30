using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace DescentForge;

public static class Terminos
{
	private const string PREFIJO = "DESCENTFORGE_";

	private static object _fuente;

	private static Type _tLSD;

	private static Type _tTD;

	private static MethodInfo _addTerm;

	private static MethodInfo _updateDict;

	private static FieldInfo _languagesDeTerm;

	private static FieldInfo _flagsDeTerm;

	private static FieldInfo _mLanguages;

	private static FieldInfo _mTerms;

	private static FieldInfo _sources;

	private static bool _listo;

	private static bool _fallido;

	private static readonly Dictionary<string, string> _textos = new Dictionary<string, string>();

	private static string _firma;

	private static readonly Dictionary<string, Dictionary<string, string>> _porIdioma = new Dictionary<string, Dictionary<string, string>>();

	private static bool Preparar()
	{
		if (_listo)
		{
			return true;
		}
		if (_fallido)
		{
			return false;
		}
		try
		{
			Assembly assembly = typeof(FFGLocalization).Assembly;
			Type type = assembly.GetType("I2.Loc.LocalizationManager");
			_tLSD = assembly.GetType("I2.Loc.LanguageSourceData");
			_tTD = assembly.GetType("I2.Loc.TermData");
			if (type == null || _tLSD == null || _tTD == null)
			{
				throw new Exception("no encuentro las clases de I2.Loc");
			}
			_sources = type.GetField("Sources", BindingFlags.Static | BindingFlags.Public);
			if (_sources == null)
			{
				throw new Exception("no encuentro LocalizationManager.Sources");
			}
			_addTerm = _tLSD.GetMethod("AddTerm", new Type[1] { typeof(string) });
			_updateDict = _tLSD.GetMethod("UpdateDictionary", new Type[1] { typeof(bool) });
			_mLanguages = _tLSD.GetField("mLanguages", BindingFlags.Instance | BindingFlags.Public);
			_mTerms = _tLSD.GetField("mTerms", BindingFlags.Instance | BindingFlags.Public);
			_languagesDeTerm = _tTD.GetField("Languages", BindingFlags.Instance | BindingFlags.Public);
			_flagsDeTerm = _tTD.GetField("Flags", BindingFlags.Instance | BindingFlags.Public);
			if (_addTerm == null || _languagesDeTerm == null || _mLanguages == null)
			{
				throw new Exception("la API de I2.Loc no es la esperada");
			}
			if (!ElegirFuente())
			{
				throw new Exception("no hay ninguna fuente de idiomas cargada");
			}
			_listo = true;
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo registrar textos propios: " + ex.Message);
			_fallido = true;
			return false;
		}
	}

	private static IEnumerable<object> Fuentes()
	{
		if (!(_sources?.GetValue(null) is IEnumerable enumerable))
		{
			yield break;
		}
		foreach (object item in enumerable)
		{
			if (item != null)
			{
				yield return item;
			}
		}
	}

	private static int Idiomas(object fuente)
	{
		return (_mLanguages.GetValue(fuente) as ICollection)?.Count ?? 0;
	}

	private static int Terminos_(object fuente)
	{
		return (_mTerms?.GetValue(fuente) as ICollection)?.Count ?? 0;
	}

	private static bool ElegirFuente()
	{
		object obj = null;
		object obj2 = null;
		int num = -1;
		int num2 = -1;
		foreach (object item in Fuentes())
		{
			int num3 = Terminos_(item);
			if (num3 > num2)
			{
				num2 = num3;
				obj2 = item;
			}
			if (TieneElIdiomaEnCurso(item) && num3 > num)
			{
				num = num3;
				obj = item;
			}
		}
		object obj3 = obj ?? obj2;
		if (obj3 == null)
		{
			return false;
		}
		if (obj3 != _fuente)
		{
			_fuente = obj3;
			Bootstrap.Log($"localización: fuente con {Terminos_(obj3)} términos y " + $"{Idiomas(obj3)} idiomas" + ((obj == null) ? " (ninguna conoce el idioma en curso)" : ""));
		}
		return true;
	}

	private static bool TieneElIdiomaEnCurso(object fuente)
	{
		string idioma = Textos.Idioma;
		if (!(_mLanguages.GetValue(fuente) is IEnumerable enumerable))
		{
			return false;
		}
		foreach (object item in enumerable)
		{
			if (item != null)
			{
				string text = (item.GetType().GetField("Code", BindingFlags.Instance | BindingFlags.Public)?.GetValue(item) as string)?.ToLowerInvariant();
				if (!string.IsNullOrEmpty(text) && (text == idioma || text.StartsWith(idioma) || idioma.StartsWith(text)))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static string Clave(string idPropio, string texto)
	{
		if (string.IsNullOrEmpty(texto))
		{
			return null;
		}
		string text = "DESCENTFORGE_" + Limpiar(idPropio);
		_textos[text] = texto;
		if (!Preparar())
		{
			return texto;
		}
		if (!Escribir(text, texto))
		{
			return texto;
		}
		return text;
	}

	private static bool Escribir(string clave, string texto)
	{
		try
		{
			object obj = _addTerm.Invoke(_fuente, new object[1] { clave });
			int num = Math.Max(1, Idiomas(_fuente));
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = texto;
			}
			_languagesDeTerm.SetValue(obj, array);
			_flagsDeTerm?.SetValue(obj, new byte[num]);
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo registrar «" + clave + "»: " + ex.Message);
			return false;
		}
	}

	public static bool Reponer(string clave, string texto)
	{
		if (string.IsNullOrEmpty(clave) || string.IsNullOrEmpty(texto))
		{
			return false;
		}
		try
		{
			string text = FFGLocalization.Get(clave);
			if (!string.IsNullOrEmpty(text) && text != clave)
			{
				return false;
			}
		}
		catch
		{
		}
		if (!Preparar())
		{
			return false;
		}
		if (!Escribir(clave, texto))
		{
			return false;
		}
		Confirmar();
		Bootstrap.Log("repuesto el texto de «" + clave + "», que venía en crudo");
		return true;
	}

	public static bool ReponerPorIdioma(string clave, string es, string en)
	{
		Dictionary<string, string> por = new Dictionary<string, string>
		{
			["es"] = es,
			[""] = en
		};
		return ReponerEnSusIdiomas(clave, por);
	}

	public static bool ReponerEnSusIdiomas(string clave, Dictionary<string, string> por)
	{
		if (string.IsNullOrEmpty(clave) || por == null || por.Count == 0)
		{
			return false;
		}
		if (!por.Values.Any((string v) => !string.IsNullOrEmpty(v)))
		{
			return false;
		}
		try
		{
			string text = FFGLocalization.Get(clave);
			if (!string.IsNullOrEmpty(text) && text != clave)
			{
				return false;
			}
		}
		catch
		{
		}
		if (!Preparar())
		{
			return false;
		}
		if (!EscribirEnSusIdiomas(clave, por))
		{
			return false;
		}
		_porIdioma[clave] = por;
		return true;
	}

	private static bool EscribirEnSusIdiomas(string clave, Dictionary<string, string> por)
	{
		try
		{
			object obj = _addTerm.Invoke(_fuente, new object[1] { clave });
			List<string> list = CodigosDeIdioma();
			int num = Math.Max(1, list.Count);
			por.TryGetValue("", out var value);
			if (string.IsNullOrEmpty(value))
			{
				value = (por.TryGetValue("en", out var value2) ? value2 : por.Values.FirstOrDefault((string v) => !string.IsNullOrEmpty(v)));
			}
			string[] array = new string[num];
			for (int num2 = 0; num2 < num; num2++)
			{
				string text = ((num2 < list.Count) ? (list[num2] ?? "") : "");
				string text2 = null;
				foreach (KeyValuePair<string, string> item in por)
				{
					if (!string.IsNullOrEmpty(item.Key) && !string.IsNullOrEmpty(item.Value) && (text == item.Key || text.StartsWith(item.Key)))
					{
						text2 = item.Value;
						break;
					}
				}
				array[num2] = text2 ?? value ?? "";
			}
			_languagesDeTerm.SetValue(obj, array);
			_flagsDeTerm?.SetValue(obj, new byte[num]);
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo registrar «" + clave + "»: " + ex.Message);
			return false;
		}
	}

	private static List<string> CodigosDeIdioma()
	{
		List<string> list = new List<string>();
		if (!(_mLanguages.GetValue(_fuente) is IEnumerable enumerable))
		{
			return list;
		}
		foreach (object item in enumerable)
		{
			list.Add(((item?.GetType().GetField("Code", BindingFlags.Instance | BindingFlags.Public))?.GetValue(item) as string)?.ToLowerInvariant() ?? "");
		}
		return list;
	}

	public static void Confirmar()
	{
		if (_listo)
		{
			try
			{
				_updateDict?.Invoke(_fuente, new object[1] { true });
			}
			catch (Exception ex)
			{
				Bootstrap.Log("UpdateDictionary falló: " + ex.Message);
			}
			_firma = Firma();
		}
	}

	public static void Revisar()
	{
		if (!_listo || (_textos.Count == 0 && _porIdioma.Count == 0))
		{
			return;
		}
		string text = Firma();
		if (text == _firma)
		{
			return;
		}
		ElegirFuente();
		foreach (KeyValuePair<string, string> texto in _textos)
		{
			Escribir(texto.Key, texto.Value);
		}
		foreach (KeyValuePair<string, Dictionary<string, string>> item in _porIdioma)
		{
			try
			{
				string text2 = FFGLocalization.Get(item.Key);
				if (!string.IsNullOrEmpty(text2) && text2 != item.Key)
				{
					continue;
				}
			}
			catch
			{
			}
			EscribirEnSusIdiomas(item.Key, item.Value);
		}
		Confirmar();
		Bootstrap.Log("textos repuestos tras cambiar la localización [" + text + "]");
	}

	private static string Firma()
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder(Textos.Idioma);
			foreach (object item in Fuentes())
			{
				stringBuilder.Append('/').Append(Idiomas(item));
			}
			return stringBuilder.ToString();
		}
		catch (Exception ex)
		{
			return "?" + ex.Message;
		}
	}

	public static void RegistrarCampana(Dcamp c)
	{
		if (c == null)
		{
			return;
		}
		foreach (Dcamp.Nodo nodo in c.Nodos)
		{
			Clave("NODE_" + nodo.Id + "_NAME", nodo.Nombre);
			Clave("NODE_" + nodo.Id + "_DESC", nodo.Descripcion);
		}
		foreach (Dcamp.Dialogo dialogo in c.Dialogos)
		{
			Clave("DLG_" + dialogo.Id + "_TITLE", dialogo.Titulo);
			Clave("DLG_" + dialogo.Id + "_TEXT", dialogo.Texto);
			for (int i = 0; i < (dialogo.Opciones?.Count ?? 0); i++)
			{
				Clave($"DLG_{dialogo.Id}_OPT{i}", dialogo.Opciones[i].Texto);
			}
		}
		Confirmar();
		Bootstrap.Log($"campaña «{c.NombreVisible}»: {_textos.Count} textos registrados" + (_listo ? $" en {Math.Max(1, Idiomas(_fuente))} idioma(s)" : " (sin fuente de idiomas: saldrán tal cual)"));
	}

	public static string DeNodo(Dcamp.Nodo n, bool desc)
	{
		return "DESCENTFORGE_" + Limpiar("NODE_" + n.Id + "_" + (desc ? "DESC" : "NAME"));
	}

	public static string DeDialogo(Dcamp.Dialogo d, bool titulo)
	{
		return "DESCENTFORGE_" + Limpiar("DLG_" + d.Id + "_" + (titulo ? "TITLE" : "TEXT"));
	}

	public static string DeOpcion(Dcamp.Dialogo d, int i)
	{
		return "DESCENTFORGE_" + Limpiar($"DLG_{d.Id}_OPT{i}");
	}

	private static string Limpiar(string s)
	{
		return new string((s ?? "").Select((char ch) => (!char.IsLetterOrDigit(ch)) ? '_' : char.ToUpperInvariant(ch)).ToArray());
	}
}
