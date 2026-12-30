using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FFG.Core;
using FFG.D3;
using I2.Loc;
using UnityEngine;

namespace DescentForge;

public static class Armas
{
	private static readonly string[] IDIOMAS = new string[13]
	{
		"en", "es", "fr", "de", "it", "pt", "pl", "hu", "zh-cn", "cs",
		"ko", "ru", "zh-tw"
	};

	private static readonly SortedSet<string> _vistos = new SortedSet<string>();

	public static string Destino => Path.Combine(Application.persistentDataPath, "armas-nombres-" + (Textos.Idioma ?? "xx") + ".json");

	public static void VolcarNombres()
	{
		List<WeaponModel> list = UserCollectionManager.GetWeapons(false)?.ToList() ?? new List<WeaponModel>();
		List<WeaponPartsModel> list2 = UserCollectionManager.GetWeaponParts(false)?.ToList() ?? new List<WeaponPartsModel>();
		if (list.Count == 0 && list2.Count == 0)
		{
			Bootstrap.Log("F7: el juego no da ni armas ni piezas todavía. Entra en una partida y vuelve a pulsar.");
			return;
		}
		_vistos.Clear();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{\n  \"_como\": \"Volcado con F7 desde el juego: los nombres NO están en los assets, se importan al arrancar.\",\n");
		stringBuilder.Append("  \"idiomas\": [").Append(string.Join(", ", IDIOMAS.Select(Cadena))).Append("],\n");
		stringBuilder.Append("  \"armas\": [\n");
		for (int i = 0; i < list.Count; i++)
		{
			WeaponModel val = list[i];
			stringBuilder.Append("    {\"id\": ").Append(Cadena((val != null) ? ((ModelBase)val).Id : null)).Append(", \"clase\": ")
				.Append(Cadena(((object)val?.Class/*cast due to constrained. prefix*/).ToString()))
				.Append(", \"nombres\": ")
				.Append(Nombres(val?.KeyName))
				.Append((i + 1 < list.Count) ? "},\n" : "}\n");
		}
		stringBuilder.Append("  ],\n");
		List<HeroModel> list3 = UserCollectionManager.GetHeroes(false)?.ToList() ?? new List<HeroModel>();
		stringBuilder.Append("  \"heroes\": [\n");
		for (int j = 0; j < list3.Count; j++)
		{
			HeroModel val2 = list3[j];
			IEnumerable<string> values = from w in val2?.StartingWeapons ?? new WeaponModel[0]
				where (UnityEngine.Object)(object)w != (UnityEngine.Object)null
				select Cadena(((ModelBase)w).Id);
			stringBuilder.Append("    {\"id\": ").Append(Cadena((val2 != null) ? ((ModelBase)val2).Id : null)).Append(", \"armas\": [")
				.Append(string.Join(", ", values))
				.Append("]")
				.Append((j + 1 < list3.Count) ? "},\n" : "}\n");
		}
		stringBuilder.Append("  ],\n");
		stringBuilder.Append("  \"piezas\": [\n");
		for (int num = 0; num < list2.Count; num++)
		{
			WeaponPartsModel val3 = list2[num];
			stringBuilder.Append("    {\"id\": ").Append(Cadena((val3 != null) ? ((ModelBase)val3).Id : null)).Append(", \"clase\": ")
				.Append(Cadena(((object)val3?.Class/*cast due to constrained. prefix*/).ToString()))
				.Append(", \"ranura\": ")
				.Append(Cadena(((object)val3?.Slot/*cast due to constrained. prefix*/).ToString()))
				.Append(", \"mejora\": ")
				.Append(((UnityEngine.Object)(object)val3 != (UnityEngine.Object)null && ((ItemModel)val3).IsUpgrade) ? "true" : "false")
				.Append(", \"nombres\": ")
				.Append(Nombres((val3 != null) ? ((ItemModel)val3).GetNameKey() : null))
				.Append((num + 1 < list2.Count) ? "},\n" : "}\n");
		}
		stringBuilder.Append("  ]\n}\n");
		try
		{
			File.WriteAllText(Destino, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			Bootstrap.Log($"F7: {list.Count} armas y {list2.Count} piezas → {Destino}");
			Bootstrap.Log("  idiomas con texto: " + string.Join(", ", _vistos) + " (el juego solo carga el inglés y el tuyo; cambia de idioma en las opciones y vuelve a pulsar F7 para añadir otro)");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("F7: no pude escribir el volcado: " + ex.Message);
		}
	}

	private static string Nombres(string clave)
	{
		if (string.IsNullOrEmpty(clave))
		{
			return "{}";
		}
		List<string> list = new List<string>();
		string[] iDIOMAS = IDIOMAS;
		foreach (string text in iDIOMAS)
		{
			string text2 = null;
			try
			{
				LocalizationManager.TryGetTranslation(clave, out text2, false, 0, true, false, (GameObject)null, NombreDelIdioma(text), true);
			}
			catch
			{
				text2 = null;
			}
			if (!string.IsNullOrEmpty(text2))
			{
				list.Add(Cadena(text) + ": " + Cadena(text2));
				_vistos.Add(text);
			}
		}
		return "{" + string.Join(", ", list) + "}";
	}

	private static string NombreDelIdioma(string codigo)
	{
		try
		{
			string languageFromCode = LocalizationManager.GetLanguageFromCode(codigo, true);
			if (string.IsNullOrEmpty(languageFromCode))
			{
				languageFromCode = LocalizationManager.GetLanguageFromCode(codigo, false);
			}
			if (!string.IsNullOrEmpty(languageFromCode))
			{
				return languageFromCode;
			}
			Bootstrap.Log("  F7: el juego no reconoce el idioma «" + codigo + "»");
		}
		catch (Exception ex)
		{
			Bootstrap.Log("  F7: idioma «" + codigo + "»: " + ex.Message);
		}
		return codigo;
	}

	private static string Cadena(string s)
	{
		if (s == null)
		{
			return "null";
		}
		StringBuilder stringBuilder = new StringBuilder("\"");
		foreach (char c in s)
		{
			if (c == '"' || c == '\\')
			{
				stringBuilder.Append('\\').Append(c);
			}
			else if (c == '\n')
			{
				stringBuilder.Append("\\n");
			}
			else if (c != '\r')
			{
				if (c == '\t')
				{
					stringBuilder.Append("\\t");
				}
				else if (c < ' ')
				{
					StringBuilder stringBuilder2 = stringBuilder.Append("\\u");
					int num = c;
					stringBuilder2.Append(num.ToString("x4"));
				}
				else
				{
					stringBuilder.Append(c);
				}
			}
		}
		return stringBuilder.Append('"').ToString();
	}
}
