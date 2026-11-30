using System.Collections.Generic;
using UnityEngine;

public enum Estacion { Primavera, Verano, Otono, Invierno }

// Cada nivel es una estación del año y las emergencias de las mascotas cambian con ella:
//   Nivel 1 · PRIMAVERA  → picaduras de abeja y espinas de rosal (curar)
//   Nivel 2 · VERANO     → calor y sed: riesgo de golpe de calor (agua, sombra y comida)
//   Nivel 3 · OTOÑO      → lluvias y barro: mascotas mojadas que pueden resfriarse (limpiar y secar)
//   Nivel 4 · INVIERNO   → frío: abrigarlas antes de entregarlas en adopción
// Las mecánicas (objetos, minijuegos, iconos) siguen siendo las mismas; cambian la situación,
// los pasos de cada minijuego, los mensajes, la misión y los consejos.
public static class Estaciones
{
    public static Estacion Actual
    {
        get
        {
            int n = LevelManager.Instancia != null ? LevelManager.Instancia.numeroNivel : 1;
            return (Estacion)Mathf.Clamp(n - 1, 0, 3);
        }
    }

    public static readonly string[] NombresNiveles =
    {
        "Primavera: picaduras y espinas", "Verano: calor y sed", "Otoño: lluvia y barro", "Invierno: feria de adopción"
    };

    public static string NombreNivel(int numero)
    {
        return NombresNiveles[Mathf.Clamp(numero - 1, 0, 3)];
    }

    // Cada mascota tiene una de dos variantes de la emergencia (siempre la misma para esa mascota)
    static int Variante(string nombre)
    {
        int h = 0;
        foreach (char c in nombre) h += c;
        return h % 2;
    }

    // ---------------- Textos de la emergencia ----------------

    // "Presiona E para ..."
    public static string Accion(Necesidad n, string nombre)
    {
        switch (Actual)
        {
            case Estacion.Primavera:
                if (n == Necesidad.Herida) return Variante(nombre) == 0 ? "curar la picadura de abeja de " + nombre : "sacarle la espina a " + nombre;
                break;
            case Estacion.Verano:
                if (n == Necesidad.Hambre) return "darle sombra, agua y comida a " + nombre;
                break;
            case Estacion.Otono:
                if (n == Necesidad.Sucia) return "limpiar el barro y secar a " + nombre;
                break;
        }
        switch (n)
        {
            case Necesidad.Herida: return "curar las heridas de " + nombre;
            case Necesidad.Hambre: return "darle de comer a " + nombre;
            case Necesidad.Sucia: return "bañar a " + nombre;
        }
        return "acariciar a " + nombre;
    }

    // Título del minijuego: "Curar a Toby (perro)"
    public static string TituloCuidado(Necesidad n, string nombre)
    {
        switch (Actual)
        {
            case Estacion.Primavera: return (Variante(nombre) == 0 ? "Picadura de abeja: " : "Espina de rosal: ") + nombre;
            case Estacion.Verano: return "Golpe de calor: " + nombre;
            case Estacion.Otono: return "Empapado de lluvia y barro: " + nombre;
        }
        return (n == Necesidad.Herida ? "Curar a " : n == Necesidad.Hambre ? "Alimentar a " : "Bañar a ") + nombre;
    }

    // "¡Toby ... !" al terminar el cuidado
    public static string Hecho(Necesidad n, string nombre)
    {
        switch (Actual)
        {
            case Estacion.Primavera: return Variante(nombre) == 0 ? " ya no tiene la picadura inflamada" : " ya no tiene la espina clavada";
            case Estacion.Verano: return " ya está a la sombra, tomó agua y comió";
            case Estacion.Otono: return " ya está limpio, seco y calientito";
        }
        return n == Necesidad.Herida ? " ya tiene sus heridas curadas" : n == Necesidad.Hambre ? " ya comió y está feliz" : " ya se bañó y huele delicioso";
    }

