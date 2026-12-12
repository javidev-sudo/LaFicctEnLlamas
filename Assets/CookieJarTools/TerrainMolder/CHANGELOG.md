# Changelog

All notable changes to this package are written here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this package follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.2.2] - 2026-10-14

### Added

- **Pictures for the readme and for the store.** A banner in the same shape as the rest of the
  shelf, and in `Marketing~` an Asset Store set at the sizes Unity asks for: icon 160x160, card
  420x280, cover 1950x1300, social 1200x630, and six screenshots over 1200 wide.
- **A turntable of the terrain**, as a GIF and as an animated PNG, in `Marketing~`.

### Changed

- The picture at the top of the readme now shows the terrain the demo stamps build, rather than
  the name on its own.

Nothing in the package itself changed, so there is nothing to upgrade for.

## [2.2.1] - 2026-10-13

### Changed

- **Stamp thumbnails are square.** The picture inside one has corners of its own, so rounding the
  frame around it only showed two edges that disagreed.
- **Load looks like a button standing still**, rather than only once the pointer is on it.
- Live Stamp Mode and Live Field Updates take the same corner as everything else on the row
  instead of being fully round, and so does Deselect.

## [2.2.0] - 2026-10-13

### Changed

- **The top of the window is one toolbar and one row of settings**, rather than three rows of
  controls that did not line up. The name, the asset it has open and its version sit together on
  the left, the actions on the right, and the live controls run along one line with hairlines
  between the groups instead of a box around each.
- **Whether a stamp is applying is a block down the end of its row**, green while it is going on
  the terrain and grey while it is not, in place of a tick in a box. A row that is off fades. The
  field that asked the same question in the editor pane is gone.
- **The fields are gathered into cards under small section labels** — General, Transform, Masks,
  Texture Rules — so the pane reads as a few groups rather than one long run of fields.
- **The tabs say how much is behind them**, and the half being shown rises into place rather than
  appearing.
- **The first screen says what the tool is for.** It was the company name stacked in three
  weights above a grey line; it is now a mark, the tool's name, a sentence, the warning as a
  strip with a mark on it, and the two ways in side by side with one of them primary.
- **A pane with nothing chosen says so**, in all three tabs, rather than being a rectangle of
  black.
- Everything that can be pressed gives a little under the pointer, and the row you are on wears
  the accent down its edge.

### Fixed

- **The window showed 2.0.1 while the package said 2.1.0.** They are the same number now.

## [2.1.0] - 2026-09-30

### Fixed

- **Nothing could be chosen: the Load button, both texture pickers and the mesh picker all
  failed** with "Failed to find correct ObjectSelector.Show() method". Unity 6.4 changed one
  argument of that internal method from a list of instance ids to a list of entity ids, and the
  lookup insisted on an exact match of all eight. It now matches only the parts that carry
  meaning and builds the call from the method's own parameters, so the next change of that kind
  passes it by.

### Changed

- **The window follows the house style used across the tools.** Near-black surfaces, hairline
  rules, small radii and one indigo accent: a single filled button with everything else quiet,
  live state as a pill, stamp kinds as tinted badges, warnings as amber notes, and segmented
  tabs. Every class name is as it was, so nothing about the window behaves differently.
- **It handles a narrow window.** Under 760px the stamp column shrinks and the live interval
  slider steps aside; under 560px the list sits above the editor instead of beside it.
- **The empty screen has something to look at** rather than a wall of text over a bare button.

## [2.0.1] - 2026-09-23

### Added

- The package, as it stands: shapes terrain with stamps: heights, splatmaps, meshes and splines, layered so each stamp can be changed or taken away again.
