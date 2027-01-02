#nullable enable
namespace Fieldstrip;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

/// <summary>The parts of a weapon that can be taken off it, or that move.</summary>
public enum WeaponPart {
  Body,

  /// <summary>Its own ones, which an optic takes the place of.</summary>
  Sights,

  /// <summary>What an optic stands on where there is no rail. Only there with one.</summary>
  Mount,

  /// <summary>Or the slide: what goes back and forth with every shot.</summary>
  Bolt,

  /// <summary>What the supporting hand works.</summary>
  Pump,

  Trigger,
  Magazine,

  /// <summary>What a launcher is loaded with.</summary>
  Round,

  /// <summary>A handful of rounds, for a weapon without a magazine.</summary>
  Spare,
}

/// <summary>The places for things that go onto a weapon, one for each.</summary>
public enum Fitting {
  /// <summary>Around the end of the barrel: a silencer, a muzzle brake.</summary>
  Thread,

  /// <summary>Below what the other hand holds: a grip, a bipod.</summary>
  Under,

  /// <summary>On a side, or below a pistol: a laser, a light.</summary>
  Side,
}

/// <summary>
/// Where on a weapon everything is, in millimeters: x to its left, y up from the middle of the bore, z forward from the trigger.
/// What a weapon does not have is left out.
/// </summary>
public sealed record WeaponPoints {
  /// <summary>The middle of the right fist around the grip.</summary>
  public float[] Grip { get; init; } = [0f, 0f, 0f];

  /// <summary>Which way the grip goes up from there.</summary>
  public float[] GripUp { get; init; } = [0f, 1f, 0f];

  /// <summary>The middle of the left fist.</summary>
  public float[]? Support { get; init; }

  /// <summary>The line it closes around.</summary>
  public float[] SupportAlong { get; init; } = [0f, 0f, 1f];

  /// <summary>The middle of the shoulder plate, or where a tube lies on the shoulder.</summary>
  public float[]? Butt { get; init; }

  /// <summary>The tip of the front sight. One aims along the weapon through it.</summary>
  public float[]? Post { get; init; }

  /// <summary>Where the bottom of an optic goes.</summary>
  public float[]? Rail { get; init; }

  /// <summary>Where the round comes out, and of a light or a laser the light.</summary>
  public float[]? Muzzle { get; init; }

  /// <summary>Where a silencer or a muzzle brake begins. It goes over what is already there.</summary>
  public float[]? Thread { get; init; }

  /// <summary>Where the top of a grip or a bipod goes.</summary>
  public float[]? Under { get; init; }

  /// <summary>Where a light or a laser is held.</summary>
  public float[]? Side { get; init; }

  /// <summary>Which way it sticks out from there.</summary>
  public float[] SideOut { get; init; } = [1f, 0f, 0f];

  /// <summary>Where the empty cases come out.</summary>
  public float[]? Port { get; init; }

  /// <summary>Which way they fly.</summary>
  public float[] PortOut { get; init; } = [-1f, 0f, 0f];

  /// <summary>What a magazine, or the round of a launcher, turns around when it is taken out.</summary>
  public float[]? Well { get; init; }

  /// <summary>Which way it comes out.</summary>
  public float[] WellOut { get; init; } = [0f, -1f, 0f];

  /// <summary>The handle of the bolt or the slide.</summary>
  public float[]? Handle { get; init; }

  /// <summary>How far that goes back.</summary>
  public float Travel { get; init; } = 40f;

  /// <summary>The middle of the glass of an optic, and its <see cref="GlassRadius"/>.</summary>
  public float[]? Glass { get; init; }
  public float GlassRadius { get; init; }

  /// <summary>How wide and how high the glass is, if it is a window and not round. Its corners are cut off a little.</summary>
  public float[]? GlassSize { get; init; }

  internal IEnumerable<(string Name, float[] At)> All =>
    new (string, float[]?)[] {
      ("grip", Grip), ("gripUp", GripUp), ("support", Support), ("supportAlong", SupportAlong), ("butt", Butt), ("post", Post), ("rail", Rail), ("muzzle", Muzzle),
      ("thread", Thread), ("under", Under), ("side", Side), ("sideOut", SideOut),
      ("port", Port), ("portOut", PortOut), ("well", Well), ("wellOut", WellOut), ("handle", Handle), ("glass", Glass),
    }.Where(point => point.Item2 is not null).Select(point => (point.Item1, point.Item2!));
}

