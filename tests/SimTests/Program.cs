// Dependency-free test runner for sim/. Run with: dotnet run --project tests/SimTests
// Exit code 0 means all tests passed.
using System.Numerics;
using Batla.Sim;

var tests = new List<(string Name, Action Run)>();
void Add(string name, Action run) => tests.Add((name, run));

void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

bool Near(float a, float b, float eps = 1e-3f) => MathF.Abs(a - b) <= eps;

// Open room, 7x5 cells. Spawn sits in cell (2,2), centered at (5,5).
Level Room() => Level.Parse(new[]
{
    "#######",
    "#.....#",
    "#.P...#",
    "#.....#",
    "#######",
});

// Corridor, 1 cell wide, running along Z, with a dead end at the top.
Level Corridor() => Level.Parse(new[]
{
    "###",
    "#P#",
    "#.#",
    "#.#",
    "###",
});

PlayerInput Idle(float yaw = 0f) => new(0f, 0f, false, false, yaw);
PlayerInput Forward(bool run = false, float yaw = 0f) => new(1f, 0f, run, false, yaw);

// Runs the world for the given time with the same input each tick.
void Simulate(World w, PlayerInput input, float seconds)
{
    int ticks = (int)MathF.Round(seconds * Config.TickRate);
    for (int i = 0; i < ticks; i++) w.Tick(input);
}

// Independent circle-versus-cell check. It must not call the collision code under test.
bool Legal(Level level, Vector3 p)
{
    float cs = Config.CellSize;
    for (int z = -1; z <= level.Height; z++)
        for (int x = -1; x <= level.Width; x++)
        {
            if (!level.IsWall(x, z)) continue;
            float dx = p.X - Math.Clamp(p.X, x * cs, (x + 1) * cs);
            float dz = p.Z - Math.Clamp(p.Z, z * cs, (z + 1) * cs);
            if (MathF.Sqrt(dx * dx + dz * dz) < Config.PlayerRadius - 1e-3f) return false;
        }
    return true;
}

// Large open hall with the spawn in the middle, so speed tests never touch a wall.
Level Hall()
{
    var rows = Enumerable.Range(0, 41)
        .Select(z => Enumerable.Range(0, 41)
            .Select(x => x == 0 || z == 0 || x == 40 || z == 40 ? '#' : x == 20 && z == 20 ? 'P' : '.')
            .ToArray())
        .Select(chars => new string(chars))
        .ToArray();
    return Level.Parse(rows);
}

float HorizontalSpeed(PlayerState p) => new Vector2(p.Velocity.X, p.Velocity.Z).Length();

// ---------- Level parsing ----------

Add("parse: valid room has the expected size and spawn", () =>
{
    var l = Room();
    Check(l.Width == 7 && l.Height == 5, $"size was {l.Width}x{l.Height}");
    Check(Near(l.Spawn.X, 5f) && Near(l.Spawn.Z, 5f), $"spawn was {l.Spawn}");
    Check(l.IsWall(0, 0) && !l.IsWall(1, 1), "wall/floor cells wrong");
    Check(l.IsWall(-1, 2) && l.IsWall(7, 2), "outside the grid must be solid");
});

Add("parse: rejects a level with no spawn", () =>
{
    bool threw = false;
    try { Level.Parse(new[] { "###", "#.#", "###" }); }
    catch (ArgumentException) { threw = true; }
    Check(threw, "expected ArgumentException for missing spawn");
});

Add("parse: rejects two spawns", () =>
{
    bool threw = false;
    try { Level.Parse(new[] { "#####", "#P.P#", "#####" }); }
    catch (ArgumentException) { threw = true; }
    Check(threw, "expected ArgumentException for two spawns");
});

Add("parse: rejects ragged rows", () =>
{
    bool threw = false;
    try { Level.Parse(new[] { "###", "#P", "###" }); }
    catch (ArgumentException) { threw = true; }
    Check(threw, "expected ArgumentException for ragged rows");
});

// ---------- Movement ----------

