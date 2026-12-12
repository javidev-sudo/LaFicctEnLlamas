<p align="center">
  <img src="Documentation~/hero.png" alt="Terrain Molder" width="1000">
</p>

<h3 align="center">Shapes terrain with stamps, layered so each one can be changed or taken away again.</h3>

<p align="center">Open it from <b>Window &gt; CookieJarTools &gt; Terrain Molder</b></p>

## Install

Unity 6000.0 or newer.

**In the Package Manager**

1. Open `Window > Package Manager`
2. Press **+**, then **Install package from git URL**
3. Paste this and press Add:

```
https://github.com/CookieJarTools/TerrainMolder.git
```

**Or by hand**, put this line in `Packages/manifest.json`:

```json
"com.cookiejartools.terrainmolder": "https://github.com/CookieJarTools/TerrainMolder.git"
```

## What it does

A stamp is a layer on the terrain, and the terrain is the sum of them. Move one, change one or take
one away and the rest are unaffected, because the whole thing is built again from what is left
rather than painted over.

**Four kinds of stamp.** A heightmap texture, a mesh raycast from above, a spline with a width and
a falloff, and a splatmap only stamp that paints without touching the heights.

**Texture rules** paint by height, by slope and by noise, either per stamp or from a shared biome
that several stamps point at.

**Live modes.** With Live Stamp Mode on, the terrain follows the gizmo while you drag it. With Live
Field Updates on, it follows the fields as you type. With both off nothing is rebuilt until you
press Update stamp, which is what you want once the stamps get heavy.

## Getting started

1. Open **Window > CookieJarTools > Terrain Molder**
2. Press **Create scene data** and save the asset somewhere in your project
3. Press **Add** and pick the kind of stamp you want
4. Drag the gizmo in the scene, or type into the fields

Everything you build lives in that one scene data asset, so it travels with the project and sits in
version control as a single file.

**Careful:** enabling the tool overwrites any terrain already in the open scene. The first screen
says so before anything happens.

## Worth knowing

- A 3D stamp is raycast straight down onto the mesh, so only its top surface becomes heights.
  Undersides and overhangs are ignored, and Scale Y sets how tall the result is as a fraction of
  the terrain's height range.
- **Terrain Y** moves the terrain objects in the world. **Base Height** raises the surface above
  them and uses part of the terrain's height range. Use the first when your world sits at a height,
  the second when you want ground under everything.
- The window warns when a stamp's heights would run past the terrain's ceiling and clip flat.

## Licence

Free to use, including in games you sell, under the PolyForm Shield License 1.0.0.
The one thing it does not allow is using it to make something that competes with the
tool itself. See [LICENSE.md](LICENSE.md).
