namespace Batla.Sim;

/// <summary>
/// All tunable movement numbers in one place.
/// Units: world units and seconds. Change values here, not in the rules.
/// </summary>
public static class Config
{
    public const int TickRate = 60;
    public const float Dt = 1f / TickRate;

    /// <summary>World size of one level grid cell.</summary>
    public const float CellSize = 2f;

    /// <summary>Player collision radius in the horizontal plane.</summary>
    public const float PlayerRadius = 0.4f;

    public const float WalkSpeed = 6f;
    public const float RunSpeed = 9f;

    /// <summary>How fast horizontal velocity reaches the target while grounded (units/s²).</summary>
    public const float GroundAccel = 60f;

    /// <summary>How fast horizontal velocity reaches the target while airborne (units/s²).</summary>
    public const float AirAccel = 12f;

    /// <summary>How fast horizontal velocity drops to zero when grounded with no input (units/s²).</summary>
    public const float GroundFriction = 30f;

    public const float Gravity = 25f;
    public const float JumpVelocity = 8f;
}
