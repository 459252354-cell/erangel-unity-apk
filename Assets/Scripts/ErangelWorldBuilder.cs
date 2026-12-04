using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public class ErangelWorldBuilder : MonoBehaviour
    {
        public Vector3 LobbyStagePos { get; private set; }
        public Vector3 SpawnIslandPos { get; private set; }
        public List<LootItem> GroundLoot { get; private set; } = new List<LootItem>();
        public List<Transform> ExplodableBarrels { get; private set; } = new List<Transform>();
        public List<Vector2> BuildingFootprints { get; private set; } = new List<Vector2>();

        private List<Transform> _seagulls = new List<Transform>();
        private Vector3 _seagullCenter;
        private Transform _worldRoot;
        private Dictionary<long, GameObject> _chunks = new Dictionary<long, GameObject>();

        public float GetHeight(float x, float z)
        {
            // Spawn Island NE corner (flat 6.8m plateau for runway, C-130 wreck, bunker & 16 warm-up AI!)
            float dSpawn = Vector2.Distance(new Vector2(x, z), new Vector2(880f, 860f));
            if (dSpawn < 145f)
            {
                if (dSpawn < 88f) return 6.8f;
                float t = Mathf.Clamp01(1f - (dSpawn - 88f) / 57f);
                return 0.8f + t * t * 6.0f;
            }

            // Main island radial falloff
            float distFromCenter = Mathf.Sqrt(x * x * 0.92f + z * z * 0.95f);
            float islandMask = Mathf.Clamp01(1f - Mathf.InverseLerp(820f, 1040f, distFromCenter));

            // Southern channel separating Military Island (z around -495)
            float channelDist = Mathf.Abs(z + 495f + Mathf.Sin(x * 0.008f) * 35f);
            float channelCut = channelDist < 52f ? Mathf.Lerp(1f, 0f, channelDist / 52f) : 0f;

            // North-South Main River (x around -280 to +40 winding)
            float riverX = -210f + Mathf.Sin(z * 0.0055f) * 120f;
            float riverDist = Mathf.Abs(x - riverX);
            float riverCut = (z > -440f && z < 650f && riverDist < 26f) ? Mathf.Lerp(1f, 0f, riverDist / 26f) : 0f;

            // Rolling Erangel hills
            float h1 = Mathf.PerlinNoise((x + 2000f) * 0.0022f, (z + 2000f) * 0.0022f) * 26f;
            float h2 = Mathf.PerlinNoise((x + 500f) * 0.008f, (z + 500f) * 0.008f) * 6.5f;
            float h = (3.5f + h1 + h2) * islandMask;

            // Flatten city centers gently for clean building placement
            for (int i = 0; i < ErangelData.Cities.Count; i++)
            {
                var c = ErangelData.Cities[i];
                float dc = Vector2.Distance(new Vector2(x, z), c.pos);
                if (dc < c.radius * 1.15f)
                {
                    float flat = Mathf.Clamp01(1f - dc / (c.radius * 1.15f));
                    h = Mathf.Lerp(h, 8.5f, flat * 0.65f);
                }
            }

            h -= channelCut * 18f;
            h -= riverCut * 10f;
            return Mathf.Max(-2.5f, h);
        }

        public void BuildIsland()
        {
            _worldRoot = new GameObject("ErangelWorld").transform;
            BuildTerrainMesh();
            BuildWaterPlane();
            BuildRoadNetwork();
            BuildBridges();
            BuildCities();
            BuildSpawnIsland();
            BuildFoliageAndRocks();
            BuildLobbyDioramaStage();
            SpawnInitialLoot();
            CombineStaticChunks();
        }

        private GameObject GetChunkRoot(Vector3 pos)
        {
            int cx = Mathf.FloorToInt(pos.x / 260f);
            int cz = Mathf.FloorToInt(pos.z / 260f);
            long key = ((long)cx << 32) ^ (uint)cz;
            if (!_chunks.TryGetValue(key, out GameObject go))
            {
                go = new GameObject("Chunk_" + cx + "_" + cz);
                go.transform.SetParent(_worldRoot);
                _chunks[key] = go;
            }
            return go;
        }

        private void CombineStaticChunks()
        {
            foreach (var kv in _chunks)
            {
                if (kv.Value != null)
                    StaticBatchingUtility.Combine(kv.Value);
            }
        }

        private void BuildTerrainMesh()
        {
            int res = 110;
            float size = ErangelData.WORLD_HALF * 2f;
            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[res * res * 6];

            for (int z = 0; z <= res; z++)
            {
                for (int x = 0; x <= res; x++)
                {
                    int idx = z * (res + 1) + x;
                    float wx = -ErangelData.WORLD_HALF + (x / (float)res) * size;
                    float wz = -ErangelData.WORLD_HALF + (z / (float)res) * size;
                    float wy = GetHeight(wx, wz);
                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(x / (float)res, z / (float)res);
                }
            }

            int t = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * (res + 1) + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + (res + 1);
                    int i3 = i2 + 1;
                    tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                    tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
                }
            }

            Mesh m = new Mesh();
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();

            GameObject go = new GameObject("ErangelTerrain");
            go.transform.SetParent(_worldRoot);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ErangelPBRTextures.MatTerrain;
            mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        private void BuildWaterPlane()
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Quad);
            water.name = "OceanWater";
            water.transform.SetParent(_worldRoot);
            water.transform.position = new Vector3(0f, ErangelData.WATER_LEVEL, 0f);
            water.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            water.transform.localScale = new Vector3(3600f, 3600f, 1f);
            Object.Destroy(water.GetComponent<Collider>());
            water.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatWater;
        }

        private void BuildRoadNetwork()
        {
            // Main highways linking Pochinki, School, Rozhok, Yasnaya, Georgopol, Military Base
            Vector2[] pts = new Vector2[]
            {
                new Vector2(-95f, -45f), new Vector2(75f, 115f),
                new Vector2(75f, 115f), new Vector2(120f, 250f),
                new Vector2(120f, 250f), new Vector2(465f, 385f),
                new Vector2(-95f, -45f), new Vector2(-420f, -120f),
                new Vector2(-420f, -120f), new Vector2(-540f, 340f),
                new Vector2(-95f, -45f), new Vector2(-120f, -430f),
                new Vector2(-120f, -560f), new Vector2(65f, -680f),
                new Vector2(465f, 385f), new Vector2(680f, -210f)
            };
            for (int i = 0; i < pts.Length; i += 2)
                BuildRoadSegment(pts[i], pts[i + 1], 9.5f);
        }

        private void BuildRoadSegment(Vector2 a, Vector2 b, float width)
        {
            int steps = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(a, b) / 28f));
            for (int i = 0; i < steps; i++)
            {
                Vector2 p0 = Vector2.Lerp(a, b, i / (float)steps);
                Vector2 p1 = Vector2.Lerp(a, b, (i + 1) / (float)steps);
                Vector2 mid = (p0 + p1) * 0.5f;
                float h0 = GetHeight(p0.x, p0.y);
                float h1 = GetHeight(p1.x, p1.y);
                float hm = Mathf.Max(ErangelData.WATER_LEVEL + 0.15f, (h0 + h1) * 0.5f + 0.08f);
                if (hm < ErangelData.WATER_LEVEL + 0.4f) continue;

                float len = Vector2.Distance(p0, p1) + 0.6f;
                float yaw = Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg;
                var seg = MakeBox(GetChunkRoot(new Vector3(mid.x, hm, mid.y)).transform,
                    new Vector3(mid.x, hm, mid.y), new Vector3(width, 0.16f, len),
                    Quaternion.Euler(0f, yaw, 0f), ErangelPBRTextures.MatRoad, false);
                seg.name = "RoadSeg";
            }
        }

        private void BuildBridges()
        {
            // West Military Bridge (with armored wrecks!)
            BuildIronBridge(new Vector3(-120f, 6.2f, -495f), 145f, 12f, 0f, true);
            // East Military Bridge
            BuildIronBridge(new Vector3(260f, 6.2f, -495f), 145f, 12f, 0f, false);
            // G-Port Stone Arch Bridge
            BuildStoneArchBridge(new Vector3(-240f, 5.4f, 270f), 78f, 11f, 90f);
        }

        private void BuildIronBridge(Vector3 center, float len, float wid, float yaw, bool withWrecks)
        {
            Transform parent = GetChunkRoot(center).transform;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(parent, center, new Vector3(wid, 0.7f, len), rot, ErangelPBRTextures.MatRoad, true);
            // Side trusses & pillars
            Material ironMat = ErangelPBRTextures.MakeSolidMat(new Color(0.28f, 0.34f, 0.38f), 0.3f, 0.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 railOff = rot * new Vector3(side * (wid * 0.48f), 1.4f, 0f);
                MakeBox(parent, center + railOff, new Vector3(0.45f, 2.2f, len), rot, ironMat, true);
                Vector3 topBeam = rot * new Vector3(side * (wid * 0.48f), 6.2f, 0f);
                MakeBox(parent, center + topBeam, new Vector3(0.55f, 0.55f, len * 0.85f), rot, ironMat, false);
            }
            for (float z = -len * 0.42f; z <= len * 0.42f; z += 24f)
            {
                Vector3 archPos = center + rot * new Vector3(0f, 6.2f, z);
                MakeBox(parent, archPos, new Vector3(wid, 0.55f, 0.55f), rot, ironMat, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 postPos = center + rot * new Vector3(side * (wid * 0.48f), 3.1f, z);
                    MakeBox(parent, postPos, new Vector3(0.55f, 6.2f, 0.55f), rot, ironMat, true);
                    Vector3 pierPos = center + rot * new Vector3(side * (wid * 0.42f), -4.5f, z);
                    MakeBox(parent, pierPos, new Vector3(1.6f, 9.5f, 1.6f), rot, ErangelPBRTextures.MatConcrete, false);
                }
            }
            if (withWrecks)
            {
                Material rustMat = ErangelPBRTextures.MakeSolidMat(new Color(0.32f, 0.22f, 0.16f), 0.15f, 0.3f);
                MakeBox(parent, center + new Vector3(-2.2f, 1.35f, -18f), new Vector3(2.4f, 1.5f, 4.8f), Quaternion.Euler(0f, 22f, 0f), rustMat, true);
                MakeBox(parent, center + new Vector3(2.5f, 1.45f, 24f), new Vector3(2.6f, 1.7f, 5.4f), Quaternion.Euler(0f, -18f, 0f), rustMat, true);
            }
        }

        private void BuildStoneArchBridge(Vector3 center, float len, float wid, float yaw)
        {
            Transform parent = GetChunkRoot(center).transform;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(parent, center, new Vector3(wid, 0.8f, len), rot, ErangelPBRTextures.MatConcrete, true);
            for (int side = -1; side <= 1; side += 2)
                MakeBox(parent, center + rot * new Vector3(side * (wid * 0.47f), 1.0f, 0f), new Vector3(0.6f, 1.2f, len), rot, ErangelPBRTextures.MatBrick, true);
            for (float z = -len * 0.35f; z <= len * 0.35f; z += 18f)
                MakeBox(parent, center + rot * new Vector3(0f, -3.5f, z), new Vector3(wid * 0.92f, 7.5f, 2.2f), rot, ErangelPBRTextures.MatConcrete, false);
        }

        private void BuildCities()
        {
            System.Random rng = new System.Random(20261130);
            for (int c = 0; c < ErangelData.Cities.Count; c++)
            {
                CityDef city = ErangelData.Cities[c];
                int cols = Mathf.CeilToInt(Mathf.Sqrt(city.buildingCount));
                for (int b = 0; b < city.buildingCount; b++)
                {
                    int gx = b % cols;
                    int gz = b / cols;
                    float spacing = 22f;
                    float bx = city.pos.x + (gx - (cols - 1) * 0.5f) * spacing + (float)(rng.NextDouble() * 5.0 - 2.5);
                    float bz = city.pos.y + (gz - (cols - 1) * 0.5f) * spacing + (float)(rng.NextDouble() * 5.0 - 2.5);
                    float by = GetHeight(bx, bz);
                    if (by < ErangelData.WATER_LEVEL + 0.8f) continue;

                    float yaw = (rng.Next(4) * 90f) + (float)(rng.NextDouble() * 14.0 - 7.0);
                    int kind = b % 5;
                    if (kind == 0 || kind == 1)
                        BuildErangelHouse(new Vector3(bx, by, bz), yaw, (b % 2 == 0) ? 2 : 1, b % 3 == 0);
                    else if (kind == 2)
                        BuildOpenGarage(new Vector3(bx, by, bz), yaw);
                    else if (kind == 3 && b == 3)
                        BuildGasStation(new Vector3(bx, by, bz), yaw);
                    else
                        BuildWatchtowerOrShack(new Vector3(bx, by, bz), yaw, b % 2 == 0);

                    BuildingFootprints.Add(new Vector2(bx, bz));
                    Transform chunkT = GetChunkRoot(new Vector3(bx, by, bz)).transform;
                    if (b % 3 == 0) { var sb = ErangelPBRTextures.LoadExactOBJ("Models/Custom/SandbagWall", chunkT, ErangelPBRTextures.MatSand); if (sb != null) { sb.transform.position = new Vector3(bx + 7.4f, by, bz + 4.2f); sb.transform.rotation = Quaternion.Euler(0f, yaw, 0f); } }
                    if (b % 4 == 1) { MakeBox(chunkT, new Vector3(bx - 7.8f, by + 0.85f, bz), new Vector3(0.45f, 1.7f, 11.5f), Quaternion.Euler(0f, yaw, 0f), ErangelPBRTextures.MatConcrete, true); }
                    if (b % 5 == 2) { var bu = ErangelPBRTextures.LoadNormalizedFBX("Models/Nature/BushCommon", chunkT, 1.8f, ErangelPBRTextures.MatFoliage, true); if (bu != null) bu.transform.position = new Vector3(bx + 6.5f, by, bz - 6.2f); }
                    if ((c == 1 || c == 2) && b % 3 == 0) { var ct = ErangelPBRTextures.LoadNormalizedFBX(b % 2 == 0 ? "Models/Props/ContainerGreen" : "Models/Props/ContainerRed", GetChunkRoot(new Vector3(bx, by, bz)).transform, 6.4f, b % 2 == 0 ? ErangelPBRTextures.MatContainerGreen : ErangelPBRTextures.MatRedBarrel, true); if (ct != null) { ct.transform.position = new Vector3(bx - 8.5f, by, bz - 5.0f); ct.transform.rotation = Quaternion.Euler(0f, yaw, 0f); } }
                }
            }
        }

        private void BuildErangelHouse(Vector3 pos, float yaw, int floors, bool useBrick)
        {
            Transform parent = GetChunkRoot(pos).transform;
            GameObject house = new GameObject("ErangelHouse");
            house.transform.SetParent(parent);
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            float w = 11.5f, d = 9.2f, fh = 3.7f;
            float totalH = floors * fh;
            Material wallMat = useBrick ? ErangelPBRTextures.MatBrick : ErangelPBRTextures.MatPlaster;
            Material plinthMat = ErangelPBRTextures.MatConcrete;
            Material roofMat = useBrick ? ErangelPBRTextures.MatRoofTile : ErangelPBRTextures.MatRoofMetal;
            Material frameMat = ErangelPBRTextures.MatWood;

            // 0.5m damp concrete plinth
            MakeLocalBox(house.transform, new Vector3(0f, 0.12f, 0f), new Vector3(w + 0.4f, 0.24f, d + 0.4f), plinthMat, true);

            // Build each floor with hollow 4-frame windows & doorway on front
            for (int f = 0; f < floors; f++)
            {
                float yBase = 0.24f + f * fh;
                // Floor slab
                if (f > 0)
                    MakeLocalBox(house.transform, new Vector3(0f, yBase, 0f), new Vector3(w, 0.26f, d), plinthMat, true);

                // Back wall (with hollow window)
                BuildWallWithWindow(house.transform, new Vector3(0f, yBase, -d * 0.5f), w, fh, 0f, wallMat, frameMat, false);
                // Front wall (ground floor has door, upper floor has window)
                BuildWallWithWindow(house.transform, new Vector3(0f, yBase, d * 0.5f), w, fh, 180f, wallMat, frameMat, f == 0);
                // Left & Right walls (with windows)
                BuildWallWithWindow(house.transform, new Vector3(-w * 0.5f, yBase, 0f), d, fh, 90f, wallMat, frameMat, false);
                BuildWallWithWindow(house.transform, new Vector3(w * 0.5f, yBase, 0f), d, fh, -90f, wallMat, frameMat, false);
            }

            // Sculpted pitched gable roof with overhanging eaves & chimney
            float roofY = 0.24f + totalH;
            GameObject gable = ErangelPBRTextures.LoadExactOBJ("Models/Custom/ErangelRoofGable", house.transform, roofMat);
            if (gable != null) gable.transform.localPosition = new Vector3(0f, roofY, 0f);
            else MakeLocalBox(house.transform, new Vector3(0f, roofY + 0.15f, 0f), new Vector3(w + 1.2f, 0.3f, d + 1.2f), roofMat, true);

            // 3x3m rooftop stairwell & sloped exterior stairs for 2-story houses
                        // Corner concrete trim pilasters for authentic architectural silhouette
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    MakeLocalBox(house.transform, new Vector3(cx * (w * 0.5f + 0.04f), 0.24f + totalH * 0.5f, cz * (d * 0.5f + 0.04f)), new Vector3(0.32f, totalH, 0.32f), plinthMat, false);

            if (floors >= 2)
            {
                // 2nd-floor front wooden balcony deck & railing
                MakeLocalBox(house.transform, new Vector3(0f, 0.24f + fh, d * 0.5f + 0.85f), new Vector3(4.2f, 0.22f, 1.5f), frameMat, true);
                MakeLocalBox(house.transform, new Vector3(0f, 0.24f + fh + 0.55f, d * 0.5f + 1.55f), new Vector3(4.2f, 0.95f, 0.14f), frameMat, true);
                MakeLocalBox(house.transform, new Vector3(w * 0.26f, roofY + 1.5f, -d * 0.22f), new Vector3(3.0f, 2.7f, 3.0f), plinthMat, true);
                // Exterior sloped ramp/stairs on right side
                GameObject stair = MakeLocalBox(house.transform, new Vector3(w * 0.5f + 0.9f, 0.5f + fh * 0.5f, 0f), new Vector3(1.5f, 0.28f, d * 0.72f), plinthMat, true);
                stair.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            }
        }

        private void BuildWallWithWindow(Transform parent, Vector3 localBase, float length, float height, float rotY, Material wallMat, Material frameMat, bool isDoor)
        {
            GameObject holder = new GameObject("Wall");
            holder.transform.SetParent(parent);
            holder.transform.localPosition = localBase;
            holder.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

            float thick = 0.34f;
            float openW = isDoor ? 1.85f : 2.2f;
            float sideW = (length - openW) * 0.5f;

            // Left & right pillars
            MakeLocalBox(holder.transform, new Vector3(-openW * 0.5f - sideW * 0.5f, height * 0.5f, 0f), new Vector3(sideW, height, thick), wallMat, true);
            MakeLocalBox(holder.transform, new Vector3(openW * 0.5f + sideW * 0.5f, height * 0.5f, 0f), new Vector3(sideW, height, thick), wallMat, true);

            if (isDoor)
            {
                // Door lintel
                MakeLocalBox(holder.transform, new Vector3(0f, height - 0.55f, 0f), new Vector3(openW, 1.1f, thick), wallMat, true);
                MakeLocalBox(holder.transform, new Vector3(0f, height - 1.12f, 0f), new Vector3(openW + 0.12f, 0.14f, thick + 0.08f), frameMat, false);
            }
            else
            {
                // Window sill & lintel + 4-frame hollow window border
                MakeLocalBox(holder.transform, new Vector3(0f, 0.55f, 0f), new Vector3(openW, 1.1f, thick), wallMat, true);
                MakeLocalBox(holder.transform, new Vector3(0f, height - 0.5f, 0f), new Vector3(openW, 1.0f, thick), wallMat, true);
                // 4 wood frames around hollow opening
                MakeLocalBox(holder.transform, new Vector3(0f, 1.12f, 0f), new Vector3(openW, 0.12f, thick + 0.10f), frameMat, false);
                MakeLocalBox(holder.transform, new Vector3(0f, height - 1.02f, 0f), new Vector3(openW, 0.12f, thick + 0.10f), frameMat, false);
                MakeLocalBox(holder.transform, new Vector3(-openW * 0.48f, height * 0.5f, 0f), new Vector3(0.12f, height - 2.1f, thick + 0.08f), frameMat, false);
                MakeLocalBox(holder.transform, new Vector3(openW * 0.48f, height * 0.5f, 0f), new Vector3(0.12f, height - 2.1f, thick + 0.08f), frameMat, false);
            }
        }

        private void BuildOpenGarage(Vector3 pos, float yaw)
        {
            Transform parent = GetChunkRoot(pos).transform;
            GameObject g = new GameObject("OpenGarage");
            g.transform.SetParent(parent);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeLocalBox(g.transform, new Vector3(0f, 0.12f, 0f), new Vector3(7.6f, 0.24f, 9.2f), ErangelPBRTextures.MatConcrete, true);
            MakeLocalBox(g.transform, new Vector3(0f, 3.6f, 0f), new Vector3(8.2f, 0.35f, 9.8f), ErangelPBRTextures.MatRoofMetal, true);
            // 4 open pillars
            float px = 3.4f, pz = 4.1f;
            MakeLocalBox(g.transform, new Vector3(-px, 1.85f, -pz), new Vector3(0.45f, 3.5f, 0.45f), ErangelPBRTextures.MatBrick, true);
            MakeLocalBox(g.transform, new Vector3(px, 1.85f, -pz), new Vector3(0.45f, 3.5f, 0.45f), ErangelPBRTextures.MatBrick, true);
            MakeLocalBox(g.transform, new Vector3(-px, 1.85f, pz), new Vector3(0.45f, 3.5f, 0.45f), ErangelPBRTextures.MatBrick, true);
            MakeLocalBox(g.transform, new Vector3(px, 1.85f, pz), new Vector3(0.45f, 3.5f, 0.45f), ErangelPBRTextures.MatBrick, true);
        }

        private void BuildGasStation(Vector3 pos, float yaw)
        {
            Transform parent = GetChunkRoot(pos).transform;
            GameObject gs = new GameObject("GasStation");
            gs.transform.SetParent(parent);
            gs.transform.position = pos;
            gs.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeLocalBox(gs.transform, new Vector3(0f, 0.15f, 0f), new Vector3(13f, 0.3f, 9f), ErangelPBRTextures.MatConcrete, true);
            MakeLocalBox(gs.transform, new Vector3(0f, 4.4f, 0f), new Vector3(13.5f, 0.65f, 9.4f), ErangelPBRTextures.MakeSolidMat(new Color(0.82f, 0.18f, 0.16f)), true);
            // Glowing sign fascia
            Material glowSign = ErangelPBRTextures.CreateLitMat(new Color(1f, 0.84f, 0.20f), 0.5f, 0f, new Color(0.85f, 0.65f, 0.10f));
            MakeLocalBox(gs.transform, new Vector3(0f, 4.4f, 4.75f), new Vector3(11f, 0.5f, 0.15f), glowSign, false);
            for (int i = -1; i <= 1; i += 2)
                MakeLocalBox(gs.transform, new Vector3(i * 4.5f, 2.2f, 0f), new Vector3(0.55f, 4.2f, 0.55f), ErangelPBRTextures.MatConcrete, true);
            // 3 explodable red fuel barrels
            for (int b = -1; b <= 1; b++)
            {
                GameObject barrel = ErangelPBRTextures.LoadExactOBJ("Models/Custom/FuelBarrel", null, ErangelPBRTextures.MatRedBarrel);
                if (barrel == null) barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "ExplodableBarrel";
                barrel.transform.position = pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(b * 1.4f, 0.05f, 3.2f);
                ExplodableBarrels.Add(barrel.transform);
            }
        }

        private void BuildWatchtowerOrShack(Vector3 pos, float yaw, bool isTower)
        {
            Transform parent = GetChunkRoot(pos).transform;
            GameObject go = new GameObject(isTower ? "Watchtower" : "FieldShack");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (isTower)
            {
                MakeLocalBox(go.transform, new Vector3(0f, 3.0f, 0f), new Vector3(3.4f, 0.25f, 3.4f), ErangelPBRTextures.MatWood, true);
                MakeLocalBox(go.transform, new Vector3(0f, 5.4f, 0f), new Vector3(3.8f, 0.3f, 3.8f), ErangelPBRTextures.MatRoofMetal, true);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        MakeLocalBox(go.transform, new Vector3(sx * 1.45f, 2.7f, sz * 1.45f), new Vector3(0.28f, 5.4f, 0.28f), ErangelPBRTextures.MatWood, true);
                MakeLocalBox(go.transform, new Vector3(0f, 3.65f, 1.55f), new Vector3(3.2f, 1.1f, 0.2f), ErangelPBRTextures.MatWood, true);
                MakeLocalBox(go.transform, new Vector3(0f, 3.65f, -1.55f), new Vector3(3.2f, 1.1f, 0.2f), ErangelPBRTextures.MatWood, true);
            }
            else
            {
                // Field toilet / wooden shack + hay bale nearby
                MakeLocalBox(go.transform, new Vector3(0f, 1.35f, 0f), new Vector3(2.4f, 2.7f, 2.4f), ErangelPBRTextures.MatWood, true);
                MakeLocalBox(go.transform, new Vector3(0f, 2.85f, 0f), new Vector3(2.8f, 0.28f, 2.8f), ErangelPBRTextures.MatRoofMetal, false);
                GameObject hay = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                hay.transform.SetParent(go.transform);
                hay.transform.localPosition = new Vector3(4.2f, 0.85f, 1.5f);
                hay.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                hay.transform.localScale = new Vector3(1.5f, 1.0f, 1.5f);
                hay.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatSand;
            }
        }

        private void BuildSpawnIsland()
        {
            Vector3 center = new Vector3(880f, GetHeight(880f, 860f), 860f);
            SpawnIslandPos = center + new Vector3(-12f, 1.2f, -18f);
            Transform parent = GetChunkRoot(center).transform;

            // 150m Runway with glowing green lights
            MakeBox(parent, center + new Vector3(0f, 0.2f, 0f), new Vector3(14f, 0.25f, 130f), Quaternion.identity, ErangelPBRTextures.MatRoad, true);
            Material greenGlow = ErangelPBRTextures.CreateLitMat(new Color(0.2f, 1f, 0.4f), 0.5f, 0f, new Color(0.15f, 0.95f, 0.35f));
            for (int i = -5; i <= 5; i++)
            {
                MakeBox(parent, center + new Vector3(-7.4f, 0.5f, i * 11f), new Vector3(0.4f, 0.45f, 0.4f), Quaternion.identity, greenGlow, false);
                MakeBox(parent, center + new Vector3(7.4f, 0.5f, i * 11f), new Vector3(0.4f, 0.45f, 0.4f), Quaternion.identity, greenGlow, false);
            }

            // Split smoking C-130 wreck on the beach
            Material wreckMat = ErangelPBRTextures.MakeSolidMat(new Color(0.32f, 0.36f, 0.32f), 0.2f, 0.4f);
            MakeBox(parent, center + new Vector3(26f, 1.2f, -22f), new Vector3(4.2f, 3.6f, 14f), Quaternion.Euler(4f, 35f, 12f), wreckMat, true);
            MakeBox(parent, center + new Vector3(34f, 1.0f, -34f), new Vector3(3.8f, 3.2f, 9f), Quaternion.Euler(-8f, 65f, -18f), wreckMat, true);
            MakeBox(parent, center + new Vector3(29f, 4.5f, -27f), new Vector3(1.8f, 4.5f, 1.8f), Quaternion.identity, ErangelPBRTextures.MatSmoke, false);

            // Supply tent & weapon table
            MakeBox(parent, center + new Vector3(-16f, 1.8f, -12f), new Vector3(8f, 3.2f, 6f), Quaternion.identity, ErangelPBRTextures.MakeSolidMat(new Color(0.32f, 0.38f, 0.24f)), true);
            MakeBox(parent, center + new Vector3(-16f, 0.85f, -5f), new Vector3(4.5f, 0.9f, 1.4f), Quaternion.identity, ErangelPBRTextures.MatWood, true);

            // Bunker
            MakeBox(parent, center + new Vector3(-24f, 1.9f, 18f), new Vector3(11f, 3.8f, 10f), Quaternion.identity, ErangelPBRTextures.MatConcrete, true);

            // 15 coastal cliff rocks
            for (int r = 0; r < 15; r++)
            {
                float a = r * (Mathf.PI * 2f / 15f);
                Vector3 rp = center + new Vector3(Mathf.Cos(a) * 82f, 0.6f, Mathf.Sin(a) * 82f);
                rp.y = GetHeight(rp.x, rp.z) + 1.2f;
                GameObject rk = ErangelPBRTextures.LoadNormalizedFBX("Models/Nature/RockMedium", parent, 6.5f + (r % 3) * 2.0f, ErangelPBRTextures.MatRock, true);
                if (rk != null) { rk.transform.position = rp; rk.transform.rotation = Quaternion.Euler(0f, r * 37f, 0f); }
            }

            // 5 coconut trees
            for (int t = 0; t < 5; t++)
            {
                Vector3 tp = center + new Vector3(-28f + t * 14f, 0f, -42f + (t % 2) * 8f);
                tp.y = GetHeight(tp.x, tp.z);
                BuildTree(parent, tp, true);
            }

            // 3 circling seagulls
            _seagullCenter = center + new Vector3(0f, 24f, 0f);
            Material gullMat = ErangelPBRTextures.MakeSolidMat(Color.white, 0.2f, 0f);
            for (int g = 0; g < 3; g++)
            {
                GameObject gull = MakeBox(_worldRoot, _seagullCenter, new Vector3(1.6f, 0.14f, 0.45f), Quaternion.identity, gullMat, false);
                gull.name = "Seagull_" + g;
                _seagulls.Add(gull.transform);
            }
        }

        private void BuildFoliageAndRocks()
        {
            System.Random rng = new System.Random(778899);
            for (int i = 0; i < 240; i++)
            {
                float tx = (float)(rng.NextDouble() * 1700.0 - 850.0);
                float tz = (float)(rng.NextDouble() * 1700.0 - 850.0);
                float ty = GetHeight(tx, tz);
                if (ty < ErangelData.WATER_LEVEL + 1.5f) continue;

                // Keep clear of city centers
                bool tooClose = false;
                for (int c = 0; c < ErangelData.Cities.Count; c++)
                {
                    if (Vector2.Distance(new Vector2(tx, tz), ErangelData.Cities[c].pos) < ErangelData.Cities[c].radius * 0.72f)
                    { tooClose = true; break; }
                }
                if (tooClose) continue;

                Transform ch = GetChunkRoot(new Vector3(tx, ty, tz)).transform;
                BuildTree(ch, new Vector3(tx, ty, tz), false);
                if (i % 2 == 0)
                {
                    var gr = ErangelPBRTextures.LoadNormalizedFBX("Models/Nature/GrassShort", ch, 1.35f, ErangelPBRTextures.MatFoliage, true);
                    if (gr != null) { gr.transform.position = new Vector3(tx + 2.4f, ty, tz - 1.8f); gr.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f); }
                }
            }
        }

        private void BuildTree(Transform parent, Vector3 pos, bool palm)
        {
            string res = palm ? "Models/Nature/CommonTree" : (((int)(pos.x + pos.z) & 1) == 0 ? "Models/Nature/PineTree" : "Models/Nature/CommonTree");
            GameObject fbx = ErangelPBRTextures.LoadTreeFBX(res, parent, palm ? 9.5f : 11.5f);
            if (fbx != null)
            {
                fbx.transform.position = pos;
                fbx.transform.rotation = Quaternion.Euler(0f, (pos.x * 13f) % 360f, 0f);
                return;
            }
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(parent);
            trunk.transform.position = pos + new Vector3(0f, 2.6f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.6f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatBark;
        }

        private void BuildLobbyDioramaStage()
        {
            // Scenic Pochinki military camp overlook for 360° Lobby inspection
            float lx = -18f, lz = -135f;
            float ly = GetHeight(lx, lz);
            LobbyStagePos = new Vector3(lx, ly, lz);

            Transform parent = _worldRoot;
            // Dark weathered tactical asphalt pad (zero blinding white glare)
            MakeBox(parent, LobbyStagePos + new Vector3(0f, -0.06f, 0.8f), new Vector3(12f, 0.14f, 11f), Quaternion.identity, ErangelPBRTextures.MatRoad, true);

            // Real FBX military shipping container + ammo crates + sandbags behind soldier
            GameObject cont = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/ContainerGreen", parent, 6.2f, ErangelPBRTextures.MatContainerGreen, true);
            if (cont != null)
            {
                cont.transform.position = LobbyStagePos + new Vector3(-4.2f, 0.02f, 5.2f);
                cont.transform.rotation = Quaternion.Euler(0f, 24f, 0f);
            }
            var mc = ErangelPBRTextures.LoadExactOBJ("Models/Custom/MilitaryCrate", parent, ErangelPBRTextures.MatWood);
            if (mc != null) { mc.transform.position = LobbyStagePos + new Vector3(-2.2f, 0.02f, 2.2f); mc.transform.rotation = Quaternion.Euler(0f, 16f, 0f); }
            var ac = ErangelPBRTextures.LoadExactOBJ("Models/Custom/AirdropCrate", parent, ErangelPBRTextures.MatAirdropRed);
            if (ac != null) { ac.transform.position = LobbyStagePos + new Vector3(-1.1f, 0.02f, 3.2f); ac.transform.localScale = Vector3.one * 0.58f; ac.transform.rotation = Quaternion.Euler(0f, -12f, 0f); }
            var sbw = ErangelPBRTextures.LoadExactOBJ("Models/Custom/SandbagWall", parent, ErangelPBRTextures.MatSand);
            if (sbw != null) { sbw.transform.position = LobbyStagePos + new Vector3(4.6f, 0.02f, 0.6f); sbw.transform.rotation = Quaternion.Euler(0f, -42f, 0f); }

            // Real FBX pine trees & boulders framing the lobby background
            BuildTree(parent, LobbyStagePos + new Vector3(-9.5f, -0.1f, 9.5f), false);
            BuildTree(parent, LobbyStagePos + new Vector3(9.8f, -0.1f, 8.2f), false);
            GameObject rock = ErangelPBRTextures.LoadNormalizedFBX("Models/Nature/RockMedium", parent, 3.2f, ErangelPBRTextures.MatRock, true);
            if (rock != null) rock.transform.position = LobbyStagePos + new Vector3(-6.8f, -0.1f, 1.5f);
            // Real FBX bushes, grass tufts, gas can & medkit for gritty realistic outpost feel
            Vector3[] bushPts = new Vector3[] { new Vector3(-5.2f, -0.05f, -1.8f), new Vector3(5.6f, -0.05f, 1.2f), new Vector3(4.2f, -0.05f, 6.4f), new Vector3(-7.4f, -0.05f, 4.8f) };
            for (int i = 0; i < bushPts.Length; i++) { var bu = ErangelPBRTextures.LoadNormalizedFBX("Models/Nature/BushCommon", parent, 1.9f, ErangelPBRTextures.MatFoliage, true); if (bu != null) bu.transform.position = LobbyStagePos + bushPts[i]; }
            var gc = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/GasCan", parent, 0.65f, ErangelPBRTextures.MatRedBarrel, true);
            if (gc != null) gc.transform.position = LobbyStagePos + new Vector3(-1.35f, 0.02f, 1.65f);
            var fk = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/FirstAidKit", parent, 0.52f, ErangelPBRTextures.MakeSolidMat(new Color(0.62f, 0.65f, 0.60f), 0.3f, 0.1f), true);
            if (fk != null) fk.transform.position = LobbyStagePos + new Vector3(-2.15f, 0.86f, 2.15f);

            // Sculpted UAZ-469 Military Jeep parked right behind the Lobby soldier
            ErangelVehiclesAndAir.BuildStaticJeepProp(parent, LobbyStagePos + new Vector3(2.4f, 0.02f, 2.6f), -36f);
            // Warm Peacekeeper Elite studio key/fill light illuminating lobby soldier & jeep
            GameObject sl = new GameObject("LobbyStudioLight");
            sl.transform.SetParent(parent);
            sl.transform.position = LobbyStagePos + new Vector3(-2.5f, 3.2f, -3.0f);
            Light pl = sl.AddComponent<Light>();
            pl.type = LightType.Point; pl.range = 16f; pl.intensity = 0.85f; pl.color = new Color(1.0f, 0.90f, 0.76f);
        }

        private void SpawnInitialLoot()
        {
            System.Random rng = new System.Random(1024);
            for (int c = 0; c < ErangelData.Cities.Count; c++)
            {
                CityDef city = ErangelData.Cities[c];
                for (int i = 0; i < 14; i++)
                {
                    float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float r = 6f + (float)(rng.NextDouble() * (city.radius * 0.8f));
                    float x = city.pos.x + Mathf.Cos(a) * r;
                    float z = city.pos.y + Mathf.Sin(a) * r;
                    float y = GetHeight(x, z);
                    if (y < ErangelData.WATER_LEVEL + 0.5f) continue;

                    int roll = rng.Next(100);
                    if (roll < 35)
                    {
                        var w = ErangelData.Weapons[rng.Next(ErangelData.Weapons.Count)];
                        AddLootItem("wpn_" + c + "_" + i, w.name + " (" + w.cnClass + ")", "weapon", w.id, w.magSize, new Vector3(x, y + 0.25f, z), new Color(0.95f, 0.78f, 0.22f), false);
                    }
                    else if (roll < 58)
                    {
                        AddLootItem("med_" + c + "_" + i, "急救包", "med", "medkit", 1, new Vector3(x, y + 0.22f, z), new Color(0.95f, 0.95f, 0.95f), false);
                    }
                    else if (roll < 75)
                    {
                        int lv = rng.Next(1, 4);
                        string kind = rng.Next(2) == 0 ? "helmet" : "vest";
                        AddLootItem("arm_" + c + "_" + i, (kind == "helmet" ? "头盔 Lv." : "防弹衣 Lv.") + lv, "armor", kind + "_" + lv, lv, new Vector3(x, y + 0.22f, z), new Color(0.35f, 0.68f, 0.95f), false);
                    }
                    else if (roll < 90)
                    {
                        int sc = rng.Next(2, 6);
                        AddLootItem("scp_" + c + "_" + i, ErangelData.ScopeNames[sc] + "镜", "scope", sc.ToString(), 1, new Vector3(x, y + 0.22f, z), new Color(0.65f, 0.95f, 0.55f), false);
                    }
                    else
                    {
                        AddLootItem("frg_" + c + "_" + i, "破片手雷", "throw", "0", 2, new Vector3(x, y + 0.22f, z), new Color(0.95f, 0.45f, 0.25f), false);
                    }
                }
            }
        }

        public void AddLootItem(string id, string label, string category, string subKey, int count, Vector3 pos, Color col, bool isBox)
        {
            GameObject vis = null;
            if (isBox)
            {
                vis = ErangelPBRTextures.LoadExactOBJ("Models/Custom/MilitaryCrate", null, ErangelPBRTextures.MatWood);
                if (vis != null) vis.transform.localScale = Vector3.one * 0.65f;
            }
            else if (category == "med")
                vis = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/FirstAidKit", null, 0.55f, ErangelPBRTextures.MakeSolidMat(new Color(0.92f, 0.94f, 0.92f), 0.3f, 0.1f), true);
            else if (category == "armor")
                vis = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Backpack", null, 0.58f, ErangelPBRTextures.MatCamo, true);
            else if (category == "throw")
                vis = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Grenade", null, 0.34f, ErangelPBRTextures.MatWeaponMetal, true);
            else if (category == "weapon")
            {
                vis = new GameObject("LootWpn_" + id);
                var gun = ErangelSoldierAndAI.BuildGunModel(vis.transform, ErangelData.FindWeapon(subKey));
                if (gun != null) gun.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            if (vis == null)
            {
                vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vis.transform.localScale = new Vector3(0.45f, 0.20f, 0.30f);
                Object.Destroy(vis.GetComponent<Collider>());
                vis.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.CreateLitMat(col, 0.4f, 0.1f, col * 0.2f);
            }
            vis.name = "Loot_" + id;
            vis.transform.position = pos;

            GroundLoot.Add(new LootItem
            {
                id = id,
                label = label,
                category = category,
                subKey = subKey,
                count = count,
                worldPos = pos,
                visual = vis,
                isBox = isBox,
                collected = false
            });
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _seagulls.Count; i++)
            {
                if (_seagulls[i] == null) continue;
                float a = t * 0.65f + i * 2.1f;
                float rad = 28f + i * 8f;
                Vector3 p = _seagullCenter + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(t * 2f + i) * 2.5f, Mathf.Sin(a) * rad);
                _seagulls[i].position = p;
                _seagulls[i].rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, Mathf.Sin(t * 7f + i) * 18f);
            }
        }

        private static GameObject MakeBox(Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeLocalBox(Transform parent, Vector3 lpos, Vector3 lscale, Material mat, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent);
            go.transform.localPosition = lpos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = lscale;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
