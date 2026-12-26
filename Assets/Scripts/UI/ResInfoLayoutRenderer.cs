using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elsaidy.Sro.World;
using UnityEngine;
using UnityEngine.UI;

namespace Elsaidy.Sro.UI
{
    [Serializable]
    public class ResInfoLayoutsRootDto
    {
        public int version;
        public string priority;
        public ResInfoScreenLayoutDto[] screens;
    }

    [Serializable]
    public class ResInfoScreenLayoutDto
    {
        public string screen;
        public string resinfoFile;
        public int baseWidth;
        public int baseHeight;
        public int touchMinPx;
        public ResInfoCameraOverrideDto cameraOverride;
        public ResInfoMobileRectsDto mobile;
        public ResInfoSectionDto[] sections;
    }

    [Serializable]
    public class ResInfoCameraOverrideDto
    {
        public float[] focusWorld;
        public float anchorY;
        public float orbitRadius;
        public float camHeightAboveAnchor;
        public float pivotHeightAboveAnchor;
        public float maxYawDeg;
        public float yawSpeed;
        public float rightShift;
        public float minClearanceAboveGround;
        public string source;
    }

    [Serializable]
    public class ResInfoMobileRectsDto
    {
        public float[] topBarFrac;
        public float[] botBarFrac;
        public float[] loginCardFrac;
        public float[] registerCardFrac;
        public float[] btnConnectFrac;
        public float[] btnSignUpFrac;
        public float[] btnExitFrac;
        public float[] regBtnCreateFrac;
        public float[] regBtnBackFrac;
        public float[] statusStripFrac;
        public float[] regStatusStripFrac;
        public float[] serverPopupFrac;
        public float[] titleConnectFrac;
        public float[] elsaidyLogoFrac;
        public int touchMinPx;
        public string source;
    }

    [Serializable]
    public class ResInfoSectionDto
    {
        public string name;
        public int[] rect;
        public int id;
        public ResInfoControlDto[] controls;
    }

    [Serializable]
    public class ResInfoControlDto
    {
        public string name;
        public string cls;
        public int id;
        public int x;
        public int y;
        public int w;
        public int h;
        public string rectSource;
        public bool hidden;
        public string ddj;
        public bool skipSprite;
        public string cleanSpriteId;
        public string textKey;
        public string text;
        public int fontIndex;
        public int fontSize;
        public string fontColor;
        public int hAlign;
        public int vAlign;
        public int style;
        public string subSection;
        public float[] uvLT;
        public float[] uvRB;
    }

    public enum ResInfoAnchorMode
    {
        TopLeft,
        TopCenter,
        TopRight,
        Center,
        BottomLeft,
        BottomCenter,
        BottomRight,
        StretchFull,
    }

    /// <summary>
    /// Phase 1 Reusable vSRO 1.188 Media/resinfo/*.txt Layout Renderer.
    /// Reads compiled data/resinfo_layouts_v49.json (from compile_resinfo_layout.py).
    /// Enforces project rules centrally:
    ///   - ZERO LayoutGroup, ContentSizeFitter, ScrollRect, Mask, or RectMask2D.
    ///   - ONLY default lightweight shaders (UI/Default).
    ///   - Skips copyright & Vietnamese-baked sprites marked in JSON.
    ///   - Expands interactive hit-boxes to >= 48x48 reference pixels.
    ///   - Supports 4-state N/H/P/D buttons via ResInfoSkinLoader.Apply4StateButton.
    ///   - Provides procedural checkmark sprite for toggles (zero external assets).
    /// </summary>
    public static class ResInfoLayoutRenderer
    {
        public const string LayoutJsonAssetPath = "data/resinfo_layouts_v49.json";
        public const string EngineV49StampName = "vsro_resinfo_engine_v49.done";
        public const float DefaultTouchMinPx = 48f;

        public static bool IsLoaded { get; private set; }
        public static ResInfoLayoutsRootDto Root { get; private set; }

        private static Sprite _checkmarkSprite;

