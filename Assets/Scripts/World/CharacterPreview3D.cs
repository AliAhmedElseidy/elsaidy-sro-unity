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
        private bool _autoRotate;
        private float _yawDeg;

        public RenderTexture Texture => _rt;
        public bool AutoRotate { get => _autoRotate; set => _autoRotate = value; }
        public bool IsOutfitReady { get; private set; }
        public event Action<bool> OnOutfitReadyChanged;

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
            camGo.transform.localPosition = new Vector3(0f, 1.72f, 5.75f);
            camGo.transform.LookAt(StageOrigin + new Vector3(0f, 1.50f, 0f));
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.06f, 0.05f, 0.04f, 1f);
            _cam.fieldOfView = 35f;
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
            if (_autoRotate)
            {
                _yawDeg += 18f * Time.unscaledDeltaTime;
                _turntable.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
            }
        }

        public void AddYaw(float deltaDeg)
        {
            _autoRotate = false;
            _yawDeg += deltaDeg;
            if (_turntable != null)
                _turntable.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
        }

        public void ResetYaw(float yawDeg = 0f)
        {
            _yawDeg = yawDeg;
            if (_turntable != null)
                _turntable.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (_cam != null)
                _cam.enabled = active;
        }

        public void ShowSelection(string style, string weaponId)
        {
            ShowSelection(style, "heavy", weaponId);
        }

        public void ShowSelection(string style, string armorClass, string weaponId)
        {
            string gender = (!string.IsNullOrEmpty(style) && style.IndexOf("woman", StringComparison.OrdinalIgnoreCase) >= 0)
                ? "female"
                : "male";
            string racePrefix = (!string.IsNullOrEmpty(style) && style.StartsWith("europe", StringComparison.OrdinalIgnoreCase))
                ? "eu_"
                : "";
            string ac = string.IsNullOrEmpty(armorClass) ? "heavy" : armorClass.ToLowerInvariant();
            if (ac != "heavy" && ac != "light" && ac != "clothes") ac = "heavy";
            string pfx = $"{racePrefix}{ac}01";
            // Dress immediately with starter Heavy/Light/Clothes armor + weapon (full part names matching ResolveGearGlb — NEVER naked!)
            var eq = new EquipSlotsDto
            {
                head = new InvItemDto { itemId = $"{pfx}_head", qty = 1 },
                shoulder = new InvItemDto { itemId = $"{pfx}_shoulder", qty = 1 },
                chest = new InvItemDto { itemId = $"{pfx}_chest", qty = 1 },
                gloves = new InvItemDto { itemId = $"{pfx}_gloves", qty = 1 },
                pants = new InvItemDto { itemId = $"{pfx}_pants", qty = 1 },
                boots = new InvItemDto { itemId = $"{pfx}_boots", qty = 1 },
                weapon = string.IsNullOrEmpty(weaponId) ? null : new InvItemDto { itemId = weaponId, qty = 1 }
            };
            ResetYaw(0f);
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
                int v = ++_loadVersion;
                IsOutfitReady = false;
                OnOutfitReadyChanged?.Invoke(false);
                _ = ApplyEquipmentAndNotifyAsync(_currentGender, _currentEquip, v);
                return;
            }

            IsOutfitReady = false;
            OnOutfitReadyChanged?.Invoke(false);
            int version = ++_loadVersion;
            _ = LoadPreviewAsync(style, _currentGender, _currentEquip, version);
        }

        /// <summary>
        /// Immediately refreshes equipped gear, weapons, shield, and avatars in the live 3D Preview
        /// without forcing the player to close and reopen Inventory (Run #39 Bug 7b).
        /// </summary>
        public void RefreshEquipment(string style, string gender, EquipSlotsDto equip)
        {
            if (_cache == null || string.IsNullOrEmpty(style)) return;
            _currentGender = string.IsNullOrEmpty(gender) ? "male" : gender;
            _currentEquip = equip ?? new EquipSlotsDto();
            if (_charModel != null && _composer != null && style == _currentStyle)
            {
                int v = ++_loadVersion;
                IsOutfitReady = false;
                OnOutfitReadyChanged?.Invoke(false);
                _ = ApplyEquipmentAndNotifyAsync(_currentGender, _currentEquip, v, true);
                return;
            }
            ShowEquipped(style, _currentGender, _currentEquip);
        }

        private async Task ApplyEquipmentAndNotifyAsync(string gender, EquipSlotsDto equip, int version, bool force = false)
        {
            try
            {
                if (_composer != null)
                    await _composer.ApplyEquipmentAsync(gender, equip, force);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterPreview3D] Equip apply warning: {ex.Message}");
            }
            finally
            {
                if (version == _loadVersion)
                {
                    IsOutfitReady = true;
                    OnOutfitReadyChanged?.Invoke(true);
                }
            }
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
                // Face character TOWARD camera at z=+4.6 (base.glb faces +Z)
                _charModel.transform.localRotation = Quaternion.identity;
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
                if (version == _loadVersion)
                {
                    IsOutfitReady = true;
                    OnOutfitReadyChanged?.Invoke(true);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterPreview3D] Preview load warning: {ex.Message}");
                if (version == _loadVersion)
                {
                    IsOutfitReady = true;
                    OnOutfitReadyChanged?.Invoke(true);
                }
            }
        }
    }
}
