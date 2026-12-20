using System.Numerics;
using static System.MathF;
namespace KokoroNui;

public sealed partial class Rig
{
    readonly List<object> parameters = [];
    readonly Dictionary<string, int> ids = [];
    readonly Dictionary<string, Mesh> meshes;
    readonly List<Layer> layers;
    readonly List<object> bindings = [];
    float[] keys = [];
    public Rig(Manifest m, string dir)
    {
        layers = m.Layers;
        meshes = layers.ToDictionary(l => l.Name, l => Images.Load<Mesh>(Path.Combine(dir, "mesh", l.Name + ".json")));
        foreach (var mesh in meshes.Values) mesh.Check();
    }

    void Parameter(string name, Action generate, float min = -1, float rest = 0, float[]? knots = null)
    {
        keys = knots ?? (min < 0 ? [-1, 0, 1] : [0, 1]);
        int uuid = 100 + ids.Count;
        ids.Add(name, uuid);
        bindings.Clear();
        generate();
        parameters.Add(new
        {
            uuid,
            name,
            is_vec2 = false,
            min = new[] { min, 0 },
            max = new[] { 1, 1 },
            defaults = new[] { rest, 0 },
            axis_points = new float[][] { keys.Select(k => (k - min) / (1 - min)).ToArray(), [0] },
            bindings = bindings.ToArray()
        });
    }

    void Bind(int node, string property, Func<float, object> value) =>
        bindings.Add(new
        {
            node,
            param_name = property,
            interpolate_mode = "Linear",
            values = keys.Select(k => new[] { value(k) }).ToArray(),
            isSet = keys.Select(_ => new[] { true }).ToArray()
        });

    void Deform(Layer l, Func<float, float, float, Vector2> f)
    {
        var mesh = meshes[l.Name];
        Bind(l.Id, "deform", k =>
        {
            var result = new float[mesh.verts.Length / 2][];
            for (int i = 0; i < result.Length; i++)
            {
                var d = f(mesh.verts[2 * i] + l.Pivot.X, mesh.verts[2 * i + 1] + l.Pivot.Y, k);
                result[i] = [d.X, d.Y];
            }
            return result;
        });
    }
    Layer Part(string name) => layers.Single(l => l.Name == name);
    static float Sq(float v) => v * v;
    static float Sat(float v) => Math.Clamp(v, 0, 1);

    void Head(bool yaw)
    {
        Bind(3, yaw ? "transform.t.x" : "transform.t.y", k => k * (yaw ? 8f : 7f));
        foreach (var l in layers.Where(l => l.ParentId == 3))
        {
            // Project the front of an oval head further than the temples. Keep each eye
            // and its stencil on the same surface. Hair shares a seam and recedes at the rim.
            Deform(l, (x, y, k) =>
            {
                float u = (x - Oriha.FaceCenter.X) / 205f, v = (y - Oriha.FaceCenter.Y) / 286f;
                float depth = l.Category switch
                {
                    "skin" when l.Name == "Face" => Sat(1 - Sq(u)) * Sat(1 - .64f * Sq(v)),
                    "eye" or "brow" => Sat(1 - .74f * Sq(u)),
                    "nose" => 1.27f,
                    "lip" or "interior" => .86f,
                    "hair" => .36f * Sat(1 - Sq((x - 515) / 375)) * Sat((y - 116) / 190) * Sat((755 - y) / 213),
                    _ => 0
                };
                if (yaw) return new(24 * k * depth - 3 * k * k * u * Sat(depth), 2.4f * k * u * Sat(depth));
                return new(-3 * k * u * Sat(depth), k * (18 * depth + 3 * Sat(1 - Sq(u)) * Sat((y - 580) / 185)));
            });
        }
        if (yaw)
        {
            Bind(Part("DropLeft").Id, "zSort", k => -3 * k);
            Bind(Part("DropRight").Id, "zSort", k => 3 * k);
        }
    }

    void Blink(string side)
    {
        var lid = Part("Lash" + side);
        var white = Part("Sclera" + side);
        var lower = Part("Lower" + side);
        float Mirror(float x) => side == "Left" ? x : 1029 - x;
        float Closed(float x) => 529 + 14 * Sat(1 - Sq((x - 405) / 61f));
        Deform(lid, (x, y, k) =>
        {
            float u = Mirror(x), top = Oriha.Upper(u);
            float j = 1 - k;
            return new(0, j * (Closed(u) - top - (y - top) * .49f));
        });
        Deform(white, (x, y, k) => new(0, (1 - k) * .93f * (Closed(Mirror(x)) - y)));
        Deform(lower, (x, y, k) => new(0, (1 - k) * (Closed(Mirror(x)) - Oriha.Lower(Mirror(x)))));
        foreach (var l in new[] { white, Part("Iris" + side), lower })
            Bind(l.Id, "opacity", k => Sat(k * 6));
    }

    void Mouth()
    {
        foreach (var l in layers.Where(l => l.Category is "lip" or "interior"))
        {
            if (l.Category == "interior") Bind(l.Id, "opacity", k => Sat(k * 7));
            Deform(l, (x, y, k) =>
            {
                float u = (x - Oriha.MouthCenter.X) / 49, weight = Sat(1 - u * u);
                float dy = l.Name switch
                {
                    "LipTop" => -15 * weight * k,
                    "LipBottom" => 36 * weight * k,
                    _ => (Oriha.LipLine(x) - y) * .92f * (1 - k)
                };
                return new(0, dy);
            });
        }
    }

