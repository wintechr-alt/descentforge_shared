using FFG.D3;

namespace DescentForge;

public static class Partida
{
	public static int Epoca { get; private set; }

	public static Dmap Mapa { get; private set; }

	public static bool Guardando()
	{
		try
		{
			return SingletonBehaviour<SaveLoadController>.IsInitialized && SingletonBehaviour<SaveLoadController>.Instance.IsSaving;
		}
		catch
		{
			return false;
		}
	}

	public static void VaAMontarse(Dmap m)
	{
		Epoca++;
		Mapa = m;
		Informe.Recordar();
		GuionBase.Reiniciar();
		Escolta.Olvidar();
		Botin.OlvidarReserva();
	}

	public static void VaAPoblarse()
	{
		Guion.OlvidarGrupos();
		Taller.Olvidar();
		Taller.Registrar(Mapa);
	}

	public static void ArrancaElGuion(Dmap m)
	{
		Conversacion.Vaciar();
		AccionesMapa.QuitarResaltes();
		Guion.Empezar(m);
	}

	public static void Abandonar()
	{
		Epoca++;
		Tablero.Fuera();
		Guion.Parar();
		Enemigos.OlvidarPendientes();
		Conversacion.Vaciar();
		AccionesMapa.QuitarResaltes();
		Objetos.Limpiar();
		GuionBase.Reiniciar();
		Escolta.Olvidar();
		Botin.OlvidarReserva();
		Taller.Olvidar();
		Mapa = null;
	}
}
