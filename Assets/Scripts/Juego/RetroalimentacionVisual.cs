using UnityEngine;
using UnityEngine.UI;

// Momento 3 · Retroalimentación visual (guía, sección 2.2). Se crea sola en todas las escenas.
//   Acierto: borde verde suave + etiqueta "¡ACIERTO!" con el texto.
//   Error / daño: borde rojo suave + etiqueta "ERROR" con el motivo + pequeña sacudida de cámara.
//   Objeto recogido: etiqueta "+1 objeto".   Pista: etiqueta "PISTA" con el texto.
// No depende solo del color: siempre aparece una palabra (ACIERTO, ERROR, PISTA).
// Sin destellos rápidos (un solo fundido suave). Se puede desactivar en Opciones > "Sacudida y destellos".
[DefaultExecutionOrder(1000)]   // corre después de CameraFollow para poder sumar la sacudida
public class RetroalimentacionVisual : MonoBehaviour
{
    static RetroalimentacionVisual instancia;
    static Font fuente;

    Image borde;
    RectTransform etiqueta;
    Image fondoEtiqueta;
    Text textoEtiqueta;
    float tBorde, tEtiqueta, tSacudida;
    Color colorBorde;
    Transform camara;
    float baseY;

    const float DuracionBorde = 0.6f, DuracionEtiqueta = 1.6f, DuracionSacudida = 0.25f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var go = new GameObject("RetroalimentacionVisual");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<RetroalimentacionVisual>();
    }

    void Awake()
    {
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var cgo = new GameObject("CanvasRetro", typeof(Canvas), typeof(CanvasScaler));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // por encima del HUD, por debajo de la pausa
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = 0.5f;

        // Borde: cuatro franjas en los lados de la pantalla (no tapa el centro del juego)
        var bgo = new GameObject("Borde", typeof(RectTransform));
        bgo.transform.SetParent(cgo.transform, false);
        var brt = (RectTransform)bgo.transform;
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
        borde = Franja(brt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 26));   // abajo
        Franja(brt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 26));           // arriba
        Franja(brt, new Vector2(0, 0), new Vector2(0, 1), new Vector2(26, 0));           // izquierda
        Franja(brt, new Vector2(1, 0), new Vector2(1, 1), new Vector2(26, 0));           // derecha

        var ego = new GameObject("Etiqueta", typeof(RectTransform), typeof(Image));
        ego.transform.SetParent(cgo.transform, false);
        etiqueta = (RectTransform)ego.transform;
        etiqueta.anchorMin = etiqueta.anchorMax = new Vector2(0.5f, 0.5f);
        etiqueta.anchoredPosition = new Vector2(0, 200);
        etiqueta.sizeDelta = new Vector2(560, 64);
        fondoEtiqueta = ego.GetComponent<Image>();
        fondoEtiqueta.raycastTarget = false;
        var tgo = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Outline));
        tgo.transform.SetParent(ego.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(10, 4); trt.offsetMax = new Vector2(-10, -4);
        textoEtiqueta = tgo.GetComponent<Text>();
        textoEtiqueta.font = fuente;
        textoEtiqueta.fontSize = 24;
        textoEtiqueta.fontStyle = FontStyle.Bold;
        textoEtiqueta.alignment = TextAnchor.MiddleCenter;
        textoEtiqueta.color = Color.white;
        textoEtiqueta.raycastTarget = false;
        textoEtiqueta.horizontalOverflow = HorizontalWrapMode.Wrap;
        textoEtiqueta.verticalOverflow = VerticalWrapMode.Overflow;
        tgo.GetComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        ego.SetActive(false);
        PonerAlfaBorde(0f);

        GameEvents.OnAcierto += AlAcierto;
        GameEvents.OnError += AlError;
        GameEvents.OnDanio += AlDanio;
        GameEvents.OnItemRecogido += AlItem;
        GameEvents.OnPista += AlPista;
    }

    void OnDestroy()
    {
        GameEvents.OnAcierto -= AlAcierto;
        GameEvents.OnError -= AlError;
        GameEvents.OnDanio -= AlDanio;
        GameEvents.OnItemRecogido -= AlItem;
        GameEvents.OnPista -= AlPista;
    }

    Image Franja(RectTransform padre, Vector2 aMin, Vector2 aMax, Vector2 tam)
    {
        var go = new GameObject("Franja", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y == aMax.y ? aMin.y : 0.5f);
        rt.sizeDelta = tam; rt.anchoredPosition = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    // ------------------------------------------------------------ reacciones a eventos
    void AlAcierto(string texto) { Borde(new Color(0.3f, 0.9f, 0.45f)); Etiqueta("¡ACIERTO! " + texto, new Color(0.12f, 0.45f, 0.22f, 0.92f)); }
    void AlError(string motivo) { Borde(new Color(1f, 0.35f, 0.3f)); Etiqueta("ERROR: " + motivo, new Color(0.55f, 0.13f, 0.12f, 0.92f)); Sacudir(); }
    void AlDanio() { Borde(new Color(1f, 0.35f, 0.3f)); Sacudir(); }
    void AlItem(string nombre, int cantidad) { Etiqueta("+" + cantidad + " " + nombre, new Color(0.55f, 0.38f, 0.05f, 0.9f)); }
    void AlPista(string texto) { Etiqueta("PISTA: " + texto, new Color(0.15f, 0.3f, 0.55f, 0.94f), 3.5f); }

    void Borde(Color c)
    {
        if (!OpcionesJuego.EfectosPantalla) return;
        colorBorde = c;
        tBorde = DuracionBorde;
    }

    void Etiqueta(string texto, Color fondo, float duracion = DuracionEtiqueta)
    {
        textoEtiqueta.text = texto;
        fondoEtiqueta.color = fondo;
        tEtiqueta = duracion;
        etiqueta.gameObject.SetActive(true);
        etiqueta.localScale = Vector3.one * 0.85f;
    }

    void Sacudir()
    {
        if (!OpcionesJuego.EfectosPantalla || Camera.main == null) return;
        if (tSacudida <= 0f) { camara = Camera.main.transform; baseY = camara.position.y; }
        tSacudida = DuracionSacudida;
    }

    void PonerAlfaBorde(float a)
    {
        foreach (var img in borde.transform.parent.GetComponentsInChildren<Image>())
            img.color = new Color(colorBorde.r, colorBorde.g, colorBorde.b, a);
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        if (tBorde > 0f)
        {
            tBorde -= dt;
            PonerAlfaBorde(Mathf.Clamp01(tBorde / DuracionBorde) * 0.35f);   // un solo fundido, sin parpadeo
        }

        if (tEtiqueta > 0f)
        {
            tEtiqueta -= dt;
            etiqueta.localScale = Vector3.one * Mathf.MoveTowards(etiqueta.localScale.x, 1f, dt * 2f);
            if (tEtiqueta <= 0f) etiqueta.gameObject.SetActive(false);
        }

        if (tSacudida > 0f && camara != null && Time.timeScale > 0f)
        {
            tSacudida -= Time.deltaTime;
            var p = camara.position;
            if (tSacudida > 0f)
            {
                float f = 0.12f * (tSacudida / DuracionSacudida);
                p.x += Random.Range(-f, f);
                p.y = baseY + Random.Range(-f, f);
            }
            else p.y = baseY;   // vuelve a su altura original
            camara.position = p;
        }
    }
}
