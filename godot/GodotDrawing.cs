using System.Numerics;
using Godot;
using P = System.Numerics.Vector3;
using V = System.Numerics.Vector2;
using G2 = Godot.Vector2;
using G3 = Godot.Vector3;

namespace Raylib_cs;

public partial class DrawingSurface : Node2D
{
    internal readonly List<Action<DrawingSurface>> Commands = [];
    public override void _Draw()
    {
        foreach (var command in Commands)
            command(this);
    }
}
public static partial class Raylib
{
    static DrawingSurface underMap = null!, onMap = null!, overMap = null!, surface = null!;
    static Control mapClip = null!;
    static MeshInstance3D geometry = null!;
    static StandardMaterial3D meshMaterial = null!;
    static readonly List<G3> points = [], linePoints = [];
    static readonly List<Godot.Color> colors = [], lineColors = [];
    static readonly Dictionary<(int Rings, int Slices), P[]> spheres = [];
    static bool worldStarted;

    static void InitDrawing()
    {
        geometry = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        host.AddChild(geometry);
        meshMaterial = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass
        };
        var hud = new CanvasLayer();
        host.AddChild(hud);
        underMap = new DrawingSurface();
        overMap = new DrawingSurface();
        onMap = new DrawingSurface();
        mapClip = new Control { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.AddChild(underMap);
        hud.AddChild(mapClip);
        mapClip.AddChild(onMap);
        hud.AddChild(overMap);
    }
    public static void BeginDrawing()
    {
        underMap.Commands.Clear();
        onMap.Commands.Clear();
        overMap.Commands.Clear();
        surface = underMap;
        worldStarted = false;
        points.Clear();
        colors.Clear();
        linePoints.Clear();
        lineColors.Clear();
    }
    public static void EndDrawing()
    {
        ArrayMesh? previous = geometry.Mesh as ArrayMesh;
        if (points.Count > 0 || linePoints.Count > 0)
        {
            var mesh = new ArrayMesh();
            AddSurface(mesh, Mesh.PrimitiveType.Triangles, points, colors);
            AddSurface(mesh, Mesh.PrimitiveType.Lines, linePoints, lineColors);
            geometry.Mesh = mesh;
        }
        else
            geometry.Mesh = null;
        previous?.Dispose();
        underMap.QueueRedraw();
        onMap.QueueRedraw();
        overMap.QueueRedraw();
    }
    static void AddSurface(ArrayMesh mesh, Mesh.PrimitiveType primitive, List<G3> vertices, List<Godot.Color> tints)
    {
        if (vertices.Count == 0)
            return;
        using var buffers = new Godot.Collections.Array();
        buffers.Resize((int)Mesh.ArrayType.Max);
        buffers[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        buffers[(int)Mesh.ArrayType.Color] = tints.ToArray();
        mesh.AddSurfaceFromArrays(primitive, buffers);
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, meshMaterial);
    }
    public static void BeginMode3D(Camera3D view)
    {
        worldStarted = true;
        camera.Position = G(view.Position);
        camera.LookAt(G(view.Target), G(view.Up));
        camera.Fov = view.FovY;
    }
    public static void EndMode3D() { }
    public static V GetWorldToScreen(P position, Camera3D view) => N(camera.UnprojectPosition(G(position)));
    public static Shader LoadShaderFromMemory(string vertex, string fragment) => new();
    public static int GetShaderLocation(Shader shader, string name) => 0;
    public static void SetShaderValue<T>(Shader shader, int slot, T value, ShaderUniformDataType type) { }
    public static void BeginShaderMode(Shader shader) { }
    public static void EndShaderMode() { }
    public static void UnloadShader(Shader shader) { }
    public static void BeginScissorMode(int x, int y, int width, int height)
    {
        mapClip.Position = new G2(x, y);
        mapClip.Size = new G2(width, height);
        onMap.Position = new G2(-x, -y);
        surface = onMap;
    }
    public static void EndScissorMode() => surface = overMap;

