#nullable enable
namespace Fieldstrip;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Builds what weapons are made of out of a few plain solids: flat shaded, with a color for every face and one material for all.
/// Everything goes in in millimeters and in the weapon's own frame (+Y up, +Z towards the muzzle, +X to its left), and comes out in meters.
/// </summary>
public sealed class WeaponKit {
  private const float Unit = 0.001f;

  private static StandardMaterial3D? _paint;
  private static StandardMaterial3D? _light;

  private readonly List<Vector3> _points = [];
  private readonly List<Vector3> _normals = [];
  private readonly List<Color> _colors = [];
  private readonly List<Vector3> _lit = [];

  /// <summary>What is at the middle of the finished mesh, in millimeters.</summary>
  public Vector3 Origin { get; init; }

  /// <summary>By how much everything that follows is moved, in millimeters.</summary>
  public Vector3 Offset { get; set; }

  /// <summary>Whether what follows goes on the other side of the weapon.</summary>
  public bool Mirrored { get; set; }

  /// <summary>What all of it is painted with.</summary>
  public static StandardMaterial3D Paint => _paint ??= new() {
    VertexColorUseAsAlbedo = true,
    VertexColorIsSrgb = true,
    Roughness = 0.62f,
    Metallic = 0.12f,
  };

  /// <summary>The color of the small dots on night sights. What has it gives a little light of its own, if it <see cref="Glows"/>.</summary>
  public static readonly Color Glow = new("#58a866");

  public bool Glows { get; init; } = true;

  /// <summary>What the dots are painted with: as bright by night as by day.</summary>
  public static StandardMaterial3D Light => _light ??= new() {
    AlbedoColor = Glow,
    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
  };

  public int Triangles => (_points.Count + _lit.Count) / 3;

  public ArrayMesh Build() {
    var mesh = new ArrayMesh();
    if (_points.Count == 0) {
      return mesh;
    }

    using var arrays = new Godot.Collections.Array();
    arrays.Resize((int)Mesh.ArrayType.Max);
    arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
    arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
    arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
    mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    mesh.SurfaceSetMaterial(0, Paint);
    if (_lit.Count > 0) {
      using var dots = new Godot.Collections.Array();
      dots.Resize((int)Mesh.ArrayType.Max);
      dots[(int)Mesh.ArrayType.Vertex] = _lit.ToArray();
      mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, dots);
      mesh.SurfaceSetMaterial(1, Light);
    }

