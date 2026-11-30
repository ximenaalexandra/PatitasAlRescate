using System;
using UnityEngine;
using UnityEngine.UI;

// Interfaz del nivel: diálogo, información, nube de consejos, corazones, poder, inventario y recorrido de niveles.
public class UIJuego : MonoBehaviour
{
    public static UIJuego Instancia;
    public static bool PanelAbierto { get { return Instancia != null && (Instancia.dialogoActivo || Instancia.infoActiva); } }
    public static bool NubeVisible { get { return Instancia != null && Instancia.nube != null && Instancia.nube.gameObject.activeSelf; } }

    [Header("Panel de diálogo")]
    public GameObject panelDialogo;
    public Text textoNombre;
    public Text textoDialogo;

    [Header("Panel de información (carteles)")]
    public GameObject panelInfo;
    public Text textoTituloInfo;
    public Text textoInfo;

    [Header("Vidas, poder e inventario")]
    public Image[] corazones;
    public Sprite corazonLleno;
    public Sprite corazonVacio;
    public RectTransform barraPoder;
    public Image[] ranuras;
    public Text textoItems;
    public Text textoMision;

    [Header("Nube de consejos")]
    public RectTransform nube;
    public Text textoTituloNube;
    public Text textoNube;
    public float duracionNube = 9f;

    [Header("Recorrido de niveles")]
    public Image[] fichasNivel;
    public GameObject[] marcasCompletado;
    public Color colorActual = new Color(1f, 0.78f, 0.3f);
    public Color colorCompletado = new Color(0.35f, 0.75f, 0.45f);

    DialogueLine[] lineas;
    int indice;
    Action alTerminar;
    bool dialogoActivo;
    bool infoActiva;
    Transform objetivoNube;
    float tiempoNube;
    RectTransform canvasRt;

    void Awake()
    {
        Instancia = this;
        if (panelDialogo != null) panelDialogo.SetActive(false);
        if (panelInfo != null) panelInfo.SetActive(false);
        if (nube != null) nube.gameObject.SetActive(false);
        canvasRt = (RectTransform)transform;
    }

    // Nube con el consejo: aparece sobre la mascota que se acaba de cuidar y se cierra sola.
    public void MostrarNube(Transform sobre, string titulo, string texto)
    {
        if (nube == null) return;
        objetivoNube = sobre;
        textoTituloNube.text = titulo;
        textoNube.text = texto;
        tiempoNube = duracionNube;
        nube.gameObject.SetActive(true);
        nube.SetAsLastSibling();
        nube.localScale = Vector3.one * 0.2f;
        Sonidos.Tocar("nube");
        PosicionarNube();
    }

    public void OcultarNube()
    {
        if (nube != null) nube.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (nube == null || !nube.gameObject.activeSelf) return;
        tiempoNube -= Time.deltaTime;
        if (tiempoNube <= 0f || objetivoNube == null) { OcultarNube(); return; }
        float s = Mathf.Min(1f, nube.localScale.x + Time.deltaTime * 5f);
        nube.localScale = new Vector3(s, s, 1f);
        PosicionarNube();
    }