    // Texto de la misión (arriba en el HUD)
    public static string VerboMision(TipoNivel tipo)
    {
        switch (Actual)
        {
            case Estacion.Primavera: return "cura las picaduras y espinas de las mascotas";
            case Estacion.Verano: return "salva del calor a las mascotas con sed";
            case Estacion.Otono: return "limpia y seca a las mascotas mojadas";
            case Estacion.Invierno: return "abriga a las mascotas y llévalas con una familia";
        }
        return "cuida a las mascotas";
    }

    // Línea con la que la guía presenta la emergencia de la estación (se agrega al inicio de su diálogo)
    public static string IntroGuia()
    {
        switch (Actual)
        {
            case Estacion.Primavera:
                return "¡Llegó la primavera! Con las flores salen las abejas y los rosales están llenos de espinas: varias mascotas se lastimaron jugando en los jardines.";
            case Estacion.Verano:
                return "¡Qué calor hace este verano! Las mascotas de la calle tienen mucha sed y hambre, y con este sol pueden sufrir un golpe de calor.";
            case Estacion.Otono:
                return "Llegó el otoño con sus lluvias. Las mascotas quedaron empapadas y llenas de barro y hojas; si no las secamos se pueden resfriar.";
            case Estacion.Invierno:
                return "¡Llegó el invierno y hace mucho frío! Antes de entregar cada mascota a su nueva familia, ponle su abriguito para que no tiemble.";
        }
        return "";
    }

    // ---------------- Pasos de los minijuegos ----------------

