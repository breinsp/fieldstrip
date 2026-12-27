namespace Fieldstrip.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Checks every file in demo/, and what happens with wrong ones. Ends with 1 if anything is not as it should be.</summary>
public partial class Tests : Node {
  private const string Plate = """{ "slab": [[0, 0], [10, 0], [10, 10], [0, 10]] }""";

  private int _failed;

  public override void _Ready() {
    try {
      var weapons = Files("res://demo/weapons");
      Check("there are weapons", weapons.Count > 0);
      foreach (var (name, weapon) in weapons) { Weapon(name, weapon); }
      foreach (var (name, optic) in Files("res://demo/optics")) { Optic(name, optic, weapons.Values); }
      foreach (var (name, part) in Files("res://demo/attachments")) { Attachment(name, part, weapons); }
      Moving(weapons["akm"]);
      Wrong();
    }
    catch (Exception e) {
      _failed++;
      GD.Print($"FAILED {e}");
    }
    GD.Print(_failed == 0 ? "ok all" : $"{_failed} failed");
    GetTree().Quit(_failed == 0 ? 0 : 1);
  }

  private static Dictionary<string, WeaponDesign> Files(string folder) =>
    DirAccess.GetFilesAt(folder).Where(file => file.EndsWith(".json")).ToDictionary(file => file[..^5], file => WeaponDesign.Load($"{folder}/{file}"));

  private void Weapon(string name, WeaponDesign weapon) {
    var whole = weapon.Whole();
    var box = whole.GetAabb();
    Near($"{name} is as long as the real one", box.Size.Z * 1000f, weapon.Length, 2f);
    Near($"{name} ends at its muzzle", box.End.Z, weapon.At(weapon.Points.Muzzle).Z, 0.002f);
    GD.Print($"ok {name}: {Points(whole).Length / 3} triangles");
    Check($"{name} is light enough to draw", Points(whole).Length / 3 is > 100 and < 4000);
    Check($"{name} aims over the tip of its front sight", Points(weapon.Mesh(WeaponPart.Sights)).Any(point => point.DistanceTo(weapon.At(weapon.Points.Post)) < 0.004f));
    Check($"{name} has something in the fist", Points(weapon.Mesh(WeaponPart.Body)).Count(point => point.Length() < 0.075f) > 8);
    Check($"{name} has a trigger ahead of the fist", weapon.Mesh(WeaponPart.Trigger).GetAabb().GetCenter() is { Z: > 0.02f and < 0.09f, Y: > 0f });
    if (weapon.Points.Support is not null) { Check($"{name} has something for the other hand", Points(whole).Any(point => point.DistanceTo(weapon.At(weapon.Points.Support)) < 0.08f)); }
    if (weapon.Points.Butt is not null) { Check($"{name} reaches the shoulder", weapon.At(weapon.Points.Butt).Z is < -0.1f and > -0.42f); }
    if (weapon.Has(WeaponPart.Magazine)) {
      var magazine = weapon.Mesh(WeaponPart.Magazine).GetAabb();
      Check($"{name} has a magazine around its own middle", magazine.Grow(0.02f).HasPoint(Vector3.Zero));
    }
    if (weapon.Has(WeaponPart.Bolt) && !weapon.Has(WeaponPart.Round)) { Check($"{name} throws cases out or is worked by hand", weapon.Points.Port is not null); }
    Check($"{name} takes an optic", weapon.Points.Rail is not null && Points(weapon.Whole(sights: false)).Any(point => point.DistanceTo(weapon.At(weapon.Points.Rail)) < 0.06f));
  }

  private void Optic(string name, WeaponDesign optic, IEnumerable<WeaponDesign> weapons) {
    var body = optic.Mesh(WeaponPart.Body).GetAabb();
    var glass = optic.Glass().GetAabb();
    Check($"{name} stands on the rail", MathF.Abs(body.Position.Y) < 0.006f);
    Check($"{name} has its glass inside", body.Grow(0.001f).Encloses(glass));
    var middle = optic.At(optic.Points.Glass);
    var toEye = new Vector3(middle.X, middle.Y, body.Position.Z - 0.1f);
    Check($"{name} has nothing in front of its glass", optic.Mesh(WeaponPart.Body).GenerateTriangleMesh().IntersectSegment(toEye, middle).Count == 0);
    Check($"{name} is looked through above every weapon", weapons.All(weapon => Weapon_(weapon, optic)));

    static bool Weapon_(WeaponDesign weapon, WeaponDesign optic) {
      var eye = weapon.At(weapon.Points.Rail) + optic.At(optic.Points.Glass);
      return !Points(weapon.Whole(sights: false)).Any(point => point.Y > eye.Y - (optic.Points.GlassRadius * 0.0005f) && MathF.Abs(point.X - eye.X) < 0.01f);
    }
  }

