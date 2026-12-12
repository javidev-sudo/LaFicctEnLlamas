## Stamp Data Details

Stamps have a few more options available to them such as masks, and texture rules.

There are 4 types of stamp, when you click the add button you can pick which one you want:

**Texture** - Uses a heightmap texture to shape the terrain.

**Mesh** - Uses a 3D mesh to shape the terrain.

**Splatmap Only** - Only paints terrain textures, it does not change any heights.

**Spline** - Shapes the terrain along a curve, good for roads, ridges and canyons.

##### Enabled

The toggle on each stamp in the list, turning it off will skip that stamp when the terrain updates without deleting it.

##### Name

The name of the stamp here, by default it will have the same name as the texture you chose.

##### Stamp Texture

The heightmap texture that is used by this stamp.

##### Stamp Mesh (Mesh stamps)

The mesh used by this stamp. The mesh is raycast straight down from above, so only the top surface of the mesh becomes the heightmap, undersides and overhangs are ignored.

##### Position

The position of the stamp in world space. The Y value is relative to the terrain's Y position, so if the terrain sits at 1000 and the stamp Y is 20 the stamp lands at 1020 in the world.

##### Rotation

The rotation of the stamp. Texture stamps rotate around Y, Mesh stamps can rotate on all 3 axes so you can tilt and roll shapes into the terrain.

##### Scale

The Scale of the stamp. The Y scale controls the height of the stamp as a fraction of the terrain's full height range.

##### Additive

This controls whether the stamp will apply heights on top of existing stamps or not, when false it will increase the height of the terrain based on existing stamps, if false it will only increase the hieght of the terrain if it's higher than existing stamps.

##### Mask

This is a textures you can pass in that will control the strength that the heightmap is applied, a more transparent part of the texture will apply a lower height from the height mask.

##### Mask Curve

This is similar to the Mask in that it controls the strength of the heightmap, but it uses an animation curve and it is applied from the center outwards, it is read from 0 - 1 on both axis, the Y axis controls the strength, a value of 1 will apply the heightmap like normal, where a value of 0 will apply none of the heightmap.

## Spline Stamps

Spline stamps shape the terrain along a curve. The stamp position is computed automatically from the points, so you only edit the points themselves. In the scene view you can drag the point handles to move them, drag the cube above a point to scale that part of the path, and double click anywhere on the curve to insert a new point.

##### Spline Height Mode

**Level** - Flattens the terrain to the path height, carving and filling as needed.

**Additive** - Offsets the existing terrain by the path height.

**Raise Only** - Only raises the terrain, never lowers it.

**Lower Only** - Only lowers the terrain, never raises it.

##### Spline Closed

Connects the last point back to the first so the spline forms a loop.

##### Spline Width

The full strength width of the path in world units.

##### Spline Falloff

How far past the edge of the path the heights fade out.

##### Height Texture

You can give a spline a heightmap texture and it will be sampled along the path over and over, this is how you build mountain ranges from a single spline. The options below control how it repeats:

**Repeat Distance** - World length of each repeat along the path.

**Blend Distance** - How much the repeats overlap and crossfade into each other, at higher values the repeats can basically touch.

**End Fade** - Fades the texture out at both ends of the path (ignored on closed splines).

**Texture Rotation** - A fixed rotation applied to the texture every repeat.

**Random Rotation / Random Offset** - Adds random variation per repeat so the texture does not visibly tile.

**Edge Softness** - Eases the heights down to zero at the texture borders to avoid hard walls.

## Splatmap Only Stamps

These stamps only paint textures using texture rules, they never touch the heights.

##### Splat Shape

The footprint of the stamp, a circle or a rectangle.

##### Strength

Multiplies how strongly the textures are painted.

##### Noise Strength / Noise Scale

Adds noise to the edges of the painted area so it blends more naturally, the scale controls the noise feature size in world units.

## Texture Rules

These are the textures you want applied to this stamp, you can technically add as many rules as you want, there are a few options for a texture rule.

##### Biome

Instead of setting up custom rules on each stamp you can pick a biome from the dropdown, the stamp will then use the rules from the Biomes tab. Change the biome once and every stamp using it updates. Leave it set to custom to edit rules directly on this stamp.

##### - Texture Channel

The texture you want applied, this will be the index of the texture in the Splatmap Data tab, you will only be able to choose channels of splatmaps you have set up.

##### - Min Height

The minimum height you want to apply this texture to on the terrain.

##### - Max Height

The maximum height you want to apply this texture to on the terrain.

##### - Blend Mode

This controls how the texture is blended into the terrain, you have 3 options.

**None** - This will apply no blending applying this texture everywhere based on the rules only on this stamp.

**Use Texture Blend Mask** - This will control the strength of this texture through an animation curve from 0 - 1 going from the center outwards, the Y axis controls the strength, a value of 1 will apply the texture at it's full strength while a value of 0 will not apply the texture.

**Use Height Mask** - This will only apply the texture where the heightmap is applied on the terrain.

##### - Min Angle

The minimum angle that the texture can be applied to on the terrain.

##### - Max Angle

The maximum angle the terrain can be applied to on the terrain.
