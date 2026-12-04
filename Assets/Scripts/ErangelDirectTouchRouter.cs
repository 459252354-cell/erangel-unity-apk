using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErangelNextGen
{
    /// <summary>
    /// Dual-Engine Android Multi-Touch + IMGUI Event Fallback Router.
    /// - Strict Modal Priority (Modals/Settings/Bag/Map NEVER bleed through to fire/joystick/throw)
    /// - Authentic Peacekeeper Elite Right-Fire Drag-to-Aim / Recoil Control ("开火压枪")
    /// - Multi-touch Combat (Move + Fire/Aim + Throwable + Look simultaneously)
    /// - Custom HUD Layout Dragging & Selection
    /// </summary>
    public class ErangelDirectTouchRouter : MonoBehaviour
    {
        public static Vector2 LastTapScreenPos;
        public bool IsHudEditMode { get; set; } = false;
        public Action<RectTransform> onEditSelect;

        private Canvas _canvas;
        private TouchJoystick _joystick;
        private TouchHoldButton[] _holdBtns;
        private TouchLookPad _lookPad;
        private ErangelThrowableSystem _throwSys;
        private int _throwFinger = -999;
        private bool _guiDraggingThrow = false;
        private List<RectTransform> _editables = new List<RectTransform>();
        private List<RectTransform> _blockingPanels = new List<RectTransform>();

        private int _joyFinger = -999;
        private int _lookFinger = -999;
        private Dictionary<int, TouchHoldButton> _holdFingers = new Dictionary<int, TouchHoldButton>();

        private RectTransform _dragEditRt;
        private int _editFinger = -999;
        private Vector2 _lastEditPos;

        private Vector2 _lastGuiPos;
        private bool _guiDraggingLook = false;
        private bool _guiDraggingJoy = false;
        private TouchHoldButton _guiHoldBtn = null;
        private float _lastTouchTime = -10f;
        private float _lastBtnClickTime = -10f;

        public void SetThrowableSystem(ErangelThrowableSystem ts) { _throwSys = ts; }

        public void Init(Canvas canvas, TouchJoystick joy, TouchHoldButton[] holdBtns, TouchLookPad lookPad, List<RectTransform> editables, List<RectTransform> blockingPanels)
        {
            _canvas = canvas;
            _joystick = joy;
            _holdBtns = holdBtns;
            _lookPad = lookPad;
            _editables = editables ?? new List<RectTransform>();
            _blockingPanels = blockingPanels ?? new List<RectTransform>();
        }

        void Update()
        {
            if (_canvas == null) return;
            if (Input.touchCount > 0)
            {
                _lastTouchTime = Time.unscaledTime;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began) HandlePointerDown(t.fingerId, t.position);
                    else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) HandlePointerMove(t.fingerId, t.position, t.deltaPosition);
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) HandlePointerUp(t.fingerId);
                }
            }
        }

        void OnGUI()
        {
            if (_canvas == null) return;
            if (Time.unscaledTime - _lastTouchTime < 0.25f) return;

            Event e = Event.current;
            if (e == null) return;
            Vector2 screenPos = new Vector2(e.mousePosition.x, Screen.height - e.mousePosition.y);

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                _lastGuiPos = screenPos;
                HandleFallbackDown(screenPos);
            }
            else if (e.type == EventType.MouseDrag && e.button == 0)
            {
                Vector2 delta = screenPos - _lastGuiPos;
                _lastGuiPos = screenPos;
                if (IsHudEditMode && _dragEditRt != null) DragEditable(_dragEditRt, delta);
                else if (_guiDraggingThrow && _throwSys != null) _throwSys.OnThrowPointerDrag(screenPos);
                else if (_guiDraggingJoy && _joystick != null) _joystick.SetScreenPos(screenPos);
                else if (_guiHoldBtn != null && _guiHoldBtn.name == "BtnFireRight" && _lookPad != null && delta.sqrMagnitude > 0.001f) _lookPad.onLookDelta?.Invoke(delta);
                else if (_guiDraggingLook && _lookPad != null && delta.sqrMagnitude > 0.001f) _lookPad.onLookDelta?.Invoke(delta);
            }
            else if (e.type == EventType.MouseUp && e.button == 0)
            {
                _dragEditRt = null;
                if (_guiDraggingThrow && _throwSys != null) _throwSys.OnThrowPointerUp();
                _guiDraggingThrow = false;
                if (_guiDraggingJoy && _joystick != null) _joystick.Release();
                if (_guiHoldBtn != null) _guiHoldBtn.SetHeld(false);
                _guiDraggingJoy = false;
                _guiDraggingLook = false;
                _guiHoldBtn = null;
            }
        }

        private void DragEditable(RectTransform rt, Vector2 screenDelta)
        {
            float sf = Mathf.Max(0.01f, _canvas.scaleFactor);
            rt.anchoredPosition += screenDelta / sf;
        }

        private RectTransform FindEditableAt(Vector2 pos)
        {
            for (int i = _editables.Count - 1; i >= 0; i--)
            {
                var rt = _editables[i];
                if (rt != null && rt.gameObject.activeInHierarchy && IsInside(rt, pos))
                    return rt;
            }
            return null;
        }

        private RectTransform GetBlockingPanelAt(Vector2 pos)
        {
            for (int i = _blockingPanels.Count - 1; i >= 0; i--)
            {
                var rt = _blockingPanels[i];
                if (rt != null && rt.gameObject.activeInHierarchy && IsInside(rt, pos))
                    return rt;
            }
            return null;
        }

        private void HandlePointerDown(int fid, Vector2 pos)
        {
            if (IsHudEditMode)
            {
                Button editBarBtn = FindTopmostButtonAt(pos, true, null);
                if (editBarBtn != null) { FireButton(editBarBtn); return; }
                RectTransform ed = FindEditableAt(pos);
                if (ed != null) { _dragEditRt = ed; _editFinger = fid; _lastEditPos = pos; onEditSelect?.Invoke(ed); }
                return;
            }

            // 1. STRICT MODAL PRIORITY: if tapping inside an open modal (Settings/Cheat/Bag/Map/Loot/Result),
            // NEVER bleed through to underlying Joystick, Fire, or Throw buttons!
            RectTransform modal = GetBlockingPanelAt(pos);
            if (modal != null)
            {
                Button modalBtn = FindTopmostButtonAt(pos, false, modal);
                if (modalBtn != null) { LastTapScreenPos = pos; FireButton(modalBtn); }
                return;
            }

            // 2. Direct Tap on Cancel Throw button (works even while another finger holds MainThrowBtn!)
            if (_throwSys != null && _throwSys.CancelBtnRt != null && _throwSys.CancelBtnRt.gameObject.activeInHierarchy && IsInside(_throwSys.CancelBtnRt, pos))
            {
                _throwSys.CancelThrowByTap();
                return;
            }

            // 3. Primary Peacekeeper Elite Throwable Button
            if (_throwSys != null && _throwSys.MainThrowBtnRt != null && _throwSys.MainThrowBtnRt.gameObject.activeInHierarchy && _throwFinger == -999 && IsInside(_throwSys.MainThrowBtnRt, pos))
            {
                _throwFinger = fid; _throwSys.OnThrowPointerDown(pos); return;
            }

            // 4. Virtual Movement Joystick
            if (_joystick != null && _joystick.gameObject.activeInHierarchy && _joyFinger == -999 && IsInside(_joystick.GetComponent<RectTransform>(), pos))
            {
                _joyFinger = fid; _joystick.SetScreenPos(pos); return;
            }

            // 5. Hold-to-Fire Buttons (Left fixed fire, Right drag-to-recoil-control fire)
            if (_holdBtns != null)
            {
                for (int i = 0; i < _holdBtns.Length; i++)
                {
                    var hb = _holdBtns[i];
                    if (hb != null && hb.gameObject.activeInHierarchy && IsInside(hb.GetComponent<RectTransform>(), pos))
                    {
                        _holdFingers[fid] = hb; hb.SetHeld(true); return;
                    }
                }
            }

            // 6. Standard HUD & Lobby Buttons
            Button hitBtn = FindTopmostButtonAt(pos, false, null);
            if (hitBtn != null) { LastTapScreenPos = pos; FireButton(hitBtn); return; }

            // 7. Free Look / Aim Camera Drag
            if (_lookFinger == -999) _lookFinger = fid;
        }

        private void HandlePointerMove(int fid, Vector2 pos, Vector2 delta)
        {
            if (IsHudEditMode && fid == _editFinger && _dragEditRt != null)
            {
                DragEditable(_dragEditRt, pos - _lastEditPos);
                _lastEditPos = pos;
                return;
            }
            if (fid == _throwFinger && _throwSys != null)
            {
                _throwSys.OnThrowPointerDrag(pos);
            }
            else if (fid == _joyFinger && _joystick != null)
            {
                _joystick.SetScreenPos(pos);
            }
            else if (_holdFingers.TryGetValue(fid, out TouchHoldButton hb))
            {
                // Authentic Peacekeeper Elite: dragging Right Fire button controls aim & recoil!
                if (hb != null && hb.name == "BtnFireRight" && _lookPad != null && delta.sqrMagnitude > 0.001f)
                    _lookPad.onLookDelta?.Invoke(delta);
            }
            else if (fid == _lookFinger && _lookPad != null && delta.sqrMagnitude > 0.001f)
            {
                _lookPad.onLookDelta?.Invoke(delta);
            }
        }

        private void HandlePointerUp(int fid)
        {
            if (fid == _editFinger) { _editFinger = -999; _dragEditRt = null; }
            if (fid == _throwFinger) { _throwFinger = -999; if (_throwSys != null) _throwSys.OnThrowPointerUp(); }
            if (fid == _joyFinger) { _joyFinger = -999; if (_joystick != null) _joystick.Release(); }
            if (fid == _lookFinger) _lookFinger = -999;
            if (_holdFingers.TryGetValue(fid, out TouchHoldButton hb))
            {
                if (hb != null) hb.SetHeld(false);
                _holdFingers.Remove(fid);
            }
        }

        private void HandleFallbackDown(Vector2 pos)
        {
            if (IsHudEditMode)
            {
                Button editBarBtn = FindTopmostButtonAt(pos, true, null);
                if (editBarBtn != null) { FireButton(editBarBtn); return; }
                RectTransform ed = FindEditableAt(pos);
                if (ed != null) { _dragEditRt = ed; onEditSelect?.Invoke(ed); }
                return;
            }

            RectTransform modal = GetBlockingPanelAt(pos);
            if (modal != null)
            {
                Button modalBtn = FindTopmostButtonAt(pos, false, modal);
                if (modalBtn != null) { LastTapScreenPos = pos; FireButton(modalBtn); }
                return;
            }

            if (_throwSys != null && _throwSys.CancelBtnRt != null && _throwSys.CancelBtnRt.gameObject.activeInHierarchy && IsInside(_throwSys.CancelBtnRt, pos))
            {
                _throwSys.CancelThrowByTap(); return;
            }

            if (_throwSys != null && _throwSys.MainThrowBtnRt != null && _throwSys.MainThrowBtnRt.gameObject.activeInHierarchy && IsInside(_throwSys.MainThrowBtnRt, pos))
            {
                _guiDraggingThrow = true; _throwSys.OnThrowPointerDown(pos); return;
            }
            if (_joystick != null && _joystick.gameObject.activeInHierarchy && IsInside(_joystick.GetComponent<RectTransform>(), pos))
            {
                _guiDraggingJoy = true; _joystick.SetScreenPos(pos); return;
            }
            if (_holdBtns != null)
            {
                for (int i = 0; i < _holdBtns.Length; i++)
                {
                    var hb = _holdBtns[i];
                    if (hb != null && hb.gameObject.activeInHierarchy && IsInside(hb.GetComponent<RectTransform>(), pos))
                    {
                        _guiHoldBtn = hb; hb.SetHeld(true); return;
                    }
                }
            }
            Button hitBtn = FindTopmostButtonAt(pos, false, null);
            if (hitBtn != null) { LastTapScreenPos = pos; FireButton(hitBtn); return; }
            _guiDraggingLook = true;
        }

        private void FireButton(Button b)
        {
            if (Time.unscaledTime - _lastBtnClickTime < 0.08f) return;
            _lastBtnClickTime = Time.unscaledTime;
            b.onClick.Invoke();
        }

        private static bool IsInside(RectTransform rt, Vector2 screenPos)
        {
            if (rt == null) return false;
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return screenPos.x >= corners[0].x && screenPos.x <= corners[2].x &&
                   screenPos.y >= corners[0].y && screenPos.y <= corners[2].y;
        }

        private Button FindTopmostButtonAt(Vector2 screenPos, bool onlyEditBar, Transform scopeRoot)
        {
            Transform root = scopeRoot != null ? scopeRoot : _canvas.transform;
            Button[] all = root.GetComponentsInChildren<Button>(false);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                Button b = all[i];
                if (b == null || !b.interactable || !b.gameObject.activeInHierarchy) continue;
                if (onlyEditBar && (b.transform.parent == null || b.transform.parent.name != "HudEditBar")) continue;
                if (IsInside(b.GetComponent<RectTransform>(), screenPos))
                    return b;
            }
            return null;
        }
    }
}
