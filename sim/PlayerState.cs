using System.Numerics;

namespace Batla.Sim;

/// <summary>Complete state of one player. Immutable: each tick produces a new value.</summary>
public readonly record struct PlayerState(
    Vector3 Position,
    Vector3 Velocity,
    float Yaw,
    bool Grounded);
