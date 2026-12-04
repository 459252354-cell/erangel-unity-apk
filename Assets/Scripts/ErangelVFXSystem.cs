using UnityEngine;

namespace ErangelNextGen
{
    /// <summary>
    /// Realistic ParticleSystem-based VFX for Frag Explosions, Volumetric Smoke Grenades,
    /// Molotov Fire, Airdrop Smoke Plumes, and Muzzle Flashes (Android-safe soft particle shader).
    /// </summary>
    public static class ErangelVFXSystem
    {
        private static Material _softParticleMat;

        private static Material GetSoftParticleMat()
        {
            if (_softParticleMat != null) return _softParticleMat;
            Shader sh = Resources.Load<Shader>("Shaders/ErangelTransparent") ?? Shader.Find("Particles/Standard Unlit");
            _softParticleMat = new Material(sh);

            // Generate smooth radial soft puff texture (64x64) so smoke/fire looks soft & volumetric!
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a); // smoothstep soft puff
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _softParticleMat.SetTexture("_MainTex", tex);
            _softParticleMat.SetColor("_Color", Color.white);
            return _softParticleMat;
        }

        public static void SpawnImpact(Vector3 pos, bool isBlood)
        {
            GameObject go = new GameObject("VFX_Impact");
            go.transform.position = pos;
            Color c0 = isBlood ? new Color(0.85f, 0.08f, 0.08f, 0.92f) : new Color(0.82f, 0.76f, 0.62f, 0.78f);
            Color c1 = isBlood ? new Color(0.45f, 0.02f, 0.02f, 0f) : new Color(0.65f, 0.60f, 0.50f, 0f);
            var ps = AddEmitter(go, "Hit", 0.35f, false, isBlood ? 10 : 8, 0.18f, 0.38f, isBlood ? 0.22f : 0.35f, isBlood ? 0.55f : 0.85f,
                c0, c1, 2.2f, 5.5f, 6f);
            ps.Play();
            Object.Destroy(go, 0.55f);
        }

        public static void SpawnExplosion(Vector3 pos, float scale = 1f)
        {
            GameObject go = new GameObject("VFX_Explosion");
            go.transform.position = pos + Vector3.up * 0.4f;

            // 1. Fireball burst
            var fire = AddEmitter(go, "Fire", 0.65f, false, 28, 0.35f, 0.85f, 2.5f * scale, 5.5f * scale,
                new Color(1f, 0.52f, 0.10f, 0.92f), new Color(0.95f, 0.18f, 0.04f, 0f), 4.5f * scale, 11f * scale, -2f);
            fire.Play();

            // 2. Dark rising smoke plume
            var smoke = AddEmitter(go, "Smoke", 2.4f, false, 24, 1.4f, 2.8f, 3.2f * scale, 7.2f * scale,
                new Color(0.22f, 0.21f, 0.20f, 0.78f), new Color(0.12f, 0.12f, 0.12f, 0f), 2.5f * scale, 6.5f * scale, -3.5f);
            smoke.Play();

            // 3. Flying glowing sparks
            var sparks = AddEmitter(go, "Sparks", 0.9f, false, 30, 0.4f, 1.1f, 0.28f * scale, 0.48f * scale,
                new Color(1f, 0.88f, 0.35f, 1f), new Color(1f, 0.40f, 0.05f, 0f), 9f * scale, 18f * scale, 14f);
            sparks.Play();

            // Dynamic flash light
            Light fl = go.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.62f, 0.22f);
            fl.range = 24f * scale;
            fl.intensity = 4.5f;

            Object.Destroy(go, 3.2f);
        }

        public static void SpawnSmokeGrenade(Vector3 pos)
        {
            GameObject go = new GameObject("VFX_SmokeGrenade");
            go.transform.position = pos + Vector3.up * 0.6f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 12f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(4.2f, 7.8f);
            main.startColor = new Color(0.84f, 0.86f, 0.85f, 0.68f);
            main.gravityModifier = -0.06f;
            main.maxParticles = 60;

            var em = ps.emission;
            em.rateOverTime = 9f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.4f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.86f, 0.88f, 0.86f), 0f), new GradientColorKey(new Color(0.75f, 0.78f, 0.76f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.72f, 0.18f), new GradientAlphaKey(0.62f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSoftParticleMat();
            ps.Play();
            Object.Destroy(go, 18f);
        }

        public static void SpawnMolotovFire(Vector3 pos)
        {
            GameObject go = new GameObject("VFX_Molotov");
            go.transform.position = pos + Vector3.up * 0.2f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 9f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startColor = new Color(1f, 0.48f, 0.08f, 0.85f);
            main.gravityModifier = -0.35f;
            main.maxParticles = 65;

            var em = ps.emission;
            em.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 3.2f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSoftParticleMat();

            Light fl = go.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.45f, 0.10f);
            fl.range = 12f;
            fl.intensity = 2.4f;

            ps.Play();
            Object.Destroy(go, 11f);
        }

        public static GameObject CreateAirdropSmokeBeacon(Transform parent, bool isSuper)
        {
            GameObject go = new GameObject("AirdropSmokeVFX");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 8.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
            main.startColor = isSuper ? new Color(0.88f, 0.94f, 0.16f, 0.62f) : new Color(0.92f, 0.18f, 0.14f, 0.62f);
            main.gravityModifier = -0.08f;
            main.maxParticles = 45;

            var em = ps.emission;
            em.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.45f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Color c = isSuper ? new Color(0.88f, 0.95f, 0.22f) : new Color(0.95f, 0.22f, 0.18f);
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(c, 0f), new GradientColorKey(c * 0.8f, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.62f, 0.15f), new GradientAlphaKey(0.35f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSoftParticleMat();
            go.SetActive(false);
            return go;
        }

        private static ParticleSystem AddEmitter(GameObject parent, string name, float dur, bool loop, int burstCount, float minLife, float maxLife, float minSize, float maxSize, Color c0, Color c1, float minSpd, float maxSpd, float grav)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            var ps = child.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = dur;
            main.loop = loop;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpd, maxSpd);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = c0;
            main.gravityModifier = grav * 0.1f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(c0.a, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            var rend = child.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = GetSoftParticleMat();
            return ps;
        }
    }

    public class ErangelThrownProjectile : MonoBehaviour
    {
        private Vector3 _vel;
        private float _fuse;
        private ErangelWorldBuilder _wb;
        private System.Action<Vector3> _onDetonate;
        private bool _done;

        public void Launch(Vector3 velocity, float fuseSeconds, ErangelWorldBuilder wb, System.Action<Vector3> onDetonate)
        {
            _vel = velocity;
            _fuse = fuseSeconds;
            _wb = wb;
            _onDetonate = onDetonate;
        }

        void Update()
        {
            if (_done) return;
            float dt = Time.deltaTime;
            _vel.y -= 18.5f * dt;
            Vector3 p = transform.position + _vel * dt;
            if (_wb != null)
            {
                float gh = _wb.GetHeight(p.x, p.z) + 0.16f;
                if (p.y < gh)
                {
                    p.y = gh;
                    _vel.y = Mathf.Abs(_vel.y) * 0.35f;
                    _vel.x *= 0.62f;
                    _vel.z *= 0.62f;
                }
            }
            transform.position = p;
            transform.Rotate(320f * dt, 180f * dt, 0f);
            _fuse -= dt;
            if (_fuse <= 0f)
            {
                _done = true;
                _onDetonate?.Invoke(transform.position);
                Destroy(gameObject);
            }
        }
    }
}
