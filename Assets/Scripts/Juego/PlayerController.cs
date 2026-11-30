using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Control de la rescatista: caminar, correr, saltar, interactuar (E) y mirar el mapa en el celular (M).
// Tiene 3 corazones de vida y una barra de poder (energía).
// En modo 2 jugadores cada rescatista tiene SUS PROPIOS corazones y su propio poder.
// Si una se queda sin corazones cae al suelo; la compañera la levanta acercándose a ella.
// Solo se pierde el nivel si las dos quedan sin corazones al mismo tiempo.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instancia;   // jugadora principal (Jugador 1)
    public static PlayerController Jugador2;    // solo existe en el modo 2 jugadores (ModoCooperativo.cs)

    [Header("Modo 2 jugadores")]
    [Tooltip("0 = un jugador (flechas o A/W/D) · 1 = Jugador 1 (flechas) · 2 = Jugador 2 (A/W/D)")]
    public int numeroJugador = 0;
    [Tooltip("-1 = usa la rescatista elegida en el menú")]
    public int indicePersonaje = -1;

    [Header("Personajes elegibles (Sofi, Luna, Mía)")]
    public RuntimeAnimatorController[] personajes;

    [Header("Movimiento")]
    public float velocidad = 3f;
    public float multiplicadorCorrer = 1.8f;
    public float fuerzaSalto = 9f;
    public float limiteX = 14.8f;

    [Header("Vidas y poder")]
    public int vidasMax = 3;
    public float poderMax = 100f;
    public float regeneracionPoder = 10f;
    public float gastoCorrer = 20f;
    public float costoSalto = 10f;
    public float costoRescate = 15f;

    public int Vidas { get; private set; }
    public float Poder { get; private set; }
    public bool UsandoCelular { get; private set; }
    public bool Derrotada { get { return Vidas <= 0; } }
    public Interactuable Objetivo { get; private set; }
    public bool Corriendo { get; private set; }   // corre o salta: asusta a las mascotas miedosas
    public bool MiraDerecha { get { return !sr.flipX; } }

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    LevelManager nivel;
    readonly HashSet<Interactuable> cercanos = new HashSet<Interactuable>();
    float tiempoAccion;
    bool mapaFijo; // Tab deja el mapa abierto
    float invulnerable;
    float tiempoAyuda;   // segundos que la compañera lleva junto a ella para levantarla
    public const float DistanciaAyuda = 1.3f;
    public const float SegundosAyuda = 1.2f;
    string estadoActual = "";

    void Awake()
    {
        if (numeroJugador == 2) Jugador2 = this; else Instancia = this;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        AplicarPersonaje();
        Vidas = vidasMax;
        Poder = poderMax;
    }

    void AplicarPersonaje()
    {
        int i = indicePersonaje >= 0 ? indicePersonaje : SeleccionPersonaje.Indice;
        if (personajes != null && i < personajes.Length && personajes[i] != null)
            anim.runtimeAnimatorController = personajes[i];
        else
        {
            // Rescatistas nuevas (p. ej. Tomás) se cargan de Assets/Resources/Personajes/
            var extra = Resources.Load<RuntimeAnimatorController>("Personajes/Rescatista_" + QuitarTildes(SeleccionPersonaje.Nombres[i]));
            if (extra != null) anim.runtimeAnimatorController = extra;
        }
        if (i == 1) velocidad *= 1.2f;            // Luna: veloz
        if (i == 2) regeneracionPoder *= 1.5f;    // Mía: enérgica
        if (i == 3) gastoCorrer *= 0.7f;          // Tomás: resistente
    }

    static string QuitarTildes(string s)
    {
        return s.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u");
    }

    void Start()
    {
        nivel = LevelManager.Instancia;
        ActualizarHUD();
    }

    bool EnSuelo
    {
        get { return transform.position.y < 0.1f && Mathf.Abs(rb.linearVelocity.y) < 0.05f; }
    }

    void Update()
    {
        if (OpcionesJuego.BloqueaEntrada) return;   // juego en pausa
        float dt = Time.deltaTime;
        var k = Keyboard.current;

        if (invulnerable > 0f)
        {
            invulnerable -= dt;
            sr.enabled = invulnerable <= 0f || Mathf.FloorToInt(invulnerable * 12f) % 2 == 0;
        }
        else sr.enabled = true;

        UsandoCelular = false;
        Objetivo = null;

        if (Derrotada)
        {
            Frenar();
            Corriendo = false;
            Reproducir("Player_Derrota");
            // Una jugadora caída también puede pasar el texto de los diálogos
            if (UIJuego.PanelAbierto && numeroJugador != 2 && k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
            {
                Sonidos.Tocar("dialogo");
                UIJuego.Instancia.Avanzar();
            }
            EsperarAyuda(dt);
            return;
        }
        if (nivel != null && !nivel.Jugando) { Frenar(); Reproducir("Player_Idle"); return; }

        // Durante un minijuego de cuidado la rescatista se queda agachada atendiendo a la mascota
        if (MiniJuego.Activo)
        {
            Frenar();
            Corriendo = false;
            Reproducir("Player_Rescatar");
            return;
        }

        // Con un diálogo o cartel abierto la jugadora se queda quieta y E / Espacio avanzan el texto
        if (UIJuego.PanelAbierto)
        {
            Frenar();
            Reproducir("Player_Idle");
            // En modo 2 jugadores solo la Jugadora 1 avanza el texto (si no, se saltarían líneas)
            if (numeroJugador != 2 && k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
            {
                Sonidos.Tocar("dialogo");
                UIJuego.Instancia.Avanzar();
            }
            return;
        }

        if (tiempoAccion > 0f)
        {
            tiempoAccion -= dt;
            Frenar();
            Reproducir("Player_Rescatar");
            RecuperarPoder(dt);
            ActualizarHUD();
            return;
        }

        Objetivo = BuscarObjetivo();

        float x = 0f;
        bool correr = false, saltar = false, interactuar = false;
        if (k != null && numeroJugador == 0)
        {
            // Un jugador: flechas o A/W/D
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) x -= 1f;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) x += 1f;
            correr = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            saltar = k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
            interactuar = k.eKey.wasPressedThisFrame;
            if (k.tabKey.wasPressedThisFrame) mapaFijo = !mapaFijo;
            UsandoCelular = k.mKey.isPressed || mapaFijo;
        }
        else if (k != null && numeroJugador == 1)
        {
            // Jugador 1: ← → caminar · ↑ saltar · Enter hablar/cuidar · Shift derecho correr · M/Tab mapa
            if (k.leftArrowKey.isPressed) x -= 1f;
            if (k.rightArrowKey.isPressed) x += 1f;
            correr = k.rightShiftKey.isPressed;
            saltar = k.upArrowKey.wasPressedThisFrame;
            interactuar = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if (k.tabKey.wasPressedThisFrame) mapaFijo = !mapaFijo;
            UsandoCelular = k.mKey.isPressed || mapaFijo;
        }
        else if (k != null && numeroJugador == 2)
        {
            // Jugador 2: A D caminar · W saltar · E hablar/cuidar · Shift izquierdo correr
            if (k.aKey.isPressed) x -= 1f;
            if (k.dKey.isPressed) x += 1f;
            correr = k.leftShiftKey.isPressed;
            saltar = k.wKey.wasPressedThisFrame;
            interactuar = k.eKey.wasPressedThisFrame;
        }

        correr = correr && x != 0f && !UsandoCelular && Poder > 1f;
        Corriendo = correr || !EnSuelo;
        if (correr) Poder -= gastoCorrer * dt;
        else RecuperarPoder(dt);
        Poder = Mathf.Clamp(Poder, 0f, poderMax);

        // Tecla E: solo actúa si hay algo dentro del área de interacción (si no, no pasa nada)
        if (interactuar && EnSuelo && Objetivo != null)
        {
            Objetivo.Interactuar(this);
            if (UIJuego.PanelAbierto) { Frenar(); return; }
        }

        if (saltar && EnSuelo && !UsandoCelular)
        {
            if (Poder >= costoSalto)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerzaSalto);
                Poder -= costoSalto;
                Sonidos.Tocar("salto");
            }
            else if (nivel != null) nivel.Mensaje("Sin poder para saltar. Descansa un momento.", 1.5f);
        }

        float v = velocidad * (correr ? multiplicadorCorrer : 1f) * (UsandoCelular ? 0.6f : 1f);
        rb.linearVelocity = new Vector2(x * v, rb.linearVelocity.y);

        if (Mathf.Abs(transform.position.x) > limiteX)
        {
            transform.position = new Vector3(Mathf.Sign(transform.position.x) * limiteX, transform.position.y, 0f);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (x != 0f) sr.flipX = x < 0f; // el sprite original mira a la derecha

        if (!EnSuelo) Reproducir("Player_Saltar");
        else if (UsandoCelular) Reproducir(x != 0f ? "Player_Celular" : "Player_CelularQuieta");
        else if (x != 0f) Reproducir(correr ? "Player_Run" : "Player_Walk");
        else Reproducir("Player_Idle");

        ActualizarHUD();
    }

    Interactuable BuscarObjetivo()
    {
        Interactuable mejor = null;
        float mejorDist = float.MaxValue;
        cercanos.RemoveWhere(c => c == null);
        foreach (var c in cercanos)
        {
            if (!c.isActiveAndEnabled || !c.PuedeInteractuar) continue;
            float d = Mathf.Abs(c.transform.position.x - transform.position.x);
            if (d < mejorDist) { mejorDist = d; mejor = c; }
        }
        return mejor;
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        var i = otro.GetComponent<Interactuable>();
        if (i != null) cercanos.Add(i);
    }

    void OnTriggerExit2D(Collider2D otro)
    {
        var i = otro.GetComponent<Interactuable>();
        if (i != null) cercanos.Remove(i);
    }

    void OnTriggerStay2D(Collider2D otro)
    {
        var obstaculo = otro.GetComponent<Obstaculo>();
        if (obstaculo != null) RecibirDanio(obstaculo.danio);
    }

    void RecuperarPoder(float dt)
    {
        Poder = Mathf.Min(poderMax, Poder + regeneracionPoder * dt);
    }

    void Frenar()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // Animación de agacharse (rescatar, curar, alimentar, bañar, entregar)
    public void HacerAccion(float segundos)
    {
        tiempoAccion = segundos;
    }

    // Curar, alimentar o bañar a una mascota: gasta poder y un objeto del inventario.
    public void IntentarCuidar(Mascota mascota)
    {
        if (nivel == null) return;
        if (Poder < costoRescate)
        {
            nivel.Mensaje("Te falta poder para ayudarla. Descansa un momento.", 1.5f);
            return;
        }
        if (!nivel.CuidarMascota(mascota, transform)) return;
        Poder -= costoRescate;
    }

    public void RecibirDanio(int danio)
    {
        if (invulnerable > 0f || Derrotada) return;
        if (nivel != null && (!nivel.Jugando || UIJuego.PanelAbierto || MiniJuego.Activo || nivel.sinDanio)) return;
        Vidas = Mathf.Max(0, Vidas - danio);   // cada jugadora pierde solo sus propios corazones
        invulnerable = 1.5f;
        Sonidos.Tocar("dano");
        GameEvents.Danio();
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 4f);
        ActualizarHUD();
        if (nivel == null) return;

        var otra = Companera();
        if (Derrotada)
        {
            tiempoAyuda = 0f;
            if (otra == null) nivel.PerderNivel("¡Perdiste tus tres corazones!");
            else if (otra.Derrotada) nivel.PerderNivel("¡Las dos rescatistas se quedaron sin corazones!");
            else nivel.Mensaje("¡J" + numeroJugador + " se quedó sin corazones! J" + otra.numeroJugador + ": acércate a ella para ayudarla a levantarse.", 4f);
        }
        else nivel.Mensaje(numeroJugador == 0
            ? "¡Auch! Perdiste un corazón. Salta los obstáculos con Espacio."
            : "¡Auch! J" + numeroJugador + " perdió un corazón (le quedan " + Vidas + "). J1 salta con ↑ y J2 con W.", 1.8f);
    }

    // Modo 2 jugadores: la jugadora caída se levanta cuando su compañera se queda a su lado un momento
    void EsperarAyuda(float dt)
    {
        var otra = Companera();
        if (otra == null || otra.Derrotada || nivel == null || !nivel.Jugando || MiniJuego.Activo) { tiempoAyuda = 0f; return; }
        if (Mathf.Abs(otra.transform.position.x - transform.position.x) <= DistanciaAyuda)
        {
            tiempoAyuda += dt;
            if (tiempoAyuda >= SegundosAyuda) Revivir(1);
        }
        else tiempoAyuda = 0f;
    }

    // Vuelve a ponerse de pie con algunos corazones (y un momento sin recibir daño)
    public void Revivir(int corazones)
    {
        Vidas = Mathf.Clamp(corazones, 1, vidasMax);
        invulnerable = 2f;
        tiempoAyuda = 0f;
        estadoActual = "";
        Sonidos.Tocar("curado");
        ActualizarHUD();
        string quien = numeroJugador == 0 ? "Te levantaste" : "J" + numeroJugador + " se levantó";
        if (nivel != null) nivel.Mensaje("¡" + quien + " con " + Vidas + (Vidas == 1 ? " corazón" : " corazones") + "! El trabajo en equipo salva el día.", 2.5f);
    }

    // La otra jugadora del equipo (null si se juega solo)
    PlayerController Companera()
    {
        if (numeroJugador == 1) return Jugador2;
        if (numeroJugador == 2) return Instancia;
        return null;
    }

    // Devuelve una jugadora que esté corriendo o saltando cerca de x (para las mascotas miedosas)
    public static PlayerController CorriendoCerca(float x, float distancia)
    {
        if (Instancia != null && Instancia.Corriendo && Mathf.Abs(Instancia.transform.position.x - x) < distancia) return Instancia;
        if (Jugador2 != null && Jugador2.Corriendo && Mathf.Abs(Jugador2.transform.position.x - x) < distancia) return Jugador2;
        return null;
    }

    void OnDestroy()
    {
        if (Jugador2 == this) Jugador2 = null;
    }

    void ActualizarHUD()
    {
        var ui = UIJuego.Instancia;
        if (ui == null) return;
        ui.ActualizarVidas(Vidas, numeroJugador);              // cada jugadora tiene su fila de corazones
        ui.ActualizarPoder(Poder / poderMax, numeroJugador);   // y su propia barra de poder
    }

    void Reproducir(string estado)
    {
        if (estado == estadoActual || anim == null) return;
        estadoActual = estado;
        anim.Play(estado, 0, 0f);
    }
}
