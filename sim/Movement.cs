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
        // Input may come from an untrusted network client, so clean it here.
        // Server and client share this code, so both clean it the same way.
        float forward = Axis(input.MoveForward);
        float right = Axis(input.MoveRight);
        float yaw = float.IsFinite(input.Yaw) ? input.Yaw % MathF.Tau : s.Yaw;

        // Forward = (sin yaw, cos yaw); right = (cos yaw, -sin yaw).
        float sin = MathF.Sin(yaw);
        float cos = MathF.Cos(yaw);
        float wx = sin * forward + cos * right;
        float wz = cos * forward - sin * right;

        float wishLen = MathF.Sqrt(wx * wx + wz * wz);
        if (wishLen > 1f)
        {
            wx /= wishLen;
            wz /= wishLen;
        }

        bool hasInput = wishLen > 1e-4f;
        float targetSpeed = input.Run ? Config.RunSpeed : Config.WalkSpeed;
        var vel = s.Velocity;

        // Horizontal velocity. The whole vector moves toward the target, so
        // acceleration and friction are the same in every direction.
        var horizontal = new Vector2(vel.X, vel.Z);
        if (hasInput)
        {
            float accel = s.Grounded ? Config.GroundAccel : Config.AirAccel;
            horizontal = Approach(horizontal, new Vector2(wx, wz) * targetSpeed, accel * dt);
        }
        else if (s.Grounded)
        {
            horizontal = Approach(horizontal, Vector2.Zero, Config.GroundFriction * dt);
        }
        // Airborne with no input: keep horizontal momentum.
        vel.X = horizontal.X;
        vel.Z = horizontal.Y;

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
        pos = level.PushOutOfWalls(pos, Config.PlayerRadius, ref vel);

        bool grounded = false;
        if (pos.Y <= 0f)
        {
            pos.Y = 0f;
            if (vel.Y < 0f)
                vel.Y = 0f;
            grounded = true;
        }

        return new PlayerState(pos, vel, yaw, grounded);
    }

    private static float Axis(float value) =>
        float.IsFinite(value) ? Math.Clamp(value, -1f, 1f) : 0f;

    private static Vector2 Approach(Vector2 current, Vector2 target, float maxDelta)
    {
        var delta = target - current;
        float length = delta.Length();
        return length <= maxDelta ? target : current + delta / length * maxDelta;
    }
}
