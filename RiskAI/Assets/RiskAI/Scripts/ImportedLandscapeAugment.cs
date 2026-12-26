using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace RiskAI
{
    /// <summary>
    /// Optional, runtime-only relief for imported maps. It retains source metres
    /// and XY coordinates, changes neither water nor shore samples, and leaves
    /// wide clear ground around every imported gameplay anchor.
    /// </summary>
    public static class ImportedLandscapeAugment
    {
        const float MaximumLift = 5f;
        // A 24 m half-width keeps the added 5 m ridge below a 35 degree grade.
        const float RidgeHalfWidth = 24f;
        const float AnchorClearRadius = 8f;
        const float AnchorBlendRadius = 20f;
        static readonly float MaximumAxisRisePerMetre = Mathf.Tan(35f * Mathf.Deg2Rad) / Mathf.Sqrt(2f);
        // Border ranges are narrower than the Alps and Pyrenees ridges, still below the same grade.
        const float BorderLift = 3.4f, BorderHalfWidth = 9f, BorderClearRadius = 6.5f, BorderBlendRadius = 12f;
        static readonly ConditionalWeakTable<ImportedMapData, float[]> BorderRelief = new ConditionalWeakTable<ImportedMapData, float[]>();
        static readonly ConditionalWeakTable<ImportedMapData, object> Applied = new ConditionalWeakTable<ImportedMapData, object>();
        static readonly object AppliedMarker = new object();

        /// <summary>Menu/setup code may set this before loading a map.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>
        /// Raises only fully inland source samples. Calling it repeatedly on the
        /// same data is harmless; JSON resources remain unmodified.
        /// </summary>
        public static bool Apply(ImportedMapData data)
        {
            if (!Enabled || data == null || !Supports(data) || Applied.TryGetValue(data, out _)) return false;
            if (data.heightSamples == null || data.landSamples == null ||
                data.heightSamples.Length != data.width * data.height || data.landSamples.Length != data.width * data.height)
                throw new ArgumentException("Imported landscape data must be validated before augmentation.", nameof(data));

            var original = (float[])data.heightSamples.Clone();
            var raised = (float[])data.heightSamples.Clone();
            for (int z = 0; z < data.height; z++)
            for (int x = 0; x < data.width; x++)
            {
                if (!IsInland(data, x, z)) continue;
                float worldX = data.originX + x * data.cellSize;
                float worldZ = data.originZ + z * data.cellSize;
                float ridge = RidgeReliefAt(data, worldX, worldZ);
                if (ridge <= 0) continue;
                float lift = ridge * GameplayAnchorMask(data, worldX, worldZ);
                if (lift > 0) raised[z * data.width + x] += lift;
            }
            LimitAddedGrade(data, original, raised);
            Array.Copy(raised, data.heightSamples, raised.Length);
            Applied.Add(data, AppliedMarker);
            return true;
        }

        /// <summary>
        /// Raises a low, broken range along the borders that are mountains in reality. Runs once the
        /// layout is configured, because the borders come from the shared territory field.
        /// </summary>
        public static bool ApplyBorderRanges(ImportedMapData data, System.Collections.Generic.IReadOnlyList<NaturalBorders.Point> borders)
        {
            if (!Enabled || data == null || !Supports(data) || BorderRelief.TryGetValue(data, out _)) return false;
            int count = data.width * data.height;
            var nearest = new float[count];
            for (int i = 0; i < count; i++) nearest[i] = float.MaxValue;
            int reach = Mathf.CeilToInt(BorderHalfWidth / data.cellSize) + 1;
            foreach (var border in borders)
            {
                if (border.Kind != BorderKind.Mountains) continue;
                int cx = Mathf.RoundToInt((border.Position.x - data.originX) / data.cellSize), cz = Mathf.RoundToInt((border.Position.y - data.originZ) / data.cellSize);
                for (int z = Mathf.Max(0, cz - reach); z <= Mathf.Min(data.height - 1, cz + reach); z++)
                for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(data.width - 1, cx + reach); x++)
                {
                    float d = Distance(data.originX + x * data.cellSize, data.originZ + z * data.cellSize, border.Position.x, border.Position.y);
                    if (d < nearest[z * data.width + x]) nearest[z * data.width + x] = d;
                }
            }
            var original = (float[])data.heightSamples.Clone();
            var raised = (float[])data.heightSamples.Clone();
            for (int z = 0; z < data.height; z++) for (int x = 0; x < data.width; x++)
            {
                int i = z * data.width + x;
                if (nearest[i] >= BorderHalfWidth || !IsInland(data, x, z)) continue;
                float worldX = data.originX + x * data.cellSize, worldZ = data.originZ + z * data.cellSize;
                // Separate summits and passes instead of one even wall.
                float summit = Mathf.Lerp(.45f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .65f, Mathf.PerlinNoise(worldX * .09f + 13.7f, worldZ * .09f + 4.1f))));
                float lift = BorderLift * summit * Mathf.SmoothStep(0, 1, 1 - nearest[i] / BorderHalfWidth)
                    * AnchorMask(data, worldX, worldZ, BorderClearRadius, BorderBlendRadius);
                // Ground already raised by the Alps or the Pyrenees keeps its own ridge.
                lift = Mathf.Max(0, lift - ReliefAt(data, worldX, worldZ));
                raised[i] += lift;
            }
            LimitAddedGrade(data, original, raised);
            var weight = new float[count];
            for (int i = 0; i < count; i++) weight[i] = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 2.6f, raised[i] - original[i]));
            Array.Copy(raised, data.heightSamples, count);
            BorderRelief.Add(data, weight);
            return true;
        }

        /// <summary>0..1 tint weight for an imported-ground rock/snow shader.</summary>
        public static float RockSnowWeightAt(ImportedMapData data, float x, float z)
        {
            float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(MaximumLift * .30f, MaximumLift, ReliefAt(data, x, z)));
            if (data == null || !BorderRelief.TryGetValue(data, out var borders)) return weight;
            int ix = Mathf.Clamp(Mathf.RoundToInt((x - data.originX) / data.cellSize), 0, data.width - 1), iz = Mathf.Clamp(Mathf.RoundToInt((z - data.originZ) / data.cellSize), 0, data.height - 1);
            // Below the snow threshold: border ranges are bare rock.
            return Mathf.Max(weight, borders[iz * data.width + ix] * .74f);
        }

        static bool Supports(ImportedMapData data)
        {
            return string.Equals(data.mapId, "Europe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(data.mapId, "NewWorld", StringComparison.OrdinalIgnoreCase);
        }

        static float ReliefAt(ImportedMapData data, float x, float z)
        {
            float ridge = RidgeReliefAt(data, x, z);
            return ridge <= 0 ? 0 : ridge * GameplayAnchorMask(data, x, z);
        }

        static float RidgeReliefAt(ImportedMapData data, float x, float z)
        {
            if (data == null || !Supports(data)) return 0;
            float offset = string.Equals(data.mapId, "NewWorld", StringComparison.OrdinalIgnoreCase) ? 163.84f : 0;
            return Mathf.Max(
                RidgeHeight(x, z, -115 + offset, -96, -36 + offset, -92),
                RidgeHeight(x, z, -208 + offset, -136, -167 + offset, -140));
        }

        static float RidgeHeight(float x, float z, float ax, float az, float bx, float bz)
        {
            float distance = DistanceToSegment(x, z, ax, az, bx, bz);
            return MaximumLift * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RidgeHalfWidth, 0, distance));
        }

        static float GameplayAnchorMask(ImportedMapData data, float x, float z) => AnchorMask(data, x, z, AnchorClearRadius, AnchorBlendRadius);
        static float AnchorMask(ImportedMapData data, float x, float z, float clear, float blend)
        {
            float nearest = float.PositiveInfinity;
            if (data.cities != null)
                foreach (var city in data.cities)
                {
                    nearest = Mathf.Min(nearest, Distance(x, z, city.x, city.z));
                    nearest = Mathf.Min(nearest, Distance(x, z, city.claimX, city.claimZ));
                }
            if (data.countries != null)
                foreach (var country in data.countries) nearest = Mathf.Min(nearest, Distance(x, z, country.x, country.z));
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(clear, blend, nearest));
        }

        static bool IsInland(ImportedMapData data, int x, int z)
        {
            // Keeping a one-vertex ring around every non-land sample untouched
            // preserves the original coastline and water mesh exactly.
            if (x == 0 || z == 0 || x == data.width - 1 || z == data.height - 1) return false;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (data.landSamples[(z + dz) * data.width + x + dx] == 0) return false;
            return true;
        }

        static void LimitAddedGrade(ImportedMapData data, float[] original, float[] raised)
        {
            // ImportedTerrain triangles have independent X/Z gradients. Limiting
            // each axis to tan(35°)/sqrt(2) keeps the added surface under 35°.
            // Original source slopes are never lowered or otherwise rewritten.
            float limit = MaximumAxisRisePerMetre * data.cellSize;
            for (int pass = 0; pass < 3; pass++)
            for (int z = 0; z < data.height; z++)
            for (int x = 0; x < data.width; x++)
            {
                int index = z * data.width + x;
                if (raised[index] <= original[index]) continue;
                float ceiling = float.PositiveInfinity;
                if (x > 0) ceiling = Mathf.Min(ceiling, raised[index - 1] + limit);
                if (x + 1 < data.width) ceiling = Mathf.Min(ceiling, raised[index + 1] + limit);
                if (z > 0) ceiling = Mathf.Min(ceiling, raised[index - data.width] + limit);
                if (z + 1 < data.height) ceiling = Mathf.Min(ceiling, raised[index + data.width] + limit);
                raised[index] = Mathf.Max(original[index], Mathf.Min(raised[index], ceiling));
            }
        }

        static float Distance(float x, float z, float otherX, float otherZ)
        {
            float dx = x - otherX, dz = z - otherZ;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static float DistanceToSegment(float x, float z, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float lengthSquared = dx * dx + dz * dz;
            float t = lengthSquared > 0 ? Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / lengthSquared) : 0;
            return Distance(x, z, ax + dx * t, az + dz * t);
        }
    }
}