  private void Attachment(string name, WeaponDesign part, Dictionary<string, WeaponDesign> weapons) {
    if (part.Fits is not { } fitting) {
      Check($"{name} says where it goes", false);
      return;
    }
    var fits = 0;
    foreach (var (on, design) in weapons) {
      if (design.Place(fitting) is not { } place) { continue; }
      fits++;
      var weapon = Fieldstrip.Weapon.Create(design);
      var node = weapon.Attach(part)!;
      var box = node.Transform * node.GetAabb();
      Check($"{name} touches {on}", Points(design.Whole()).Any(point => box.Grow(0.03f).HasPoint(point)));
      Check($"{name} on {on} is as it was made", place.Basis.Determinant() is > 0.99f and < 1.01f);
      if (fitting == Fitting.Thread) {
        Check($"{name} is around the end of {on}", box.Position.Z < design.At(design.Points.Muzzle).Z + 0.0005f && box.End.Z > design.At(design.Points.Muzzle).Z - 0.002f);
        Near($"{name} is in line with the bore of {on}", box.GetCenter().X, design.At(design.Points.Muzzle).X, 0.001f);
      }
      if (fitting == Fitting.Under && design.Has(WeaponPart.Magazine)) { Check($"{name} is ahead of the magazine of {on}", box.Position.Z > design.At(design.Points.Well).Z); }
      weapon.Free();
    }
    Check($"{name} fits some weapons", fits > 3);
    if (weapons["pps-43"].Place(fitting) is null) { Check($"{name} does not go where there is no place for it", Fieldstrip.Weapon.Create(weapons["pps-43"]) is var bare && bare.Attach(part) is null && Freed(bare)); }

    static bool Freed(Node node) {
      node.Free();
      return true;
    }
  }

  private void Moving(WeaponDesign design) {
    var weapon = Fieldstrip.Weapon.Create(design);
    AddChild(weapon);
    var bare = Fieldstrip.Weapon.Create(design, sights: false);
    weapon.BoltBack = 1f;
    Near("the bolt goes back as far as it says", weapon[WeaponPart.Bolt]!.Position.Z * -1000f, design.Points.Travel, 0.1f);
    var home = weapon[WeaponPart.Magazine]!.Position;
    weapon.TakeApart(1f);
    Check("a magazine comes out", weapon[WeaponPart.Magazine]!.Position.Y < home.Y - 0.1f);
    weapon.TakeApart(0f);
    Check("and goes back in", weapon[WeaponPart.Magazine]!.Position.IsEqualApprox(home));
    Check("its own sights make room for an optic", bare[WeaponPart.Sights] is null);
    Check("one mesh for all of its kind", weapon[WeaponPart.Body]!.Mesh == bare[WeaponPart.Body]!.Mesh);
    bare.Free();
    weapon.Free();
  }

  private void Wrong() {
    Refuses("a misspelled name", $$"""{ "nmae": "x", "parts": { "body": [{{Plate}}] } }""", "nmae");
    Refuses("a weapon without a body", """{ "parts": {} }""", "body");
    Refuses("a magazine without a well", $$"""{ "parts": { "body": [{{Plate}}], "magazine": [{{Plate}}] } }""", "well");
    Refuses("a solid without a shape", """{ "parts": { "body": [{ "width": 3 }] } }""", "exactly one shape");
    Refuses("a solid with two", """{ "parts": { "body": [{ "rod": [0, 1], "box": [0, 0, 0] }] } }""", "exactly one shape");
    Refuses("an outline that crosses itself", """{ "parts": { "body": [{ "slab": [[0, 0], [10, 10], [10, 0], [0, 10]] }] } }""", "crosses itself");
    Refuses("an unknown color", """{ "parts": { "body": [{ "rod": [0, 1], "color": "puce" }] } }""", "puce");
    Refuses("a point with two numbers", """{ "points": { "grip": [1, 2] }, "parts": { "body": [{ "rod": [0, 1] }] } }""", "grip");
    Refuses("a rod with one number", """{ "parts": { "body": [{ "rod": [0] }] } }""", "rod");
    try {
      WeaponDesign.Load("res://demo/weapons/none.json");
      Check("a file that is not there", false);
    }
    catch (FormatException e) { Check("a file that is not there", e.Message.Contains("none.json")); }
  }

  private void Refuses(string what, string json, string says) {
    try {
      WeaponDesign.Parse(json);
      Check($"refuses {what}", false);
    }
    catch (FormatException e) { Check($"refuses {what}: {e.Message}", e.Message.Contains(says)); }
  }

  private static Vector3[] Points(Mesh mesh) => mesh.GetFaces();

  private void Near(string what, float got, float want, float by) => Check($"{what}: {got:0.###}, not {want:0.###}", MathF.Abs(got - want) <= by);

  private void Check(string what, bool good) {
    _failed += good ? 0 : 1;
    if (!good) { GD.Print($"FAILED {what}"); }
  }
}