    public static Font LoadFontEx(string file, int size, int[] glyphs, int count)
    {
        if (File.Exists(file))
        {
            var face = new Godot.FontFile();
            if (face.LoadDynamicFont(file) == Error.Ok)
                return new Font(face);
            face.Dispose();
        }
        return new Font(ThemeDB.FallbackFont);
    }
    public static void SetTextureFilter(Godot.Font font, TextureFilter filter) { }
    public static void UnloadFont(Font font) { }
    public static V MeasureTextEx(Font font, string value, float size, float spacing) =>
        N(font.Face.GetStringSize(value, fontSize: Math.Max(1, (int)size)));
    public static void DrawTextEx(Font font, string value, V position, float size, float spacing, Color tint)
    {
        int pixelSize = Math.Max(1, (int)size);
        G2 top = G(position);
        surface.Commands.Add(canvas => canvas.DrawString(font.Face, top + new G2(0, font.Face.GetAscent(pixelSize)),
            value, fontSize: pixelSize, modulate: tint.Tint));
    }
    public static void DrawRectangle(int x, int y, int width, int height, Color tint) =>
        DrawRectangleV(new V(x, y), new V(width, height), tint);
    public static void DrawRectangleV(V position, V size, Color tint) =>
        surface.Commands.Add(canvas => canvas.DrawRect(new Rect2(G(position), G(size)), tint.Tint));
    public static void DrawRectangleLinesEx(Rectangle rectangle, float width, Color tint) =>
        surface.Commands.Add(canvas => canvas.DrawRect(rectangle.GodotRect, tint.Tint, false, width));
    public static void DrawRectangleGradientV(int x, int y, int w, int h, Color top, Color bottom)
    {
        if (!worldStarted && x == 0 && y == 0 && w == 1280)
        {
            environment.BackgroundColor = top.Tint.Lerp(bottom.Tint, .36f);
            return;
        }
        GradientRect(x, y, w, h, top, bottom, true);
    }
    public static void DrawRectangleGradientH(int x, int y, int w, int h, Color left, Color right) =>
        GradientRect(x, y, w, h, left, right, false);
    static void GradientRect(int x, int y, int w, int h, Color first, Color last, bool vertical)
    {
        Godot.Color[] tints = vertical
            ? [first.Tint, first.Tint, last.Tint, last.Tint]
            : [first.Tint, last.Tint, last.Tint, first.Tint];
        G2[] corners = [new(x, y), new(x+w, y), new(x+w, y+h), new(x, y+h)];
        surface.Commands.Add(canvas => canvas.DrawPolygon(corners, tints));
    }
    public static void DrawLine(int x, int y, int endX, int endY, Color tint) =>
        DrawLineEx(new V(x, y), new V(endX, endY), 1, tint);
    public static void DrawLineEx(V from, V to, float width, Color tint) =>
        surface.Commands.Add(canvas => canvas.DrawLine(G(from), G(to), tint.Tint, width, true));
    public static void DrawTriangle(V a, V b, V c, Color tint)
    {
        if (MathF.Abs((b.X-a.X) * (c.Y-a.Y) - (b.Y-a.Y) * (c.X-a.X)) > .0001f)
            surface.Commands.Add(canvas => canvas.DrawColoredPolygon([G(a), G(b), G(c)], tint.Tint));
    }
    public static void DrawCircle(int x, int y, float radius, Color tint) => DrawCircleV(new V(x, y), radius, tint);
    public static void DrawCircleV(V center, float radius, Color tint)
    {
        if (radius > 0)
            surface.Commands.Add(canvas => canvas.DrawCircle(G(center), radius, tint.Tint));
    }
    public static void DrawCircleLines(int x, int y, float radius, Color tint) =>
        surface.Commands.Add(canvas => canvas.DrawArc(new G2(x, y), radius, 0, MathF.Tau, 48, tint.Tint, 1, true));

