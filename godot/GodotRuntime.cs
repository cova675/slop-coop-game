using System.Diagnostics;
using Godot;
using V = System.Numerics.Vector2;
using P = System.Numerics.Vector3;

namespace Raylib_cs;

public enum KeyboardKey { Null }
public enum MouseButton { Left = 1, Right, Middle }
public enum ConfigFlags { Msaa4xHint }
public enum TextureFilter { Bilinear }
public enum CameraProjection { Perspective }
public enum ShaderUniformDataType { Vec3, Float }
public enum DrawMode { Triangles }
public readonly record struct Rectangle(float X, float Y, float Width, float Height)
{
    internal Rect2 GodotRect => new(X, Y, Width, Height);
}
public readonly record struct Color(int Red, int Green, int Blue, int Alpha = 255)
{
    public byte R => (byte)Red;
    public byte G => (byte)Green;
    public byte B => (byte)Blue;
    public byte A => (byte)Alpha;
    internal Godot.Color Tint => Godot.Color.Color8(R, G, B, A);
}
public struct Camera3D
{
    public P Position, Target, Up;
    public float FovY;
    public CameraProjection Projection;
}
public readonly record struct Font(Godot.Font Face)
{
    public Godot.Font Texture => Face;
}
public struct Shader { }

public static partial class Raylib
{
    static GameRoot host = null!;
    static Godot.Camera3D camera = null!;
    static Godot.Environment environment = null!;
    static ShaderMaterial skyMaterial = null!;
    static (Color Zenith, Color Horizon)? skyColors;
    static readonly Stopwatch clock = Stopwatch.StartNew();
    static readonly HashSet<Key> pressed = [], repeated = [], released = [];
    static readonly HashSet<Godot.MouseButton> mousePressed = [], mouseReleased = [];
    static readonly Queue<int> characters = new();
    static V mouseDelta;
    static bool closeRequested;
    public static float FrameTime { get; set; }
    public static void StartHost(GameRoot root)
    {
        host = root;
        camera = new Godot.Camera3D { Current = true, Near = .05f, Far = 1200, KeepAspect = Godot.Camera3D.KeepAspectEnum.Height };
        host.AddChild(camera);
        skyMaterial = new ShaderMaterial
        {
            Shader = new Godot.Shader
            {
                Code = """
                    shader_type sky;
                    uniform vec4 zenith : source_color;
                    uniform vec4 horizon : source_color;
                    void sky() {
                        COLOR = mix(horizon.rgb, zenith.rgb, smoothstep(0.0, 0.62, EYEDIR.y));
                    }
                    """
            }
        };
        environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = skyMaterial, RadianceSize = Sky.RadianceSizeEnum.Size32 }
        };
        host.AddChild(new WorldEnvironment { Environment = environment });
        InitDrawing();
    }
    public static void RequestClose() => closeRequested = true;
    public static string? FindProjectAsset(string relative)
    {
        string local = ProjectSettings.GlobalizePath("res://");
        string normalized = Path.Combine(local, relative);
        if (File.Exists(normalized))
            return normalized;
        string repository = Path.GetFullPath(Path.Combine(local, "..", relative));
        return File.Exists(repository) ? repository : null;
    }
    internal static Godot.Vector2 G(V v) => new(v.X, v.Y);
    internal static Godot.Vector3 G(P v) => new(v.X, v.Y, v.Z);
    internal static V N(Godot.Vector2 v) => new(v.X, v.Y);
    public static void ReadInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventKey key:
                Key code = key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode;
                if (key.Pressed)
                {
                    (key.Echo ? repeated : pressed).Add(code);
                    if (key.Unicode >= 32 && !key.CtrlPressed && !key.AltPressed)
                        characters.Enqueue((int)key.Unicode);
                }
                else
                    released.Add(code);
                break;
            case InputEventMouseButton button when button.Pressed:
                mousePressed.Add(button.ButtonIndex);
                break;
            case InputEventMouseButton button:
                mouseReleased.Add(button.ButtonIndex);
                break;
            case InputEventMouseMotion motion:
                mouseDelta += N(motion.Relative);
                break;
        }
    }
    public static void EndInputFrame()
    {
        pressed.Clear();
        repeated.Clear();
        released.Clear();
        mousePressed.Clear();
        mouseReleased.Clear();
        characters.Clear();
        mouseDelta = V.Zero;
    }
    static Key KeyId(KeyboardKey key) => (int)key switch
    {
        256 => Key.Escape,
        257 => Key.Enter,
        258 => Key.Tab,
        259 => Key.Backspace,
        340 => Key.Shift,
        341 => Key.Ctrl,
        342 => Key.Alt,
        >= 290 and <= 301 => Key.F1 + ((int)key - 290),
        _ => (Key)key
    };
    public static bool IsKeyDown(KeyboardKey key) => Input.IsPhysicalKeyPressed(KeyId(key)) || Input.IsKeyPressed(KeyId(key));
    public static bool IsKeyPressed(KeyboardKey key) => pressed.Contains(KeyId(key));
    public static bool IsKeyPressedRepeat(KeyboardKey key) => repeated.Contains(KeyId(key));
    public static bool IsKeyReleased(KeyboardKey key) => released.Contains(KeyId(key));
    public static int GetCharPressed() => characters.TryDequeue(out int code) ? code : 0;
    public static bool IsMouseButtonDown(MouseButton key) => Input.IsMouseButtonPressed((Godot.MouseButton)key);
    public static bool IsMouseButtonPressed(MouseButton key) => mousePressed.Contains((Godot.MouseButton)key);
    public static bool IsMouseButtonReleased(MouseButton key) => mouseReleased.Contains((Godot.MouseButton)key);
    public static V GetMousePosition() => N(host.GetViewport().GetMousePosition());
    public static int GetMouseX() => (int)GetMousePosition().X;
    public static int GetMouseY() => (int)GetMousePosition().Y;
    public static V GetMouseDelta() => mouseDelta;
    public static void EnableCursor() => Input.MouseMode = Input.MouseModeEnum.Visible;
    public static void DisableCursor() => Input.MouseMode = Input.MouseModeEnum.Captured;
    public static float GetFrameTime() => FrameTime;
    public static int GetFPS() => (int)Engine.GetFramesPerSecond();
    public static double GetTime() => clock.Elapsed.TotalSeconds;
    public static bool WindowShouldClose() => closeRequested;
    public static bool IsWindowReady() => IsInstanceReady();
    static bool IsInstanceReady() => GodotObject.IsInstanceValid(host);
    public static bool IsWindowFocused() => host.GetWindow().HasFocus();
    public static void SetTargetFPS(int fps) => Engine.MaxFps = fps;
    public static void SetConfigFlags(ConfigFlags flag) { }
    public static void InitWindow(int width, int height, string title) => host.GetWindow().Title = title;
    public static void SetExitKey(KeyboardKey key) { }
    public static void CloseWindow() { }
    public static bool CheckCollisionPointRec(V p, Rectangle r) => r.GodotRect.HasPoint(G(p));
    public static bool CheckCollisionRecs(Rectangle a, Rectangle b) => a.GodotRect.Intersects(b.GodotRect);
    public static void ClearBackground(Color color) => environment.BackgroundColor = color.Tint;
    public static void SetSky(Color zenith, Color horizon)
    {
        if (skyColors == (zenith, horizon))
            return;
        skyColors = (zenith, horizon);
        skyMaterial.SetShaderParameter("zenith", zenith.Tint);
        skyMaterial.SetShaderParameter("horizon", horizon.Tint);
    }
    public static void TakeScreenshot(string file)
    {
        if (DisplayServer.GetName() == "headless")
            return;
        string root = System.Environment.GetEnvironmentVariable("LOST_EDEN_SCREENSHOTS") ?? Directory.GetCurrentDirectory();
        RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() =>
            host.GetViewport().GetTexture().GetImage().SavePng(Path.Combine(root, file))), (uint)GodotObject.ConnectFlags.OneShot);
    }
}
