<div align="center">

# Fieldstrip

**Low-poly weapons for Godot, built from JSON, that come apart.**

[Quick start](#quick-start) · [What it does](#what-it-does) · [The files](docs/config.md)

<img src="docs/images/apart.png" alt="A low-poly rifle taken apart: magazine, bolt, trigger and sights hang around it" width="900">

</div>

A weapon is a text file: some forty plain solids in millimeters, and the points where hands, sights, magazine and
muzzle are. Fieldstrip makes meshes out of it, with every part that moves as a node of its own. There are
no model files and no textures.

It is a C# addon for Godot 4.7 without dependencies, and free to use for anything.

> [!NOTE]
> **This repository was built by Claude**, Anthropic's AI model, under the direction of
> [breinsp](https://github.com/breinsp). That covers the code, the weapons, the tests and the documentation.
> Expect mistakes, and check anything you want to rely on.

## Try it

You need the .NET build of [Godot 4.7](https://godotengine.org/download) and the .NET 8 SDK.

```
git clone https://github.com/breinsp/fieldstrip
cd fieldstrip
dotnet build
godot --path .
```

| | |
|---|---|
| **Left, Right** | The next weapon |
| **Drag, Up, Down** | Turn it, go nearer |
| **X** | Take it apart, and put it together again |
| **O** | The next optic |
| **P** | The next silencer, grip, light and so on |
| **Space** | Fire |
| **L** | Read the file again, after you changed it |

## What it does

<img src="docs/images/all.png" alt="Twenty-four low-poly weapons: rifles, submachine guns, pistols, a shotgun, sniper rifles and launchers" width="900">

- **24 weapons** to start from: rifles, submachine guns, pistols, a shotgun, a machine gun, sniper rifles and
  launchers. They are drawn by hand from what is published about the real ones, and as long as those are.
- **8 optics** that fit all of them, from a tiny reflex sight to a long scope. The glass is a mesh of its own, for a shader of yours.
- **7 attachments**: a silencer, a muzzle brake, two grips, a bipod, a laser and a flashlight, for every weapon that has a place for them.
- **Parts that move**: bolt or slide, pump, trigger, magazine, the round of a launcher.
- **The same hand everywhere.** The middle of the right fist is at the origin of every weapon, so one hand holds them all.
  The other hand, the shoulder, the sight line, the muzzle, the port and the well are points in the file.
- **Cheap to draw**: one material for everything, with the colors in the vertices, and 700 to 1,800 triangles a weapon. For
  seeing one from afar, `Whole()` is all of it in a single mesh.
- **Mistakes are told**, with the file, the part and the number of the solid. A misspelled name is an error too.

<img src="docs/images/optics.png" alt="Eight low-poly optics" width="900">

These are shapes to look at. Nothing in here says how a real weapon works inside.

## Quick start

Copy `addons/fieldstrip` into a Godot C# project, and the files you want from `demo`. There is no plugin to enable.

```csharp
using Fieldstrip;
using Godot;

public partial class Main : Node3D {
  public override void _Ready() {
    var weapon = Weapon.Create(WeaponDesign.Load("res://weapons/akm.json"));
    AddChild(weapon);

    weapon.BoltBack = 1f;                       // all the way back
    weapon[WeaponPart.Magazine]!.Visible = false;
    var muzzle = weapon.Design.At(weapon.Design.Points.Muzzle);  // in meters, on the weapon

    var scoped = Weapon.Create(WeaponDesign.Load("res://weapons/m4a1.json"), sights: false);
    scoped.Mount(WeaponDesign.Load("res://optics/holo.json"));
    scoped.Attach(WeaponDesign.Load("res://attachments/silencer.json"));
    AddChild(scoped);
  }
}
```

Meshes are built once per design and shared, so load a file once and keep the `WeaponDesign`.

## A file

```jsonc
{
  "name": "Stick",
  "points": {
    "grip": [0, -80, -50],        // the middle of the right fist: x to the left, y up from the bore, z forward from the trigger
    "muzzle": [0, 0, 400]
  },
  "parts": {
    "body": [
      { "slab": [[-60, -20], [150, -20], [150, 20], [-60, 20]], "width": 32, "bevel": 4, "color": "blued" },
      { "barrel": [150, 400], "radius": 9, "bore": 4, "color": "dark" },
      { "slab": [[-20, -20], [-62, -20], [-90, -130], [-50, -135]], "width": 30, "bevel": 6, "color": "wood" }
    ]
  }
}
```

[docs/config.md](docs/config.md) has all shapes, parts and points.

## Tests

`tools/test.sh` builds, then checks every file: that a weapon is as long as the real one, ends at its muzzle, has something in both hands,
aims over its front sight and takes every optic. Set `GODOT_BIN` if `godot` is not on your path.

## License

[0BSD](LICENSE). Do what you like with it, no credit needed. Names of weapons belong to their makers, who have nothing to do with this.
