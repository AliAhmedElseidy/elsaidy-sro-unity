using System;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Renders a live rotating 3D character + weapon preview into a RenderTexture
    /// for the Create Character screen (completely isolated far below world origin).
    /// </summary>
    public class CharacterPreview3D : MonoBehaviour
    {
        private static readonly Vector3 StageOrigin = new Vector3(0f, -240f, 0f);

        private AssetCacheManager _cache;
        private Camera _cam;
        private RenderTexture _rt;
        private Transform _turntable;
        private GameObject _charModel;
        private GameObject _weaponModel;
        private string _currentStyle;
        private string _currentWeapon;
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
            if (_cache == null || string.IsNullOrEmpty(style)) return;
            bool styleChanged = style != _currentStyle;
            bool weaponChanged = weaponId != _currentWeapon;
            if (!styleChanged && !weaponChanged && _charModel != null) return;

            _currentStyle = style;
            _currentWeapon = weaponId;
            int version = ++_loadVersion;
            _ = LoadPreviewAsync(style, weaponId, version);
        }

        private async Task LoadPreviewAsync(string style, string weaponId, int version)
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
                _weaponModel = null;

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

                if (!string.IsNullOrEmpty(weaponId) && GameCatalogs.ResolveWeaponGlb(weaponId, out string wRel))
                {
                    string wLocal = await _cache.EnsureFileAsync(wRel);
                    if (version != _loadVersion || string.IsNullOrEmpty(wLocal) || _charModel == null) return;

                    var wGltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                    if (await wGltf.Load(new Uri(wLocal).AbsoluteUri) && version == _loadVersion && _charModel != null)
                    {
                        Transform bone = FindBone(_charModel.transform, "Bip01 R HandMid")
                            ?? FindBone(_charModel.transform, "Bip01 R Hand");
                        if (bone != null)
                        {
                            _weaponModel = new GameObject($"PreviewWpn_{weaponId}");
                            _weaponModel.transform.SetParent(bone, false);
                            _weaponModel.transform.localPosition = Vector3.zero;
                            _weaponModel.transform.localRotation = Quaternion.identity;
                            _weaponModel.transform.localScale = Vector3.one;
                            await wGltf.InstantiateMainSceneAsync(_weaponModel.transform);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterPreview3D] Preview load warning: {ex.Message}");
            }
        }

        private static Transform FindBone(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.OrdinalIgnoreCase))
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindBone(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