    // Devuelve null si la estación no cambia los pasos (se usan los de siempre)
    public static List<MiniJuego.Paso> PasosCuidado(Necesidad n, Especie e, int d, string nombre)
    {
        var l = new List<MiniJuego.Paso>();
        bool gato = e == Especie.Gato;
        switch (Actual)
        {
            case Estacion.Primavera:
                if (n != Necesidad.Herida) return null;
                bool abeja = Variante(nombre) == 0;
                // Ajuste por pruebas con usuarios (H1): "alcohol" y "medicamentos para personas" siguen saliendo como incorrectas
                l.Add(MiniJuego.CrearOpcion(abeja ? "¿Qué haces con la picadura?" : "¿Qué haces con la espina?",
                    abeja ? "Sacar el aguijón raspando con una tarjeta" : "Sacarla despacio con pinzas limpias",
                    new[] { "Ponerle alcohol", "Pastillas o pomada para personas" },
                    abeja ? "El aguijón se saca raspando de lado, sin apretarlo. Nunca uses alcohol ni medicamentos para personas: arden y pueden ser tóxicos."
                          : "La espina se saca despacio con pinzas limpias y luego se lava con suero fisiológico. El alcohol y los medicamentos para personas les hacen daño.",
                    13f - 2f * d));
                l.Add(new MiniJuego.Paso
                {
                    tipo = MiniJuego.Tipo.Secuencia, nombre = abeja ? "Lavar la picadura con suero fisiológico" : "Lavar la herida con suero fisiológico",
                    largo = 3 + d, tiempo = 8f - d, fallosPermitidos = d >= 3 ? 0 : 1, instruccion = "Repite las flechas en orden (← ↑ → ↓ o A W D S)."
                });
                l.Add(new MiniJuego.Paso
                {
                    tipo = MiniJuego.Tipo.Tiempo, nombre = abeja ? "Poner una compresa fría para bajar la hinchazón" : "Poner la venda",
                    aciertos = d, velocidad = 0.6f + 0.3f * d, ancho = 0.26f - 0.05f * d,
                    fallosPermitidos = d >= 3 ? 1 : 2, instruccion = "Pulsa ESPACIO cuando la marca esté sobre la zona verde."
                });
                return l;

            case Estacion.Verano:
                if (n != Necesidad.Hambre) return null;
                l.Add(MiniJuego.CrearOpcion("Tiene mucho calor: ¿qué haces primero?", "Llevarlo a la sombra y darle agua fresca",
                    new[] { "Dejarlo al sol para que se seque", "Darle gaseosa bien fría", "Encerrarlo en un carro con las ventanas cerradas" },
                    "Con calor un perro o un gato puede sufrir un golpe de calor. Lo primero es sombra y agua fresca (no helada). Nunca lo dejes en un carro cerrado.",
                    12f - 2f * d));
                l.Add(new MiniJuego.Paso
                {
                    tipo = MiniJuego.Tipo.Llenar, nombre = "Servir agua fresca en su plato", velocidad = 0.3f + 0.12f * d, ancho = 0.22f - 0.04f * d,
                    meta = Random.Range(0.45f, 0.75f), instruccion = "Mantén ESPACIO para servir y suéltalo justo en la zona verde."
                });
                if (gato)
                    l.Add(MiniJuego.CrearOpcion("Ahora, su comida", "Alimento para gato", new[] { "Leche de vaca", "Concentrado para perro", "Chocolate", "Atún con sal y cebolla" },
                        "Los gatos necesitan alimento para gato: tiene taurina. La leche, la comida de perro y el chocolate les hacen daño.", 12f - 2f * d));
                else
                    l.Add(MiniJuego.CrearOpcion("Ahora, su comida", "Concentrado para perro", new[] { "Chocolate", "Uvas", "Huesos cocinados", "Sobras con cebolla" },
                        "Chocolate, uvas, cebolla y huesos cocinados son peligrosos. Lo correcto es concentrado para perro.", 12f - 2f * d));
                return l;

            case Estacion.Otono:
                if (n != Necesidad.Sucia) return null;
                if (gato)
                    l.Add(MiniJuego.CrearOpcion("Está empapado y con barro: ¿cómo lo limpias?", "Poca agua tibia y champú para gatos",
                        new[] { "Dejarlo mojado afuera", "Detergente de ropa", "Tu champú y agua caliente" },
                        "Después de la lluvia se limpia con poca agua tibia y champú para gatos. Dejarlo mojado con el frío del otoño lo puede resfriar.", 13f - 2f * d));
                else
                    l.Add(MiniJuego.CrearOpcion("Está empapado y con barro: ¿cómo lo limpias?", "Champú para mascotas y agua tibia",
                        new[] { "Dejarlo mojado afuera", "Detergente de ropa", "Agua muy caliente" },
                        "Después de la lluvia se limpia con champú para mascotas y agua tibia. Dejarlo mojado con el frío del otoño lo puede resfriar.", 13f - 2f * d));
                l.Add(new MiniJuego.Paso
                {
                    tipo = MiniJuego.Tipo.Frotar, nombre = "Quitar el barro y las hojas", largo = 12 + 5 * d, tiempo = 9f, velocidad = 1f + d,
                    instruccion = "Alterna ← y → (o A y D) lo más rápido que puedas antes de que se acabe el tiempo."
                });
                l.Add(new MiniJuego.Paso
                {
                    tipo = MiniJuego.Tipo.Tiempo, nombre = "Secarlo muy bien con una toalla para que no se resfríe", aciertos = Mathf.Max(1, d - 1),
                    velocidad = 0.7f + 0.3f * d, ancho = 0.24f - 0.04f * d,
                    fallosPermitidos = 1, instruccion = "Pulsa ESPACIO en la zona verde para secar orejas, patas y barriga."
                });
                return l;
        }
        return null;
    }

    // Invierno: paso extra en la adopción para abrigar a la mascota
    public static MiniJuego.Paso PasoAbrigo()
    {
        return new MiniJuego.Paso
        {
            tipo = MiniJuego.Tipo.Tiempo, nombre = "Ponerle su abriguito para el frío", aciertos = 1, velocidad = 1f, ancho = 0.22f,
            fallosPermitidos = 2, instruccion = "Pulsa ESPACIO cuando la marca esté en la zona verde."
        };
    }

    // ---------------- Consejos de la estación ----------------

    static readonly string[] ConsejosPrimavera =
    {
        "En primavera hay más abejas y avispas. Si a tu mascota le pican y se le hincha mucho la cara o le cuesta respirar, llévala de urgencia al veterinario.",
        "El pasto alto de primavera esconde garrapatas y pulgas. Revisa su pelo después de cada paseo.",
        "Algunas plantas y flores de jardín son tóxicas para perros y gatos. No las dejes morderlas.",
    };