/// <summary>
/// A weapon, or an optic, as a file describes it, and the meshes that come of it. Those are in meters, with +Y up, +Z forward and the middle of the
/// right fist at the origin, so that every weapon sits in the same hand. See docs/config.md.
/// </summary>
public sealed class WeaponDesign {
  private static readonly JsonSerializerOptions _options = new() {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    // A misspelled name is an error, not a part that silently is not there.
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
  };

  /// <summary>What a file can use without saying what it is.</summary>
  private static readonly Dictionary<string, string> _colors = new() {
    ["blued"] = "#303236", ["dark"] = "#212224", ["black"] = "#09090a", ["polymer"] = "#1b1b1c", ["steel"] = "#6e6f70",
    ["wood"] = "#6e3c1c", ["darkwood"] = "#4d2612", ["tan"] = "#85704f", ["darktan"] = "#66553c", ["olive"] = "#414a2a",
    ["brass"] = "#a87d30", ["copper"] = "#8f4d2b", ["red"] = "#8c140f", ["white"] = "#c7c7bf", ["glow"] = "#" + WeaponKit.Glow.ToHtml(false),
  };

  private readonly Dictionary<WeaponPart, ArrayMesh> _meshes = [];
  private ArrayMesh? _whole;
  private ArrayMesh? _bare;
  private ArrayMesh? _glass;

  public string Name { get; init; } = "";

  /// <summary>What it is, in a line.</summary>
  public string About { get; init; } = "";

  /// <summary>How long the real one is, in millimeters. The tests hold the shape to it.</summary>
  public float Length { get; init; }

  public WeaponPoints Points { get; init; } = new();

  /// <summary>Of something that goes onto weapons: where. Its origin goes there.</summary>
  public Fitting? Fits { get; init; }

  /// <summary>More colors, by name.</summary>
  public Dictionary<string, string> Colors { get; init; } = [];

  public Dictionary<WeaponPart, Solid[]> Parts { get; init; } = [];

