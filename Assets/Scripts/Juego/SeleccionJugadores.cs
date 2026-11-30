using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla que aparece al pulsar JUGAR en el menú principal:
//   Paso 1: ¿1 jugador o 2 jugadores?
//   Paso 2: el Jugador 1 elige su rescatista (Sofi, Luna, Mía o Tomás)
//   Paso 3: (solo con 2 jugadores) el Jugador 2 elige otra rescatista
// Luego carga el nivel. Se maneja con teclado (números, flechas, A/D, Enter, E, Esc) y con el mouse.
// La crea MenuPrincipal.Jugar(): no hay que agregarla a ninguna escena.
public class SeleccionJugadores : MonoBehaviour
{
    static SeleccionJugadores actual;
    static int frameCierre = -1;

    // MenuPrincipal y OpcionesJuego no leen teclas mientras esta pantalla está abierta
    public static bool Bloquea { get { return actual != null || Time.frameCount == frameCierre; } }

    enum Paso { Cantidad, J1, J2 }

    class Tarjeta { public Image fondo; public Text titulo; public bool bloqueada; }

    static Font fuente;
    int nivel;
    int frameApertura;
    Paso paso;
    int seleccion;
    bool dosJugadores;
    int eleccionJ1;
    RectTransform contenedor;
    Text titulo, subtitulo, pista;
    readonly List<Tarjeta> tarjetas = new List<Tarjeta>();

    static readonly Color ColorNormal = new Color(0.2f, 0.25f, 0.36f, 1f);
    static readonly Color ColorElegida = new Color(1f, 0.78f, 0.3f, 1f);
    static readonly Color ColorBloqueada = new Color(0.12f, 0.12f, 0.15f, 1f);

    public static void Abrir(int nivel)
    {
        if (actual != null) return;
        var go = new GameObject("SeleccionJugadores");
        actual = go.AddComponent<SeleccionJugadores>();
        actual.nivel = nivel;
    }

    void Start()
    {
        frameApertura = Time.frameCount;
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Construir();
        dosJugadores = ModoCooperativo.Activo;
        MostrarPaso(Paso.Cantidad);
    }

    void OnDestroy()
    {
        if (actual == this) actual = null;
    }

    // ---------------------------------------------------------------- teclado
    void Update()
    {
        var k = Keyboard.current;
        if (k == null || Time.frameCount <= frameApertura + 1) return;   // que el Enter de "Jugar" no elija nada

        if (k.escapeKey.wasPressedThisFrame) { Atras(); return; }

        int n = tarjetas.Count;
        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Elegir(0);
        else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Elegir(1);
        else if (n > 2 && (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame)) Elegir(2);
        else if (n > 3 && (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame)) Elegir(3);
        else if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Mover(-1);
        else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Mover(+1);
        else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
            Elegir(seleccion);
    }

    void Mover(int d)
    {
        int n = tarjetas.Count;
        for (int i = 1; i <= n; i++)
        {
            int c = ((seleccion + d * i) % n + n) % n;
            if (!tarjetas[c].bloqueada) { seleccion = c; break; }
        }
        Sonidos.Tocar("tecla");
        Refrescar();
    }

    void Elegir(int i)
    {
        if (i < 0 || i >= tarjetas.Count || tarjetas[i].bloqueada) return;
        seleccion = i;
        Sonidos.Tocar("click");
        switch (paso)
        {
            case Paso.Cantidad:
                dosJugadores = i == 1;
                ModoCooperativo.Activo = dosJugadores;
                MostrarPaso(Paso.J1);
                break;
            case Paso.J1:
                eleccionJ1 = i;
                SeleccionPersonaje.Indice = i;
                if (dosJugadores) MostrarPaso(Paso.J2);
                else Empezar();
                break;
            case Paso.J2:
                SeleccionPersonaje.IndiceJ2 = i;
                Empezar();
                break;
        }
    }

    void Atras()
    {
        Sonidos.Tocar("click");
        if (paso == Paso.J2) MostrarPaso(Paso.J1);
        else if (paso == Paso.J1) MostrarPaso(Paso.Cantidad);
        else Cerrar();
    }

    void Empezar()
    {
        Cerrar();
        SceneManager.LoadScene("Nivel" + nivel);
    }

    void Cerrar()
    {
        frameCierre = Time.frameCount;
        Destroy(gameObject);
    }

