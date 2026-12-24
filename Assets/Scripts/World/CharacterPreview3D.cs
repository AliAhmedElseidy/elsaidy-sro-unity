using System;
using System.Threading.Tasks;
using Elsaidy.Sro.Net;
using GLTFast;
using UnityEngine;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Renders a live rotating 3D character + Avatar + Armor + Weapon + Shield preview into a RenderTexture
    /// for Create Character and the 3D Character Profile modal (isolated far below world origin).
    /// </summary>
    public class CharacterPreview3D : MonoBehaviour
    {
        private static readonly Vector3 StageOrigin = new Vector3(0f, -240f, 0f);

        private AssetCacheManager _cache;
        private Camera _cam;
        private RenderTexture _rt;
        private Transform _turntable;
        private GameObject _charModel;
        private CharacterVisualComposer _composer;
        private string _currentStyle;
        private string _currentGender = "male";
        private EquipSlotsDto _currentEquip;
        private int _loadVersion;
        private bool _active;

        public RenderTexture Texture => _rt;

        public void Initialize(AssetCacheManager cache)
        {
            _cache = cache;

            _rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
            {
                name = "CharPreviewRT"
            };
            _rt.Create();

            var stage = new GameObject("[CharPreviewStage]");
            stage.transform.SetParent(transform, false);
            stage.transform.position = StageOrigin;

            var tt = new GameObject("Turntable");
            tt.transform.SetParent(stage.transform, false);
            _turntable = tt.transform;

            var camGo = new GameObject("PreviewCam");
            camGo.transform.SetParent(stage.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.55f, 4.6f);
            camGo.transform.LookAt(StageOrigin + new Vector3(0f, 1.35f, 0f));
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.09f, 0.11f, 0.15f, 1f);
            _cam.fieldOfView = 32f;
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 20f;
            _cam.targetTexture = _rt;

            // Subtle plinth circle under feet
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.transform.SetParent(stage.transform, false);
            plinth.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            plinth.transform.localScale = new Vector3(2.2f, 0.05f, 2.2f);
            var col = plinth.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = plinth.GetComponent<Renderer>();
            if (r != null)
            {
                var sh = Shader.Find("Unlit/Color") ?? Shader.Find("Mobile/Diffuse");
                var mat = new Material(sh);
                if (mat.HasProperty("_Color")) mat.color = new Color(0.20f, 0.22f, 0.26f, 1f);
                r.material = mat;
            }

            SetActive(false);
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }

        private void Update()
        {
            if (!_active || _turntable == null) return;
            _turntable.Rotate(0f, 24f * Time.unscaledDeltaTime, 0f, Space.Self);
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (_cam != null)
                _cam.enabled = active;
        }

        public void ShowSelection(string style, string weaponId)
        {
            string gender = (!string.IsNullOrEmpty(style) && style.IndexOf("woman", StringComparison.OrdinalIgnoreCase) >= 0)
                ? "female"
                : "male";
            var eq = new EquipSlotsDto
            {
                weapon = string.IsNullOrEmpty(weaponId) ? null : new InvItemDto { itemId = weaponId, qty = 1 }
            };
            ShowEquipped(style, gender, eq);
        }

        public void ShowEquipped(string style, string gender, EquipSlotsDto equip)
        {
            if (_cache == null || string.IsNullOrEmpty(style)) return;
            _currentGender = string.IsNullOrEmpty(gender) ? "male" : gender;
            _currentEquip = equip ?? new EquipSlotsDto();

            bool styleChanged = style != _currentStyle || _charModel == null;
            _currentStyle = style;

            if (!styleChanged && _composer != null)
            {
                _ = _composer.ApplyEquipmentAsync(_currentGender, _currentEquip, false);
                return;
            }

            int version = ++_loadVersion;
            _ = LoadPreviewAsync(style, _currentGender, _currentEquip, version);
        }

        private async Task LoadPreviewAsync(string style, string gender, EquipSlotsDto equip, int version)
        {
            try
            {
                string charRel = $"characters/{style}/base.glb";
                string charLocal = await _cache.EnsureFileAsync(charRel);
                if (version != _loadVersion || string.IsNullOrEmpty(charLocal)) return;

                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                if (!await gltf.Load(new Uri(charLocal).AbsoluteUri)) return;
                if (version != _loadVersion) return;

                if (_charModel != null) Destroy(_charModel);
                _composer = null;

                _charModel = new GameObject($"Preview_{style}");
                _charModel.transform.SetParent(_turntable, false);
                _charModel.transform.localPosition = Vector3.zero;
                _charModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                _charModel.transform.localScale = Vector3.one * 0.15f;

                if (!await gltf.InstantiateMainSceneAsync(_charModel.transform)) return;
                if (version != _loadVersion) return;

                var anim = _charModel.GetComponentInChildren<Animation>();
                if (anim != null)
                {
                    var clip = anim.GetClip("idle") ?? anim.GetClip("stand01");
                    if (clip != null)
                    {
                        anim[clip.name].wrapMode = WrapMode.Loop;
                        anim.Play(clip.name);
                    }
                }

                _composer = new CharacterVisualComposer(_cache, _charModel);
                if (equip != null)
                    await _composer.ApplyEquipmentAsync(gender, equip, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterPreview3D] Preview load warning: {ex.Message}");
            }
        }
    }
}
