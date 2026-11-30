using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Momento 3 · Menú de pausa, opciones de sonido (accesibilidad) e instrucciones.
// Se crea solo al iniciar el juego y vive en todas las escenas (DontDestroyOnLoad),
// así que NO hay que agregarlo a ninguna escena.
//   En el menú principal:  I = Instrucciones · O = Opciones · J = 1 o 2 jugadores
//   En los niveles:        J = 1 o 2 jugadores (la J2 aparece al instante)
//   En los niveles:        P o Esc = Pausa (continuar, volumen, instrucciones, reiniciar, menú)
// Todo se maneja con teclado (↑ ↓ elegir, ← → ajustar, Enter aceptar, Esc volver) y también con el mouse.
public class OpcionesJuego : MonoBehaviour
{
    public static OpcionesJuego Instancia;

    // ---------- Preferencias guardadas (PlayerPrefs: funciona en Windows y WebGL) ----------
    public static float VolMusica
    {
        get { return PlayerPrefs.GetFloat("volMusica", 1f); }
        set { PlayerPrefs.SetFloat("volMusica", Mathf.Clamp01(value)); PlayerPrefs.Save(); Sonidos.AplicarVolumen(); }
    }
    public static float VolEfectos
    {
        get { return PlayerPrefs.GetFloat("volEfectos", 1f); }
        set { PlayerPrefs.SetFloat("volEfectos", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }
    public static bool Silencio
    {
        get { return PlayerPrefs.GetInt("silencio", 0) == 1; }
        set { PlayerPrefs.SetInt("silencio", value ? 1 : 0); PlayerPrefs.Save(); AudioListener.volume = value ? 0f : 1f; }
    }

    public static bool TextoGrande
    {
        get { return PlayerPrefs.GetInt("textoGrande", 0) == 1; }
        set { PlayerPrefs.SetInt("textoGrande", value ? 1 : 0); PlayerPrefs.Save(); AplicarAccesibilidad(); }
    }
    public static bool AltoContraste
    {
        get { return PlayerPrefs.GetInt("altoContraste", 0) == 1; }
        set { PlayerPrefs.SetInt("altoContraste", value ? 1 : 0); PlayerPrefs.Save(); AplicarAccesibilidad(); }
    }
    // Sacudida de cámara y bordes de color (se pueden apagar para personas sensibles al movimiento o a los destellos)
    public static bool EfectosPantalla
    {
        get { return PlayerPrefs.GetInt("efectosPantalla", 1) == 1; }
        set { PlayerPrefs.SetInt("efectosPantalla", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Los demás scripts consultan esto para no leer teclas mientras el panel está abierto
    // (incluye el cuadro en que se cerró, para que Esc/Enter no actúen dos veces).
    public static bool BloqueaEntrada
    {
        get { return SeleccionJugadores.Bloquea || (Instancia != null && (Instancia.abierto || Time.frameCount == Instancia.frameCierre)); }
    }

    enum Vista { Pausa, Opciones, Instrucciones }

    class Opcion { public string id; public Image fondo; public Text texto; }

    static Font fuente;
    Canvas canvas;
    GameObject panel, botonesEsquina;
    Text titulo, textoInstrucciones, pista;
    RectTransform contenedor;
    readonly List<Opcion> opciones = new List<Opcion>();
    int seleccion;
    bool abierto;
    int frameCierre = -1;
    Vista vista, vistaAnterior;

    const string Instrucciones =
        "OBJETIVO\n" +
        "Eres una rescatista de mascotas del barrio. En cada nivel habla con la guía, recoge los objetos " +
        "de la calle y cuida a todas las mascotas antes de que se acabe el tiempo. Lee los consejos de la nube: ¡ahí está lo que aprendes!\n\n" +
        "NIVELES\n" +
        "1. Primavera: picaduras y espinas   2. Verano: calor y sed   3. Otoño: lluvia y barro   4. Invierno: feria de adopción\n\n" +
        "CONTROLES\n" +
        "Caminar: ← → o A D      Correr: Shift      Saltar: Espacio, ↑ o W\n" +
        "Hablar / cuidar / recoger: E      Mapa: mantener M (Tab lo deja fijo)\n" +
        "Minijuegos: sigue la instrucción en pantalla (flechas, Espacio o 1-2-3)\n" +
        "Pedir una pista: H (el nivel 1 tiene pistas ilimitadas)      Pausa, volumen y accesibilidad: P o Esc\n\n" +
        "2 JUGADORES (mismo teclado, actívalo con J en el menú)\n" +
        "J1: ← → caminar · ↑ saltar · Enter hablar/cuidar · Shift derecho correr\n" +
        "J2: A D caminar · W saltar · E hablar/cuidar · Shift izquierdo correr · cada una tiene sus corazones; si una cae, la otra la levanta acercándose\n\n" +
        "AYUDAS\n" +
        "Arriba siempre ves la misión, el tiempo y los objetos. Si te acercas a algo aparece \"Presiona E\". " +
        "Los obstáculos quitan corazones (tienes 3). Si fallas un cuidado pierdes unos segundos y puedes reintentar.";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (Instancia != null) return;
        var go = new GameObject("OpcionesJuego");
        DontDestroyOnLoad(go);
        go.AddComponent<OpcionesJuego>();
    }

    void Awake()
    {
        Instancia = this;
        AudioListener.volume = Silencio ? 0f : 1f;
        ConstruirUI();
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        Time.timeScale = 1f;               // por si se cambió de escena desde la pausa
        abierto = false;
        panel.SetActive(false);
        CrearBotonesEsquina();
        AplicarAccesibilidad();
    }

    // ------------------------------------------------------------------ accesibilidad de textos
    static readonly Dictionary<Text, int> tamanosOriginales = new Dictionary<Text, int>();

    // Texto grande: agranda 25 % los textos de lectura (diálogos, consejos, misión, mensajes, minijuego).
    // Alto contraste: pone un contorno negro a todos los textos para que se lean sobre cualquier fondo.
    public static void AplicarAccesibilidad()
    {
        // Olvida los textos de escenas anteriores que ya se destruyeron
        var viejos = new List<Text>();
        foreach (var par in tamanosOriginales) if (par.Key == null) viejos.Add(par.Key);
        foreach (var v in viejos) tamanosOriginales.Remove(v);

        var lectura = new List<Text>();
        var ui = UIJuego.Instancia;
        if (ui != null) lectura.AddRange(new[] { ui.textoDialogo, ui.textoNombre, ui.textoInfo, ui.textoTituloInfo, ui.textoNube, ui.textoTituloNube, ui.textoMision, ui.textoItems });
        var lm = LevelManager.Instancia;
        if (lm != null) lectura.AddRange(new[] { lm.textoMensaje, lm.textoAyuda, lm.textoFin, lm.textoNivel });
        var mj = MiniJuego.Instancia;
        if (mj != null) lectura.AddRange(new[] { mj.textoInstruccion, mj.textoResultado, mj.textoOpciones, mj.textoPaso });
        if (Instancia != null) lectura.Add(Instancia.textoInstrucciones);

        foreach (var t in lectura)
        {
            if (t == null) continue;
            if (!tamanosOriginales.ContainsKey(t)) tamanosOriginales[t] = t.fontSize;
            t.fontSize = TextoGrande ? Mathf.RoundToInt(tamanosOriginales[t] * 1.25f) : tamanosOriginales[t];
            if (TextoGrande) t.verticalOverflow = VerticalWrapMode.Overflow;   // que no se corte el texto
        }

        foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var o = t.GetComponent<Outline>();
            if (o != null && o.hideFlags != HideFlags.DontSave) continue;   // ese texto ya traía su propio contorno
            if (AltoContraste)
            {
                if (o == null) { o = t.gameObject.AddComponent<Outline>(); o.effectDistance = new Vector2(1.5f, -1.5f); o.hideFlags = HideFlags.DontSave; }
                o.effectColor = new Color(0f, 0f, 0f, 0.9f);
                o.enabled = true;
            }
            else if (o != null) o.enabled = false;   // solo apaga los contornos que puso esta opción
        }
    }

    static bool EnMenu { get { return SceneManager.GetActiveScene().name == "Menu"; } }

    // ------------------------------------------------------------------ teclado
    void Update()
    {
        var k = Keyboard.current;
        if (k == null || SeleccionJugadores.Bloquea) return;

        if (!abierto)
        {
            if (EnMenu)
            {
                if (k.iKey.wasPressedThisFrame) Abrir(Vista.Instrucciones);
                else if (k.oKey.wasPressedThisFrame) Abrir(Vista.Opciones);
                else if (k.jKey.wasPressedThisFrame) CambiarJugadores();
            }
            else if (PuedePausar() && (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
                Abrir(Vista.Pausa);
            else if (PuedePausar() && k.jKey.wasPressedThisFrame)
                CambiarJugadores();
            return;
        }

        if (k.escapeKey.wasPressedThisFrame || (vista == Vista.Pausa && k.pKey.wasPressedThisFrame)) { Atras(); return; }

        if (vista == Vista.Instrucciones)
        {
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Atras();
            return;
        }

        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Seleccionar(seleccion - 1);
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Seleccionar(seleccion + 1);
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Ajustar(-0.1f);
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Ajustar(+0.1f);
        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
            Activar(opciones[seleccion].id);
    }

    // Solo se pausa durante el juego (no en la pantalla de victoria/derrota, que ya tiene sus propias teclas).
    bool PuedePausar()
    {
        var lm = LevelManager.Instancia;
        return lm != null && lm.Jugando;
    }

    // ------------------------------------------------------------------ abrir / cerrar
    void Abrir(Vista v)
    {
        abierto = true;
        panel.SetActive(true);
        if (botonesEsquina != null) botonesEsquina.SetActive(false);
        if (!EnMenu) Time.timeScale = 0f;  // congela el nivel (tiempo, mascotas, obstáculos)
        vistaAnterior = v;
        MostrarVista(v);
        Sonidos.Tocar("click");
    }

    void Cerrar()
    {
        abierto = false;
        frameCierre = Time.frameCount;
        panel.SetActive(false);
        if (botonesEsquina != null) botonesEsquina.SetActive(true);
        Time.timeScale = 1f;
        Sonidos.Tocar("click");
    }

    void Atras()
    {
        // Si las Instrucciones se abrieron desde la Pausa o las Opciones, se vuelve a esa vista
        if (vista == Vista.Instrucciones && vistaAnterior != Vista.Instrucciones) { MostrarVista(vistaAnterior); Sonidos.Tocar("click"); }
        else Cerrar();
    }

    void MostrarVista(Vista v)
    {
        vista = v;
        foreach (Transform h in contenedor) Destroy(h.gameObject);
        opciones.Clear();

        bool instr = v == Vista.Instrucciones;
        textoInstrucciones.gameObject.SetActive(instr);
        contenedor.gameObject.SetActive(!instr);

        if (instr)
        {
            titulo.text = "INSTRUCCIONES";
            pista.text = "Enter o Esc para volver";
            return;
        }

        titulo.text = v == Vista.Pausa ? "PAUSA" : "OPCIONES Y ACCESIBILIDAD";
        pista.text = "↑ ↓ elegir     ← → ajustar     Enter aceptar     Esc volver";
        var ids = v == Vista.Pausa
            ? new[] { "continuar", "jugadores", "musica", "efectos", "sonido", "texto", "contraste", "vibracion", "instrucciones", "reiniciar", "menu" }
            : new[] { "jugadores", "musica", "efectos", "sonido", "texto", "contraste", "vibracion", "instrucciones", "volver" };
        for (int i = 0; i < ids.Length; i++) CrearOpcion(ids[i], i);
        Seleccionar(0);
    }

    // ------------------------------------------------------------------ acciones
    void Seleccionar(int i)
    {
        if (opciones.Count == 0) return;
        seleccion = (i + opciones.Count) % opciones.Count;
        Refrescar();
    }

    void Ajustar(float delta)
    {
        string id = opciones[seleccion].id;
        if (id == "musica") VolMusica = Mathf.Round((VolMusica + delta) * 10f) / 10f;
        else if (id == "efectos") { VolEfectos = Mathf.Round((VolEfectos + delta) * 10f) / 10f; Sonidos.Tocar("click"); }
        else if (id == "sonido") Silencio = !Silencio;
        else if (id == "texto") TextoGrande = !TextoGrande;
        else if (id == "contraste") AltoContraste = !AltoContraste;
        else if (id == "vibracion") EfectosPantalla = !EfectosPantalla;
        else if (id == "jugadores") { ModoCooperativo.Alternar(); CrearBotonesEsquina(); }
        Refrescar();
    }

    void Activar(string id)
    {
        switch (id)
        {
            case "continuar": Cerrar(); return;
            case "volver": Cerrar(); return;
            case "musica": VolMusica = VolMusica >= 1f ? 0f : Mathf.Round((VolMusica + 0.1f) * 10f) / 10f; break;
            case "efectos": VolEfectos = VolEfectos >= 1f ? 0f : Mathf.Round((VolEfectos + 0.1f) * 10f) / 10f; break;
            case "sonido": Silencio = !Silencio; break;
            case "texto": TextoGrande = !TextoGrande; break;
            case "contraste": AltoContraste = !AltoContraste; break;
            case "vibracion": EfectosPantalla = !EfectosPantalla; break;
            case "jugadores": ModoCooperativo.Alternar(); CrearBotonesEsquina(); break;
            case "instrucciones": MostrarVista(Vista.Instrucciones); Sonidos.Tocar("click"); return;
            case "reiniciar": Cerrar(); SceneManager.LoadScene(SceneManager.GetActiveScene().name); return;
            case "menu": Cerrar(); SceneManager.LoadScene("Menu"); return;
        }
        Sonidos.Tocar("click");
        Refrescar();
    }

    string Etiqueta(string id)
    {
        switch (id)
        {
            case "continuar": return "Continuar";
            case "musica": return "Música:    <  " + Mathf.RoundToInt(VolMusica * 100f) + " %  >";
            case "efectos": return "Efectos:    <  " + Mathf.RoundToInt(VolEfectos * 100f) + " %  >";
            case "sonido": return Silencio ? "Sonido:  SILENCIADO" : "Sonido:  ACTIVADO";
            case "texto": return "Texto grande:  " + (TextoGrande ? "SÍ" : "NO");
            case "contraste": return "Alto contraste (contorno):  " + (AltoContraste ? "SÍ" : "NO");
            case "vibracion": return "Sacudida y destellos:  " + (EfectosPantalla ? "SÍ" : "NO");
            case "jugadores": return "Jugadores:  " + (ModoCooperativo.Activo ? "2  (J2 usa A W D y E)" : "1");
            case "instrucciones": return "Instrucciones y controles";
            case "reiniciar": return "Reiniciar nivel";
            case "menu": return "Volver al menú principal";
            case "volver": return "Volver";
        }
        return id;
    }

    void Refrescar()
    {
        for (int i = 0; i < opciones.Count; i++)
        {
            bool sel = i == seleccion;
            // La selección no depende solo del color: también lleva el símbolo "»" (accesibilidad)
            opciones[i].texto.text = (sel ? "»  " : "    ") + Etiqueta(opciones[i].id);
            opciones[i].texto.color = sel ? new Color(0.1f, 0.08f, 0.05f) : Color.white;
            opciones[i].fondo.color = sel ? new Color(1f, 0.78f, 0.3f, 1f) : new Color(0.24f, 0.29f, 0.4f, 1f);
        }
    }

    // ------------------------------------------------------------------ construcción de la interfaz
    void ConstruirUI()
    {
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cgo = new GameObject("CanvasOpciones", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = 0.5f;

        // Fondo oscuro semitransparente que tapa el juego (buen contraste para el texto)
        panel = Caja("Panel", cgo.transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.72f));
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;

        var marco = Caja("Marco", panel.transform, Vector2.zero, new Vector2(760, 680), new Color(0.11f, 0.13f, 0.19f, 0.97f));
        titulo = Texto("Titulo", marco.transform, new Vector2(0, 300), new Vector2(700, 50), 32, true, TextAnchor.MiddleCenter);
        titulo.color = new Color(1f, 0.82f, 0.4f);

        var cont = new GameObject("Opciones", typeof(RectTransform));
        cont.transform.SetParent(marco.transform, false);
        contenedor = (RectTransform)cont.transform;
        contenedor.sizeDelta = new Vector2(700, 500);
        contenedor.anchoredPosition = new Vector2(0, 0);

        textoInstrucciones = Texto("Instrucciones", marco.transform, new Vector2(0, 0), new Vector2(700, 540), 15, false, TextAnchor.UpperLeft);
        textoInstrucciones.text = Instrucciones;
        textoInstrucciones.lineSpacing = 1.1f;

        pista = Texto("Pista", marco.transform, new Vector2(0, -312), new Vector2(720, 34), 16, false, TextAnchor.MiddleCenter);
        pista.color = new Color(0.8f, 0.85f, 0.95f);

        panel.SetActive(false);
    }

    void CrearOpcion(string id, int i)
    {
        var go = Caja("Opcion_" + id, contenedor, new Vector2(0, 232 - i * 46), new Vector2(580, 40), Color.gray);
        var t = Texto("Texto", go.transform, Vector2.zero, new Vector2(550, 40), 20, true, TextAnchor.MiddleLeft);
        var b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        int indice = i;
        b.onClick.AddListener(() => { Seleccionar(indice); Activar(id); });
        opciones.Add(new Opcion { id = id, fondo = go.GetComponent<Image>(), texto = t });
    }

    // Botones pequeños abajo a la derecha, para quien usa el mouse.
    void CrearBotonesEsquina()
    {
        if (botonesEsquina != null) Destroy(botonesEsquina);
        botonesEsquina = new GameObject("BotonesEsquina", typeof(RectTransform));
        botonesEsquina.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)botonesEsquina.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-12, 12);
        rt.sizeDelta = new Vector2(400, 40);

        if (EnMenu)
        {
            BotonEsquina(ModoCooperativo.Activo ? "2 jugadores (J)" : "1 jugador (J)", new Vector2(-385, 20), CambiarJugadores);
            BotonEsquina("Instrucciones (I)", new Vector2(-218, 20), () => Abrir(Vista.Instrucciones));
            BotonEsquina("Opciones (O)", new Vector2(-70, 20), () => Abrir(Vista.Opciones));
        }
        else if (LevelManager.Instancia != null)
        {
            BotonEsquina(ModoCooperativo.Activo ? "2 jugadores (J)" : "1 jugador (J)", new Vector2(-225, 20), () => { if (PuedePausar()) CambiarJugadores(); });
            BotonEsquina("Pausa (P)", new Vector2(-70, 20), () => { if (PuedePausar()) Abrir(Vista.Pausa); });
        }
        botonesEsquina.SetActive(!abierto);
    }

    // Alterna entre 1 y 2 jugadores desde el menú principal (se aplica al entrar a un nivel)
    void CambiarJugadores()
    {
        ModoCooperativo.Alternar();
        Sonidos.Tocar("click");
        CrearBotonesEsquina();
    }

    void BotonEsquina(string texto, Vector2 pos, UnityEngine.Events.UnityAction accion)
    {
        var go = Caja(texto, botonesEsquina.transform, pos, new Vector2(texto.Length > 14 ? 160 : 130, 34), new Color(0.11f, 0.13f, 0.19f, 0.85f));
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
        var t = Texto("Texto", go.transform, Vector2.zero, r.sizeDelta, 15, true, TextAnchor.MiddleCenter);
        t.text = texto;
        var b = go.AddComponent<Button>();
        b.onClick.AddListener(accion);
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

    static Text Texto(string nombre, Transform padre, Vector2 pos, Vector2 tam, int tamano, bool negrita, TextAnchor alineacion)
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
        t.alignment = alineacion;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