Add("walk: forward input reaches walk speed on the ground", () =>
{
    var w = new World(Hall());
    Simulate(w, Forward(), 0.5f);
    Check(Near(w.Player.Velocity.Z, Config.WalkSpeed, 1e-3f),
        $"velocity.Z was {w.Player.Velocity.Z}, expected {Config.WalkSpeed}");
    Check(Near(w.Player.Velocity.X, 0f), "forward input must not move sideways");
});

Add("run: running is faster than walking", () =>
{
    var walk = new World(Hall());
    var run = new World(Hall());
    Simulate(walk, Forward(run: false), 0.5f);
    Simulate(run, Forward(run: true), 0.5f);
    Check(run.Player.Velocity.Z > walk.Player.Velocity.Z, "run was not faster than walk");
    Check(Near(run.Player.Velocity.Z, Config.RunSpeed, 1e-3f), $"run speed {run.Player.Velocity.Z}");
});

Add("yaw: forward follows the facing direction", () =>
{
    var w = new World(Hall());
    // Yaw of 90 degrees faces +X in this frame.
    Simulate(w, Forward(yaw: MathF.PI / 2f), 0.5f);
    Check(w.Player.Velocity.X > 5f, $"velocity.X was {w.Player.Velocity.X}");
    Check(Near(w.Player.Velocity.Z, 0f, 1e-2f), $"velocity.Z was {w.Player.Velocity.Z}");
});

Add("friction: player stops when input is released on the ground", () =>
{
    var w = new World(Hall());
    Simulate(w, Forward(), 0.5f);
    Simulate(w, Idle(), 1f);
    Check(Near(w.Player.Velocity.Z, 0f, 1e-3f), $"still moving at {w.Player.Velocity.Z}");
});

Add("diagonal input is not faster than straight input", () =>
{
    var straight = new World(Hall());
    var diagonal = new World(Hall());
    Simulate(straight, Forward(), 1f);
    Simulate(diagonal, new PlayerInput(1f, 1f, false, false, 0f), 1f);
    float s = straight.Player.Velocity.Length();
    float d = diagonal.Player.Velocity.Length();
    Check(d <= s + 1e-3f, $"diagonal speed {d} exceeded straight speed {s}");
});

Add("gravity: a grounded player stays on the floor", () =>
{
    var w = new World(Room());
    Simulate(w, Idle(), 1f);
    Check(w.Player.Grounded, "not grounded");
    Check(Near(w.Player.Position.Y, 0f), $"Y was {w.Player.Position.Y}");
});

Add("jump: rises, lands, and is grounded again", () =>
{
    var w = new World(Room());
    w.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    Check(w.Player.Velocity.Y > 0f, "jump did not give upward velocity");
    float maxY = 0f;
    Simulate(w, Idle(), 1.5f);
    // Measure the apex on a fresh world.
    var apex = new World(Room());
    apex.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    for (int i = 0; i < 90; i++)
    {
        apex.Tick(Idle());
        maxY = MathF.Max(maxY, apex.Player.Position.Y);
    }
    Check(maxY > 0.5f, $"apex was {maxY}");
    Check(w.Player.Grounded && Near(w.Player.Position.Y, 0f), "did not land on the floor");
});

Add("jump: cannot jump again while airborne", () =>
{
    var w = new World(Room());
    w.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    float vyAfterFirst = w.Player.Velocity.Y;
    w.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    Check(w.Player.Velocity.Y < vyAfterFirst, "second jump input added lift while airborne");
});

// ---------- Walls ----------

Add("walls: walking into a wall stops at the wall face", () =>
{
    var w = new World(Room());
    Simulate(w, Forward(), 5f);
    // Wall row z=4 spans Z in [8, 10). Stop position is 8 - radius.
    float stop = 8f - Config.PlayerRadius;
    Check(w.Player.Position.Z <= stop + 1e-3f, $"passed the wall: z={w.Player.Position.Z}");
    Check(w.Player.Position.Z >= stop - 0.05f, $"stopped too early: z={w.Player.Position.Z}");
    Check(Legal(w.Level, w.Player.Position), "final position overlaps a wall");
});

