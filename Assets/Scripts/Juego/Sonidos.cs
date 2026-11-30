using UnityEngine;

// Efectos de sonido y música de fondo (una pista por escena). Desde cualquier script: Sonidos.Tocar("salto");
public class Sonidos : MonoBehaviour
{
    public static Sonidos Instancia;

    [System.Serializable]
    public struct Efecto { public string nombre; public AudioClip clip; [Range(0f, 1f)] public float volumen; }

    public Efecto[] efectos;
    public AudioClip musica;
    [Range(0f, 1f)] public float volumenMusica = 0.22f;

    AudioSource fuenteEfectos;
    AudioSource fuenteMusica;

    void Awake()
    {
        Instancia = this;
        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.playOnAwake = false;
        // Música de fondo por escena (Momento 3): Resources/Musica/<nombre de la escena>.wav
        //   Menu · Nivel1 primavera · Nivel2 verano · Nivel3 otoño · Nivel4 invierno (feria, reto final)
        // Si no existe la pista de la escena, se usa la asignada en el Inspector.
        var propia = Resources.Load<AudioClip>("Musica/" + gameObject.scene.name);
        if (propia != null) musica = propia;
        if (musica != null)
        {
            fuenteMusica = gameObject.AddComponent<AudioSource>();
            fuenteMusica.clip = musica;
            fuenteMusica.loop = true;
            fuenteMusica.volume = volumenMusica * OpcionesJuego.VolMusica;
            fuenteMusica.Play();
        }
    }

    public static void Tocar(string nombre)
    {
        if (Instancia == null || Instancia.efectos == null) return;
        foreach (var e in Instancia.efectos)
            if (e.nombre == nombre && e.clip != null)
            {
                Instancia.fuenteEfectos.PlayOneShot(e.clip, (e.volumen > 0f ? e.volumen : 1f) * OpcionesJuego.VolEfectos);
                return;
            }
    }

    // Aplica el volumen de música elegido en Opciones/Pausa (se guarda en PlayerPrefs)
    public static void AplicarVolumen()
    {
        if (Instancia == null || Instancia.fuenteMusica == null) return;
        Instancia.fuenteMusica.volume = Instancia.volumenMusica * OpcionesJuego.VolMusica;
    }

    // Baja la música un momento (por ejemplo, para que se escuche la fanfarria de victoria)
    public static void PausarMusica(bool pausar)
    {
        if (Instancia == null || Instancia.fuenteMusica == null) return;
        if (pausar) Instancia.fuenteMusica.Pause(); else Instancia.fuenteMusica.UnPause();
    }
}