    // ---------------------------------------------------------------- pasos
    void MostrarPaso(Paso p)
    {
        paso = p;
        foreach (Transform h in contenedor) Destroy(h.gameObject);
        tarjetas.Clear();

        if (p == Paso.Cantidad)
        {
            titulo.text = "¿CUÁNTOS JUGADORES?";
            subtitulo.text = "Pueden jugar dos personas en el mismo teclado";
            CrearTarjeta(0, 2, null, "1 JUGADOR", "Juegas solo.\n\nMoverse: flechas o A D\nSaltar: ↑, W o Espacio\nAyudar: E", 330);
            CrearTarjeta(1, 2, null, "2 JUGADORES", "Juegan en equipo.\n\nJugador 1: flechas ← → ↑ y Enter\nJugador 2: A D W y E\nCada uno con sus corazones", 330);
            seleccion = dosJugadores ? 1 : 0;
            pista.text = "Pulsa 1 o 2  ·  ← → y Enter  ·  o haz clic        Esc: volver al menú";
        }
        else
        {
            bool j2 = p == Paso.J2;
            titulo.text = j2 ? "JUGADOR 2: ELIGE TU RESCATISTA" : (dosJugadores ? "JUGADOR 1: ELIGE TU RESCATISTA" : "ELIGE TU RESCATISTA");
            subtitulo.text = j2 ? "Jugará con A D W y E" : (dosJugadores ? "Jugará con las flechas ← → ↑ y Enter" : "Cada rescatista tiene una habilidad especial");
            int n = SeleccionPersonaje.Nombres.Length;
            for (int i = 0; i < n; i++)
            {
                var prev = Resources.Load<Sprite>("Personajes/Preview_" + i);
                bool bloqueada = j2 && i == eleccionJ1;
                CrearTarjeta(i, n, prev, SeleccionPersonaje.Nombres[i],
                    bloqueada ? "Ya la eligió el Jugador 1" : SeleccionPersonaje.Descripciones[i], 220, bloqueada);
            }
            seleccion = j2 ? SeleccionPersonaje.IndiceJ2 : SeleccionPersonaje.Indice;
            if (seleccion >= n || tarjetas[seleccion].bloqueada) { seleccion = 0; Mover(+1); Mover(-1); }
            pista.text = "Pulsa 1, 2, 3 o 4  ·  ← → (o A D) y Enter (o E)  ·  o haz clic        Esc: volver";
        }
        Refrescar();
    }

    void Refrescar()
    {
        for (int i = 0; i < tarjetas.Count; i++)
        {
            var t = tarjetas[i];
            bool sel = i == seleccion && !t.bloqueada;
            t.fondo.color = t.bloqueada ? ColorBloqueada : sel ? ColorElegida : ColorNormal;
            t.titulo.color = sel ? new Color(0.12f, 0.08f, 0.03f) : Color.white;
            // La elegida se marca con color y con el símbolo » (no solo con color)
            string nombre = t.titulo.text.Replace("» ", "").Replace(" «", "");
            t.titulo.text = sel ? "» " + nombre + " «" : nombre;
        }
    }

    // ---------------------------------------------------------------- interfaz
    void Construir()
    {
        var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = 0.5f;

        var fondo = Caja("Fondo", cgo.transform, Vector2.zero, Vector2.zero, new Color(0.06f, 0.07f, 0.11f, 0.94f));
        var frt = (RectTransform)fondo.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;

        titulo = Texto("Titulo", fondo.transform, new Vector2(0, 270), new Vector2(1100, 60), 38, true);
        titulo.color = new Color(1f, 0.82f, 0.4f);
        subtitulo = Texto("Subtitulo", fondo.transform, new Vector2(0, 222), new Vector2(1100, 34), 20, false);
        subtitulo.color = new Color(0.85f, 0.88f, 0.95f);

        var cont = new GameObject("Tarjetas", typeof(RectTransform));
        cont.transform.SetParent(fondo.transform, false);
        contenedor = (RectTransform)cont.transform;
        contenedor.sizeDelta = new Vector2(1200, 400);
        contenedor.anchoredPosition = new Vector2(0, -10);

        pista = Texto("Pista", fondo.transform, new Vector2(0, -290), new Vector2(1200, 34), 17, false);
        pista.color = new Color(0.75f, 0.8f, 0.9f);
    }

    void CrearTarjeta(int i, int total, Sprite imagen, string nombre, string texto, float ancho, bool bloqueada = false)
    {
        float sep = ancho + 30f;
        float x = (i - (total - 1) / 2f) * sep;
        var go = Caja("Tarjeta_" + i, contenedor, new Vector2(x, 0), new Vector2(ancho, 380), ColorNormal);
        go.GetComponent<Image>().raycastTarget = true;

        var num = Texto("Numero", go.transform, new Vector2(-ancho / 2f + 22f, 166), new Vector2(40, 36), 22, true);
        num.text = (i + 1).ToString();
        num.color = new Color(1f, 1f, 1f, 0.6f);

        float yTitulo = 120f;
        if (imagen != null)
        {
            var igo = new GameObject("Imagen", typeof(RectTransform), typeof(Image));
            igo.transform.SetParent(go.transform, false);
            var irt = (RectTransform)igo.transform;
            irt.anchoredPosition = new Vector2(0, 70);
            irt.sizeDelta = new Vector2(120, 170);
            var img = igo.GetComponent<Image>();
            img.sprite = imagen;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (bloqueada) img.color = new Color(1f, 1f, 1f, 0.3f);
            yTitulo = -40f;
        }

        var t = Texto("Nombre", go.transform, new Vector2(0, yTitulo), new Vector2(ancho - 10, 44), imagen != null ? 26 : 32, true);
        t.text = nombre;
        var d = Texto("Descripcion", go.transform, new Vector2(0, imagen != null ? -110 : -20), new Vector2(ancho - 24, imagen != null ? 90 : 220), 17, false);
        d.text = texto;
        d.color = bloqueada ? new Color(1f, 1f, 1f, 0.5f) : new Color(0.92f, 0.94f, 1f);

        var b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        int indice = i;
        b.onClick.AddListener(() => Elegir(indice));
        tarjetas.Add(new Tarjeta { fondo = go.GetComponent<Image>(), titulo = t, bloqueada = bloqueada });
    }

    static GameObject Caja(string nombre, Transform padre, Vector2 pos, Vector2 tam, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static Text Texto(string nombre, Transform padre, Vector2 pos, Vector2 tam, int tamano, bool negrita)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        var t = go.GetComponent<Text>();
        t.font = fuente;
        t.fontSize = tamano;
        t.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