Add("walls: diagonal into a wall slides along it", () =>
{
    var w = new World(Room());
    // Forward and right together: pushes into the wall at +Z and sideways at +X.
    Simulate(w, new PlayerInput(1f, 1f, false, false, 0f), 3f);
    Check(w.Player.Position.Z <= 8f - Config.PlayerRadius + 1e-3f, "went through the wall");
    Check(w.Player.Position.X > 8f, $"did not slide sideways, x={w.Player.Position.X}");
    Check(Legal(w.Level, w.Player.Position), "final position overlaps a wall");
});

Add("walls: a corridor allows travel without clipping on any tick", () =>
{
    var level = Corridor();
    var w = new World(level);
    // Spawn is at (3,3). Yaw PI faces -Z, toward the dead end at the top.
    Check(Legal(level, level.Spawn), "spawn overlaps a wall");
    var positions = new List<Vector3>();
    for (int i = 0; i < 3 * Config.TickRate; i++)
    {
        w.Tick(Forward(yaw: MathF.PI));
        positions.Add(w.Player.Position);
    }
    Check(positions.All(p => Legal(level, p)), "a tick ended inside a wall");
    // Dead-end wall is row 0 (Z in [0,2)), so the player stops at Z = 2 + radius.
    Check(Near(positions[^1].Z, 2f + Config.PlayerRadius, 0.05f),
        $"stopped at z={positions[^1].Z}, expected about {2f + Config.PlayerRadius}");
});

Add("walls: a corner does not let the player clip through", () =>
{
    var w = new World(Room());
    // Diagonal into the bottom-right corner, held for a while.
    var input = new PlayerInput(1f, 1f, true, false, 0f);
    for (int i = 0; i < 5 * Config.TickRate; i++)
    {
        w.Tick(input);
        Check(Legal(w.Level, w.Player.Position), $"tick {i} ended inside a wall at {w.Player.Position}");
    }
});

// ---------- Regressions from the Step 1 review ----------

Add("input: non-finite and huge values never corrupt the state", () =>
{
    float[] bad = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MaxValue, -1e20f };
    foreach (var v in bad)
    {
        var w = new World(Hall());
        w.Tick(new PlayerInput(v, v, true, false, 0.5f));
        w.Tick(new PlayerInput(1f, 0f, false, false, v));
        var p = w.Player;
        Check(float.IsFinite(p.Position.X) && float.IsFinite(p.Position.Z) &&
              float.IsFinite(p.Velocity.X) && float.IsFinite(p.Velocity.Z) &&
              float.IsFinite(p.Yaw), $"state corrupted by {v}: {p}");
        Check(HorizontalSpeed(p) <= Config.RunSpeed + 1e-3f, $"too fast after {v}");
    }
});

Add("input: oversized movement is clamped to normal speed", () =>
{
    var w = new World(Hall());
    Simulate(w, new PlayerInput(1e20f, 0f, false, false, 0f), 0.5f);
    Check(Near(w.Player.Velocity.Z, Config.WalkSpeed), $"speed was {w.Player.Velocity.Z}");
});

Add("walls: velocity into a wall is removed, so backing off is immediate", () =>
{
    var w = new World(Room());
    Simulate(w, Forward(run: true), 2f);
    Check(Near(w.Player.Velocity.Z, 0f), $"still carrying {w.Player.Velocity.Z} into the wall");
    float z = w.Player.Position.Z;
    w.Tick(new PlayerInput(-1f, 0f, false, false, 0f));
    Check(w.Player.Position.Z < z, "did not leave the wall on the first tick");
});

