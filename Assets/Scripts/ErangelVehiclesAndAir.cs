using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public class VehicleEntity
    {
        public string name;
        public GameObject root;
        public float maxSpeed;
        public float fuel;
        public float speed;
        public float yaw;
    }

    public class AirdropEntity
    {
        public GameObject root;
        public GameObject chute;
        public GameObject smoke;
        public bool isSuper;
        public bool landed;
        public bool looted;
    }

    public class ErangelVehiclesAndAir : MonoBehaviour
    {
        public List<VehicleEntity> Vehicles { get; private set; } = new List<VehicleEntity>();
        public List<AirdropEntity> Airdrops { get; private set; } = new List<AirdropEntity>();
        public Transform C130Root { get; private set; }
        public Vector3 PlaneStart { get; private set; }
        public Vector3 PlaneEnd { get; private set; }
        public float PlaneProgress { get; set; }

        private ErangelWorldBuilder _wb;
        private List<Transform> _props = new List<Transform>();
        private float _airdropTimer = 38f;

        public void InitAll(ErangelWorldBuilder wb)
        {
            _wb = wb;
            SpawnVehicles();
            BuildC130Plane();
            ResetPlaneRoute();
        }

        public void ResetPlaneRoute()
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            PlaneStart = new Vector3(-dir.x * 1050f, 1200f, -dir.y * 1050f);
            PlaneEnd = new Vector3(dir.x * 1050f, 1200f, dir.y * 1050f);
            PlaneProgress = 0f;
            if (C130Root != null)
            {
                C130Root.gameObject.SetActive(true);
                C130Root.position = PlaneStart;
                C130Root.LookAt(PlaneEnd);
            }
        }

        private void SpawnVehicles()
        {
            var spots = new (string name, Vector2 pos, float spd, Color col, bool armored)[]
            {
                ("UAZ-469 越野吉普", new Vector2(-82f, -32f), 28f, new Color(0.22f, 0.27f, 0.20f), false),
                ("达西亚 1300 轿车", new Vector2(-118f, -68f), 32f, new Color(0.68f, 0.62f, 0.24f), false),
                ("UAZ-469 越野吉普", new Vector2(62f, 95f), 28f, new Color(0.24f, 0.28f, 0.22f), false),
                ("BRDM-2 重型装甲车", new Vector2(52f, -645f), 25f, new Color(0.24f, 0.28f, 0.23f), true),
                ("沙滩越野车 Buggy", new Vector2(-515f, 315f), 31f, new Color(0.60f, 0.30f, 0.16f), false),
                ("UAZ-469 越野吉普", new Vector2(445f, 365f), 28f, new Color(0.22f, 0.27f, 0.20f), false),
                ("达西亚 1300 轿车", new Vector2(108f, 232f), 32f, new Color(0.20f, 0.38f, 0.58f), false),
                ("UAZ-469 越野吉普", new Vector2(-405f, -108f), 28f, new Color(0.28f, 0.26f, 0.20f), false)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                float y = _wb.GetHeight(spots[i].pos.x, spots[i].pos.y);
                GameObject v;
                if (spots[i].armored)
                {
                    v = new GameObject("Vehicle_Armored_" + i);
                    v.transform.position = new Vector3(spots[i].pos.x, y, spots[i].pos.y);
                    v.transform.rotation = Quaternion.Euler(0f, i * 45f, 0f);
                    var fbx = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/ArmoredVehicle", v.transform, 5.4f, ErangelPBRTextures.MatCamo, true);
                    if (fbx == null) BuildJeepMesh(v.transform, Vector3.zero, 0f, spots[i].col);
                }
                else
                {
                    v = spots[i].name.Contains("达西亚") ? BuildDaciaMesh(null, new Vector3(spots[i].pos.x, y, spots[i].pos.y), i * 45f, spots[i].col) : BuildJeepMesh(null, new Vector3(spots[i].pos.x, y, spots[i].pos.y), i * 45f, spots[i].col);
                    v.name = "Vehicle_" + i;
                }

                Vehicles.Add(new VehicleEntity
                {
                    name = spots[i].name,
                    root = v,
                    maxSpeed = spots[i].spd,
                    fuel = 80f,
                    speed = 0f,
                    yaw = i * 45f
                });
            }
        }

        public static GameObject BuildStaticJeepProp(Transform parent, Vector3 pos, float yaw)
        {
            return BuildJeepMesh(parent, pos, yaw, new Color(0.21f, 0.26f, 0.19f));
        }

        private static GameObject BuildJeepMesh(Transform parent, Vector3 pos, float yaw, Color bodyCol)
        {
            GameObject root = new GameObject("UAZ_469_Jeep");
            if (parent != null) root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Material bodyMat = (bodyCol.g > bodyCol.r && bodyCol.g > bodyCol.b) ? ErangelPBRTextures.MatJeepPaint : ErangelPBRTextures.MakeSolidMat(bodyCol, 0.40f, 0.45f);
            Material canvasMat = ErangelPBRTextures.MakeSolidMat(new Color(0.28f, 0.30f, 0.22f), 0.10f, 0f);
            Material steelMat = ErangelPBRTextures.MakeSolidMat(new Color(0.14f, 0.15f, 0.17f), 0.48f, 0.72f);
            Material tireMat = ErangelPBRTextures.MakeSolidMat(new Color(0.08f, 0.08f, 0.09f), 0.14f, 0.05f);
            Material rimMat = ErangelPBRTextures.MakeSolidMat(new Color(0.46f, 0.48f, 0.50f), 0.62f, 0.78f);
            Material headMat = ErangelPBRTextures.CreateLitMat(new Color(0.96f, 0.92f, 0.76f), 0.8f, 0f, new Color(0.75f, 0.68f, 0.46f));
            Material tailMat = ErangelPBRTextures.CreateLitMat(new Color(0.85f, 0.12f, 0.10f), 0.5f, 0f, new Color(0.55f, 0.06f, 0.05f));

            // Sculpted beveled multi-part UAZ-469 OBJ meshes
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/UAZ469_Body", root.transform, bodyMat);
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/UAZ469_Canvas", root.transform, canvasMat);
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/UAZ469_Metal", root.transform, steelMat);

            // Tinted Windshield & Side Glass Panes
            GameObject ws = new GameObject("WindshieldGlass");
            ws.transform.SetParent(root.transform, false);
            ws.transform.localPosition = new Vector3(0f, 1.47f, 0.76f);
            ws.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            Part(ws.transform, Vector3.zero, new Vector3(1.66f, 0.52f, 0.05f), ErangelPBRTextures.MatGlass);
            for (int s = -1; s <= 1; s += 2)
                Part(root.transform, new Vector3(s * 0.85f, 1.48f, -0.52f), new Vector3(0.04f, 0.50f, 2.30f), ErangelPBRTextures.MatGlass);

            // Interior cabin seats & dashboard visible through windshield
            Material seatMat = ErangelPBRTextures.MakeSolidMat(new Color(0.16f, 0.14f, 0.12f), 0.18f, 0f);
            Part(root.transform, new Vector3(-0.44f, 1.18f, 0.10f), new Vector3(0.52f, 0.54f, 0.45f), seatMat);
            Part(root.transform, new Vector3( 0.44f, 1.18f, 0.10f), new Vector3(0.52f, 0.54f, 0.45f), seatMat);
            Part(root.transform, new Vector3( 0.00f, 1.18f, -0.78f), new Vector3(1.42f, 0.52f, 0.45f), seatMat);
            Part(root.transform, new Vector3( 0.00f, 1.24f, 0.65f), new Vector3(1.54f, 0.26f, 0.28f), steelMat);

            // Round Headlights & Taillights
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject hl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                hl.transform.SetParent(root.transform, false);
                hl.transform.localPosition = new Vector3(s * 0.62f, 0.96f, 2.11f);
                hl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                hl.transform.localScale = new Vector3(0.22f, 0.04f, 0.22f);
                Object.Destroy(hl.GetComponent<Collider>());
                hl.GetComponent<Renderer>().sharedMaterial = headMat;
                Part(root.transform, new Vector3(s * 0.76f, 0.92f, -1.90f), new Vector3(0.20f, 0.14f, 0.06f), tailMat);
            }

            // Sculpted Grooved Off-Road Tires + Concave Metallic Rims (4 drive + 1 rear spare)
            float wx = 0.93f, wz = 1.38f;
            SpawnOBJWheel(root.transform, new Vector3(-wx, 0.44f, wz), Quaternion.identity, tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(wx, 0.44f, wz), Quaternion.Euler(0f, 180f, 0f), tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(-wx, 0.44f, -wz), Quaternion.identity, tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(wx, 0.44f, -wz), Quaternion.Euler(0f, 180f, 0f), tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(0f, 1.06f, -2.02f), Quaternion.Euler(0f, 90f, 0f), tireMat, rimMat);

            return root;
        }

        private static void SpawnOBJWheel(Transform parent, Vector3 lpos, Quaternion lrot, Material tireMat, Material rimMat)
        {
            GameObject w = new GameObject("SculptedWheel");
            w.transform.SetParent(parent, false);
            w.transform.localPosition = lpos;
            w.transform.localRotation = lrot;
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/UAZ469_WheelTire", w.transform, tireMat);
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/UAZ469_WheelRim", w.transform, rimMat);
        }

        private static GameObject BuildDaciaMesh(Transform parent, Vector3 pos, float yaw, Color bodyCol)
        {
            GameObject root = new GameObject("Dacia_1300");
            if (parent != null) root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Material bodyMat = ErangelPBRTextures.MakeSolidMat(bodyCol, 0.52f, 0.35f);
            Material tireMat = ErangelPBRTextures.MakeSolidMat(new Color(0.08f, 0.08f, 0.09f), 0.14f, 0.05f);
            Material rimMat = ErangelPBRTextures.MakeSolidMat(new Color(0.56f, 0.58f, 0.60f), 0.68f, 0.80f);
            ErangelPBRTextures.LoadExactOBJ("Models/Custom/Dacia_Body", root.transform, bodyMat);
            float wx = 0.88f, wz = 1.32f;
            SpawnOBJWheel(root.transform, new Vector3(-wx, 0.38f, wz), Quaternion.identity, tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(wx, 0.38f, wz), Quaternion.Euler(0f, 180f, 0f), tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(-wx, 0.38f, -wz), Quaternion.identity, tireMat, rimMat);
            SpawnOBJWheel(root.transform, new Vector3(wx, 0.38f, -wz), Quaternion.Euler(0f, 180f, 0f), tireMat, rimMat);
            return root;
        }

        private void BuildC130Plane()
        {
            GameObject p = new GameObject("C130_Transport");
            C130Root = p.transform;
            Material hull = ErangelPBRTextures.MakeSolidMat(new Color(0.28f, 0.34f, 0.30f), 0.30f, 0.45f);
            Material dark = ErangelPBRTextures.MakeSolidMat(new Color(0.14f, 0.16f, 0.18f), 0.2f, 0.2f);
            Material strobe = ErangelPBRTextures.CreateLitMat(Color.red, 0.5f, 0f, Color.red);

            GameObject c130Mesh = ErangelPBRTextures.LoadExactOBJ("Models/Custom/C130_Hercules", C130Root, hull);
            if (c130Mesh == null) Part(C130Root, Vector3.zero, new Vector3(4.6f, 4.4f, 28f), hull);
            Part(C130Root, new Vector3(0f, 9.2f, -12.6f), new Vector3(0.6f, 0.6f, 0.6f), strobe);

            float[] px = new float[] { -11.5f, -5.8f, 5.8f, 11.5f };
            for (int i = 0; i < px.Length; i++)
            {
                GameObject prop = Part(C130Root, new Vector3(px[i], 1.1f, 4.4f), new Vector3(3.4f, 0.28f, 0.16f), dark);
                _props.Add(prop.transform);
            }
        }

        public void SpawnAirdrop(Vector3 dropPos, bool isSuper)
        {
            GameObject root = new GameObject(isSuper ? "SuperAirdrop" : "Airdrop");
            root.transform.position = new Vector3(dropPos.x, 190f, dropPos.z);

            GameObject crate = ErangelPBRTextures.LoadExactOBJ("Models/Custom/AirdropCrate", root.transform, isSuper ? ErangelPBRTextures.MatAirdropGold : ErangelPBRTextures.MatAirdropRed);
            if (crate == null) { crate = GameObject.CreatePrimitive(PrimitiveType.Cube); crate.transform.SetParent(root.transform, false); crate.transform.localScale = new Vector3(2.1f, 1.8f, 2.1f); crate.GetComponent<Renderer>().sharedMaterial = isSuper ? ErangelPBRTextures.MatAirdropGold : ErangelPBRTextures.MatAirdropRed; }

            GameObject chute = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Parachute", root.transform, 7.2f,
                ErangelPBRTextures.MakeSolidMat(isSuper ? new Color(0.85f, 0.68f, 0.18f) : new Color(0.22f, 0.55f, 0.24f)), true);
            if (chute == null)
            {
                chute = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                chute.transform.SetParent(root.transform, false);
                chute.transform.localScale = new Vector3(6.2f, 2.4f, 6.2f);
                Object.Destroy(chute.GetComponent<Collider>());
                chute.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MakeSolidMat(new Color(0.22f, 0.55f, 0.24f));
            }
            chute.transform.localPosition = new Vector3(0f, 4.2f, 0f);

            GameObject smoke = ErangelVFXSystem.CreateAirdropSmokeBeacon(root.transform, isSuper);

            Airdrops.Add(new AirdropEntity
            {
                root = root,
                chute = chute,
                smoke = smoke,
                isSuper = isSuper,
                landed = false,
                looted = false
            });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _props.Count; i++)
                if (_props[i] != null) _props[i].Rotate(0f, 0f, 1200f * dt);

            _airdropTimer -= dt;
            if (_airdropTimer <= 0f && Airdrops.Count < 4 && _wb != null)
            {
                _airdropTimer = 65f;
                Vector3 dp = new Vector3(Random.Range(-220f, 220f), 0f, Random.Range(-220f, 220f));
                SpawnAirdrop(dp, Airdrops.Count % 2 == 1);
            }

            for (int i = 0; i < Airdrops.Count; i++)
            {
                var ad = Airdrops[i];
                if (ad.root == null || ad.landed) continue;
                Vector3 p = ad.root.transform.position;
                float gh = _wb.GetHeight(p.x, p.z) + 0.9f;
                if (p.y > gh)
                {
                    p.y = Mathf.Max(gh, p.y - 16f * dt);
                    ad.root.transform.position = p;
                }
                else
                {
                    ad.landed = true;
                    if (ad.chute != null) ad.chute.SetActive(false);
                    if (ad.smoke != null) ad.smoke.SetActive(true);
                    string wId = ad.isSuper ? "awm" : "groza";
                    var w = ErangelData.FindWeapon(wId);
                    string tag = ad.isSuper ? "[超级空投] " : "[空投] ";
                    _wb.AddLootItem("ad_w_" + i, tag + w.name, "weapon", w.id, w.magSize, p + new Vector3(2.2f, 0.25f, 0.6f), new Color(1f, 0.85f, 0.2f), true);
                    _wb.AddLootItem("ad_h_" + i, tag + "三级头盔 Lv.3", "armor", "helmet_3", 3, p + new Vector3(-2.2f, 0.25f, 0.6f), new Color(0.35f, 0.72f, 1f), true);
                    _wb.AddLootItem("ad_v_" + i, tag + "三级防弹衣 Lv.3", "armor", "vest_3", 3, p + new Vector3(0.4f, 0.25f, 2.2f), new Color(0.35f, 0.72f, 1f), true);
                    _wb.AddLootItem("ad_m_" + i, tag + "医疗急救包", "med", "medkit", 3, p + new Vector3(-0.4f, 0.25f, -2.2f), new Color(0.95f, 0.3f, 0.3f), true);
                }
            }
        }

        private static GameObject Part(Transform parent, Vector3 lpos, Vector3 lscale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lpos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = lscale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
