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
    /// Pushes a circle (horizontal plane only) out of any wall cells it overlaps.
    /// Returns the corrected position. Y is left unchanged.
    /// </summary>
    public Vector3 PushOutOfWalls(Vector3 position, float radius)
    {
        float cs = Config.CellSize;

        // Several passes handle corners where two walls push in different directions.
        for (int pass = 0; pass < 4; pass++)
        {
            bool moved = false;
            int cx = (int)MathF.Floor(position.X / cs);
            int cz = (int)MathF.Floor(position.Z / cs);

            for (int z = cz - 1; z <= cz + 1; z++)
            {
                for (int x = cx - 1; x <= cx + 1; x++)
                {
                    if (!IsWall(x, z))
                        continue;

                    float minX = x * cs, maxX = minX + cs;
                    float minZ = z * cs, maxZ = minZ + cs;

                    // Closest point on the wall square to the circle center.
                    float closestX = MathF.Min(MathF.Max(position.X, minX), maxX);
                    float closestZ = MathF.Min(MathF.Max(position.Z, minZ), maxZ);
                    float dx = position.X - closestX;
                    float dz = position.Z - closestZ;
                    float distSq = dx * dx + dz * dz;

                    if (distSq >= radius * radius)
                        continue;

                    if (distSq > 1e-12f)
                    {
                        float dist = MathF.Sqrt(distSq);
                        float push = radius - dist;
                        position.X += dx / dist * push;
                        position.Z += dz / dist * push;
                    }
                    else
                    {
                        // Center is inside the wall square: leave through the nearest face.
                        float toLeft = position.X - minX;
                        float toRight = maxX - position.X;
                        float toBottom = position.Z - minZ;
                        float toTop = maxZ - position.Z;
                        float best = MathF.Min(MathF.Min(toLeft, toRight), MathF.Min(toBottom, toTop));

                        if (best == toLeft) position.X = minX - radius;
                        else if (best == toRight) position.X = maxX + radius;
                        else if (best == toBottom) position.Z = minZ - radius;
                        else position.Z = maxZ + radius;
                    }

                    moved = true;
                }
            }

            if (!moved)
                break;
        }

        return position;
    }

    private static Vector3 CellCenter(int x, int z) =>
        new((x + 0.5f) * Config.CellSize, 0f, (z + 0.5f) * Config.CellSize);
}
