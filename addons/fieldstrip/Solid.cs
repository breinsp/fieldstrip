#nullable enable
namespace Fieldstrip;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// One of the plain bodies a weapon is put together from, as it stands in a file: exactly one of the shapes, and what goes with it.
/// Everything is in millimeters. See docs/config.md.
/// </summary>
public sealed record Solid {
  /// <summary>A plate seen from the side: its outline as (z, y). With <see cref="Width"/>, <see cref="Bevel"/> and <see cref="X"/>.</summary>
  public float[][]? Slab { get; init; }

  /// <summary>A strip bent along a line of (z, y). With <see cref="Width"/>, <see cref="Thick"/> and <see cref="X"/>.</summary>
  public float[][]? Bar { get; init; }

  /// <summary>Turned on a lathe: (z, radius) from the back to the front. With <see cref="Y"/>, <see cref="X"/> and <see cref="Sides"/>.</summary>
  public float[][]? Tube { get; init; }

  /// <summary>A round bar along the weapon, from z to z. With <see cref="Radius"/>, <see cref="Y"/>, <see cref="X"/> and <see cref="Sides"/>.</summary>
  public float[]? Rod { get; init; }

  /// <summary>A rod with a hole in front of the radius <see cref="Bore"/>.</summary>
  public float[]? Barrel { get; init; }

  /// <summary>A round bar from one point to another. With <see cref="Radius"/>.</summary>
  public float[][]? Strut { get; init; }

  /// <summary>The middle of a box. With <see cref="Size"/> and <see cref="Bevel"/>.</summary>
  public float[]? Box { get; init; }

  /// <summary>A long body whose cross-section changes: (z, bottom, top, width, how much of the corners is off).</summary>
  public float[][]? Loft { get; init; }

  /// <summary>A rail for sights, from z to z, its top at <see cref="Y"/>.</summary>
  public float[]? Rail { get; init; }

  /// <summary>The name of a color, or one like <c>#8a6a30</c>.</summary>
  public string Color { get; init; } = "black";

  public float X { get; init; }
  public float Y { get; init; }
  public float Width { get; init; } = 20f;
  public float Bevel { get; init; }
  public float Thick { get; init; } = 3f;
  public float Radius { get; init; } = 5f;
  public float Bore { get; init; } = 4f;
  public int Sides { get; init; } = 8;
  public float[]? Size { get; init; }

  /// <summary>The same once more on the other side.</summary>
  public bool Mirror { get; init; }

  /// <summary>The same several times.</summary>
  public Repeat? Repeat { get; init; }

  internal void Draw(WeaponKit kit, Color color) {
    var given = new object?[] { Slab, Bar, Tube, Rod, Barrel, Strut, Box, Loft, Rail }.Count(shape => shape is not null);
    if (given != 1) { throw new FormatException($"A solid needs exactly one shape, and this one has {given}."); }
    foreach (var side in Mirror ? new[] { false, true } : [false]) {
      kit.Mirrored = side;
      for (var i = 0; i < (Repeat?.Count ?? 1); i++) {
        kit.Offset = Repeat is null ? Vector3.Zero : Point(Repeat.Step, "repeat.step") * i;
        Once(kit, color);
      }
    }
    kit.Mirrored = false;
    kit.Offset = Vector3.Zero;
  }

  private void Once(WeaponKit kit, Color color) {
    if (Slab is not null) { kit.Slab(color, Width, Bevel, Pairs(Slab, "slab", 3), X); }
    if (Bar is not null) { kit.Bar(color, Width, Thick, Pairs(Bar, "bar", 2), X); }
    if (Tube is not null) { kit.Tube(color, Pairs(Tube, "tube", 2), Y, X, Sides); }
    if (Rod is not null) { kit.Rod(color, Rod[0], Numbers(Rod, "rod", 2)[1], Radius, Y, X, Sides); }
    if (Barrel is not null) { kit.Barrel(color, Barrel[0], Numbers(Barrel, "barrel", 2)[1], Radius, Bore, Y, X, Sides); }
    if (Strut is not null) { kit.Strut(color, Point(Strut[0], "strut"), Point(Strut[^1], "strut"), Radius, Sides); }
    if (Box is not null) { kit.Box(color, Point(Box, "box"), Point(Size ?? [], "size"), Bevel); }
    if (Rail is not null) { kit.Rail(color, Y, Rail[0], Numbers(Rail, "rail", 2)[1], Width); }
    if (Loft is not null) { kit.Loft(color, [.. Loft.Select(at => Numbers(at, "loft", 5)).Select(at => (at[0], at[1], at[2], at[3], at[4]))]); }
  }

  internal static Vector3 Point(float[] at, string name) {
    Numbers(at, name, 3);
    return new(at[0], at[1], at[2]);
  }

  private static float[] Numbers(float[] given, string name, int count) =>
    given.Length == count ? given : throw new FormatException($"\"{name}\" takes {count} numbers, not {given.Length}.");

  private static (float, float)[] Pairs(IReadOnlyCollection<float[]> given, string name, int least) =>
    given.Count >= least ? [.. given.Select(at => (Numbers(at, name, 2)[0], at[1]))] : throw new FormatException($"\"{name}\" needs {least} points.");
}

/// <summary>How often, and how far apart in millimeters.</summary>
public sealed record Repeat(int Count, float[] Step);