    void PosicionarNube()
    {
        var cam = Camera.main;
        if (cam == null || objetivoNube == null) return;
        Vector3 pantalla = cam.WorldToScreenPoint(objetivoNube.position + Vector3.up * 0.9f);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, pantalla, null, out local);
        Vector2 tam = canvasRt.rect.size;
        float medio = nube.rect.width * 0.5f + 10f;
        local.x = Mathf.Clamp(local.x, -tam.x * 0.5f + medio, tam.x * 0.5f - medio);
        local.y = Mathf.Clamp(local.y, -tam.y * 0.5f + 60f, tam.y * 0.5f - nube.rect.height - 152f);
        nube.anchoredPosition = local;
    }

    public void MarcarNivelCompletado(int numero)
    {
        int i = numero - 1;
        if (fichasNivel == null || i < 0 || i >= fichasNivel.Length) return;
        fichasNivel[i].color = colorCompletado;
        if (marcasCompletado != null && i < marcasCompletado.Length && marcasCompletado[i] != null) marcasCompletado[i].SetActive(true);
    }

    // Devuelve false si ya hay un panel abierto (evita diálogos duplicados).
    public bool MostrarDialogo(DialogueLine[] nuevas, Action fin)
    {
        if (PanelAbierto || nuevas == null || nuevas.Length == 0) return false;
        lineas = nuevas;
        indice = 0;
        alTerminar = fin;
        dialogoActivo = true;
        panelDialogo.SetActive(true);
        MostrarLinea();
        return true;
    }

    void MostrarLinea()
    {
        var l = lineas[indice];
        textoNombre.text = Reemplazar(l.speakerName);
        textoNombre.color = l.nameColor.a > 0f ? l.nameColor : Color.white;
        textoDialogo.text = Reemplazar(l.text);
    }

    static string Reemplazar(string s)
    {
        return string.IsNullOrEmpty(s) ? "" : s.Replace("{jugadora}", SeleccionPersonaje.Nombre);
    }

    public void MostrarInfo(string titulo, string texto)
    {
        if (PanelAbierto) return;
        infoActiva = true;
        panelInfo.SetActive(true);
        textoTituloInfo.text = titulo;
        textoInfo.text = texto;
    }

    // Se llama al pulsar E, Espacio o Enter con un panel abierto.
    public void Avanzar()
    {
        if (infoActiva)
        {
            infoActiva = false;
            panelInfo.SetActive(false);
            return;
        }
        if (!dialogoActivo) return;
        indice++;
        if (indice < lineas.Length)
        {
            MostrarLinea();
            return;
        }
        dialogoActivo = false;
        panelDialogo.SetActive(false);
        var fin = alTerminar;
        alTerminar = null;
        if (fin != null) fin();
    }

    // jugador: 0 = un jugador · 1 = J1 · 2 = J2 (cada una con su propia fila de corazones)
    public void ActualizarVidas(int vidas, int jugador = 0)
    {
        var fila = jugador == 2 ? corazonesJ2 : corazones;
        if (fila == null) return;
        for (int i = 0; i < fila.Length; i++)
            if (fila[i] != null) fila[i].sprite = i < vidas ? corazonLleno : corazonVacio;
    }

    public void ActualizarPoder(float fraccion, int jugador = 0)
    {
        var barra = jugador == 2 ? barraPoderJ2 : barraPoder;
        if (barra != null) barra.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1f);
    }

    // ───── Modo 2 jugadores: HUD con corazones y poder separados para J1 y J2 ─────
    public static readonly Color ColorJ1 = new Color(1f, 0.82f, 0.3f);
    public static readonly Color ColorJ2 = new Color(0.45f, 0.85f, 1f);
    const float DesplazamientoJ2 = 220f;   // la fila de J2 va a la derecha de la de J1

    Image[] corazonesJ2;
    RectTransform barraPoderJ2;
    GameObject etiquetaJ2, marcoJ2;
    Text etiquetaVidas;
    string textoVidasOriginal;
    Color colorEtiquetaOriginal, colorPoderOriginal;
    RectTransform marcoJ1;
    Vector2 marcoJ1OffsetMax;
    bool dosJugadoresListo;

    public void ModoDosJugadores(bool activo)
    {
        if (corazones == null || corazones.Length == 0 || corazones[0] == null) return;
        var fila = corazones[0].rectTransform.parent;
        if (etiquetaVidas == null)
        {
            var t = fila.Find("EtiquetaVidas");
            if (t != null) etiquetaVidas = t.GetComponent<Text>();
            if (etiquetaVidas != null) { textoVidasOriginal = etiquetaVidas.text; colorEtiquetaOriginal = etiquetaVidas.color; }
            if (barraPoder != null)
            {
                marcoJ1 = barraPoder.parent != null ? barraPoder.parent.parent as RectTransform : null;
                if (marcoJ1 != null) marcoJ1OffsetMax = marcoJ1.offsetMax;
                var img = barraPoder.GetComponent<Image>();
                if (img != null) colorPoderOriginal = img.color;
            }
        }

        if (activo && !dosJugadoresListo)
        {
            // Corazones de J2: copia de la fila de J1, corrida a la derecha
            corazonesJ2 = new Image[corazones.Length];
            for (int i = 0; i < corazones.Length; i++)
            {
                var c = Instantiate(corazones[i].gameObject, fila);
                c.name = "CorazonJ2_" + (i + 1);
                ((RectTransform)c.transform).anchoredPosition += new Vector2(DesplazamientoJ2, 0f);
                corazonesJ2[i] = c.GetComponent<Image>();
            }
            if (etiquetaVidas != null)
            {
                etiquetaJ2 = Instantiate(etiquetaVidas.gameObject, fila);
                etiquetaJ2.name = "EtiquetaJ2";
                ((RectTransform)etiquetaJ2.transform).anchoredPosition += new Vector2(DesplazamientoJ2, 0f);
                var t2 = etiquetaJ2.GetComponent<Text>();
                t2.text = "J2";
                t2.color = ColorJ2;
            }
            // Barra de poder partida en dos: mitad izquierda J1, mitad derecha J2
            if (marcoJ1 != null)
            {
                var bp = (RectTransform)marcoJ1.parent;
                float ancho = bp.rect.width - marcoJ1.offsetMin.x + marcoJ1OffsetMax.x;
                float mitad = ancho * 0.5f - 4f;
                marcoJ2 = Instantiate(marcoJ1.gameObject, bp);
                marcoJ2.name = "MarcoJ2";
                var rt2 = (RectTransform)marcoJ2.transform;
                rt2.offsetMin = new Vector2(marcoJ1.offsetMin.x + mitad + 8f, marcoJ1.offsetMin.y);
                rt2.offsetMax = marcoJ1OffsetMax;
                marcoJ1.offsetMax = new Vector2(marcoJ1OffsetMax.x - mitad - 8f, marcoJ1OffsetMax.y);
                barraPoderJ2 = marcoJ2.transform.Find(barraPoder.parent.name + "/" + barraPoder.name) as RectTransform;   // Marco > Area > Valor
                var imgJ2 = barraPoderJ2 != null ? barraPoderJ2.GetComponent<Image>() : null;
                if (imgJ2 != null) imgJ2.color = ColorJ2;
                var imgJ1 = barraPoder.GetComponent<Image>();
                if (imgJ1 != null) imgJ1.color = ColorJ1;
            }
            if (etiquetaVidas != null) { etiquetaVidas.text = "J1"; etiquetaVidas.color = ColorJ1; }
            dosJugadoresListo = true;
        }
        else if (!activo && dosJugadoresListo)
        {
            if (corazonesJ2 != null) foreach (var c in corazonesJ2) if (c != null) Destroy(c.gameObject);
            if (etiquetaJ2 != null) Destroy(etiquetaJ2);
            if (marcoJ2 != null) Destroy(marcoJ2);
            corazonesJ2 = null; barraPoderJ2 = null;
            if (marcoJ1 != null) marcoJ1.offsetMax = marcoJ1OffsetMax;
            var imgJ1 = barraPoder != null ? barraPoder.GetComponent<Image>() : null;
            if (imgJ1 != null) imgJ1.color = colorPoderOriginal;
            if (etiquetaVidas != null) { etiquetaVidas.text = textoVidasOriginal; etiquetaVidas.color = colorEtiquetaOriginal; }
            dosJugadoresListo = false;
        }
    }

    public void ActualizarInventario(string nombre, int cantidad, int total, Sprite icono)
    {
        if (textoItems != null) textoItems.text = nombre + ": " + cantidad;
        for (int i = 0; i < ranuras.Length; i++)
        {
            ranuras[i].gameObject.SetActive(i < total);
            ranuras[i].sprite = icono;
            ranuras[i].color = i < cantidad ? Color.white : new Color(0f, 0f, 0f, 0.45f);
        }
    }
}
