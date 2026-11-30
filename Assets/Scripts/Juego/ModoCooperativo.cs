using UnityEngine;
using UnityEngine.SceneManagement;

// Modo 2 jugadores en el mismo teclado (cooperativo).
// Se activa con la tecla J (en el menú o dentro de un nivel), con el botón de abajo a la derecha,
// o en Pausa/Opciones > Jugadores. Se guarda en PlayerPrefs y se aplica al instante.
// Duplica a la rescatista: la Jugadora 1 usa las flechas y la Jugadora 2 usa A, W, D.
//   J1: ← → caminar · ↑ saltar · Enter hablar/cuidar · Shift derecho correr · M/Tab mapa
//   J2: A D caminar · W saltar · E hablar/cuidar · Shift izquierdo correr
// Cada jugadora tiene sus propios corazones y su barra de poder (HUD: fila J1 y fila J2).
// Si una se queda sin corazones, la otra la levanta acercándose a ella; si caen las dos, se pierde el nivel.
// Comparten los objetos y la misión. La cámara sigue el punto medio entre las dos y ninguna puede salirse de la pantalla.
// Se crea solo en todas las escenas: NO hay que agregarlo a ninguna escena.
[DefaultExecutionOrder(900)]   // su LateUpdate corre después del de CameraFollow
public class ModoCooperativo : MonoBehaviour
{
    public static bool Activo
    {
        get { return PlayerPrefs.GetInt("dosJugadores", 0) == 1; }
        set { PlayerPrefs.SetInt("dosJugadores", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    static ModoCooperativo instancia;
    Transform centro;
    Camera cam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var go = new GameObject("ModoCooperativo");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<ModoCooperativo>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        centro = null;
        cam = null;
        AplicarEnNivel();
    }

    // Cambia entre 1 y 2 jugadores. Dentro de un nivel, la J2 aparece o se va en ese mismo momento.
    public static void Alternar()
    {
        Activo = !Activo;
        if (instancia != null) instancia.AplicarEnNivel();
    }

    void AplicarEnNivel()
    {
        var p1 = PlayerController.Instancia;
        if (p1 == null) return;
        if (Activo && PlayerController.Jugador2 == null)
        {
            CrearJugadora2(p1);
            PrepararCamara(p1);
        }
        else if (!Activo && PlayerController.Jugador2 != null)
        {
            Destroy(PlayerController.Jugador2.gameObject);
            PlayerController.Jugador2 = null;
            p1.numeroJugador = 0;
            if (p1.Derrotada) p1.Revivir(1);   // si la J1 estaba caída, se levanta al quedar sola
            if (UIJuego.Instancia != null) UIJuego.Instancia.ModoDosJugadores(false);
            var etiqueta = p1.transform.Find("Etiqueta_J1");
            if (etiqueta != null) Destroy(etiqueta.gameObject);
            var cf = FindAnyObjectByType<CameraFollow>();
            if (cf != null) cf.objetivo = p1.transform;
            if (centro != null) Destroy(centro.gameObject);
            centro = null;
            cam = null;
            if (LevelManager.Instancia != null) LevelManager.Instancia.Mensaje("Modo 1 jugador.", 2f);
        }
    }

    void CrearJugadora2(PlayerController p1)
    {
        int i1 = SeleccionPersonaje.Indice;
        int i2 = SeleccionPersonaje.IndiceJ2;   // la que eligió el Jugador 2 en el menú
        p1.numeroJugador = 1;

        // Se clona desactivada para poder configurarla antes de que corra su Awake
        var go1 = p1.gameObject;
        go1.SetActive(false);
        var go2 = Instantiate(go1, go1.transform.position + Vector3.left * 1.3f, go1.transform.rotation);
        go1.SetActive(true);
        go2.name = "Rescatista_J2";

        var p2 = go2.GetComponent<PlayerController>();
        p2.numeroJugador = 2;
        p2.indicePersonaje = i2;
        // El clon copia los valores ya ajustados por la habilidad de la J1: se devuelven a la base
        p2.velocidad = i1 == 1 ? p1.velocidad / 1.2f : p1.velocidad;
        p2.regeneracionPoder = i1 == 2 ? p1.regeneracionPoder / 1.5f : p1.regeneracionPoder;
        p2.gastoCorrer = i1 == 3 ? p1.gastoCorrer / 0.7f : p1.gastoCorrer;
        go2.SetActive(true);   // la J2 empieza con sus propios 3 corazones y el poder lleno
        if (UIJuego.Instancia != null) UIJuego.Instancia.ModoDosJugadores(true);

        // Que no se empujen entre ellas
        foreach (var a in go1.GetComponents<Collider2D>())
            foreach (var b in go2.GetComponents<Collider2D>())
                Physics2D.IgnoreCollision(a, b);

        Etiqueta(go1.transform, "J1", new Color(1f, 0.82f, 0.3f));
        Etiqueta(go2.transform, "J2", new Color(0.45f, 0.85f, 1f));

        if (LevelManager.Instancia != null)
            LevelManager.Instancia.Mensaje("¡Modo 2 jugadores! " + SeleccionPersonaje.Nombre + " (J1): flechas y Enter · " + SeleccionPersonaje.NombreJ2 + " (J2): A W D y E.", 5f);
    }

    // Letrero "J1" / "J2" sobre la cabeza de cada rescatista
    static void Etiqueta(Transform jugadora, string texto, Color color)
    {
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Etiqueta_" + texto, typeof(TextMesh));
        go.transform.SetParent(jugadora, false);
        var sr = jugadora.GetComponent<SpriteRenderer>();
        float alto = sr != null && sr.sprite != null ? sr.bounds.size.y : 1.6f;
        go.transform.localPosition = new Vector3(0f, alto + 0.25f, 0f);
        var tm = go.GetComponent<TextMesh>();
        tm.text = texto;
        tm.font = fuente;
        tm.fontSize = 48;
        tm.characterSize = 0.07f;
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = fuente.material;
        mr.sortingOrder = 200;
    }

    void PrepararCamara(PlayerController p1)
    {
        var cf = FindAnyObjectByType<CameraFollow>();
        if (cf == null) return;
        if (centro != null) Destroy(centro.gameObject);
        centro = new GameObject("CentroJugadoras").transform;
        centro.position = p1.transform.position;
        cf.objetivo = centro;
        cam = cf.GetComponent<Camera>();
    }

    void Update()
    {
        var p1 = PlayerController.Instancia;
        var p2 = PlayerController.Jugador2;
        if (centro == null || p1 == null || p2 == null) return;
        centro.position = (p1.transform.position + p2.transform.position) * 0.5f;
    }

    // Ninguna jugadora puede salirse de la pantalla (así la cámara siempre ve a las dos)
    void LateUpdate()
    {
        if (cam == null) return;
        float mitad = cam.orthographicSize * cam.aspect - 0.6f;
        float cx = cam.transform.position.x;
        Limitar(PlayerController.Instancia, cx - mitad, cx + mitad);
        Limitar(PlayerController.Jugador2, cx - mitad, cx + mitad);
    }

    static void Limitar(PlayerController p, float min, float max)
    {
        if (p == null) return;
        var pos = p.transform.position;
        if (pos.x >= min && pos.x <= max) return;
        pos.x = Mathf.Clamp(pos.x, min, max);
        p.transform.position = pos;
        var rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }
}
