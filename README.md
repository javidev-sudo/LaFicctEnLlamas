# TERROR EN LA FICCT — Módulo 236 (UAGRM) en Unity 6

Repositorio de prueba en **Unity `6000.6.7f1`** con el modelado arquitectónico del **Módulo 236 (FICCT)** de la Universidad Autónoma Gabriel René Moreno (Santa Cruz de la Sierra, Bolivia), construido a partir de referencias fotográficas exteriores e interiores.

---

## Simulacro de incendio (segundo parcial)

Escena: `Assets/Scenes/Modulo236_FICCT.unity` → **Play**.

### Cómo se juega
1. Empiezas en el **4to piso**. Ve a los **servicios higiénicos del 4to piso**: al entrar se declara el **incendio en el auditorio** (y luego en otros puntos del 4to y 3er piso).
2. **Activa la alarma** con un **pulsador rojo** (`E`), hay uno en cada piso (1 a 4). Si no lo haces, suena sola a los 90 s y la misión falla.
3. **Rescata** a los heridos (marca roja **AYUDA**, `E` para que te sigan) y **guía** a la persona desorientada (marca amarilla).
4. Evacúa por la **escalera principal** o por la **escalera de emergencia de metal** (al fondo del pasillo, junto a los baños) hasta el **punto de encuentro** en la plaza.
5. **45 s después de la alarma** se **derrumba la escalera principal** (3er → 2do piso): hay que usar la escalera de metal.
6. Al llegar al punto de encuentro aparece la **pantalla de resultados** (ÉXITO / FRACASO) con **Reiniciar**.

**Éxito:** llegar vivo y que al menos el 80 % de las personas esté a salvo. El recuadro **"QUÉ HACER AHORA"** (arriba al centro) indica siempre el siguiente paso.

### Controles del simulacro
| Tecla | Acción |
|---|---|
| `WASD` + mouse | Moverse / mirar (`Shift` correr, `Espacio` saltar) |
| `C` o `Ctrl` | **Agacharse**: en el humo pierdes vida mucho más lento |
| `E` | Pulsador de alarma, rescatar/guiar personas, puertas |
| `F` | Recoger objetos (extintor) |
| `F` mantenido o **clic izquierdo** mantenido | **Usar el extintor** (seleccionado con la rueda del mouse) |
| Rueda del mouse / `Q` | Cambiar objeto del inventario / soltarlo |
| `H` / `Esc` | Ayuda / liberar el cursor |

### Misiones
- Activar la alarma (pulsador rojo).
- Rescatar a 3 heridos (auditorio del 4to piso, aula 236-31 y LAB-43).
- Guiar a la persona desorientada (3er piso).
- Cerrar las puertas del auditorio (el humo avanza más lento).
- Revisar que el aula 236-32 quede vacía.

### Requisitos → implementación
| Requisito | Dónde |
|---|---|
| 20+ NPC con NavMesh (22 personas, velocidad y reacción variables) | `NpcPerson.cs`, `FloorWaypoints.cs`, NavMesh horneado por `Editor/FireDrill/FireDrillInstaller.cs` |
| Alarma y evacuación al punto de encuentro | `DrillManager.cs`, `AlarmSiren.cs` (sirena procedural), `AlarmPushButton.cs`, `AssemblyPoint.cs` |
| 3 rescates con `E` + 1 desorientado + misiones extra | `NpcPerson.cs` (IInteractable), `DoorsClosedMission.cs`, `RoomClearCheck.cs` |
| Extintor (raycast + partículas, solo fuegos pequeños) | `FireExtinguisherTool.cs`, `DrillFirePoint.cs` |
| Fuego y humo que se propagan; vida (de pie vs agachado) | `FireSpreadManager.cs` (propagación, fuego por las ventanas), `DrillFirePoint.cs`, `PlayerHealth.cs`, `CurtainBurn.cs` |
| Ruta bloqueada con `NavMeshObstacle` (carve) y recálculo de rutas | `RouteBlocker.cs` (derrumbe de la escalera principal), `NpcPerson.cs` (re-planificación) |
| Señales con **Shader Graph** (normal / emergencia / bloqueada) | `Assets/Shaders/FireDrill/EmergencySign.shadergraph`, `EmergencySign.cs` |
| Iluminación de emergencia | `EmergencyLighting.cs` |
| HUD y pantalla de resultados con reinicio | `DrillHUD.cs`, `ResultsScreen.cs` |
| Escalera de emergencia exterior (pisos 1–4) | `Editor/FireDrill/FireEscapeBuilder.cs` |

Scripts de juego en `Assets/Scripts/Interaction/FireDrill/`; instaladores de editor en `Assets/Scripts/Editor/FireDrill/`.

### Reinstalar el simulacro en la escena
Menú **`FICCT → Simulacro → Instalar simulacro de incendio (escena abierta)`** (no regenera la escena; recrea el grupo `FireDrill`, re-hornea el NavMesh). Luego guardar con `Ctrl+S`.

