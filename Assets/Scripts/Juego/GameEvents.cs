using System;

// Momento 3 · Bus de eventos sencillo (guía, sección 1.3.1).
// El script que detecta la acción lanza el evento; el audio, la animación y la UI se suscriben,
// así quedan sincronizados sin que los scripts dependan unos de otros.
public static class GameEvents
{
    public static event Action<string> OnAcierto;            // texto corto: "¡Perfecto!"
    public static event Action<string> OnError;              // motivo del error en una línea
    public static event Action<string, int> OnItemRecogido;  // nombre del objeto, cantidad
    public static event Action OnDanio;                      // la rescatista perdió un corazón
    public static event Action<string> OnPista;              // texto de la pista pedida con H
    public static event Action<int> OnNivelCompletado;       // número del nivel

    public static void Acierto(string texto) { if (OnAcierto != null) OnAcierto(texto); }
    public static void Error(string motivo) { if (OnError != null) OnError(motivo); }
    public static void ItemRecogido(string nombre, int cantidad) { if (OnItemRecogido != null) OnItemRecogido(nombre, cantidad); }
    public static void Danio() { if (OnDanio != null) OnDanio(); }
    public static void Pista(string texto) { if (OnPista != null) OnPista(texto); }
    public static void NivelCompletado(int nivel) { if (OnNivelCompletado != null) OnNivelCompletado(nivel); }
}
