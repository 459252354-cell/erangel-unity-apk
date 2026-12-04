using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public static class ErangelPBRTextures
    {
        public static Material MatTerrain;
        public static Material MatRoad;
        public static Material MatBrick;
        public static Material MatConcrete;
        public static Material MatPlaster;
        public static Material MatRoofMetal;
        public static Material MatRoofTile;
        public static Material MatWood;
        public static Material MatWater;
        public static Material MatGlass;
        public static Material MatFoliage;
        public static Material MatBark;
        public static Material MatRock;
        public static Material MatSand;
        public static Material MatCamo;
        public static Material MatWeaponMetal;
        public static Material MatWeaponPolymer;
        public static Material MatWeaponWood;
        public static Material MatContainerGreen;
        public static Material MatJeepPaint;
        public static Material MatParachute;
        public static Material MatRedBarrel;
        public static Material MatAirdropRed;
        public static Material MatAirdropGold;
        public static Material MatBlueZone;
        public static Material MatSmoke;
        public static Material MatSkybox;

        private static Shader _litShader;
        private static Shader _transShader;
        private static Shader _skyShader;
        private static Dictionary<int, Material> _solidCache = new Dictionary<int, Material>();
        private static bool _inited = false;

        public static void InitAll()
        {
            if (_inited) return;
            _inited = true;

            _litShader = Resources.Load<Shader>("Shaders/ErangelLit");
            if (_litShader == null) _litShader = Shader.Find("Erangel/Lit");
            if (_litShader == null) _litShader = Shader.Find("Mobile/Diffuse");

            _transShader = Resources.Load<Shader>("Shaders/ErangelTransparent");
            if (_transShader == null) _transShader = Shader.Find("Erangel/Transparent");
            if (_transShader == null) _transShader = _litShader;

            _skyShader = Resources.Load<Shader>("Shaders/ErangelSky");
            if (_skyShader == null) _skyShader = Shader.Find("Erangel/Sky");

            if (_skyShader != null)
            {
                MatSkybox = new Material(_skyShader);
                MatSkybox.SetColor("_TopColor", new Color(0.14f, 0.34f, 0.62f, 1f));
                MatSkybox.SetColor("_MidColor", new Color(0.38f, 0.58f, 0.78f, 1f));
                MatSkybox.SetColor("_HorizonColor", new Color(0.76f, 0.78f, 0.76f, 1f));
                MatSkybox.SetColor("_GroundColor", new Color(0.24f, 0.28f, 0.22f, 1f));
                RenderSettings.skybox = MatSkybox;
            }

            // Load real high-res PBR PNG textures with realistic darker Erangel color grading
            Shader tSh = Resources.Load<Shader>("Shaders/ErangelTerrain") ?? Shader.Find("Erangel/Terrain");
            if (tSh != null)
            {
                MatTerrain = new Material(tSh);
                Texture2D gA = Resources.Load<Texture2D>("Textures/grass_albedo"); if (gA != null) { gA.wrapMode = TextureWrapMode.Repeat; MatTerrain.SetTexture("_GrassTex", gA); }
                Texture2D gN = Resources.Load<Texture2D>("Textures/grass_normal"); if (gN != null) { gN.wrapMode = TextureWrapMode.Repeat; MatTerrain.SetTexture("_GrassNorm", gN); }
                Texture2D dA = Resources.Load<Texture2D>("Textures/mud_albedo"); if (dA != null) { dA.wrapMode = TextureWrapMode.Repeat; MatTerrain.SetTexture("_DirtTex", dA); }
                Texture2D rA = Resources.Load<Texture2D>("Textures/concrete_albedo"); if (rA != null) { rA.wrapMode = TextureWrapMode.Repeat; MatTerrain.SetTexture("_RockTex", rA); }
                Texture2D rN = Resources.Load<Texture2D>("Textures/concrete_normal"); if (rN != null) { rN.wrapMode = TextureWrapMode.Repeat; MatTerrain.SetTexture("_RockNorm", rN); }
            }
            else MatTerrain = LoadPBRMat("Textures/grass_albedo", "Textures/grass_normal", new Color(0.46f, 0.52f, 0.36f), 0.06f, 0f, 150f);
            MatRoad = LoadPBRMat("Textures/road_concrete_albedo", "Textures/concrete_normal", new Color(0.62f, 0.63f, 0.64f), 0.18f, 0f, 1.5f);
            MatBrick = LoadPBRMat("Textures/red_brick_albedo", "Textures/red_brick_normal", new Color(0.92f, 0.86f, 0.82f), 0.16f, 0.02f, 2f);
            MatConcrete = LoadPBRMat("Textures/concrete_albedo", "Textures/concrete_normal", new Color(0.80f, 0.80f, 0.78f), 0.14f, 0.02f, 2f);
            MatPlaster = LoadPBRMat("Textures/plaster_albedo", "Textures/plaster_normal", new Color(0.88f, 0.84f, 0.76f), 0.14f, 0f, 2f);
            MatRoofMetal = LoadPBRMat("Textures/corrugated_metal", null, new Color(0.56f, 0.58f, 0.60f), 0.34f, 0.45f, 3f);
            MatRoofTile = LoadPBRMat("Textures/roof_red_albedo", null, new Color(0.76f, 0.68f, 0.64f), 0.18f, 0.05f, 3f);
            MatWood = LoadPBRMat("Textures/wood_albedo", "Textures/wood_normal", new Color(0.70f, 0.62f, 0.52f), 0.16f, 0f, 2f);
            MatBark = LoadPBRMat("Textures/wood_albedo", "Textures/wood_normal", new Color(0.56f, 0.44f, 0.34f), 0.10f, 0f, 2f);
            MatRock = LoadPBRMat("Textures/mud_albedo", "Textures/concrete_normal", new Color(0.52f, 0.51f, 0.48f), 0.12f, 0.05f, 2f);
            MatSand = LoadPBRMat("Textures/mud_albedo", null, new Color(0.78f, 0.72f, 0.56f), 0.10f, 0f, 6f);
            MatFoliage = LoadPBRMat("Textures/foliage_albedo", "Textures/foliage_normal", new Color(0.88f, 0.94f, 0.80f), 0.14f, 0f, 2f);
            MatCamo = LoadPBRMat("Textures/camo_woodland", "Textures/plaster_normal", new Color(0.86f, 0.88f, 0.82f), 0.16f, 0f, 2f);
            MatWeaponMetal = LoadPBRMat("Textures/weapon_metal", "Textures/concrete_normal", new Color(0.46f, 0.48f, 0.52f), 0.58f, 0.78f, 1f);
            MatWeaponPolymer = LoadPBRMat("Textures/weapon_polymer", "Textures/plaster_normal", new Color(0.34f, 0.35f, 0.38f), 0.34f, 0.24f, 1f);
            MatWeaponWood = LoadPBRMat("Textures/weapon_wood", null, new Color(0.58f, 0.40f, 0.24f), 0.28f, 0.05f, 1f);
            MatContainerGreen = LoadPBRMat("Textures/corrugated_metal", "Textures/concrete_normal", new Color(0.26f, 0.34f, 0.24f), 0.34f, 0.42f, 2f);
            MatJeepPaint = LoadPBRMat("Textures/weapon_metal", "Textures/concrete_normal", new Color(0.34f, 0.42f, 0.30f), 0.48f, 0.52f, 2f);
            MatParachute = LoadPBRMat("Textures/parachute_albedo", null, new Color(0.92f, 0.90f, 0.86f), 0.14f, 0f, 1f);

            MatRedBarrel = MakeSolidMat(new Color(0.62f, 0.12f, 0.10f), 0.40f, 0.35f);
            MatAirdropRed = MakeSolidMat(new Color(0.68f, 0.14f, 0.14f), 0.24f, 0.18f);
            MatAirdropGold = MakeSolidMat(new Color(0.78f, 0.60f, 0.16f), 0.58f, 0.65f);

            Shader wSh = Resources.Load<Shader>("Shaders/ErangelWater") ?? Shader.Find("Erangel/Water");
            MatWater = wSh != null ? new Material(wSh) : CreateTransMat(new Color(0.08f, 0.28f, 0.38f, 0.80f));
            MatGlass = CreateTransMat(new Color(0.28f, 0.42f, 0.50f, 0.42f));
            MatBlueZone = CreateTransMat(new Color(0.12f, 0.44f, 0.96f, 0.24f));
            MatSmoke = CreateTransMat(new Color(0.76f, 0.80f, 0.78f, 0.48f));
        }

        private static Material LoadPBRMat(string albedoRes, string normalRes, Color tint, float smoothness, float metallic, float tiling)
        {
            var m = new Material(_litShader);
            Texture2D alb = Resources.Load<Texture2D>(albedoRes);
            if (alb != null)
            {
                alb.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_MainTex", alb);
                m.SetTextureScale("_MainTex", new Vector2(tiling, tiling));
            }
            Texture2D norm = !string.IsNullOrEmpty(normalRes) ? Resources.Load<Texture2D>(normalRes) : null;
            if (norm != null)
            {
                norm.wrapMode = TextureWrapMode.Repeat;
                m.SetTexture("_BumpMap", norm);
                m.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                m.SetFloat("_HasBump", 1f);
            }
            else
            {
                m.SetFloat("_HasBump", 0f);
            }
            m.SetColor("_Color", tint);
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static GameObject LoadWeaponFBX(string resPath, Transform parent, float targetLen, Material overrideMat)
        {
            GameObject prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return null;

            // Instantiate at neutral world origin/identity so Renderer.bounds is NEVER skewed by camera yaw/pitch!
            GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            var cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.Destroy(cols[i]);

            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (overrideMat != null)
                {
                    var mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = overrideMat;
                    renderers[i].sharedMaterials = mats;
                }
                if (!hasBounds) { b = renderers[i].bounds; hasBounds = true; }
                else b.Encapsulate(renderers[i].bounds);
            }

            GameObject wrapper = new GameObject(prefab.name + "_WpnWrap");
            wrapper.transform.position = Vector3.zero;
            wrapper.transform.rotation = Quaternion.identity;
            inst.transform.SetParent(wrapper.transform, true);

            if (hasBounds)
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.0001f)
                {
                    float s = targetLen / maxDim;
                    inst.transform.localScale *= s;
                    inst.transform.localPosition = -b.center * s;
                    // Align longest axis strictly along +Z (forward toward crosshair)
                    if (b.size.x >= b.size.z && b.size.x >= b.size.y)
                        inst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                }
            }

            if (parent != null)
            {
                wrapper.transform.SetParent(parent, false);
                wrapper.transform.localPosition = Vector3.zero;
                wrapper.transform.localRotation = Quaternion.identity;
                wrapper.transform.localScale = Vector3.one;
            }
            return wrapper;
        }

        public static GameObject LoadExactOBJ(string resPath, Transform parent, Material mat)
        {
            GameObject prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return null;
            GameObject inst = Object.Instantiate(prefab, parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            var cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.Destroy(cols[i]);
            if (mat != null)
            {
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    var mats = new Material[rends[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = mat;
                    rends[i].sharedMaterials = mats;
                }
            }
            return inst;
        }

        public static GameObject LoadTreeFBX(string resPath, Transform parent, float targetMaxDim)
        {
            GameObject go = LoadNormalizedFBX(resPath, parent, targetMaxDim, null, true);
            if (go == null) return null;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                int n = renderers[i].sharedMaterials.Length;
                var mats = new Material[n];
                for (int m = 0; m < n; m++)
                {
                    string mn = renderers[i].sharedMaterials[m] != null ? renderers[i].sharedMaterials[m].name.ToLower() : "";
                    bool isLeaf = mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("foliage") || mn.Contains("pine") || mn.Contains("needle") || (n > 1 && m > 0);
                    mats[m] = isLeaf ? MatFoliage : MatBark;
                }
                renderers[i].sharedMaterials = mats;
            }
            return go;
        }

        public static GameObject LoadNormalizedFBX(string resPath, Transform parent, float targetMaxDim, Material overrideMat, bool stripColliders = true)
        {
            GameObject prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return null;

            GameObject inst = Object.Instantiate(prefab);
            if (stripColliders)
            {
                var cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Object.Destroy(cols[i]);
            }

            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds(inst.transform.position, Vector3.zero);
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (overrideMat != null)
                {
                    var mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = overrideMat;
                    renderers[i].sharedMaterials = mats;
                }
                if (!hasBounds) { b = renderers[i].bounds; hasBounds = true; }
                else b.Encapsulate(renderers[i].bounds);
            }

            GameObject wrapper = new GameObject(prefab.name + "_Wrap");
            if (parent != null) wrapper.transform.SetParent(parent, false);
            inst.transform.SetParent(wrapper.transform, true);

            if (hasBounds)
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.0001f)
                {
                    float s = targetMaxDim / maxDim;
                    inst.transform.localScale *= s;
                    // Re-center horizontally and place bottom near local Y=0
                    Vector3 offset = (inst.transform.position - b.center) * s;
                    inst.transform.localPosition = new Vector3(offset.x, (inst.transform.position.y - b.min.y) * s, offset.z);
                }
            }
            return wrapper;
        }

        public static Material CreateLitMat(Color col, float smoothness = 0.20f, float metallic = 0f, Color? emission = null)
        {
            var m = new Material(_litShader);
            m.SetColor("_Color", col);
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_HasBump", 0f);
            if (emission.HasValue) m.SetColor("_EmissionColor", emission.Value);
            return m;
        }

        public static Material MakeSolidMat(Color col, float smoothness = 0.20f, float metallic = 0f)
        {
            int key = ((int)(col.r * 255) << 16) ^ ((int)(col.g * 255) << 8) ^ (int)(col.b * 255) ^ ((int)(smoothness * 20) << 24);
            if (_solidCache.TryGetValue(key, out Material cached)) return cached;
            var m = CreateLitMat(col, smoothness, metallic);
            _solidCache[key] = m;
            return m;
        }

        public static Material CreateTransMat(Color col)
        {
            var m = new Material(_transShader);
            m.SetColor("_Color", col);
            return m;
        }
    }
}
