using UnityEngine;

// Guarda qué rescatista eligió cada jugador en el menú (pantalla SeleccionJugadores).
public static class SeleccionPersonaje
{
    public static readonly string[] Nombres = { "Sofi", "Luna", "Mía", "Tomás" };
    public static readonly string[] Descripciones =
    {
        "Equilibrada: buena en todo.",
        "Veloz: camina y corre más rápido.",
        "Enérgica: recupera el poder más rápido.",
        "Resistente: se cansa menos al correr."
    };

    // Rescatista del Jugador 1 (o del único jugador)
    public static int Indice
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("personaje", 0), 0, Nombres.Length - 1); }
        set { PlayerPrefs.SetInt("personaje", value); PlayerPrefs.Save(); }
    }

    // Rescatista del Jugador 2 (modo 2 jugadores). Nunca es la misma que la del Jugador 1.
    public static int IndiceJ2
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt("personajeJ2", 3), 0, Nombres.Length - 1);
            return i == Indice ? (Indice + 1) % Nombres.Length : i;
        }
        set { PlayerPrefs.SetInt("personajeJ2", value); PlayerPrefs.Save(); }
    }

    public static string Nombre { get { return Nombres[Indice]; } }
    public static string NombreJ2 { get { return Nombres[IndiceJ2]; } }

    // "SOFI" o "SOFI Y TOMÁS" según el modo
    public static string NombreEquipo { get { return ModoCooperativo.Activo ? Nombre + " y " + NombreJ2 : Nombre; } }
}
