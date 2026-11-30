using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

// Vista más limpia en los niveles (cada nivel es una estación: primavera, verano, otoño, invierno): menos cosas en pantalla y todo un poco más pequeño.
//  · Aleja la cámara (los personajes, mascotas y objetos se ven más pequeños y cabe más barrio).
//  · Achica los paneles del HUD (estado y misión).
//  · El minimapa solo aparece al mirar el celular (M o Tab).
//  · La franja de controles de abajo se oculta sola a los pocos segundos (siguen en Pausa > Controles).
// Se crea solo en todas las escenas: NO hay que agregarlo a ninguna escena.
// Para volver a la vista anterior basta con poner Activa = false.
public class VistaMinimalista : MonoBehaviour
{
    public static bool Activa = true;

    const float TamanoCamara = 4f;           // antes 3 (más grande = todo se ve más pequeño)
    const float BordeInferior = -1.6875f;    // borde de abajo del fondo (la calle), igual que antes
    const float EscalaPaneles = 0.75f;       // tamaño de los paneles del HUD
    const float SegundosControles = 8f;      // tiempo que se ve la franja de controles al empezar

    static VistaMinimalista instancia;
    RectTransform mapa;
    CanvasGroup grupoMapa;
    GameObject controles;
    float tiempoControles;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var go = new GameObject("VistaMinimalista");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<VistaMinimalista>();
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
        mapa = null;
        grupoMapa = null;
        controles = null;
        if (!Activa || FindAnyObjectByType<LevelManager>() == null) return;   // solo en los niveles
        AjustarCamara();
        AjustarHUD();
    }

    void AjustarCamara()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.orthographicSize = TamanoCamara;
        var p = cam.transform.position;
        cam.transform.position = new Vector3(p.x, BordeInferior + TamanoCamara, p.z);   // la calle sigue abajo

        // Al alejar la cámara se ve más cielo del que tiene el dibujo: se rellena con el color de arriba del fondo
        string fondo = "";
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.sprite != null && sr.sprite.name.StartsWith("Fondo_")) { fondo = sr.sprite.name; break; }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColorCielo(fondo);

        // Las estaciones ya traen su propio color: la luz global queda normal en todos los niveles
        // (antes el nivel 3 era de noche y tenía la luz más baja)
        foreach (var luz in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (luz.lightType == Light2D.LightType.Global) luz.intensity = 1f;
    }

    static Color ColorCielo(string fondo)
    {
        // Mismo color de la parte de arriba de cada fondo (si se cambian los fondos, actualizar aquí)
        // Los archivos conservan su nombre, pero ahora cada nivel es una estación del año.
        if (fondo.Contains("Atardecer")) return new Color32(40, 140, 230, 255);   // Nivel 2: verano
        if (fondo.Contains("Noche")) return new Color32(236, 196, 140, 255);      // Nivel 3: otoño
        if (fondo.Contains("Feria")) return new Color32(170, 196, 222, 255);      // Nivel 4: invierno
        return new Color32(120, 196, 240, 255);                                   // Nivel 1: primavera
    }

    void AjustarHUD()
    {
        var hud = GameObject.Find("HUD");
        if (hud == null) return;
        var c = hud.transform;

        foreach (var nombre in new[] { "PanelEstado", "PanelMision" })
        {
            var t = c.Find(nombre);
            if (t != null) t.localScale = Vector3.one * EscalaPaneles;
        }

        var m = c.Find("Mapa");
        if (m != null)
        {
            mapa = (RectTransform)m;
            grupoMapa = m.GetComponent<CanvasGroup>();
            if (grupoMapa == null) grupoMapa = m.gameObject.AddComponent<CanvasGroup>();
            grupoMapa.alpha = 0f;
            grupoMapa.blocksRaycasts = false;
        }

        var ctr = c.Find("Controles");
        if (ctr != null) { controles = ctr.gameObject; controles.SetActive(true); }
        tiempoControles = SegundosControles;
    }

    void Update()
    {
        if (!Activa) return;

        // Minimapa: visible solo mientras se mira el celular (y mientras se achica de vuelta)
        if (grupoMapa != null)
        {
            var j = PlayerController.Instancia;
            bool celular = j != null && j.UsandoCelular;
            bool visible = celular || mapa.localScale.x > 1.05f;
            grupoMapa.alpha = Mathf.MoveTowards(grupoMapa.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        }

        if (controles != null && tiempoControles > 0f)
        {
            tiempoControles -= Time.unscaledDeltaTime;
            if (tiempoControles <= 0f) controles.SetActive(false);
        }
    }
}
