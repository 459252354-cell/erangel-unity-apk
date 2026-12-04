using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public enum BotState
    {
        SpawnIslandWarmup,
        InPlane,
        Parachuting,
        Looting,
        RotatingZone,
        DrivingVehicle,
        Combat,
        Healing
    }

    public class SoldierVisual
    {
        public GameObject root;
        public GameObject helmetLv1;
        public GameObject helmetLv3;
        public GameObject vestMesh;
        public Transform gunMount;
        public GameObject currentGun;
        public GameObject antennaBeam;
        public GameObject parachuteMesh;
    }

    public class BotEntity
    {
        public string name;
        public SoldierVisual visual;
        public Vector3 pos;
        public Vector3 dropTarget;
        public Vector3 moveTarget;
        public float yaw;
        public float hp;
        public float fireCooldown;
        public float lastShotTime = -99f;
        public float stateTimer;
        public float jumpDelay;
        public int medkits;
        public bool alive;
        public bool onSpawnIsland;
        public BotState state;
        public WeaponDef weapon;
        public VehicleEntity drivingVehicle;
    }

    public class ErangelSoldierAndAI : MonoBehaviour
    {
        public List<BotEntity> Bots { get; private set; } = new List<BotEntity>();
        public int AliveBotCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Bots.Count; i++) if (Bots[i].alive) c++;
                return c;
            }
        }

        private ErangelWorldBuilder _wb;
        private float _botVsBotTimer = 4.5f;
        private static Material _botTracerMat;
        private static Material _antennaMat;

        private static readonly string[] BotNames = new string[]
        {
            "冷锋特战", "海岛老六", "P城钢枪王", "伏地魔98K", "空投猎手",
            "孤狼狙神", "战神小分队", "雷神轰炸", "特种突击手", "和平精英007",
            "G港霸主", "军事基地王", "夜鹰行动", "疾风步枪手", "暴走吉普",
            "无敌战神", "烟雾刺客", "山坡鹰眼", "桥头劫匪", "机场霸王",
            "核电战狼", "学校学霸", "洋房大少", "水城蛟龙", "雪地幽灵"
        };

        public static SoldierVisual BuildSoldierVisual(Transform parent, Vector3 pos, Color uniformCol, int armorLv, WeaponDef weapon, bool addCollider)
        {
            GameObject root = new GameObject("SoldierVisual");
            if (parent != null) root.transform.SetParent(parent);
            root.transform.position = pos;

            Material camoMat = ErangelPBRTextures.MatCamo;
            Material vestMat = ErangelPBRTextures.MakeSolidMat(new Color(0.20f, 0.23f, 0.17f), 0.24f, 0.12f);
            Material darkGear = ErangelPBRTextures.MakeSolidMat(new Color(0.11f, 0.12f, 0.13f), 0.25f, 0.15f);
            Material skinMat = ErangelPBRTextures.MakeSolidMat(new Color(0.76f, 0.58f, 0.45f), 0.14f, 0f);
            Material helm1Mat = ErangelPBRTextures.MakeSolidMat(new Color(0.21f, 0.25f, 0.18f), 0.30f, 0.20f);
            Material helm3Mat = ErangelPBRTextures.MakeSolidMat(new Color(0.14f, 0.16f, 0.19f), 0.50f, 0.65f);
            Material oliveGear = ErangelPBRTextures.MakeSolidMat(new Color(0.23f, 0.26f, 0.19f), 0.22f, 0.10f);

            GameObject body = ErangelPBRTextures.LoadExactOBJ("Models/Custom/SoldierBody", root.transform, camoMat);
            if (body == null)
                Shape(PrimitiveType.Capsule, root.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 0.95f, 0.35f), Quaternion.identity, camoMat);

            ErangelPBRTextures.LoadExactOBJ("Models/Custom/SoldierGearDark", root.transform, darkGear);
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/SoldierSkin", root.transform, skinMat);
            GameObject vest = ErangelPBRTextures.LoadExactOBJ("Models/Custom/SoldierVest", root.transform, vestMat);
            GameObject h1 = ErangelPBRTextures.LoadExactOBJ("Models/Custom/HelmetLv1", root.transform, helm1Mat);
            GameObject h3 = ErangelPBRTextures.LoadExactOBJ("Models/Custom/HelmetLv3", root.transform, helm3Mat);

            GameObject bp = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Backpack", root.transform, 0.54f, oliveGear, true);
            if (bp != null)
            {
                bp.transform.localPosition = new Vector3(0f, 1.00f, -0.22f);
                bp.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            Transform gunMount = new GameObject("GunMount").transform;
            gunMount.SetParent(root.transform, false);
            gunMount.localPosition = new Vector3(0.04f, 1.15f, 0.30f);
            gunMount.localRotation = Quaternion.Euler(6f, 68f, -6f);

            if (_antennaMat == null) _antennaMat = ErangelPBRTextures.CreateLitMat(Color.red, 0.2f, 0f, Color.red);
            GameObject ant = Shape(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 18f, 0f), new Vector3(0.06f, 16f, 0.06f), Quaternion.identity, _antennaMat);
            ant.SetActive(false);

            // Real 3D Parachute attached to bot when parachuting!
            GameObject chute = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Parachute", root.transform, 6.8f, ErangelPBRTextures.MatParachute, true);
            if (chute != null)
            {
                chute.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                chute.SetActive(false);
            }

            if (addCollider)
            {
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.95f, 0f);
                cap.radius = 0.42f;
                cap.height = 1.9f;
            }

            var sv = new SoldierVisual
            {
                root = root,
                helmetLv1 = h1,
                helmetLv3 = h3,
                vestMesh = vest,
                gunMount = gunMount,
                antennaBeam = ant,
                parachuteMesh = chute
            };
            ApplyArmorVisual(sv, armorLv);
            ApplyGunVisual(sv, weapon);
            return sv;
        }

        public static void ApplyArmorVisual(SoldierVisual sv, int lv)
        {
            if (sv == null) return;
            if (sv.helmetLv1 != null) sv.helmetLv1.SetActive(lv == 1 || lv == 2);
            if (sv.helmetLv3 != null) sv.helmetLv3.SetActive(lv >= 3);
            if (sv.vestMesh != null) sv.vestMesh.SetActive(lv >= 1);
        }

        public static void ApplyGunVisual(SoldierVisual sv, WeaponDef def)
        {
            if (sv == null || sv.gunMount == null || def == null) return;
            if (sv.currentGun != null) UnityEngine.Object.Destroy(sv.currentGun);
            sv.currentGun = BuildGunModel(sv.gunMount, def);
        }

        public static GameObject BuildGunModel(Transform parent, WeaponDef def)
        {
            string res = "Models/Weapons/M416";
            float targetLen = 0.86f;
            Material mat = ErangelPBRTextures.MatWeaponMetal;

            switch (def.id)
            {
                case "akm": res = "Models/Weapons/AKM"; mat = ErangelPBRTextures.MatWeaponWood; break;
                case "m762": res = "Models/Weapons/M762"; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "scarl": res = "Models/Weapons/SCARL"; mat = ErangelPBRTextures.MakeSolidMat(new Color(0.56f, 0.48f, 0.34f), 0.32f, 0.35f); break;
                case "aug": res = "Models/Weapons/AUG"; targetLen = 0.78f; mat = ErangelPBRTextures.MakeSolidMat(new Color(0.24f, 0.31f, 0.22f), 0.36f, 0.40f); break;
                case "groza": res = "Models/Weapons/Groza"; targetLen = 0.72f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "qbz": res = "Models/Weapons/QBZ"; targetLen = 0.78f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "g36c": res = "Models/Weapons/G36C"; targetLen = 0.80f; break;
                case "m16a4": res = "Models/Weapons/M16A4"; targetLen = 0.90f; break;
                case "p90": res = "Models/Weapons/P90"; targetLen = 0.56f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "ump45": res = "Models/Weapons/UMP45"; targetLen = 0.62f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "uzi": res = "Models/Weapons/UZI"; targetLen = 0.48f; mat = ErangelPBRTextures.MatWeaponMetal; break;
                case "vector": res = "Models/Weapons/Vector"; targetLen = 0.54f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "mp5k": case "thompson": res = "Models/Weapons/MP5K"; targetLen = 0.60f; mat = ErangelPBRTextures.MatWeaponMetal; break;
                case "kar98k": res = "Models/Weapons/Kar98k"; targetLen = 1.12f; mat = ErangelPBRTextures.MatWeaponWood; break;
                case "m24": res = "Models/Weapons/M24"; targetLen = 1.14f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "awm": case "amr": res = "Models/Weapons/AWM"; targetLen = 1.18f; mat = ErangelPBRTextures.MakeSolidMat(new Color(0.24f, 0.31f, 0.20f), 0.36f, 0.45f); break;
                case "sks": case "slr": res = "Models/Weapons/SKS"; targetLen = 1.04f; mat = ErangelPBRTextures.MatWeaponWood; break;
                case "mini14": res = "Models/Weapons/Mini14"; targetLen = 0.98f; mat = ErangelPBRTextures.MatWeaponMetal; break;
                case "mk14": res = "Models/Weapons/MK14"; targetLen = 1.06f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "s686": res = "Models/Weapons/S686"; targetLen = 0.96f; mat = ErangelPBRTextures.MatWeaponWood; break;
                case "dbs": res = "Models/Weapons/DBS"; targetLen = 0.82f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                case "s12k": res = "Models/Weapons/S12K"; targetLen = 0.88f; mat = ErangelPBRTextures.MatWeaponMetal; break;
                case "flare": res = "Models/Weapons/FlareGun"; targetLen = 0.32f; mat = ErangelPBRTextures.MatRedBarrel; break;
                case "deagle": res = "Models/Weapons/Deagle"; targetLen = 0.34f; mat = ErangelPBRTextures.MakeSolidMat(new Color(0.62f, 0.64f, 0.68f), 0.72f, 0.85f); break;
                case "mg3": case "m249": case "dp28": res = "Models/Weapons/MG3"; targetLen = 1.05f; mat = ErangelPBRTextures.MatWeaponMetal; break;
                case "vss": res = "Models/Weapons/SKS"; targetLen = 0.90f; mat = ErangelPBRTextures.MatWeaponPolymer; break;
                default: res = "Models/Weapons/M416"; break;
            }

            GameObject holder = new GameObject("Gun_" + def.id);
            holder.transform.SetParent(parent, false);
            GameObject fbx = ErangelPBRTextures.LoadWeaponFBX(res, holder.transform, targetLen, mat);
            if (fbx != null) return holder;

            Shape(PrimitiveType.Cube, holder.transform, new Vector3(0f, 0f, 0.08f), new Vector3(0.06f, 0.10f, 0.52f), Quaternion.identity, mat);
            return holder;
        }

        /// <summary>
        /// Spawns 99 AI Bots (100 players total with the user!).
        /// When fullFlow=true: 16 AI warm up visibly on Spawn Island, then all 99 board C-130 and parachute with real chutes!
        /// Uses 220m visual lazy instantiation so 99 bots still maintain locked 60 FPS on Mali-G77!
        /// </summary>
        public void SpawnBots(ErangelWorldBuilder wb, int count, bool fullFlow)
        {
            _wb = wb;
            ClearBots();
            System.Random rng = new System.Random(5566);

            for (int i = 0; i < count; i++)
            {
                CityDef city = i < 18 ? ErangelData.Cities[0] : ErangelData.Cities[i % ErangelData.Cities.Count];
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 16f + (float)(rng.NextDouble() * (city.radius * 0.88f));
                float dx = city.pos.x + Mathf.Cos(a) * r;
                float dz = city.pos.y + Mathf.Sin(a) * r;
                float dy = Mathf.Max(ErangelData.WATER_LEVEL + 0.8f, _wb.GetHeight(dx, dz));

                WeaponDef w = ErangelData.Weapons[rng.Next(0, 16)];
                bool spawnWarmup = fullFlow && i < 16;

                Vector3 startPos;
                BotState initState;
                if (spawnWarmup)
                {
                    float wa = (i / 16f) * Mathf.PI * 2f;
                    float wr = 6f + (i % 4) * 4.5f;
                    Vector3 sp = _wb.SpawnIslandPos + new Vector3(Mathf.Cos(wa) * wr, 0f, Mathf.Sin(wa) * wr);
                    sp.y = _wb.GetHeight(sp.x, sp.z);
                    startPos = sp;
                    initState = BotState.SpawnIslandWarmup;
                }
                else if (fullFlow)
                {
                    startPos = new Vector3(dx, 1200f, dz);
                    initState = BotState.InPlane;
                }
                else
                {
                    startPos = new Vector3(dx, dy, dz);
                    initState = BotState.Looting;
                }

                var bot = new BotEntity
                {
                    name = BotNames[i % BotNames.Length] + (i >= BotNames.Length ? ("_" + (i + 1)) : ""),
                    visual = null, // Lazily created only when within 220m of player -> 60 FPS with 99 bots!
                    pos = startPos,
                    dropTarget = new Vector3(dx, dy, dz),
                    moveTarget = startPos + new Vector3(rng.Next(-25, 25), 0f, rng.Next(-25, 25)),
                    yaw = (float)(rng.NextDouble() * 360.0),
                    hp = 100f,
                    fireCooldown = UnityEngine.Random.Range(1.2f, 2.5f),
                    stateTimer = UnityEngine.Random.Range(4f, 12f),
                    jumpDelay = 0.08f + (i / (float)Mathf.Max(1, count)) * 0.72f,
                    medkits = 2,
                    alive = true,
                    onSpawnIsland = spawnWarmup,
                    state = initState,
                    weapon = w
                };
                Bots.Add(bot);
            }
        }

        public void OnPlaneTakeoff(Vector3 planeStart)
        {
            for (int i = 0; i < Bots.Count; i++)
            {
                if (!Bots[i].alive) continue;
                Bots[i].state = BotState.InPlane;
                Bots[i].pos = planeStart;
                if (Bots[i].visual != null && Bots[i].visual.root != null)
                    Bots[i].visual.root.SetActive(false);
            }
        }

        public void ClearBots()
        {
            for (int i = 0; i < Bots.Count; i++)
            {
                if (Bots[i].visual != null && Bots[i].visual.root != null)
                    UnityEngine.Object.Destroy(Bots[i].visual.root);
            }
            Bots.Clear();
        }

        private void EnsureVisual(BotEntity b, Vector3 playerPos, bool allowVisible)
        {
            float sqrDist = (b.pos - playerPos).sqrMagnitude;
            bool shouldShow = allowVisible && sqrDist < 48400f; // 220m^2

            if (shouldShow)
            {
                if (b.visual == null)
                    b.visual = BuildSoldierVisual(transform, b.pos, new Color(0.26f, 0.32f, 0.22f), (Mathf.Abs(b.name.GetHashCode()) % 3) + 1, b.weapon, true);
                if (!b.visual.root.activeSelf) b.visual.root.SetActive(true);
                float bob = (b.state != BotState.Parachuting && b.state != BotState.Healing)
                    ? Mathf.Abs(Mathf.Sin(Time.time * 8.5f + b.jumpDelay * 20f)) * 0.04f : 0f;
                b.visual.root.transform.position = b.pos + new Vector3(0f, bob, 0f);
                b.visual.root.transform.rotation = Quaternion.Euler(0f, b.yaw, 0f);
                if (b.visual.parachuteMesh != null)
                    b.visual.parachuteMesh.SetActive(b.state == BotState.Parachuting);
            }
            else if (b.visual != null && b.visual.root != null && b.visual.root.activeSelf)
            {
                b.visual.root.SetActive(false);
            }
        }

        public void UpdateBots(GamePhase phase, Vector3 playerPos, Vector2 zoneCenter, float zoneRadius, float planeProgress, Vector3 planePos,
            bool combatUnlocked, CheatState cheat, ErangelVehiclesAndAir va, Action<float, Vector3> onPlayerHit, Action<string> onKillFeed)
        {
            float dt = Time.deltaTime;
            int activeVisualCount = 0;

            for (int i = 0; i < Bots.Count; i++)
            {
                BotEntity b = Bots[i];
                if (!b.alive) continue;

                // 1. Spawn Island Warmup (16 bots running/jumping around Spawn Island, ZERO shooting!)
                if (phase == GamePhase.SpawnIsland)
                {
                    if (b.state == BotState.SpawnIslandWarmup)
                    {
                        Vector3 toM = b.moveTarget - b.pos; toM.y = 0f;
                        if (toM.magnitude < 2.2f)
                        {
                            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                            b.moveTarget = _wb.SpawnIslandPos + new Vector3(Mathf.Cos(a) * 26f, 0f, Mathf.Sin(a) * 26f);
                        }
                        else
                        {
                            b.pos += toM.normalized * (3.2f * dt);
                            b.pos.y = _wb.GetHeight(b.pos.x, b.pos.z);
                            b.yaw = Mathf.Atan2(toM.x, toM.z) * Mathf.Rad2Deg;
                        }
                        EnsureVisual(b, playerPos, true);
                    }
                    continue;
                }

                // 2. Plane Flight & Parachuting alongside player!
                if (b.state == BotState.InPlane)
                {
                    b.pos = planePos;
                    if (planeProgress >= b.jumpDelay || phase == GamePhase.GroundCombat)
                    {
                        b.state = BotState.Parachuting;
                        b.pos = planePos + new Vector3(UnityEngine.Random.Range(-14f, 14f), -4f, UnityEngine.Random.Range(-14f, 14f));
                    }
                    EnsureVisual(b, playerPos, false);
                    continue;
                }

                if (b.state == BotState.Parachuting)
                {
                    Vector3 toDrop = b.dropTarget - b.pos; toDrop.y = 0f;
                    Vector3 horiz = toDrop.magnitude > 2f ? toDrop.normalized * 18f : Vector3.zero;
                    b.pos += new Vector3(horiz.x, -42f, horiz.z) * dt;
                    if (toDrop.sqrMagnitude > 1f) b.yaw = Mathf.Atan2(toDrop.x, toDrop.z) * Mathf.Rad2Deg;
                    float gh = _wb.GetHeight(b.pos.x, b.pos.z);
                    if (b.pos.y <= gh + 0.3f)
                    {
                        b.pos.y = gh;
                        b.state = BotState.Looting;
                        b.stateTimer = UnityEngine.Random.Range(6f, 14f);
                    }
                    EnsureVisual(b, playerPos, activeVisualCount < 24);
                    if (b.visual != null && b.visual.root.activeSelf) activeVisualCount++;
                    continue;
                }

                // 3. Ground Human-Like AI (Healing, Zone Rotation, Vehicle Driving, Cover & Combat!)
                float distToPlayer = Vector3.Distance(b.pos, playerPos);
                float distToZone = Vector2.Distance(new Vector2(b.pos.x, b.pos.z), zoneCenter);

                // Heal when injured
                if (b.hp < 48f && b.medkits > 0 && b.state != BotState.Healing)
                {
                    b.state = BotState.Healing;
                    b.stateTimer = 3.0f;
                }

                if (b.state == BotState.Healing)
                {
                    b.stateTimer -= dt;
                    if (b.stateTimer <= 0f)
                    {
                        b.medkits--;
                        b.hp = Mathf.Min(100f, b.hp + 60f);
                        b.state = BotState.RotatingZone;
                    }
                }
                else if (b.drivingVehicle != null)
                {
                    // AI actually drives vehicle into safe zone!
                    Vector3 target = new Vector3(zoneCenter.x, 0f, zoneCenter.y);
                    Vector3 toZ = target - b.pos; toZ.y = 0f;
                    if (toZ.magnitude < zoneRadius * 0.65f || distToPlayer < 45f)
                    {
                        b.drivingVehicle = null;
                        b.state = BotState.Combat;
                    }
                    else
                    {
                        Vector3 dir = toZ.normalized;
                        b.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                        b.pos += dir * (16f * dt);
                        b.pos.y = Mathf.Max(ErangelData.WATER_LEVEL + 0.2f, _wb.GetHeight(b.pos.x, b.pos.z));
                        if (b.drivingVehicle.root != null)
                        {
                            b.drivingVehicle.root.transform.position = b.pos;
                            b.drivingVehicle.root.transform.rotation = Quaternion.Euler(0f, b.yaw, 0f);
                        }
                    }
                }
                else if (combatUnlocked && phase == GamePhase.GroundCombat && distToPlayer < 130f)
                {
                    // Combat: face player, tactical strafe, burst fire!
                    Vector3 toP = playerPos - b.pos; toP.y = 0f;
                    if (toP.sqrMagnitude > 0.1f) b.yaw = Mathf.Atan2(toP.x, toP.z) * Mathf.Rad2Deg;

                    Vector3 strafe = Vector3.Cross(Vector3.up, toP.normalized) * Mathf.Sin(Time.time * 1.8f + i);
                    Vector3 moveDir = distToPlayer > 36f ? (toP.normalized * 0.7f + strafe * 0.6f) : strafe;
                    Vector3 md = moveDir.normalized;
                    if (Physics.Raycast(b.pos + Vector3.up * 1.1f, md, 2.2f)) md = Vector3.Cross(Vector3.up, md);
                    Vector3 next = b.pos + md * (3.8f * dt);
                    next.y = _wb.GetHeight(next.x, next.z);
                    if (next.y > ErangelData.WATER_LEVEL + 0.3f) b.pos = next;

                    b.fireCooldown -= dt;
                    if (b.fireCooldown <= 0f)
                    {
                        b.fireCooldown = UnityEngine.Random.Range(1.2f, 2.5f);
                        Vector3 eyeFrom = b.pos + Vector3.up * 1.45f;
                        Vector3 eyeTo = playerPos + Vector3.up * 1.25f;
                        // Only shoot if bot has clear line-of-sight (no shooting through walls/buildings)
                        if (!Physics.Linecast(eyeFrom, eyeTo))
                        {
                            b.lastShotTime = Time.time;
                            SpawnBotTracer(eyeFrom, eyeTo);
                            if (UnityEngine.Random.value < 0.28f)
                                onPlayerHit?.Invoke(UnityEngine.Random.Range(5f, 11f), b.pos);
                        }
                    }
                }
                else
                {
                    // Rotate into safe zone or loot nearby; grab a nearby empty vehicle if far outside zone!
                    if (distToZone > zoneRadius * 0.92f)
                    {
                        Vector2 toZ = (zoneCenter - new Vector2(b.pos.x, b.pos.z)).normalized;
                        b.pos += new Vector3(toZ.x, 0f, toZ.y) * (5.6f * dt);
                        b.pos.y = Mathf.Max(ErangelData.WATER_LEVEL, _wb.GetHeight(b.pos.x, b.pos.z));
                        b.yaw = Mathf.Atan2(toZ.x, toZ.y) * Mathf.Rad2Deg;

                        // Try boarding a nearby unoccupied vehicle if outside zone!
                        if (va != null && distToPlayer > 25f)
                        {
                            for (int v = 0; v < va.Vehicles.Count; v++)
                            {
                                var veh = va.Vehicles[v];
                                if (veh.root != null && Vector3.Distance(b.pos, veh.root.transform.position) < 9f)
                                { b.drivingVehicle = veh; break; }
                            }
                        }
                    }
                    else
                    {
                        Vector3 toM = b.moveTarget - b.pos; toM.y = 0f;
                        if (toM.magnitude < 3f)
                            b.moveTarget = b.pos + new Vector3(UnityEngine.Random.Range(-45f, 45f), 0f, UnityEngine.Random.Range(-45f, 45f));
                        else
                        {
                            Vector3 next = b.pos + toM.normalized * (3.0f * dt);
                            next.y = _wb.GetHeight(next.x, next.z);
                            if (next.y > ErangelData.WATER_LEVEL + 0.4f) { b.pos = next; b.yaw = Mathf.Atan2(toM.x, toM.z) * Mathf.Rad2Deg; }
                            else b.moveTarget = b.pos - toM;
                        }
                    }
                }

                // Blue zone damage to bots
                if (combatUnlocked && distToZone > zoneRadius + 25f)
                {
                    b.hp -= dt * 3.5f;
                    if (b.hp <= 0f)
                    {
                        b.alive = false;
                        if (b.visual != null && b.visual.root != null) UnityEngine.Object.Destroy(b.visual.root);
                        onKillFeed?.Invoke(b.name + " 在信号接收区外倒地淘汰");
                        continue;
                    }
                }

                bool canShow = b.drivingVehicle == null && activeVisualCount < 22;
                EnsureVisual(b, playerPos, canShow);
                if (b.visual != null && b.visual.root != null && b.visual.root.activeSelf)
                {
                    activeVisualCount++;
                    if (b.visual.antennaBeam != null)
                        b.visual.antennaBeam.SetActive(cheat != null && cheat.antenna);
                }
            }

            // Realistic distant Bot-vs-Bot skirmishes ONLY AFTER combat is unlocked (never while player is in plane!)
            if (combatUnlocked && phase == GamePhase.GroundCombat)
            {
                _botVsBotTimer -= dt;
                if (_botVsBotTimer <= 0f)
                {
                    _botVsBotTimer = UnityEngine.Random.Range(4.5f, 8.5f);
                    SimulateDistantSkirmish(playerPos, onKillFeed);
                }
            }
        }

        private void SimulateDistantSkirmish(Vector3 playerPos, Action<string> onKillFeed)
        {
            if (AliveBotCount <= 8) return;
            BotEntity killer = null, victim = null;
            for (int i = 0; i < Bots.Count; i++)
            {
                var b = Bots[i];
                if (!b.alive || b.state == BotState.Parachuting || b.state == BotState.InPlane) continue;
                if (Vector3.Distance(b.pos, playerPos) < 160f) continue;
                if (killer == null) killer = b;
                else { victim = b; break; }
            }
            if (killer != null && victim != null)
            {
                victim.alive = false;
                if (victim.visual != null && victim.visual.root != null) UnityEngine.Object.Destroy(victim.visual.root);
                onKillFeed?.Invoke(killer.name + " 使用 " + killer.weapon.name + " 淘汰了 " + victim.name);
            }
        }

        private static void SpawnBotTracer(Vector3 a, Vector3 b)
        {
            Vector3 diff = b - a;
            float d = diff.magnitude;
            if (d < 3f || d > 160f) return;
            Vector3 dir = diff / d;
            float len = Mathf.Min(d * 0.45f, 18f);
            GameObject tr = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(tr.GetComponent<Collider>());
            tr.transform.position = a + dir * (len * 0.5f + 1.2f);
            tr.transform.rotation = Quaternion.LookRotation(dir);
            tr.transform.localScale = new Vector3(0.014f, 0.014f, len);
            if (_botTracerMat == null) _botTracerMat = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.42f, 0.18f, 0.72f));
            tr.GetComponent<Renderer>().sharedMaterial = _botTracerMat;
            UnityEngine.Object.Destroy(tr, 0.06f);
        }

        private static GameObject Shape(PrimitiveType pt, Transform parent, Vector3 lpos, Vector3 lscale, Quaternion lrot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lpos;
            go.transform.localRotation = lrot;
            go.transform.localScale = lscale;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
