using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErangelNextGen
{
    public class ErangelUIController : MonoBehaviour
    {
        public TouchJoystick Joystick { get; private set; }
        public TouchHoldButton FireRightBtn { get; private set; }
        public TouchHoldButton FireLeftBtn { get; private set; }
        public TouchLookPad LookPad { get; private set; }
        public Transform HudRootTransform => _hudRoot != null ? _hudRoot.transform : null;

        private ErangelPlayerController _pc;
        private Canvas _canvas;
        private GameObject _lobbyRoot;
        private GameObject _hudRoot;

        // Lobby refs
        private GameObject _armoryPanel;
        private GameObject _wardrobePanel;
        private Text _armStatsText;
        private Button _btnTabHome, _btnTabArmory, _btnTabWardrobe;
        private Button _btnFppOpt, _btnTppOpt, _btnWdLv1, _btnWdLv3;

        // HUD top refs
        private Text _aliveText, _killText, _globalStripText, _compassText, _dynamicIslandText;
        private GameObject _dynamicIslandGo;
        private Text _regionText, _zoneTimerText;
        private RawImage _minimapImg;
        private Texture2D _minimapTex;
        private Color32[] _minimapPixels;
        private Color32[] _minimapBasePixels;

        // Drawers & Modals
        private GameObject _cheatDrawer;
        private Dictionary<string, Text> _cheatBtnLabels = new Dictionary<string, Text>();
        private GameObject _settingsDrawer;
        private Text _fpsText, _muteLabel, _autoLootLabel, _gyroModeLabel, _gyroSensLabel;
        private GameObject _hudEditBar;
        private Text _editSelLabel;
        private ErangelDirectTouchRouter _router;
        private ErangelThrowableSystem _throwSys;
        private bool _wasDriveActive, _wasDropActive;
        private List<RectTransform> _editableHuds = new List<RectTransform>();
        private List<Vector2> _editableDefaultPos = new List<Vector2>();
        private RectTransform _selectedEditRt;
        private List<RectTransform> _blockingPanels = new List<RectTransform>();
        private int _armoryPage = 0;
        private Transform _armoryGridRoot;
        private GameObject _fullMapModal;
        private RawImage _fullMapImg;
        private GameObject _bagModal;
        private Text _bagSummaryText;
        private GameObject _lootDrawer;
        private Transform _lootGridRoot;
        private GameObject _endModal;
        private Text _endTitleText, _endStatsText;

        // Combat HUD bottom & center refs
        private GameObject _crosshairRoot;
        private RectTransform _chTop, _chBot, _chLft, _chRgt;
        private Text _topFpsChip;
        private RawImage _scopeOverlay;
        private GameObject _scopeMaskL, _scopeMaskR;
        private Texture2D[] _scopeTextures;
        private Image _damageFlash;
        private Text _hitmarkerText;
        private Text _centerBanner;
        private Text _killFeedText;
        private GameObject _castWrap;
        private Image _castFill;
        private Text _castLabel;

        private Image _hpFill, _energyFill;
        private Text _hpText, _helmBadge, _vestBadge, _bagBadge;
        private Text _medCntText, _fragCntText, _throwKindText, _tppLblText, _scopeBtnText;
        private Text[] _wpnNameTexts = new Text[3];
        private Text[] _wpnAmmoTexts = new Text[3];
        private Text[] _wpnSubTexts = new Text[3];
        private Image[] _wpnCardBgs = new Image[3];

        // Parachute & Vehicle HUD
        private GameObject _dropBtnGo;
        private GameObject _openChuteBtnGo;
        private GameObject _altMeterGo;
        private Text _altValText;
        private Text _altSpdText;
        private Text _altModeText;
        private RectTransform _altMarkerRt;
        private List<Text> _aerialCityLabels = new List<Text>();
        private GameObject _vehHudGo;
        private Text _vehInfoText;
        private GameObject _driveBtnGo;

        // ESP Box pool + HeadDot + Vehicle/Loot World ESP
        private List<RectTransform> _espBoxes = new List<RectTransform>();
        private List<Image[]> _espEdges = new List<Image[]>();
        private List<Image> _espHpFills = new List<Image>();
        private List<RectTransform> _espLines = new List<RectTransform>();
        private List<Text> _espLabels = new List<Text>();
        private List<RectTransform> _espHeadDots = new List<RectTransform>();
        private List<Text> _espWorldLabels = new List<Text>();
        private RectTransform _fovCircleRt;
        private Text _backWarnText;

        // Upgraded 6-Tab PRO MAX Mod Menu UI (42 real features!)
        private Text _cheatHudBtnText;
        private Image _cheatHudBtnBg;
        private Text _cheatHeaderBadge;
        private GameObject[] _cheatTabPanels = new GameObject[6];
        private Image[] _cheatTabBgs = new Image[6];
        private Text[] _cheatTabTexts = new Text[6];
        private int _activeCheatTab = 0;

        // Real Stick-Figure Skeleton ESP lines inside each box
        private List<GameObject> _espSkelRoots = new List<GameObject>();

        // Peacekeeper Elite Minimap Overlay (Vision Cone + Orange Footstep/Gunshot/Vehicle Icons)
        private RectTransform _mmPlayerCone;
        private List<RectTransform> _mmSoundPivots = new List<RectTransform>();
        private List<Image> _mmSoundBgs = new List<Image>();
        private List<Text> _mmSoundTexts = new List<Text>();

        // Peacekeeper Elite 360-degree Around-Crosshair Sound Visualization Ring (Footsteps & Gunshots!)
        private List<RectTransform> _ringSoundPivots = new List<RectTransform>();
        private List<Image> _ringSoundArcs = new List<Image>();
        private List<Text> _ringSoundIcons = new List<Text>();

        private float _bannerTimer;
        private float _hitTimer;
        private float _dmgAlpha;
        private RectTransform _hitDirPivot;
        private Image _hitDirArc;
        private float _hitDirAlpha;
        private Vector3 _lastHitWorldPos;
        private Text[] _dmgPopTexts = new Text[8];
        private Vector3[] _dmgPopWorld = new Vector3[8];
        private float[] _dmgPopTimers = new float[8];
        private int _dmgPopCursor = 0;
        private float _mapRefreshTimer;
        private Queue<string> _killFeedLines = new Queue<string>();

        public void BuildUI(ErangelPlayerController pc)
        {
            _pc = pc;
            ErangelUIFactory.Init();

            GameObject cgo = new GameObject("ErangelCanvas");
            _canvas = cgo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            CanvasScaler cs = cgo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            // Fullscreen LookPad behind HUD/Lobby for 360° drag camera rotation
            RectTransform padRt = ErangelUIFactory.MakePanel(cgo.transform, "LookPad", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
            LookPad = padRt.gameObject.AddComponent<TouchLookPad>();
            LookPad.onLookDelta = delta => _pc.OnLookDrag(delta);

            BuildLobbyUI(cgo.transform);
            BuildCombatHUD(cgo.transform);
            BuildModals(cgo.transform);

            _scopeTextures = new Texture2D[ErangelData.ScopeNames.Length];
            for (int i = 0; i < _scopeTextures.Length; i++)
                _scopeTextures[i] = ErangelUIFactory.BuildScopeTexture(512, i);

            _minimapTex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            _minimapTex.filterMode = FilterMode.Bilinear;
            _minimapPixels = new Color32[256 * 256];
            _minimapImg.texture = _minimapTex;
            _fullMapImg.texture = _minimapTex;

            RegisterEditableHuds();
            LoadCustomHudLayout();
            _router = cgo.AddComponent<ErangelDirectTouchRouter>();
            _router.Init(_canvas, Joystick, new TouchHoldButton[] { FireRightBtn, FireLeftBtn }, LookPad, _editableHuds, _blockingPanels);
            _router.onEditSelect = rt => { _selectedEditRt = rt; RefreshEditStatusLabel(); };
            SetPhaseUI(GamePhase.Lobby);
        }

        private void BuildLobbyUI(Transform root)
        {
            _lobbyRoot = new GameObject("LobbyScreen");
            _lobbyRoot.transform.SetParent(root, false);
            RectTransform lrt = _lobbyRoot.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            // Top Peacekeeper Elite bar
            RectTransform topBar = ErangelUIFactory.MakePanel(_lobbyRoot.transform, "LobbyTop", new Color(0.05f, 0.07f, 0.11f, 0.78f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 94f), false);

            // Profile chip
            RectTransform av = ErangelUIFactory.MakePanel(topBar, "Avatar", new Color(0.92f, 0.68f, 0.12f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(62f, 62f), true);
            ErangelUIFactory.MakeText(av, "AvTxt", "特", 30, new Color(0.1f, 0.08f, 0.05f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            ErangelUIFactory.MakeText(topBar, "Name", "特种兵 · 绝地海岛", 24, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(240f, 16f), new Vector2(280f, 34f), true);
            ErangelUIFactory.MakeText(topBar, "Rank", "超级王牌 · Lv.65", 19, new Color(0.98f, 0.75f, 0.15f), TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(240f, -18f), new Vector2(280f, 28f), true);

            // Center Lobby Tabs
            _btnTabHome = ErangelUIFactory.MakeButton(topBar, "TabHome", "大厅", 22, new Color(0.95f, 0.70f, 0.12f, 0.92f), Color.black,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, 0f), new Vector2(150f, 56f), () => SelectLobbyTab(0));
            _btnTabArmory = ErangelUIFactory.MakeButton(topBar, "TabArmory", "军备库 (真实弹道)", 21, new Color(0.14f, 0.18f, 0.26f, 0.88f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), new Vector2(260f, 56f), () => SelectLobbyTab(1));
            _btnTabWardrobe = ErangelUIFactory.MakeButton(topBar, "TabWardrobe", "仓库 (头甲)", 21, new Color(0.14f, 0.18f, 0.26f, 0.88f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 0f), new Vector2(180f, 56f), () => SelectLobbyTab(2));

            // Right Currencies
            ErangelUIFactory.MakeText(topBar, "CurBP", "BP 12,800   |   海岛经典", 21, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-190f, 0f), new Vector2(320f, 40f), true);

            // Left Column: Start Game + Quick Pochinki + Mode Card
            RectTransform leftCol = ErangelUIFactory.MakePanel(_lobbyRoot.transform, "LobbyLeft", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 42f), new Vector2(440f, 420f), false);
            leftCol.GetComponent<Image>().raycastTarget = false;

            ErangelUIFactory.MakeButton(leftCol, "BtnStart", "开始游戏 (完整海岛跳伞)", 28, new Color(0.96f, 0.72f, 0.10f, 0.98f), new Color(0.08f, 0.06f, 0.02f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 82f), () => _pc.StartMatch(true));

            ErangelUIFactory.MakeButton(leftCol, "BtnQuickP", "快速开局 · 直接降落P城刚枪", 22, new Color(0.16f, 0.52f, 0.30f, 0.94f), Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(0f, 60f), () => _pc.StartMatch(false));

            RectTransform modeCard = ErangelUIFactory.MakePanel(leftCol, "ModeCard", new Color(0.07f, 0.10f, 0.16f, 0.84f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 246f), true);
            ErangelUIFactory.MakeText(modeCard, "ModeTitle", "经典模式 · 完整绝地海岛   100人 · 8×8km", 20, new Color(0.98f, 0.84f, 0.35f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -30f), new Vector2(-36f, 36f), true);

            _btnFppOpt = ErangelUIFactory.MakeButton(modeCard, "OptFPP", "第一人称 FPP", 20, new Color(0.18f, 0.45f, 0.85f, 0.92f), Color.white,
                new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(6f, -66f), new Vector2(-24f, 52f), () => SetViewMode(true));
            _btnTppOpt = ErangelUIFactory.MakeButton(modeCard, "OptTPP", "第三人称 TPP", 20, new Color(0.18f, 0.22f, 0.28f, 0.88f), Color.white,
                new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-6f, -66f), new Vector2(-24f, 52f), () => SetViewMode(false));

            Text desc = ErangelUIFactory.MakeText(modeCard, "ModeDesc",
                "完整海岛流程：独立出生岛准备（含海边坠毁飞机残骸）→ 运输机起飞 → 1500米随机航线全岛自由跳伞 → 12大城区刚枪吃鸡。",
                18, new Color(0.82f, 0.88f, 0.94f), TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 58f), new Vector2(-32f, 106f), false);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;

            // Bottom center drag hint
            ErangelUIFactory.MakeText(_lobbyRoot.transform, "DragHint", "左右拖动屏幕 360° 旋转检视大厅人物与吉普车", 20, new Color(0.95f, 0.96f, 0.98f, 0.88f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(640f, 36f), true);

            // Right Panel: Armory
            RectTransform armRt = ErangelUIFactory.MakePanel(_lobbyRoot.transform, "ArmoryPanel", new Color(0.06f, 0.09f, 0.14f, 0.88f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, -20f), new Vector2(510f, 720f), true);
            _armoryPanel = armRt.gameObject;
            ErangelUIFactory.MakeText(armRt, "ArmTitle", "军备库 · 点击切换开局主武器", 23, new Color(0.98f, 0.78f, 0.20f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -34f), new Vector2(-36f, 40f), true);

            // All 27 weapons paginated (9 per page x 3 pages)
            _armoryGridRoot = new GameObject("ArmoryGrid").transform;
            _armoryGridRoot.SetParent(armRt, false);
            RectTransform agrt = _armoryGridRoot.gameObject.AddComponent<RectTransform>();
            agrt.anchorMin = Vector2.zero; agrt.anchorMax = Vector2.one;
            agrt.offsetMin = Vector2.zero; agrt.offsetMax = Vector2.zero;
            ErangelUIFactory.MakeButton(armRt, "ArmPrev", "◀ 上一页", 17, new Color(0.20f, 0.26f, 0.36f, 0.92f), Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -310f), new Vector2(150f, 40f), () => { _armoryPage = (_armoryPage + 2) % 3; RebuildArmoryPage(); });
            ErangelUIFactory.MakeButton(armRt, "ArmNext", "下一页 ▶", 17, new Color(0.20f, 0.26f, 0.36f, 0.92f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -310f), new Vector2(150f, 40f), () => { _armoryPage = (_armoryPage + 1) % 3; RebuildArmoryPage(); });
            RebuildArmoryPage();

            _armStatsText = ErangelUIFactory.MakeText(armRt, "ArmStats", "", 21, new Color(0.86f, 0.94f, 1f), TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 175f), new Vector2(-38f, 290f), false);
            _armStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _armStatsText.verticalOverflow = VerticalWrapMode.Overflow;

            // Right Panel: Wardrobe
            RectTransform wdRt = ErangelUIFactory.MakePanel(_lobbyRoot.transform, "WardrobePanel", new Color(0.06f, 0.09f, 0.14f, 0.88f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, -20f), new Vector2(460f, 360f), true);
            _wardrobePanel = wdRt.gameObject;
            ErangelUIFactory.MakeText(wdRt, "WdTitle", "仓库 · 初始战术护甲外观", 24, new Color(0.98f, 0.78f, 0.20f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -38f), new Vector2(-40f, 40f), true);

            _btnWdLv1 = ErangelUIFactory.MakeButton(wdRt, "WdLv1", "常规战备 (Lv.1 一级头+一级甲)", 21, new Color(0.18f, 0.45f, 0.85f, 0.92f), Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(-40f, 66f), () => SelectWardrobe(1));
            _btnWdLv3 = ErangelUIFactory.MakeButton(wdRt, "WdLv3", "空投特种套 (三级头面罩+三级甲)", 21, new Color(0.20f, 0.24f, 0.30f, 0.90f), Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(-40f, 66f), () => SelectWardrobe(3));
            Text wdHint = ErangelUIFactory.MakeText(wdRt, "WdHint", "切换后大厅 3D 人物会实时佩戴对应防弹头盔与护面罩，开局直接生效。", 19, new Color(0.80f, 0.86f, 0.94f), TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 54f), new Vector2(-40f, 80f), false);
            wdHint.horizontalOverflow = HorizontalWrapMode.Wrap;

            SelectLobbyWeapon(ErangelData.Weapons[0]);
            SelectLobbyTab(0);
        }

        private void SelectLobbyTab(int tab)
        {
            _armoryPanel.SetActive(tab == 1);
            _wardrobePanel.SetActive(tab == 2);
            SetBtnHighlight(_btnTabHome, tab == 0);
            SetBtnHighlight(_btnTabArmory, tab == 1);
            SetBtnHighlight(_btnTabWardrobe, tab == 2);
        }

        private void SetBtnHighlight(Button b, bool active)
        {
            if (b == null) return;
            b.GetComponent<Image>().color = active ? new Color(0.95f, 0.70f, 0.12f, 0.94f) : new Color(0.14f, 0.18f, 0.26f, 0.88f);
            Text t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = active ? Color.black : Color.white;
        }

        private void SetViewMode(bool fpp)
        {
            _pc.SetFPP(fpp);
            _btnFppOpt.GetComponent<Image>().color = fpp ? new Color(0.18f, 0.48f, 0.88f, 0.95f) : new Color(0.18f, 0.22f, 0.28f, 0.88f);
            _btnTppOpt.GetComponent<Image>().color = !fpp ? new Color(0.18f, 0.48f, 0.88f, 0.95f) : new Color(0.18f, 0.22f, 0.28f, 0.88f);
        }

        private void SelectLobbyWeapon(WeaponDef wd)
        {
            _pc.SetLobbyPrimaryWeapon(wd);
            _armStatsText.text =
                "当前选定: " + wd.name + "  [" + wd.cnClass + "] (" + wd.ammoType + ")\n" +
                "伤害: " + wd.damage.ToString("F0") + (wd.pellets > 1 ? ("×" + wd.pellets + "弹丸") : "") + "   射速: " + wd.rpm.ToString("F0") + " RPM   弹匣: " + wd.magSize + "\n" +
                "初速: " + wd.muzzleVelocity.ToString("F0") + " m/s   下坠: " + wd.bulletDrop.ToString("F2") + "   换弹: " + wd.reloadTime.ToString("F1") + "s\n" +
                wd.note;
        }

        private void SelectWardrobe(int lv)
        {
            _pc.SetLobbyArmorLevel(lv);
            _btnWdLv1.GetComponent<Image>().color = (lv == 1) ? new Color(0.18f, 0.48f, 0.88f, 0.95f) : new Color(0.20f, 0.24f, 0.30f, 0.90f);
            _btnWdLv3.GetComponent<Image>().color = (lv == 3) ? new Color(0.92f, 0.68f, 0.14f, 0.95f) : new Color(0.20f, 0.24f, 0.30f, 0.90f);
        }

        private void BuildCombatHUD(Transform root)
        {
            _hudRoot = new GameObject("CombatHUD");
            _hudRoot.transform.SetParent(root, false);
            RectTransform hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            // 1:1 Square Circular Scope Overlay + Left/Right Black Letterbox Masks (fixes oval stretching!)
            RectTransform ml = ErangelUIFactory.MakePanel(_hudRoot.transform, "ScopeMaskL", new Color(0.01f, 0.01f, 0.02f, 0.98f),
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(-540f, 0f), new Vector2(960f, 0f), false);
            ml.GetComponent<Image>().raycastTarget = false; _scopeMaskL = ml.gameObject; _scopeMaskL.SetActive(false);

            RectTransform mr = ErangelUIFactory.MakePanel(_hudRoot.transform, "ScopeMaskR", new Color(0.01f, 0.01f, 0.02f, 0.98f),
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(540f, 0f), new Vector2(960f, 0f), false);
            mr.GetComponent<Image>().raycastTarget = false; _scopeMaskR = mr.gameObject; _scopeMaskR.SetActive(false);

            GameObject scGo = new GameObject("ScopeOverlay");
            scGo.transform.SetParent(_hudRoot.transform, false);
            RectTransform scRt = scGo.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0.5f); scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.anchoredPosition = Vector2.zero; scRt.sizeDelta = new Vector2(1080f, 1080f);
            _scopeOverlay = scGo.AddComponent<RawImage>();
            _scopeOverlay.raycastTarget = false;
            scGo.SetActive(false);

            // Damage red flash overlay
            RectTransform dmgRt = ErangelUIFactory.MakePanel(_hudRoot.transform, "DamageFlash", new Color(0.85f, 0.08f, 0.08f, 0f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
            _damageFlash = dmgRt.GetComponent<Image>();
            _damageFlash.raycastTarget = false;

            // ESP Overlay container (20 pooled boxes)
            Transform espRoot = new GameObject("ESPOverlay").transform;
            espRoot.SetParent(_hudRoot.transform, false);
            RectTransform ert = espRoot.gameObject.AddComponent<RectTransform>();
            ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one;
            ert.offsetMin = Vector2.zero; ert.offsetMax = Vector2.zero;
            // Visible Aimbot / Bullet-Track FOV Circle centered on crosshair
            _fovCircleRt = ErangelUIFactory.MakePanel(espRoot, "FovCircle", new Color(0.92f, 0.45f, 1f, 0.55f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f), false);
            _fovCircleRt.GetComponent<Image>().sprite = ErangelUIFactory.SpriteCircleRing;
            _fovCircleRt.GetComponent<Image>().raycastTarget = false;
            _fovCircleRt.gameObject.SetActive(false);

            _backWarnText = ErangelUIFactory.MakeText(espRoot, "BackWarn", "", 22, new Color(1f, 0.26f, 0.22f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(460f, 34f), true);

            for (int i = 0; i < 18; i++)
            {
                // Hollow 4-edge crisp wireframe ESP Box
                GameObject bgo = new GameObject("ESP_" + i);
                bgo.transform.SetParent(espRoot, false);
                RectTransform box = bgo.AddComponent<RectTransform>();
                box.anchorMin = new Vector2(0.5f, 0.5f); box.anchorMax = new Vector2(0.5f, 0.5f);
                box.sizeDelta = new Vector2(46f, 84f);

                Image top = ErangelUIFactory.MakePanel(box, "T", Color.red, new Vector2(0,1), new Vector2(1,1), new Vector2(0.5f,1), Vector2.zero, new Vector2(0, 2.5f), false).GetComponent<Image>();
                Image bot = ErangelUIFactory.MakePanel(box, "B", Color.red, new Vector2(0,0), new Vector2(1,0), new Vector2(0.5f,0), Vector2.zero, new Vector2(0, 2.5f), false).GetComponent<Image>();
                Image lft = ErangelUIFactory.MakePanel(box, "L", Color.red, new Vector2(0,0), new Vector2(0,1), new Vector2(0,0.5f), Vector2.zero, new Vector2(2.5f, 0), false).GetComponent<Image>();
                Image rgt = ErangelUIFactory.MakePanel(box, "R", Color.red, new Vector2(1,0), new Vector2(1,1), new Vector2(1,0.5f), Vector2.zero, new Vector2(2.5f, 0), false).GetComponent<Image>();
                top.raycastTarget = bot.raycastTarget = lft.raycastTarget = rgt.raycastTarget = false;

                // Vertical Health Bar on left edge of ESP box
                RectTransform espHpBg = ErangelUIFactory.MakePanel(box, "HpBg", new Color(0f, 0f, 0f, 0.7f), new Vector2(0,0), new Vector2(0,1), new Vector2(1,0.5f), new Vector2(-4f, 0f), new Vector2(4f, 0), false);
                espHpBg.GetComponent<Image>().raycastTarget = false;
                Image hpF = ErangelUIFactory.MakePanel(espHpBg, "HpF", new Color(0.22f, 0.98f, 0.35f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, false).GetComponent<Image>();
                hpF.type = Image.Type.Filled; hpF.fillMethod = Image.FillMethod.Vertical; hpF.raycastTarget = false;

                Text lbl = ErangelUIFactory.MakeText(box, "Lbl", "", 15, Color.white, TextAnchor.LowerCenter,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 16f), new Vector2(220f, 22f), true);

                // Top-Center Snapline Ray
                RectTransform lineRt = ErangelUIFactory.MakePanel(espRoot, "Ray_" + i, new Color(1f, 0.25f, 0.25f, 0.72f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(100f, 1.8f), false);
                lineRt.GetComponent<Image>().raycastTarget = false;

                bgo.SetActive(false);
                lineRt.gameObject.SetActive(false);
                RectTransform headDot = ErangelUIFactory.MakePanel(box, "HeadDot", new Color(1f, 0.16f, 0.22f, 0.96f),
                    new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f), false);
                headDot.GetComponent<Image>().sprite = ErangelUIFactory.SpriteCircle;
                headDot.GetComponent<Image>().raycastTarget = false;

                _espBoxes.Add(box);
                _espEdges.Add(new Image[] { top, bot, lft, rgt });
                _espHpFills.Add(hpF);
                _espLines.Add(lineRt);
                _espLabels.Add(lbl);
                // Real Stick-Figure Skeleton inside ESP box (Neck, Spine, Shoulders, Arms, Legs)
                GameObject skRoot = new GameObject("Skel");
                skRoot.transform.SetParent(box, false);
                RectTransform skRt = skRoot.AddComponent<RectTransform>();
                skRt.anchorMin = Vector2.zero; skRt.anchorMax = Vector2.one;
                skRt.offsetMin = Vector2.zero; skRt.offsetMax = Vector2.zero;
                Color skCol = new Color(1f, 0.96f, 0.40f, 0.92f);
                // Spine
                ErangelUIFactory.MakePanel(skRt, "Spine", skCol, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f), false).GetComponent<Image>().raycastTarget = false;
                // Shoulders
                ErangelUIFactory.MakePanel(skRt, "Shld", skCol, new Vector2(0.18f, 0.74f), new Vector2(0.82f, 0.74f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 2f), false).GetComponent<Image>().raycastTarget = false;
                // Left Arm & Right Arm
                ErangelUIFactory.MakePanel(skRt, "ArmL", skCol, new Vector2(0.18f, 0.46f), new Vector2(0.18f, 0.74f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f), false).GetComponent<Image>().raycastTarget = false;
                ErangelUIFactory.MakePanel(skRt, "ArmR", skCol, new Vector2(0.82f, 0.46f), new Vector2(0.82f, 0.74f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f), false).GetComponent<Image>().raycastTarget = false;
                // Pelvis + Legs
                ErangelUIFactory.MakePanel(skRt, "Pelv", skCol, new Vector2(0.28f, 0.42f), new Vector2(0.72f, 0.42f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 2f), false).GetComponent<Image>().raycastTarget = false;
                ErangelUIFactory.MakePanel(skRt, "LegL", skCol, new Vector2(0.28f, 0.04f), new Vector2(0.28f, 0.42f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f), false).GetComponent<Image>().raycastTarget = false;
                ErangelUIFactory.MakePanel(skRt, "LegR", skCol, new Vector2(0.72f, 0.04f), new Vector2(0.72f, 0.42f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f), false).GetComponent<Image>().raycastTarget = false;
                skRoot.SetActive(false);

                _espHeadDots.Add(headDot);
                _espSkelRoots.Add(skRoot);
            }
            for (int w = 0; w < 24; w++)
            {
                Text wl = ErangelUIFactory.MakeText(espRoot, "WorldESP_" + w, "", 16, new Color(0.28f, 0.92f, 1f), TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 26f), true);
                wl.horizontalOverflow = HorizontalWrapMode.Overflow;
                wl.verticalOverflow = VerticalWrapMode.Overflow;
                wl.gameObject.SetActive(false);
                _espWorldLabels.Add(wl);
            }

            // Center Crosshair & Hitmarker
            _crosshairRoot = new GameObject("Crosshair");
            _crosshairRoot.transform.SetParent(_hudRoot.transform, false);
            RectTransform crt = _crosshairRoot.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(40f, 40f);
            _chTop = ErangelUIFactory.MakePanel(crt, "Top", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(3f, 12f), false); _chTop.GetComponent<Image>().raycastTarget = false;
            _chBot = ErangelUIFactory.MakePanel(crt, "Bot", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(3f, 12f), false); _chBot.GetComponent<Image>().raycastTarget = false;
            _chLft = ErangelUIFactory.MakePanel(crt, "Lft", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14f, 0f), new Vector2(12f, 3f), false); _chLft.GetComponent<Image>().raycastTarget = false;
            _chRgt = ErangelUIFactory.MakePanel(crt, "Rgt", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(12f, 3f), false); _chRgt.GetComponent<Image>().raycastTarget = false;

            _hitmarkerText = ErangelUIFactory.MakeText(_hudRoot.transform, "Hitmarker", "×", 44, new Color(1f, 0.25f, 0.2f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f), true);
            _hitmarkerText.gameObject.SetActive(false);
            for (int p = 0; p < _dmgPopTexts.Length; p++)
            {
                _dmgPopTexts[p] = ErangelUIFactory.MakeText(_hudRoot.transform, "DmgPop_" + p, "", 24, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 36f), true);
                _dmgPopTexts[p].gameObject.SetActive(false);
            }
            // Directional red damage indicator pivoting around center crosshair
            GameObject hdp = new GameObject("HitDirPivot"); hdp.transform.SetParent(_hudRoot.transform, false);
            _hitDirPivot = hdp.AddComponent<RectTransform>();
            _hitDirPivot.anchorMin = new Vector2(0.5f, 0.5f); _hitDirPivot.anchorMax = new Vector2(0.5f, 0.5f);
            _hitDirPivot.anchoredPosition = Vector2.zero; _hitDirPivot.sizeDelta = new Vector2(220f, 220f);
            RectTransform hda = ErangelUIFactory.MakePanel(_hitDirPivot, "HitArc", new Color(0.96f, 0.16f, 0.14f, 0f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(86f, 14f), true);
            _hitDirArc = hda.GetComponent<Image>(); _hitDirArc.raycastTarget = false;

            // Peacekeeper Elite 360-Degree Around-Crosshair Sound Visualization Ring (Footsteps / Gunshots / Vehicles!)
            Transform soundRingRoot = new GameObject("SoundVisRing").transform;
            soundRingRoot.SetParent(_hudRoot.transform, false);
            RectTransform srRt = soundRingRoot.gameObject.AddComponent<RectTransform>();
            srRt.anchorMin = new Vector2(0.5f, 0.5f); srRt.anchorMax = new Vector2(0.5f, 0.5f);
            srRt.anchoredPosition = Vector2.zero; srRt.sizeDelta = new Vector2(410f, 410f);
            for (int si = 0; si < 10; si++)
            {
                GameObject piv = new GameObject("SndArc_" + si);
                piv.transform.SetParent(srRt, false);
                RectTransform prt = piv.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(410f, 410f);

                RectTransform arc = ErangelUIFactory.MakePanel(prt, "Arc", new Color(1f, 0.48f, 0.12f, 0.90f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(74f, 10f), false);
                Image arcImg = arc.GetComponent<Image>(); arcImg.raycastTarget = false;
                Text ic = ErangelUIFactory.MakeText(prt, "Icon", "足", 16, new Color(1f, 0.68f, 0.20f), TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(48f, 24f), true);
                ic.horizontalOverflow = HorizontalWrapMode.Overflow;
                piv.SetActive(false);
                _ringSoundPivots.Add(prt);
                _ringSoundArcs.Add(arcImg);
                _ringSoundIcons.Add(ic);
            }

            // Top-Left: 剩余 | 击杀
            RectTransform tl1 = ErangelUIFactory.MakePanel(_hudRoot.transform, "AliveChip", new Color(0.06f, 0.08f, 0.12f, 0.78f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(138f, 52f), true);
            _aliveText = ErangelUIFactory.MakeText(tl1, "AliveTxt", "剩余 36", 22, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            RectTransform tl2 = ErangelUIFactory.MakePanel(_hudRoot.transform, "KillChip", new Color(0.06f, 0.08f, 0.12f, 0.78f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(172f, -20f), new Vector2(128f, 52f), true);
            _killText = ErangelUIFactory.MakeText(tl2, "KillTxt", "击杀 0", 22, new Color(0.98f, 0.78f, 0.18f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            RectTransform tl3 = ErangelUIFactory.MakePanel(_hudRoot.transform, "FpsChip", new Color(0.06f, 0.08f, 0.12f, 0.74f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(310f, -20f), new Vector2(106f, 52f), true);
            _topFpsChip = ErangelUIFactory.MakeText(tl3, "TopFps", "60 FPS", 19, new Color(0.45f, 0.96f, 0.62f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Kill Feed below Top-Left
            _killFeedText = ErangelUIFactory.MakeText(_hudRoot.transform, "KillFeed", "", 19, new Color(1f, 0.94f, 0.78f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -150f), new Vector2(430f, 120f), true);

            // Top-Center: Global Strip + Compass + Dynamic Island
            _globalStripText = ErangelUIFactory.MakeText(_hudRoot.transform, "GlobalStrip", "全图人数: 36 · 附近真人: 0 · 队伍: 12", 18, new Color(0.90f, 0.94f, 0.98f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(520f, 28f), true);

            RectTransform compBg = ErangelUIFactory.MakePanel(_hudRoot.transform, "CompassBg", new Color(0.04f, 0.06f, 0.10f, 0.65f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(420f, 38f), true);
            _compassText = ErangelUIFactory.MakeText(compBg, "CompassTxt", "NW  ·  N 0°  ·  NE", 21, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            RectTransform diBg = ErangelUIFactory.MakePanel(_hudRoot.transform, "DynamicIsland", new Color(0.02f, 0.02f, 0.04f, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(150f, 36f), true);
            _dynamicIslandGo = diBg.gameObject;
            _dynamicIslandText = ErangelUIFactory.MakeText(diBg, "DiTxt", "0 近敌", 19, new Color(0.98f, 0.78f, 0.22f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Top-Right: Cheat + Settings + Live Minimap + Zone Timer
            Button chHudBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnCheat", "PRO 内核", 19, new Color(0.08f, 0.14f, 0.24f, 0.90f), new Color(0.28f, 0.95f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-342f, -20f), new Vector2(122f, 48f), ToggleCheatDrawer);
            _cheatHudBtnText = chHudBtn.GetComponentInChildren<Text>();
            _cheatHudBtnBg = chHudBtn.GetComponent<Image>();
            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnSettings", "设置", 20, new Color(0.10f, 0.14f, 0.20f, 0.85f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-235f, -20f), new Vector2(90f, 48f), ToggleSettingsDrawer);

            RectTransform mmFrame = ErangelUIFactory.MakePanel(_hudRoot.transform, "MinimapFrame", new Color(0.05f, 0.08f, 0.12f, 0.88f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(204f, 232f), true);
            GameObject mmImgGo = new GameObject("MinimapImg");
            mmImgGo.transform.SetParent(mmFrame, false);
            RectTransform mmImgRt = mmImgGo.AddComponent<RectTransform>();
            mmImgRt.anchorMin = new Vector2(0.5f, 1f); mmImgRt.anchorMax = new Vector2(0.5f, 1f);
            mmImgRt.pivot = new Vector2(0.5f, 1f); mmImgRt.anchoredPosition = new Vector2(0f, -8f);
            mmImgRt.sizeDelta = new Vector2(188f, 188f);
            _minimapImg = mmImgGo.AddComponent<RawImage>();
            Button mmBtn = mmImgGo.AddComponent<Button>();
            mmBtn.onClick.AddListener(() => { ErangelAudioSystem.Instance?.PlayClick(); _fullMapModal.SetActive(true); });

            // Authentic Peacekeeper Elite Center Player Vision Cone + Dot on Zoomed Minimap
            GameObject coneGo = new GameObject("MMVisionCone");
            coneGo.transform.SetParent(mmImgRt, false);
            _mmPlayerCone = coneGo.AddComponent<RectTransform>();
            _mmPlayerCone.anchorMin = new Vector2(0.5f, 0.5f); _mmPlayerCone.anchorMax = new Vector2(0.5f, 0.5f);
            _mmPlayerCone.anchoredPosition = Vector2.zero; _mmPlayerCone.sizeDelta = new Vector2(46f, 46f);
            // Translucent white forward vision beam
            RectTransform beamL = ErangelUIFactory.MakePanel(_mmPlayerCone, "BeamL", new Color(1f, 1f, 1f, 0.34f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(16f, 26f), false);
            beamL.GetComponent<Image>().raycastTarget = false;
            RectTransform pDot = ErangelUIFactory.MakePanel(_mmPlayerCone, "PDot", new Color(1f, 0.88f, 0.22f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), false);
            pDot.GetComponent<Image>().sprite = ErangelUIFactory.SpriteCircle;
            pDot.GetComponent<Image>().raycastTarget = false;

            // Peacekeeper Elite Minimap Orange Sound Icons Pool (Footsteps / Gunshots / Vehicles!)
            for (int mi = 0; mi < 10; mi++)
            {
                RectTransform sp = ErangelUIFactory.MakePanel(mmImgRt, "MMSnd_" + mi, new Color(1f, 0.42f, 0.10f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), false);
                Image sbg = sp.GetComponent<Image>(); sbg.sprite = ErangelUIFactory.SpriteCircle; sbg.raycastTarget = false;
                Text st = ErangelUIFactory.MakeText(sp, "T", "足", 12, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
                sp.gameObject.SetActive(false);
                _mmSoundPivots.Add(sp);
                _mmSoundBgs.Add(sbg);
                _mmSoundTexts.Add(st);
            }

            _regionText = ErangelUIFactory.MakeText(mmFrame, "RegionTxt", "P城 Pochinki", 16, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 18f), new Vector2(-20f, 24f), true);
            RectTransform ztBg = ErangelUIFactory.MakePanel(_hudRoot.transform, "ZoneTimerBg", new Color(0.05f, 0.08f, 0.14f, 0.80f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -258f), new Vector2(204f, 32f), true);
            _zoneTimerText = ErangelUIFactory.MakeText(ztBg, "ZoneTimer", "第1圈 980m", 17, new Color(0.55f, 0.84f, 1f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Center Banner & Cast Bar
            _centerBanner = ErangelUIFactory.MakeText(_hudRoot.transform, "Banner", "", 30, new Color(1f, 0.88f, 0.30f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(780f, 52f), true);

            RectTransform cw = ErangelUIFactory.MakePanel(_hudRoot.transform, "CastWrap", new Color(0.05f, 0.08f, 0.12f, 0.86f),
                new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 56f), true);
            _castWrap = cw.gameObject;
            _castLabel = ErangelUIFactory.MakeText(cw, "CastLbl", "正在使用急救包...", 19, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(0f, 26f), true);
            RectTransform cbg = ErangelUIFactory.MakePanel(cw, "CastBg", new Color(0.2f, 0.24f, 0.3f, 0.9f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-24f, 12f), false);
            RectTransform cfill = ErangelUIFactory.MakePanel(cbg, "CastFill", new Color(0.22f, 0.86f, 0.45f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, false);
            _castFill = cfill.GetComponent<Image>();
            _castFill.type = Image.Type.Filled; _castFill.fillMethod = Image.FillMethod.Horizontal;
            _castWrap.SetActive(false);

            // Bottom-Left: Multi-touch Virtual Joystick + Left Fire + Backpack + TPP/FPP
            RectTransform joyBg = ErangelUIFactory.MakePanel(_hudRoot.transform, "JoystickBase", new Color(0.08f, 0.12f, 0.18f, 0.45f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(210f, 256f), new Vector2(210f, 210f), false);
            joyBg.GetComponent<Image>().sprite = ErangelUIFactory.SpriteCircleRing;
            RectTransform joyKnob = ErangelUIFactory.MakePanel(joyBg, "JoystickKnob", new Color(0.95f, 0.96f, 0.98f, 0.78f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f), false);
            joyKnob.GetComponent<Image>().sprite = ErangelUIFactory.SpriteCircle;
            joyKnob.GetComponent<Image>().raycastTarget = false;
            Joystick = joyBg.gameObject.AddComponent<TouchJoystick>();
            Joystick.knob = joyKnob;
            Joystick.maxRadius = 74f;

            FireLeftBtn = ErangelUIFactory.MakeHoldCircleButton(_hudRoot.transform, "BtnFireLeft", "开火", 22,
                new Color(0.90f, 0.32f, 0.18f, 0.72f), Color.white, new Vector2(0f, 0f), new Vector2(120f, 440f), 108f);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnBag", "背包", 20, new Color(0.08f, 0.12f, 0.18f, 0.74f), Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(96f, 66f), new Vector2(92f, 92f), OpenBagModal, true);

            Button tppBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnTPP", "第一人称", 17, new Color(0.08f, 0.12f, 0.18f, 0.74f), Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(204f, 66f), new Vector2(92f, 92f), () => _pc.ToggleFPP(), true);
            _tppLblText = tppBtn.GetComponentInChildren<Text>();

            // Bottom-Center: Quick Med | 3 Weapon Cards | Quick Grenade + Energy + Armor + HP Bar
            RectTransform bc = ErangelUIFactory.MakePanel(_hudRoot.transform, "BottomCenter", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(820f, 178f), false);
            bc.GetComponent<Image>().raycastTarget = false;

            Button medBtn = ErangelUIFactory.MakeButton(bc, "BtnMed", "打药\n2", 18, new Color(0.10f, 0.14f, 0.20f, 0.80f), new Color(0.65f, 1f, 0.75f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(88f, 88f), () => _pc.UseMedkit(), true);
            _medCntText = medBtn.GetComponentInChildren<Text>();

            for (int i = 0; i < 3; i++)
            {
                int slotIdx = i;
                RectTransform card = ErangelUIFactory.MakePanel(bc, "WpnSlot_" + i, new Color(0.08f, 0.11f, 0.16f, 0.80f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f + i * 176f, -4f), new Vector2(168f, 84f), true);
                _wpnCardBgs[i] = card.GetComponent<Image>();
                Button sb = card.gameObject.AddComponent<Button>();
                sb.onClick.AddListener(() => { ErangelAudioSystem.Instance?.PlayClick(); _pc.SwitchWeaponSlot(slotIdx); });
                _wpnNameTexts[i] = ErangelUIFactory.MakeText(card, "WName", "M416", 20, Color.white, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(10f, -20f), new Vector2(0f, 28f), true);
                _wpnAmmoTexts[i] = ErangelUIFactory.MakeText(card, "WAmmo", "30/150", 17, new Color(0.98f, 0.82f, 0.28f), TextAnchor.UpperRight,
                    new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -20f), new Vector2(0f, 28f), true);
                _wpnSubTexts[i] = ErangelUIFactory.MakeText(card, "WSub", "红点 · 突击步枪", 15, new Color(0.75f, 0.82f, 0.90f), TextAnchor.LowerLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 18f), new Vector2(-16f, 24f), false);
            }

            // Legacy duplicate BtnFrag/BtnThrowKind removed — unified Peacekeeper Elite ErangelThrowableSystem active

            // Energy Bar (4-segment orange-gold)
            RectTransform enBg = ErangelUIFactory.MakePanel(bc, "EnergyBg", new Color(0.08f, 0.10f, 0.14f, 0.85f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(45f, 52f), new Vector2(440f, 12f), false);
            RectTransform enFill = ErangelUIFactory.MakePanel(enBg, "EnergyFill", new Color(0.98f, 0.62f, 0.12f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, false);
            _energyFill = enFill.GetComponent<Image>();
            _energyFill.type = Image.Type.Filled; _energyFill.fillMethod = Image.FillMethod.Horizontal;

            // Armor badges + HP bar
            _helmBadge = ErangelUIFactory.MakeText(bc, "HelmB", "头1", 18, new Color(0.70f, 0.90f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 24f), new Vector2(56f, 34f), true);
            _vestBadge = ErangelUIFactory.MakeText(bc, "VestB", "甲1", 18, new Color(0.70f, 0.90f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(148f, 24f), new Vector2(56f, 34f), true);
            _bagBadge = ErangelUIFactory.MakeText(bc, "BagB", "包1", 18, new Color(0.98f, 0.84f, 0.45f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(200f, 24f), new Vector2(56f, 34f), true);

            RectTransform hpBg = ErangelUIFactory.MakePanel(bc, "HpBg", new Color(0.10f, 0.12f, 0.16f, 0.88f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(45f, 10f), new Vector2(440f, 34f), true);
            RectTransform hpFill = ErangelUIFactory.MakePanel(hpBg, "HpFill", new Color(0.92f, 0.96f, 0.94f, 0.95f),
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, false);
            _hpFill = hpFill.GetComponent<Image>();
            _hpFill.type = Image.Type.Filled; _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpText = ErangelUIFactory.MakeText(hpBg, "HpTxt", "100 / 100", 20, new Color(0.08f, 0.10f, 0.12f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Bottom-Right: Peacekeeper Elite Tactical Circular Buttons
            Color btnDark = new Color(0.08f, 0.11f, 0.16f, 0.72f);
            FireRightBtn = ErangelUIFactory.MakeHoldCircleButton(_hudRoot.transform, "BtnFireRight", "开火\n压枪", 24,
                new Color(0.92f, 0.34f, 0.16f, 0.82f), Color.white, new Vector2(1f, 0f), new Vector2(-150f, 220f), 146f);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnADS", "开镜", 22, new Color(0.12f, 0.24f, 0.38f, 0.82f), Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-110f, 392f), new Vector2(104f, 104f), () => _pc.ToggleADS(), true);

            Button scpBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnScope", "红点", 19, btnDark, new Color(0.98f, 0.84f, 0.32f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-232f, 392f), new Vector2(88f, 88f), () => _pc.CycleScope(), true);
            _scopeBtnText = scpBtn.GetComponentInChildren<Text>();

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnReload", "换弹", 20, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-310f, 260f), new Vector2(92f, 92f), () => _pc.StartReload(), true);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnJump", "跳跃", 20, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-92f, 82f), new Vector2(92f, 92f), () => _pc.Jump(), true);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnCrouch", "下蹲", 20, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-202f, 82f), new Vector2(88f, 88f), () => _pc.ToggleCrouch(), true);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnProne", "趴下", 20, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-304f, 82f), new Vector2(88f, 88f), () => _pc.ToggleProne(), true);

            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnLeanL", "左探", 18, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-420f, 392f), new Vector2(78f, 78f), () => _pc.ToggleLean(-1), true);
            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnLeanR", "右探", 18, btnDark, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-334f, 392f), new Vector2(78f, 78f), () => _pc.ToggleLean(1), true);

            // Loot Drawer Trigger + Drive Vehicle Button
            ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnLoot", "拾取", 20, new Color(0.86f, 0.62f, 0.14f, 0.85f), Color.black,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-418f, 260f), new Vector2(88f, 88f), ToggleLootDrawer, true);

            Button drvBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnDrive", "驾驶", 20, new Color(0.16f, 0.62f, 0.36f, 0.90f), Color.white,
                new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.5f), new Vector2(210f, 0f), new Vector2(118f, 56f), () => _pc.ToggleVehicle(), false);
            _driveBtnGo = drvBtn.gameObject;
            _driveBtnGo.SetActive(false);

            // Parachute Drop Button & Manual Open Chute Button
            Button dropBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnDrop", "跳伞", 26, new Color(0.96f, 0.76f, 0.14f, 0.96f), Color.black,
                new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 68f), () => _pc.JumpFromPlane());
            _dropBtnGo = dropBtn.gameObject;
            _dropBtnGo.SetActive(false);

            Button openChuteBtn = ErangelUIFactory.MakeButton(_hudRoot.transform, "BtnOpenChute", "开伞", 24, new Color(0.96f, 0.78f, 0.16f, 0.95f), Color.black,
                new Vector2(1f, 0.42f), new Vector2(1f, 0.42f), new Vector2(0.5f, 0.5f), new Vector2(-150f, 0f), new Vector2(112f, 112f), () => _pc.ManualOpenChute(), true);
            _openChuteBtnGo = openChuteBtn.gameObject;
            _openChuteBtnGo.SetActive(false);

            // Authentic Peacekeeper Elite Borderless Skydive Speedometer + Vertical 1200m Altitude Scale!
            RectTransform altRt = ErangelUIFactory.MakePanel(_hudRoot.transform, "AltMeter", new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0.56f), new Vector2(0f, 0.56f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(265f, 310f), false);
            altRt.GetComponent<Image>().raycastTarget = false;
            _altMeterGo = altRt.gameObject;

            // Left: Bold Peacekeeper Elite Live Speed Readout (e.g. "234" + "km/h" + flight mode)
            _altSpdText = ErangelUIFactory.MakeText(altRt, "AltSpdBig", "126", 54, Color.white, TextAnchor.MiddleRight,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, 22f), new Vector2(142f, 64f), true);
            _altSpdText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _altSpdText.verticalOverflow = VerticalWrapMode.Overflow;
            ErangelUIFactory.MakeText(altRt, "AltUnit", "km/h", 18, new Color(0.88f, 0.92f, 0.98f, 0.92f), TextAnchor.MiddleRight,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, -18f), new Vector2(142f, 26f), true);
            _altModeText = ErangelUIFactory.MakeText(altRt, "AltMode", "平飞滑翔", 16, new Color(1f, 0.88f, 0.36f), TextAnchor.MiddleRight,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, -44f), new Vector2(148f, 24f), true);

            // Right: Slender White Vertical Altitude Track (0m ~ 1200m)
            RectTransform track = ErangelUIFactory.MakePanel(altRt, "AltTrack", new Color(1f, 1f, 1f, 0.36f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(168f, 0f), new Vector2(4f, 270f), false);
            track.GetComponent<Image>().raycastTarget = false;

            // Highlighted Parachute Zone (0m ~ 220m => 49.5px from bottom)
            RectTransform chuteZone = ErangelUIFactory.MakePanel(track, "ChuteZone", new Color(1f, 0.86f, 0.25f, 0.55f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(6f, 50f), false);
            chuteZone.GetComponent<Image>().raycastTarget = false;

            // Tick marks at 1200m, 800m, 400m, 0m
            for (int t = 0; t <= 3; t++)
            {
                RectTransform tk = ErangelUIFactory.MakePanel(track, "Tick_" + t, new Color(1f, 1f, 1f, 0.72f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, t * 90f), new Vector2(14f, 2f), false);
                tk.GetComponent<Image>().raycastTarget = false;
            }

            // 220m Forced Auto-Chute White/Gold Horizontal Line
            RectTransform chuteLine = ErangelUIFactory.MakePanel(track, "ChuteLine", new Color(1f, 0.86f, 0.24f, 0.98f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(28f, 3.5f), false);
            chuteLine.GetComponent<Image>().raycastTarget = false;
            Text chuteLbl = ErangelUIFactory.MakeText(track, "ChuteLineLbl", "开伞 220m", 13, new Color(1f, 0.90f, 0.42f), TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(54f, 50f), new Vector2(86f, 20f), true);
            chuteLbl.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Moving Bright White Altitude Pointer + Live Altitude Readout attached right beside it!
            _altMarkerRt = ErangelUIFactory.MakePanel(track, "AltMarker", Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(20f, 6f), false);
            _altMarkerRt.GetComponent<Image>().raycastTarget = false;
            _altValText = ErangelUIFactory.MakeText(_altMarkerRt, "AltVal", "1200m", 20, Color.white, TextAnchor.MiddleLeft,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(46f, 0f), new Vector2(82f, 28f), true);
            _altValText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _altMeterGo.SetActive(false);

            // Floating White 3D Aerial City Name Labels (visible during Plane Flight, Skydive & Parachute!)
            Transform aerialRoot = new GameObject("AerialCityLabels").transform;
            aerialRoot.SetParent(_hudRoot.transform, false);
            RectTransform aert = aerialRoot.gameObject.AddComponent<RectTransform>();
            aert.anchorMin = Vector2.zero; aert.anchorMax = Vector2.one;
            aert.offsetMin = Vector2.zero; aert.offsetMax = Vector2.zero;
            for (int i = 0; i < ErangelData.Cities.Count; i++)
            {
                Text cl = ErangelUIFactory.MakeText(aerialRoot, "AerialCity_" + i, ErangelData.Cities[i].name, 23, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 68f), true);
                cl.horizontalOverflow = HorizontalWrapMode.Overflow;
                cl.verticalOverflow = VerticalWrapMode.Overflow;
                Outline ol = cl.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0f, 0f, 0f, 0.85f);
                ol.effectDistance = new Vector2(1.6f, -1.6f);
                cl.gameObject.SetActive(false);
                _aerialCityLabels.Add(cl);
            }

            // Vehicle HUD
            RectTransform vRt = ErangelUIFactory.MakePanel(_hudRoot.transform, "VehHud", new Color(0.05f, 0.08f, 0.12f, 0.86f),
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 68f), true);
            _vehHudGo = vRt.gameObject;
            _vehInfoText = ErangelUIFactory.MakeText(vRt, "VehInfo", "UAZ-469 越野吉普   0 km/h   油 80%", 20, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(16f, 0f), Vector2.zero, true);
            ErangelUIFactory.MakeButton(vRt, "BtnRefuel", "加油", 18, new Color(0.75f, 0.18f, 0.16f, 0.92f), Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-108f, 0f), new Vector2(84f, 46f), () => _pc.RefuelVehicle());
            ErangelUIFactory.MakeButton(vRt, "BtnExitVeh", "下车", 18, new Color(0.22f, 0.28f, 0.36f, 0.92f), Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(84f, 46f), () => _pc.ToggleVehicle());
            _vehHudGo.SetActive(false);
        }

        private void BuildModals(Transform root)
        {
            // 1. Upgraded 6-Tab 42-Feature Cyber-Glass PRO MAX Mod Menu (ERANGEL PRO MAX · 终极直装内核)
            RectTransform chRt = ErangelUIFactory.MakePanel(root, "CheatDrawer", new Color(0.04f, 0.06f, 0.11f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 570f), true);
            _cheatDrawer = chRt.gameObject;

            // Top neon cyan-gold dual gradient bar
            ErangelUIFactory.MakePanel(chRt, "AccentTop", new Color(0.14f, 0.92f, 1f, 0.96f),
                new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 4f), false);
            ErangelUIFactory.MakePanel(chRt, "AccentTopR", new Color(0.98f, 0.78f, 0.18f, 0.96f),
                new Vector2(0.62f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 4f), false);

            // Header Bar
            RectTransform hdr = ErangelUIFactory.MakePanel(chRt, "ChHdr", new Color(0.07f, 0.10f, 0.17f, 0.97f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(0f, 54f), false);
            ErangelUIFactory.MakeText(hdr, "ChTitle", "ERANGEL PRO MAX  ·  终极直装内核 (42项)", 21, new Color(0.26f, 0.96f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0.66f, 1f), new Vector2(18f, 0f), Vector2.zero, true);
            _cheatHeaderBadge = ErangelUIFactory.MakeText(hdr, "ChBadge", "已开启 0 项", 16, new Color(0.98f, 0.84f, 0.30f), TextAnchor.MiddleRight,
                new Vector2(0.64f, 0f), new Vector2(0.85f, 1f), Vector2.zero, Vector2.zero, true);
            ErangelUIFactory.MakeButton(hdr, "ChClose", "收起 ✕", 16, new Color(0.24f, 0.16f, 0.24f, 0.96f), Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(84f, 34f), () => _cheatDrawer.SetActive(false));

            // Left Vertical Sidebar (6 Tabs!)
            RectTransform side = ErangelUIFactory.MakePanel(chRt, "ChSidebar", new Color(0.05f, 0.08f, 0.13f, 0.97f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 2f), new Vector2(146f, -118f), false);
            string[] tabTitles = new string[] { "绘图透视", "自瞄追踪", "武器魔改", "人物增强", "载具特权", "战局神装" };
            for (int t = 0; t < 6; t++)
            {
                int tabIdx = t;
                Button tb = ErangelUIFactory.MakeButton(side, "ChTab_" + t, tabTitles[t], 17, new Color(0.10f, 0.14f, 0.22f, 0.95f), Color.white,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f - t * 68f), new Vector2(126f, 56f), () => SelectCheatTab(tabIdx));
                _cheatTabBgs[t] = tb.GetComponent<Image>();
                _cheatTabTexts[t] = tb.GetComponentInChildren<Text>();
            }

            // Right Content Area (6 Tab Panels, compact 2-column cards)
            RectTransform bodyArea = ErangelUIFactory.MakePanel(chRt, "ChBody", new Color(0.04f, 0.05f, 0.09f, 0.72f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(73f, 2f), new Vector2(-146f, -118f), false);

            var tabSpecs = new (string key, string title, string sub)[][]
            {
                new[] {
                    ("espBox", "人物方框透视", "500m 露头红/掩体绿"),
                    ("espLine", "人物射线透视", "顶部中心连线锁敌"),
                    ("espInfo", "血条名字枪械", "实时血量手持武器距离"),
                    ("espSkeleton", "人物骨骼 + 头点", "实时绘制四肢骨骼线"),
                    ("backWarn", "360° 背敌预警", "身后近敌红字实时预警"),
                    ("island", "灵动岛近敌雷达", "顶部胶囊显示150m敌数"),
                    ("antenna", "高空冲天红天线", "3D敌人头顶冲天红柱"),
                    ("espMapRadar", "全图小地图雷达", "小地图/大地图全敌红点"),
                    ("espVehicle", "载具透视显示", "全图载具名称与距离"),
                    ("espLoot", "空投/神装透视", "空投箱与AWM/三级套")
                },
                new[] {
                    ("aimbot", "智能自瞄锁敌", "开火/开镜自动锁敌"),
                    ("track", "子弹追踪 (魔术)", "FOV圈内弹道自动拐弯"),
                    ("fullMapTrack", "全图追踪 1200m", "无视距离全屏自动追踪"),
                    ("area", "范围伤害 (大头)", "3.5倍命中半径擦边必中"),
                    ("wallbang", "无视掩体穿墙", "子弹穿透建筑山体命中"),
                    ("norecoil", "无后座 + 聚点", "0后坐力0扩散激光枪"),
                    ("aimPart", "锁敌部位切换", "头/胸/智能循环"),
                    ("fovTier", "FOV 自瞄范围圈", "隐藏/80/140/220/340")
                },
                new[] {
                    ("infammo", "无限子弹免换弹", "弹匣永不消耗免换弹"),
                    ("fireRateTier", "超级射速倍率", "1.0x/1.8x狂暴/3.0x加特林"),
                    ("oneShotKill", "一枪秒杀 (5倍伤)", "任意枪械一发直接淘汰"),
                    ("noBoltDelay", "狙击连发无栓动", "AWM/98K极速连发"),
                    ("infNadeInstant", "无限手雷 + 瞬爆", "无限雷且落地0.25s瞬爆"),
                    ("noScopeSway", "开镜零呼吸抖动", "高倍镜稳如泰山")
                },
                new[] {
                    ("god", "锁血无敌 (上帝)", "免疫枪伤爆炸与毒圈"),
                    ("speedTier", "人物移速倍率", "1.0x~3.5x多档疾跑"),
                    ("highJump", "超级高跳 2.5x", "一步登天直上房顶"),
                    ("flyMode", "空中飞天漫步", "无视重力3D自由飞行"),
                    ("noclipWall", "人物穿墙 (幽灵)", "无视建筑墙体自由穿梭"),
                    ("fovViewTier", "广角平板视角", "标准64°/广角82°/平板98°"),
                    ("freezeZone", "永不缩毒 (冻结)", "冻结安全区停止缩圈")
                },
                new[] {
                    ("vehTurbo", "载具涡轮 2.2x", "弹射起步极速狂飙"),
                    ("vehInfFuel", "载具无限燃油", "油量锁定永不耗尽"),
                    ("vehFly", "载具飞天模式", "前推摇杆开车直接上天"),
                    ("vehNoCrash", "载具锁血防撞", "撞墙不减速不抖动"),
                    ("act_veh", "瞬间召唤满油车", "一键传送满油载具到身前")
                },
                new[] {
                    ("act_gear", "一键满配神装", "三级套+M416+AWM 8倍"),
                    ("act_airdrop", "召唤金色空投", "身前立刻空降超级空投"),
                    ("act_magnet", "全图吸物 (95m)", "瞬间吸取周围全部物资"),
                    ("act_zone", "瞬移安全区中心", "一键飞进安全区核心"),
                    ("act_tpEnemy", "瞬移至敌背后", "一键空降最近敌人背后"),
                    ("act_wipe", "全图清敌吃鸡", "瞬间淘汰剩余敌人吃鸡")
                }
            };

            for (int t = 0; t < 6; t++)
            {
                RectTransform tp = ErangelUIFactory.MakePanel(bodyArea, "TabPanel_" + t, new Color(0f, 0f, 0f, 0f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
                _cheatTabPanels[t] = tp.gameObject;
                var items = tabSpecs[t];
                for (int i = 0; i < items.Length; i++)
                {
                    int col = i % 2;
                    int row = i / 2;
                    float cx = col == 0 ? 12f : 308f;
                    float cy = -12f - row * 82f;
                    RectTransform card = ErangelUIFactory.MakePanel(tp, "Card_" + items[i].key, new Color(0.08f, 0.12f, 0.19f, 0.95f),
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cx, cy), new Vector2(284f, 72f), true);
                    ErangelUIFactory.MakeText(card, "T", items[i].title, 16, Color.white, TextAnchor.UpperLeft,
                        new Vector2(0f, 0.48f), new Vector2(0.66f, 1f), new Vector2(10f, -8f), Vector2.zero, false);
                    ErangelUIFactory.MakeText(card, "S", items[i].sub, 12, new Color(0.62f, 0.74f, 0.86f), TextAnchor.LowerLeft,
                        new Vector2(0f, 0f), new Vector2(0.66f, 0.50f), new Vector2(10f, 8f), Vector2.zero, false);

                    string k = items[i].key;
                    bool isAct = k.StartsWith("act_");
                    Button tb = ErangelUIFactory.MakeButton(card, "Tog_" + k, isAct ? "执行" : "关", 14,
                        isAct ? new Color(0.92f, 0.68f, 0.14f, 0.96f) : new Color(0.18f, 0.22f, 0.30f, 0.96f),
                        isAct ? Color.black : Color.white,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(88f, 38f), () => ToggleCheatKey(k));
                    _cheatBtnLabels[k] = tb.GetComponentInChildren<Text>();
                }
            }

            // Bottom Quick Action Footer
            RectTransform ftr = ErangelUIFactory.MakePanel(chRt, "ChFooter", new Color(0.07f, 0.10f, 0.16f, 0.97f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 58f), false);
            ErangelUIFactory.MakeButton(ftr, "ChAllOn", "★ 一键实战全开", 18, new Color(0.10f, 0.78f, 0.92f, 0.96f), Color.black,
                new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(8f, 0f), new Vector2(-28f, 42f), () => { _pc.Cheat.SetAll(true); RefreshCheatLabels(); });
            ErangelUIFactory.MakeButton(ftr, "ChAllOff", "全部关闭重置", 18, new Color(0.24f, 0.20f, 0.26f, 0.96f), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f), new Vector2(-28f, 42f), () => { _pc.Cheat.SetAll(false); RefreshCheatLabels(); });
            SelectCheatTab(0);
            _cheatDrawer.SetActive(false);

            // 2. Settings Drawer (with Gyroscope + Custom HUD Layout!)
            RectTransform stRt = ErangelUIFactory.MakePanel(root, "SettingsDrawer", new Color(0.06f, 0.09f, 0.14f, 0.95f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-235f, -78f), new Vector2(290f, 468f), true);
            _settingsDrawer = stRt.gameObject;
            _blockingPanels.Add(stRt);
            _blockingPanels.Add(chRt);

            Button gyBtn = ErangelUIFactory.MakeButton(stRt, "BtnGyro", "陀螺仪: 关闭", 19, new Color(0.16f, 0.34f, 0.56f, 0.95f), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(254f, 48f), () => _pc.CycleGyroMode());
            _gyroModeLabel = gyBtn.GetComponentInChildren<Text>();

            Button gysBtn = ErangelUIFactory.MakeButton(stRt, "BtnGyroSens", "陀螺仪灵敏度: 180%", 18, new Color(0.16f, 0.22f, 0.32f, 0.95f), new Color(0.85f, 0.94f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(254f, 44f), () => _pc.CycleGyroSens());
            _gyroSensLabel = gysBtn.GetComponentInChildren<Text>();

            ErangelUIFactory.MakeButton(stRt, "BtnCustomHud", "自定义键位布局", 19, new Color(0.82f, 0.58f, 0.12f, 0.95f), Color.black,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(254f, 48f), EnterHudEditMode);

            Button alBtn = ErangelUIFactory.MakeButton(stRt, "BtnAutoLoot", "自动拾取: 开", 19, new Color(0.16f, 0.22f, 0.30f, 0.95f), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(254f, 46f), () => _pc.ToggleAutoLoot());
            _autoLootLabel = alBtn.GetComponentInChildren<Text>();

            Button mBtn = ErangelUIFactory.MakeButton(stRt, "BtnMute", "音效与音乐: 开", 19, new Color(0.16f, 0.22f, 0.30f, 0.95f), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -234f), new Vector2(254f, 46f), ToggleMute);
            _muteLabel = mBtn.GetComponentInChildren<Text>();

            _fpsText = ErangelUIFactory.MakeText(stRt, "FpsTxt", "当前帧率: 60 FPS", 19, new Color(0.52f, 0.96f, 0.68f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(254f, 36f), true);

            ErangelUIFactory.MakeButton(stRt, "BtnBackLobby", "返回大厅", 20, new Color(0.76f, 0.22f, 0.20f, 0.94f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(254f, 52f), () => { _settingsDrawer.SetActive(false); _pc.ReturnToLobby(); });
            _settingsDrawer.SetActive(false);

            // Custom HUD Edit Bar (top-center toolbar when customizing button positions/sizes/alpha)
            RectTransform ebRt = ErangelUIFactory.MakePanel(root, "HudEditBar", new Color(0.06f, 0.08f, 0.14f, 0.95f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(860f, 118f), true);
            _hudEditBar = ebRt.gameObject;
            _editSelLabel = ErangelUIFactory.MakeText(ebRt, "EditSel", "自定义键位模式：直接拖动任意按键，点击选中后可缩放/调透明度", 19, new Color(0.99f, 0.88f, 0.42f), TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(-20f, 32f), true);
            ErangelUIFactory.MakeButton(ebRt, "EdScaleUp", "放大 +", 18, new Color(0.18f, 0.34f, 0.56f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 14f), new Vector2(124f, 44f), () => ScaleSelectedHud(0.1f));
            ErangelUIFactory.MakeButton(ebRt, "EdScaleDn", "缩小 -", 18, new Color(0.18f, 0.34f, 0.56f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-162f, 14f), new Vector2(124f, 44f), () => ScaleSelectedHud(-0.1f));
            ErangelUIFactory.MakeButton(ebRt, "EdAlpha", "透明度", 18, new Color(0.24f, 0.28f, 0.38f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-24f, 14f), new Vector2(124f, 44f), CycleSelectedHudAlpha);
            ErangelUIFactory.MakeButton(ebRt, "EdReset", "重置默认", 18, new Color(0.55f, 0.24f, 0.20f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(118f, 14f), new Vector2(132f, 44f), ResetCustomHudLayout);
            ErangelUIFactory.MakeButton(ebRt, "EdSave", "保存并退出", 19, new Color(0.14f, 0.62f, 0.32f, 0.98f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(280f, 14f), new Vector2(168f, 44f), ExitHudEditMode);
            _hudEditBar.SetActive(false);

            // 3. Full 8km Tactical Map Modal
            RectTransform fmRt = ErangelUIFactory.MakePanel(root, "FullMapModal", new Color(0.04f, 0.07f, 0.12f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 760f), true);
            _fullMapModal = fmRt.gameObject;
            _blockingPanels.Add(fmRt);
            ErangelUIFactory.MakeText(fmRt, "FmTitle", "8km × 8km 绝地海岛战术大地图", 24, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(24f, -34f), new Vector2(0f, 40f), true);
            ErangelUIFactory.MakeButton(fmRt, "FmClearWp", "清除标点", 18, new Color(0.55f, 0.24f, 0.18f, 0.95f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-126f, -14f), new Vector2(116f, 44f), () => _pc.ClearWaypoint());
            ErangelUIFactory.MakeButton(fmRt, "FmClose", "关闭", 20, new Color(0.24f, 0.30f, 0.38f, 0.95f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(96f, 44f), () => _fullMapModal.SetActive(false));
            GameObject fmImgGo = new GameObject("FullMapRaw");
            fmImgGo.transform.SetParent(fmRt, false);
            RectTransform fmImgRt = fmImgGo.AddComponent<RectTransform>();
            fmImgRt.anchorMin = new Vector2(0.5f, 0.5f); fmImgRt.anchorMax = new Vector2(0.5f, 0.5f);
            fmImgRt.anchoredPosition = new Vector2(0f, -16f); fmImgRt.sizeDelta = new Vector2(620f, 620f);
            _fullMapImg = fmImgGo.AddComponent<RawImage>();
            Button fmTap = fmImgGo.AddComponent<Button>();
            fmTap.transition = Selectable.Transition.None;
            fmTap.onClick.AddListener(() => {
                Vector2 sp = ErangelDirectTouchRouter.LastTapScreenPos;
                Vector3[] cs = new Vector3[4]; fmImgRt.GetWorldCorners(cs);
                float nx = Mathf.Clamp01((sp.x - cs[0].x) / Mathf.Max(1f, cs[2].x - cs[0].x));
                float ny = Mathf.Clamp01((sp.y - cs[0].y) / Mathf.Max(1f, cs[2].y - cs[0].y));
                float wx = -ErangelData.WORLD_HALF + nx * (ErangelData.WORLD_HALF * 2f);
                float wz = -ErangelData.WORLD_HALF + ny * (ErangelData.WORLD_HALF * 2f);
                _pc.SetWaypoint(new Vector2(wx, wz));
            });
            for (int i = 0; i < ErangelData.Cities.Count; i++)
            {
                var c = ErangelData.Cities[i];
                float nx = (c.pos.x + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f);
                float ny = (c.pos.y + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f);
                ErangelUIFactory.MakeText(fmImgGo.transform, "MapCity_" + i, c.name, 16, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(nx, ny), new Vector2(nx, ny), new Vector2(0f, 12f), new Vector2(96f, 22f), true);
            }
            // Authentic Erangel 8x8 Grid Coordinates (A-H across top, 1-8 down left edge!)
            string[] cols = new string[] { "A", "B", "C", "D", "E", "F", "G", "H" };
            for (int g = 0; g < 8; g++)
            {
                float frac = (g + 0.5f) / 8f;
                ErangelUIFactory.MakeText(fmImgGo.transform, "GridC_" + g, cols[g], 14, new Color(0.95f, 0.96f, 1f, 0.85f), TextAnchor.UpperCenter,
                    new Vector2(frac, 1f), new Vector2(frac, 1f), new Vector2(0f, -12f), new Vector2(24f, 20f), true);
                ErangelUIFactory.MakeText(fmImgGo.transform, "GridR_" + g, (g + 1).ToString(), 14, new Color(0.95f, 0.96f, 1f, 0.85f), TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f - frac), new Vector2(0f, 1f - frac), new Vector2(14f, 0f), new Vector2(24f, 20f), true);
            }
            ErangelUIFactory.MakeText(fmRt, "FmLegend", "点击地图任意位置标点 · 白圈安全区 · 蓝圈毒圈 · 橘红脚步/枪声 · 红点空投 · 绿点载具", 16, new Color(0.84f, 0.90f, 0.98f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(680f, 30f), false);
            _fullMapModal.SetActive(false);

            // 4. Backpack Modal
            RectTransform bgRt = ErangelUIFactory.MakePanel(root, "BagModal", new Color(0.05f, 0.08f, 0.14f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 460f), true);
            _bagModal = bgRt.gameObject;
            _blockingPanels.Add(bgRt);
            ErangelUIFactory.MakeText(bgRt, "BagTitle", "战术背包与医疗物资", 24, new Color(0.98f, 0.82f, 0.26f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(22f, -34f), new Vector2(0f, 40f), true);
            ErangelUIFactory.MakeButton(bgRt, "BagClose", "关闭", 20, new Color(0.24f, 0.30f, 0.38f, 0.95f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(90f, 44f), () => _bagModal.SetActive(false));
            _bagSummaryText = ErangelUIFactory.MakeText(bgRt, "BagSum", "", 21, Color.white, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -20f), new Vector2(-48f, -140f), false);
            _bagSummaryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            ErangelUIFactory.MakeButton(bgRt, "BagUseMed", "立即使用急救包", 21, new Color(0.16f, 0.62f, 0.36f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-115f, 22f), new Vector2(210f, 54f), () => { _bagModal.SetActive(false); _pc.UseMedkit(); });
            ErangelUIFactory.MakeButton(bgRt, "BagDrink", "喝能量饮料 (+40能量)", 20, new Color(0.18f, 0.48f, 0.85f, 0.95f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(115f, 22f), new Vector2(220f, 54f), () => { _pc.UseEnergyDrink(); OpenBagModal(); });
            _bagModal.SetActive(false);

            // 5. 6-Grid Nearby Loot Drawer
            RectTransform ldRt = ErangelUIFactory.MakePanel(root, "LootDrawer", new Color(0.06f, 0.09f, 0.14f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(560f, 360f), true);
            _lootDrawer = ldRt.gameObject;
            _blockingPanels.Add(ldRt);
            ErangelUIFactory.MakeText(ldRt, "LdTitle", "附近地面物资 / 空投箱 (点击拾取)", 21, new Color(0.98f, 0.82f, 0.28f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.82f, 1f), new Vector2(18f, -30f), new Vector2(0f, 36f), true);
            ErangelUIFactory.MakeButton(ldRt, "LdClose", "×", 24, new Color(0.28f, 0.20f, 0.24f, 0.95f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(46f, 42f), () => _lootDrawer.SetActive(false));
            _lootGridRoot = new GameObject("LootGrid").transform;
            _lootGridRoot.SetParent(ldRt, false);
            RectTransform lgrt = _lootGridRoot.gameObject.AddComponent<RectTransform>();
            lgrt.anchorMin = Vector2.zero; lgrt.anchorMax = Vector2.one;
            lgrt.offsetMin = new Vector2(16f, 16f); lgrt.offsetMax = new Vector2(-16f, -64f);
            _lootDrawer.SetActive(false);

            // 6. Match End Modal (吃鸡 / 淘汰)
            RectTransform endRt = ErangelUIFactory.MakePanel(root, "EndModal", new Color(0.05f, 0.07f, 0.12f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 380f), true);
            _endModal = endRt.gameObject;
            _endTitleText = ErangelUIFactory.MakeText(endRt, "EndTitle", "大吉大利，今晚吃鸡！", 38, new Color(0.98f, 0.80f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(580f, 64f), true);
            _endStatsText = ErangelUIFactory.MakeText(endRt, "EndStats", "", 23, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(540f, 120f), false);
            ErangelUIFactory.MakeButton(endRt, "BtnAgain", "再来一局", 23, new Color(0.95f, 0.70f, 0.12f, 0.96f), Color.black,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120f, 34f), new Vector2(200f, 62f), () => { _endModal.SetActive(false); _pc.StartMatch(false); });
            ErangelUIFactory.MakeButton(endRt, "BtnEndLobby", "返回大厅", 23, new Color(0.20f, 0.26f, 0.36f, 0.96f), Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(120f, 34f), new Vector2(200f, 62f), () => { _endModal.SetActive(false); _pc.ReturnToLobby(); });
            _endModal.SetActive(false);
        }

        private void ToggleCheatDrawer()
        {
            _settingsDrawer.SetActive(false);
            _cheatDrawer.SetActive(!_cheatDrawer.activeSelf);
            RefreshCheatLabels();
        }

        private void ToggleSettingsDrawer()
        {
            _cheatDrawer.SetActive(false);
            _settingsDrawer.SetActive(!_settingsDrawer.activeSelf);
        }

        private void ToggleMute()
        {
            if (ErangelAudioSystem.Instance == null) return;
            bool next = !ErangelAudioSystem.Instance.Muted;
            ErangelAudioSystem.Instance.SetMuted(next);
            _muteLabel.text = next ? "音效与音乐: 关" : "音效与音乐: 开";
        }

        private void SelectCheatTab(int idx)
        {
            _activeCheatTab = Mathf.Clamp(idx, 0, 5);
            for (int t = 0; t < 6; t++)
            {
                if (_cheatTabPanels[t] != null) _cheatTabPanels[t].SetActive(t == _activeCheatTab);
                if (_cheatTabBgs[t] != null)
                    _cheatTabBgs[t].color = t == _activeCheatTab ? new Color(0.14f, 0.78f, 0.94f, 0.96f) : new Color(0.10f, 0.14f, 0.22f, 0.92f);
                if (_cheatTabTexts[t] != null)
                    _cheatTabTexts[t].color = t == _activeCheatTab ? Color.black : new Color(0.84f, 0.90f, 0.98f);
            }
        }

        private void ToggleCheatKey(string key)
        {
            CheatState c = _pc.Cheat;
            if (key == "espBox") c.espBox = !c.espBox;
            else if (key == "espLine") c.espLine = !c.espLine;
            else if (key == "espInfo") c.espInfo = !c.espInfo;
            else if (key == "espSkeleton") c.espSkeleton = !c.espSkeleton;
            else if (key == "backWarn") c.backWarn = !c.backWarn;
            else if (key == "island") c.dynamicIsland = !c.dynamicIsland;
            else if (key == "antenna") c.antenna = !c.antenna;
            else if (key == "espMapRadar") c.espMapRadar = !c.espMapRadar;
            else if (key == "espVehicle") c.espVehicle = !c.espVehicle;
            else if (key == "espLoot") c.espLoot = !c.espLoot;
            else if (key == "aimbot") c.aimbot = !c.aimbot;
            else if (key == "track") c.bulletTrack = !c.bulletTrack;
            else if (key == "fullMapTrack") c.fullMapTrack = !c.fullMapTrack;
            else if (key == "area") c.areaDamage = !c.areaDamage;
            else if (key == "wallbang") c.wallbang = !c.wallbang;
            else if (key == "norecoil") c.noRecoil = !c.noRecoil;
            else if (key == "aimPart") c.aimPart = (c.aimPart + 1) % CheatState.AimPartNames.Length;
            else if (key == "fovTier") c.fovTier = (c.fovTier + 1) % CheatState.FovNames.Length;
            else if (key == "infammo") c.infAmmo = !c.infAmmo;
            else if (key == "fireRateTier") c.fireRateTier = (c.fireRateTier + 1) % CheatState.FireRateNames.Length;
            else if (key == "oneShotKill") c.oneShotKill = !c.oneShotKill;
            else if (key == "noBoltDelay") c.noBoltDelay = !c.noBoltDelay;
            else if (key == "infNadeInstant") c.infNadeInstant = !c.infNadeInstant;
            else if (key == "noScopeSway") c.noScopeSway = !c.noScopeSway;
            else if (key == "god") c.godMode = !c.godMode;
            else if (key == "speedTier") c.speedTier = (c.speedTier + 1) % CheatState.SpeedNames.Length;
            else if (key == "highJump") c.highJump = !c.highJump;
            else if (key == "flyMode") c.flyMode = !c.flyMode;
            else if (key == "noclipWall") c.noclipWall = !c.noclipWall;
            else if (key == "fovViewTier") c.fovViewTier = (c.fovViewTier + 1) % CheatState.ViewFovNames.Length;
            else if (key == "freezeZone") c.freezeZone = !c.freezeZone;
            else if (key == "vehTurbo") c.vehTurbo = !c.vehTurbo;
            else if (key == "vehInfFuel") c.vehInfFuel = !c.vehInfFuel;
            else if (key == "vehFly") c.vehFly = !c.vehFly;
            else if (key == "vehNoCrash") c.vehNoCrash = !c.vehNoCrash;
            else if (key == "act_gear") { _pc.CheatGiveFullGear(); _cheatDrawer.SetActive(false); }
            else if (key == "act_airdrop") { _pc.CheatSpawnSuperAirdrop(); _cheatDrawer.SetActive(false); }
            else if (key == "act_veh") { _pc.CheatSummonVehicle(); _cheatDrawer.SetActive(false); }
            else if (key == "act_magnet") { _pc.CheatLootMagnet(); _cheatDrawer.SetActive(false); }
            else if (key == "act_zone") { _pc.CheatTeleportSafeZone(); _cheatDrawer.SetActive(false); }
            else if (key == "act_tpEnemy") { _pc.CheatTeleportBehindEnemy(); _cheatDrawer.SetActive(false); }
            else if (key == "act_wipe") { _pc.CheatClearAllBots(); _cheatDrawer.SetActive(false); }
            RefreshCheatLabels();
        }

        private void RefreshCheatLabels()
        {
            CheatState c = _pc.Cheat;
            SetTog("espBox", c.espBox);
            SetTog("espLine", c.espLine);
            SetTog("espInfo", c.espInfo);
            SetTog("espSkeleton", c.espSkeleton);
            SetTog("backWarn", c.backWarn);
            SetTog("island", c.dynamicIsland);
            SetTog("antenna", c.antenna);
            SetTog("espMapRadar", c.espMapRadar);
            SetTog("espVehicle", c.espVehicle);
            SetTog("espLoot", c.espLoot);
            SetTog("aimbot", c.aimbot);
            SetTog("track", c.bulletTrack);
            SetTog("fullMapTrack", c.fullMapTrack);
            SetTog("area", c.areaDamage);
            SetTog("wallbang", c.wallbang);
            SetTog("norecoil", c.noRecoil);
            SetPill("aimPart", CheatState.AimPartNames[c.aimPart], true);
            SetPill("fovTier", CheatState.FovNames[c.fovTier], c.fovTier > 0);
            SetTog("infammo", c.infAmmo);
            SetPill("fireRateTier", CheatState.FireRateNames[c.fireRateTier], c.fireRateTier > 0);
            SetTog("oneShotKill", c.oneShotKill);
            SetTog("noBoltDelay", c.noBoltDelay);
            SetTog("infNadeInstant", c.infNadeInstant);
            SetTog("noScopeSway", c.noScopeSway);
            SetTog("god", c.godMode);
            SetPill("speedTier", CheatState.SpeedNames[c.speedTier], c.speedTier > 0);
            SetTog("highJump", c.highJump);
            SetTog("flyMode", c.flyMode);
            SetTog("noclipWall", c.noclipWall);
            SetPill("fovViewTier", CheatState.ViewFovNames[c.fovViewTier], c.fovViewTier > 0);
            SetTog("freezeZone", c.freezeZone);
            SetTog("vehTurbo", c.vehTurbo);
            SetTog("vehInfFuel", c.vehInfFuel);
            SetTog("vehFly", c.vehFly);
            SetTog("vehNoCrash", c.vehNoCrash);

            int cnt = c.ActiveCount();
            if (_cheatHeaderBadge != null) _cheatHeaderBadge.text = "已开启 " + cnt + " 项";
            if (_cheatHudBtnText != null) _cheatHudBtnText.text = cnt > 0 ? ("PRO · " + cnt) : "PRO 内核";
            if (_cheatHudBtnBg != null) _cheatHudBtnBg.color = cnt > 0 ? new Color(0.08f, 0.44f, 0.60f, 0.94f) : new Color(0.08f, 0.14f, 0.24f, 0.90f);
            if (_dynamicIslandGo != null) _dynamicIslandGo.SetActive(c.dynamicIsland);
        }

        private void SetTog(string k, bool on)
        {
            if (!_cheatBtnLabels.TryGetValue(k, out Text t)) return;
            t.text = on ? "已开" : "关";
            t.color = on ? Color.black : new Color(0.82f, 0.88f, 0.95f);
            t.transform.parent.GetComponent<Image>().color = on ? new Color(0.18f, 0.92f, 1f, 0.96f) : new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }

        private void SetPill(string k, string label, bool active)
        {
            if (!_cheatBtnLabels.TryGetValue(k, out Text t)) return;
            t.text = label;
            t.color = active ? Color.black : new Color(0.82f, 0.88f, 0.95f);
            t.transform.parent.GetComponent<Image>().color = active ? new Color(0.98f, 0.78f, 0.22f, 0.96f) : new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }

        private void OpenBagModal()
        {
            _bagModal.SetActive(true);
            _bagSummaryText.text =
                "防弹头盔: Lv." + _pc.HelmetLevel + "    防弹衣: Lv." + _pc.VestLevel + "    战术背包: Lv." + _pc.BagLevel + "\n\n" +
                "急救包: " + _pc.MedkitCount + " 个    能量饮料: " + _pc.EnergyDrinkCount + " 瓶\n" +
                "投掷物库存: " + _pc.GrenadeCount + " 个\n\n" +
                "当前主武器: " + _pc.ActiveSlot.def.name + " (" + _pc.ActiveSlot.ammoInMag + "/" + _pc.ActiveSlot.reserveAmmo + ")\n" +
                "倍镜装配: " + ErangelData.ScopeNames[_pc.ActiveSlot.scopeIndex];
        }

        private void ToggleLootDrawer()
        {
            bool next = !_lootDrawer.activeSelf;
            _lootDrawer.SetActive(next);
            if (next) RefreshLootGrid();
        }

        public void RefreshLootGrid()
        {
            if (!_lootDrawer.activeSelf) return;
            for (int i = _lootGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_lootGridRoot.GetChild(i).gameObject);

            List<LootItem> near = _pc.GetNearbyLoot(12f);
            if (near.Count == 0)
            {
                ErangelUIFactory.MakeText(_lootGridRoot, "Empty", "附近 12 米内暂无可拾取物资", 21, new Color(0.75f, 0.80f, 0.88f), TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
                return;
            }
            int max = Mathf.Min(6, near.Count);
            for (int i = 0; i < max; i++)
            {
                LootItem item = near[i];
                int col = i % 2;
                int row = i / 2;
                Button lb = ErangelUIFactory.MakeButton(_lootGridRoot, "LootBtn_" + i, "      " + item.label + " ×" + item.count, 18,
                    item.isBox ? new Color(0.62f, 0.44f, 0.10f, 0.94f) : new Color(0.14f, 0.20f, 0.28f, 0.94f), Color.white,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col * 268f, -row * 86f), new Vector2(256f, 76f),
                    () => { _pc.CollectLoot(item); RefreshLootGrid(); });
                GameObject icoGo = new GameObject("Icon");
                icoGo.transform.SetParent(lb.transform, false);
                RectTransform irt = icoGo.AddComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f); irt.anchorMax = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(28f, 0f); irt.sizeDelta = new Vector2(44f, 44f);
                Image iimg = icoGo.AddComponent<Image>();
                iimg.sprite = ErangelUIFactory.GetLootIcon(item.category, item.isBox);
                iimg.raycastTarget = false;
            }
        }

        public void AttachThrowableSystem(ErangelThrowableSystem ts)
        {
            _throwSys = ts;
            if (_router != null) _router.SetThrowableSystem(ts);
            if (ts != null)
            {
                RegisterSingleEditable(ts.MainThrowBtnRt);
                RegisterSingleEditable(ts.CancelBtnRt);
            }
        }

        public void SetPhaseUI(GamePhase phase)
        {
            bool isLobby = phase == GamePhase.Lobby;
            _lobbyRoot.SetActive(isLobby);
            _hudRoot.SetActive(!isLobby);
            if (isLobby)
            {
                _cheatDrawer.SetActive(false);
                _settingsDrawer.SetActive(false);
                _fullMapModal.SetActive(false);
                _bagModal.SetActive(false);
                _lootDrawer.SetActive(false);
                _endModal.SetActive(false);
            }
            _dropBtnGo.SetActive(phase == GamePhase.PlaneFlight);
            _altMeterGo.SetActive(phase == GamePhase.PlaneFlight || phase == GamePhase.Skydive || phase == GamePhase.Parachute);
        }

        public void ShowBanner(string msg, float dur = 2.6f)
        {
            _centerBanner.text = msg;
            _bannerTimer = dur;
        }

        public void PushKillFeed(string msg)
        {
            _killFeedLines.Enqueue(msg);
            while (_killFeedLines.Count > 4) _killFeedLines.Dequeue();
            _killFeedText.text = string.Join("\n", _killFeedLines.ToArray());
        }

        public void ShowDamagePopup(Vector3 worldPos, float dmg, bool head)
        {
            int idx = _dmgPopCursor;
            _dmgPopCursor = (_dmgPopCursor + 1) % _dmgPopTexts.Length;
            _dmgPopWorld[idx] = worldPos + Vector3.up * 0.4f;
            _dmgPopTimers[idx] = 0.72f;
            _dmgPopTexts[idx].text = head ? ("-" + Mathf.RoundToInt(dmg) + " 爆头!") : ("-" + Mathf.RoundToInt(dmg));
            _dmgPopTexts[idx].color = head ? new Color(1f, 0.25f, 0.18f, 1f) : new Color(1f, 0.94f, 0.78f, 1f);
            _dmgPopTexts[idx].fontSize = head ? 28 : 22;
            _dmgPopTexts[idx].gameObject.SetActive(true);
        }

        public void TriggerHitmarker(bool head)
        {
            _hitTimer = 0.16f;
            _hitmarkerText.color = head ? new Color(1f, 0.22f, 0.18f) : Color.white;
            _hitmarkerText.gameObject.SetActive(true);
        }

        public void TriggerDamageFlash(Vector3? fromPos = null)
        {
            _damageFlash.color = new Color(0.85f, 0.08f, 0.08f, 0.42f);
            _dmgAlpha = 0.42f;
            if (fromPos.HasValue) { _lastHitWorldPos = fromPos.Value; _hitDirAlpha = 0.95f; }
        }
        public void TriggerStunFlash()
        {
            _damageFlash.color = new Color(1f, 1f, 0.96f, 0.85f);
            _dmgAlpha = 0.85f;
        }

        public void ShowEndModal(bool victory, int kills, int rank)
        {
            _endModal.SetActive(true);
            _endTitleText.text = victory ? "大吉大利，今晚吃鸡！" : "再接再厉 · 已被淘汰";
            _endTitleText.color = victory ? new Color(0.98f, 0.80f, 0.18f) : new Color(0.95f, 0.35f, 0.30f);
            _endStatsText.text = "本局排名: 第 " + rank + " 名\n淘汰敌人: " + kills + " 人\n绝地海岛 · 经典模式";
        }

        public void UpdateHUD(float dt, Camera cam, ErangelSoldierAndAI ai, ErangelVehiclesAndAir va)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= dt;
                if (_bannerTimer <= 0f) _centerBanner.text = "";
            }
            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                if (_hitTimer <= 0f) _hitmarkerText.gameObject.SetActive(false);
            for (int p = 0; p < _dmgPopTexts.Length; p++)
            {
                _dmgPopTexts[p] = ErangelUIFactory.MakeText(_hudRoot.transform, "DmgPop_" + p, "", 24, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 36f), true);
                _dmgPopTexts[p].gameObject.SetActive(false);
            }
            // Directional red damage indicator pivoting around center crosshair
            GameObject hdp = new GameObject("HitDirPivot"); hdp.transform.SetParent(_hudRoot.transform, false);
            _hitDirPivot = hdp.AddComponent<RectTransform>();
            _hitDirPivot.anchorMin = new Vector2(0.5f, 0.5f); _hitDirPivot.anchorMax = new Vector2(0.5f, 0.5f);
            _hitDirPivot.anchoredPosition = Vector2.zero; _hitDirPivot.sizeDelta = new Vector2(220f, 220f);
            RectTransform hda = ErangelUIFactory.MakePanel(_hitDirPivot, "HitArc", new Color(0.96f, 0.16f, 0.14f, 0f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(86f, 14f), true);
            _hitDirArc = hda.GetComponent<Image>(); _hitDirArc.raycastTarget = false;
            }
            if (_dmgAlpha > 0f)
            {
                _dmgAlpha = Mathf.Max(0f, _dmgAlpha - dt * 1.4f);
                Color dc = _damageFlash.color; dc.a = _dmgAlpha; _damageFlash.color = dc;
            }
            else if (_pc.Phase == GamePhase.GroundCombat && _pc.HP > 0f && _pc.HP < 35f)
            {
                float pulse = (Mathf.Sin(Time.time * 5.2f) * 0.5f + 0.5f) * 0.22f;
                _damageFlash.color = new Color(0.82f, 0.04f, 0.04f, pulse);
            }
            if (cam != null && _canvas != null)
            {
                RectTransform cvP = _canvas.GetComponent<RectTransform>();
                for (int p = 0; p < _dmgPopTexts.Length; p++)
                {
                    if (_dmgPopTimers[p] <= 0f) continue;
                    _dmgPopTimers[p] -= dt;
                    if (_dmgPopTimers[p] <= 0f) { _dmgPopTexts[p].gameObject.SetActive(false); continue; }
                    _dmgPopWorld[p] += Vector3.up * (1.25f * dt);
                    Vector3 sp = cam.WorldToScreenPoint(_dmgPopWorld[p]);
                    if (sp.z > 0.5f && RectTransformUtility.ScreenPointToLocalPointInRectangle(cvP, sp, null, out Vector2 lp))
                    {
                        _dmgPopTexts[p].GetComponent<RectTransform>().anchoredPosition = lp;
                        Color c = _dmgPopTexts[p].color; c.a = Mathf.Clamp01(_dmgPopTimers[p] / 0.35f); _dmgPopTexts[p].color = c;
                    }
                }
            }
            if (_hitDirAlpha > 0f && _hitDirArc != null)
            {
                _hitDirAlpha = Mathf.Max(0f, _hitDirAlpha - dt * 0.9f);
                Vector3 toAttacker = _lastHitWorldPos - _pc.PlayerPos;
                float atkYaw = Mathf.Atan2(toAttacker.x, toAttacker.z) * Mathf.Rad2Deg;
                float relAngle = Mathf.DeltaAngle(_pc.Yaw, atkYaw);
                _hitDirPivot.localRotation = Quaternion.Euler(0f, 0f, -relAngle);
                _hitDirArc.color = new Color(0.98f, 0.16f, 0.14f, _hitDirAlpha);
            }

            if (_pc.Phase == GamePhase.Lobby) return;

            // Stats & Compass
            int alive = ai.AliveBotCount + (_pc.HP > 0f ? 1 : 0);
            int nearEnemies = 0;
            for (int i = 0; i < ai.Bots.Count; i++)
                if (ai.Bots[i].alive && Vector3.Distance(ai.Bots[i].pos, _pc.PlayerPos) < 160f) nearEnemies++;

            _aliveText.text = "剩余 " + alive;
            _killText.text = "击杀 " + _pc.Kills;
            _globalStripText.text = "全图人数: " + alive + " · 附近真人: " + nearEnemies + " · 队伍: " + Mathf.Max(1, alive / 3);
            _dynamicIslandText.text = nearEnemies + " 近敌";

            float yaw = (_pc.Yaw % 360f + 360f) % 360f;
            string comp = FormatCompass(yaw);
            if (_pc.HasWaypoint) comp += "   |   标点 " + Mathf.RoundToInt(Vector2.Distance(new Vector2(_pc.PlayerPos.x, _pc.PlayerPos.z), _pc.WaypointXZ)) + "m";
            _compassText.text = comp;
            _regionText.text = ErangelData.GetRegionLabel(_pc.PlayerPos);
            _zoneTimerText.text = "第" + _pc.ZonePhase + "圈 " + Mathf.CeilToInt(_pc.ZoneRadius) + "m";
            int fpsNow = Mathf.RoundToInt(1f / Mathf.Max(0.005f, Time.smoothDeltaTime));
            _fpsText.text = "当前帧率: " + fpsNow + " FPS";
            if (_topFpsChip != null) _topFpsChip.text = fpsNow + " FPS";
            if (_chTop != null) { float g = 14f + _pc.CrosshairSpread; _chTop.anchoredPosition = new Vector2(0f, g); _chBot.anchoredPosition = new Vector2(0f, -g); _chLft.anchoredPosition = new Vector2(-g, 0f); _chRgt.anchoredPosition = new Vector2(g, 0f); }
            _autoLootLabel.text = _pc.AutoLoot ? "自动拾取: 开" : "自动拾取: 关";
            if (_gyroModeLabel != null) _gyroModeLabel.text = "陀螺仪: " + ErangelPlayerController.GyroModeNames[_pc.GyroMode];
            if (_gyroSensLabel != null) _gyroSensLabel.text = "陀螺仪灵敏度: " + ErangelPlayerController.GyroSensNames[_pc.GyroSensIndex];

            // HP, Energy, Armor, Weapons
            _hpFill.fillAmount = Mathf.Clamp01(_pc.HP / 100f);
            _hpText.text = Mathf.CeilToInt(_pc.HP) + " / 100";
            _energyFill.fillAmount = Mathf.Clamp01(_pc.Energy / 100f);
            _helmBadge.text = "头" + _pc.HelmetLevel;
            _vestBadge.text = "甲" + _pc.VestLevel;
            _bagBadge.text = "包" + _pc.BagLevel;
            _medCntText.text = "打药\n" + _pc.MedkitCount;
            if (_fragCntText != null) _fragCntText.text = "投掷\n" + _pc.GrenadeCount;
            if (_throwKindText != null) _throwKindText.text = ErangelData.ThrowNames[(int)_pc.CurrentThrowKind];
            _tppLblText.text = _pc.IsFPP ? "第一人称" : "第三人称";
            _scopeBtnText.text = ErangelData.ScopeNames[_pc.ActiveSlot.scopeIndex];

            for (int i = 0; i < 3; i++)
            {
                WeaponSlotState s = _pc.Slots[i];
                _wpnNameTexts[i].text = s.def.name;
                _wpnAmmoTexts[i].text = s.ammoInMag + "/" + s.reserveAmmo;
                _wpnAmmoTexts[i].color = (s.ammoInMag <= Mathf.Max(2, s.def.magSize / 4)) ? new Color(1f, 0.28f, 0.24f) : new Color(0.98f, 0.82f, 0.28f);
                _wpnSubTexts[i].text = ErangelData.ScopeNames[s.scopeIndex] + " · " + s.def.cnClass;
                _wpnCardBgs[i].color = (i == _pc.ActiveSlotIndex)
                    ? new Color(0.88f, 0.64f, 0.14f, 0.86f)
                    : new Color(0.08f, 0.11f, 0.16f, 0.78f);
            }

            // Scope Overlay
            bool showScope = _pc.IsADS && _pc.Phase == GamePhase.GroundCombat && _pc.ActiveVehicle == null;
            _scopeOverlay.gameObject.SetActive(showScope);
            bool isZoomScope = showScope && _pc.ActiveSlot.scopeIndex >= 3;
            if (_scopeMaskL != null) _scopeMaskL.SetActive(isZoomScope);
            if (_scopeMaskR != null) _scopeMaskR.SetActive(isZoomScope);
            _crosshairRoot.SetActive(!showScope && _pc.Phase == GamePhase.GroundCombat);
            if (showScope) _scopeOverlay.texture = _scopeTextures[_pc.ActiveSlot.scopeIndex];

            // Cast bar
            if (_pc.CastTimer > 0f && _pc.CastDuration > 0f)
            {
                _castWrap.SetActive(true);
                _castLabel.text = _pc.CastText;
                _castFill.fillAmount = 1f - (_pc.CastTimer / _pc.CastDuration);
            }
            else _castWrap.SetActive(false);

            // Authentic Peacekeeper Elite 1200m Altitude Scale + Live 234 km/h Speedometer + Manual OpenChute Button!
            float altNow = Mathf.Max(0f, _pc.PlayerPos.y - (_pc.WorldBuilder != null ? _pc.WorldBuilder.GetHeight(_pc.PlayerPos.x, _pc.PlayerPos.z) : 0f));
            if (_openChuteBtnGo != null)
                _openChuteBtnGo.SetActive(_pc.Phase == GamePhase.Skydive && altNow <= 620f && altNow > 220f);

            if (_altMeterGo.activeSelf)
            {
                int kmh = _pc.Phase == GamePhase.PlaneFlight ? 0 : Mathf.RoundToInt(Mathf.Abs(_pc.VerticalVel) * 3.6f);
                _altValText.text = Mathf.RoundToInt(altNow) + "m";
                _altSpdText.text = kmh.ToString();
                _altSpdText.color = (_pc.IsVerticalDive && kmh >= 210) ? new Color(1f, 0.80f, 0.22f) : Color.white;
                if (_altModeText != null)
                {
                    _altModeText.text = _pc.Phase == GamePhase.PlaneFlight ? "运输机航行"
                        : (_pc.Phase == GamePhase.Parachute ? "开伞滑翔"
                        : (_pc.IsVerticalDive ? "★ 垂直俯冲" : "平飞滑翔"));
                }
                if (_altMarkerRt != null)
                    _altMarkerRt.anchoredPosition = new Vector2(0f, Mathf.Clamp01(altNow / 1200f) * 270f);
            }

            // Project Floating Crisp White 3D Aerial City Labels while airborne (Plane, Skydive, Parachute)!
            bool airborne = (_pc.Phase == GamePhase.PlaneFlight || _pc.Phase == GamePhase.Skydive || _pc.Phase == GamePhase.Parachute);
            RectTransform cvRt = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;
            for (int i = 0; i < _aerialCityLabels.Count; i++)
            {
                if (!airborne || cam == null || cvRt == null) { _aerialCityLabels[i].gameObject.SetActive(false); continue; }
                CityDef c = ErangelData.Cities[i];
                float cy = _pc.WorldBuilder != null ? _pc.WorldBuilder.GetHeight(c.pos.x, c.pos.y) + 28f : 38f;
                Vector3 wp = new Vector3(c.pos.x, cy, c.pos.y);
                Vector3 sp = cam.WorldToScreenPoint(wp);
                if (sp.z > 10f && sp.x > 24f && sp.x < Screen.width - 24f && sp.y > 40f && sp.y < Screen.height - 40f)
                {
                    Vector2 lp;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(cvRt, sp, null, out lp))
                    {
                        _aerialCityLabels[i].gameObject.SetActive(true);
                        _aerialCityLabels[i].GetComponent<RectTransform>().anchoredPosition = lp;
                        int d = Mathf.RoundToInt(Vector2.Distance(new Vector2(_pc.PlayerPos.x, _pc.PlayerPos.z), c.pos));
                        _aerialCityLabels[i].text = c.name + "\n" + d + "m";
                        float alpha = Mathf.Clamp(1.15f - d / 2200f, 0.55f, 1.0f);
                        _aerialCityLabels[i].color = new Color(1f, 1f, 1f, alpha);
                    }
                }
                else _aerialCityLabels[i].gameObject.SetActive(false);
            }

            bool inVeh = _pc.ActiveVehicle != null;
            _vehHudGo.SetActive(inVeh);
            if (inVeh)
                _vehInfoText.text = _pc.ActiveVehicle.name + "  " + Mathf.RoundToInt(Mathf.Abs(_pc.ActiveVehicle.speed) * 3.6f) + " km/h  油 " + Mathf.RoundToInt(_pc.ActiveVehicle.fuel) + "%";
            if (_router == null || !_router.IsHudEditMode)
                _driveBtnGo.SetActive(!inVeh && _pc.Phase == GamePhase.GroundCombat && _pc.FindNearestVehicle(7.5f) != null);

            // 500m ESP Boxes
            UpdateESPOverlay(cam, ai, va);
            UpdateSoundVisualization(cam, ai, va);

            // Live Minimap refresh at 5Hz (zero GC)
            _mapRefreshTimer -= dt;
            if (_mapRefreshTimer <= 0f)
            {
                _mapRefreshTimer = 0.20f;
                RefreshMinimap(va, ai);
            }
        }

        private void UpdateESPOverlay(Camera cam, ErangelSoldierAndAI ai, ErangelVehiclesAndAir va)
        {
            CheatState ch = _pc.Cheat;
            bool combat = _pc.Phase == GamePhase.GroundCombat;
            if (_fovCircleRt != null)
            {
                bool showFov = combat && ch.fovTier > 0 && (ch.aimbot || ch.bulletTrack);
                _fovCircleRt.gameObject.SetActive(showFov);
                if (showFov) _fovCircleRt.sizeDelta = new Vector2(ch.fovRadius * 2f, ch.fovRadius * 2f);
            }

            bool anyPlayerEsp = combat && (ch.espBox || ch.espLine || ch.espInfo || ch.espHeadDot || ch.backWarn);
            int used = 0;
            int backCount = 0;
            float nearestBack = 999f;
            RectTransform canvasRt = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;

            if (anyPlayerEsp && cam != null && canvasRt != null)
            {
                Vector2 topOrigin = new Vector2(0f, canvasRt.rect.height * 0.5f - 10f);

                for (int i = 0; i < ai.Bots.Count; i++)
                {
                    BotEntity b = ai.Bots[i];
                    if (!b.alive) continue;
                    float dist = Vector3.Distance(_pc.PlayerPos, b.pos);
                    if (dist > 500f) continue;

                    Vector3 worldCenter = b.pos + new Vector3(0f, 1.0f, 0f);
                    Vector3 sp = cam.WorldToScreenPoint(worldCenter);
                    if (sp.z <= 0.5f)
                    {
                        if (ch.backWarn && dist < 150f) { backCount++; if (dist < nearestBack) nearestBack = dist; }
                        continue;
                    }
                    if (!(ch.espBox || ch.espLine || ch.espInfo || ch.espHeadDot)) continue;
                    if (used >= _espBoxes.Count || sp.x < 0 || sp.x > Screen.width || sp.y < 0 || sp.y > Screen.height) continue;

                    Vector2 localPt;
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out localPt)) continue;

                    float h = Mathf.Clamp(1850f / Mathf.Max(5f, dist), 24f, 200f);
                    RectTransform box = _espBoxes[used];
                    box.gameObject.SetActive(true);
                    box.anchoredPosition = localPt;
                    box.sizeDelta = new Vector2(h * 0.48f, h);

                    bool exposed = !Physics.Linecast(cam.transform.position, worldCenter);
                    Color col = exposed ? new Color(1f, 0.22f, 0.18f, 0.95f) : new Color(0.18f, 0.98f, 0.42f, 0.92f);
                    Image[] edges = _espEdges[used];
                    for (int e = 0; e < 4; e++) { edges[e].enabled = ch.espBox; edges[e].color = col; }

                    float hpPct = Mathf.Clamp01(b.hp / 100f);
                    _espHpFills[used].transform.parent.gameObject.SetActive(ch.espInfo);
                    _espHpFills[used].fillAmount = hpPct;
                    _espHpFills[used].color = Color.Lerp(Color.red, new Color(0.20f, 0.98f, 0.35f), hpPct);

                    _espLabels[used].gameObject.SetActive(ch.espInfo);
                    _espLabels[used].color = exposed ? new Color(1f, 0.88f, 0.25f) : new Color(0.65f, 1f, 0.72f);
                    _espLabels[used].text = b.name + " [" + b.weapon.name + "] " + Mathf.RoundToInt(dist) + "m";

                    if (used < _espHeadDots.Count) _espHeadDots[used].gameObject.SetActive(ch.espSkeleton);
                    if (used < _espSkelRoots.Count) _espSkelRoots[used].SetActive(ch.espSkeleton);

                    RectTransform lr = _espLines[used];
                    if (ch.espLine)
                    {
                        Vector2 headPt = localPt + new Vector2(0f, h * 0.5f);
                        Vector2 rayVec = headPt - topOrigin;
                        lr.gameObject.SetActive(true);
                        lr.anchoredPosition = topOrigin;
                        lr.sizeDelta = new Vector2(rayVec.magnitude, 1.8f);
                        lr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(rayVec.y, rayVec.x) * Mathf.Rad2Deg);
                        lr.GetComponent<Image>().color = new Color(col.r, col.g, col.b, 0.65f);
                    }
                    else lr.gameObject.SetActive(false);

                    used++;
                }
            }

            if (_backWarnText != null)
                _backWarnText.text = (combat && ch.backWarn && backCount > 0) ? ("⚠ 背敌预警: 身后 " + backCount + " 人 (最近 " + Mathf.RoundToInt(nearestBack) + "m)") : "";

            for (int i = used; i < _espBoxes.Count; i++)
            {
                _espBoxes[i].gameObject.SetActive(false);
                _espLines[i].gameObject.SetActive(false);
            }

            // World ESP: Vehicles & Airdrops / High-Tier Loot!
            int wUsed = 0;
            if (combat && cam != null && canvasRt != null && (ch.espVehicle || ch.espLoot))
            {
                if (ch.espVehicle && va != null)
                {
                    for (int i = 0; i < va.Vehicles.Count && wUsed < _espWorldLabels.Count; i++)
                    {
                        var v = va.Vehicles[i];
                        if (v.root == null) continue;
                        Vector3 wp = v.root.transform.position + Vector3.up * 2.2f;
                        float d = Vector3.Distance(_pc.PlayerPos, wp);
                        if (d > 450f) continue;
                        Vector3 sp = cam.WorldToScreenPoint(wp);
                        if (sp.z > 2f && sp.x > 20f && sp.x < Screen.width - 20f && sp.y > 20f && sp.y < Screen.height - 20f)
                        {
                            Vector2 lp;
                            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out lp))
                            {
                                Text wl = _espWorldLabels[wUsed++];
                                wl.gameObject.SetActive(true);
                                wl.GetComponent<RectTransform>().anchoredPosition = lp;
                                wl.color = new Color(0.28f, 0.94f, 1f);
                                wl.text = "[" + v.name + "] " + Mathf.RoundToInt(d) + "m";
                            }
                        }
                    }
                }
                if (ch.espLoot && va != null)
                {
                    for (int i = 0; i < va.Airdrops.Count && wUsed < _espWorldLabels.Count; i++)
                    {
                        var ad = va.Airdrops[i];
                        if (ad.root == null) continue;
                        Vector3 wp = ad.root.transform.position + Vector3.up * 2.4f;
                        float d = Vector3.Distance(_pc.PlayerPos, wp);
                        if (d > 800f) continue;
                        Vector3 sp = cam.WorldToScreenPoint(wp);
                        if (sp.z > 2f && sp.x > 20f && sp.x < Screen.width - 20f && sp.y > 20f && sp.y < Screen.height - 20f)
                        {
                            Vector2 lp;
                            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out lp))
                            {
                                Text wl = _espWorldLabels[wUsed++];
                                wl.gameObject.SetActive(true);
                                wl.GetComponent<RectTransform>().anchoredPosition = lp;
                                wl.color = new Color(1f, 0.84f, 0.18f);
                                wl.text = "★ [超级空投] " + Mathf.RoundToInt(d) + "m";
                            }
                        }
                    }
                }
                if (ch.espLoot && _pc.WorldBuilder != null)
                {
                    var loots = _pc.WorldBuilder.GroundLoot;
                    for (int i = 0; i < loots.Count && wUsed < _espWorldLabels.Count; i++)
                    {
                        var l = loots[i];
                        if (l.collected) continue;
                        bool isHigh = l.isBox || l.subKey == "awm" || l.subKey == "groza" || l.subKey == "flare" || l.subKey == "mg3" || l.subKey == "lv3";
                        if (!isHigh) continue;
                        float d = Vector3.Distance(_pc.PlayerPos, l.worldPos);
                        if (d > 220f) continue;
                        Vector3 sp = cam.WorldToScreenPoint(l.worldPos + Vector3.up * 0.9f);
                        if (sp.z > 2f && sp.x > 20f && sp.x < Screen.width - 20f && sp.y > 20f && sp.y < Screen.height - 20f)
                        {
                            Vector2 lp;
                            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out lp))
                            {
                                Text wl = _espWorldLabels[wUsed++];
                                wl.gameObject.SetActive(true);
                                wl.GetComponent<RectTransform>().anchoredPosition = lp;
                                wl.color = new Color(1f, 0.72f, 0.28f);
                                wl.text = "[" + l.label + "] " + Mathf.RoundToInt(d) + "m";
                            }
                        }
                    }
                }
            }
            for (int i = wUsed; i < _espWorldLabels.Count; i++)
                _espWorldLabels[i].gameObject.SetActive(false);
        }

        private void UpdateSoundVisualization(Camera cam, ErangelSoldierAndAI ai, ErangelVehiclesAndAir va)
        {
            bool active = _pc.Phase == GamePhase.GroundCombat && cam != null;
            int rUsed = 0;
            int mUsed = 0;
            float now = Time.time;

            if (active)
            {
                Vector3 camFwd = cam.transform.forward; camFwd.y = 0f;
                if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
                camFwd.Normalize();

                // Zoomed minimap local window span (world units half-width = 308m)
                const float mmHalfWorld = 308f;

                if (ai != null)
                {
                    for (int i = 0; i < ai.Bots.Count; i++)
                    {
                        var b = ai.Bots[i];
                        if (!b.alive) continue;
                        Vector3 toB = b.pos - _pc.PlayerPos; toB.y = 0f;
                        float dist = toB.magnitude;
                        bool recentShot = (now - b.lastShotTime) < 1.35f && dist < 165f;
                        bool nearStep = dist < 48f && b.state != BotState.Parachuting && b.state != BotState.Healing;
                        if (!recentShot && !nearStep) continue;

                        // 1) 360-degree Around-Crosshair Sound Visualization Arc
                        if (rUsed < _ringSoundPivots.Count)
                        {
                            float ang = Vector3.SignedAngle(camFwd, toB.normalized, Vector3.up);
                            RectTransform piv = _ringSoundPivots[rUsed];
                            piv.gameObject.SetActive(true);
                            piv.localRotation = Quaternion.Euler(0f, 0f, -ang);
                            float alpha = recentShot
                                ? Mathf.Clamp01(1f - (now - b.lastShotTime) / 1.35f)
                                : Mathf.Clamp01(1.1f - dist / 52f);
                            _ringSoundArcs[rUsed].color = recentShot
                                ? new Color(1f, 0.30f, 0.10f, alpha * 0.95f)
                                : new Color(1f, 0.64f, 0.14f, alpha * 0.88f);
                            _ringSoundIcons[rUsed].color = recentShot
                                ? new Color(1f, 0.36f, 0.14f, alpha)
                                : new Color(1f, 0.72f, 0.22f, alpha);
                            _ringSoundIcons[rUsed].text = recentShot ? "枪声" : "脚步";
                            rUsed++;
                        }

                        // 2) Peacekeeper Elite Minimap Orange-Red Footstep / Gunshot Icon
                        if (mUsed < _mmSoundPivots.Count)
                        {
                            Vector2 rel = new Vector2(toB.x / mmHalfWorld, toB.z / mmHalfWorld);
                            if (rel.magnitude > 0.92f) rel = rel.normalized * 0.92f;
                            RectTransform mp = _mmSoundPivots[mUsed];
                            mp.gameObject.SetActive(true);
                            mp.anchoredPosition = rel * 86f;
                            _mmSoundBgs[mUsed].color = recentShot ? new Color(1f, 0.26f, 0.10f, 0.95f) : new Color(1f, 0.56f, 0.12f, 0.90f);
                            _mmSoundTexts[mUsed].text = recentShot ? "枪" : "足";
                            mUsed++;
                        }
                    }
                }

                // Nearby moving vehicles sound indicator (< 95m)
                if (va != null)
                {
                    for (int i = 0; i < va.Vehicles.Count; i++)
                    {
                        var v = va.Vehicles[i];
                        if (v.root == null || v == _pc.ActiveVehicle || Mathf.Abs(v.speed) < 2.5f) continue;
                        Vector3 toV = v.root.transform.position - _pc.PlayerPos; toV.y = 0f;
                        float dist = toV.magnitude;
                        if (dist > 95f) continue;
                        if (rUsed < _ringSoundPivots.Count)
                        {
                            float ang = Vector3.SignedAngle(camFwd, toV.normalized, Vector3.up);
                            _ringSoundPivots[rUsed].gameObject.SetActive(true);
                            _ringSoundPivots[rUsed].localRotation = Quaternion.Euler(0f, 0f, -ang);
                            _ringSoundArcs[rUsed].color = new Color(1f, 0.78f, 0.24f, 0.78f);
                            _ringSoundIcons[rUsed].color = new Color(1f, 0.84f, 0.32f, 0.90f);
                            _ringSoundIcons[rUsed].text = "载具";
                            rUsed++;
                        }
                        if (mUsed < _mmSoundPivots.Count)
                        {
                            Vector2 rel = new Vector2(toV.x / mmHalfWorld, toV.z / mmHalfWorld);
                            if (rel.magnitude > 0.92f) rel = rel.normalized * 0.92f;
                            _mmSoundPivots[mUsed].gameObject.SetActive(true);
                            _mmSoundPivots[mUsed].anchoredPosition = rel * 86f;
                            _mmSoundBgs[mUsed].color = new Color(1f, 0.72f, 0.16f, 0.90f);
                            _mmSoundTexts[mUsed].text = "车";
                            mUsed++;
                        }
                    }
                }
            }

            for (int i = rUsed; i < _ringSoundPivots.Count; i++) _ringSoundPivots[i].gameObject.SetActive(false);
            for (int i = mUsed; i < _mmSoundPivots.Count; i++) _mmSoundPivots[i].gameObject.SetActive(false);

            // Rotate Peacekeeper Elite Minimap center vision cone with player Yaw
            if (_mmPlayerCone != null)
                _mmPlayerCone.localRotation = Quaternion.Euler(0f, 0f, -_pc.Yaw);
        }

        private void RefreshMinimap(ErangelVehiclesAndAir va, ErangelSoldierAndAI ai)
        {
            int s = 256;
            Color32 blueCol = new Color32(55, 145, 255, 255);
            Color32 whiteCol = new Color32(248, 250, 255, 255);

            if (_minimapBasePixels == null && _pc.WorldBuilder != null)
            {
                _minimapBasePixels = new Color32[s * s];
                var wb = _pc.WorldBuilder;
                for (int y = 0; y < s; y++)
                {
                    float wz = -ErangelData.WORLD_HALF + (y / (float)s) * (ErangelData.WORLD_HALF * 2f);
                    for (int x = 0; x < s; x++)
                    {
                        float wx = -ErangelData.WORLD_HALF + (x / (float)s) * (ErangelData.WORLD_HALF * 2f);
                        float h = wb.GetHeight(wx, wz);
                        Color col;
                        if (h < ErangelData.WATER_LEVEL - 0.6f) col = new Color(0.11f, 0.28f, 0.43f);
                        else if (h < ErangelData.WATER_LEVEL + 0.15f) col = new Color(0.18f, 0.42f, 0.54f);
                        else if (h < ErangelData.WATER_LEVEL + 1.1f) col = new Color(0.76f, 0.70f, 0.52f);
                        else
                        {
                            float t = Mathf.Clamp01((h - 3f) / 24f);
                            float hR = wb.GetHeight(wx + 12f, wz);
                            float shade = Mathf.Clamp((h - hR) * 0.08f, -0.14f, 0.14f);
                            col = Color.Lerp(new Color(0.32f, 0.45f, 0.26f), new Color(0.50f, 0.48f, 0.32f), t);
                            col.r += shade; col.g += shade; col.b += shade * 0.7f;
                        }
                        if (x % 32 == 0 || y % 32 == 0)
                            col = Color.Lerp(col, new Color(0.90f, 0.94f, 1.0f), 0.20f);
                        _minimapBasePixels[y * s + x] = col;
                    }
                }
                // Draw realistic yellow-tan Erangel highway road network connecting cities!
                Color32 roadCol = new Color32(218, 194, 134, 255);
                for (int i = 0; i < ErangelData.Cities.Count - 1; i++)
                {
                    Vector2 a = ErangelData.Cities[i].pos;
                    Vector2 b = ErangelData.Cities[(i + 1) % ErangelData.Cities.Count].pos;
                    if (Vector2.Distance(a, b) < 950f)
                    {
                        for (int k = 0; k <= 28; k++)
                            PlotDot(_minimapBasePixels, s, Vector2.Lerp(a, b, k / 28f), 0, roadCol);
                    }
                }
                for (int i = 0; i < wb.BuildingFootprints.Count; i++)
                    PlotDot(_minimapBasePixels, s, wb.BuildingFootprints[i], 1, new Color32(204, 178, 138, 255));
                for (int b = -8; b <= 8; b++)
                {
                    PlotDot(_minimapBasePixels, s, new Vector2(-120f, -495f + b * 9f), 1, new Color32(222, 222, 222, 255));
                    PlotDot(_minimapBasePixels, s, new Vector2(260f, -495f + b * 9f), 1, new Color32(222, 222, 222, 255));
                }
            }

            if (_minimapBasePixels == null) return;
            System.Array.Copy(_minimapBasePixels, _minimapPixels, s * s);

            // Crisp blue zone & white safe zone rings
            for (int a = 0; a < 220; a++)
            {
                float rad = a * (Mathf.PI * 2f / 220f);
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                PlotDot(_minimapPixels, s, _pc.ZoneCenter + dir * _pc.ZoneRadius, 0, blueCol);
                PlotDot(_minimapPixels, s, _pc.ZoneCenter + dir * _pc.NextZoneRadius, 0, whiteCol);
            }

            // White dashed guidance line from player to safe zone when outside next safe zone
            Vector2 p2 = new Vector2(_pc.PlayerPos.x, _pc.PlayerPos.z);
            if (Vector2.Distance(p2, _pc.ZoneCenter) > _pc.NextZoneRadius)
            {
                Vector2 edgePt = _pc.ZoneCenter + (p2 - _pc.ZoneCenter).normalized * _pc.NextZoneRadius;
                for (int k = 0; k <= 20; k++)
                    if (k % 2 == 0) PlotDot(_minimapPixels, s, Vector2.Lerp(p2, edgePt, k / 20f), 0, whiteCol);
            }

            // C-130 White Dashed Flight Path Line
            if (va != null && (_pc.Phase == GamePhase.PlaneFlight || _pc.Phase == GamePhase.Skydive || _pc.Phase == GamePhase.Parachute))
            {
                Vector2 ps = new Vector2(va.PlaneStart.x, va.PlaneStart.z);
                Vector2 pe = new Vector2(va.PlaneEnd.x, va.PlaneEnd.z);
                for (int k = 0; k <= 44; k++)
                    if (k % 2 == 0) PlotDot(_minimapPixels, s, Vector2.Lerp(ps, pe, k / 44f), 1, whiteCol);
                if (va.C130Root != null)
                    PlotDot(_minimapPixels, s, new Vector2(va.C130Root.position.x, va.C130Root.position.z), 3, new Color32(255, 240, 120, 255));
            }

            if (_pc.HasWaypoint)
                PlotDot(_minimapPixels, s, _pc.WaypointXZ, 3, new Color32(255, 215, 20, 255));

            for (int i = 0; i < va.Vehicles.Count; i++)
                if (va.Vehicles[i].root != null)
                    PlotDot(_minimapPixels, s, new Vector2(va.Vehicles[i].root.transform.position.x, va.Vehicles[i].root.transform.position.z), 1, new Color32(80, 238, 120, 255));

            for (int i = 0; i < va.Airdrops.Count; i++)
                if (va.Airdrops[i].root != null)
                    PlotDot(_minimapPixels, s, new Vector2(va.Airdrops[i].root.transform.position.x, va.Airdrops[i].root.transform.position.z), 3, new Color32(255, 65, 65, 255));

            // Full-Map Enemy Radar Cheat (all alive bots in bright red!)
            if (ai != null && _pc.Cheat.espMapRadar)
            {
                for (int i = 0; i < ai.Bots.Count; i++)
                {
                    var b = ai.Bots[i];
                    if (!b.alive) continue;
                    PlotDot(_minimapPixels, s, new Vector2(b.pos.x, b.pos.z), 2, new Color32(255, 42, 42, 255));
                }
            }

            // Player golden marker on full map
            PlotDot(_minimapPixels, s, p2, 3, new Color32(255, 224, 52, 255));

            _minimapTex.SetPixels32(_minimapPixels);
            _minimapTex.Apply(false);

            // Peacekeeper Elite Zoomed-In Local Minimap UV Crop (~308m radius centered on player!)
            if (_minimapImg != null)
            {
                float span = 0.28f;
                float u = Mathf.Clamp((p2.x + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f) - span * 0.5f, 0f, 1f - span);
                float v = Mathf.Clamp((p2.y + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f) - span * 0.5f, 0f, 1f - span);
                _minimapImg.uvRect = new Rect(u, v, span, span);
            }
            if (_fullMapImg != null)
                _fullMapImg.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        private static void PlotDot(Color32[] px, int s, Vector2 wpos, int r, Color32 col)
        {
            int cx = Mathf.Clamp((int)((wpos.x + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f) * s), 0, s - 1);
            int cy = Mathf.Clamp((int)((wpos.y + ErangelData.WORLD_HALF) / (ErangelData.WORLD_HALF * 2f) * s), 0, s - 1);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx >= 0 && nx < s && ny >= 0 && ny < s) px[ny * s + nx] = col;
                }
        }

        private static string FormatCompass(float yaw)
        {
            string dir = "N";
            if (yaw >= 22.5f && yaw < 67.5f) dir = "NE";
            else if (yaw >= 67.5f && yaw < 112.5f) dir = "E";
            else if (yaw >= 112.5f && yaw < 157.5f) dir = "SE";
            else if (yaw >= 157.5f && yaw < 202.5f) dir = "S";
            else if (yaw >= 202.5f && yaw < 247.5f) dir = "SW";
            else if (yaw >= 247.5f && yaw < 292.5f) dir = "W";
            else if (yaw >= 292.5f && yaw < 337.5f) dir = "NW";
            return "◀   " + dir + "  " + Mathf.RoundToInt(yaw) + "°   ▶";
        }

        private void RebuildArmoryPage()
        {
            if (_armoryGridRoot == null) return;
            for (int i = _armoryGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_armoryGridRoot.GetChild(i).gameObject);

            int start = _armoryPage * 9;
            int end = Mathf.Min(ErangelData.Weapons.Count, start + 9);
            for (int idx = start; idx < end; idx++)
            {
                int i = idx - start;
                WeaponDef wd = ErangelData.Weapons[idx];
                int col = i % 3;
                int row = i / 3;
                float bx = 18f + col * 160f;
                float by = -78f - row * 74f;
                WeaponDef captured = wd;
                ErangelUIFactory.MakeButton(_armoryGridRoot, "Wpn_" + wd.id, wd.name + "\n" + wd.cnClass, 17,
                    wd.isAirdrop ? new Color(0.42f, 0.28f, 0.12f, 0.94f) : new Color(0.15f, 0.20f, 0.28f, 0.92f), Color.white,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(bx, by), new Vector2(150f, 64f),
                    () => SelectLobbyWeapon(captured));
            }
        }

        private void RegisterEditableHuds()
        {
            string[] names = new string[]
            {
                "JoystickBase", "BtnFireLeft", "BtnBag", "BtnTPP", "BottomCenter",
                "BtnFireRight", "BtnADS", "BtnScope", "BtnReload",
                "BtnJump", "BtnCrouch", "BtnProne", "BtnLeanL", "BtnLeanR", "BtnLoot",
                "BtnDrive", "BtnDrop", "BtnCheat", "BtnSettings", "MinimapFrame",
                "BtnThrowMain", "BtnCancelThrow"
            };
            _editableHuds.Clear();
            _editableDefaultPos.Clear();
            for (int i = 0; i < names.Length; i++)
            {
                Transform t = _hudRoot.transform.Find(names[i]);
                if (t != null) RegisterSingleEditable(t.GetComponent<RectTransform>());
            }
        }

        private void RegisterSingleEditable(RectTransform rt)
        {
            if (rt == null || _editableHuds.Contains(rt)) return;
            if (rt.GetComponent<CanvasGroup>() == null) rt.gameObject.AddComponent<CanvasGroup>();
            _editableHuds.Add(rt);
            _editableDefaultPos.Add(rt.anchoredPosition);
            LoadSingleHud(rt);
        }

        private void EnterHudEditMode()
        {
            _settingsDrawer.SetActive(false);
            _cheatDrawer.SetActive(false);
            _hudEditBar.SetActive(true);
            if (_router != null) _router.IsHudEditMode = true;

            // Temporarily show conditional buttons so player can customize their position/size/opacity too!
            _wasDriveActive = _driveBtnGo != null && _driveBtnGo.activeSelf;
            _wasDropActive = _dropBtnGo != null && _dropBtnGo.activeSelf;
            if (_driveBtnGo != null) _driveBtnGo.SetActive(true);
            if (_dropBtnGo != null) _dropBtnGo.SetActive(true);
            if (_throwSys != null) _throwSys.SetEditModePreview(true);

            _selectedEditRt = _editableHuds.Count > 0 ? _editableHuds[0] : null;
            RefreshEditStatusLabel();
        }

        private void ExitHudEditMode()
        {
            SaveCustomHudLayout();
            _hudEditBar.SetActive(false);
            if (_router != null) _router.IsHudEditMode = false;
            if (_driveBtnGo != null) _driveBtnGo.SetActive(_wasDriveActive);
            if (_dropBtnGo != null) _dropBtnGo.SetActive(_wasDropActive);
            if (_throwSys != null) _throwSys.SetEditModePreview(false);
            RefreshEditStatusLabel();
            ShowBanner("全部自定义键位已保存！", 1.8f);
        }

        private void RefreshEditStatusLabel()
        {
            for (int i = 0; i < _editableHuds.Count; i++)
            {
                var rt = _editableHuds[i];
                if (rt == null) continue;
                var ol = rt.GetComponent<Outline>();
                bool isSel = (_router != null && _router.IsHudEditMode && rt == _selectedEditRt);
                if (isSel)
                {
                    if (ol == null) ol = rt.gameObject.AddComponent<Outline>();
                    ol.effectColor = new Color(1f, 0.82f, 0.12f, 1f);
                    ol.effectDistance = new Vector2(4f, -4f);
                    ol.enabled = true;
                }
                else if (ol != null) ol.enabled = false;
            }
            if (_editSelLabel == null || _selectedEditRt == null) return;
            int pctS = Mathf.RoundToInt(_selectedEditRt.localScale.x * 100f);
            CanvasGroup cg = _selectedEditRt.GetComponent<CanvasGroup>();
            int pctA = Mathf.RoundToInt((cg != null ? cg.alpha : 1f) * 100f);
            _editSelLabel.text = "已选中: " + _selectedEditRt.name + "  |  大小 " + pctS + "%  |  透明度 " + pctA + "%  (直接拖动移动)";
        }

        private void ScaleSelectedHud(float delta)
        {
            if (_selectedEditRt == null) return;
            float s = Mathf.Clamp(_selectedEditRt.localScale.x + delta, 0.55f, 1.65f);
            _selectedEditRt.localScale = Vector3.one * s;
            RefreshEditStatusLabel();
        }

        private void CycleSelectedHudAlpha()
        {
            if (_selectedEditRt == null) return;
            CanvasGroup cg = _selectedEditRt.GetComponent<CanvasGroup>();
            if (cg == null) cg = _selectedEditRt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = cg.alpha > 0.85f ? 0.70f : (cg.alpha > 0.60f ? 0.50f : (cg.alpha > 0.40f ? 0.30f : 1.0f));
            RefreshEditStatusLabel();
        }

        private void SaveCustomHudLayout()
        {
            for (int i = 0; i < _editableHuds.Count; i++)
            {
                RectTransform rt = _editableHuds[i];
                string k = "Hud_" + rt.name;
                PlayerPrefs.SetFloat(k + "_x", rt.anchoredPosition.x);
                PlayerPrefs.SetFloat(k + "_y", rt.anchoredPosition.y);
                PlayerPrefs.SetFloat(k + "_s", rt.localScale.x);
                CanvasGroup cg = rt.GetComponent<CanvasGroup>();
                PlayerPrefs.SetFloat(k + "_a", cg != null ? cg.alpha : 1f);
            }
            PlayerPrefs.Save();
        }

        private void LoadSingleHud(RectTransform rt)
        {
            string k = "Hud_" + rt.name;
            if (!PlayerPrefs.HasKey(k + "_x")) return;
            rt.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(k + "_x"), PlayerPrefs.GetFloat(k + "_y"));
            float s = Mathf.Clamp(PlayerPrefs.GetFloat(k + "_s", 1f), 0.55f, 1.65f);
            rt.localScale = Vector3.one * s;
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = Mathf.Clamp(PlayerPrefs.GetFloat(k + "_a", 1f), 0.25f, 1f);
        }

        private void LoadCustomHudLayout()
        {
            for (int i = 0; i < _editableHuds.Count; i++)
                LoadSingleHud(_editableHuds[i]);
        }

        private void ResetCustomHudLayout()
        {
            for (int i = 0; i < _editableHuds.Count; i++)
            {
                RectTransform rt = _editableHuds[i];
                rt.anchoredPosition = _editableDefaultPos[i];
                rt.localScale = Vector3.one;
                CanvasGroup cg = rt.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                string k = "Hud_" + rt.name;
                PlayerPrefs.DeleteKey(k + "_x");
                PlayerPrefs.DeleteKey(k + "_y");
                PlayerPrefs.DeleteKey(k + "_s");
                PlayerPrefs.DeleteKey(k + "_a");
            }
            PlayerPrefs.Save();
            RefreshEditStatusLabel();
            ShowBanner("全部按键已重置为默认布局", 1.6f);
        }
    }
}
