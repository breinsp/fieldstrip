namespace Fieldstrip.Demo;

using System;
using System.Linq;
using Godot;

/// <summary>
/// Looks at one weapon after the other. With <c>-- --shot=picture.png</c> it takes a picture and ends: of <c>--weapon=akm</c>, or of several with
/// <c>--weapons=akm,p90</c> or <c>all</c> side by side; <c>--apart=1</c> takes it apart, <c>--turn=30</c> turns it, <c>--optic=holo</c> puts a sight on, <c>--with=silencer,bipod</c> other things, <c>--side</c> looks at it square from its right.
/// </summary>
public partial class Demo : Node3D {
  private const string Folder = "res://demo/weapons";
  private const string Optics = "res://demo/optics";
  private const string Attachments = "res://demo/attachments";

  private string[] _files = [];
  private string[] _optics = [];
  private string[] _attachments = [];
  private string[] _with = [];
  private int _shown;
  private int _optic = -1;
  private Weapon? _weapon;
  private Node3D _table = null!;
  private Camera3D _camera = null!;
  private Label _label = null!;
  private float _turn = -58f;
  private float _tilt = 14f;
  private float _near = 1f;
  private float _apart;
  private float _wanted;
  private float _shot = 1f;
  private bool _spins = true;

  public override async void _Ready() {
    AddChild(new WorldEnvironment { Environment = new() {
      BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0.60f, 0.65f, 0.68f),
      AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new(0.80f, 0.88f, 1f), AmbientLightEnergy = 0.75f,
      TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.15f,
    } });
    AddChild(new DirectionalLight3D { RotationDegrees = new(-48f, 150f, 0f), LightEnergy = 1.7f, LightColor = new(1f, 0.96f, 0.88f) });
    AddChild(new DirectionalLight3D { RotationDegrees = new(-10f, -60f, 0f), LightEnergy = 0.5f });
    AddChild(_table = new());
    AddChild(_camera = new() { Fov = 24f, Near = 0.02f, Current = true });
    _files = Names(Folder);
    _optics = Names(Optics);
    _optic = Array.IndexOf(_optics, Option("optic"));
    _attachments = Names(Attachments);
    _with = Option("with")?.Split(',') ?? [];
    var layer = new CanvasLayer();
    AddChild(layer);
    layer.AddChild(_label = new() { Position = new(28f, 22f) });
    _label.AddThemeFontSizeOverride("font_size", 24);
    _label.AddThemeColorOverride("font_color", new(0.08f, 0.09f, 0.1f));

    if (Option("shot") is { } path) {
      _label.Visible = false;
      SetProcess(false);
      try { Pose(); }
      catch (FormatException wrong) {
        GD.PrintErr(wrong.Message);
        GetTree().Quit(1);
        return;
      }
      for (var i = 0; i < 4; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
      await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
      GetViewport().GetTexture().GetImage().SavePng(path);
      GetTree().Quit();
      return;
    }
    Show(Math.Max(Array.IndexOf(_files, Option("weapon") ?? "akm"), 0));
  }

  private static string[] Names(string folder) => [.. DirAccess.GetFilesAt(folder).Where(file => file.EndsWith(".json")).Select(file => file[..^5]).Order()];

  private Weapon Build(string name) {
    var optic = _optic < 0 ? null : WeaponDesign.Load($"{Optics}/{_optics[_optic]}.json");
    var weapon = Weapon.Create(WeaponDesign.Load($"{Folder}/{name}.json"), sights: optic is null);
    if (optic is not null) { weapon.Mount(optic); }
    foreach (var part in _with) { weapon.Attach(WeaponDesign.Load($"{Attachments}/{part}.json")); }
    return weapon;
  }

