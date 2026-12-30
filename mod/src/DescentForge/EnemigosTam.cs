using System.Collections.Generic;

namespace DescentForge;

public static class EnemigosTam
{
	public static readonly Dictionary<string, int> Casillas = new Dictionary<string, int>
	{
		["ENEMY_A2Q11_LEVIRAX_A"] = 2,
		["ENEMY_A2Q11_LEVIRAX_B"] = 2,
		["ENEMY_A2Q11_LEVIRAX_C"] = 2,
		["ENEMY_Q13_XENITH"] = 2,
		["UNUSED_ENEMY_Q14_XENITH"] = 2,
		["ENEMY_Q14_XENITH"] = 2,
		["ENEMY_Q7_XENITH"] = 2,
		["ENEMY_Q8_XENITH"] = 2
	};

	public static int De(string enemigo)
	{
		if (enemigo != null && Casillas.TryGetValue(enemigo, out var value))
		{
			return value;
		}
		return 1;
	}
}