        public static async Task<bool> EnsureLoadedAsync(AssetCacheManager cache, bool forceReload = false)
        {
            if (cache == null) return false;
            if (IsLoaded && !forceReload && Root != null) return true;
            try
            {
                string json = await cache.LoadTextAsync(LayoutJsonAssetPath);
                if (string.IsNullOrEmpty(json)) return false;
                var root = JsonUtility.FromJson<ResInfoLayoutsRootDto>(json);
                if (root == null || root.screens == null || root.screens.Length == 0) return false;
                Root = root;
                IsLoaded = true;
                Debug.Log($"[ResInfoLayoutRenderer] Loaded {root.screens.Length} compiled resinfo layout(s) (priority={root.priority}).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ResInfoLayoutRenderer] Load warning: {ex.Message}");
                return false;
            }
        }

        public static ResInfoScreenLayoutDto GetScreen(string screenKey)
        {
            if (Root == null || Root.screens == null || string.IsNullOrEmpty(screenKey)) return null;
            for (int i = 0; i < Root.screens.Length; i++)
            {
                var sc = Root.screens[i];
                if (sc != null && string.Equals(sc.screen, screenKey, StringComparison.OrdinalIgnoreCase))
                    return sc;
            }
            return null;
        }

        public static ResInfoSectionDto GetSection(string screenKey, string sectionName)
        {
            var sc = GetScreen(screenKey);
            if (sc == null || sc.sections == null || string.IsNullOrEmpty(sectionName)) return null;
            for (int i = 0; i < sc.sections.Length; i++)
            {
                var sec = sc.sections[i];
                if (sec != null && string.Equals(sec.name, sectionName, StringComparison.OrdinalIgnoreCase))
                    return sec;
            }
            return null;
        }

        public static ResInfoControlDto GetControl(string screenKey, string sectionName, string controlName)
        {
            var sec = GetSection(screenKey, sectionName);
            if (sec == null || sec.controls == null || string.IsNullOrEmpty(controlName)) return null;
            for (int i = 0; i < sec.controls.Length; i++)
            {
                var c = sec.controls[i];
                if (c != null && string.Equals(c.name, controlName, StringComparison.OrdinalIgnoreCase))
                    return c;
            }
            return null;
        }

        public static ResInfoCameraOverrideDto GetCameraOverride(string screenKey)
        {
            var sc = GetScreen(screenKey);
            return sc != null ? sc.cameraOverride : null;
        }

        public static ResInfoMobileRectsDto GetMobileRects(string screenKey)
        {
            var sc = GetScreen(screenKey);
            return sc != null ? sc.mobile : null;
        }

