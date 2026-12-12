## Basic Setup

To open the stamping window, you can go to **Window > CookieJarTools > Terrain Molder**.

1 - Once you have the window open you will have 2 options either create a new Scene Data Asset or load an existing Scene Data Asset.

2 - Creating a new Scene Data Asset will ask you where you want to save it.

3 - Once you have a Scene Data Asset, you can start editing any terrain in the scene.

[Note: You can add and remove terrain freely in the scene, Terrain Molder does not create or destroy anything in the scene]

[Note: You can double-click SceneTerrainStampData assets to open the window with that asset loaded]

### The Header

At the top of the window you will find a few global controls:

**Live Updates / Live Field Updates** - Live Updates rebuilds the terrain while you drag stamps in the scene, Live Field Updates rebuilds when you edit fields in the window. The interval slider controls how often the rebuilds happen while dragging.

**Terrain Y** - Moves the terrain objects themselves to this world height, the stamps move with them since stamp Y values are relative to the terrain.

**Base Height** - The resting height of the terrain surface before any stamps are applied, stamps build on top of this level. This uses up part of the terrain's height range, so use Terrain Y if you just want to move the whole terrain in the world.

### Stamp Data (Heightmaps)

To begin using Terrain Molder you will need to create stamps, you can do this in the Stamp Data section of the tool.

1 - To begin make sure you are on the **Stamp Data** tab, then click the add button in the lower right, this will show a menu where you pick the stamp type: **Texture**, **Mesh**, **Splatmap Only** or **Spline**. Texture stamps will prompt you to select the heightmap texture you want to use.

2 - Once you have created a stamp you can click on it in the collection on the left to select it, and you will be able to move, scale, rotate the stamp in the scene.

3 - You can also edit the stamp data when it's selected on the right where you will see all the fields.

4 - the order of the stamps matter, higher index stamps will be drawn on top of lower index stamps.

(note: You can change the order of the stamps by dragging them up or down in the collection)

(note: Each stamp has an enabled toggle in the list so you can switch it off without deleting it)

(note: To deselect a stamp press Escape, click empty space in the list, or use the Deselect Stamp button)

### Splatmap Data (Terrain Textures)

You can add as many textures as Unity supports to the terrain, keep in mind Unity terrain layers work by having 4 textures per layer.

1 - Adding terrain textures is the same as adding new stamp heightmaps, click the add button in the lower right, this will prompt you to select the stamp texture you want to use..

2 - Once a texture is selected you can edit the **diffuse texture, Normal Map texture, Mask texture, Specular color, Metallic and Roughness**.

(note: You can change the order of the Splatmap textures by dragging them up or down in the collection)

### Biomes

The Biomes tab lets you create shared texture rule sets. Set up the rules once on a biome and select that biome on any stamp instead of building custom rules per stamp, editing the biome updates every stamp using it.

### Using Terrain Molder from code

Everything the window does can also be done from scripts, in the editor and in player builds, see the Runtime API guide for setup and a full example.