    return mesh;
  }

  /// <summary>A plate as seen from the side, `width` thick around `x`, its edges broken by `bevel`. The outline may go round either way and have dents, but not cross itself. Where it has no room for the bevel, that is narrower.</summary>
  public void Slab(Color color, float width, float bevel, (float Z, float Y)[] outline, float x = 0.0f) {
    var edge = outline.Select(point => new Vector2(point.Z, point.Y)).ToArray();
    if (Area(edge) < 0.0f) {
      Array.Reverse(edge);
    }

    var face = bevel > 0.0f ? Inset(edge, bevel) : edge;
    var (outer, inner) = (width * 0.5f, (width * 0.5f) - bevel);
    var triangles = Geometry2D.TriangulatePolygon(face);
    for (var narrower = bevel * 0.5f; triangles.Length == 0 && narrower > 0.1f; narrower *= 0.5f) {
      face = Inset(edge, narrower);
      triangles = Geometry2D.TriangulatePolygon(face);
    }

    if (triangles.Length == 0 || Geometry2D.TriangulatePolygon(edge).Length == 0) {
      throw new ArgumentException($"An outline that crosses itself: {string.Join(' ', outline)}", nameof(outline));
    }

    for (var i = 0; i < triangles.Length; i += 3) {
      foreach (var side in new[] { 1.0f, -1.0f }) {
        Triangle(At(face[triangles[i]], side * outer), At(face[triangles[i + 1]], side * outer), At(face[triangles[i + 2]], side * outer), new(side, 0.0f, 0.0f), color);
      }
    }

    for (var i = 0; i < edge.Length; i++) {
      var next = (i + 1) % edge.Length;
      var along = edge[next] - edge[i];
      var away = new Vector3(0.0f, -along.X, along.Y).Normalized();
      Quad(At(edge[i], -inner), At(edge[next], -inner), At(edge[next], inner), At(edge[i], inner), away, color);
      if (bevel > 0.0f) {
        foreach (var side in new[] { 1.0f, -1.0f }) {
          Quad(At(edge[i], side * inner), At(edge[next], side * inner), At(face[next], side * outer), At(face[i], side * outer), away + new Vector3(side, 0.0f, 0.0f), color);
        }
      }
    }

    Vector3 At(Vector2 point, float off) => new(x + off, point.Y, point.X);
  }

  /// <summary>A strip of metal bent along a line, as seen from the side: a trigger guard, a wire stock.</summary>
  public void Bar(Color color, float width, float thick, (float Z, float Y)[] line, float x = 0.0f) {
    var path = line.Select(point => new Vector2(point.Z, point.Y)).ToArray();
    var (one, other) = (new List<(float, float)>(), new List<(float, float)>());
    for (var i = 0; i < path.Length; i++) {
      var before = (path[Math.Max(i, 1)] - path[Math.Max(i, 1) - 1]).Normalized();
      var after = (path[Math.Min(i + 1, path.Length - 1)] - path[Math.Min(i + 1, path.Length - 1) - 1]).Normalized();
      var off = Corner(before, after) * thick * 0.5f;
      one.Add((path[i].X + off.X, path[i].Y + off.Y));
      other.Add((path[i].X - off.X, path[i].Y - off.Y));
    }

    other.Reverse();
    Slab(color, width, 0.0f, [.. one, .. other], x);
  }

  /// <summary>Something turned on a lathe, around a line along the weapon: from the back to the front, how thick it is where. Going back again makes the inside of a bore.</summary>
  public void Tube(Color color, (float Z, float Radius)[] profile, float y, float x = 0.0f, int sides = 8) {
    for (var i = 0; i + 1 < profile.Length; i++) {
      var (from, to) = (profile[i], profile[i + 1]);
      for (var side = 0; side < sides; side++) {
        var (a, b) = (Spoke(side, sides), Spoke(side + 1, sides));
        var away = ((a + b) * (to.Z - from.Z)) + new Vector3(0.0f, 0.0f, 2.0f * (from.Radius - to.Radius));
        Quad(At(a, from), At(b, from), At(b, to), At(a, to), away, color);
      }
    }

    Vector3 At(Vector3 spoke, (float Z, float Radius) ring) => new(x + (spoke.X * ring.Radius), y + (spoke.Y * ring.Radius), ring.Z);
  }

  /// <summary>The same, closed at both ends.</summary>
  public void Rod(Color color, float from, float to, float radius, float y, float x = 0.0f, int sides = 8) =>
    Tube(color, [(from, 0.0f), (from, radius), (to, radius), (to, 0.0f)], y, x, sides);

  /// <summary>A barrel: a rod with a hole in front.</summary>
  public void Barrel(Color color, float from, float to, float radius, float bore, float y, float x = 0.0f, int sides = 8) {
    Tube(color, [(from, 0.0f), (from, radius), (to, radius), (to, bore)], y, x, sides);
    Tube(Colors.Black, [(to, bore), (to - 12.0f, bore), (to - 12.0f, 0.0f)], y, x, sides);
  }

  /// <summary>A round bar from anywhere to anywhere.</summary>
  public void Strut(Color color, Vector3 from, Vector3 to, float radius, int sides = 6) {
    var along = (to - from).Normalized();
    var up = along.Cross(MathF.Abs(along.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
    var across = along.Cross(up);
    for (var side = 0; side < sides; side++) {
      var (a, b) = (Turned(side), Turned(side + 1));
      Quad(from + a, from + b, to + b, to + a, a + b, color);
      Triangle(from, from + a, from + b, -along, color);
      Triangle(to, to + a, to + b, along, color);
    }

    Vector3 Turned(int side) {
      var spoke = Spoke(side, sides);
      return ((up * spoke.X) + (across * spoke.Y)) * radius;
    }
  }

  public void Box(Color color, Vector3 middle, Vector3 size, float bevel = 0.0f) {
    var (z, y) = (size.Z * 0.5f, size.Y * 0.5f);
    Slab(color, size.X, bevel, [(middle.Z - z, middle.Y - y), (middle.Z + z, middle.Y - y), (middle.Z + z, middle.Y + y), (middle.Z - z, middle.Y + y)], middle.X);
  }


  /// <summary>A long body whose cross-section, a box with broken corners, changes from the back to the front: stocks, handguards.</summary>
  public void Loft(Color color, params (float Z, float Bottom, float Top, float Width, float Corner)[] sections) {
    var rings = sections.Select(Ring).ToArray();
    for (var i = 0; i + 1 < rings.Length; i++) {
      var inside = (rings[i].Aggregate((a, b) => a + b) + rings[i + 1].Aggregate((a, b) => a + b)) / 16.0f;
      for (var corner = 0; corner < 8; corner++) {
        var next = (corner + 1) % 8;
        var middle = (rings[i][corner] + rings[i][next] + rings[i + 1][next] + rings[i + 1][corner]) * 0.25f;
        Quad(rings[i][corner], rings[i][next], rings[i + 1][next], rings[i + 1][corner], (middle - inside) with { Z = 0.0f }, color);
      }
    }

    foreach (var (ring, away) in new[] { (rings[0], Vector3.Forward), (rings[^1], Vector3.Back) }) {
      for (var corner = 1; corner < 7; corner++) {
        Triangle(ring[0], ring[corner], ring[corner + 1], away, color);
      }
    }

    static Vector3[] Ring((float Z, float Bottom, float Top, float Width, float Corner) at) {
      var (half, cut) = (at.Width * 0.5f, at.Corner);
      return
      [
        new(half - cut, at.Bottom, at.Z), new(half, at.Bottom + cut, at.Z), new(half, at.Top - cut, at.Z), new(half - cut, at.Top, at.Z),
        new(cut - half, at.Top, at.Z), new(-half, at.Top - cut, at.Z), new(-half, at.Bottom + cut, at.Z), new(cut - half, at.Bottom, at.Z),
      ];
    }
  }

  /// <summary>What sights are clamped to, its top at `y`.</summary>
  public void Rail(Color color, float y, float from, float to, float width = 21.0f) {
    const float Pitch = 16.0f;
    const float Tooth = 9.0f;
    Box(color, new(0.0f, y - 8.0f, (from + to) * 0.5f), new(width * 0.78f, 10.0f, to - from));
    for (var at = from; at + Tooth <= to + 0.1f; at += Pitch) {
      Box(color, new(0.0f, y - 1.5f, at + (Tooth * 0.5f)), new(width, 3.0f, Tooth));
    }
  }

  private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 away, Color color) {
    Triangle(a, b, c, away, color);
    Triangle(a, c, d, away, color);
  }

  private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 away, Color color) {
    (a, b, c) = (Placed(a), Placed(b), Placed(c));
    if (Mirrored) { away.X = -away.X; }
    var normal = (b - a).Cross(c - a);
    if (normal.LengthSquared() < 1e-6f) {
      return; // the tip of something turned on a lathe
    }

    normal = normal.Normalized();
    if (normal.Dot(away) < 0.0f) {
      normal = -normal;
      (b, c) = (c, b);
    }

    if (Glows && color == Glow) {
      _lit.AddRange(new[] { a, c, b }.Select(point => (point - Origin) * Unit));
      return;
    }

    foreach (var point in new[] { a, c, b }) { // Godot's front faces go clockwise
      _points.Add((point - Origin) * Unit);
      _normals.Add(normal);
      _colors.Add(color);
    }
  }

  private Vector3 Placed(Vector3 point) {
    point += Offset;
    return Mirrored ? point with { X = -point.X } : point;
  }

  private static Vector3 Spoke(int side, int sides) {
    var (sin, cos) = MathF.SinCos(MathF.Tau * (side + 0.5f) / sides); // a flat on top
    return new(sin, cos, 0.0f);
  }

  private static float Area(Vector2[] outline) {
    var twice = 0.0f;
    for (var i = 0; i < outline.Length; i++) {
      twice += outline[i].Cross(outline[(i + 1) % outline.Length]);
    }

    return twice * 0.5f;
  }

  /// <summary>Every edge of an outline that goes round to the left, moved inwards: as far as no edge turns round by it.</summary>
  private static Vector2[] Inset(Vector2[] outline, float by) {
    var count = outline.Length;
    var ways = outline.Select((point, i) => Corner(
      (point - outline[(i + count - 1) % count]).Normalized(), (outline[(i + 1) % count] - point).Normalized())).ToArray();
    for (var i = 0; i < count; i++) {
      var edge = outline[(i + 1) % count] - outline[i];
      var shorter = -(ways[(i + 1) % count] - ways[i]).Dot(edge.Normalized());
      if (shorter > 0.0f) {
        by = MathF.Min(by, 0.9f * edge.Length() / shorter);
      }
    }

    return [.. outline.Select((point, i) => point + (by * ways[i]))];
  }

  /// <summary>To the left at a bend, as far as it takes to be one away from both lines.</summary>
  private static Vector2 Corner(Vector2 before, Vector2 after) {
    var (a, b) = (new Vector2(-before.Y, before.X), new Vector2(-after.Y, after.X));
    return (a + b) / MathF.Max(1.0f + a.Dot(b), 0.4f);
  }
}
