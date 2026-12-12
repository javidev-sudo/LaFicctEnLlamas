## Splatmap Data Details

This tab controls the splatmap texture channels, currently Terrain Molder supports up to 16 splatmap textures.
Keep in mind that a terrain layer can only have 4 textures, so every 4 textures will create a new layers and having a few can slow things down.

The label at the bottom of the list shows how many of the 16 texture slots you are using.

##### - Name

The name of the texture channel, by default it will have the same name as the texture selected.

##### - Diffuse Texture

This is the color you want applied to the terrain e.g. Grass, Sand, Rock

##### - Normal Map texture

This is the normal map that will be applied to the texture for surface detail.

##### - Mask Map Texture

This is the mask map for advanced blending, This is for custom terrain shaders or HDRP.

##### - Metallic

This controls how metallic the texture appears.

#### - Smoothness

this controls how smooth the surface looks, used in HDRP or custom terrain shaders.

## Biomes

The Biomes tab lets you create named sets of texture rules that stamps can share. Add a biome, give it a name and set up its rules the same way you would on a stamp, then any stamp can select that biome in its Texture Rules section instead of having custom rules. Editing the biome updates every stamp that uses it.
