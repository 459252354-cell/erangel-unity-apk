using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ErangelNextGen
{
    public class TouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float maxRadius = 62f;
        public Vector2 InputVector { get; private set; }

        private RectTransform _bg;

        void Awake()
        {
            _bg = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData e) { OnDrag(e); }

        public void SetScreenPos(Vector2 screenPos)
        {
            if (_bg == null) _bg = GetComponent<RectTransform>();
            if (_bg == null) return;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, screenPos, null, out local))
            {
                Vector2 clamped = Vector2.ClampMagnitude(local, maxRadius);
                if (knob != null) knob.anchoredPosition = clamped;
                InputVector = clamped / maxRadius;
            }
        }

        public void Release()
        {
            InputVector = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        public void OnDrag(PointerEventData e) { SetScreenPos(e.position); }
        public void OnPointerUp(PointerEventData e) { Release(); }
    }

    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsHeld { get; private set; }
        public Action onDown;

        public void SetHeld(bool held)
        {
            if (held && !IsHeld) onDown?.Invoke();
            IsHeld = held;
        }

        public void OnPointerDown(PointerEventData e) { SetHeld(true); }
        public void OnPointerUp(PointerEventData e) { SetHeld(false); }
        public void OnPointerExit(PointerEventData e) { SetHeld(false); }
    }

    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> onLookDelta;
        private int _pointerId = -999;

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointerId == -999) _pointerId = e.pointerId;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == _pointerId)
                onLookDelta?.Invoke(e.delta);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == _pointerId) _pointerId = -999;
        }
    }

    public static class ErangelUIFactory
    {
        public static Font MainFont;
        public static Sprite SpriteRounded;
        public static Sprite SpriteCircle;
        public static Sprite SpriteCircleRing;
        public static Sprite SpriteWhite;

        private static bool _inited = false;

        public static void Init()
        {
            if (_inited) return;
            _inited = true;

            MainFont = Resources.Load<Font>("Fonts/DroidSansFallbackFull");
            if (MainFont == null) MainFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (MainFont == null) MainFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            SpriteWhite = MakeSolidSprite();
            SpriteRounded = MakeRoundedSprite(64, 14, true);
            SpriteCircle = MakeCircleSprite(96, false);
            SpriteCircleRing = MakeCircleSprite(96, true);
        }

        public static RectTransform MakePanel(Transform parent, string name, Color bg, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, bool rounded = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = rounded ? SpriteRounded : SpriteWhite;
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bg;
            return rt;
        }

        public static Text MakeText(Transform parent, string name, string content, int fontSize, Color col, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, bool bold = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = MainFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = col;
            txt.alignment = align;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
            sh.effectDistance = new Vector2(1f, -1f);
            return txt;
        }

        public static Button MakeButton(Transform parent, string name, string label, int fontSize, Color bg, Color txtCol, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Action onClick, bool circle = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = circle ? SpriteCircleRing : SpriteRounded;
            img.type = circle ? Image.Type.Simple : Image.Type.Sliced;
            img.color = bg;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.95f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 0.85f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(() => { ErangelAudioSystem.Instance?.PlayClick(); onClick(); });

            if (!string.IsNullOrEmpty(label))
            {
                Text t = MakeText(go.transform, "Label", label, fontSize, txtCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return btn;
        }

        public static TouchHoldButton MakeHoldCircleButton(Transform parent, string name, string label, int fontSize, Color bg, Color txtCol, Vector2 anchor, Vector2 pos, float diameter, Action onDown = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(diameter, diameter);
            Image img = go.AddComponent<Image>();
            img.sprite = SpriteCircleRing;
            img.color = bg;
            TouchHoldButton hb = go.AddComponent<TouchHoldButton>();
            hb.onDown = onDown;
            Text t = MakeText(go.transform, "Label", label, fontSize, txtCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return hb;
        }

        public static Texture2D BuildScopeTexture(int size, int scopeIndex)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Normalized coords [-1, 1] from center (+y = up)
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    Color c = new Color(0f, 0f, 0f, 0f);

                    if (scopeIndex == 0)
                    {
                        // 1. 红点瞄准镜 (Red Dot): Open rounded-rectangular reflex hood + Picatinny rail base + tiny crisp red dot
                        float rx = Mathf.Abs(nx);
                        float ry = Mathf.Abs(ny - 0.04f);
                        float outerBox = Mathf.Max(rx - 0.30f, ry - 0.23f);
                        float corner = Mathf.Sqrt(Mathf.Max(0f, rx - 0.22f) * Mathf.Max(0f, rx - 0.22f) + Mathf.Max(0f, ry - 0.15f) * Mathf.Max(0f, ry - 0.15f));
                        bool inFrame = (rx <= 0.34f && ry <= 0.27f && corner <= 0.12f) && !(rx <= 0.29f && ry <= 0.22f && corner <= 0.08f);
                        bool inBase = (rx <= 0.33f && ny < -0.19f && ny > -0.46f) || (rx <= 0.22f && ny <= -0.46f && ny > -0.62f);
                        if (inFrame || inBase)
                        {
                            float shade = inBase ? 0.08f : 0.12f;
                            c = new Color(shade, shade, shade + 0.02f, 0.96f);
                        }
                        else if (rx <= 0.29f && ry <= 0.22f && corner <= 0.08f)
                        {
                            // Subtle anti-reflective glass tint + crisp red dot
                            c = new Color(0.25f, 0.45f, 0.65f, 0.05f);
                            if (dist < 0.014f) c = new Color(1f, 0.14f, 0.10f, 1f);
                            else if (dist < 0.026f) c = new Color(1f, 0.18f, 0.12f, 0.35f);
                        }
                    }
                    else if (scopeIndex == 1)
                    {
                        // 2. 全息瞄准镜 (EOTech Holographic): Thick boxy hooded housing + bottom battery block + EOTech red circle & 4 ticks
                        float rx = Mathf.Abs(nx);
                        float ry = Mathf.Abs(ny - 0.04f);
                        bool inOuterHood = (rx <= 0.44f && ry <= 0.35f && (rx + ry) <= 0.72f);
                        bool inWindow = (rx <= 0.31f && ry <= 0.23f && (rx + ry) <= 0.50f);
                        bool inBase = (rx <= 0.42f && ny < -0.25f && ny > -0.58f);
                        if ((inOuterHood && !inWindow) || inBase)
                        {
                            float shade = inBase ? 0.07f : 0.11f;
                            c = new Color(shade, shade, shade + 0.015f, 0.98f);
                        }
                        else if (inWindow)
                        {
                            c = new Color(0.20f, 0.38f, 0.52f, 0.05f);
                            // EOTech reticle: center red dot + crisp ring + 4 N/S/E/W ticks
                            if (dist < 0.012f) c = new Color(1f, 0.14f, 0.10f, 1f);
                            else if (Mathf.Abs(dist - 0.095f) < 0.008f) c = new Color(1f, 0.16f, 0.12f, 0.92f);
                            else if ((Mathf.Abs(nx) < 0.007f && Mathf.Abs(ny) > 0.075f && Mathf.Abs(ny) < 0.125f) ||
                                     (Mathf.Abs(ny) < 0.007f && Mathf.Abs(nx) > 0.075f && Mathf.Abs(nx) < 0.125f))
                                c = new Color(1f, 0.16f, 0.12f, 0.95f);
                        }
                    }
                    else if (scopeIndex == 2)
                    {
                        // 3. 2倍镜 (2x Aimpoint): Circular tube + top/right turret knobs + glowing GREEN circle & center dot (open peripheral!)
                        bool inTube = (dist >= 0.46f && dist <= 0.59f);
                        bool topTurret = (Mathf.Abs(nx) < 0.13f && ny > 0.54f && ny < 0.68f);
                        bool sideTurret = (nx > 0.54f && nx < 0.66f && Mathf.Abs(ny) < 0.11f);
                        if (inTube || topTurret || sideTurret)
                        {
                            float rim = dist > 0.56f ? 0.07f : 0.13f;
                            c = new Color(rim, rim, rim + 0.02f, 0.98f);
                        }
                        else if (dist < 0.46f)
                        {
                            c = new Color(0.18f, 0.32f, 0.28f, 0.04f);
                            // Glowing green 2x Aimpoint circle + dot + short stadia ticks
                            if (dist < 0.013f) c = new Color(0.18f, 1f, 0.30f, 1f);
                            else if (Mathf.Abs(dist - 0.11f) < 0.008f) c = new Color(0.18f, 0.96f, 0.30f, 0.90f);
                            else if ((Mathf.Abs(ny) < 0.005f && Mathf.Abs(nx) > 0.15f && Mathf.Abs(nx) < 0.32f) ||
                                     (Mathf.Abs(nx) < 0.005f && ny < -0.15f && ny > -0.32f))
                                c = new Color(0.05f, 0.06f, 0.05f, 0.85f);
                        }
                    }
                    else if (scopeIndex == 3)
                    {
                        // 4. 4倍镜 (4x ACOG): Black surround + crisp circular lens + red inverted-V chevron (^) + BDC bullet-drop ladder!
                        if (dist > 0.86f) c = new Color(0.01f, 0.01f, 0.02f, 0.99f);
                        else if (dist > 0.78f) c = new Color(0.07f, 0.08f, 0.09f, 1f);
                        else
                        {
                            // Thick black outer posts (Left, Right, Bottom)
                            bool outerPost = (Mathf.Abs(ny) < 0.014f && Mathf.Abs(nx) > 0.30f) || (Mathf.Abs(nx) < 0.014f && ny < -0.34f);
                            // Fine inner horizontal & lower vertical BDC line
                            bool fineLine = (Mathf.Abs(ny) < 0.0045f && Mathf.Abs(nx) > 0.045f && Mathf.Abs(nx) <= 0.30f) ||
                                            (Mathf.Abs(nx) < 0.0045f && ny < -0.025f && ny >= -0.34f);
                            // BDC horizontal drop bars (400m / 600m / 800m)
                            bool bdcTicks = (Mathf.Abs(ny + 0.09f) < 0.0045f && Mathf.Abs(nx) < 0.055f) ||
                                            (Mathf.Abs(ny + 0.16f) < 0.0045f && Mathf.Abs(nx) < 0.042f) ||
                                            (Mathf.Abs(ny + 0.23f) < 0.0045f && Mathf.Abs(nx) < 0.030f);
                            // Iconic ACOG red inverted-V chevron (^) at center!
                            float chevY = -Mathf.Abs(nx) * 0.95f;
                            bool chevron = (Mathf.Abs(nx) < 0.042f && Mathf.Abs(ny - chevY) < 0.011f);
                            if (chevron) c = new Color(1f, 0.14f, 0.10f, 1f);
                            else if (outerPost || fineLine || bdcTicks) c = new Color(0.04f, 0.04f, 0.05f, 0.94f);
                        }
                    }
                    else if (scopeIndex == 4)
                    {
                        // 5. 6倍镜 (6x Variable Scope): Circular lens + fine crosshairs + red illuminated center dot + bottom-left stadia rangefinder
                        if (dist > 0.90f) c = new Color(0.01f, 0.01f, 0.02f, 0.99f);
                        else if (dist > 0.83f) c = new Color(0.07f, 0.08f, 0.10f, 1f);
                        else
                        {
                            bool outerPost = (Mathf.Abs(ny) < 0.013f && Mathf.Abs(nx) > 0.36f) || (Mathf.Abs(nx) < 0.013f && Mathf.Abs(ny) > 0.36f);
                            bool fineCross = (Mathf.Abs(ny) < 0.004f && Mathf.Abs(nx) <= 0.36f) || (Mathf.Abs(nx) < 0.004f && Mathf.Abs(ny) <= 0.36f);
                            // Fine range ticks along horizontal & vertical
                            bool ticks = (Mathf.Abs(ny) < 0.018f && ((int)(Mathf.Abs(nx) * 100f) % 10 < 2) && Mathf.Abs(nx) > 0.05f && Mathf.Abs(nx) < 0.34f) ||
                                         (Mathf.Abs(nx) < 0.018f && ((int)(Mathf.Abs(ny) * 100f) % 10 < 2) && Mathf.Abs(ny) > 0.05f && Mathf.Abs(ny) < 0.34f);
                            if (dist < 0.011f) c = new Color(1f, 0.14f, 0.10f, 1f);
                            else if (outerPost || fineCross || ticks) c = new Color(0.04f, 0.04f, 0.05f, 0.94f);
                        }
                    }
                    else
                    {
                        // 6. 8倍镜 (8x CQBSS Sniper Scope): Full sniper vignette + thick posts + ultra-fine mil-dot crosshairs + glowing green center dot
                        if (dist > 0.92f) c = new Color(0.01f, 0.01f, 0.02f, 0.99f);
                        else if (dist > 0.85f) c = new Color(0.06f, 0.07f, 0.09f, 1f);
                        else
                        {
                            bool outerPost = (Mathf.Abs(ny) < 0.016f && Mathf.Abs(nx) > 0.44f) || (Mathf.Abs(nx) < 0.016f && Mathf.Abs(ny) > 0.44f);
                            bool fineCross = (Mathf.Abs(ny) < 0.0038f && Mathf.Abs(nx) <= 0.44f) || (Mathf.Abs(nx) < 0.0038f && Mathf.Abs(ny) <= 0.44f);
                            // Crisp mil-dot circles along X & Y axes
                            float gx = Mathf.Abs(nx) * 12f; float gy = Mathf.Abs(ny) * 12f;
                            bool milDot = (Mathf.Abs(ny) < 0.012f && Mathf.Abs(gx - Mathf.Round(gx)) < 0.11f && Mathf.Abs(nx) > 0.06f && Mathf.Abs(nx) < 0.42f) ||
                                          (Mathf.Abs(nx) < 0.012f && Mathf.Abs(gy - Mathf.Round(gy)) < 0.11f && Mathf.Abs(ny) > 0.06f && Mathf.Abs(ny) < 0.42f);
                            if (dist < 0.010f) c = new Color(0.18f, 1f, 0.30f, 1f);
                            else if (outerPost || fineCross || milDot) c = new Color(0.04f, 0.04f, 0.05f, 0.95f);
                        }
                    }
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static System.Collections.Generic.Dictionary<string, Sprite> _iconCache = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Sprite GetLootIcon(string category, bool isBox)
        {
            string key = isBox ? "box" : (category ?? "other");
            if (_iconCache.TryGetValue(key, out Sprite cached)) return cached;
            int s = 48;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);

            Color fg = new Color(0.95f, 0.82f, 0.25f, 1f);
            if (key == "med") fg = new Color(0.95f, 0.22f, 0.22f, 1f);
            else if (key == "armor") fg = new Color(0.32f, 0.72f, 1f, 1f);
            else if (key == "scope") fg = new Color(0.45f, 0.96f, 0.58f, 1f);
            else if (key == "throw") fg = new Color(1f, 0.56f, 0.20f, 1f);
            else if (key == "box") fg = new Color(1f, 0.84f, 0.18f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool draw = false;
                    if (key == "med") // Red cross
                        draw = (x >= 19 && x <= 28 && y >= 8 && y <= 39) || (y >= 19 && y <= 28 && x >= 8 && x <= 39);
                    else if (key == "weapon") // Rifle silhouette
                        draw = (y >= 22 && y <= 28 && x >= 5 && x <= 42) || (x >= 16 && x <= 21 && y >= 11 && y <= 22) || (x >= 28 && x <= 32 && y >= 15 && y <= 22) || (x >= 18 && x <= 29 && y >= 28 && y <= 33);
                    else if (key == "armor") // Shield / vest
                        draw = (x >= 12 && x <= 35 && y >= 12 && y <= 38 && !(x > 18 && x < 29 && y > 32));
                    else if (key == "scope") // Reticle circle + cross
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f));
                        draw = (Mathf.Abs(d - 15f) < 2.5f) || (Mathf.Abs(x - 23.5f) < 1.5f && d < 18f) || (Mathf.Abs(y - 23.5f) < 1.5f && d < 18f);
                    }
                    else if (key == "throw") // Grenade oval + pin
                    {
                        float d = Vector2.Distance(new Vector2((x - 23.5f) * 1.15f, y - 20f), Vector2.zero);
                        draw = d < 12f || (x >= 20 && x <= 27 && y >= 31 && y <= 39);
                    }
                    else // Gold Airdrop Crate
                        draw = (x >= 8 && x <= 39 && y >= 8 && y <= 39 && (x < 12 || x > 35 || y < 12 || y > 35 || Mathf.Abs(x - y) < 3 || Mathf.Abs((s - 1 - x) - y) < 3));
                    if (draw) px[y * s + x] = fg;
                }
            }
            t.SetPixels32(px);
            t.Apply();
            Sprite sp = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            _iconCache[key] = sp;
            return sp;
        }

        private static Sprite MakeSolidSprite()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeRoundedSprite(int s, int r, bool border)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (s - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (s - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= r)
                    {
                        float alpha = Mathf.Clamp01(r - d + 0.8f);
                        bool edge = border && (d > r - 1.8f || x < 2 || x > s - 3 || y < 2 || y > s - 3);
                        px[y * s + x] = edge ? new Color(1f, 1f, 1f, alpha) : new Color(0.92f, 0.94f, 0.98f, alpha);
                    }
                    else
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                    }
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite MakeCircleSprite(int s, bool ring)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    if (d <= half)
                    {
                        float a = Mathf.Clamp01(half - d + 0.8f);
                        bool isBorder = ring && d > half - 3.2f;
                        px[y * s + x] = isBorder ? new Color(1f, 1f, 1f, a) : new Color(0.88f, 0.90f, 0.94f, a);
                    }
                    else px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
