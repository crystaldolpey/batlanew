using System.Numerics;

namespace Batla.Sim;

/// <summary>
/// Owns the authoritative state of one match on one level.
/// Advances in fixed ticks: the caller supplies one input per tick.
/// </summary>
public sealed class World
{
    public Level Level { get; }
    public PlayerState Player { get; private set; }
    public long TickNumber { get; private set; }

    public World(Level level)
    {
        Level = level;
        Player = new PlayerState(level.Spawn, Vector3.Zero, 0f, Grounded: true);
    }

    public void Tick(PlayerInput input)
    {
        Player = Movement.Step(Player, input, Level, Config.Dt);
        TickNumber++;
    }
}