> ⚠️ **No usar** `FICCT → Generate Modulo 236 Scene` ni los menús *Rebuild*: regeneran la escena desde cero y **borran el simulacro**.

### Build de Windows
`File → Build Profiles → Windows`, verificar que `Modulo236_FICCT` esté en la lista de escenas y pulsar **Build** (por ejemplo en `Builds/Windows/`).

---

## Qué incluye

- **Exterior exacto (`ExteriorBuilder`):**
  - Marco perimetral rojo coral con numeración blanca `236` en las esquinas frontales.
  - Fachada frontal de 3 crujías: pórtico de doble altura gris oscuro, rampa + gradas + barandas + setos + bandera tricolor + mural lateral azul/dorado en planta baja, **balcón abierto** en el 1.er piso con baranda metálica y pasamanos de madera, paneles sólidos en el 2.do piso, ventanales de 4 paños en los pisos 3 y 4, y celosías horizontales en el eje central.
  - Fachadas laterales de 13 crujías con galería porticada en planta baja, retícula *brise-soleil* en pisos 1–4 y condensadores de A/C.
  - Techo inclinado gris claro remetido tras el parapeto y 3 volúmenes técnicos en azotea.
- **Interior completo de 5 plantas (`InteriorBuilder`):**
  - **Planta Baja (0):** Hall de ingreso, oficinas con mamparas de vidrio verdoso, tablero de corcho, núcleo de **2 ascensores** en muro gris oscuro y escaleras principal y trasera.
  - **Plantas 1 a 3:** Pasillo central iluminado con ventanas altas y entradas remetidas (`236-11` a `236-36`), **6 aulas por piso** (3 por lado) y **2 baños al fondo** (Damas y Varones).
  - **Planta 4:** **6 laboratorios de computación** (`LAB-41` a `LAB-46`, 3 por lado) equipados con **40 computadores por aula** (mesas blancas con borde azul, sillas azules, monitores, gabinetes y cortinas azul rey) más **1 baño al final** y sala de servidores.
- **Entorno (`CampusSiteBuilder`):**
  - **Plaza lateral** de adoquín rojo con pasillo techado azul, bancas, árboles y borde de cancha.
  - **Parqueo exterior** con vehículos estacionados, acera amarilla, calle y pasillo techado azul.
- **Exploración interactiva (`Assets/Scripts/Interaction/`):**
  - Controlador en primera persona (`FirstPersonController`) con interacción en los **2 ascensores** (`ElevatorController`) y puertas (`DoorController`).

## Controles del personaje en modo Play

- `WASD` / Flechas: Caminar (`Shift` correr, `Espacio` saltar, `C` o `Ctrl` agacharse)
- `Mouse`: Mirar (Click para capturar ratón, `Esc` para liberar)
- `V`: Alternar entre **1.ª persona** y **3.ª persona** (con cuerpo animado)
- `E`: Abrir/cerrar puertas y llamar/usar cualquiera de los 2 ascensores
- `0`–`4`: Teletransporte directo a Planta Baja (0) o Pisos 1–4
- `5`: Vista frente a la entrada principal del módulo
- `F`: Encender/apagar linterna | `H`: Mostrar/ocultar ayuda

## Cómo jugarlo

### Opción 1: Desde Unity Hub (recomendado)
1. Abre **Unity Hub**, haz clic en **Add → Add project from disk** y selecciona esta carpeta (`TERROR_EN_LA_FICCT`) con Unity `6000.6.7f1`.
2. Abre la escena `Assets/Scenes/Modulo236_FICCT.unity` y presiona el botón **Play (▶)** arriba al centro.
3. ⚠️ El menú **`FICCT → Generate Modulo 236 Scene`** regenera toda la geometría desde cero y **borra el simulacro de incendio** (ver arriba cómo reinstalarlo).

### Opción 2: Ejecutable Linux compilado (recomendado desde terminal)
1. Ejecuta `./play.sh` desde la raíz del proyecto (detecta automáticamente el entorno FHS en NixOS y abre el juego en ventana `1280x720`):
   ```bash
   ./play.sh
   ```
2. Si necesitas recompilar `Builds/FICCT_Modulo236.x86_64`, usa **`FICCT → Rebuild Scene and Build Linux Player`** en el editor o el flag `-executeMethod FicctModulo236.Editor.FicctSceneGenerator.BuildSceneAndLinuxPlayer`.
   *(En NixOS no ejecutes `./Builds/FICCT_Modulo236.x86_64` directo sin FHS, porque SDL no encuentra las librerías de Wayland/X11 fuera del entorno FHS).*

## Documentación del proyecto

- [STRUCTURE.md](STRUCTURE.md) — Estructura oficial de carpetas y dónde ubicar nuevos archivos.
- [CONTRIBUTING.md](CONTRIBUTING.md) — Flujo de issues, ramas, reglas de Unity y PRs.
- [ASSETS.md](ASSETS.md) — Inventario de packs externos y licencias en `Assets/Art/External/`.
