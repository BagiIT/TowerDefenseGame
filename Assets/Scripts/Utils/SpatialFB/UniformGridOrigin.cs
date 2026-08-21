using System.Runtime.CompilerServices;
using Unity.Entities;
using Unity.Mathematics;

public struct UniformOriginGrid
{
    public int Subdivisions;
    
    public float3 HalfExtents;

    public int CellCount;

    public int3 CellCountPerDimension;
    public int CellCountPerPlane;

    public float CellSize;
    
    public float3 BoundsMin;
    public float3 BoundsMax;

    public UniformOriginGrid(float3 halfExtents, int subdivisions)
    {
        Subdivisions = subdivisions;
        HalfExtents = halfExtents;
        
        BoundsMin = -halfExtents;
        BoundsMax = halfExtents;

        int baseCellCount = (int)math.pow(2f, subdivisions);
        float3 worldSize = halfExtents * 2f;

        float smallestWorldSize = math.cmin(worldSize);
        CellSize = smallestWorldSize / baseCellCount;

        CellCountPerDimension = new int3
        {
            x = math.max(
                1,
                (int)math.ceil(
                    worldSize.x / CellSize)),

            y = math.max(
                1,
                (int)math.ceil(
                    worldSize.y / CellSize)),

            z = math.max(
                1,
                (int)math.ceil(
                    worldSize.z / CellSize))
        };
        CellCountPerPlane = CellCountPerDimension.x * CellCountPerDimension.z;
        CellCount = CellCountPerPlane * CellCountPerDimension.y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetSubdivisionLevelForMaxCellSize(float3 halfExtents, float maxCellSize, int maxSubdivisionLevel = 5)
    {
        float smallestWorldSize = math.cmin(halfExtents * 2f);
        
        for (int s = 0; s <= maxSubdivisionLevel; s++)
        {
            int baseCellCount = (int)math.pow(2f, s);

            float cellSize = smallestWorldSize / baseCellCount;

            if (cellSize <= maxCellSize)
            {
                return s;
            }
        }

        return maxSubdivisionLevel;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInBounds(in UniformOriginGrid grid, float3 position)
    {
        return position.x > grid.BoundsMin.x &&
               position.x < grid.BoundsMax.x &&
               position.y > grid.BoundsMin.y &&
               position.y < grid.BoundsMax.y &&
               position.z > grid.BoundsMin.z &&
               position.z < grid.BoundsMax.z;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int3 GetCellCoordsFromPosition(in UniformOriginGrid grid, float3 position)
    {
        float3 localPos = position - grid.BoundsMin;
        int3 cellCoords = (int3)math.floor(
            localPos / grid.CellSize);

        return math.clamp(
            cellCoords,
            int3.zero,
            grid.CellCountPerDimension - 1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int3 GetCellCoordsFromIndex(in UniformOriginGrid grid, int index)
    {
        return new int3
        {
            x = index % grid.CellCountPerDimension.x,
            y = index / grid.CellCountPerPlane,
            z = (index % grid.CellCountPerPlane) / grid.CellCountPerDimension.x
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetCellIndex(in UniformOriginGrid grid, float3 position)
    {
        if (IsInBounds(in grid, position))
        {
            int3 cellCoords = GetCellCoordsFromPosition(in grid, position);
            return GetCellIndexFromCoords(in grid, cellCoords);
        }
        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetCellIndexFromCoords(in UniformOriginGrid grid, int3 coords)
    {
        return coords.x + (coords.z * grid.CellCountPerDimension.x) + (coords.y * grid.CellCountPerPlane);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool AABBIntersectAABB(float3 aabb1Min, float3 aabb1Max, float3 aabb2Min, float3 aabb2Max)
    {
        return (aabb1Min.x <= aabb2Max.x && aabb1Max.x >= aabb2Min.x) &&
               (aabb1Min.y <= aabb2Max.y && aabb1Max.y >= aabb2Min.y) &&
               (aabb1Min.z <= aabb2Max.z && aabb1Max.z >= aabb2Min.z);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float3 GetCellCenter(
        float3 boundsMin,
        float cellSize,
        int3 cellCoords)
    {
        float3 minCenter = boundsMin + new float3(cellSize * 0.5f);
        return minCenter + ((float3)cellCoords * cellSize);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float GetDistanceSqAABBToPoint(float3 point, float3 aabbMin, float3 aabbMax)
    {
        float3 pointOnBounds = math.clamp(point, aabbMin, aabbMax);
        return math.lengthsq(pointOnBounds - point);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool GetAABBMinMaxCoords(in UniformOriginGrid grid, float3 aabbMin, float3 aabbMax, out int3 minCoords, out int3 maxCoords)
    {
        if (AABBIntersectAABB(aabbMin, aabbMax, grid.BoundsMin, grid.BoundsMax))
        {
            // Clamp to bounds
            aabbMin = math.clamp(aabbMin, grid.BoundsMin, grid.BoundsMax);
            aabbMax = math.clamp(aabbMax, grid.BoundsMin, grid.BoundsMax);

            // Get min max coords
            minCoords = GetCellCoordsFromPosition(in grid, aabbMin);
            maxCoords = GetCellCoordsFromPosition(in grid, aabbMax);

            return true;
        }

        minCoords = new int3(-1);
        maxCoords = new int3(-1);
        return false;
    }
    
}