  /// <summary>Reads a file, from <c>res://</c>, <c>user://</c> or anywhere.</summary>
  /// <exception cref="FormatException">The file is missing or wrong; the message says where.</exception>
  public static WeaponDesign Load(string path) {
    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read) ?? throw new FormatException($"{path}: {FileAccess.GetOpenError()}");
    try { return Parse(file.GetAsText()); }
    catch (FormatException e) { throw new FormatException($"{path}: {e.Message}", e); }
  }

  /// <exception cref="FormatException">The text does not describe a weapon.</exception>
  public static WeaponDesign Parse(string json) {
    try {
      var design = JsonSerializer.Deserialize<WeaponDesign>(json, _options) ?? throw new FormatException("The file is empty.");
      foreach (var (name, point) in design.Points.All) { Solid.Point(point, name); }
      if (design.Points.GlassSize is { Length: not 2 }) { throw new FormatException("\"glassSize\" takes 2 numbers."); }
      if (!design.Has(WeaponPart.Body)) { throw new FormatException("\"parts\" has no \"body\"."); }
      if ((design.Has(WeaponPart.Magazine) || design.Has(WeaponPart.Round)) && design.Points.Well is null) {
        throw new FormatException("What goes into the weapon needs a \"well\" among the points.");
      }
      foreach (var part in design.Parts.Keys) { design.Draw(new(), part); }
      return design;
    }
    catch (Exception e) when (e is JsonException or ArgumentException) { throw new FormatException(e.Message, e); }
  }

  public bool Has(WeaponPart part) => Parts.TryGetValue(part, out var solids) && solids.Length > 0;

  /// <summary>One of the <see cref="Points"/> where the meshes have it: in meters, from the fist.</summary>
  public Vector3 At(float[]? point) => (Solid.Point(point ?? throw new InvalidOperationException($"{Name} has no such point."), "point") - Fist) * 0.001f;

  /// <summary>Where on it something of that kind goes, or null if this has no place for it.</summary>
  public Transform3D? Place(Fitting fitting) => fitting switch {
    Fitting.Thread when Points.Thread is not null => new(Basis.Identity, At(Points.Thread)),
    Fitting.Under when Points.Under is not null => new(Basis.Identity, At(Points.Under)),
    Fitting.Side when Points.Side is not null => new(Out(Towards(Points.SideOut)), At(Points.Side)),
    _ => null,
  };

  private static Basis Out(Vector3 way) => new(way, Vector3.Back.Cross(way), Vector3.Back);

  /// <summary>Which way, of length 1.</summary>
  public static Vector3 Towards(float[] way) => Solid.Point(way, "way").Normalized();

  /// <summary>
  /// The mesh of a part, built once and shared. A magazine and a round have their own origin, which goes to <see cref="WeaponPoints.Well"/>, and so does a spare round;
  /// all else belongs where the weapon is.
  /// </summary>
  public ArrayMesh Mesh(WeaponPart part) {
    if (!_meshes.TryGetValue(part, out var mesh)) {
      var kit = new WeaponKit { Origin = part switch {
        WeaponPart.Magazine or WeaponPart.Round => Solid.Point(Points.Well!, "well"),
        WeaponPart.Spare => Vector3.Zero,
        _ => Fist,
      } };
      Draw(kit, part);
      _meshes[part] = mesh = kit.Build();
    }
    return mesh;
  }

  /// <summary>All that is on it in one mesh, for seeing it from afar, with its own sights or with room for an optic.</summary>
  public ArrayMesh Whole(bool sights = true) {
    if ((sights ? _whole : _bare) is { } built) { return built; }
    var kit = new WeaponKit { Origin = Fist, Glows = false }; // nobody sees the dots from afar, and it stays one mesh to draw
    foreach (var part in Parts.Keys.Where(part => part is not (WeaponPart.Round or WeaponPart.Spare) && part != (sights ? WeaponPart.Mount : WeaponPart.Sights))) { Draw(kit, part); }
    var mesh = kit.Build();
    return sights ? _whole = mesh : _bare = mesh;
  }

  /// <summary>The glass of an optic, as a disc or a window of its own that is seen from behind. What is on it is up to its material.</summary>
  public ArrayMesh Glass() {
    if (_glass is not null) { return _glass; }
    var middle = At(Points.Glass);
    var edge = Points.GlassSize is { } size ? Window(size[0] * 0.0005f, size[1] * 0.0005f) : Disc(Points.GlassRadius * 0.001f);
    var points = new Vector3[edge.Length * 3];
    for (var i = 0; i < edge.Length; i++) {
      points[i * 3] = middle;
      points[(i * 3) + 1] = middle + edge[i];
      points[(i * 3) + 2] = middle + edge[(i + 1) % edge.Length];
    }
    var arrays = new Godot.Collections.Array();
    arrays.Resize((int)Godot.Mesh.ArrayType.Max);
    arrays[(int)Godot.Mesh.ArrayType.Vertex] = points;
    arrays[(int)Godot.Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Forward, points.Length).ToArray();
    _glass = new();
    _glass.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
    return _glass;
  }

  private static Vector3[] Disc(float radius) =>
    [.. Enumerable.Range(0, 24).Select(i => i * MathF.Tau / 24).Select(angle => radius * new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0f))];

  private static Vector3[] Window(float x, float y) {
    var cut = MathF.Min(x, y) * 0.2f;
    return [new(x, y - cut, 0f), new(x - cut, y, 0f), new(cut - x, y, 0f), new(-x, y - cut, 0f), new(-x, cut - y, 0f), new(cut - x, -y, 0f), new(x - cut, -y, 0f), new(x, cut - y, 0f)];
  }

  private Vector3 Fist => Solid.Point(Points.Grip, "grip");

  private void Draw(WeaponKit kit, WeaponPart part) {
    var number = 0;
    foreach (var solid in Parts[part]) {
      number++;
      try { solid.Draw(kit, Paint(solid.Color)); }
      catch (Exception e) when (e is FormatException or ArgumentException) { throw new FormatException($"{part}, number {number}: {e.Message}", e); }
    }
  }

  private Color Paint(string name) {
    var html = Colors.GetValueOrDefault(name) ?? _colors.GetValueOrDefault(name) ?? name;
    return Color.HtmlIsValid(html) ? Color.FromHtml(html) : throw new FormatException($"There is no color \"{name}\".");
  }
}
