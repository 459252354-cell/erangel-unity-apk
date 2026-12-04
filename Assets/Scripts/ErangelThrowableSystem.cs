using System;
using UnityEngine;
using UnityEngine.UI;

namespace ErangelNextGen
{
    /// <summary>
    /// Authentic Peacekeeper Elite Mobile Throwable Controller:
    /// - Quick Tap: instant High Throw
    /// - Long Press (>=0.22s): pull pin (5.0s live cook countdown), open 4-way Radial Wheel (Up=高抛, Down=低抛, Left=烟雾, Right=手雷) + standalone Cancel button
    /// - Cancel Throw (via sliding onto Cancel button OR direct tap): cancels throw while cooked grenade stays LIVE in hand (explodes in hand at 0s!)
    /// - Real-time 3D white dotted parabolic trajectory + pulsing ground blast-radius ring
    /// - Full multi-touch aiming (hold throw with finger A, drag screen with finger B to aim)
    /// </summary>
    public class ErangelThrowableSystem : MonoBehaviour
    {
        public bool IsHoldingThrow { get; private set; }
        public bool IsWheelOpen { get; private set; }
        public bool IsCooking { get; private set; }
        public bool IsHighThrow { get; private set; } = true;
        public float CookTimer { get; private set; }
        public RectTransform MainThrowBtnRt { get; private set; }
        public RectTransform CancelBtnRt { get; private set; }
        private bool _isEditPreview = false;

        private ErangelPlayerController _pc;
        private ErangelWorldBuilder _wb;
        private ErangelUIController _ui;
        private Camera _cam;

        private float _holdElapsed;
        private Vector2 _pressStartPos;
        private Vector2 _curFingerPos;
        private int _activeSector = -1; // -1=center, 0=Up(高抛), 1=Down(低抛), 2=Left(烟雾), 3=Right(手雷), 4=Cancel

        // Wheel & Cook UI elements
        private GameObject _wheelRoot;
        private RectTransform _wheelRt;
        private Image _secUp, _secDown, _secLeft, _secRight, _secCancel;
        private Text _cookBadgeText;
        private Text _mainBtnLabel;

        // 3D White Dotted Trajectory Pool + Ground Blast Ring
        private const int DOT_COUNT = 24;
        private Transform[] _dots = new Transform[DOT_COUNT];
        private Transform _landingRing;
        private Vector3 _lastLaunchPos;
        private Vector3 _lastLaunchVel;

        public void Init(ErangelPlayerController pc, ErangelWorldBuilder wb, ErangelUIController ui, Camera cam, Transform hudRoot)
        {
            _pc = pc;
            _wb = wb;
            _ui = ui;
            _cam = cam;

            BuildThrowUI(hudRoot);
            Build3DTrajectoryVisuals();
        }

