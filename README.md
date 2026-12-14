# LA FICCT EN LLAMAS — Simulacro de incendio en el Módulo 236 (UAGRM)

Simulación en primera persona de un **simulacro de incendio** dentro del **Módulo 236 de la FICCT** (Universidad Autónoma Gabriel René Moreno, Santa Cruz de la Sierra, Bolivia), hecha en **Unity `6000.6.7f1`** (URP). El edificio se modeló a partir de fotos del exterior y del interior: 5 plantas, aulas, laboratorios, decanato, baños, ascensores, escalera principal y una escalera de emergencia de metal en la parte trasera.

---

## Entregables

> 🎬🎮 **Video y juego:** el video de la partida y el ejecutable del juego están en esta carpeta de Google Drive: **[https://drive.google.com/drive/folders/1iOlrrISNhz7zdQqr3wQ9GCfABcxrb42D?usp=drive_link](https://drive.google.com/drive/folders/1iOlrrISNhz7zdQqr3wQ9GCfABcxrb42D?usp=drive_link)**

| Entregable | Dónde |
|---|---|
| Proyecto completo de Unity + historial de commits | Este repositorio (ver [Historial de avance](#historial-de-avance)) |
| Ejecutable para Windows (funciona sin abrir Unity) | `Builds/Windows/LaFicctEnLlamas.exe` (ver [Ejecutable](#ejecutable-windows)) |
| README con controles, misiones y requisitos | Este archivo |
| Video de 2 a 3 minutos con una partida completa | [Carpeta de Google Drive (video y juego)](https://drive.google.com/drive/folders/1iOlrrISNhz7zdQqr3wQ9GCfABcxrb42D?usp=drive_link) |

---

## Ejecutable (Windows)

> 📥 Descarga del juego (y del video): [carpeta de Google Drive](https://drive.google.com/drive/folders/1iOlrrISNhz7zdQqr3wQ9GCfABcxrb42D?usp=drive_link)

1. Descomprimir la carpeta `Builds/Windows/`. Debe quedar junto a `LaFicctEnLlamas.exe` la carpeta `LaFicctEnLlamas_Data/` (sin ella no abre).
2. Doble clic en `LaFicctEnLlamas.exe`.
3. Clic dentro de la ventana para capturar el mouse; `Esc` lo libera.

**Generar el build de nuevo:** abrir el proyecto en Unity `6000.6.7f1` → `File → Build Profiles → Windows` → verificar que `Assets/Scenes/Modulo236_FICCT.unity` esté en la lista de escenas → **Build** en `Builds/Windows/`.

## Abrir el proyecto en Unity

1. **Unity Hub → Add → Add project from disk** y elegir la carpeta del repositorio (Unity `6000.6.7f1`).
2. Abrir `Assets/Scenes/Modulo236_FICCT.unity` y presionar **Play (▶)**.

> ⚠️ **No usar** `FICCT → Generate Modulo 236 Scene` ni los menús *Rebuild*: regeneran la escena desde cero y **borran el simulacro**. Si hace falta reinstalarlo: `FICCT → Simulacro → Instalar simulacro de incendio (escena abierta)` y luego `Ctrl+S`.

---

## Controles

| Tecla | Acción |
|---|---|
| `W A S D` / flechas + mouse | Moverse / mirar |
| `Shift` | Correr |
| `Espacio` | Saltar |
| `C` o `Ctrl` | **Agacharse** (en el humo se pierde vida mucho más lento) |
| `E` | Pulsador de alarma, rescatar / guiar / avisar a personas, abrir y cerrar puertas, ascensores |
| `F` | Recoger objetos (extintor) |
| `F` o **clic izquierdo** mantenido | **Usar el extintor** (con el extintor seleccionado) |
| Rueda del mouse | Cambiar el objeto seleccionado del inventario |
| `Q` | Soltar el objeto seleccionado |
| `V` | Cambiar entre 1.ª y 3.ª persona |
| `H` | Mostrar / ocultar la ayuda |
| `Esc` | Liberar el cursor |

---

## Cómo se juega

1. Empiezas en el **4to piso**. Ve a los **servicios higiénicos del 4to piso**: al entrar se declara el **incendio en el auditorio**, que luego se propaga por el 4to y el 3er piso.
2. **Activa la alarma** con un **pulsador rojo** (`E`); hay uno en cada piso (1 a 4). Si no lo haces, la alarma suena sola a los **90 s** y esa misión falla.
3. **Rescata** a los heridos (marca roja **AYUDA**, `E` para que te sigan) y **guía** a la persona desorientada (marca amarilla).
4. **Avisa al personal** (no escuchan la alarma): acércate a cada uno y presiona `E`.
5. Evacúa por la **escalera principal** o por la **escalera de emergencia de metal** (al fondo del pasillo, junto a los baños) hasta el **punto de encuentro** en la plaza.
6. **75 s después de la alarma se derrumba la escalera principal** (entre el 3er y el 2do piso): desde ese momento hay que usar la escalera de metal. Las personas recalculan su ruta solas.
7. Al llegar al punto de encuentro aparece la **pantalla de resultados** (**ÉXITO** / **FRACASO**) con el botón **Reiniciar**.

El recuadro **"QUÉ HACER AHORA"** (arriba al centro) muestra siempre el siguiente paso.

### Condición de victoria
- Llegar **vivo** al punto de encuentro.
- Que **todo el personal** (decano, vicedecano, secretaria, docente y auxiliar) llegue a salvo.
- **Rescatar al menos 2 estudiantes** heridos o desorientados.

Si falta cualquiera de las tres, el resultado es **FRACASO** y la pantalla explica qué faltó.

### Vida, fuego y humo
- Vida máxima 100. Dentro del humo se pierden **6 pts/s de pie** y **2 pts/s agachado**; tocar el fuego quita **20 pts/s**.
- Fuera de peligro la vida se regenera (3 pts/s tras 3 s).
- El fuego crece y se propaga a puntos cercanos; cuando alcanza una ventana, **las cortinas se queman**.
- El **extintor** solo apaga fuegos pequeños.

---

## Misiones

| # | Misión |
|---|---|
| 1 | Activar la alarma con un pulsador rojo antes de que suene sola |
| 2 | Rescatar a los 3 heridos (auditorio del 4to piso, aula 236-31 y LAB-43) |
| 3 | Guiar a la persona desorientada (3er piso) |
| 4 | Cerrar las puertas del auditorio (el humo avanza más lento) |
| 5 | Revisar que el aula 236-32 quede vacía |
| 6 | Avisar y evacuar a todo el personal |
| 7 | Rescatar al menos 2 estudiantes heridos o desorientados |
| 8 | Llegar al punto de encuentro |

### Personal, roles y puntos

Sobre cada persona hay un letrero pequeño con su rol. Hay una persona por cada rol del personal; el resto son estudiantes.

| Rol | Dónde está | Puntos |
|---|---|---|
| Decano | Oficina del decanato (3er piso, frente izquierdo) | 20 |
| Vicedecano | Oficina del decanato | 20 |
| Secretaria | Recepción del decanato | 5 |
| Docente | Aula 236-33 (3er piso) | 10 |
| Auxiliar de materia | Laboratorio LAB-44 (4to piso) | 10 |
| Estudiantes (22) | Todo el edificio | 5 c/u |

- Al presionar `E`, **el decano, el vicedecano y la secretaria te siguen** hasta el punto de encuentro.
- El **docente, el auxiliar y los estudiantes rescatados** van solos a la salida de emergencia trasera (escalera de metal).
- Si llegas a **cualquier salida de emergencia** con gente siguiéndote, dejan de seguirte y salen por ahí solos.
- Cada persona suma sus puntos al llegar al punto de encuentro. El HUD muestra `Puntos: X / 175` y la pantalla de resultados da el desglose por rol.

---

## Requisitos → dónde está implementado

Scripts de juego en `Assets/Scripts/Interaction/FireDrill/`; scripts de editor (instaladores) en `Assets/Scripts/Editor/FireDrill/`.

| Requisito | Implementación |
|---|---|
| 20+ personas con NavMesh (27: 22 estudiantes + 5 del personal, con velocidad y tiempo de reacción variables) | `NpcPerson.cs`, `FloorWaypoints.cs`, `NpcAnimationEvents.cs`; NavMesh horneado por `Editor/FireDrill/FireDrillInstaller.cs` (`Assets/Scenes/Modulo236_FICCT/NavMesh-FireDrill.asset`) |
| Inicio del incendio al entrar al baño del 4to piso | `DrillManager.cs`, `FireDrillBootstrap.cs` |
| Alarma (pulsadores, sirena) y evacuación al punto de encuentro | `AlarmPushButton.cs`, `AlarmSiren.cs` (sirena generada por código), `DrillManager.cs`, `AssemblyPoint.cs` |
| Rescates con `E`, persona desorientada y personal que te sigue | `NpcPerson.cs` (interfaz `IInteractable`) |
| Misiones extra (puertas del auditorio, aula vacía) | `DoorsClosedMission.cs`, `RoomClearCheck.cs` |
| Extintor (raycast + partículas, solo fuegos pequeños) | `FireExtinguisherTool.cs`, `DrillFirePoint.cs` |
| Fuego y humo que se propagan | `FireSpreadManager.cs` (propagación por piso y por ventanas), `DrillFirePoint.cs`, `CurtainBurn.cs` |
| Vida del jugador (de pie vs. agachado, daño por fuego, regeneración) | `PlayerHealth.cs` |
| Ruta bloqueada con `NavMeshObstacle` (carve) y recálculo de rutas | `RouteBlocker.cs` (derrumbe de la escalera principal), `NpcPerson.cs` (re-planificación) |
| Señales con **Shader Graph** (estados normal / emergencia / bloqueada) | `Assets/Shaders/FireDrill/EmergencySign.shadergraph`, `EmergencySign.cs`, texturas en `Assets/Generated/FireDrill/` |
| Iluminación de emergencia | `EmergencyLighting.cs` |
| HUD (objetivo actual, vida, misiones, puntos) | `DrillHUD.cs` |
| Pantalla de resultados con éxito/fracaso, desglose y reinicio | `ResultsScreen.cs` |
| Puntaje por rol y condición de victoria | `DrillManager.cs`, `NpcPerson.cs`, `RoleTag.cs` (letrero de rol) |
| Escalera de emergencia exterior de metal (pisos 1–4) | `Editor/FireDrill/FireEscapeBuilder.cs` |
| Oficina del decanato y personal | `Editor/FireDrill/FireDrillDeanOffice.cs` |
| Instalación del simulacro en la escena (por fases) | `Editor/FireDrill/FireDrillInstaller.cs`, `FireDrillPhase2.cs` … `FireDrillPhase6.cs` |
| Edificio, controlador en 1.ª/3.ª persona, puertas y ascensores | `Assets/Scripts/Architecture/`, `Assets/Scripts/Interaction/` (`FirstPersonController`, `DoorController`, `ElevatorController`) |

---

## El edificio

- **Exterior:** marco perimetral rojo coral con el número `236`, fachada frontal con pórtico de doble altura, rampa, gradas, bandera y mural; balcón en el 1er piso; fachadas laterales con galería y celosías *brise-soleil*; techo y volúmenes técnicos en la azotea.
- **Planta baja:** hall de ingreso, oficinas con mamparas de vidrio, núcleo de **2 ascensores** y escaleras.
- **Pisos 1 a 3:** pasillo central, **6 aulas por piso** (`236-11` a `236-36`) y baños de damas y varones al fondo. En el 3er piso, la **oficina del decanato**.
- **Piso 4:** **auditorio** y **6 laboratorios de computación** (`LAB-41` a `LAB-46`) con 40 computadoras cada uno, baño y sala de servidores.
- **Alrededores:** plaza de adoquín con bancas y árboles (punto de encuentro), parqueo con vehículos y calle.
- **Escalera de emergencia de metal** en la parte trasera, con puertas de salida en los pisos 1 a 4.

---

## Historial de avance

| Commit | Avance |
|---|---|
| `575ae67` | Registro inicial del proyecto |
| `d6e3180` | Modelado detallado del Módulo 236 (exterior, interior y alrededores) |
| `f766b77` | Personas con NavMesh, incendio en el auditorio, pulsadores de alarma, evacuación y resultados |
| `8a4d2d7` | Rescates con `E`, persona desorientada, misiones de puertas y aula vacía |
| `e92d03a` | Cortinas que se queman cuando el fuego alcanza la ventana |
| `1468ff4` | Escalera de emergencia de metal en la parte trasera (pisos 1–4) |
| `085e61b` | Derrumbe con `NavMeshObstacle`, señales con Shader Graph, luces de emergencia, HUD y README |

---

## Documentación adicional

- [STRUCTURE.md](STRUCTURE.md) — estructura de carpetas.
- [CONTRIBUTING.md](CONTRIBUTING.md) — flujo de trabajo con ramas y PRs.
- [ASSETS.md](ASSETS.md) — paquetes externos y licencias en `Assets/Art/External/`.