        public static void ApplyAnchors(RectTransform rt, float[] frac)
        {
            if (rt == null || frac == null || frac.Length < 4) return;
            rt.anchorMin = new Vector2(frac[0], frac[1]);
            rt.anchorMax = new Vector2(frac[2], frac[3]);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void ApplyTouchFloor(RectTransform rt, float refW = 1280f, float refH = 720f, float minPx = DefaultTouchMinPx)
        {
            if (rt == null) return;
            float curW = (rt.anchorMax.x - rt.anchorMin.x) * refW + rt.sizeDelta.x;
            float curH = (rt.anchorMax.y - rt.anchorMin.y) * refH + rt.sizeDelta.y;
            float extraX = Mathf.Max(0f, minPx - curW);
            float extraY = Mathf.Max(0f, minPx - curH);
            if (extraX > 0.1f || extraY > 0.1f)
            {
                rt.offsetMin = new Vector2(-extraX * 0.5f, -extraY * 0.5f);
                rt.offsetMax = new Vector2(extraX * 0.5f, extraY * 0.5f);
            }
        }

        public static Color ParseHexColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex) || hex[0] != '#' || (hex.Length != 7 && hex.Length != 9))
                return fallback;
            if (ColorUtility.TryParseHtmlString(hex.Length == 9 ? hex : hex + "FF", out var col))
                return col;
            return fallback;
        }

        public static TextAnchor ToTextAnchor(int hAlign, int vAlign)
        {
            int col = hAlign == 1 ? 1 : (hAlign == 2 ? 2 : 0);
            int row = vAlign == 1 ? 1 : (vAlign == 2 ? 2 : 0);
            return (TextAnchor)(row * 3 + col);
        }

        public static Sprite ResolveCleanSprite(string spriteId)
        {
            if (string.IsNullOrEmpty(spriteId)) return null;
            if (string.Equals(spriteId, "resinfo_win_main", StringComparison.OrdinalIgnoreCase))
                return SilkroadTheme.ResInfoWinMainSprite ?? SilkroadTheme.OrnatePanelSprite;
            return ResInfoSkinLoader.TryGet(spriteId);
        }

        public static void ApplyControlTextAndColor(Text target, ResInfoControlDto ctrl, Font font = null, float scale = 1f)
        {
            if (target == null || ctrl == null) return;
            if (font != null) target.font = font;
            if (!string.IsNullOrEmpty(ctrl.text)) target.text = ctrl.text;
            target.color = ParseHexColor(ctrl.fontColor, target.color);
            target.alignment = ToTextAnchor(ctrl.hAlign, ctrl.vAlign);
            if (ctrl.fontSize > 0) target.fontSize = Mathf.Max(10, Mathf.RoundToInt(ctrl.fontSize * scale));
        }

        /// <summary>
        /// Generic section builder for Phase 1-7 screens driven directly by compiled Media/resinfo/*.txt JSON.
        /// </summary>
        public static GameObject BuildSection(
            Transform parent,
            string screenKey,
            string sectionName,
            ResInfoAnchorMode anchorMode,
            Font uiFont,
            Dictionary<string, GameObject> registry = null,
            float scale = 1f)
        {
            var sc = GetScreen(screenKey);
            var sec = GetSection(screenKey, sectionName);
            if (parent == null || sc == null || sec == null) return null;

            float minPx = sc.touchMinPx > 0 ? sc.touchMinPx : DefaultTouchMinPx;
            var rootGo = new GameObject($"ResInfo_{screenKey}_{sectionName}");
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            SetAnchorPivot(rootRt, anchorMode);

            if (sec.rect != null && sec.rect.Length >= 4 && sec.rect[2] > 0 && sec.rect[3] > 0)
                rootRt.sizeDelta = new Vector2(sec.rect[2] * scale, sec.rect[3] * scale);
            else
                rootRt.sizeDelta = new Vector2(sc.baseWidth * scale, sc.baseHeight * scale);

            if (sec.controls == null) return rootGo;
            for (int i = 0; i < sec.controls.Length; i++)
            {
                var ctrl = sec.controls[i];
                if (ctrl == null || ctrl.hidden) continue;

                var go = new GameObject(ctrl.name);
                go.transform.SetParent(rootGo.transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(ctrl.x * scale, -ctrl.y * scale);
                rt.sizeDelta = new Vector2(Mathf.Max(1f, ctrl.w * scale), Mathf.Max(1f, ctrl.h * scale));

                bool isButton = ctrl.cls == "CIFButton";
                bool isEdit = ctrl.cls == "CIFEdit";
                bool isStatic = ctrl.cls == "CIFStatic" || ctrl.cls == "CIFTextBox" || ctrl.cls == "CIFFade";

                if (isButton)
                {
                    var img = go.AddComponent<Image>();
                    var btn = go.AddComponent<Button>();
                    Sprite sp = !string.IsNullOrEmpty(ctrl.cleanSpriteId) ? ResolveCleanSprite(ctrl.cleanSpriteId) : null;
                    if (sp != null)
                    {
                        Sprite hov = ResInfoSkinLoader.TryGet(ctrl.cleanSpriteId + "_focus");
                        Sprite prs = ResInfoSkinLoader.TryGet(ctrl.cleanSpriteId + "_press");
                        Sprite dis = ResInfoSkinLoader.TryGet(ctrl.cleanSpriteId + "_disable");
                        ResInfoSkinLoader.Apply4StateButton(btn, sp, hov, prs, dis, true, ResInfoSkinLoader.DefaultSlicePpuMult);
                    }
                    else
                    {
                        img.color = Color.clear;
                    }
                    if (!string.IsNullOrEmpty(ctrl.text))
                    {
                        var lblGo = new GameObject("Text");
                        lblGo.transform.SetParent(go.transform, false);
                        var lblRt = lblGo.AddComponent<RectTransform>();
                        lblRt.anchorMin = Vector2.zero;
                        lblRt.anchorMax = Vector2.one;
                        lblRt.offsetMin = Vector2.zero;
                        lblRt.offsetMax = Vector2.zero;
                        var txt = lblGo.AddComponent<Text>();
                        txt.raycastTarget = false;
                        ApplyControlTextAndColor(txt, ctrl, uiFont, scale);
                    }
                    // Ensure interactive hit-box meets >= 48x48 touch rule
                    if (rt.sizeDelta.x < minPx || rt.sizeDelta.y < minPx)
                        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, minPx), Mathf.Max(rt.sizeDelta.y, minPx));
                }
                else if (isEdit)
                {
                    var img = go.AddComponent<Image>();
                    img.color = new Color(0f, 0f, 0f, 0.35f);
                    var inp = go.AddComponent<InputField>();
                    var tGo = new GameObject("Text");
                    tGo.transform.SetParent(go.transform, false);
                    var tRt = tGo.AddComponent<RectTransform>();
                    tRt.anchorMin = Vector2.zero;
                    tRt.anchorMax = Vector2.one;
                    tRt.offsetMin = new Vector2(6f, 2f);
                    tRt.offsetMax = new Vector2(-6f, -2f);
                    var txt = tGo.AddComponent<Text>();
                    txt.supportRichText = false;
                    ApplyControlTextAndColor(txt, ctrl, uiFont, scale);
                    inp.textComponent = txt;
                }
                else if (isStatic)
                {
                    if (!ctrl.skipSprite && !string.IsNullOrEmpty(ctrl.cleanSpriteId))
                    {
                        var img = go.AddComponent<Image>();
                        var sp = ResolveCleanSprite(ctrl.cleanSpriteId);
                        if (sp != null)
                        {
                            img.sprite = sp;
                            img.type = Image.Type.Sliced;
                            img.pixelsPerUnitMultiplier = ResInfoSkinLoader.DefaultSlicePpuMult;
                            img.color = Color.white;
                        }
                        img.raycastTarget = false;
                    }
                    if (!string.IsNullOrEmpty(ctrl.text))
                    {
                        var txt = go.AddComponent<Text>();
                        txt.raycastTarget = false;
                        ApplyControlTextAndColor(txt, ctrl, uiFont, scale);
                    }
                }

                if (registry != null) registry[ctrl.name] = go;
            }
            return rootGo;
        }

        private static void SetAnchorPivot(RectTransform rt, ResInfoAnchorMode mode)
        {
            switch (mode)
            {
                case ResInfoAnchorMode.TopLeft:      rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); break;
                case ResInfoAnchorMode.TopCenter:    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); break;
                case ResInfoAnchorMode.TopRight:     rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f); break;
                case ResInfoAnchorMode.BottomLeft:   rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f); break;
                case ResInfoAnchorMode.BottomCenter: rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f); break;
                case ResInfoAnchorMode.BottomRight:  rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f); break;
                case ResInfoAnchorMode.StretchFull:  rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f); break;
                default:                             rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); break;
            }
        }

        /// <summary>
        /// Crisp procedural checkmark sprite (24x24 RGBA) so Remember Me checkbox renders unmistakably without external assets.
        /// </summary>
        public static Sprite GetCheckmarkSprite()
        {
            if (_checkmarkSprite != null) return _checkmarkSprite;
            const int sz = 24;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[sz * sz];
            // Stroke segment 1: (4, 12) -> (9, 6), segment 2: (9, 6) -> (20, 18)
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d1 = DistToSegment(x + 0.5f, y + 0.5f, 4.5f, 12.0f, 9.5f, 6.0f);
                    float d2 = DistToSegment(x + 0.5f, y + 0.5f, 9.5f, 6.0f, 19.5f, 18.0f);
                    float d = Mathf.Min(d1, d2);
                    float a = Mathf.Clamp01(2.2f - d);
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _checkmarkSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            _checkmarkSprite.name = "ProceduralCheckmark";
            return _checkmarkSprite;
        }

        private static float DistToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float lenSq = dx * dx + dy * dy;
            float t = lenSq > 1e-5f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / lenSq) : 0f;
            float cx = ax + t * dx, cy = ay + t * dy;
            return Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }
    }
}