        private void BuildThrowUI(Transform hudRoot)
        {
            // Right-side primary Throwable Button (placed cleanly in Peacekeeper Elite grenade slot)
            GameObject btnGo = new GameObject("BtnThrowMain");
            btnGo.transform.SetParent(hudRoot, false);
            MainThrowBtnRt = btnGo.AddComponent<RectTransform>();
            MainThrowBtnRt.anchorMin = new Vector2(1f, 0f);
            MainThrowBtnRt.anchorMax = new Vector2(1f, 0f);
            MainThrowBtnRt.pivot = new Vector2(0.5f, 0.5f);
            MainThrowBtnRt.anchoredPosition = new Vector2(-430f, 138f);
            MainThrowBtnRt.sizeDelta = new Vector2(96f, 96f);
            Image bImg = btnGo.AddComponent<Image>();
            bImg.sprite = ErangelUIFactory.SpriteCircleRing;
            bImg.color = new Color(0.86f, 0.44f, 0.12f, 0.88f);
            _mainBtnLabel = ErangelUIFactory.MakeText(btnGo.transform, "Lbl", "手雷\n高抛 3", 17, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Translucent 4-Way Radial Wheel (pops up on Long Press)
            _wheelRoot = new GameObject("ThrowWheel");
            _wheelRoot.transform.SetParent(hudRoot, false);
            _wheelRt = _wheelRoot.AddComponent<RectTransform>();
            _wheelRt.anchorMin = new Vector2(0.5f, 0.5f);
            _wheelRt.anchorMax = new Vector2(0.5f, 0.5f);
            _wheelRt.anchoredPosition = new Vector2(180f, -20f);
            _wheelRt.sizeDelta = new Vector2(360f, 360f);

            Image wheelBg = _wheelRoot.AddComponent<Image>();
            wheelBg.sprite = ErangelUIFactory.SpriteCircleRing;
            wheelBg.color = new Color(0.04f, 0.06f, 0.10f, 0.65f);
            wheelBg.raycastTarget = false;

            _secUp = MakeWheelNode(_wheelRt, "SecUp", "▲ 高抛", new Vector2(0f, 108f), new Vector2(128f, 56f));
            _secDown = MakeWheelNode(_wheelRt, "SecDown", "▼ 低抛", new Vector2(0f, -108f), new Vector2(128f, 56f));
            _secLeft = MakeWheelNode(_wheelRt, "SecLeft", "◀ 烟雾弹", new Vector2(-118f, 0f), new Vector2(128f, 56f));
            _secRight = MakeWheelNode(_wheelRt, "SecRight", "手雷 ▶", new Vector2(118f, 0f), new Vector2(128f, 56f));

            // Standalone customizable "× 取消投掷" button on hudRoot (supports BOTH direct tap AND slide-to-cancel!)
            Button cBtn = ErangelUIFactory.MakeButton(hudRoot, "BtnCancelThrow", "× 取消投掷", 20, new Color(0.76f, 0.14f, 0.14f, 0.92f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-390f, -135f), new Vector2(190f, 62f), CancelThrowByTap, false);
            CancelBtnRt = cBtn.GetComponent<RectTransform>();
            _secCancel = cBtn.GetComponent<Image>();
            CancelBtnRt.gameObject.SetActive(false);

            // Live Cook Countdown Timer Banner above crosshair
            _cookBadgeText = ErangelUIFactory.MakeText(hudRoot, "CookBadge", "", 28, new Color(1f, 0.34f, 0.24f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(360f, 44f), true);

            _wheelRoot.SetActive(false);
            if (CancelBtnRt != null && !_isEditPreview) CancelBtnRt.gameObject.SetActive(false);
        }

        private static Image MakeWheelNode(Transform parent, string name, string text, Vector2 pos, Vector2 size)
        {
            RectTransform rt = ErangelUIFactory.MakePanel(parent, name, new Color(0.10f, 0.14f, 0.22f, 0.84f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, true);
            Image img = rt.GetComponent<Image>();
            img.raycastTarget = false;
            ErangelUIFactory.MakeText(rt, "Txt", text, 19, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return img;
        }

        private void Build3DTrajectoryVisuals()
        {
            GameObject parent = new GameObject("ThrowTrajectory3D");
            Material dotMat = ErangelPBRTextures.CreateLitMat(Color.white, 0.2f, 0f, new Color(0.95f, 0.96f, 1f));
            for (int i = 0; i < DOT_COUNT; i++)
            {
                GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                d.transform.SetParent(parent.transform, false);
                d.transform.localScale = Vector3.one * 0.15f;
                UnityEngine.Object.Destroy(d.GetComponent<Collider>());
                d.GetComponent<Renderer>().sharedMaterial = dotMat;
                d.SetActive(false);
                _dots[i] = d.transform;
            }

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ThrowLandingRing";
            ring.transform.SetParent(parent.transform, false);
            ring.transform.localScale = new Vector3(3.2f, 0.05f, 3.2f);
            UnityEngine.Object.Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.28f, 0.16f, 0.56f));
            ring.SetActive(false);
            _landingRing = ring.transform;
        }

        public void OnThrowPointerDown(Vector2 screenPos)
        {
            if (_pc.Phase != GamePhase.GroundCombat || _pc.ActiveVehicle != null) return;
            if (_pc.GrenadeCount <= 0 && !IsCooking)
            {
                _ui.ShowBanner("没有剩余投掷物！", 1.2f);
                return;
            }
            IsHoldingThrow = true;
            _holdElapsed = 0f;
            _pressStartPos = screenPos;
            _curFingerPos = screenPos;
            _activeSector = -1;
        }

        public void OnThrowPointerDrag(Vector2 screenPos)
        {
            if (!IsHoldingThrow) return;
            _curFingerPos = screenPos;
            if (!IsWheelOpen) return;

            Vector2 delta = _curFingerPos - _pressStartPos;
            float dist = delta.magnitude;

            // Cancel ONLY when sliding into the actual customizable Cancel button (never conflicts with Up=高抛!)
            if (IsPointInCancelBtn(_curFingerPos))
            {
                _activeSector = 4;
            }
            else if (dist < 36f)
            {
                _activeSector = -1;
            }
            else if (Mathf.Abs(delta.y) >= Mathf.Abs(delta.x))
            {
                if (delta.y > 0f) { _activeSector = 0; IsHighThrow = true; }
                else { _activeSector = 1; IsHighThrow = false; }
            }
            else
            {
                if (delta.x < 0f) { _activeSector = 2; _pc.SetThrowKind(ThrowKind.Smoke); }
                else { _activeSector = 3; _pc.SetThrowKind(ThrowKind.Frag); }
            }
            RefreshWheelHighlights();
        }

        public void OnThrowPointerUp()
        {
            if (!IsHoldingThrow) return;
            IsHoldingThrow = false;

            bool wasQuickTap = _holdElapsed < 0.22f && !IsWheelOpen;
            IsWheelOpen = false;
            _wheelRoot.SetActive(false);
            if (CancelBtnRt != null && !_isEditPreview) CancelBtnRt.gameObject.SetActive(false);

            if (wasQuickTap)
            {
                if (!IsCooking) IsHighThrow = true;
                ComputeLaunchKinematics(out _lastLaunchPos, out _lastLaunchVel);
                ReleaseProjectileNow();
            }
            else if (_activeSector == 4)
            {
                // Cancelled throw — grenade stays LIVE and cooking in hand!
                _ui.ShowBanner("已取消投掷（手雷仍在手中倒计时！）", 1.6f);
                HideTrajectory();
            }
            else
            {
                ComputeLaunchKinematics(out _lastLaunchPos, out _lastLaunchVel);
                ReleaseProjectileNow();
            }
        }

        private void RefreshWheelHighlights()
        {
            Color norm = new Color(0.10f, 0.14f, 0.22f, 0.84f);
            Color hi = new Color(0.95f, 0.65f, 0.12f, 0.96f);
            _secUp.color = (_activeSector == 0 || (_activeSector == -1 && IsHighThrow)) ? hi : norm;
            _secDown.color = (_activeSector == 1 || (_activeSector == -1 && !IsHighThrow)) ? hi : norm;
            _secLeft.color = (_activeSector == 2) ? hi : norm;
            _secRight.color = (_activeSector == 3) ? hi : norm;
            _secCancel.color = (_activeSector == 4) ? new Color(0.96f, 0.18f, 0.16f, 0.98f) : new Color(0.76f, 0.14f, 0.14f, 0.92f);
        }

        void Update()
        {
            if (_pc == null || _cam == null) return;
            float dt = Time.deltaTime;

            if (_pc.Phase != GamePhase.GroundCombat)
            {
                ResetState();
                return;
            }

            if (_mainBtnLabel != null)
            {
                string mode = IsHighThrow ? "高抛" : "低抛";
                _mainBtnLabel.text = ErangelData.ThrowNames[(int)_pc.CurrentThrowKind] + "\n" + mode + " " + _pc.GrenadeCount;
            }

            if (IsHoldingThrow)
            {
                _holdElapsed += dt;
                if (!IsWheelOpen && _holdElapsed >= 0.22f)
                {
                    IsWheelOpen = true;
                    _wheelRoot.SetActive(true);
                    if (CancelBtnRt != null) CancelBtnRt.gameObject.SetActive(true);
                    RefreshWheelHighlights();
                    if (!IsCooking)
                    {
                        IsCooking = true;
                        CookTimer = (_pc.CurrentThrowKind == ThrowKind.Frag) ? 5.0f : 4.5f;
                        ErangelAudioSystem.Instance?.PlayClick();
                    }
                }
            }

            if (IsCooking)
            {
                CookTimer -= dt;
                if (_cookBadgeText != null)
                {
                    _cookBadgeText.text = "捏雷倒计时: " + Mathf.Max(0f, CookTimer).ToString("F1") + "s (" + (IsHighThrow ? "高抛" : "低抛") + ")";
                    _cookBadgeText.color = CookTimer < 1.5f ? new Color(1f, 0.18f, 0.16f) : new Color(1f, 0.84f, 0.25f);
                }

                if (CookTimer <= 0f)
                {
                    IsCooking = false;
                    IsHoldingThrow = false;
                    IsWheelOpen = false;
                    _wheelRoot.SetActive(false);
                    if (CancelBtnRt != null && !_isEditPreview) CancelBtnRt.gameObject.SetActive(false);
                    HideTrajectory();
                    if (_cookBadgeText != null) _cookBadgeText.text = "";
                    if (_pc.GrenadeCount > 0) _pc.ConsumeGrenade();
                    _pc.DetonateThrowableAt(_pc.CurrentThrowKind, _pc.PlayerPos + Vector3.up * 1.1f, true);
                    _ui.ShowBanner("手雷在手中引爆！", 2.2f);
                    return;
                }
            }
            else if (_cookBadgeText != null && !string.IsNullOrEmpty(_cookBadgeText.text))
            {
                _cookBadgeText.text = "";
            }

            if (IsWheelOpen || (IsHoldingThrow && IsCooking))
                Update3DTrajectory();
            else
                HideTrajectory();
        }

        private void ComputeLaunchKinematics(out Vector3 startPos, out Vector3 vel)
        {
            startPos = _cam.transform.position + _cam.transform.right * 0.28f + _cam.transform.forward * 0.75f - _cam.transform.up * 0.12f;
            float fwdSpeed = IsHighThrow ? 23.5f : 11.2f;
            float upBoost = IsHighThrow ? 7.4f : 2.3f;
            vel = _cam.transform.forward * fwdSpeed + Vector3.up * upBoost;
        }

        private void Update3DTrajectory()
        {
            ComputeLaunchKinematics(out _lastLaunchPos, out _lastLaunchVel);
            Vector3 p = _lastLaunchPos;
            Vector3 v = _lastLaunchVel;
            float stepDt = IsHighThrow ? 0.085f : 0.055f;
            bool landed = false;
            Vector3 landPos = p;

            for (int i = 0; i < DOT_COUNT; i++)
            {
                if (landed)
                {
                    _dots[i].gameObject.SetActive(false);
                    continue;
                }
                Vector3 nextV = v + Vector3.down * (18.5f * stepDt);
                Vector3 nextP = p + v * stepDt;

                float gh = _wb != null ? _wb.GetHeight(nextP.x, nextP.z) + 0.08f : 0f;
                RaycastHit hit;
                if (Physics.Linecast(p, nextP, out hit))
                {
                    landed = true;
                    landPos = hit.point + Vector3.up * 0.08f;
                    _dots[i].gameObject.SetActive(false);
                }
                else if (nextP.y <= gh)
                {
                    landed = true;
                    landPos = new Vector3(nextP.x, gh, nextP.z);
                    _dots[i].gameObject.SetActive(false);
                }
                else
                {
                    _dots[i].gameObject.SetActive(true);
                    _dots[i].position = nextP;
                    float sz = Mathf.Lerp(0.11f, 0.20f, i / (float)DOT_COUNT);
                    _dots[i].localScale = Vector3.one * sz;
                    p = nextP;
                    v = nextV;
                    landPos = nextP;
                }
            }

            if (_landingRing != null)
            {
                _landingRing.gameObject.SetActive(true);
                _landingRing.position = landPos;
                float pulse = 3.0f + Mathf.Sin(Time.time * 7f) * 0.35f;
                _landingRing.localScale = new Vector3(pulse, 0.05f, pulse);
            }
        }

        private void HideTrajectory()
        {
            for (int i = 0; i < DOT_COUNT; i++)
                if (_dots[i] != null && _dots[i].gameObject.activeSelf) _dots[i].gameObject.SetActive(false);
            if (_landingRing != null && _landingRing.gameObject.activeSelf) _landingRing.gameObject.SetActive(false);
        }

        private void ReleaseProjectileNow()
        {
            HideTrajectory();
            float remainFuse = IsCooking ? Mathf.Clamp(CookTimer, 0.15f, 5.0f) : (_pc.CurrentThrowKind == ThrowKind.Frag ? 2.2f : 1.1f);
            IsCooking = false;
            if (_cookBadgeText != null) _cookBadgeText.text = "";
            _pc.LaunchCookedThrowable(_pc.CurrentThrowKind, _lastLaunchPos, _lastLaunchVel, remainFuse);
        }

        public void CancelThrowByTap()
        {
            if (!IsHoldingThrow && !IsWheelOpen && !IsCooking) return;
            IsHoldingThrow = false;
            IsWheelOpen = false;
            _activeSector = -1;
            if (_wheelRoot != null) _wheelRoot.SetActive(false);
            if (CancelBtnRt != null && !_isEditPreview) CancelBtnRt.gameObject.SetActive(false);
            HideTrajectory();
            _ui.ShowBanner("已取消投掷（手雷仍在手中倒计时！）", 1.6f);
        }

        public void SetEditModePreview(bool editing)
        {
            _isEditPreview = editing;
            if (CancelBtnRt != null)
                CancelBtnRt.gameObject.SetActive(editing || IsWheelOpen);
        }

        private bool IsPointInCancelBtn(Vector2 sp)
        {
            if (CancelBtnRt == null || !CancelBtnRt.gameObject.activeInHierarchy) return false;
            Vector3[] cs = new Vector3[4];
            CancelBtnRt.GetWorldCorners(cs);
            return sp.x >= cs[0].x - 24f && sp.x <= cs[2].x + 24f && sp.y >= cs[0].y - 24f && sp.y <= cs[2].y + 24f;
        }

        private void ResetState()
        {
            IsHoldingThrow = false;
            IsWheelOpen = false;
            IsCooking = false;
            if (_wheelRoot != null) _wheelRoot.SetActive(false);
            if (CancelBtnRt != null && !_isEditPreview) CancelBtnRt.gameObject.SetActive(false);
            if (_cookBadgeText != null) _cookBadgeText.text = "";
            HideTrajectory();
        }
    }
}