  private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith($"--{name}="))?[(name.Length + 3)..];

  private void Pose() {
    var names = Option("weapons") is { } many ? (many is "optics" or "attachments" ? [] : many == "all" ? _files : many.Split(',')) : [Option("weapon") ?? "akm"];
    var weapons = names.Select(Build).ToArray();
    if (Option("weapons") == "optics") { weapons = [.. _optics.Select(name => Weapon.Create(WeaponDesign.Load($"{Optics}/{name}.json")))]; }
    if (Option("weapons") == "attachments") { weapons = [.. _attachments.Select(name => Weapon.Create(WeaponDesign.Load($"{Attachments}/{name}.json")))]; }
    var apart = float.Parse(Option("apart") ?? "0");
    foreach (var weapon in weapons) { weapon.TakeApart(apart); }
    var columns = int.Parse(Option("columns") ?? (weapons.Length > 8 ? "3" : weapons.Length > 3 ? "2" : "1"));
    var rows = (weapons.Length + columns - 1) / columns;
    var (across, down) = (weapons.Max(weapon => Bounds(weapon).Size.Z) * 1.08f, weapons.Max(weapon => Bounds(weapon).Size.Y) * 1.15f);
    for (var i = 0; i < weapons.Length; i++) {
      var middle = Bounds(weapons[i]).GetCenter();
      _table.AddChild(weapons[i]);
      var turn = Basis.FromEuler(new(0f, Mathf.DegToRad(float.Parse(Option("turn") ?? "0")), 0f));
      weapons[i].Transform = new(turn, new Vector3(0f, -(i / columns) * down, ((columns - 1) * -0.5f + (i % columns)) * across) - (turn * middle));
    }
    var aspect = GetViewport().GetVisibleRect().Size.Aspect();
    var high = MathF.Max(rows * down, across * columns / aspect) * 1.03f;
    var target = new Vector3(0f, (rows - 1) * -0.5f * down, 0f);
    var from = OS.GetCmdlineUserArgs().Contains("--side") ? new Vector3(-1f, 0f, 0f) : new Vector3(-1f, 0.16f, 0.12f).Normalized();
    (_camera.Projection, _camera.Size) = (Camera3D.ProjectionType.Orthogonal, high);
    _camera.LookAtFromPosition(target + (from * 5f), target);
  }

  private void Show(int which) {
    _shown = Mathf.PosMod(which, _files.Length);
    _weapon?.QueueFree();
    try { _weapon = Build(_files[_shown]); }
    catch (FormatException wrong) {
      _weapon = null;
      _label.Text = wrong.Message;
      return;
    }
    var design = _weapon.Design;
    _weapon.Position = -Bounds(_weapon).GetCenter();
    _table.AddChild(_weapon);
    _label.Text = $"{design.Name}\n{design.About}\n\nLeft/Right: next   Up/Down: nearer   X: take apart   O: optic   P: what else goes on it   Space: fire   T: turn   L: read the file again";
  }

  public static Aabb Bounds(Weapon weapon) {
    Aabb? all = null;
    foreach (var part in weapon.GetChildren().OfType<MeshInstance3D>()) {
      var box = part.Transform * part.GetAabb();
      all = all?.Merge(box) ?? box;
    }
    return all ?? default;
  }

  public override void _Process(double delta) {
    var dt = (float)delta;
    _turn += _spins ? dt * 14f : 0f;
    _apart = Mathf.MoveToward(_apart, _wanted, dt * 2.5f);
    _shot = MathF.Min(_shot + (dt / 0.09f), 1f);
    if (_weapon is null) { return; }
    _weapon.TakeApart(Mathf.SmoothStep(0f, 1f, _apart));
    if (_apart == 0f) { _weapon.BoltBack = MathF.Sin(MathF.PI * MathF.Sqrt(_shot)); }
    var away = Bounds(_weapon).Size.Length() * 2.5f * _near;
    var turn = Basis.FromEuler(new(Mathf.DegToRad(-_tilt), Mathf.DegToRad(_turn), 0f));
    _camera.LookAtFromPosition(turn * new Vector3(0f, 0f, away), Vector3.Zero);
  }

  public override void _UnhandledInput(InputEvent input) {
    if (input is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } drag) {
      _spins = false;
      _turn -= drag.Relative.X * 0.3f;
      _tilt = Mathf.Clamp(_tilt + (drag.Relative.Y * 0.3f), -85f, 85f);
    }
    if (input is not InputEventKey { Pressed: true } key) { return; }
    switch (key.Keycode) {
      case Key.Right: Show(_shown + 1); break;
      case Key.Left: Show(_shown - 1); break;
      case Key.Up: _near = MathF.Max(_near * 0.9f, 0.3f); break;
      case Key.Down: _near = MathF.Min(_near * 1.1f, 2f); break;
      case Key.X: _wanted = 1f - _wanted; break;
      case Key.Space: _shot = 0f; break;
      case Key.T: _spins = !_spins; break;
      case Key.O:
        _optic = _optic + 1 < _optics.Length ? _optic + 1 : -1;
        Show(_shown);
        break;
      case Key.P:
        var at = _with.Length == 1 ? Array.IndexOf(_attachments, _with[0]) : -1;
        _with = at + 1 < _attachments.Length ? [_attachments[at + 1]] : [];
        Show(_shown);
        break;
      case Key.L: Show(_shown); break;
      default: break;
    }
  }
}