    static void Triangle(P a, P b, P c, Color tint, float light)
    {
        Godot.Color color = tint.Tint;
        color = new Godot.Color(color.R * light, color.G * light, color.B * light, color.A);
        points.Add(G(a));
        points.Add(G(b));
        points.Add(G(c));
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
    }
    static float FacetLight(P a, P b, P c)
    {
        P normal = P.Cross(b-a, c-a);
        if (normal.LengthSquared() < .00000001f)
            return 1f;
        return .72f + .28f * MathF.Abs(P.Dot(P.Normalize(normal), new P(-.45f, .8f, .38f)));
    }
    public static void DrawTriangle3D(P a, P b, P c, Color tint) => Triangle(a, b, c, tint, FacetLight(a,b,c));
    public static void DrawLine3D(P a, P b, Color tint)
    {
        linePoints.Add(G(a));
        linePoints.Add(G(b));
        lineColors.Add(tint.Tint);
        lineColors.Add(tint.Tint);
    }
    static void Quad(P a, P b, P c, P d, Color tint)
    {
        DrawTriangle3D(a, b, c, tint);
        DrawTriangle3D(a, c, d, tint);
    }
    public static void DrawPlane(P p, V size, Color tint)
    {
        P x = new(size.X * .5f, 0, 0), z = new(0, 0, size.Y * .5f);
        Quad(p-x-z, p-x+z, p+x+z, p+x-z, tint);
    }
    public static void DrawCube(P center, float width, float height, float length, Color tint)
    {
        P a = center - new P(width, height, length) * .5f;
        P x = new(width, 0, 0), y = new(0, height, 0), z = new(0, 0, length);
        Quad(a, a+x, a+x+z, a+z, tint);
        Quad(a+y, a+y+z, a+x+y+z, a+x+y, tint);
        Quad(a, a+y, a+x+y, a+x, tint);
        Quad(a+z, a+x+z, a+x+y+z, a+y+z, tint);
        Quad(a, a+z, a+y+z, a+y, tint);
        Quad(a+x, a+x+y, a+x+y+z, a+x+z, tint);
    }
    public static void DrawCylinderEx(P a, P b, float radius, float tipRadius, int sides, Color tint)
    {
        P axis = b-a;
        if (axis.LengthSquared() < .00000001f)
            return;
        P up = P.Normalize(axis);
        P right = P.Normalize(P.Cross(up, MathF.Abs(up.Y) < .92f ? P.UnitY : P.UnitX));
        P front = P.Cross(up, right);
        int n = Math.Clamp(sides, 3, 18);
        P last = right;
        for (int i = 1; i <= n; i++)
        {
            float angle = i * MathF.Tau / n;
            P next = right * MathF.Cos(angle) + front * MathF.Sin(angle);
            P p = a + last * radius, q = a + next * radius;
            P r = b + next * tipRadius, s = b + last * tipRadius;
            Quad(p, q, r, s, tint);
            if (radius > .01f)
                DrawTriangle3D(a, q, p, tint);
            if (tipRadius > .01f)
                DrawTriangle3D(b, s, r, tint);
            last = next;
        }
    }
    static P[] UnitSphere(int rings, int slices)
    {
        if (spheres.TryGetValue((rings, slices), out P[]? template))
            return template;
        var vertices = new List<P>(rings * slices * 6);
        for (int r = 0; r < rings; r++)
        {
            float a = r * MathF.PI / rings, b = (r+1) * MathF.PI / rings;
            for (int s = 0; s < slices; s++)
            {
                float u = s * MathF.Tau / slices, v = (s+1) * MathF.Tau / slices;
                P aa = SpherePoint(a, u), ab = SpherePoint(a, v), ba = SpherePoint(b, u), bb = SpherePoint(b, v);
                if (r > 0)
                    vertices.AddRange([aa, ba, ab]);
                if (r < rings-1)
                    vertices.AddRange([ab, ba, bb]);
            }
        }
        template = vertices.ToArray();
        spheres.Add((rings, slices), template);
        return template;
    }
    static P SpherePoint(float latitude, float longitude) =>
        new(MathF.Sin(latitude)*MathF.Cos(longitude), MathF.Cos(latitude), MathF.Sin(latitude)*MathF.Sin(longitude));
    public static void DrawSphereEx(P center, float radius, int rings, int slices, Color tint)
    {
        P[] vertices = UnitSphere(Math.Clamp(rings, 3, 8), Math.Clamp(slices, 5, 12));
        Matrix4x4 shape = Rlgl.Transform;
        for (int i = 0; i < vertices.Length; i += 3)
            DrawTriangle3D(P.Transform(center+vertices[i]*radius, shape),
                P.Transform(center+vertices[i+1]*radius, shape), P.Transform(center+vertices[i+2]*radius, shape), tint);
    }
    public static void DrawCircle3D(P center, float radius, P axis, float angle, Color tint)
    {
        Matrix4x4 rotation = Matrix4x4.CreateFromAxisAngle(P.Normalize(axis), angle * MathF.PI / 180);
        P Point(int i)
        {
            float t = i * MathF.Tau / 48;
            return center + P.Transform(new P(MathF.Cos(t), MathF.Sin(t), 0)*radius, rotation);
        }
        P last = Point(0);
        for (int i = 1; i <= 48; i++)
        {
            P next = Point(i);
            DrawLine3D(last, next, tint);
            last = next;
        }
    }
}

public static class Rlgl
{
    static readonly Stack<Matrix4x4> transforms = new();
    internal static Matrix4x4 Transform { get; private set; } = Matrix4x4.Identity;
    static P a, b;
    static Color color;
    static int index;
    public static double GetCullDistanceNear() => .05;
    public static double GetCullDistanceFar() => 1200;
    public static void PushMatrix() => transforms.Push(Transform);
    public static void PopMatrix() => Transform = transforms.Pop();
    public static void Translatef(float x, float y, float z) => Transform = Matrix4x4.CreateTranslation(x, y, z) * Transform;
    public static void Rotatef(float degrees, float x, float y, float z) =>
        Transform = Matrix4x4.CreateFromAxisAngle(P.Normalize(new P(x, y, z)), degrees * MathF.PI / 180) * Transform;
    public static void Scalef(float x, float y, float z) => Transform = Matrix4x4.CreateScale(x, y, z) * Transform;
    public static void Begin(int mode) => index = 0;
    public static void End() { }
    public static void Color4ub(byte r, byte g, byte b, byte alpha) => color = new(r, g, b, alpha);
    public static void Vertex3f(float x, float y, float z)
    {
        P next = P.Transform(new P(x, y, z), Transform);
        switch (index++)
        {
            case 0: a = next; break;
            case 1: b = next; break;
            default:
                Raylib.DrawTriangle3D(a, b, next, color);
                index = 0;
                break;
        }
    }
}
