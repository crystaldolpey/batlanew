using System.Numerics;

namespace Batla.Sim;

/// <summary>
/// Grid-based level. Cell (x, z) covers world X in [x*CellSize, (x+1)*CellSize)
/// and Z in [z*CellSize, (z+1)*CellSize). Everything outside the grid is solid.
/// </summary>
public sealed class Level
{
    private readonly bool[,] _walls; // indexed [x, z]

    public int Width { get; }
    public int Height { get; }

    /// <summary>Ground-level spawn point, centered in the 'P' cell.</summary>
    public Vector3 Spawn { get; }

    private Level(bool[,] walls, int width, int height, Vector3 spawn)
    {
        _walls = walls;
        Width = width;
        Height = height;
        Spawn = spawn;
    }

    /// <summary>
    /// Parses rows of text. '#' wall, '.' floor, 'P' spawn (exactly one).
    /// Row index is Z, column index is X.
    /// </summary>
    public static Level Parse(IReadOnlyList<string> rows)
    {
        if (rows.Count == 0)
            throw new ArgumentException("Level has no rows.");

        int width = rows[0].Length;
        int height = rows.Count;
        var walls = new bool[width, height];
        int spawnCount = 0;
        Vector3 spawn = Vector3.Zero;

        for (int z = 0; z < height; z++)
        {
            if (rows[z].Length != width)
                throw new ArgumentException($"Row {z} has length {rows[z].Length}, expected {width}.");

            for (int x = 0; x < width; x++)
            {
                switch (rows[z][x])
                {
                    case '#':
                        walls[x, z] = true;
                        break;
                    case '.':
                        break;
                    case 'P':
                        spawnCount++;
                        spawn = CellCenter(x, z);
                        break;
                    default:
                        throw new ArgumentException(
                            $"Unknown character '{rows[z][x]}' at row {z}, column {x}.");
                }
            }
        }

        if (spawnCount != 1)
            throw new ArgumentException($"Level must have exactly one 'P' spawn, found {spawnCount}.");

        return new Level(walls, width, height, spawn);
    }

    public bool IsWall(int x, int z)
    {
        if (x < 0 || z < 0 || x >= Width || z >= Height)
            return true;
        return _walls[x, z];
    }

    /// <summary>
    /// Pushes a circle (horizontal plane only) out of any wall cells it overlaps
    /// and removes the part of <paramref name="velocity"/> that points into them.
    /// The deepest overlap is resolved first, so a flat wall made of several
    /// cells behaves as one surface. Y is left unchanged.
    /// </summary>
    public Vector3 PushOutOfWalls(Vector3 position, float radius, ref Vector3 velocity)
    {
        for (int i = 0; i < 8; i++)
        {
            if (!TryDeepestContact(position, radius, out var normal, out float depth))
                break;

            position.X += normal.X * depth;
            position.Z += normal.Y * depth;

            float into = velocity.X * normal.X + velocity.Z * normal.Y;
            if (into < 0f)
            {
                velocity.X -= normal.X * into;
                velocity.Z -= normal.Y * into;
            }
        }

        return position;
    }

    private bool TryDeepestContact(Vector3 position, float radius, out Vector2 normal, out float depth)
    {
        const float Tolerance = 1e-5f;
        float cs = Config.CellSize;
        int cx = (int)MathF.Floor(position.X / cs);
        int cz = (int)MathF.Floor(position.Z / cs);
        normal = default;
        depth = Tolerance;
        bool found = false;

        for (int z = cz - 1; z <= cz + 1; z++)
        {
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                if (!IsWall(x, z))
                    continue;

                float minX = x * cs, maxX = minX + cs;
                float minZ = z * cs, maxZ = minZ + cs;
                float dx = position.X - Math.Clamp(position.X, minX, maxX);
                float dz = position.Z - Math.Clamp(position.Z, minZ, maxZ);
                float distSq = dx * dx + dz * dz;
                if (distSq >= radius * radius)
                    continue;

                Vector2 n;
                float d;
                if (distSq > 1e-12f)
                {
                    float dist = MathF.Sqrt(distSq);
                    n = new Vector2(dx / dist, dz / dist);
                    d = radius - dist;
                }
                else
                {
                    // Center is inside the wall square: leave through the nearest face.
                    float toLeft = position.X - minX, toRight = maxX - position.X;
                    float toBottom = position.Z - minZ, toTop = maxZ - position.Z;
                    float best = MathF.Min(MathF.Min(toLeft, toRight), MathF.Min(toBottom, toTop));
                    if (best == toLeft) n = new Vector2(-1f, 0f);
                    else if (best == toRight) n = new Vector2(1f, 0f);
                    else if (best == toBottom) n = new Vector2(0f, -1f);
                    else n = new Vector2(0f, 1f);
                    d = best + radius;
                }

                if (d > depth)
                {
                    normal = n;
                    depth = d;
                    found = true;
                }
            }
        }

        return found;
    }

    private static Vector3 CellCenter(int x, int z) =>
        new((x + 0.5f) * Config.CellSize, 0f, (z + 0.5f) * Config.CellSize);
}
