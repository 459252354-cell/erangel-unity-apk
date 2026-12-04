using UnityEngine;
using UnityEngine.EventSystems;

namespace ErangelNextGen
{
    public class ErangelGameBootstrap : MonoBehaviour
    {
        private static bool _booted = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (_booted) return;
            var existing = Object.FindFirstObjectByType<ErangelGameBootstrap>();
            if (existing == null)
            {
                var root = new GameObject("ErangelAutoRoot");
                root.AddComponent<ErangelGameBootstrap>();
            }
        }

        void Start()
        {
            if (_booted) return;
            _booted = true;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 135f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.lodBias = 1.8f;

            Input.multiTouchEnabled = true;
            Input.simulateMouseWithTouches = true;
            var oldEs = Object.FindFirstObjectByType<EventSystem>();
            if (oldEs != null) oldEs.gameObject.SetActive(false);

            Camera cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.42f, 0.66f, 0.90f, 1f);
            cam.nearClipPlane = 0.10f;
            cam.farClipPlane = 2400f;
            cam.allowHDR = false;
            cam.allowMSAA = true;

            // Realistic sunny Erangel daylight atmosphere (calibrated for Linear Color Space)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.74f, 0.86f, 1f);
            RenderSettings.fogStartDistance = 240f;
            RenderSettings.fogEndDistance = 1350f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.60f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.24f, 0.19f);

            Light lt = Object.FindFirstObjectByType<Light>();
            if (lt == null)
            {
                var lgo = new GameObject("SunLight");
                lt = lgo.AddComponent<Light>();
            }
            lt.type = LightType.Directional;
            lt.color = new Color(1.0f, 0.95f, 0.86f);
            lt.intensity = 1.55f;
            lt.shadows = LightShadows.Soft;
            lt.shadowStrength = 0.72f;
            lt.shadowBias = 0.03f;
            lt.shadowNormalBias = 0.30f;
            lt.transform.eulerAngles = new Vector3(36f, -42f, 0f);

            // Soft sky fill directional light opposite the sun for crisp 3D form definition
            var fgo = new GameObject("SkyFillLight");
            var flt = fgo.AddComponent<Light>();
            flt.type = LightType.Directional;
            flt.color = new Color(0.62f, 0.78f, 0.98f);
            flt.intensity = 0.36f;
            flt.shadows = LightShadows.None;
            fgo.transform.eulerAngles = new Vector3(40f, 138f, 0f);

            var audioSys = gameObject.AddComponent<ErangelAudioSystem>();
            audioSys.InitAudio();

            ErangelPBRTextures.InitAll();

            var wb = gameObject.AddComponent<ErangelWorldBuilder>();
            wb.BuildIsland();
            Physics.SyncTransforms();

            var va = gameObject.AddComponent<ErangelVehiclesAndAir>();
            va.InitAll(wb);

            var ai = gameObject.AddComponent<ErangelSoldierAndAI>();
            var ui = gameObject.AddComponent<ErangelUIController>();
            var pc = gameObject.AddComponent<ErangelPlayerController>();

            ui.BuildUI(pc);
            pc.InitPlayer(cam, wb, va, ai, ui);
            var throwSys = gameObject.AddComponent<ErangelThrowableSystem>();
            throwSys.Init(pc, wb, ui, cam, ui.HudRootTransform);
            ui.AttachThrowableSystem(throwSys);
        }
    }
}
