# Patitas al Rescate 🐾

**Serious game 2D hecho en Unity** sobre la **tenencia responsable de mascotas**. La jugadora es una rescatista del barrio que, guiada por la veterinaria Dra. Lucía, atiende a perros y gatos durante las **cuatro estaciones del año** y al final, en la feria de adopción de invierno, les busca una familia responsable.

Proyecto integrador del **Momento 3 – Previo 3** (versión candidata final) de la asignatura *Desarrollo de Contenidos Digitales y Multimediales* (Grupo B193, Unidades Tecnológicas de Santander – UTS).

- **Desarrollo:** Ximena Alexandra Velasco Peña
- **Docente:** Ing. Luz Karime Castellanos Joya
- **Motor:** Unity 6 (6000.6.5f1), Universal Render Pipeline 2D, Input System
- **Público:** niñas, niños y jóvenes de 8 a 15 años
- **Plataforma:** Windows (.exe)

![Fondos de las cuatro estaciones](docs/fondos_estaciones.png)

**Video demostrativo:** https://youtu.be/vwk37KlTxO0

## Objetivo pedagógico

Que el jugador aprenda, **tomando decisiones dentro del juego**, qué hacer ante una mascota en apuros: primeros auxilios básicos, alimentación segura y alimentos prohibidos, protección del calor y del frío, higiene y adopción responsable. Cada cuidado es un minijuego: si se elige mal, el juego explica por qué; al terminar, una **nube de consejos** refuerza lo aprendido y recuerda que los animales sienten (Ley 1774 de 2016).

## Niveles: las estaciones del año

| Nivel | Estación | Emergencia | Objeto | Tiempo · pistas |
|---|---|---|---|---|
| 1 | Primavera | Picaduras de abeja y espinas de rosal | Botiquines | Sin límite · ilimitadas (tutorial) |
| 2 | Verano | Calor y sed (golpe de calor) | Alimento | 3:30 · 3 |
| 3 | Otoño | Lluvia y barro: mojadas, se pueden resfriar | Jabón para mascotas | 2:45 · 2 |
| 4 | Invierno | Frío · feria de adopción (reto final) | Collares | 3:00 · 2 |

Cada estación cambia el paisaje, la música, los obstáculos (rosales y abejas, pelotas de playa, hojas y calabazas, muñecos y bolas de nieve), los pasos de los minijuegos y los consejos. La dificultad (tiempo, penalización, pistas y velocidad de los minijuegos) se configura en `Assets/Resources/Niveles/Nivel1..4.asset`.

## Cómo jugar

| Acción | 1 jugador | Jugador 1 | Jugador 2 |
|---|---|---|---|
| Caminar | ← → o A D | ← → | A D |
| Saltar | Espacio, ↑ o W | ↑ | W |
| Correr | Shift | Shift derecho | Shift izquierdo |
| Hablar / recoger / cuidar | E | Enter | E |
| Mapa en el celular | M (Tab lo deja fijo) | M / Tab | — |

Generales: **H** pista · **P / Esc** pausa · **J** 1 o 2 jugadores · **I** instrucciones · **O** opciones · **F12** captura de pantalla. Minijuegos: 1-2-3 (opciones), flechas (secuencias), Espacio (momento justo / servir), ← → (frotar).

**Modo cooperativo:** dos jugadores en el mismo teclado. Cada uno tiene sus 3 corazones y su barra de poder; si uno cae, el otro lo levanta quedándose a su lado; el nivel solo se pierde si caen los dos.

**Accesibilidad:** texto grande, alto contraste, volumen de música y efectos por separado, silencio, opción para apagar la sacudida y los destellos, pausa en cualquier momento y nivel 1 sin tiempo. El progreso y las opciones se guardan (PlayerPrefs).

## Abrir, jugar y exportar

1. Abrir la carpeta con **Unity Hub** usando Unity **6000.6.5f1** (o 6.x compatible).
2. Abrir `Assets/Scenes/Menu.unity` y pulsar Play.
3. Exportar: *File → Build Profiles → Windows* con las escenas **Menu, Nivel1, Nivel2, Nivel3, Nivel4** (en ese orden). Entregar `PatitasAlRescate.exe` junto con la carpeta `PatitasAlRescate_Data`.

