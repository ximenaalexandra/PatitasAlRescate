using UnityEngine;

// Momento 3 · Parámetros de dificultad de cada nivel guardados como ScriptableObject,
// para ajustarlos desde el Inspector sin tocar código (guía, sección 2.1).
// Los archivos están en Assets/Resources/Niveles/Nivel1..Nivel4.asset y el LevelManager los carga solo.
// Para crear uno nuevo: clic derecho en Project > Create > Patitas > Configuración de nivel.
[CreateAssetMenu(fileName = "Nivel", menuName = "Patitas/Configuración de nivel")]
public class LevelConfig : ScriptableObject
{
    [Tooltip("Rol pedagógico del nivel (solo informativo)")]
    [TextArea(1, 3)] public string rolPedagogico;

    [Tooltip("Segundos para completar el nivel. 0 = sin límite de tiempo")]
    public float tiempoLimite = 150f;

    [Tooltip("Dificultad de los minijuegos de cuidado (1 fácil, 3 difícil)")]
    [Range(1, 3)] public int dificultad = 1;

    [Tooltip("Segundos que se pierden al fallar un cuidado")]
    public float penalizacionFallo = 10f;

    [Tooltip("Pistas disponibles con la tecla H. -1 = ilimitadas")]
    public int pistas = 3;

    [Tooltip("Segundos que cuesta cada pista (solo si el nivel tiene tiempo)")]
    public float costoPista = 5f;

    [Tooltip("Si está activo, los obstáculos no quitan corazones")]
    public bool sinDanio = false;
}
