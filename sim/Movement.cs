using System.Numerics;

namespace Batla.Sim;

/// <summary>
/// Pure movement rules. Given a state, an input and a time step, returns the next state.
/// No engine types, no side effects.
/// </summary>
public static class Movement
{
    public static PlayerState Step(PlayerState s, PlayerInput input, Level level, float dt)
    {
        // Build the wish direction from the player's yaw.
        // Forward = (sin yaw, cos yaw); right = (cos yaw, -sin yaw).
        float sin = MathF.Sin(input.Yaw);
        float cos = MathF.Cos(input.Yaw);
        float wx = sin * input.MoveForward + cos * input.MoveRight;
        float wz = cos * input.MoveForward - sin * input.MoveRight;

        float wishLen = MathF.Sqrt(wx * wx + wz * wz);
        if (wishLen > 1f)
        {
            wx /= wishLen;
            wz /= wishLen;
            wishLen = 1f;
        }

        bool hasInput = wishLen > 1e-4f;
        float targetSpeed = input.Run ? Config.RunSpeed : Config.WalkSpeed;
        var vel = s.Velocity;

        // Horizontal velocity.
        if (hasInput)
        {
            float accel = s.Grounded ? Config.GroundAccel : Config.AirAccel;
            float maxDelta = accel * dt;
            vel.X = Approach(vel.X, wx * targetSpeed * wishLen, maxDelta);
            vel.Z = Approach(vel.Z, wz * targetSpeed * wishLen, maxDelta);
        }
        else if (s.Grounded)
        {
            float maxDelta = Config.GroundFriction * dt;
            vel.X = Approach(vel.X, 0f, maxDelta);
            vel.Z = Approach(vel.Z, 0f, maxDelta);
        }
        // Airborne with no input: keep horizontal momentum.

        // Vertical velocity.
        if (input.Jump && s.Grounded)
        {
            vel.Y = Config.JumpVelocity;
        }
        else if (s.Grounded)
        {
            vel.Y = 0f;
        }
        vel.Y -= Config.Gravity * dt;

        // Integrate, then resolve walls horizontally and the floor vertically.
        var pos = s.Position + vel * dt;
        pos = level.PushOutOfWalls(pos, Config.PlayerRadius);

        bool grounded = false;
        if (pos.Y <= 0f)
        {
            pos.Y = 0f;
            if (vel.Y < 0f)
                vel.Y = 0f;
            grounded = true;
        }

        return new PlayerState(pos, vel, input.Yaw, grounded);
    }

    private static float Approach(float current, float target, float maxDelta)
    {
        if (current < target)
            return MathF.Min(current + maxDelta, target);
        return MathF.Max(current - maxDelta, target);
    }
}
