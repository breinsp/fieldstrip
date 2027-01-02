# The files

A weapon, an optic or anything else that goes onto a weapon is one JSON file. Comments and trailing commas are allowed. A name that Fieldstrip does not know is an error.

Everything is in millimeters: **x** to the weapon's left, **y** up from the middle of the bore, **z** forward from the trigger.
What comes out is in meters, with the middle of the right fist (`grip`) at the origin, +Y up and +Z forward.

| | |
|---|---|
| `name`, `about` | What it is called, and a line about it |
| `length` | How long the real one is. Only the tests look at it |
| `fits` | Of what goes onto weapons and is no optic: `thread`, `under` or `side`, the point its origin goes to |
| `points` | Where things are, see below |
| `colors` | More colors by name: `{ "smoke": "#4c3a24" }` |
| `parts` | The solids of every part |

## Points

`[x, y, z]`. Leave out what a weapon does not have.

| | |
|---|---|
| `grip`, `gripUp` | The middle of the right fist, and which way the grip goes up from there |
| `support`, `supportAlong` | The middle of the left fist, and the line it closes around. Forward if left out |
| `butt` | The middle of the shoulder plate, or where a tube lies on the shoulder |
| `post` | The tip of the front sight. One aims straight ahead through it |
| `rail` | Where the bottom of an optic goes |
| `muzzle` | Where the round comes out, and of a light or a laser the light |
| `thread` | Where a silencer or a muzzle brake begins. It goes over what is already there |
| `under` | Where the top of a grip or a bipod goes |
| `side`, `sideOut` | Where a light or a laser is held, and which way it sticks out from there. To the left if left out |
| `port`, `portOut` | Where empty cases come out, and which way they fly |
| `well`, `wellOut` | The origin of the magazine, or of a launcher's round, and which way it comes out |
| `handle`, `travel` | The handle of the bolt, and how far it goes back (one number) |
| `glass`, `glassRadius` | Of an optic: the glass one looks into. In a closed tube it has to be nearer to the eye than what closes it |
| `glassSize` | How wide and how high it is, `[30, 22]`, if it is a window and not round. `glassRadius` is then about half its height |

For an optic, y is up from the rail and z forward from the middle of its clamp. For what goes to `thread` and `under`, the axes are those of the weapon.
For what goes to `side`, x is away from the weapon.

## Parts

| | |
|---|---|
| `body` | All that does not move. The only one that has to be there |
| `sights` | Its own sights, which make room for an optic |
| `mount` | What an optic stands on where there is no rail. Only there with one |
| `bolt` | Or the slide: what goes back and forth with every shot |
| `pump` | What the supporting hand works |
| `trigger` | |
| `magazine` | Its origin is `well` |
| `round` | What a launcher is loaded with. Its origin is `well` too |
| `spare` | A single round for a weapon without a magazine, around its own middle |

## Solids

Each has exactly one of these:

| | | Goes with |
|---|---|---|
| `slab` | A plate, by its outline from the side: `[[z, y], …]`. Dents are fine, crossing itself is not | `width`, `bevel`, `x` |
| `bar` | A strip bent along a line of `[z, y]`: a trigger guard, a wire stock | `width`, `thick`, `x` |
| `tube` | Turned on a lathe: `[[z, radius], …]`. Going back again makes the inside of a bore | `y`, `x`, `sides` |
| `rod` | A round bar along the weapon, `[z, z]` | `radius`, `y`, `x`, `sides` |
| `barrel` | A rod with a hole in front, `[z, z]` | `radius`, `bore`, `y`, `x`, `sides` |
| `strut` | A round bar between any two points, `[[x, y, z], [x, y, z]]` | `radius`, `sides` |
| `box` | Its middle, `[x, y, z]` | `size`, `bevel` |
| `loft` | A long body that changes: `[[z, bottom, top, width, corner], …]`, `corner` being how much of the corners is off | |
| `rail` | A toothed rail, `[z, z]`, its top at `y` | `y`, `width` |

And any of them:

| | |
|---|---|
| `color` | `blued`, `dark`, `black`, `polymer`, `steel`, `wood`, `darkwood`, `tan`, `darktan`, `olive`, `brass`, `copper`, `red`, `white`, `glow` (the dots of night sights, as bright in the dark as by day), one from `colors`, or `#rrggbb` |
| `mirror` | `true` for the same again on the other side |
| `repeat` | `{ "count": 5, "step": [0, 0, 14] }` for a row |
