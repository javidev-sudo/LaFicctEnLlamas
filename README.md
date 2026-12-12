# TERROR EN LA FICCT — Módulo 236 (UAGRM) en Unity 6

Repositorio de prueba en **Unity `6000.6.7f1`** con el modelado arquitectónico del **Módulo 236 (FICCT)** de la Universidad Autónoma Gabriel René Moreno (Santa Cruz de la Sierra, Bolivia), construido a partir de referencias fotográficas exteriores e interiores.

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
3. Para regenerar toda la geometría desde cero dentro del editor: menú **`FICCT → Generate Modulo 236 Scene`**.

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
