using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Identical result to the vanilla DDA linecast, but without the per-call int[,] allocation
    /// (created whenever a solid block is tested) and without recomputing Vector2.Distance inside
    /// the loop. This method is called hundreds of times per frame by the visibility mask.
    /// </summary>
    [HarmonyPatch(typeof(WorldGeneration), nameof(WorldGeneration.Linecast))]
    internal static class WorldGenerationLinecastPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(WorldGeneration __instance, Vector2 startWorld, Vector2 endWorld,
            ref Vector2 hitEntryPosition, ref float distance, ushort[,] ___worldBlocks)
        {
            hitEntryPosition = Vector2.zero;
            distance = 0f;

            Vector2 delta = endWorld - startWorld;
            Vector2 normalized = delta.normalized;
            float maxDistance = delta.magnitude;

            int width = (int)__instance.width;
            int height = (int)__instance.height;
            uint halfWidth = __instance.halfWidth;
            uint halfHeight = __instance.halfHeight;

            Vector2 vector = new Vector2(startWorld.x + halfWidth, startWorld.y + halfHeight);

            int x = Mathf.FloorToInt(vector.x);
            int y = Mathf.FloorToInt(vector.y);
            int stepX = normalized.x > 0f ? 1 : -1;
            int stepY = normalized.y > 0f ? 1 : -1;

            float tDeltaX = normalized.x == 0f ? float.MaxValue : Mathf.Abs(1f / normalized.x);
            float tDeltaY = normalized.y == 0f ? float.MaxValue : Mathf.Abs(1f / normalized.y);

            float tMaxX = normalized.x > 0f
                ? (Mathf.Floor(vector.x + 1f) - vector.x) * tDeltaX
                : (vector.x - Mathf.Floor(vector.x)) * tDeltaX;
            float tMaxY = normalized.y > 0f
                ? (Mathf.Floor(vector.y + 1f) - vector.y) * tDeltaY
                : (vector.y - Mathf.Floor(vector.y)) * tDeltaY;

            float t = 0f;

            while (x >= 0 && y >= 0 && x < width && y < height)
            {
                int block = ___worldBlocks[x, y];

                if (block > 0 && block != 7)
                {
                    bool exposed = false;

                    if (x > 0)
                    {
                        int n = ___worldBlocks[x - 1, y];
                        if (n == 0 || n == 7) exposed = true;
                    }
                    if (!exposed && x + 1 < width)
                    {
                        int n = ___worldBlocks[x + 1, y];
                        if (n == 0 || n == 7) exposed = true;
                    }
                    if (!exposed && y > 0)
                    {
                        int n = ___worldBlocks[x, y - 1];
                        if (n == 0 || n == 7) exposed = true;
                    }
                    if (!exposed && y + 1 < height)
                    {
                        int n = ___worldBlocks[x, y + 1];
                        if (n == 0 || n == 7) exposed = true;
                    }

                    if (!exposed)
                    {
                        Vector2 entry = vector + normalized * t;
                        hitEntryPosition = new Vector2(entry.x - halfWidth, entry.y - halfHeight);
                        distance = Vector2.Distance(startWorld, hitEntryPosition);
                        return false;
                    }
                }

                if (tMaxX < tMaxY)
                {
                    t = tMaxX;
                    tMaxX += tDeltaX;
                    x += stepX;
                }
                else
                {
                    t = tMaxY;
                    tMaxY += tDeltaY;
                    y += stepY;
                }

                if (t > maxDistance) break;
            }

            return false;
        }
    }

    /// <summary>
    /// Reuses the three temporary lists that the vanilla VisionMask.UpdateMask allocated every
    /// frame, while keeping the mesh data identical (including normals).
    /// </summary>
    [HarmonyPatch(typeof(VisionMask), nameof(VisionMask.UpdateMask))]
    internal static class VisionMaskUpdatePatch
    {
        private static readonly List<Vector3> Vertices = new List<Vector3>(2048);
        private static readonly List<Vector2> Uvs = new List<Vector2>(2048);
        private static readonly List<int> Triangles = new List<int>(12288);

        [HarmonyPrefix]
        private static bool Prefix(VisionMask __instance, Vector2 playerPos, List<Vector2> hitPoints, Mesh ___mesh)
        {
            if (hitPoints == null || hitPoints.Count < 3) return false;
            if (___mesh == null) return true;

            int count = hitPoints.Count;
            Vertices.Clear();
            Uvs.Clear();
            Triangles.Clear();

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = (hitPoints[i] - playerPos).normalized;
                Vertices.Add(hitPoints[i] + direction * __instance.farDistance);
                Uvs.Add(new Vector2((float)i / (float)count, 1f));
            }

            for (int j = 0; j < count; j++)
            {
                Vertices.Add(hitPoints[j]);
                Uvs.Add(new Vector2((float)j / (float)count, 0f));
            }

            for (int k = 0; k < count; k++)
            {
                int next = (k + 1) % count;
                Triangles.Add(k);
                Triangles.Add(next);
                Triangles.Add(next + count);
                Triangles.Add(k);
                Triangles.Add(next + count);
                Triangles.Add(k + count);
            }

            ___mesh.Clear();
            ___mesh.SetVertices(Vertices);
            ___mesh.SetUVs(0, Uvs);
            ___mesh.SetTriangles(Triangles, 0);
            ___mesh.RecalculateNormals();
            return false;
        }
    }

    /// <summary>
    /// Reimplementation of PlayerCamera.HandleLineOfSight with a reusable point list, an optional
    /// ray-count cap and an optional update interval. The sound-cannon warning part is unchanged.
    /// </summary>
    [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.HandleLineOfSight))]
    internal static class PlayerCameraLineOfSightPatch
    {
        private static readonly List<Vector2> Points = new List<Vector2>(1024);
        private static PlayerCamera lastCamera;
        private static VisionMask lastMask;
        private static int frameCounter;

        [HarmonyPrefix]
        private static bool Prefix(PlayerCamera __instance, ref float ___soundCannonWarnTime, Vector2 ___soundCannonPos)
        {
            if (__instance == null || __instance.body == null) return true;

            ___soundCannonWarnTime -= Time.deltaTime;
            SpriteRenderer warn = __instance.soundCannonWarn;
            if (___soundCannonWarnTime > 0f)
            {
                if (warn != null)
                {
                    float num = ___soundCannonWarnTime * 0.2f;
                    warn.color = Color.Lerp(warn.color,
                        new Color(1f, num, num, 0.3f + (1f - ___soundCannonWarnTime * 0.2f) * 0.7f),
                        Time.deltaTime * 8f);
                    warn.transform.eulerAngles = new Vector3(0f, 0f,
                        Vector2.SignedAngle(Vector2.down,
                            (___soundCannonPos - (Vector2)__instance.body.transform.position).normalized));
                }
            }
            else if (warn != null)
            {
                warn.color = Color.Lerp(warn.color, Color.clear, Time.deltaTime * 8f);
            }

            if (!WorldGeneration.lineOfSightEnabled) return false;

            if (lastCamera != __instance)
            {
                lastCamera = __instance;
                lastMask = null;
                frameCounter = 0;
            }

            int interval = OxygenConfig.LineOfSightInterval != null
                ? OxygenConfig.LineOfSightInterval.Value
                : 1;
            if (interval < 1) interval = 1;
            frameCounter++;
            if (interval > 1 && (frameCounter % interval) != 0) return false;

            int rayCount = OxygenConfig.LineOfSightRays != null ? OxygenConfig.LineOfSightRays.Value : 0;
            if (rayCount > 0)
                rayCount = Mathf.Min(rayCount, PlayerCamera.lineOfSightRes);
            else
                rayCount = PlayerCamera.lineOfSightRes;
            if (rayCount < 1) rayCount = 1;
            if (rayCount > 4096) rayCount = 4096;

            if (lastMask == null || lastMask.gameObject != __instance.LOSHole)
            {
                lastMask = __instance.LOSHole != null ? __instance.LOSHole.GetComponent<VisionMask>() : null;
            }
            if (lastMask == null) return false;

            Points.Clear();
            Vector2 origin = __instance.body.transform.position;
            const float far = 50f;

            for (int i = 0; i < rayCount; i++)
            {
                float angle = (float)i / (float)rayCount * 3.1415927f * 2f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 end = origin + direction * far;
                Vector2 hitPoint;
                float hitDistance;
                Vector2 point = end;
                if (WorldGeneration.world.Linecast(origin, end, out hitPoint, out hitDistance))
                    point = hitPoint;

                if (Points.Count == 0 || Points[Points.Count - 1] != point)
                    Points.Add(point);
            }

            lastMask.UpdateMask(origin, Points);
            return false;
        }
    }
}
