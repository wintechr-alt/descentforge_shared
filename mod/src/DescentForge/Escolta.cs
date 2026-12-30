using System;
using System.Collections.Generic;
using System.Linq;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class Escolta
{
	private static string _clave;

	private static string _nombre;

	private static int _probabilidad;

	private static int _ronda = int.MinValue;

	private static readonly HashSet<string> _cazadores = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, bool> _deLaRonda = new Dictionary<string, bool>();

	public static bool Activa { get; private set; }

	public static void Empezar(string nombre, int probabilidad, IEnumerable<string> cazadores)
	{
		Activa = true;
		_nombre = (string.IsNullOrEmpty(nombre) ? Textos.T("escolta_nombre") : nombre);
		_probabilidad = Mathf.Clamp(probabilidad, 0, 100);
		_cazadores.Clear();
		foreach (string item in cazadores ?? Enumerable.Empty<string>())
		{
			string[] array = (item ?? "").Split(',');
			foreach (string text in array)
			{
				if (text.Trim().Length > 0)
				{
					_cazadores.Add(text.Trim());
				}
			}
		}
		_deLaRonda.Clear();
		_clave = Terminos.Clave("ESCOLTA_BLANCO", _nombre);
		Terminos.Confirmar();
		Bootstrap.Log($"escolta: «{_nombre}» es blanco de los cazadores ({_cazadores.Count} grupo(s)) " + $"y del {_probabilidad} % de las demás activaciones");
	}

	public static void Terminar()
	{
		if (Activa)
		{
			Soltar();
			Bootstrap.Log("escolta: terminada");
		}
	}

	public static void Olvidar()
	{
		Soltar();
	}

	private static void Soltar()
	{
		Activa = false;
		_deLaRonda.Clear();
		_ronda = int.MinValue;
		try
		{
			GameData instance = SingletonBehaviour<GameData>.Instance;
			List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies);
			if (list == null || _clave == null)
			{
				return;
			}
			foreach (SerializedEnemy item in list)
			{
				if (item != null && item.TempTargetOverride == _clave)
				{
					item.TempTargetOverride = null;
				}
			}
		}
		catch
		{
		}
	}

	public static void Latido(int ronda)
	{
		if (!Activa)
		{
			return;
		}
		GameData instance = SingletonBehaviour<GameData>.Instance;
		List<SerializedEnemy> list = ((instance == null) ? null : instance.Data?.Enemies);
		if (list == null)
		{
			return;
		}
		if (ronda != _ronda)
		{
			_ronda = ronda;
			_deLaRonda.Clear();
		}
		foreach (SerializedEnemy item in list)
		{
			if (item == null || item.HasActivated || item.Health <= 0 || string.IsNullOrEmpty(item.GUID))
			{
				continue;
			}
			if (!_deLaRonda.TryGetValue(item.GUID, out var value))
			{
				bool flag = Guion.GrupoDe.TryGetValue(item.GUID, out var value2) && _cazadores.Contains(value2 ?? "");
				value = flag || UnityEngine.Random.Range(0, 100) < _probabilidad;
				_deLaRonda[item.GUID] = value;
				if (value)
				{
					Bootstrap.Log("escolta: " + item.ModelId + (flag ? " (cazador)" : "") + " va a por «" + _nombre + "» esta ronda");
				}
			}
			if (value && string.IsNullOrEmpty(item.TempTargetOverride))
			{
				item.TempTargetOverride = _clave;
			}
		}
	}
}
