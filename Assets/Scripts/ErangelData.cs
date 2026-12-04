using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErangelNextGen
{
    public enum GamePhase
    {
        Lobby,
        SpawnIsland,
        PlaneFlight,
        Skydive,
        Parachute,
        GroundCombat,
        Victory,
        Defeat
    }

    public enum WeaponClass
    {
        AR,
        SMG,
        Sniper,
        DMR,
        Shotgun,
        LMG,
        Pistol,
        Special
    }

    public enum ThrowKind
    {
        Frag = 0,
        Smoke = 1,
        Molotov = 2,
        Stun = 3
    }

    [Serializable]
    public class WeaponDef
    {
        public string id;
        public string name;
        public string cnClass;
        public WeaponClass wClass;
        public float damage;
        public float rpm;
        public float fireRate; // rpm / 60f
        public int magSize;
        public float reloadTime;
        public float muzzleVelocity; // m/s
        public float bulletDrop;
        public float recoilKick;
        public float recoilYaw;
        public float spread;
        public float adsSpread;
        public int pellets = 1;
        public bool autoFire;
        public bool isAirdrop;
        public string ammoType;
        public string defaultScope;
        public string note;
        public Color bodyColor;
    }

    [Serializable]
    public class WeaponSlotState
    {
        public WeaponDef def;
        public int ammoInMag;
        public int reserveAmmo;
        public int scopeIndex; // 0=红点, 1=全息, 2=2倍, 3=4倍, 4=6倍, 5=8倍
    }

    [Serializable]
    public class CityDef
    {
        public string name;
        public string enName;
        public Vector2 pos;
        public float radius;
        public int buildingCount;
        public Color markerColor;
    }

    public class LootItem
    {
        public string id;
        public string label;
        public string category;
        public string subKey;
        public int count;
        public Vector3 worldPos;
        public GameObject visual;
        public bool isBox;
        public bool collected;
    }

    public class CheatState
    {
        // 1. 绘图透视 (ESP - 10项)
        public bool espBox = false;
        public bool espLine = false;
        public bool espInfo = false;
        public bool espSkeleton = false; // 真实骨骼连线 + 爆头红点
        public bool backWarn = false;
        public bool dynamicIsland = true;
        public bool antenna = false;
        public bool espMapRadar = false; // 小地图/大地图全图敌人雷达
        public bool espVehicle = false;
        public bool espLoot = false;

        // 2. 自瞄追踪 (AIM - 8项)
        public bool aimbot = false;
        public bool bulletTrack = false;
        public bool fullMapTrack = false; // 全图追踪 1200m
        public bool areaDamage = false;   // 范围伤害 (大头广域)
        public bool wallbang = false;     // 无视掩体穿墙
        public bool noRecoil = false;     // 无后坐力 + 聚点
        public int aimPart = 0;           // 0=头部爆头, 1=胸部稳定, 2=智能随机
        public int fovTier = 2;           // 0=隐藏, 1=80小圈, 2=140中圈, 3=220大圈, 4=340全屏

        // 3. 武器魔改 (WEAPON - 6项)
        public bool infAmmo = false;      // 无限子弹免换弹
        public int fireRateTier = 0;      // 0=1.0x, 1=1.8x, 2=3.0x加特林
        public bool oneShotKill = false;  // 一枪秒杀 (5倍高伤)
        public bool noBoltDelay = false;  // 狙击连发无栓动
        public bool infNadeInstant = false; // 无限手雷 + 瞬爆
        public bool noScopeSway = false;  // 开镜无呼吸抖动

        // 4. 人物增强 (PLAYER - 7项)
        public bool godMode = false;      // 锁血无敌
        public int speedTier = 0;         // 0=1.0x, 1=1.6x, 2=2.4x, 3=3.5x
        public bool highJump = false;     // 超级高跳
        public bool flyMode = false;      // 高空飞天漫步
        public bool noclipWall = false;   // 人物穿墙 (幽灵模式)
        public int fovViewTier = 0;       // 0=标准64°, 1=广角82°, 2=平板98°
        public bool freezeZone = false;   // 冻结毒圈

        // 5. 载具特权 (VEHICLE - 4项 + 1召唤动作)
        public bool vehTurbo = false;     // 载具2.2倍极速
        public bool vehInfFuel = false;   // 载具无限燃油
        public bool vehFly = false;       // 载具飞天模式
        public bool vehNoCrash = false;   // 载具防撞穿障

        // Compatibility helpers
        public bool esp500m => espBox || espLine || espInfo || espSkeleton;
        public bool espHeadDot { get => espSkeleton; set => espSkeleton = value; }
        public bool lockHead => aimPart == 0;
        public bool superSpeed => speedTier > 0;

        public static readonly float[] FovRadii = new float[] { 0f, 80f, 140f, 220f, 340f };
        public static readonly float[] FovAngles = new float[] { 24f, 18f, 34f, 56f, 120f };
        public static readonly string[] FovNames = new string[] { "隐藏圆圈", "80 小圈", "140 中圈", "220 大圈", "340 全屏" };
        public static readonly string[] AimPartNames = new string[] { "头部爆头", "胸部稳定", "智能随机" };
        public static readonly float[] SpeedMults = new float[] { 1.0f, 1.6f, 2.4f, 3.5f };
        public static readonly string[] SpeedNames = new string[] { "1.0x 原速", "1.6x 疾跑", "2.4x 极速", "3.5x 闪电" };
        public static readonly float[] FireRateMults = new float[] { 1.0f, 1.8f, 3.0f };
        public static readonly string[] FireRateNames = new string[] { "1.0x 原速", "1.8x 狂暴", "3.0x 加特林" };
        public static readonly float[] ViewFovVals = new float[] { 64f, 82f, 98f };
        public static readonly string[] ViewFovNames = new string[] { "标准 64°", "广角 82°", "平板 98°" };

        public float fovRadius => FovRadii[Mathf.Clamp(fovTier, 0, FovRadii.Length - 1)];
        public float FovAngle => FovAngles[Mathf.Clamp(fovTier, 0, FovAngles.Length - 1)];
        public float SpeedMult => SpeedMults[Mathf.Clamp(speedTier, 0, SpeedMults.Length - 1)];
        public float FireRateMult => FireRateMults[Mathf.Clamp(fireRateTier, 0, FireRateMults.Length - 1)];
        public float BaseViewFov => ViewFovVals[Mathf.Clamp(fovViewTier, 0, ViewFovVals.Length - 1)];

        public int ActiveCount()
        {
            int c = 0;
            if (espBox) c++; if (espLine) c++; if (espInfo) c++; if (espSkeleton) c++;
            if (backWarn) c++; if (antenna) c++; if (espMapRadar) c++; if (espVehicle) c++; if (espLoot) c++;
            if (aimbot) c++; if (bulletTrack) c++; if (fullMapTrack) c++; if (areaDamage) c++; if (wallbang) c++; if (noRecoil) c++;
            if (infAmmo) c++; if (fireRateTier > 0) c++; if (oneShotKill) c++; if (noBoltDelay) c++; if (infNadeInstant) c++; if (noScopeSway) c++;
            if (godMode) c++; if (speedTier > 0) c++; if (highJump) c++; if (flyMode) c++; if (noclipWall) c++; if (fovViewTier > 0) c++; if (freezeZone) c++;
            if (vehTurbo) c++; if (vehInfFuel) c++; if (vehFly) c++; if (vehNoCrash) c++;
            return c;
        }

        public void SetAll(bool on)
        {
            espBox = on; espLine = on; espInfo = on; espSkeleton = on;
            backWarn = on; dynamicIsland = true; antenna = on; espMapRadar = on; espVehicle = on; espLoot = on;
            aimbot = on; bulletTrack = on; fullMapTrack = false; areaDamage = on; wallbang = false; noRecoil = on;
            fovTier = on ? 2 : 0;
            infAmmo = on; fireRateTier = on ? 1 : 0; oneShotKill = false; noBoltDelay = on; infNadeInstant = on; noScopeSway = on;
            godMode = on; speedTier = on ? 1 : 0; highJump = on; flyMode = false; noclipWall = false; fovViewTier = on ? 1 : 0; freezeZone = false;
            vehTurbo = on; vehInfFuel = on; vehFly = false; vehNoCrash = on;
        }
    }

    public static class ErangelData
    {
        public const float WORLD_HALF = 1100f;
        public const float WATER_LEVEL = 1.6f;

        public static readonly string[] ScopeNames = new string[]
        {
            "红点", "全息", "2倍", "4倍", "6倍", "8倍"
        };

        public static readonly float[] ScopeFovs = new float[]
        {
            52f, 50f, 34f, 19f, 13f, 9f
        };

        public static readonly float[] ScopeGyroScale = new float[]
        {
            0.85f, 0.85f, 0.62f, 0.38f, 0.26f, 0.18f
        };

        public static readonly string[] ThrowNames = new string[]
        {
            "手雷", "烟雾", "燃烧", "闪光"
        };

        private static WeaponDef W(string id, string name, string cls, WeaponClass wc, float dmg, float rpm, float vel, float drop, int mag, float rel, float rp, float ry, bool auto, float spr, float adsSpr, int pel, bool air, string ammo, string defScp, string note)
        {
            return new WeaponDef
            {
                id = id, name = name, cnClass = cls, wClass = wc,
                damage = dmg, rpm = rpm, fireRate = rpm / 60f,
                muzzleVelocity = vel, bulletDrop = drop, magSize = mag, reloadTime = rel,
                recoilKick = rp * 48f, recoilYaw = ry * 48f, autoFire = auto,
                spread = spr, adsSpread = adsSpr, pellets = pel, isAirdrop = air,
                ammoType = ammo, defaultScope = defScp, note = note,
                bodyColor = new Color(0.24f, 0.25f, 0.27f)
            };
        }

        // Exact 1:1 sync of all 27 Peacekeeper Elite weapons & ballistic parameters from WEAPON_DB!
        public static readonly List<WeaponDef> Weapons = new List<WeaponDef>
        {
            W("m416",   "M416",   "突击步枪", WeaponClass.AR,      42,  700,  780, 1.00f, 30, 2.1f, 0.015f, 0.006f, true,  0.012f, 0.0014f, 1, false, "5.56mm", "红点", "5.56mm 国民步枪：780m/s 高初速，弹道最稳。"),
            W("akm",    "AKM",    "突击步枪", WeaponClass.AR,      47,  600,  715, 1.45f, 30, 2.5f, 0.028f, 0.016f, true,  0.018f, 0.0024f, 1, false, "7.62mm", "红点", "7.62mm 高伤猛枪：单发 47 伤害，垂直水平后坐极大。"),
            W("scarl",  "SCAR-L", "突击步枪", WeaponClass.AR,      41,  625,  780, 1.00f, 30, 2.2f, 0.013f, 0.005f, true,  0.011f, 0.0014f, 1, false, "5.56mm", "红点", "5.56mm 极稳步枪：射速略缓但水平极稳，新手最友好。"),
            W("m762",   "M762",   "猛男步枪", WeaponClass.AR,      46,  700,  715, 1.45f, 30, 2.5f, 0.030f, 0.014f, true,  0.017f, 0.0022f, 1, false, "7.62mm", "红点", "7.62mm 近战猛男枪：高射速高爆发，极考验压枪。"),
            W("aug",    "AUG",    "空投步枪", WeaponClass.AR,      41,  720,  940, 0.72f, 30, 2.6f, 0.012f, 0.004f, true,  0.010f, 0.0011f, 1, true,  "5.56mm", "红点", "无托 5.56mm 神枪：940m/s 激光初速 + 极低后坐。"),
            W("groza",  "Groza",  "空投步枪", WeaponClass.AR,      49,  750,  715, 1.42f, 30, 2.5f, 0.022f, 0.011f, true,  0.014f, 0.0020f, 1, true,  "7.62mm", "红点", "空投近战之王：7.62 伤害 + 750 RPM 恐怖秒伤。"),
            W("p90",    "P90",    "空投冲锋", WeaponClass.SMG,     35, 1000,  715, 1.25f, 50, 2.4f, 0.009f, 0.005f, true,  0.010f, 0.0018f, 1, true,  "5.7mm",  "全息", "50发自带双模全息+翻折增倍镜，1000 RPM 极速激光。"),
            W("ump45",  "UMP45",  "冲锋枪",   WeaponClass.SMG,     39,  650,  400, 1.95f, 25, 2.1f, 0.010f, 0.004f, true,  0.009f, 0.0016f, 1, false, ".45ACP", "红点", ".45 口径稳健冲锋枪：腰射极准、近中距离极易上手。"),
            W("vector", "Vector", "冲锋枪",   WeaponClass.SMG,     31, 1100,  350, 2.10f, 33, 1.9f, 0.008f, 0.005f, true,  0.009f, 0.0016f, 1, false, "9mm",    "红点", "9mm 维克托短剑：1100 RPM 瞬间融化近点敌人。"),
            W("uzi",    "UZI",    "冲锋枪",   WeaponClass.SMG,     26, 1250,  350, 2.15f, 35, 1.8f, 0.008f, 0.006f, true,  0.008f, 0.0018f, 1, false, "9mm",    "红点", "9mm 乌兹：1250 RPM 贴脸爆发天花板，仅支持基础镜。"),
            W("kar98k", "Kar98k", "栓动狙击", WeaponClass.Sniper,  75,   36,  760, 1.55f,  5, 3.2f, 0.056f, 0.009f, false, 0.025f, 0.0002f, 1, false, "7.62mm", "8倍",  "经典 7.62mm 栓动狙：爆头一枪秒二级头，带拉栓声。"),
            W("m24",    "M24",    "栓动狙击", WeaponClass.Sniper,  84,   38,  790, 1.30f,  5, 2.9f, 0.054f, 0.008f, false, 0.024f, 0.0002f, 1, false, "7.62mm", "8倍",  "7.62mm 进阶栓狙：初速快于 98k，清脆订书机狙击感。"),
            W("awm",    "AWM",    "空投重狙", WeaponClass.Sniper, 132,   34,  945, 0.62f,  5, 3.4f, 0.068f, 0.009f, false, 0.022f, 0.0001f, 1, true,  ".300",   "8倍",  "空投 .300 马格南神狙：945m/s 极低下坠，一枪穿三级头。"),
            W("mini14", "Mini14", "射手步枪", WeaponClass.DMR,     46,  420,  990, 0.55f, 20, 2.6f, 0.018f, 0.005f, false, 0.014f, 0.0005f, 1, false, "5.56mm", "6倍",  "5.56mm 连狙之王：990m/s 全游戏最快初速，几乎无下坠！"),
            W("m249",   "M249",   "轻机枪",   WeaponClass.LMG,     45,  750,  915, 0.80f,100, 4.5f, 0.019f, 0.009f, true,  0.016f, 0.0020f, 1, false, "5.56mm", "红点", "100发大菠萝：身体45，三级头2枪，火力压制神器。"),
            W("dp28",   "DP-28",  "轻机枪",   WeaponClass.LMG,     48,  550,  715, 1.35f, 47, 4.2f, 0.017f, 0.006f, true,  0.015f, 0.0018f, 1, false, "7.62mm", "红点", "大盘鸡：身体48，趴下后坐极低，1/2/3级头均2枪。"),
            W("mg3",    "MG3",    "空投机枪", WeaponClass.LMG,     40,  990,  820, 1.05f, 75, 4.0f, 0.022f, 0.010f, true,  0.017f, 0.0022f, 1, true,  "7.62mm", "红点", "990 RPM 狂暴空投机枪，近中距离瞬间融化载具与三级甲。"),
            W("amr",    "AMR",    "反器材狙", WeaponClass.Sniper, 124,   30, 1050, 0.45f,  5, 3.6f, 0.075f, 0.010f, false, 0.020f, 0.0001f, 1, true,  ".50BMG", "8倍",  ".50 反器材重狙：基础124/头部310，一枪穿三级头！"),
            W("mk14",   "MK14",   "空投连狙", WeaponClass.DMR,     63,  660,  853, 0.95f, 10, 2.8f, 0.032f, 0.012f, true,  0.015f, 0.0008f, 1, true,  "7.62mm", "6倍",  "空投全自动妹控：基础63，近战全自动爆发天花板。"),
            W("slr",    "SLR",    "射手步枪", WeaponClass.DMR,     58,  380,  840, 1.00f, 10, 2.8f, 0.030f, 0.009f, false, 0.015f, 0.0006f, 1, false, "7.62mm", "6倍",  "7.62mm 猛毒大炮：基础58，身体3枪破三级甲。"),
            W("sks",    "SKS",    "射手步枪", WeaponClass.DMR,     55,  400,  800, 1.15f, 10, 2.7f, 0.026f, 0.008f, false, 0.014f, 0.0006f, 1, false, "7.62mm", "4倍",  "7.62mm 经典连狙：基础55，中远距离稳定点射。"),
            W("vss",    "VSS",    "消音连狙", WeaponClass.DMR,     40,  700,  330, 2.40f, 10, 2.4f, 0.012f, 0.005f, true,  0.012f, 0.0012f, 1, false, "9mm",    "4倍",  "自带消音与4倍镜，初速330m/s下坠大，偷袭无声。"),
            W("dbs",    "DBS",    "双管霰弹", WeaponClass.Shotgun, 26,  220,  360, 2.20f, 14, 3.2f, 0.045f, 0.014f, false, 0.055f, 0.0380f, 9, false, "12号",   "红点", "12号 9弹丸连喷神器：近点贴脸无视三级甲一枪秒！"),
            W("flare",  "信号枪", "特殊武器", WeaponClass.Special, 15,   30,  180, 0.20f,  1, 2.0f, 0.045f, 0.010f, false, 0.005f, 0.0020f, 1, false, "信号弹", "红点", "朝天空垂直发射：召唤金色超级空投！"),
            W("s686",   "S686",   "双管霰弹", WeaponClass.Shotgun, 25,  300,  370, 2.20f,  2, 2.2f, 0.048f, 0.015f, false, 0.050f, 0.0350f, 9, false, "12号",   "红点", "众生平等双管喷：9弹丸极速两连发，贴脸秒三级套。"),
            W("s12k",   "S12K",   "连发霰弹", WeaponClass.Shotgun, 24,  240,  350, 2.20f,  5, 2.6f, 0.044f, 0.016f, false, 0.060f, 0.0420f, 9, false, "12号",   "红点", "半自动连喷：9弹丸房区攻楼容错极高。"),
            W("deagle", "沙漠之鹰","重型手枪",WeaponClass.Pistol,  62,  240,  450, 1.80f,  7, 2.1f, 0.034f, 0.012f, false, 0.016f, 0.0025f, 1, false, ".45",    "红点", ".45 手枪之王：基础62/头部148，两枪爆头碎三级头！")
        };

        public static readonly List<CityDef> Cities = new List<CityDef>
        {
            new CityDef { name="P城", enName="Pochinki", pos=new Vector2(-95f, -45f), radius=135f, buildingCount=26, markerColor=new Color(1f,0.82f,0.25f) },
            new CityDef { name="军事基地", enName="Sosnovka", pos=new Vector2(65f, -680f), radius=175f, buildingCount=22, markerColor=new Color(1f,0.42f,0.35f) },
            new CityDef { name="G港", enName="Georgopol", pos=new Vector2(-540f, 340f), radius=165f, buildingCount=20, markerColor=new Color(0.45f,0.82f,1f) },
            new CityDef { name="核电站", enName="Mylta Power", pos=new Vector2(680f, -210f), radius=130f, buildingCount=15, markerColor=new Color(0.95f,0.62f,0.25f) },
            new CityDef { name="学校", enName="School", pos=new Vector2(75f, 115f), radius=105f, buildingCount=12, markerColor=new Color(1f,0.86f,0.35f) },
            new CityDef { name="R城", enName="Rozhok", pos=new Vector2(120f, 250f), radius=115f, buildingCount=15, markerColor=new Color(0.85f,0.92f,1f) },
            new CityDef { name="Y城", enName="Yasnaya", pos=new Vector2(465f, 385f), radius=145f, buildingCount=18, markerColor=new Color(0.85f,0.92f,1f) },
            new CityDef { name="医院", enName="Hospital", pos=new Vector2(-485f, 155f), radius=90f, buildingCount=9, markerColor=new Color(0.55f,0.95f,0.68f) },
            new CityDef { name="防空洞", enName="Shelter", pos=new Vector2(365f, -85f), radius=85f, buildingCount=9, markerColor=new Color(0.75f,0.75f,0.82f) },
            new CityDef { name="G镇", enName="Gatka", pos=new Vector2(-420f, -120f), radius=95f, buildingCount=12, markerColor=new Color(0.85f,0.92f,1f) },
            new CityDef { name="洋房", enName="Mansion", pos=new Vector2(530f, 65f), radius=90f, buildingCount=10, markerColor=new Color(0.96f,0.78f,0.45f) },
            new CityDef { name="水城", enName="Water Town", pos=new Vector2(-180f, 195f), radius=95f, buildingCount=12, markerColor=new Color(0.45f,0.85f,0.98f) }
        };

        public static WeaponDef FindWeapon(string id)
        {
            if (string.IsNullOrEmpty(id)) return Weapons[0];
            string low = id.ToLower();
            for (int i = 0; i < Weapons.Count; i++)
                if (Weapons[i].id == low) return Weapons[i];
            return Weapons[0];
        }

        public static string GetRegionLabel(Vector3 pos)
        {
            if (pos.x > 760f && pos.z > 740f) return "出生岛 Spawn Island";
            string best = "绝地海岛 Erangel";
            float bestD = 220f;
            for (int i = 0; i < Cities.Count; i++)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), Cities[i].pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = Cities[i].name + " " + Cities[i].enName;
                }
            }
            return best;
        }
    }
}
