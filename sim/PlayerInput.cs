namespace Batla.Sim;

/// <summary>
/// One tick of player input. Movement is relative to <see cref="Yaw"/>.
/// MoveForward and MoveRight are in [-1, 1]. Yaw 0 faces +Z.
/// </summary>
public readonly record struct PlayerInput(
    float MoveForward,
    float MoveRight,
    bool Run,
    bool Jump,
    float Yaw);