Add("walls: sliding speed is steady and the same in both directions", () =>
{
    float Slide(float right)
    {
        var w = new World(Hall());
        var input = new PlayerInput(1f, right, false, false, 0f);
        Simulate(w, new PlayerInput(1f, 0f, true, false, 0f), 6f); // reach the +Z wall
        Simulate(w, input, 0.5f);
        float expected = Config.WalkSpeed * MathF.Sqrt(0.5f) * Config.Dt;
        float start = w.Player.Position.X;
        for (int i = 0; i < 60; i++)
        {
            float before = w.Player.Position.X;
            w.Tick(input);
            float step = MathF.Abs(w.Player.Position.X - before);
            Check(Near(step, expected, 2e-3f), $"uneven slide step {step}, expected {expected}");
        }
        return MathF.Abs(w.Player.Position.X - start);
    }
    Check(Near(Slide(1f), Slide(-1f), 1e-2f), "slide distance differs by direction");
});

Add("accel: the same in every facing direction", () =>
{
    float SpeedAfterFourTicks(float yaw)
    {
        var w = new World(Hall());
        for (int i = 0; i < 4; i++) w.Tick(Forward(run: true, yaw: yaw));
        float heading = MathF.Atan2(w.Player.Velocity.X, w.Player.Velocity.Z);
        Check(Near(heading, yaw, 1e-3f), $"heading {heading} for yaw {yaw}");
        return HorizontalSpeed(w.Player);
    }
    float straight = SpeedAfterFourTicks(0f);
    Check(Near(SpeedAfterFourTicks(MathF.PI / 6f), straight), "faster at 30 degrees");
    Check(Near(SpeedAfterFourTicks(MathF.PI / 4f), straight), "faster at 45 degrees");
});

Add("strafe: right is +X at yaw 0 and -Z at yaw 90", () =>
{
    var a = new World(Hall());
    var b = new World(Hall());
    Simulate(a, new PlayerInput(0f, 1f, false, false, 0f), 0.5f);
    Simulate(b, new PlayerInput(0f, 1f, false, false, MathF.PI / 2f), 0.5f);
    Check(a.Player.Velocity.X > 5f, $"yaw 0: {a.Player.Velocity}");
    Check(b.Player.Velocity.Z < -5f, $"yaw 90: {b.Player.Velocity}");
});

Add("tuning: jump height, air time and air control match expectations", () =>
{
    var w = new World(Hall());
    w.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    float apex = w.Player.Position.Y;
    int ticks = 1;
    while (!w.Player.Grounded && ticks < 300)
    {
        w.Tick(Idle());
        apex = MathF.Max(apex, w.Player.Position.Y);
        ticks++;
    }
    // Update these numbers on purpose when you retune Config.
    Check(Near(apex, 1.21f, 0.03f), $"apex {apex}");
    Check(ticks >= 37 && ticks <= 40, $"air time {ticks} ticks");

    var air = new World(Hall());
    air.Tick(new PlayerInput(0f, 0f, false, true, 0f));
    for (int i = 0; i < 10; i++) air.Tick(Forward());
    Check(Near(HorizontalSpeed(air.Player), Config.AirAccel * 10 * Config.Dt, 1e-2f),
        $"air control speed {HorizontalSpeed(air.Player)}");
});

// ---------- Determinism ----------

Add("determinism: identical inputs give identical state", () =>
{
    var rng = new Random(42);
    var inputs = new PlayerInput[600];
    for (int i = 0; i < inputs.Length; i++)
    {
        inputs[i] = new PlayerInput(
            (float)(rng.NextDouble() * 2 - 1),
            (float)(rng.NextDouble() * 2 - 1),
            rng.NextDouble() < 0.3,
            rng.NextDouble() < 0.05,
            (float)(rng.NextDouble() * MathF.PI * 2));
    }

    var a = new World(Room());
    var b = new World(Room());
    foreach (var input in inputs)
    {
        a.Tick(input);
        b.Tick(input);
    }
    Check(a.Player == b.Player, "two runs with identical inputs diverged");
    Check(a.TickNumber == 600, $"tick count was {a.TickNumber}");
});

// ---------- Runner ----------

int failed = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS  {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL  {name}: {ex.Message}");
    }
}

Console.WriteLine(failed == 0
    ? $"All {tests.Count} tests passed."
    : $"{failed} of {tests.Count} tests FAILED.");
return failed == 0 ? 0 : 1;
