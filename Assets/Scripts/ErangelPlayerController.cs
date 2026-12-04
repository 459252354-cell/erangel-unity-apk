using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public class ErangelPlayerController : MonoBehaviour
    {
        public GamePhase Phase { get; private set; } = GamePhase.Lobby;
        public Vector3 PlayerPos { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float VerticalVel { get; private set; }
        public bool IsVerticalDive { get; private set; }
        public bool HasWaypoint { get; private set; }
        public Vector2 WaypointXZ { get; private set; }
        public ErangelWorldBuilder WorldBuilder => _wb;

        public float HP { get; private set; } = 100f;
        public float Energy { get; private set; } = 35f;
        public int HelmetLevel { get; private set; } = 1;
        public int VestLevel { get; private set; } = 1;
        public int BagLevel { get; private set; } = 1;
        public int MedkitCount { get; private set; } = 3;
        public int EnergyDrinkCount { get; private set; } = 2;
        public int GrenadeCount { get; private set; } = 3;
        public ThrowKind CurrentThrowKind { get; private set; } = ThrowKind.Frag;
        public int Kills { get; private set; } = 0;

        public bool IsFPP { get; private set; } = false;
        public bool IsADS { get; private set; } = false;
        public bool AutoLoot { get; private set; } = true;
        public int GyroMode { get; private set; } = 0; // 0=关闭, 1=开镜开启, 2=总是开启
        public int GyroSensIndex { get; private set; } = 1; // 0=100%, 1=180%, 2=260%, 3=350%
        private static readonly float[] GyroSensVals = new float[] { 1.0f, 1.8f, 2.6f, 3.5f };
        public static readonly string[] GyroModeNames = new string[] { "关闭", "开镜开启", "总是开启" };
        public static readonly string[] GyroSensNames = new string[] { "100%", "180%", "260%", "350%" };

        public WeaponSlotState[] Slots { get; private set; } = new WeaponSlotState[3];
        public int ActiveSlotIndex { get; private set; } = 0;
        public WeaponSlotState ActiveSlot => Slots[ActiveSlotIndex];

        public CheatState Cheat { get; private set; } = new CheatState();
        public VehicleEntity ActiveVehicle { get; private set; }

        public Vector2 ZoneCenter { get; private set; } = new Vector2(-50f, -20f);
        public float ZoneRadius { get; private set; } = 980f;
        public float NextZoneRadius { get; private set; } = 680f;
        public int ZonePhase { get; private set; } = 1;

        public float CastTimer { get; private set; }
        public float CastDuration { get; private set; }
        public float CrosshairSpread { get; private set; }
        public string CastText { get; private set; } = "";

        private Camera _cam;
        private ErangelWorldBuilder _wb;
        private ErangelVehiclesAndAir _va;
        private ErangelSoldierAndAI _ai;
        private ErangelUIController _ui;

        private SoldierVisual _playerVisual;
        private Transform _fpGunHolder;
        private GameObject _fpGunObj;
        private Light _muzzleLight;
        private float _muzzleFlashTimer = 0f;
        private float _gunKickZ = 0f;
        private float _gunKickPitch = 0f;
        private float _walkBobT = 0f;
        private float _camShake = 0f;
        private float _gunDrawT = 0f;
        private float _curEyeH = 1.66f;
        private float _curLean = 0f;
        private GameObject _blueZoneWall;
        private GameObject _parachuteCanopy;
        private GameObject _waypointBeam;
        private Material _tracerMat;

        private float _lobbyOrbitYaw = 180f;
        private int _lobbyArmorLv = 1;
        private WeaponDef _lobbyPrimary;

        private float _spawnCountdown = 0f;
        private float _combatGraceTimer = 0f;
        private float _fireCooldown = 0f;
        private float _stepTimer = 0f;
        private int _posture = 0; // 0=stand, 1=crouch, 2=prone
        private int _lean = 0;    // -1, 0, 1
        private bool _grounded = true;
        private System.Action _onCastDone;

        public void InitPlayer(Camera cam, ErangelWorldBuilder wb, ErangelVehiclesAndAir va, ErangelSoldierAndAI ai, ErangelUIController ui)
        {
            _cam = cam;
            _wb = wb;
            _va = va;
            _ai = ai;
            _ui = ui;

            _lobbyPrimary = ErangelData.FindWeapon("m416");
            GyroMode = PlayerPrefs.GetInt("Erangel_GyroMode", 0);
            GyroSensIndex = Mathf.Clamp(PlayerPrefs.GetInt("Erangel_GyroSens", 1), 0, 3);
            if (SystemInfo.supportsGyroscope) Input.gyro.enabled = (GyroMode > 0);
            ResetWeaponSlots();

            // Build player 3D soldier visual (used in Lobby & TPP)
            _playerVisual = ErangelSoldierAndAI.BuildSoldierVisual(null, _wb.LobbyStagePos, new Color(0.20f, 0.25f, 0.30f), _lobbyArmorLv, _lobbyPrimary, false);
            _playerVisual.root.name = "PlayerSoldier";

            // First-person gun holder attached to camera
            _fpGunHolder = new GameObject("FPGunHolder").transform;
            _fpGunHolder.SetParent(_cam.transform, false);
            _fpGunHolder.localPosition = new Vector3(0.24f, -0.23f, 0.54f);
            _fpGunHolder.localScale = Vector3.one * 0.62f;
            GameObject ml = new GameObject("MuzzleLight"); ml.transform.SetParent(_cam.transform, false);
            ml.transform.localPosition = new Vector3(0.24f, -0.15f, 1.05f);
            _muzzleLight = ml.AddComponent<Light>(); _muzzleLight.type = LightType.Point;
            _muzzleLight.color = new Color(1f, 0.72f, 0.28f); _muzzleLight.range = 8f; _muzzleLight.intensity = 0f;

            // Real 3D Parachute OBJ with canopy + harness cords & authentic texture
            _parachuteCanopy = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Parachute", null, 7.6f, ErangelPBRTextures.MatParachute, true);
            if (_parachuteCanopy == null)
            {
                _parachuteCanopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _parachuteCanopy.transform.localScale = new Vector3(5.2f, 1.2f, 5.2f);
                Object.Destroy(_parachuteCanopy.GetComponent<Collider>());
                _parachuteCanopy.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatParachute;
            }
            _parachuteCanopy.name = "PlayerParachute";
            _parachuteCanopy.SetActive(false);

            // Blue Zone cylinder wall
            _blueZoneWall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _blueZoneWall.name = "BlueZoneWall";
            Object.Destroy(_blueZoneWall.GetComponent<Collider>());
            _blueZoneWall.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatBlueZone;
            _blueZoneWall.SetActive(false);
            _waypointBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _waypointBeam.name = "WaypointBeacon";
            Object.Destroy(_waypointBeam.GetComponent<Collider>());
            _waypointBeam.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.85f, 0.12f, 0.38f));
            _waypointBeam.transform.localScale = new Vector3(1.2f, 180f, 1.2f);
            _waypointBeam.SetActive(false);
            _tracerMat = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.90f, 0.45f, 0.65f));

            EnterLobby();
        }

        private void ResetWeaponSlots()
        {
            Slots[0] = MakeSlot(_lobbyPrimary != null ? _lobbyPrimary : ErangelData.FindWeapon("m416"), 0);
            Slots[1] = MakeSlot(ErangelData.FindWeapon("p90"), 1);
            Slots[2] = MakeSlot(ErangelData.FindWeapon("kar98k"), 5);
            ActiveSlotIndex = 0;
        }

        private WeaponSlotState MakeSlot(WeaponDef def, int scopeIdx)
        {
            return new WeaponSlotState
            {
                def = def,
                ammoInMag = def.magSize,
                reserveAmmo = def.magSize * 5,
                scopeIndex = scopeIdx
            };
        }

        public void SetLobbyPrimaryWeapon(WeaponDef def)
        {
            _lobbyPrimary = def;
            if (Slots[0] != null) Slots[0] = MakeSlot(def, 0);
            ErangelSoldierAndAI.ApplyGunVisual(_playerVisual, def);
        }

        public void SetLobbyArmorLevel(int lv)
        {
            _lobbyArmorLv = lv;
            HelmetLevel = lv;
            VestLevel = lv;
            ErangelSoldierAndAI.ApplyArmorVisual(_playerVisual, lv);
        }

        public void SetFPP(bool fpp)
        {
            IsFPP = fpp;
            RefreshViewModel();
        }

        public void ToggleFPP()
        {
            IsFPP = !IsFPP;
            RefreshViewModel();
        }

        public void ToggleAutoLoot() { AutoLoot = !AutoLoot; }
        public void ClearWaypoint() { HasWaypoint = false; if (_waypointBeam != null) _waypointBeam.SetActive(false); }

        public void SetWaypoint(Vector2 xz)
        {
            HasWaypoint = true;
            WaypointXZ = xz;
            if (_waypointBeam != null) { _waypointBeam.SetActive(true); _waypointBeam.transform.position = new Vector3(xz.x, 180f, xz.y); }
            _ui.ShowBanner("已标点 (" + Mathf.RoundToInt(Vector2.Distance(new Vector2(PlayerPos.x, PlayerPos.z), xz)) + "m)", 1.6f);
        }
        public void CycleGyroMode() { GyroMode = (GyroMode + 1) % 3; PlayerPrefs.SetInt("Erangel_GyroMode", GyroMode); PlayerPrefs.Save(); if (SystemInfo.supportsGyroscope) Input.gyro.enabled = (GyroMode > 0); _ui.ShowBanner("陀螺仪: " + GyroModeNames[GyroMode], 1.5f); }
        public void CycleGyroSens() { GyroSensIndex = (GyroSensIndex + 1) % GyroSensVals.Length; PlayerPrefs.SetInt("Erangel_GyroSens", GyroSensIndex); PlayerPrefs.Save(); }

        private void RefreshViewModel()
        {
            if (_fpGunObj != null) Destroy(_fpGunObj);
            if (ActiveSlot != null && ActiveSlot.def != null)
            {
                _fpGunObj = ErangelSoldierAndAI.BuildGunModel(_fpGunHolder, ActiveSlot.def);
                ErangelSoldierAndAI.ApplyGunVisual(_playerVisual, ActiveSlot.def);
            }
            bool showFP = Phase == GamePhase.GroundCombat && IsFPP && !IsADS && ActiveVehicle == null;
            _fpGunHolder.gameObject.SetActive(showFP);
            bool showBody = Phase == GamePhase.Lobby || !IsFPP || Phase == GamePhase.Skydive || Phase == GamePhase.Parachute;
            if (_playerVisual != null && _playerVisual.root != null)
                _playerVisual.root.SetActive(showBody);
        }

        public void EnterLobby()
        {
            Phase = GamePhase.Lobby;
            ActiveVehicle = null;
            IsADS = false;
            _cam.fieldOfView = 55f;
            _posture = 0;
            _lean = 0;
            _curLean = 0f;
            CastTimer = 0f;
            CastText = "";
            _blueZoneWall.SetActive(false);
            if (_waypointBeam == null)
            {
                _waypointBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _waypointBeam.name = "WaypointBeacon";
                Object.Destroy(_waypointBeam.GetComponent<Collider>());
                _waypointBeam.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.85f, 0.12f, 0.38f));
                _waypointBeam.transform.localScale = new Vector3(1.2f, 180f, 1.2f);
            }
            _waypointBeam.SetActive(false);
            if (_tracerMat == null)
                _tracerMat = ErangelPBRTextures.CreateTransMat(new Color(1f, 0.90f, 0.45f, 0.65f));
            _parachuteCanopy.SetActive(false);
            ClearWaypoint();

            PlayerPos = _wb.LobbyStagePos;
            _playerVisual.root.transform.position = PlayerPos;
            _playerVisual.root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            _playerVisual.root.SetActive(true);
            _fpGunHolder.gameObject.SetActive(false);

            ErangelAudioSystem.Instance?.SetAmbientLoop(0);
            ErangelAudioSystem.Instance?.SetLobbyBgmActive(true);
            _ui.SetPhaseUI(GamePhase.Lobby);
        }

        public void ReturnToLobby()
        {
            _ai.ClearBots();
            EnterLobby();
        }

        public void StartMatch(bool fullErangelFlow)
        {
            HP = 100f;
            Energy = 40f;
            HelmetLevel = _lobbyArmorLv;
            VestLevel = _lobbyArmorLv;
            BagLevel = _lobbyArmorLv >= 3 ? 3 : 1;
            MedkitCount = 3;
            EnergyDrinkCount = 2;
            GrenadeCount = 3;
            Kills = 0;
            IsADS = false;
            ActiveVehicle = null;
            _posture = 0;
            _lean = 0;
            CastTimer = 0f;
            ZonePhase = 1;
            ZoneRadius = 980f;
            NextZoneRadius = 680f;
            ZoneCenter = new Vector2(-85f, -35f);
            ClearWaypoint();

            ResetWeaponSlots();
            _ai.SpawnBots(_wb, 99, fullErangelFlow);
            _combatGraceTimer = fullErangelFlow ? 12f : 5f;
            _blueZoneWall.SetActive(true);
            ErangelAudioSystem.Instance?.SetLobbyBgmActive(false);

            if (fullErangelFlow)
            {
                Phase = GamePhase.SpawnIsland;
                _spawnCountdown = 8f;
                PlayerPos = _wb.SpawnIslandPos;
                Yaw = 220f; Pitch = 0f;
                _ui.SetPhaseUI(Phase);
                _ui.ShowBanner("出生岛准备中 · 8秒后登机起飞！", 3.5f);
            }
            else
            {
                Phase = GamePhase.GroundCombat;
                float px = -95f, pz = -45f;
                PlayerPos = new Vector3(px, _wb.GetHeight(px, pz) + 0.2f, pz);
                Yaw = 0f; Pitch = 0f;
                _ui.SetPhaseUI(Phase);
                _ui.ShowBanner("已空降 P城 Pochinki · 祝你好运！", 3.0f);
            }
            RefreshViewModel();
        }

        public void JumpFromPlane()
        {
            if (Phase != GamePhase.PlaneFlight) return;
            Phase = GamePhase.Skydive;
            VerticalVel = -35f;
            Pitch = 28f;
            ErangelAudioSystem.Instance?.SetAmbientLoop(3);
            _ui.SetPhaseUI(Phase);
            _ui.ShowBanner("自由落体中 · 前推轮盘到底或视角朝下即可 234 km/h 垂直速降！", 2.8f);
            RefreshViewModel();
        }

        public void ManualOpenChute()
        {
            if (Phase != GamePhase.Skydive) return;
            float gh = _wb.GetHeight(PlayerPos.x, PlayerPos.z);
            if (PlayerPos.y - gh > 620f) return;
            Phase = GamePhase.Parachute;
            _parachuteCanopy.SetActive(true);
            _ui.ShowBanner("已手动开伞 · 摇杆控制滑翔落点！", 2.0f);
        }

        public void CheatGiveFullGear()
        {
            HelmetLevel = 3; VestLevel = 3; BagLevel = 3;
            MedkitCount = 10; EnergyDrinkCount = 10; GrenadeCount = 12;
            HP = 100f; Energy = 100f;
            WeaponDef m4 = ErangelData.Weapons.Find(w => w.id == "m416") ?? ErangelData.Weapons[0];
            WeaponDef awm = ErangelData.Weapons.Find(w => w.id == "awm") ?? ErangelData.Weapons[1];
            Slots[0] = new WeaponSlotState { def = m4, ammoInMag = m4.magSize, reserveAmmo = 360, scopeIndex = 3 };
            Slots[1] = new WeaponSlotState { def = awm, ammoInMag = awm.magSize, reserveAmmo = 80, scopeIndex = 5 };
            ErangelSoldierAndAI.ApplyArmorVisual(_playerVisual, 3);
            RefreshViewModel();
            _ui.ShowBanner("★ 一键满配神装已发放：三级套 + M416 + AWM(8倍)！", 2.4f);
        }

        public void CheatSpawnSuperAirdrop()
        {
            Vector3 dropSpot = PlayerPos + Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward * 14f;
            _va.SpawnAirdrop(dropSpot, true);
            _ui.ShowBanner("★ 金色超级空投已召唤至前方！", 2.4f);
        }

        public void CheatSummonVehicle()
        {
            if (_va == null || _va.Vehicles.Count == 0) return;
            VehicleEntity best = _va.Vehicles[0];
            float bestD = float.MaxValue;
            for (int i = 0; i < _va.Vehicles.Count; i++)
            {
                if (_va.Vehicles[i].root == null) continue;
                float d = Vector3.Distance(PlayerPos, _va.Vehicles[i].root.transform.position);
                if (d < bestD) { bestD = d; best = _va.Vehicles[i]; }
            }
            Vector3 sp = PlayerPos + Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward * 6.5f;
            sp.y = Mathf.Max(ErangelData.WATER_LEVEL, _wb.GetHeight(sp.x, sp.z));
            best.root.transform.position = sp;
            best.fuel = 100f;
            best.speed = 0f;
            _ui.ShowBanner("★ 已召唤满油载具: " + best.name, 2.2f);
        }

        public void CheatTeleportSafeZone()
        {
            float ty = Mathf.Max(ErangelData.WATER_LEVEL + 0.5f, _wb.GetHeight(ZoneCenter.x, ZoneCenter.y));
            PlayerPos = new Vector3(ZoneCenter.x, ty + 0.3f, ZoneCenter.y);
            VerticalVel = 0f;
            _ui.ShowBanner("★ 已瞬移至安全区中心！", 2.0f);
        }

        public void CheatLootMagnet()
        {
            if (_wb == null) return;
            int got = 0;
            for (int i = 0; i < _wb.GroundLoot.Count; i++)
            {
                var l = _wb.GroundLoot[i];
                if (l.collected) continue;
                if (Vector3.Distance(PlayerPos, l.worldPos) <= 95f)
                {
                    CollectLoot(l);
                    got++;
                }
            }
            _ui.ShowBanner("★ 全图吸物完成：已吸取周围 95m 内 " + got + " 件物资！", 2.2f);
        }

        public void CheatTeleportBehindEnemy()
        {
            BotEntity best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _ai.Bots.Count; i++)
            {
                var b = _ai.Bots[i];
                if (!b.alive) continue;
                float d = Vector3.Distance(PlayerPos, b.pos);
                if (d < bestD) { bestD = d; best = b; }
            }
            if (best == null) return;
            Vector3 back = Quaternion.Euler(0f, best.yaw, 0f) * Vector3.back * 3.5f;
            Vector3 tp = best.pos + back;
            tp.y = Mathf.Max(ErangelData.WATER_LEVEL + 0.3f, _wb.GetHeight(tp.x, tp.z));
            PlayerPos = tp;
            Yaw = best.yaw;
            VerticalVel = 0f;
            _ui.ShowBanner("★ 已瞬移至最近敌人「" + best.name + "」身后！", 2.2f);
        }

        public void CheatClearAllBots()
        {
            if (Phase != GamePhase.GroundCombat) return;
            int wiped = 0;
            for (int i = 0; i < _ai.Bots.Count; i++)
            {
                BotEntity b = _ai.Bots[i];
                if (!b.alive) continue;
                b.alive = false;
                Kills++;
                wiped++;
                if (b.visual != null && b.visual.root != null) Destroy(b.visual.root);
            }
            _ui.PushKillFeed("★ 战术清场：瞬间淘汰剩余 " + wiped + " 名敌人！");
            _ui.ShowEndModal(true, Kills, 1);
        }

        public void OnLookDrag(Vector2 delta)
        {
            if (Phase == GamePhase.Lobby)
            {
                _lobbyOrbitYaw += delta.x * 0.32f;
                return;
            }
            float sens = IsADS ? 0.11f : 0.24f;
            Yaw += delta.x * sens;
            Pitch = Mathf.Clamp(Pitch - delta.y * sens, -75f, 75f);
        }

        public void SwitchWeaponSlot(int idx)
        {
            if (idx < 0 || idx >= 3) return;
            ActiveSlotIndex = idx;
            IsADS = false;
            CastTimer = 0f;
            _gunDrawT = 1f;
            RefreshViewModel();
        }

        public void ToggleADS()
        {
            if (Phase != GamePhase.GroundCombat || ActiveVehicle != null) return;
            IsADS = !IsADS;
            RefreshViewModel();
        }

        public void CycleScope()
        {
            ActiveSlot.scopeIndex = (ActiveSlot.scopeIndex + 1) % ErangelData.ScopeNames.Length;
        }

        public void StartReload()
        {
            if (CastTimer > 0f) return;
            WeaponSlotState s = ActiveSlot;
            if (s.ammoInMag >= s.def.magSize || s.reserveAmmo <= 0) return;
            ErangelAudioSystem.Instance?.PlayReload();
            StartCast("正在换弹 " + s.def.name + "...", s.def.reloadTime, () =>
            {
                int need = s.def.magSize - s.ammoInMag;
                int take = Mathf.Min(need, s.reserveAmmo);
                s.ammoInMag += take;
                s.reserveAmmo -= take;
            });
        }

        public void Jump()
        {
            if (Phase == GamePhase.PlaneFlight) { JumpFromPlane(); return; }
            if (ActiveVehicle != null) return;
            if (_grounded)
            {
                _posture = 0;
                VerticalVel = Cheat.highJump ? 16.5f : (Cheat.superSpeed ? 10.5f : 7.2f);
                _grounded = false;
            }
        }

        public void ToggleCrouch() { _posture = (_posture == 1) ? 0 : 1; }
        public void ToggleProne() { _posture = (_posture == 2) ? 0 : 2; }
        public void ToggleLean(int dir) { _lean = (_lean == dir) ? 0 : dir; }

        public void UseMedkit()
        {
            if (MedkitCount <= 0 || HP >= 100f || CastTimer > 0f) return;
            ErangelAudioSystem.Instance?.PlayHeal();
            StartCast("正在使用急救包...", 3.0f, () =>
            {
                MedkitCount--;
                HP = Mathf.Min(100f, HP + 75f);
            });
        }

        public void UseEnergyDrink()
        {
            if (EnergyDrinkCount <= 0) return;
            EnergyDrinkCount--;
            Energy = Mathf.Min(100f, Energy + 40f);
            ErangelAudioSystem.Instance?.PlayHeal();
        }

        public void SetThrowKind(ThrowKind kind) { CurrentThrowKind = kind; }
        public void ConsumeGrenade() { if (GrenadeCount > 0) GrenadeCount--; }

        public void LaunchCookedThrowable(ThrowKind kind, Vector3 startPos, Vector3 launchVel, float fuse)
        {
            if (GrenadeCount <= 0 || Phase != GamePhase.GroundCombat) return;
            GrenadeCount--;
            GameObject projGo = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Grenade", null, 0.28f, ErangelPBRTextures.MatWeaponMetal, true);
            if (projGo == null)
            {
                projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGo.transform.localScale = Vector3.one * 0.22f;
                Object.Destroy(projGo.GetComponent<Collider>());
                projGo.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatWeaponMetal;
            }
            projGo.transform.position = startPos;
            var proj = projGo.AddComponent<ErangelThrownProjectile>();
            proj.Launch(launchVel, fuse, _wb, hitPos => DetonateThrowableAt(kind, hitPos, false));
        }

        public void DetonateThrowableAt(ThrowKind kind, Vector3 hitPos, bool inHand)
        {
            if (kind == ThrowKind.Smoke) { ErangelVFXSystem.SpawnSmokeGrenade(hitPos); _ui.ShowBanner("烟雾弹已扩散", 1.4f); }
            else if (kind == ThrowKind.Molotov) { ErangelVFXSystem.SpawnMolotovFire(hitPos); TriggerExplosion(hitPos, 7f, 48f); }
            else if (kind == ThrowKind.Stun) { ErangelAudioSystem.Instance?.PlayExplosion(); if (Vector3.Distance(PlayerPos, hitPos) < 20f) _ui.TriggerStunFlash(); }
            else
            {
                TriggerExplosion(hitPos, 15f, 105f);
                if (inHand) TakePlayerDamage(85f, hitPos);
            }
        }

        public void CycleThrowKind()
        {
            CurrentThrowKind = (ThrowKind)(((int)CurrentThrowKind + 1) % 4);
        }

        public void ThrowGrenade()
        {
            if (GrenadeCount <= 0 || Phase != GamePhase.GroundCombat) return;
            GrenadeCount--;
            ThrowKind kind = CurrentThrowKind;
            GameObject projGo = ErangelPBRTextures.LoadNormalizedFBX("Models/Props/Grenade", null, 0.28f, ErangelPBRTextures.MatWeaponMetal, true);
            if (projGo == null)
            {
                projGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGo.transform.localScale = Vector3.one * 0.22f;
                Object.Destroy(projGo.GetComponent<Collider>());
                projGo.GetComponent<Renderer>().sharedMaterial = ErangelPBRTextures.MatWeaponMetal;
            }
            projGo.transform.position = _cam.transform.position + _cam.transform.forward * 0.9f + Vector3.up * 0.1f;
            Vector3 launchVel = _cam.transform.forward * 22f + Vector3.up * 6.5f;
            float fuse = (kind == ThrowKind.Frag) ? 1.55f : 0.95f;
            var proj = projGo.AddComponent<ErangelThrownProjectile>();
            _ui.ShowBanner("已投掷 " + ErangelData.ThrowNames[(int)kind] + "...", 1.1f);
            proj.Launch(launchVel, fuse, _wb, hitPos =>
            {
                if (kind == ThrowKind.Smoke) { ErangelVFXSystem.SpawnSmokeGrenade(hitPos); _ui.ShowBanner("烟雾弹已扩散", 1.4f); }
                else if (kind == ThrowKind.Molotov) { ErangelVFXSystem.SpawnMolotovFire(hitPos); TriggerExplosion(hitPos, 7f, 48f); }
                else if (kind == ThrowKind.Stun) { ErangelAudioSystem.Instance?.PlayExplosion(); if (Vector3.Distance(PlayerPos, hitPos) < 20f) _ui.TriggerStunFlash(); }
                else TriggerExplosion(hitPos, 15f, 105f);
            });
        }

        private void TriggerExplosion(Vector3 center, float radius, float maxDmg)
        {
            ErangelAudioSystem.Instance?.PlayExplosion();
            float expDist = Vector3.Distance(PlayerPos, center);
            if (expDist < 38f) _camShake = Mathf.Max(_camShake, (1f - expDist / 38f) * 0.35f);
            ErangelVFXSystem.SpawnExplosion(center, Mathf.Clamp(radius / 12f, 0.7f, 1.5f));

            for (int i = 0; i < _ai.Bots.Count; i++)
            {
                BotEntity b = _ai.Bots[i];
                if (!b.alive) continue;
                float d = Vector3.Distance(center, b.pos);
                if (d < radius)
                    DamageBot(b, maxDmg * (1f - d / radius), false);
            }
        }

        public VehicleEntity FindNearestVehicle(float maxDist)
        {
            VehicleEntity best = null;
            float bd = maxDist;
            for (int i = 0; i < _va.Vehicles.Count; i++)
            {
                var v = _va.Vehicles[i];
                if (v.root == null) continue;
                float d = Vector3.Distance(PlayerPos, v.root.transform.position);
                if (d < bd) { bd = d; best = v; }
            }
            return best;
        }

        public void ToggleVehicle()
        {
            if (ActiveVehicle != null)
            {
                PlayerPos = ActiveVehicle.root.transform.position + ActiveVehicle.root.transform.right * 2.6f;
                PlayerPos = new Vector3(PlayerPos.x, _wb.GetHeight(PlayerPos.x, PlayerPos.z) + 0.2f, PlayerPos.z);
                ActiveVehicle.speed = 0f;
                ActiveVehicle = null;
                ErangelAudioSystem.Instance?.SetAmbientLoop(0);
                RefreshViewModel();
            }
            else
            {
                VehicleEntity v = FindNearestVehicle(8f);
                if (v != null)
                {
                    ActiveVehicle = v;
                    IsADS = false;
                    ErangelAudioSystem.Instance?.SetAmbientLoop(1);
                    RefreshViewModel();
                }
            }
        }

        public void RefuelVehicle()
        {
            if (ActiveVehicle == null) return;
            ActiveVehicle.fuel = 100f;
            _ui.ShowBanner("载具燃油已加满 100%", 1.6f);
        }

        public List<LootItem> GetNearbyLoot(float radius)
        {
            var res = new List<LootItem>();
            for (int i = 0; i < _wb.GroundLoot.Count; i++)
            {
                LootItem it = _wb.GroundLoot[i];
                if (it.collected) continue;
                if (Vector3.Distance(PlayerPos, it.worldPos) <= radius)
                    res.Add(it);
            }
            return res;
        }

        public void CollectLoot(LootItem item)
        {
            if (item == null || item.collected) return;
            item.collected = true;
            if (item.visual != null) Destroy(item.visual);
            ErangelAudioSystem.Instance?.PlayClick();

            if (item.category == "weapon")
            {
                WeaponDef wd = ErangelData.FindWeapon(item.subKey);
                Slots[ActiveSlotIndex] = MakeSlot(wd, ActiveSlot.scopeIndex);
                RefreshViewModel();
            }
            else if (item.category == "med") MedkitCount += item.count;
            else if (item.category == "throw") GrenadeCount += item.count;
            else if (item.category == "scope")
            {
                if (int.TryParse(item.subKey, out int sc)) ActiveSlot.scopeIndex = Mathf.Clamp(sc, 0, ErangelData.ScopeNames.Length - 1);
            }
            else if (item.category == "armor")
            {
                if (item.subKey.StartsWith("helmet")) HelmetLevel = Mathf.Max(HelmetLevel, item.count);
                else VestLevel = Mathf.Max(VestLevel, item.count);
                ErangelSoldierAndAI.ApplyArmorVisual(_playerVisual, HelmetLevel);
            }
            _ui.ShowBanner("已拾取: " + item.label, 1.4f);
        }

        private void StartCast(string text, float dur, System.Action onDone)
        {
            CastText = text;
            CastDuration = dur;
            CastTimer = dur;
            _onCastDone = onDone;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Phase == GamePhase.Lobby)
            {
                UpdateLobbyCamera(dt);
                return;
            }

            // Keyboard fallbacks for desktop/testing
            if (Input.GetKeyDown(KeyCode.Space)) Jump();
            if (Input.GetKeyDown(KeyCode.R)) StartReload();
            if (Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            if (Input.GetKeyDown(KeyCode.Z)) ToggleProne();
            if (Input.GetKeyDown(KeyCode.F)) ToggleVehicle();
            if (Input.GetKeyDown(KeyCode.V)) ToggleFPP();

            if (CastTimer > 0f)
            {
                CastTimer -= dt;
                if (CastTimer <= 0f)
                {
                    CastTimer = 0f;
                    var cb = _onCastDone;
                    _onCastDone = null;
                    cb?.Invoke();
                }
            }

            if (Phase == GamePhase.SpawnIsland) UpdateSpawnIsland(dt);
            else if (Phase == GamePhase.PlaneFlight) UpdatePlaneFlight(dt);
            else if (Phase == GamePhase.Skydive || Phase == GamePhase.Parachute) UpdateSkydive(dt);
            else if (Phase == GamePhase.GroundCombat) UpdateGroundCombat(dt);

            Vector3 pPos = _va.C130Root != null ? _va.C130Root.position : Vector3.up * 360f;
            bool combatUnlocked = (Phase == GamePhase.GroundCombat && _combatGraceTimer <= 0f);
            _ai.UpdateBots(Phase, PlayerPos, ZoneCenter, ZoneRadius, _va.PlaneProgress, pPos, combatUnlocked, Cheat, _va,
                (dmg, fromPos) => TakePlayerDamage(dmg, fromPos), msg => _ui.PushKillFeed(msg));
            _ui.UpdateHUD(dt, _cam, _ai, _va);
        }

        private void UpdateLobbyCamera(float dt)
        {
            Vector3 target = _wb.LobbyStagePos + new Vector3(0.4f, 1.15f, 0f);
            float rad = _lobbyOrbitYaw * Mathf.Deg2Rad;
            Vector3 camPos = target + new Vector3(Mathf.Sin(rad) * 4.4f, 0.72f, Mathf.Cos(rad) * 4.4f);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, camPos, dt * 8f);
            _cam.transform.LookAt(target);
            // Subtle live idle breathing on Lobby soldier
            if (_playerVisual != null && _playerVisual.root != null)
                _playerVisual.root.transform.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.1f) * 0.012f, 1f);
        }

        private void UpdateSpawnIsland(float dt)
        {
            MoveOnFoot(dt);
            _spawnCountdown -= dt;
            if (_spawnCountdown <= 0f)
            {
                Phase = GamePhase.PlaneFlight;
                _va.ResetPlaneRoute();
                _ai.OnPlaneTakeoff(_va.PlaneStart);
                ErangelAudioSystem.Instance?.SetAmbientLoop(2);
                _ui.SetPhaseUI(Phase);
                _ui.ShowBanner("C-130 运输机已起飞 · 点击「立即跳伞」空降海岛！", 3.5f);
                RefreshViewModel();
            }
        }

        private void UpdatePlaneFlight(float dt)
        {
            _cam.farClipPlane = 3800f;
            RenderSettings.fogStartDistance = 900f;
            RenderSettings.fogEndDistance = 3200f;

            _va.PlaneProgress += dt * 0.020f;
            Vector3 pPos = Vector3.Lerp(_va.PlaneStart, _va.PlaneEnd, Mathf.Clamp01(_va.PlaneProgress));
            _va.C130Root.position = pPos;
            PlayerPos = pPos;

            Vector3 camOff = Quaternion.Euler(Mathf.Clamp(Pitch * 0.55f + 22f, -15f, 75f), Yaw, 0f) * new Vector3(0f, 0f, -36f);
            _cam.transform.position = pPos + camOff;
            _cam.transform.LookAt(pPos);

            if (_va.PlaneProgress >= 0.88f) JumpFromPlane();
        }

        private void UpdateSkydive(float dt)
        {
            _cam.farClipPlane = 3800f;
            RenderSettings.fogStartDistance = 850f;
            RenderSettings.fogEndDistance = 3000f;

            Vector2 joy = GetMoveInput();
            float gh = _wb.GetHeight(PlayerPos.x, PlayerPos.z);
            float alt = PlayerPos.y - gh;

            // Peacekeeper Elite authentic auto-open parachute at 220m!
            if (Phase == GamePhase.Skydive && alt <= 220f)
            {
                Phase = GamePhase.Parachute;
                _parachuteCanopy.SetActive(true);
                _ui.ShowBanner("已到达 220m 强制开伞高度 · 摇杆控制滑翔方向！", 2.2f);
            }

            // Smooth joystick steering turns character heading & banks canopy/body!
            if (Mathf.Abs(joy.x) > 0.06f)
                Yaw += joy.x * (Phase == GamePhase.Parachute ? 75f : 92f) * dt;

            // Peacekeeper Elite Vertical Dive:
            // Method A: Look down (Pitch > 24 deg) + push joystick forward (joy.y > 0.25)
            // Method B: Push joystick straight forward near full (joy.y > 0.78) -> auto-pitches nose down to dive!
            float diveBoost = Mathf.Clamp01(joy.y);
            if (Phase == GamePhase.Skydive && joy.y > 0.78f && Pitch < 56f)
                Pitch = Mathf.MoveTowards(Pitch, 62f, dt * 62f);

            float lookDownFactor = Mathf.Clamp01((Pitch - 20f) / 36f);
            float vertWeight = Phase == GamePhase.Skydive ? Mathf.Clamp01(Mathf.Max(lookDownFactor * diveBoost, Mathf.InverseLerp(0.75f, 0.98f, joy.y))) : 0f;
            IsVerticalDive = (Phase == GamePhase.Skydive && vertWeight > 0.45f);

            float fallSpd;
            float fwdSpd;
            if (Phase == GamePhase.Parachute)
            {
                // Parachute glide: 36 km/h (10 m/s) to 62 km/h (17.2 m/s)
                fallSpd = Mathf.Lerp(10.0f, 17.2f, diveBoost);
                fwdSpd = Mathf.Lerp(12f, 28f, Mathf.Clamp01(joy.y + 0.35f));
            }
            else
            {
                // Freefall: Flat-glide 126 km/h (35 m/s) -> Vertical nose-dive 234 km/h (65 m/s)!
                fallSpd = Mathf.Lerp(35.0f, 65.0f, vertWeight);
                fwdSpd = Mathf.Lerp(Mathf.Lerp(18f, 48f, diveBoost), 4.5f, vertWeight);
            }
            VerticalVel = -fallSpd;

            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector3 rgt = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            Vector3 move = fwd * fwdSpd + rgt * (joy.x * (IsVerticalDive ? 6f : 11f));
            PlayerPos += new Vector3(move.x, VerticalVel, move.z) * dt;
            PlayerPos = new Vector3(
                Mathf.Clamp(PlayerPos.x, -ErangelData.WORLD_HALF + 40f, ErangelData.WORLD_HALF - 40f),
                PlayerPos.y,
                Mathf.Clamp(PlayerPos.z, -ErangelData.WORLD_HALF + 40f, ErangelData.WORLD_HALF - 40f)
            );

            // Authentic 3D Skydive Posture:
            // Flat-glide = 82 deg belly-down horizontal; Vertical Dive = 166 deg head-first straight down!
            float targetPitchTilt = (Phase == GamePhase.Skydive)
                ? Mathf.Lerp(82f, 166f, vertWeight)
                : Mathf.Lerp(-8f, 18f, diveBoost);
            float bankRoll = -joy.x * (Phase == GamePhase.Skydive ? 32f : 22f);
            Quaternion targetBodyRot = Quaternion.Euler(targetPitchTilt, Yaw, bankRoll);
            _playerVisual.root.transform.localScale = Vector3.one;
            _playerVisual.root.transform.position = PlayerPos;
            _playerVisual.root.transform.rotation = Quaternion.Slerp(_playerVisual.root.transform.rotation, targetBodyRot, dt * 10f);

            if (_parachuteCanopy.activeSelf)
            {
                _parachuteCanopy.transform.position = PlayerPos + new Vector3(0f, 1.45f, 0f);
                _parachuteCanopy.transform.rotation = Quaternion.Euler(targetPitchTilt * 0.45f, Yaw, bankRoll * 0.7f);
            }

            // Responsive skydive camera: looking down looks straight past your diving body to the ground!
            float camPitch = Mathf.Clamp(Pitch, -18f, 82f);
            float camDist = Phase == GamePhase.Parachute ? 11.5f : Mathf.Lerp(9.2f, 7.6f, vertWeight);
            Vector3 camPos = PlayerPos + Quaternion.Euler(camPitch, Yaw, 0f) * new Vector3(0f, 1.3f, -camDist);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, camPos, dt * 10f);
            _cam.transform.LookAt(PlayerPos + Vector3.up * 0.8f);
            float targetSkyFov = Phase == GamePhase.Skydive ? Mathf.Lerp(66f, 82f, vertWeight) : 64f;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetSkyFov, dt * 6f);

            if (PlayerPos.y <= gh + 0.5f)
            {
                PlayerPos = new Vector3(PlayerPos.x, gh + 0.2f, PlayerPos.z);
                Phase = GamePhase.GroundCombat;
                _parachuteCanopy.SetActive(false);
                _cam.farClipPlane = 2400f;
                RenderSettings.fogStartDistance = 240f;
                RenderSettings.fogEndDistance = 1350f;
                Pitch = 0f;
                ErangelAudioSystem.Instance?.SetAmbientLoop(0);
                _ui.SetPhaseUI(Phase);
                _ui.ShowBanner("安全落地 · 搜索装备准备战斗！", 2.2f);
                RefreshViewModel();
            }
        }

        private void UpdateGroundCombat(float dt)
        {
            if (ActiveVehicle != null) UpdateVehicleDriving(dt);
            else MoveOnFoot(dt);

            // Energy passive healing
            if (Energy > 0f && HP < 100f)
            {
                Energy = Mathf.Max(0f, Energy - dt * 1.2f);
                HP = Mathf.Min(100f, HP + dt * 2.2f);
            }

            // Blue zone shrinking & damage
            ZoneRadius = Mathf.Max(45f, ZoneRadius - dt * 3.8f);
            NextZoneRadius = Mathf.Max(25f, ZoneRadius * 0.72f);
            _blueZoneWall.transform.position = new Vector3(ZoneCenter.x, 40f, ZoneCenter.y);
            _blueZoneWall.transform.localScale = new Vector3(ZoneRadius * 2f, 90f, ZoneRadius * 2f);
            float distZone = Vector2.Distance(new Vector2(PlayerPos.x, PlayerPos.z), ZoneCenter);
            if (distZone > ZoneRadius && !Cheat.godMode)
                TakePlayerDamage(dt * 4.5f);

            // Auto-loot within 3.2m
            if (AutoLoot && ActiveVehicle == null)
            {
                for (int i = 0; i < _wb.GroundLoot.Count; i++)
                {
                    LootItem it = _wb.GroundLoot[i];
                    if (it.collected || it.category == "weapon") continue;
                    if (Vector3.Distance(PlayerPos, it.worldPos) < 3.2f)
                        CollectLoot(it);
                }
            }

            // Distance-cull ground loot > 75m for locked 60 FPS on Mali-G77
            for (int i = 0; i < _wb.GroundLoot.Count; i++)
            {
                LootItem it = _wb.GroundLoot[i];
                if (it.collected || it.visual == null) continue;
                bool near = (it.worldPos - PlayerPos).sqrMagnitude < 5625f; // 75m^2
                if (it.visual.activeSelf != near) it.visual.SetActive(near);
            }

            // Firing
            _fireCooldown -= dt;
            bool wantFire = (_ui.FireRightBtn.IsHeld || _ui.FireLeftBtn.IsHeld || Input.GetKey(KeyCode.J)) && ActiveVehicle == null && CastTimer <= 0f;

            // Aimbot assist (locks smoothly when firing or ADS — never jerks camera while running!)
            if (Cheat.aimbot && ActiveVehicle == null && (wantFire || IsADS))
            {
                BotEntity target = FindBestAimTarget(280f, Cheat.FovAngle);
                if (target != null)
                {
                    float hOff = Cheat.aimPart == 0 ? 1.58f : (Cheat.aimPart == 1 ? 1.12f : (Mathf.Sin(Time.time * 7f) > 0f ? 1.56f : 1.14f));
                    Vector3 aimPt = target.pos + new Vector3(0f, hOff, 0f);
                    Vector3 d = (aimPt - _cam.transform.position).normalized;
                    float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    float tp = -Mathf.Asin(Mathf.Clamp(d.y, -0.98f, 0.98f)) * Mathf.Rad2Deg;
                    Yaw = Mathf.LerpAngle(Yaw, ty, dt * 22f);
                    Pitch = Mathf.Lerp(Pitch, tp, dt * 22f);
                }
            }

            if (wantFire && _fireCooldown <= 0f)
                FireWeapon();

            if (_combatGraceTimer > 0f) _combatGraceTimer -= dt;

            // Check Victory
            if (_ai.AliveBotCount == 0 && Phase == GamePhase.GroundCombat)
            {
                Phase = GamePhase.Victory;
                _ui.ShowEndModal(true, Kills, 1);
            }
        }

        private void MoveOnFoot(float dt)
        {
            Vector2 joy = GetMoveInput();
            bool inWater = PlayerPos.y <= ErangelData.WATER_LEVEL + 0.15f;
            bool isSprinting = !inWater && _posture == 0 && !IsADS && joy.y > 0.82f;
            float baseSpd = inWater ? 4.6f : (_posture == 2 ? 2.6f : (_posture == 1 ? 4.4f : (isSprinting ? 9.4f : 7.4f)));
            if (Cheat.speedTier > 0) baseSpd *= Cheat.SpeedMult;

            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector3 rgt = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            Vector3 horiz = (fwd * joy.y + rgt * joy.x) * baseSpd;

            // Solid 3D wall & building collision sweep with smooth wall sliding!
            Vector3 horizStep = new Vector3(horiz.x, 0f, horiz.z) * dt;
            float stepLen = horizStep.magnitude;
            if (stepLen > 0.0005f)
            {
                Vector3 dir = horizStep / stepLen;
                Vector3 p1 = PlayerPos + Vector3.up * 0.64f;
                Vector3 p2 = PlayerPos + Vector3.up * 1.45f;
                RaycastHit hit;
                if (!Cheat.noclipWall && Physics.CapsuleCast(p1, p2, 0.36f, dir, out hit, stepLen + 0.14f))
                {
                    if (hit.collider != null && hit.collider.name != "ErangelTerrain")
                    {
                        // Slide smoothly along the wall normal instead of penetrating!
                        Vector3 slide = Vector3.ProjectOnPlane(horizStep, hit.normal);
                        slide.y = 0f;
                        float sl = slide.magnitude;
                        if (sl > 0.0005f && !Physics.CapsuleCast(p1, p2, 0.35f, slide / sl, sl + 0.10f))
                            horizStep = slide;
                        else
                            horizStep = Vector3.zero;
                    }
                }
            }

            Vector3 next;
            if (Cheat.flyMode)
            {
                VerticalVel = 0f;
                Vector3 flyDir = _cam.transform.forward * joy.y + _cam.transform.right * joy.x;
                next = PlayerPos + flyDir * (baseSpd * 1.45f * dt);
                _grounded = false;
            }
            else
            {
                VerticalVel -= 19.5f * dt;
                next = PlayerPos + horizStep + new Vector3(0f, VerticalVel * dt, 0f);
            }
            next.x = Mathf.Clamp(next.x, -ErangelData.WORLD_HALF + 30f, ErangelData.WORLD_HALF - 30f);
            next.z = Mathf.Clamp(next.z, -ErangelData.WORLD_HALF + 30f, ErangelData.WORLD_HALF - 30f);

            // Ground + solid interior floor / roof height check
            float gh = Mathf.Max(ErangelData.WATER_LEVEL - 0.4f, _wb.GetHeight(next.x, next.z));
            RaycastHit floorHit;
            if (Physics.Raycast(new Vector3(next.x, PlayerPos.y + 1.1f, next.z), Vector3.down, out floorHit, 2.2f))
            {
                if (floorHit.point.y > gh && floorHit.point.y <= PlayerPos.y + 0.85f)
                    gh = floorHit.point.y;
            }
            if (next.y <= gh)
            {
                next.y = gh;
                VerticalVel = 0f;
                _grounded = true;
            }
            PlayerPos = next;

            // Footsteps
            if (_grounded && joy.magnitude > 0.25f)
            {
                _stepTimer -= dt;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = _posture == 0 ? 0.36f : 0.52f;
                    ErangelAudioSystem.Instance?.PlayFootstep();
                }
            }

            // Shooter Gyroscope (Peacekeeper Elite style: smooth horizontal yaw + vertical recoil control pitch)
            if (GyroMode > 0 && SystemInfo.supportsGyroscope && (GyroMode == 2 || IsADS))
            {
                if (!Input.gyro.enabled) Input.gyro.enabled = true;
                Vector3 rate = Input.gyro.rotationRateUnbiased;
                float scopeMult = IsADS ? ErangelData.ScopeGyroScale[ActiveSlot.scopeIndex] : 1.0f;
                float sens = GyroSensVals[GyroSensIndex] * scopeMult * 52f * dt;
                if (Mathf.Abs(rate.y) > 0.015f) Yaw -= rate.y * sens;
                if (Mathf.Abs(rate.x) > 0.015f) Pitch = Mathf.Clamp(Pitch - rate.x * sens, -75f, 75f);
            }

            // Smooth Peacekeeper Elite camera eye-height & peek-lean interpolation
            float targetEyeH = _posture == 2 ? 0.52f : (_posture == 1 ? 1.12f : 1.66f);
            _curEyeH = Mathf.Lerp(_curEyeH, targetEyeH, dt * 12f);
            _curLean = Mathf.Lerp(_curLean, _lean, dt * 12f);
            float eyeH = _curEyeH;
            Vector3 leanOff = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(_curLean * 0.45f, 0f, 0f);
            float targetFov = IsADS ? ErangelData.ScopeFovs[ActiveSlot.scopeIndex] : (Cheat.BaseViewFov + (isSprinting ? 5f : 0f));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 14f);

            float bodyMove = _grounded ? Mathf.Clamp01(joy.magnitude) : 0f;
            float strideBob = Mathf.Abs(Mathf.Sin(_walkBobT)) * 0.045f * bodyMove;
            float targetScaleY = _posture == 2 ? 0.44f : (_posture == 1 ? 0.74f : 1.0f);
            Vector3 curScale = _playerVisual.root.transform.localScale;
            _playerVisual.root.transform.localScale = new Vector3(1f, Mathf.Lerp(curScale.y, targetScaleY, dt * 12f), 1f);
            _playerVisual.root.transform.position = PlayerPos + new Vector3(0f, strideBob, 0f);
            _playerVisual.root.transform.rotation = Quaternion.Euler(_posture == 2 ? 14f : 0f, Yaw, -_curLean * 12f);

            // Smooth weapon walk-bobbing, recoil kickback recovery, muzzle flash & camera shake
            float moveAmt = _grounded ? Mathf.Clamp01(joy.magnitude) : 0f;
            _walkBobT += dt * (moveAmt > 0.1f ? 9.5f : 2.0f);
            _gunKickZ = Mathf.Lerp(_gunKickZ, 0f, dt * 16f);
            _gunKickPitch = Mathf.Lerp(_gunKickPitch, 0f, dt * 14f);
            CrosshairSpread = Mathf.Lerp(CrosshairSpread, moveAmt * 9f, dt * 10f);
            if (_muzzleLight != null)
            {
                if (_muzzleFlashTimer > 0f) { _muzzleFlashTimer -= dt; _muzzleLight.intensity = 3.2f; }
                else _muzzleLight.intensity = 0f;
            }
            if (_fpGunHolder != null)
            {
                float bobX = Mathf.Cos(_walkBobT) * 0.012f * moveAmt;
                float bobY = Mathf.Abs(Mathf.Sin(_walkBobT)) * 0.014f * moveAmt;
                _gunDrawT = Mathf.Lerp(_gunDrawT, 0f, dt * 11f);
                float reloadDip = (CastTimer > 0f && CastText.Contains("换弹")) ? 0.14f : 0f;
                float reloadTilt = (CastTimer > 0f && CastText.Contains("换弹")) ? 28f : 0f;
                _fpGunHolder.localPosition = new Vector3(0.24f + bobX, -0.23f - bobY - _gunDrawT * 0.22f - reloadDip, 0.54f - _gunKickZ);
                _fpGunHolder.localRotation = Quaternion.Euler(-_gunKickPitch + _gunDrawT * 24f + reloadTilt, 0f, reloadTilt * 0.8f);
            }
            float shakeP = 0f, shakeY = 0f;
            if (_camShake > 0.002f) { shakeP = Random.Range(-_camShake, _camShake) * 5f; shakeY = Random.Range(-_camShake, _camShake) * 5f; _camShake = Mathf.Lerp(_camShake, 0f, dt * 9f); }
            float swayAmp = (!Cheat.noScopeSway && IsADS && ActiveSlot.scopeIndex >= 3) ? (_posture == 2 ? 0.04f : (_posture == 1 ? 0.12f : 0.24f)) : 0f;
            float swayP = swayAmp > 0f ? Mathf.Sin(Time.time * 1.7f) * swayAmp : 0f;
            float swayY = swayAmp > 0f ? Mathf.Cos(Time.time * 1.1f) * swayAmp * 0.7f : 0f;
            Quaternion lookRot = Quaternion.Euler(Pitch + shakeP + swayP, Yaw + shakeY + swayY, -_curLean * 7f);
            if (IsFPP || IsADS)
            {
                _cam.transform.position = PlayerPos + new Vector3(0f, eyeH, 0f) + leanOff;
                _cam.transform.rotation = lookRot;
            }
            else
            {
                Vector3 pivot = PlayerPos + new Vector3(0f, eyeH + 0.15f, 0f) + leanOff;
                Vector3 desired = pivot + lookRot * new Vector3(0.45f, 0.22f, -3.6f);
                RaycastHit camHit;
                if (Physics.Linecast(pivot, desired, out camHit))
                    desired = camHit.point + camHit.normal * 0.28f;
                _cam.transform.position = desired;
                _cam.transform.rotation = lookRot;
            }
        }

        private void UpdateVehicleDriving(float dt)
        {
            Vector2 joy = GetMoveInput();
            if ((ActiveVehicle.fuel > 0f || Cheat.vehInfFuel || Cheat.vehTurbo) && Mathf.Abs(joy.y) > 0.1f)
            {
                float turbo = (joy.y > 0.85f ? 1.26f : 1.0f) * (Cheat.vehTurbo ? 2.2f : 1.0f);
                ActiveVehicle.speed = Mathf.MoveTowards(ActiveVehicle.speed, joy.y * ActiveVehicle.maxSpeed * turbo, dt * (Cheat.vehTurbo ? 54f : 24f));
                if (!Cheat.vehInfFuel && !Cheat.vehTurbo) ActiveVehicle.fuel = Mathf.Max(0f, ActiveVehicle.fuel - dt * 1.1f);
            }
            else
            {
                ActiveVehicle.speed = Mathf.MoveTowards(ActiveVehicle.speed, 0f, dt * 16f);
            }

            if (Mathf.Abs(ActiveVehicle.speed) > 0.4f)
                ActiveVehicle.yaw += joy.x * 78f * dt * Mathf.Sign(ActiveVehicle.speed);

            Transform vt = ActiveVehicle.root.transform;
            Vector3 vf = Quaternion.Euler(0f, ActiveVehicle.yaw, 0f) * Vector3.forward;
            float hFront = _wb.GetHeight(vt.position.x + vf.x * 2.0f, vt.position.z + vf.z * 2.0f);
            float hBack = _wb.GetHeight(vt.position.x - vf.x * 2.0f, vt.position.z - vf.z * 2.0f);
            float slopePitch = Mathf.Clamp(-Mathf.Atan2(hFront - hBack, 4.0f) * Mathf.Rad2Deg, -24f, 24f);
            vt.rotation = Quaternion.Slerp(vt.rotation, Quaternion.Euler(slopePitch, ActiveVehicle.yaw, 0f), dt * 10f);
            Vector3 vStep = vt.forward * (ActiveVehicle.speed * dt);
            float vLen = vStep.magnitude;
            if (vLen > 0.001f)
            {
                RaycastHit vHit;
                if (!Cheat.vehNoCrash && !Cheat.vehFly && Physics.SphereCast(vt.position + Vector3.up * 1.15f, 1.05f, vStep / vLen, out vHit, vLen + 1.2f))
                {
                    if (vHit.collider != null && vHit.collider.name != "ErangelTerrain")
                    {
                        vStep = Vector3.zero;
                        ActiveVehicle.speed *= -0.25f;
                        _camShake = Mathf.Max(_camShake, 0.18f);
                    }
                }
            }
            Vector3 np = vt.position + vStep;
            np.x = Mathf.Clamp(np.x, -ErangelData.WORLD_HALF + 40f, ErangelData.WORLD_HALF - 40f);
            np.z = Mathf.Clamp(np.z, -ErangelData.WORLD_HALF + 40f, ErangelData.WORLD_HALF - 40f);
            float groundY = Mathf.Max(ErangelData.WATER_LEVEL, _wb.GetHeight(np.x, np.z));
            np.y = Cheat.vehFly ? Mathf.Max(groundY + 1.5f, vt.position.y + (joy.y * 14f - 2f) * dt) : groundY;
            vt.position = np;

            // High-speed vehicle roadkill against AI bots!
            if (Mathf.Abs(ActiveVehicle.speed) > 8.5f)
            {
                for (int i = 0; i < _ai.Bots.Count; i++)
                {
                    BotEntity b = _ai.Bots[i];
                    if (!b.alive) continue;
                    if ((b.pos - np).sqrMagnitude < 6.5f)
                    {
                        b.alive = false;
                        Kills++;
                        if (b.visual != null && b.visual.root != null) Destroy(b.visual.root);
                        ErangelAudioSystem.Instance?.PlayHit(true);
                        _ui.PushKillFeed("你 驾驶 " + ActiveVehicle.name + " 撞倒淘汰了 " + b.name);
                    }
                }
            }
            PlayerPos = np + Vector3.up * 1.2f;

            Vector3 camPos = vt.position + Quaternion.Euler(14f, ActiveVehicle.yaw + Yaw * 0.1f, 0f) * new Vector3(0f, 3.6f, -8.8f);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, camPos, dt * 9f);
            _cam.transform.LookAt(vt.position + Vector3.up * 1.4f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 64f + Mathf.Clamp01(Mathf.Abs(ActiveVehicle.speed) / 34f) * 9f, dt * 6f);
        }

        private void FireWeapon()
        {
            WeaponSlotState s = ActiveSlot;
            if (!Cheat.infAmmo && s.ammoInMag <= 0)
            {
                StartReload();
                return;
            }
            if (!Cheat.infAmmo) s.ammoInMag--;
            float fr = (Cheat.noBoltDelay && s.def.fireRate < 2.5f) ? 6.5f : s.def.fireRate;
            _fireCooldown = 1f / Mathf.Max(0.5f, fr * Cheat.FireRateMult);

            ErangelAudioSystem.Instance?.PlayGunshot(s.def.wClass);
            _gunKickZ = Mathf.Min(0.11f, _gunKickZ + 0.048f);
            _gunKickPitch = Mathf.Min(9f, _gunKickPitch + 3.2f);
            _muzzleFlashTimer = 0.045f;
            CrosshairSpread = Mathf.Min(26f, CrosshairSpread + 7.5f);

            // Recoil kick
            if (!Cheat.noRecoil)
            {
                Pitch = Mathf.Clamp(Pitch - s.def.recoilKick * (IsADS ? 0.55f : 0.9f), -75f, 75f);
                Yaw += Random.Range(-0.35f, 0.35f) * s.def.recoilKick;
            }

            // Bullet Tracking (魔术子弹)
            if (Cheat.bulletTrack)
            {
                BotEntity t = FindBestAimTarget(Cheat.fullMapTrack ? 1200f : 320f, Cheat.fullMapTrack ? 180f : Cheat.FovAngle);
                if (t != null)
                {
                    bool head = Cheat.aimPart == 0 || (Cheat.aimPart == 2 && Random.value > 0.45f);
                    DamageBot(t, s.def.damage * (head ? 2.1f : 1.0f) * (Cheat.oneShotKill ? 5f : 1f), head);
                    SpawnTracer(_cam.transform.position + _cam.transform.forward * 0.8f, t.pos + Vector3.up * 1.5f);
                    return;
                }
            }

            // Flare Gun: launch glowing red flare into sky & summon Gold Super Airdrop!
            if (s.def.id == "flare")
            {
                Vector3 dropSpot = PlayerPos + _cam.transform.forward * 18f;
                _va.SpawnAirdrop(dropSpot, true);
                SpawnTracer(_cam.transform.position + Vector3.up * 0.5f, _cam.transform.position + Vector3.up * 120f);
                _ui.ShowBanner("信号弹已升空！金色超级空投正在空降！", 3.2f);
                return;
            }

            // Standard Raycast Ballistics (supports 9-pellet shotguns DBS/S686/S12K!)
            int pellets = Mathf.Max(1, s.def.pellets);
            Vector3 origin = _cam.transform.position;
            for (int pel = 0; pel < pellets; pel++)
            {
                Vector3 dir = _cam.transform.forward;
                float spread = Cheat.noRecoil ? s.def.adsSpread : (IsADS ? s.def.adsSpread : s.def.spread);
                dir += _cam.transform.right * Random.Range(-spread, spread) + _cam.transform.up * Random.Range(-spread, spread);
                dir.Normalize();
                Vector3 hitEnd = origin + dir * 240f;

                // World/Wall occlusion check first (bypassed only when Wallbang cheat is explicitly enabled)
                RaycastHit wHit = default;
                bool hasWorldHit = !Cheat.wallbang && Physics.Raycast(origin, dir, out wHit, 260f);
                float maxDist = hasWorldHit ? wHit.distance : 260f;
                if (hasWorldHit) hitEnd = wHit.point;

                // Check explodable gas station barrels (only if not behind a wall)
                for (int i = _wb.ExplodableBarrels.Count - 1; i >= 0; i--)
                {
                    Transform br = _wb.ExplodableBarrels[i];
                    if (br == null) continue;
                    Vector3 toB = br.position - origin;
                    float proj = Vector3.Dot(toB, dir);
                    if (proj > 0f && proj < Mathf.Min(150f, maxDist + 0.6f) && Vector3.Cross(toB, dir).magnitude < 1.0f)
                    {
                        Vector3 bp = br.position;
                        Destroy(br.gameObject);
                        _wb.ExplodableBarrels.RemoveAt(i);
                        TriggerExplosion(bp, 14f, 110f);
                        hitEnd = bp;
                        maxDist = proj;
                        break;
                    }
                }

                // Check Bots hit (clamped to wall distance so no accidental wallbang)
                BotEntity bestHit = null;
                float bestDist = maxDist + 0.5f;
                bool isHead = false;
                for (int i = 0; i < _ai.Bots.Count; i++)
                {
                    BotEntity b = _ai.Bots[i];
                    if (!b.alive) continue;
                    Vector3 center = b.pos + new Vector3(0f, 1.1f, 0f);
                    Vector3 toE = center - origin;
                    float proj = Vector3.Dot(toE, dir);
                    if (proj <= 0.5f || proj > bestDist) continue;
                    float perp = Vector3.Cross(toE, dir).magnitude;
                    if (perp < (Cheat.areaDamage ? 2.4f : 0.72f))
                    {
                        bestDist = proj;
                        bestHit = b;
                        Vector3 rayPt = origin + dir * proj;
                        isHead = rayPt.y > b.pos.y + 1.42f;
                    }
                }

                if (bestHit != null)
                {
                    hitEnd = bestHit.pos + Vector3.up * (isHead ? 1.62f : 1.1f);
                    ErangelVFXSystem.SpawnImpact(hitEnd, true);
                    DamageBot(bestHit, s.def.damage * (isHead ? 2.1f : 1.0f) * (Cheat.oneShotKill ? 5f : 1f), isHead);
                }
                else if (hasWorldHit && pel == 0)
                {
                    ErangelVFXSystem.SpawnImpact(wHit.point, false);
                }

                if (pel == 0 || pel % 3 == 0)
                    SpawnTracer(origin + _cam.transform.right * 0.2f - _cam.transform.up * 0.15f + dir * 0.8f, hitEnd);
            }
        }

        private void DamageBot(BotEntity b, float dmg, bool head)
        {
            if (!b.alive) return;
            b.hp -= dmg;
            ErangelAudioSystem.Instance?.PlayHit(head);
            _ui.TriggerHitmarker(head);
            _ui.ShowDamagePopup(b.pos + Vector3.up * (head ? 1.7f : 1.25f), dmg, head);

            if (b.hp <= 0f)
            {
                b.alive = false;
                Kills++;
                if (b.visual != null && b.visual.root != null)
                    Destroy(b.visual.root);
                _wb.AddLootItem("box_" + Kills, b.name + " 的淘汰盒", "med", "medkit", 2, b.pos + new Vector3(0f, 0.25f, 0f), new Color(0.55f, 0.42f, 0.24f), true);
                int kDist = Mathf.RoundToInt(Vector3.Distance(PlayerPos, b.pos));
                _ui.PushKillFeed("你 使用 " + ActiveSlot.def.name + (head ? " [爆头]" : "") + " 淘汰了 " + b.name + " (" + kDist + "m)");
                string streak = Kills == 1 ? "首杀淘汰！" : (Kills == 2 ? "二连淘汰！" : (Kills == 3 ? "三连淘汰！" : (Kills == 4 ? "四连淘汰！" : (Kills >= 5 ? "无人能挡 · " + Kills + "连淘汰！" : ""))));
                if (!string.IsNullOrEmpty(streak)) _ui.ShowBanner(streak + (head ? "  精准爆头 " + kDist + "m" : ""), 2.0f);
            }
        }

        private void TakePlayerDamage(float dmg, Vector3? fromPos = null)
        {
            if (Cheat.godMode || Phase != GamePhase.GroundCombat) return;
            float red = 1f - VestLevel * 0.14f;
            HP -= dmg * red;
            _ui.TriggerDamageFlash(fromPos);
            _camShake = Mathf.Max(_camShake, 0.14f);
            if (HP <= 0f)
            {
                HP = 0f;
                Phase = GamePhase.Defeat;
                _ui.ShowEndModal(false, Kills, _ai.AliveBotCount + 1);
            }
        }

        private BotEntity FindBestAimTarget(float maxDist, float maxAngle = 38f)
        {
            BotEntity best = null;
            float bestScore = 99999f;
            for (int i = 0; i < _ai.Bots.Count; i++)
            {
                BotEntity b = _ai.Bots[i];
                if (!b.alive) continue;
                Vector3 to = (b.pos + Vector3.up * 1.4f) - _cam.transform.position;
                float d = to.magnitude;
                if (d > maxDist) continue;
                float ang = Vector3.Angle(_cam.transform.forward, to);
                if (ang > maxAngle) continue;
                float score = ang * 4f + d * 0.15f;
                if (score < bestScore) { bestScore = score; best = b; }
            }
            return best;
        }

        private void SpawnTracer(Vector3 a, Vector3 b)
        {
            Vector3 diff = b - a;
            float dist = diff.magnitude;
            if (dist < 2.2f) return;
            Vector3 dir = diff / dist;
            Vector3 start = a + dir * 1.6f;
            float len = Mathf.Min(dist - 1.6f, 22f);
            GameObject tr = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(tr.GetComponent<Collider>());
            tr.transform.position = start + dir * (len * 0.5f);
            tr.transform.rotation = Quaternion.LookRotation(dir);
            tr.transform.localScale = new Vector3(0.012f, 0.012f, len);
            tr.GetComponent<Renderer>().sharedMaterial = _tracerMat;
            Object.Destroy(tr, 0.05f);
        }

        private Vector2 GetMoveInput()
        {
            Vector2 v = _ui.Joystick != null ? _ui.Joystick.InputVector : Vector2.zero;
            float kx = Input.GetAxisRaw("Horizontal");
            float ky = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(kx) > 0.05f || Mathf.Abs(ky) > 0.05f)
                v = Vector2.ClampMagnitude(new Vector2(kx, ky), 1f);
            return v;
        }
    }
}
