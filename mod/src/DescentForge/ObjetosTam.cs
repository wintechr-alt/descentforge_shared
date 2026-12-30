using System.Collections.Generic;
using UnityEngine;

namespace DescentForge;

public static class ObjetosTam
{
	public static readonly Dictionary<string, int[]> Casillas = new Dictionary<string, int[]>
	{
		["Shelf"] = new int[2] { 2, 1 },
		["Door"] = new int[2] { 2, 1 },
		["Bell"] = new int[2] { 4, 1 },
		["Statue"] = new int[2] { 3, 3 },
		["Wagon"] = new int[2] { 3, 2 },
		["Archway"] = new int[2] { 4, 1 },
		["Barricade"] = new int[2] { 2, 1 },
		["Bridge"] = new int[2] { 6, 2 },
		["DragonArch"] = new int[2] { 7, 6 },
		["DragonHead"] = new int[2] { 2, 3 },
		["Gate"] = new int[2] { 2, 1 },
		["Staircase"] = new int[2] { 3, 2 },
		["StoneTable"] = new int[2] { 2, 1 }
	};

	public static readonly HashSet<string> EnElCruce = new HashSet<string> { "Pillar", "PillarShort", "PillarTall" };

	public static Vector2 Centro(string tipo, int[] pos, int rot)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if (tipo != null && EnElCruce.Contains(tipo))
		{
			return new Vector2((float)pos[0] - 0.5f, (float)pos[1] - 0.5f);
		}
		int[] array = De(tipo, rot);
		return new Vector2((float)pos[0] + (float)(array[0] - 1) / 2f, (float)pos[1] + (float)(array[1] - 1) / 2f);
	}

	public static int[] De(string tipo, int rot)
	{
		if (tipo == null || !Casillas.TryGetValue(tipo, out var value))
		{
			value = new int[2] { 1, 1 };
		}
		int num = (rot % 360 + 360) % 360;
		if (num != 90 && num != 270)
		{
			return new int[2]
			{
				value[0],
				value[1]
			};
		}
		return new int[2]
		{
			value[1],
			value[0]
		};
	}
}