## Estructura del proyecto

```
Assets/
├── Animations          Animator de las rescatistas (Idle, Walk, Run, Saltar, Rescatar, Celular, Derrota)
├── Audio               17 efectos y música base (WAV, creación propia)
├── Prefabs             Mascota, NPC, Adoptante, Cartel, Item_*, obstáculos
├── Resources
│   ├── Musica          una pista por escena (Menu, Nivel1..Nivel4)
│   ├── Niveles         LevelConfig de cada nivel (ScriptableObject)
│   ├── Obstaculos      sprites de los obstáculos de cada estación
│   └── Personajes      controladores de rescatistas adicionales
├── Scenes              Menu, Nivel1, Nivel2, Nivel3, Nivel4
├── Scripts
│   ├── Juego           lógica del juego (33 scripts, ver tabla)
│   ├── Core            CameraFollow
│   ├── Player          scripts del taller de animación (usados solo por TallerSetup)
│   └── Editor          ConstruirJuego (genera menú y niveles) y TallerSetup
└── Sprites             personajes, mascotas, fondos, obstáculos, ítems e íconos
Documentos_M3/          manual, informe técnico, créditos, reflexión, guiones y evidencias de pruebas
```

## Scripts principales

| Script | Función |
|---|---|
| `LevelManager` | Misión, tiempo, objetos, cuidado, adopción, pistas (H), victoria, derrota y progreso |
| `Estaciones` | Emergencias, minijuegos, consejos, obstáculos y textos según la estación de cada nivel |
| `MiniJuego` | Minijuegos por pasos: opción, secuencia, momento justo, frotar y llenar |
| `PlayerController` | Movimiento, salto, poder, vidas por jugador, interacción y ayuda entre compañeros |
| `ModoCooperativo` | Segunda jugadora, cámara compartida y límites de pantalla |
| `UIJuego` | Diálogos, nube de consejos, corazones (J1/J2), poder, inventario y recorrido de niveles |
| `OpcionesJuego` | Pausa, instrucciones, sonido y accesibilidad |
| `VistaMinimalista` | Cámara alejada, HUD reducido y minimapa a demanda |
| `GameEvents` / `RetroalimentacionVisual` | Bus de eventos y efectos de acierto, error, daño y pista |
| `LevelConfig` | ScriptableObject con la dificultad de cada nivel |
| `Sonidos` | Efectos y música de fondo por escena |
| `Interactuable` → `Mascota`, `NPCDialogo`, `Adoptante`, `CartelInfo` | Todo lo que se activa con la tecla de acción |
| `Consejos`, `Creditos` | Textos educativos de la nube y créditos |

La documentación técnica completa está en `Documentos_M3/Informe_Tecnico_PatitasAlRescate.pdf`.

## Pruebas con usuarios

5 usuarios externos: satisfacción **5/5**, promedio de la experiencia **4,96/5**. Ajustes realizados: aviso de la tecla H al recibir la misión, pistas con dirección y distancia, y opciones dañinas (alcohol, medicamentos para personas) siempre presentes como incorrectas en el cuidado de heridas. Detalle en `Documentos_M3/Consolidado_Pruebas_Usuarios.xlsx`.

## Créditos y licencias

- Personajes basados en **"Simple Girl" de Keio** ([itch.io](https://keio.itch.io/simple-girl)), **CC BY-NC-SA 4.0**. Las variaciones (rescatistas, veterinaria, familias) se comparten bajo la misma licencia.
- Perros **"Pixel Dogs" de Benvictus** ([itch.io](https://benvictus.itch.io/pixel-dogs)): uso libre autorizado por el autor, con crédito.
- Gatos **"Pet Cats Pack" de Luiz Melo** ([itch.io](https://luizmelo.itch.io/pet-cat-pack)), **CC0 1.0**.
- Fondos de las estaciones, obstáculos, ítems, íconos, efectos de sonido y música: creación propia, compartidos bajo CC BY-NC-SA 4.0.
- Desarrollo con apoyo de una herramienta de IA (Claude, Anthropic) para programación, recursos generados por código y documentación.

Proyecto académico sin fines comerciales.
