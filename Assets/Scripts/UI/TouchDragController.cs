using System;
using Elsaidy.Sro.Net;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Payload carried by Universal Touch Drag &amp; Drop across SKILLS, HUD Hotbar,
    /// Inventory, Character Equipment, Storage/Warehouse, and Alchemy.
    /// </summary>
    public class TouchDragPayload
    {
        public string Kind;        // "skill" | "hud_slot" | "bag_item" | "equip_slot" | "bank_item" | "alcm_bag"
        public int IntIndex = -1;  // slot index (bag, equip, bank, or HUD slot 0..7)
        public string StringId;    // skill groupId or itemId
        public string Container;   // "bag" | "equip" | "bank"
        public string DisplayName;
        public InvItemDto Item;
        public Sprite IconSprite;
    }

    /// <summary>
    /// LOCKED Universal Touch Drag &amp; Drop overlay controller (Run #38B).
    /// Zero LayoutGroup, ContentSizeFitter, ScrollRect, Mask, or RectMask2D.
    /// Renders a single floating semi-transparent ghost icon under the finger while dragging
    /// and notifies registered drop targets to show a crisp green border highlight.
    /// </summary>
    public static class TouchDragController
    {
        public static TouchDragPayload ActivePayload { get; private set; }
        public static bool IsDragging => ActivePayload != null;
        public static event Action<TouchDragPayload> OnDragStateChanged;

        private static RectTransform _overlayRoot;
        private static RectTransform _ghostRt;
        private static Image _ghostImg;
        private static Image _ghostBorder;
        private static Canvas _parentCanvas;

        public static void EnsureOverlay(Transform modalCanvasRoot)
        {
            if (_overlayRoot != null && _ghostRt != null) return;
            if (modalCanvasRoot == null) return;

            var host = new GameObject("TouchDragGhostOverlay", typeof(RectTransform));
            host.transform.SetParent(modalCanvasRoot, false);
            _overlayRoot = host.GetComponent<RectTransform>();
            _overlayRoot.anchorMin = Vector2.zero;
            _overlayRoot.anchorMax = Vector2.one;
            _overlayRoot.offsetMin = Vector2.zero;
            _overlayRoot.offsetMax = Vector2.zero;
            _parentCanvas = modalCanvasRoot.GetComponentInParent<Canvas>();

            var ghost = new GameObject("DragGhost", typeof(RectTransform), typeof(Image));
            ghost.transform.SetParent(_overlayRoot, false);
            _ghostRt = ghost.GetComponent<RectTransform>();
            _ghostRt.sizeDelta = new Vector2(58f, 58f);
            _ghostRt.pivot = new Vector2(0.5f, 0.5f);
            _ghostImg = ghost.GetComponent<Image>();
            _ghostImg.preserveAspect = true;
            _ghostImg.raycastTarget = false;
            _ghostImg.color = new Color(1f, 1f, 1f, 0.80f);

            var borderGo = new GameObject("GhostRing", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(_ghostRt, false);
            var bRt = borderGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(-2f, -2f);
            bRt.offsetMax = new Vector2(2f, 2f);
            _ghostBorder = borderGo.GetComponent<Image>();
            _ghostBorder.sprite = SilkroadTheme.OrnateSlotSelectedSprite;
            _ghostBorder.type = Image.Type.Sliced;
            _ghostBorder.color = new Color(0.28f, 0.96f, 0.46f, 0.85f);
            _ghostBorder.raycastTarget = false;

            _ghostRt.gameObject.SetActive(false);
        }

        public static void BeginDrag(TouchDragPayload payload, PointerEventData eventData)
        {
            if (payload == null) return;
            ActivePayload = payload;

            if (_overlayRoot != null && _ghostRt != null && _ghostImg != null)
            {
                _overlayRoot.SetAsLastSibling();
                _ghostImg.sprite = payload.IconSprite != null ? payload.IconSprite : SilkroadTheme.CrispCircleSprite;
                _ghostImg.color = payload.IconSprite != null
                    ? new Color(1f, 1f, 1f, 0.82f)
                    : new Color(0.95f, 0.82f, 0.40f, 0.72f);
                _ghostRt.gameObject.SetActive(true);
                UpdateDrag(eventData);
            }

            OnDragStateChanged?.Invoke(ActivePayload);
        }

        public static void UpdateDrag(PointerEventData eventData)
        {
            if (ActivePayload == null || _overlayRoot == null || _ghostRt == null || eventData == null) return;
            Camera cam = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : eventData.pressEventCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlayRoot, eventData.position, cam, out Vector2 lp))
                _ghostRt.anchoredPosition = lp;
        }

        public static void EndDrag()
        {
            if (ActivePayload == null) return;
            ActivePayload = null;
            if (_ghostRt != null) _ghostRt.gameObject.SetActive(false);
            OnDragStateChanged?.Invoke(null);
        }

        public static bool AcceptsKind(string[] acceptKinds, string kind)
        {
            if (acceptKinds == null || string.IsNullOrEmpty(kind)) return false;
            for (int i = 0; i < acceptKinds.Length; i++)
            {
                if (string.Equals(acceptKinds[i], kind, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Attaches drag-and-drop initiation + reliable sub-threshold tap forwarding to any UI button/slot.
    /// Supports optional vertical scroll forwarding when inside a touch-scrollable list (e.g. SKILLS).
    /// </summary>
    public class TouchDragSource : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        public Func<TouchDragPayload> BuildPayload;
        public Func<Sprite> ResolveIcon;
        public Action OnTap;

        // Optional vertical scroll forwarding (for SKILLS panel)
        public RectTransform ScrollViewportRt;
        public Action OnScrollPress;
        public Action<float> OnScrollDelta;

        private Vector2 _downPos;
        private bool _pointerDown;
        private bool _modeDecided;
        private bool _draggingPayload;
        private bool _scrolling;
        private const float DragThresholdPx = 15f;

        public void OnPointerDown(PointerEventData eventData)
        {
            _downPos = eventData.position;
            _pointerDown = true;
            _modeDecided = false;
            _draggingPayload = false;
            _scrolling = false;
            OnScrollPress?.Invoke();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            DecideMode(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_modeDecided) DecideMode(eventData);

            if (_scrolling && OnScrollDelta != null)
            {
                // If user drags out of the scroll viewport (e.g. toward HUD skill bar), switch seamlessly to drag!
                if (ScrollViewportRt != null && !RectTransformUtility.RectangleContainsScreenPoint(ScrollViewportRt, eventData.position, eventData.pressEventCamera))
                {
                    if (TryStartPayloadDrag(eventData))
                    {
                        _scrolling = false;
                        return;
                    }
                }
                float h = ScrollViewportRt != null && ScrollViewportRt.rect.height > 10f ? ScrollViewportRt.rect.height : 400f;
                OnScrollDelta.Invoke(eventData.delta.y / h);
                return;
            }

            if (_draggingPayload)
                TouchDragController.UpdateDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_draggingPayload)
            {
                TouchDragController.EndDrag();
                _draggingPayload = false;
            }
            _scrolling = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // CRITICAL (Run #39 Bug 5): Unity EventSystem fires OnPointerUp -> OnDrop -> OnEndDrag!
            // NEVER clear TouchDragController.ActivePayload in OnPointerUp, or OnDrop sees null and silently drops!
            bool tap = _pointerDown && !_draggingPayload && !_scrolling &&
                       (eventData.position - _downPos).magnitude < DragThresholdPx;
            _pointerDown = false;
            _scrolling = false;
            if (tap) OnTap?.Invoke();
        }

        private void OnDisable()
        {
            if (_draggingPayload)
            {
                TouchDragController.EndDrag();
                _draggingPayload = false;
            }
        }

        private void DecideMode(PointerEventData eventData)
        {
            Vector2 delta = eventData.position - _downPos;
            if (delta.magnitude < DragThresholdPx) return;
            _modeDecided = true;

            if (OnScrollDelta != null)
            {
                bool stronglyVertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 1.1f;
                bool insideViewport = ScrollViewportRt == null ||
                                      RectTransformUtility.RectangleContainsScreenPoint(ScrollViewportRt, eventData.position, eventData.pressEventCamera);
                if (stronglyVertical && insideViewport)
                {
                    _scrolling = true;
                    return;
                }
            }

            TryStartPayloadDrag(eventData);
        }

        private bool TryStartPayloadDrag(PointerEventData eventData)
        {
            if (BuildPayload == null) return false;
            var payload = BuildPayload.Invoke();
            if (payload == null) return false;
            if (payload.IconSprite == null && ResolveIcon != null)
                payload.IconSprite = ResolveIcon.Invoke();
            _draggingPayload = true;
            TouchDragController.BeginDrag(payload, eventData);
            return true;
        }
    }

    /// <summary>
    /// Marks a UI element as a valid drop target for TouchDragController.
    /// Automatically shows a crisp green highlight border while a compatible drag is in progress.
    /// </summary>
    public class TouchDropTarget : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public string[] AcceptKinds;
        public Action<TouchDragPayload> OnDropPayload;
        public bool HighlightCircle;

        private Image _highlightImg;
        private bool _hovering;

        private static readonly Color GreenIdle = new Color(0.24f, 0.96f, 0.44f, 0.55f);
        private static readonly Color GreenHover = new Color(0.32f, 1.00f, 0.52f, 0.98f);

        private void OnEnable()
        {
            TouchDragController.OnDragStateChanged += HandleDragState;
            HandleDragState(TouchDragController.ActivePayload);
        }

        private void OnDisable()
        {
            TouchDragController.OnDragStateChanged -= HandleDragState;
            if (_highlightImg != null) _highlightImg.enabled = false;
            _hovering = false;
        }

        private void EnsureHighlight()
        {
            if (_highlightImg != null) return;
            var go = new GameObject("DropGreenBorder", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-2f, -2f);
            rt.offsetMax = new Vector2(2f, 2f);
            _highlightImg = go.GetComponent<Image>();
            _highlightImg.raycastTarget = false;
            if (HighlightCircle)
            {
                _highlightImg.sprite = SilkroadTheme.CircleRingSprite ?? SilkroadTheme.ThinRingSprite;
                _highlightImg.type = Image.Type.Simple;
            }
            else
            {
                _highlightImg.sprite = SilkroadTheme.OrnateSlotSelectedSprite;
                _highlightImg.type = Image.Type.Sliced;
            }
            _highlightImg.color = GreenIdle;
            _highlightImg.enabled = false;
        }

        private void HandleDragState(TouchDragPayload payload)
        {
            bool match = payload != null && TouchDragController.AcceptsKind(AcceptKinds, payload.Kind);
            if (!match)
            {
                _hovering = false;
                if (_highlightImg != null) _highlightImg.enabled = false;
                return;
            }
            EnsureHighlight();
            _highlightImg.enabled = true;
            _highlightImg.color = _hovering ? GreenHover : GreenIdle;
            _highlightImg.transform.SetAsLastSibling();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!TouchDragController.IsDragging) return;
            if (!TouchDragController.AcceptsKind(AcceptKinds, TouchDragController.ActivePayload?.Kind)) return;
            _hovering = true;
            if (_highlightImg != null) _highlightImg.color = GreenHover;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovering = false;
            if (_highlightImg != null && _highlightImg.enabled) _highlightImg.color = GreenIdle;
        }

        public void OnDrop(PointerEventData eventData)
        {
            var payload = TouchDragController.ActivePayload;
            if (payload == null) return;
            if (!TouchDragController.AcceptsKind(AcceptKinds, payload.Kind)) return;
            _hovering = false;
            OnDropPayload?.Invoke(payload);
            TouchDragController.EndDrag();
        }
    }
}
