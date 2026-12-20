namespace KokoroNui;

public sealed partial class Rig
{
    Dictionary<string, object> Clips()
    {
        object Lane(string name, params (int, float)[] frames) => new
        {
            uuid = ids[name],
            target = 0,
            interpolation = "Linear",
            merge_mode = "Forced",
            keyframes = frames.Select(q => new { frame = q.Item1, value = q.Item2 }).ToArray()
        };
        object Clip(params object[] lanes) => new { timestep = 1f / 30, length = 181, leadIn = -1, leadOut = -1, lanes };
        object Wink(string side) => Lane("EyeOpen" + side, (0, 1), (54, 1), (57, 0), (58, 0), (62, 1), (139, 1), (142, 0), (146, 1), (180, 1));
        var breath = Lane("Breath", (0, 0), (12, .08f), (35, .75f), (45, 1), (58, .85f), (90, .02f), (104, .1f), (135, 1), (166, .19f), (180, 0));
        return new()
        {
            ["Idle"] = Clip(breath, Wink("Left"), Wink("Right"),
                Lane("HeadAngleX", (0, 0), (34, .35f), (66, .13f), (105, -.44f), (156, -.2f), (180, 0)),
                Lane("HeadAngleY", (0, 0), (56, .24f), (98, -.18f), (150, .14f), (180, 0)),
                Lane("HeadAngleZ", (0, 0), (46, -.31f), (111, .32f), (158, .12f), (180, 0)),
                Lane("BodyAngleX", (0, 0), (64, -.28f), (130, .26f), (180, 0)),
                Lane("EyeLookX", (0, 0), (30, 0), (37, .42f), (86, .3f), (93, -.38f), (145, -.23f), (152, 0), (180, 0))),
            ["Blink"] = Clip(Wink("Left"), Wink("Right")),
            ["Smile"] = Clip(breath, Lane("MouthSmile", (0, 0), (10, 1), (167, 1), (180, 0)),
                Lane("MouthOpen", (0, 0), (10, .58f), (36, .38f), (84, .72f), (162, .54f), (180, 0))),
            ["Surprise"] = Clip(Lane("MouthOpen", (0, 0), (6, 1), (166, 1), (180, 0)),
                Lane("MouthSmile", (0, 0), (6, -.95f), (166, -.95f), (180, 0)),
                Lane("BrowLeft", (0, 0), (5, 1), (168, 1), (180, 0)), Lane("BrowRight", (0, 0), (5, 1), (168, 1), (180, 0))),
            ["Turn"] = Clip(Lane("HeadAngleX", (0, 0), (28, -1), (65, -1), (92, 1), (130, 1), (180, 0)),
                Lane("HeadAngleZ", (0, 0), (42, .7f), (94, -.8f), (132, -.8f), (180, 0)), breath, Wink("Left"), Wink("Right"))
        };
    }
}