    void Movement()
    {
        Parameter("HeadAngleX", () => Head(true));
        Parameter("HeadAngleY", () => Head(false));
        Parameter("HeadAngleZ", () => Bind(3, "transform.r.z", k => .105f * k));
        Parameter("BodyAngleX", () => Bind(2, "transform.r.z", k => k * .045f));
        Parameter("BodyAngleY", () => Bind(2, "transform.s.y", k => 1 - .018f * k));
        foreach (string side in new[] { "Left", "Right" })
        {
            Parameter("EyeOpen" + side, () => Blink(side), 0, 1, [0, .18f, .55f, 1]);
            Parameter("Brow" + side, () =>
            {
                var brow = Part("Brow" + side);
                Deform(brow, (x, y, k) => new(0, -k * (9 + 7 * Sat(1 - Sq((x - brow.Pivot.X) / 70)))));
            });
        }
        foreach (string axis in new[] { "X", "Y" })
            Parameter("EyeLook" + axis, () =>
            {
                foreach (string side in new[] { "Left", "Right" })
                    Bind(Part("Iris" + side).Id, axis == "X" ? "transform.t.x" : "transform.t.y", k => k * (axis == "X" ? 15 : 8));
            });
        Parameter("MouthOpen", Mouth, 0, 0, [0, .15f, .55f, 1]);
        Parameter("MouthSmile", () =>
        {
            foreach (var l in layers.Where(l => l.Category is "lip" or "interior"))
                Deform(l, (x, y, k) => new(.15f * k * (x - 516), -10 * k * Sat(Sq((x - 516) / 50))));
        });
        Parameter("Breath", () =>
        {
            Bind(2, "transform.s.y", k => 1 + .008f * k);
            Deform(Part("Torso"), (x, y, k) => new((x - 516) * .009f * k * Sat((1500 - y) / 540), -5 * k * Sat(Abs(x - 516) / 320)));
        }, 0);
        Parameter("Sway", () =>
        {
            foreach (var l in layers.Where(l => l.Name.StartsWith("Lock") || l.Category == "jewel" || l.Name is "CrownCurl" or "Cravat" or "BackHair"))
                Deform(l, (x, y, k) =>
                {
                    float dx = l.Name switch
                    {
                        "CrownCurl" => -11 * Sq(Sat((128 - y) / 120)),
                        "Cravat" => 10 * Sq(Sat((y - 950) / 405)),
                        "BackHair" => 5 * Sat((y - 505) / 220),
                        _ when l.Category == "jewel" => 9 * Sat((y - l.Pivot.Y) / 65),
                        _ => 21 * Sq(Sat((y - l.Pivot.Y) / 370))
                    };
                    return new(k * dx, 0);
                });
        });
    }

    public object Model(bool animated)
    {
        Movement();
        object Transform(float x, float y) => new { trans = new[] { x, y, 0 }, rot = new[] { 0, 0, 0 }, scale = new[] { 1, 1 } };
        object Group(int id, string name, Point pivot, Point parent, object[] extra)
        {
            var children = new List<object>();
            foreach (var l in layers.Where(l => l.ParentId == id))
            {
                children.Add(new
                {
                    type = "Part",
                    uuid = l.Id,
                    name = l.Name,
                    enabled = true,
                    zsort = -l.DrawOrder,
                    transform = Transform(l.Pivot.X - pivot.X, l.Pivot.Y - pivot.Y),
                    mesh = meshes[l.Name],
                    textures = new[] { layers.IndexOf(l) },
                    blend_mode = "Normal",
                    opacity = 1,
                    mask_threshold = .5f,
                    masks = l.Mask is int source ? [new { source, mode = "Mask" }] : Array.Empty<object>()
                });
            }
            children.AddRange(extra);
            return new { type = "Node", name, uuid = id, transform = Transform(pivot.X - parent.X, pivot.Y - parent.Y), children };
        }
        var body = Oriha.BodyPivot;
        var head = Oriha.HeadPivot;
        var driver = new
        {
            type = "SimplePhysics",
            uuid = 4,
            name = "Fringe pendulum",
            param = ids["Sway"],
            transform = Transform(0, -395),
            model_type = "Pendulum",
            map_mode = "XY",
            length = 176,
            gravity = 1,
            frequency = 1.6f,
            angle_damping = .57f,
            length_damping = .6f,
            output_scale = new[] { 2.75f, 0 },
            local_only = false
        };
        var neck = Group(3, "Head", head, body, animated ? [driver] : []);
        var torso = Group(2, "Body", body, new(0, 0), [neck]);
        return new
        {
            meta = new
            {
                name = "Oriha Tsuzurime",
                version = "0.8.7",
                rigger = "KokoroNui",
                artist = "AI-assisted original",
                copyright = "Private evaluation. No redistribution.",
                preservePixels = false
            },
            physics = new { pixelsPerMeter = 1400, gravity = 9.81f },
            nodes = new { type = "Node", name = "Root", uuid = 1, children = new[] { torso } },
            param = parameters,
            animations = animated ? Clips() : new Dictionary<string, object>()
        };
    }

}
