#nullable enable
namespace Fieldstrip;

using System;
using System.Collections.Generic;
using Godot;

/// <summary>A weapon with every part a node of its own, so that they can move. The middle of the right fist is at its origin.</summary>
public partial class Weapon : Node3D {
  private readonly Dictionary<WeaponPart, MeshInstance3D> _parts = [];
  private static StandardMaterial3D? _pane;
  private float _back;
  private float _pumped;

  public WeaponDesign Design { get; private set; } = null!;

  /// <summary><paramref name="sights"/>: with its own ones, or without for an optic. <paramref name="loaded"/>: with what a launcher fires.</summary>
  public static Weapon Create(WeaponDesign design, bool sights = true, bool loaded = true) {
    var weapon = new Weapon { Name = "Weapon", Design = design };
    foreach (var part in design.Parts.Keys) {
      if (!design.Has(part) || part == WeaponPart.Spare || part == (sights ? WeaponPart.Mount : WeaponPart.Sights) || (part == WeaponPart.Round && !loaded)) { continue; }
      var node = new MeshInstance3D { Name = part.ToString(), Mesh = design.Mesh(part), Position = Home(design, part) };
      weapon._parts[part] = node;
      weapon.AddChild(node);
    }
    return weapon;
  }

  /// <summary>Puts an optic on the rail. Its glass is the child "Glass", for a material of your own.</summary>
  public Node3D Mount(WeaponDesign optic) {
    var node = Optic(optic);
    node.Position = Design.At(Design.Points.Rail);
    AddChild(node);
    return node;
  }

  /// <summary>Puts a silencer, a grip, a light or the like where it goes; null if the weapon has no place for it.</summary>
  public MeshInstance3D? Attach(WeaponDesign part) {
    if (part.Fits is not { } fitting || Design.Place(fitting) is not { } place) { return null; }
    var node = new MeshInstance3D { Name = fitting.ToString(), Mesh = part.Mesh(WeaponPart.Body), Transform = place };
    AddChild(node);
    return node;
  }

  /// <summary>An optic by itself.</summary>
  public static Node3D Optic(WeaponDesign optic) {
    var node = new MeshInstance3D { Name = "Optic", Mesh = optic.Mesh(WeaponPart.Body) };
    node.AddChild(new MeshInstance3D { Name = "Glass", Mesh = optic.Glass(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = _pane ??= new() {
      AlbedoColor = new(0.45f, 0.65f, 0.75f, 0.25f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.1f,
    } });
    return node;
  }

  /// <summary>A part, or null if it has none.</summary>
  public MeshInstance3D? this[WeaponPart part] => _parts.GetValueOrDefault(part);

  /// <summary>Where a part belongs.</summary>
  public static Vector3 Home(WeaponDesign design, WeaponPart part) => part is WeaponPart.Magazine or WeaponPart.Round ? design.At(design.Points.Well) : Vector3.Zero;

  /// <summary>How far the bolt is back, from 0 to 1.</summary>
  public float BoltBack {
    get => _back;
    set {
      _back = value;
      if (this[WeaponPart.Bolt] is { } bolt) { bolt.Position = (Vector3.Forward * value * Design.Points.Travel * 0.001f); }
    }
  }

  /// <summary>How far the pump is back, from 0 to 1.</summary>
  public float PumpBack {
    get => _pumped;
    set {
      _pumped = value;
      if (this[WeaponPart.Pump] is { } pump) { pump.Position = (Vector3.Forward * value * Design.Points.Travel * 0.001f); }
    }
  }

  /// <summary>Takes it apart, as if on a table: 0 is together, 1 is with room between all parts.</summary>
  public void TakeApart(float much) {
    foreach (var (part, node) in _parts) {
      node.Position = Home(Design, part) + (much * part switch {
        WeaponPart.Magazine => WeaponDesign.Towards(Design.Points.WellOut) * 0.14f,
        WeaponPart.Round => WeaponDesign.Towards(Design.Points.WellOut) * 0.45f,
        WeaponPart.Sights or WeaponPart.Mount => Vector3.Up * 0.06f,
        WeaponPart.Bolt => Vector3.Up * 0.11f,
        WeaponPart.Pump => Vector3.Down * 0.09f,
        WeaponPart.Trigger => Vector3.Down * 0.05f,
        _ => Vector3.Zero,
      });
    }
  }
}