    static readonly string[] ConsejosVerano =
    {
        "Jadear mucho, babear y estar decaído son señales de golpe de calor. Llévalo a la sombra, dale agua fresca y busca al veterinario.",
        "¡Nunca dejes a una mascota dentro de un carro! Aunque sea un ratito, adentro se calienta muchísimo.",
        "Pasea a tu perro temprano o al final de la tarde: el pavimento caliente le quema las almohadillas de las patas.",
    };

    static readonly string[] ConsejosOtono =
    {
        "Después de la lluvia sécalo muy bien, sobre todo orejas y patas: la humedad causa hongos e infecciones.",
        "Un perro o un gato mojado y con frío se puede resfriar. Dale un lugar seco y cubierto para dormir.",
        "Las hojas mojadas y los charcos pueden tener hongos y bacterias. Límpiale las patas al volver del paseo.",
    };

    static readonly string[] ConsejosInvierno =
    {
        "En invierno las mascotas también sienten frío, sobre todo las pequeñas, las viejitas y las de pelo corto. Dales abrigo y una cama calientita.",
        "Nunca dejes a tu mascota afuera en una noche fría: su lugar es dentro de casa, con su familia.",
        "Con el frío necesitan un poco más de energía: comida de buena calidad y siempre agua que no esté congelada.",
    };

    static int contador;

    // Consejo de la estación que se suma a la nube (null si no hay)
    public static string Consejo()
    {
        string[] lista = null;
        switch (Actual)
        {
            case Estacion.Primavera: lista = ConsejosPrimavera; break;
            case Estacion.Verano: lista = ConsejosVerano; break;
            case Estacion.Otono: lista = ConsejosOtono; break;
            case Estacion.Invierno: lista = ConsejosInvierno; break;
        }
        if (lista == null) return null;
        return lista[contador++ % lista.Length];
    }

    public static string TituloConsejo(Necesidad n, bool adopcion)
    {
        if (adopcion) return "¿Por qué es importante adoptar y abrigarlos?";
        switch (Actual)
        {
            case Estacion.Primavera: return "¿Por qué hay que cuidarlos en primavera?";
            case Estacion.Verano: return "¿Por qué hay que protegerlos del calor?";
            case Estacion.Otono: return "¿Por qué hay que secarlos después de la lluvia?";
        }
        return null;
    }

    // ---------------- Obstáculos de la estación ----------------
    // Cambia el dibujo de cada obstáculo por uno de la estación (Resources/Obstaculos/<Estación>_<tipo>.png)
    //   Primavera: maceta, rosal con espinas, regadera y una abeja que vuela
    //   Verano:    manguera, nevera, balde de playa y pelota de playa que rueda
    //   Otoño:     charco de lluvia, montón de hojas, rama caída, calabaza que rueda y hoja que arrastra el viento
    //   Invierno:  placa de hielo, muñeco de nieve, montón de nieve y bola de nieve que rueda
    public static void PrepararObstaculos()
    {
        string est = Actual == Estacion.Otono ? "Otono" : Actual.ToString();
        Obstaculo plantilla = null;
        bool hayMovil = false;
        foreach (var o in Object.FindObjectsByType<Obstaculo>(FindObjectsSortMode.None))
        {
            string tipo = o.name.Split('_', ' ', '(')[0];
            string clave = tipo == "Pelota" ? "Movil" : tipo == "Patineta" ? "Movil2" : tipo;
            if (o.velocidad > 0f) hayMovil = true;
            CambiarSprite(o, est + "_" + clave, tipo == "Pelota");
            if (plantilla == null && o.velocidad <= 0f && o.GetComponent<BoxCollider2D>() != null) plantilla = o;
        }
        // Primavera e invierno no tenían obstáculos que se muevan: se agrega uno (abeja / bola de nieve)
        if (!hayMovil && plantilla != null)
        {
            var go = Object.Instantiate(plantilla.gameObject, plantilla.transform.parent);
            go.name = "Movil_" + est;
            var ob = go.GetComponent<Obstaculo>();
            bool abeja = Actual == Estacion.Primavera;
            ob.velocidad = abeja ? 2.2f : 2.6f;
            ob.gira = !abeja;
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            go.transform.position = new Vector3(14f, 0f, 0f);
            CambiarSprite(ob, est + "_Movil", true);
            if (abeja) go.transform.position += Vector3.up * 0.3f;   // la abeja vuela un poco más alto: hay que saltarla
        }
    }

    static void CambiarSprite(Obstaculo o, string recurso, bool rueda)
    {
        var spr = Resources.Load<Sprite>("Obstaculos/" + recurso);
        if (spr == null) return;
        var sr = o.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = spr;
        var b = spr.bounds;
        var box = o.GetComponent<BoxCollider2D>();
        if (box != null) { box.size = b.size * 0.85f; box.offset = b.center; }
        var cir = o.GetComponent<CircleCollider2D>();
        if (cir != null) { cir.radius = Mathf.Min(b.extents.x, b.extents.y) * 0.9f; cir.offset = b.center; }
        if (rueda)   // los que ruedan tienen el centro en la mitad: se apoyan en el suelo
        {
            var p = o.transform.position;
            o.transform.position = new Vector3(p.x, b.extents.y, p.z);
        }
    }

    // ---------------- Textos del menú y del HUD ----------------
    static readonly string[] Cortos = { "Primavera", "Verano", "Otoño", "Invierno" };
    static readonly string[] Descripciones =
    {
        "Abejas y rosales con espinas: cura las picaduras y saca las espinas.",
        "Calor y sed: lleva a las mascotas a la sombra y dales agua y comida.",
        "Lluvia y barro: limpia y seca a las mascotas para que no se resfríen.",
        "Feria de adopción: abrígalas y entrégalas a una familia responsable.",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Registrar()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (e, m) => ActualizarTextos();
        ActualizarTextos();
    }

    // Cambia los nombres de los niveles en el menú (tarjetas) y en el recorrido de niveles del HUD
    // (incluye paneles ocultos, como el de niveles del menú)
    static void ActualizarTextos()
    {
        foreach (var txt in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var padre = txt.transform.parent;
            if (padre == null || padre.parent == null || !padre.name.StartsWith("Nivel_")) continue;
            int i;
            if (!int.TryParse(padre.name.Substring(6), out i) || i < 1 || i > 4) continue;
            string abuelo = padre.parent.name;
            if (abuelo == "PanelNiveles" && txt.name == "Nombre") txt.text = Cortos[i - 1];
            else if (abuelo == "PanelNiveles" && txt.name == "Descripcion") txt.text = Descripciones[i - 1];
            else if (abuelo == "RecorridoNiveles" && txt.name == "Texto") txt.text = i + ". " + Cortos[i - 1];
        }
    }

    // ---------------- Inicio del nivel ----------------

    // Pone el nombre de la estación en el nivel y agrega la introducción a la conversación de la guía
    public static void PrepararNivel(LevelManager nivel)
    {
        nivel.nombreNivel = NombreNivel(nivel.numeroNivel);
        PrepararObstaculos();
        string intro = IntroGuia();
        if (string.IsNullOrEmpty(intro)) return;
        foreach (var npc in Object.FindObjectsByType<NPCDialogo>(FindObjectsSortMode.None))
        {
            if (!npc.esGuia || npc.conversacion == null || npc.conversacion.Length == 0) continue;
            if (npc.conversacion[0].text == intro) continue;   // ya se agregó
            // La guía habla con el mismo nombre y color que en su primera línea
            var primera = npc.conversacion[0];
            foreach (var linea in npc.conversacion)
                if (!linea.speakerName.Contains("{jugadora}")) { primera = linea; break; }
            var nueva = new DialogueLine[npc.conversacion.Length + 1];
            nueva[0] = new DialogueLine(primera.speakerName, primera.nameColor, intro);
            System.Array.Copy(npc.conversacion, 0, nueva, 1, npc.conversacion.Length);
            npc.conversacion = nueva;
        }
    }
}
