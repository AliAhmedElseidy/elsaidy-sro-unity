using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsaidy.Sro.World
{
    [Serializable]
    public class SkillVfxProfileDto
    {
        public string k;
        public string tex1;
        public string tex2;
        public string ring;
        public bool add;
        public string c1;
        public string c2;
        public float sc;
        public float dur;
        public string anc;
        public string clip;
        public string clip2;
        public float lockSec; // fallback mapped from "lock"
        public float @lock;
    }

    [Serializable]
    public class SkillVfxManifestDto
    {
        public int version;
        public string[] verifiedChineseClips;
        public string[] verifiedEuropeanClips;
        public SkillVfxProfileDto[] entries;
    }

    /// <summary>
    /// Lightweight mobile VFX manager using ONLY 1-pass mobile shaders
    /// (Mobile/Particles/Additive, Mobile/Particles/Alpha Blended, Unlit/Texture)
    /// and authentic vSRO 1.188 Particles.pk2 textures (skill_vfx_manifest.json) + Jangan sky dome (env/sro_sky_day.png).
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        private AssetCacheManager _cache;
        private readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SkillVfxProfileDto> _vfxProfiles = new Dictionary<string, SkillVfxProfileDto>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _verifiedClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _manifestLoadStarted;
        private Shader _additiveShader;
        private Shader _alphaShader;
        private Shader _unlitTexShader;
        private Shader _unlitColorShader;

        private GameObject _skyDome;
        private Material _skyDomeTexMat;
        private Transform _cloudLayer;
        private GameObject _zerkAura;
        private Transform _zerkTarget;
        private Camera _followCam;
        public bool HideOtherPlayersVfx { get; set; }

        private struct ActiveProjectile
        {
            public GameObject Go;
            public Vector3 Start;
            public Vector3 End;
            public float Age;
            public float Duration;
            public SkillVfxProfileDto Profile;
        }
        private readonly List<ActiveProjectile> _projectiles = new List<ActiveProjectile>();

        private struct ActiveCircle
        {
            public GameObject Go;
            public Material Mat;
            public Color BaseColor;
            public float Age;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public float SpinDeg;
        }
        private readonly List<ActiveCircle> _groundCircles = new List<ActiveCircle>();

        public void Initialize(AssetCacheManager cache)
        {
            _cache = cache;
            _additiveShader = Shader.Find("Mobile/Particles/Additive")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Unlit/Color");
            _alphaShader = Shader.Find("Mobile/Particles/Alpha Blended")
                ?? Shader.Find("Sprites/Default")
                ?? _additiveShader;
            _unlitTexShader = Shader.Find("Unlit/Texture") ?? Shader.Find("Mobile/Diffuse") ?? Shader.Find("Unlit/Color");
            _unlitColorShader = Shader.Find("Unlit/Color") ?? _unlitTexShader;
            _ = EnsureVfxManifestLoadedAsync();
        }

        public async Task EnsureVfxManifestLoadedAsync(bool forceReload = false)
        {
            if (_cache == null || (_manifestLoadStarted && !forceReload && _vfxProfiles.Count > 0)) return;
            _manifestLoadStarted = true;
            try
            {
                var man = await _cache.LoadJsonAsync<SkillVfxManifestDto>("data/skill_vfx_manifest.json");
                if (man != null)
                {
                    if (man.entries != null)
                    {
                        for (int i = 0; i < man.entries.Length; i++)
                        {
                            var e = man.entries[i];
                            if (e != null && !string.IsNullOrEmpty(e.k))
                                _vfxProfiles[e.k] = e;
                        }
                    }
                    if (man.verifiedChineseClips != null)
                        for (int i = 0; i < man.verifiedChineseClips.Length; i++)
                            if (!string.IsNullOrEmpty(man.verifiedChineseClips[i])) _verifiedClips.Add(man.verifiedChineseClips[i]);
                    if (man.verifiedEuropeanClips != null)
                        for (int i = 0; i < man.verifiedEuropeanClips.Length; i++)
                            if (!string.IsNullOrEmpty(man.verifiedEuropeanClips[i])) _verifiedClips.Add(man.verifiedEuropeanClips[i]);
                }
                if (_skyDomeTexMat != null)
                    await ApplySkyTextureAsync();
            }
            catch { }
        }

        private async Task ApplySkyTextureAsync()
        {
            if (_skyDomeTexMat == null || _cache == null) return;
            var tex = await LoadTextureAsync("env/sro_sky_day.png");
            if (tex != null && _skyDomeTexMat != null)
            {
                tex.wrapModeU = TextureWrapMode.Repeat;
                tex.wrapModeV = TextureWrapMode.Clamp;
                _skyDomeTexMat.mainTexture = tex;
            }
        }

        public SkillVfxProfileDto ResolveSkillProfile(string skillOrGroup)
        {
            string s = (skillOrGroup ?? string.Empty).ToLowerInvariant();
            string key;
            if (s.Contains("berserk") || s.Contains("zerk")) key = "berserk";
            else if (s.Contains("levelup")) key = "levelup";
            else if (s.Contains("alchemy")) key = "alchemy_ok";
            else if (s.Contains("icewall") || s.Contains("cold_wall") || s.Contains("bingbyeok")) key = "cold_wall";
            else if (s.Contains("cold") && (s.Contains("ganggi") || s.Contains("shield") || s.Contains("guard") || s.Contains("snow"))) key = "cold_shield";
            else if (s.Contains("cold") && s.Contains("gigongta")) key = "cold_imbue";
            else if (s.Contains("cold") || s.Contains("ice") || s.Contains("frost")) key = "cold_nuke";
            else if (s.Contains("fire") && (s.Contains("gongup") || s.Contains("shield") || s.Contains("ganggi") || s.Contains("hwabyeok"))) key = "fire_buff";
            else if (s.Contains("fire") && s.Contains("gigongta")) key = "fire_imbue";
            else if (s.Contains("fire")) key = "fire_nuke";
            else if ((s.Contains("light") || s.Contains("thunder")) && (s.Contains("gyeonggong") || s.Contains("gwantong") || s.Contains("jipjung") || s.Contains("speed"))) key = "light_speed";
            else if ((s.Contains("light") || s.Contains("thunder")) && s.Contains("gigongta")) key = "light_imbue";
            else if (s.Contains("light") || s.Contains("volt") || s.Contains("thunder")) key = "light_nuke";
            else if (s.Contains("sword_shield") || (s.Contains("bicheon") && s.Contains("shield"))) key = "bicheon_shield";
            else if (s.Contains("sword_geomgi") || s.Contains("geomgi")) key = "bicheon_geomgi";
            else if (s.Contains("sword_chain") || s.Contains("chain")) key = "bicheon_chain";
            else if (s.Contains("sword") || s.Contains("bicheon") || s.Contains("smash")) key = "bicheon_slash";
            else if (s.Contains("spear_spin") || s.Contains("spin") || s.Contains("frontarea")) key = "heuksal_spin";
            else if (s.Contains("spear") || s.Contains("heuksal") || s.Contains("pierce")) key = "heuksal_pierce";
            else if (s.Contains("bow") || s.Contains("pacheon")) key = "pacheon_bow";
            else if (s.Contains("water_selfheal") || s.Contains("water_heal") || s.Contains("water_cure") || s.Contains("heal")) key = "force_heal";
            else if (s.Contains("water_") || s.Contains("force")) key = "force_buff";
            else if (s.StartsWith("wizard_") || s.StartsWith("warlock_")) key = "eu_magic";
            else if (s.StartsWith("cleric_") || s.StartsWith("bard_")) key = "eu_buff";
            else if (s.StartsWith("warrior_") || s.StartsWith("rog_")) key = "eu_melee";
            else key = "bicheon_slash";

            if (_vfxProfiles.TryGetValue(key, out var p) && p != null) return p;
            return null;
        }

        public bool TryGetSkillAnimProfile(string skillOrGroup, out string clip1, out string clip2, out float lockSec)
        {
            var p = ResolveSkillProfile(skillOrGroup);
            if (p != null && !string.IsNullOrEmpty(p.clip))
            {
                clip1 = p.clip;
                clip2 = !string.IsNullOrEmpty(p.clip2) ? p.clip2 : "attack01";
                lockSec = p.@lock > 0.1f ? p.@lock : 0.72f;
                return true;
            }
            clip1 = null; clip2 = null; lockSec = 0.72f;
            return false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_skyDome != null && _followCam != null)
            {
                _skyDome.transform.position = _followCam.transform.position;
                if (_cloudLayer != null)
                    _cloudLayer.Rotate(0f, 0.8f * dt, 0f, Space.Self);
            }
            if (_zerkAura != null && _zerkAura.activeSelf && _zerkTarget != null)
            {
                _zerkAura.transform.position = _zerkTarget.position + Vector3.up * 0.9f;
            }
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pr = _projectiles[i];
                pr.Age += dt;
                float t = Mathf.Clamp01(pr.Age / Mathf.Max(0.05f, pr.Duration));
                if (pr.Go != null)
                    pr.Go.transform.position = Vector3.Lerp(pr.Start, pr.End, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f);
                if (t >= 1f)
                {
                    if (pr.Go != null) Destroy(pr.Go);
                    if (pr.Profile != null)
                    {
                        Color c1 = ParseHex(pr.Profile.c1, new Color(1f, 0.5f, 0.2f, 0.95f));
                        Color c2 = ParseHex(pr.Profile.c2, Color.white);
                        SpawnBurst("NukeHit1", pr.End, pr.Profile.tex1, pr.Profile.add, c1, 14, 3.6f, 0.52f, pr.Profile.sc * 0.65f, 0.85f);
                        SpawnBurst("NukeHit2", pr.End, pr.Profile.tex2, pr.Profile.add, c2, 12, 4.4f, 0.44f, pr.Profile.sc * 0.38f, 0.75f);
                    }
                    _projectiles.RemoveAt(i);
                }
                else _projectiles[i] = pr;
            }
            for (int i = _groundCircles.Count - 1; i >= 0; i--)
            {
                var gc = _groundCircles[i];
                gc.Age += dt;
                float t = Mathf.Clamp01(gc.Age / Mathf.Max(0.05f, gc.Duration));
                if (gc.Go != null)
                {
                    float sc = Mathf.Lerp(gc.StartScale, gc.EndScale, t);
                    gc.Go.transform.localScale = new Vector3(sc, 1f, sc);
                    gc.Go.transform.Rotate(0f, gc.SpinDeg * dt, 0f, Space.Self);
                }
                if (gc.Mat != null)
                {
                    float a = gc.BaseColor.a * (t < 0.2f ? t / 0.2f : Mathf.Clamp01(1f - (t - 0.2f) / 0.8f));
                    Color c = new Color(gc.BaseColor.r, gc.BaseColor.g, gc.BaseColor.b, a);
                    if (gc.Mat.HasProperty("_TintColor")) gc.Mat.SetColor("_TintColor", c);
                    if (gc.Mat.HasProperty("_Color")) gc.Mat.color = c;
                }
                if (t >= 1f)
                {
                    if (gc.Go != null) Destroy(gc.Go);
                    if (gc.Mat != null) Destroy(gc.Mat);
                    _groundCircles.RemoveAt(i);
                }
                else _groundCircles[i] = gc;
            }
        }

        private static Color ParseHex(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return fallback;
        }

        public async Task<Texture2D> LoadTextureAsync(string relPath)
        {
            if (_cache == null || string.IsNullOrEmpty(relPath)) return null;
            if (_texCache.TryGetValue(relPath, out var existing) && existing != null)
                return existing;
            byte[] bytes = await _cache.LoadBytesAsync(relPath);
            if (bytes == null || bytes.Length == 0) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            if (!tex.LoadImage(bytes, false))
            {
                Destroy(tex);
                return null;
            }
            _texCache[relPath] = tex;
            return tex;
        }

        public Material GetParticleMaterial(string texRelPath, bool additive, Color tint)
        {
            string key = $"{texRelPath}|{additive}|{ColorUtility.ToHtmlStringRGBA(tint)}";
            if (_matCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Shader sh = additive ? _additiveShader : _alphaShader;
            var mat = new Material(sh);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", tint);
            if (mat.HasProperty("_Color")) mat.color = tint;
            if (!string.IsNullOrEmpty(texRelPath))
            {
                if (_texCache.TryGetValue(texRelPath, out var tex) && tex != null)
                    mat.mainTexture = tex;
                else
                    _ = AssignTextureAsync(mat, texRelPath);
            }
            _matCache[key] = mat;
            return mat;
        }

        private async Task AssignTextureAsync(Material mat, string relPath)
        {
            var tex = await LoadTextureAsync(relPath);
            if (tex != null && mat != null)
                mat.mainTexture = tex;
        }

        #region Atmospheric Silkroad Sky Dome

        public void EnsureSilkroadSkyDome(Camera cam)
        {
            _followCam = cam;
            if (_skyDome != null) return;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.76f, 0.78f, 0.74f, 1f);
            }

            _skyDome = new GameObject("[SilkroadSkyDome]");
            _skyDome.transform.SetParent(transform, false);

            // Authentic Jangan daytime sky dome using ONLY Unlit/Texture + env/sro_sky_day.png!
            var gradGo = new GameObject("SkyGradient");
            gradGo.transform.SetParent(_skyDome.transform, false);
            var mf = gradGo.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildInvertedSkySphere(220f, 24, 14);
            var mr = gradGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _skyDomeTexMat = new Material(_unlitTexShader);
            mr.material = _skyDomeTexMat;
            _ = ApplySkyTextureAsync();

            // Drifting cloud ring layer (authentic sky/cloud1.png)
            var cloudGo = new GameObject("CloudLayer");
            cloudGo.transform.SetParent(_skyDome.transform, false);
            cloudGo.transform.localPosition = new Vector3(0f, 48f, 0f);
            var cmf = cloudGo.AddComponent<MeshFilter>();
            cmf.sharedMesh = BuildInvertedCloudCap(185f, 16);
            var cmr = cloudGo.AddComponent<MeshRenderer>();
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            var cloudMat = GetParticleMaterial("sky/cloud1.png", false, new Color(1f, 0.96f, 0.90f, 0.42f));
            cmr.material = cloudMat;
            _cloudLayer = cloudGo.transform;

            // Subtle golden sun halo matching directional sunlight (sky/lens1.png)
            var sunGo = new GameObject("SunHalo");
            sunGo.transform.SetParent(_skyDome.transform, false);
            Vector3 sunDir = Quaternion.Euler(46f, -38f, 0f) * Vector3.back;
            sunGo.transform.localPosition = sunDir.normalized * 195f;
            sunGo.transform.LookAt(Vector3.zero);
            var smf = sunGo.AddComponent<MeshFilter>();
            smf.sharedMesh = BuildQuadMesh(54f, 54f);
            var smr = sunGo.AddComponent<MeshRenderer>();
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.material = GetParticleMaterial("sky/lens1.png", true, new Color(1f, 0.90f, 0.65f, 0.75f));
        }

        private static Mesh BuildInvertedSkySphere(float radius, int lonSeg, int latSeg)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            Color zenith = new Color(0.18f, 0.39f, 0.72f, 1f);
            Color mid = new Color(0.46f, 0.68f, 0.88f, 1f);
            Color horizon = new Color(0.89f, 0.83f, 0.72f, 1f);
            Color below = new Color(0.68f, 0.62f, 0.52f, 1f);

            for (int y = 0; y <= latSeg; y++)
            {
                float v = (float)y / latSeg;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                Color c;
                if (sp < 0f) c = Color.Lerp(horizon, below, Mathf.Clamp01(-sp * 2.5f));
                else if (sp < 0.38f) c = Color.Lerp(horizon, mid, sp / 0.38f);
                else c = Color.Lerp(mid, zenith, (sp - 0.38f) / 0.62f);

                for (int x = 0; x <= lonSeg; x++)
                {
                    float u = (float)x / lonSeg;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * cp * radius, sp * radius, Mathf.Sin(theta) * cp * radius));
                    uvs.Add(new Vector2(u, v));
                    cols.Add(c);
                }
            }

            int stride = lonSeg + 1;
            for (int y = 0; y < latSeg; y++)
            {
                for (int x = 0; x < lonSeg; x++)
                {
                    int i0 = y * stride + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    // Inverted winding so inside faces camera
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            var mesh = new Mesh { name = "SkyDome" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildInvertedCloudCap(float radius, int segs)
        {
            var verts = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];
            verts[0] = new Vector3(0f, 18f, 0f);
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, -4f, Mathf.Sin(a) * radius);
                uvs[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                int next = (i + 1) % segs;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = next + 1;
            }
            var mesh = new Mesh { name = "CloudCap" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildQuadMesh(float w, float h)
        {
            var m = new Mesh { name = "SunQuad" };
            m.vertices = new[]
            {
                new Vector3(-w * 0.5f, -h * 0.5f, 0f),
                new Vector3(w * 0.5f, -h * 0.5f, 0f),
                new Vector3(-w * 0.5f, h * 0.5f, 0f),
                new Vector3(w * 0.5f, h * 0.5f, 0f)
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        #endregion

        #region Weapon Alchemy Glow & Slash Trail (works in 3D World + CharacterPreview3D)

        // Exact Joymax resinfo/itemtypenumber.txt weapon enhancement glow colors & textures
        public static Color GetAlchemyGlowColor(int plus)
        {
            if (plus >= 11) return new Color(0.95f, 0.30f, 1.00f, 0.96f);   // radiant crimson-violet +11+
            if (plus == 10 || plus == 7) return new Color(0.388f, 0.580f, 0.890f, 0.94f); // option_texture20 cobalt-emerald (+7 / +10)
            if (plus == 9 || plus == 6) return new Color(0.992f, 0.720f, 0.180f, 0.94f);  // option_texture14 solar gold-amber (+6 / +9)
            if (plus == 8 || plus == 5) return new Color(0.996f, 0.173f, 0.620f, 0.90f);  // option_texture13 neon rose-magenta (+5 / +8)
            if (plus >= 3) return new Color(0.988f, 0.995f, 0.760f, 0.72f);               // option_texture13 pearl shimmer (+3 / +4)
            return Color.clear;
        }

        public static string GetAlchemyGlowTexturePath(int plus)
        {
            if (plus == 10 || plus == 7) return "fx/itemoption/option_texture20.png";
            if (plus == 9 || plus == 6) return "fx/itemoption/option_texture14.png";
            if (plus >= 11) return "fx/itemoption/option_texture15.png";
            return "fx/itemoption/option_texture13.png";
        }

        public static void AttachWeaponEnhancementFx(GameObject weaponHost, int plus, AssetCacheManager cache, out TrailRenderer slashTrail)
        {
            slashTrail = null;
            if (weaponHost == null) return;

            Shader additive = Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            // Locate exact Joymax blade axis via ai_start -> ai_end child nodes (runs along +Z on vSRO weapons)
            Vector3 startLocal = new Vector3(0f, 0f, 1.5f);
            Vector3 tipLocal = new Vector3(0f, 0f, 8.5f);
            Transform aiStart = FindChildRecursive(weaponHost.transform, "ai_start");
            Transform aiEnd = FindChildRecursive(weaponHost.transform, "ai_end");
            if (aiStart != null && aiEnd != null)
            {
                startLocal = weaponHost.transform.InverseTransformPoint(aiStart.position);
                tipLocal = weaponHost.transform.InverseTransformPoint(aiEnd.position);
            }
            else
            {
                var rends = weaponHost.GetComponentsInChildren<Renderer>(true);
                if (rends != null && rends.Length > 0)
                {
                    Bounds combined = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) combined.Encapsulate(rends[i].bounds);
                    Vector3 lMin = weaponHost.transform.InverseTransformPoint(combined.min);
                    Vector3 lMax = weaponHost.transform.InverseTransformPoint(combined.max);
                    Vector3 size = new Vector3(Mathf.Abs(lMax.x - lMin.x), Mathf.Abs(lMax.y - lMin.y), Mathf.Abs(lMax.z - lMin.z));
                    Vector3 center = (lMin + lMax) * 0.5f;
                    if (size.z >= size.y && size.z >= size.x)
                    {
                        startLocal = new Vector3(center.x, center.y, Mathf.Min(lMin.z, lMax.z) + size.z * 0.18f);
                        tipLocal = new Vector3(center.x, center.y, Mathf.Max(lMin.z, lMax.z));
                    }
                    else if (size.y >= size.x)
                    {
                        startLocal = new Vector3(center.x, Mathf.Min(lMin.y, lMax.y) + size.y * 0.18f, center.z);
                        tipLocal = new Vector3(center.x, Mathf.Max(lMin.y, lMax.y), center.z);
                    }
                    else
                    {
                        startLocal = new Vector3(Mathf.Min(lMin.x, lMax.x) + size.x * 0.18f, center.y, center.z);
                        tipLocal = new Vector3(Mathf.Max(lMin.x, lMax.x), center.y, center.z);
                    }
                }
            }
            Vector3 midLocal = (startLocal + tipLocal) * 0.5f;
            Vector3 bladeVec = tipLocal - startLocal;
            float bladeLen = Mathf.Max(1.8f, bladeVec.magnitude);
            Quaternion bladeRot = bladeVec.sqrMagnitude > 0.001f
                ? Quaternion.FromToRotation(Vector3.up, bladeVec.normalized)
                : Quaternion.identity;

            // Crisp slash trail anchored near blade tip (activated during swings/skills)
            var trailGo = new GameObject("WeaponSlashTrail");
            trailGo.transform.SetParent(weaponHost.transform, false);
            trailGo.transform.localPosition = tipLocal;
            slashTrail = trailGo.AddComponent<TrailRenderer>();
            slashTrail.time = 0.22f;
            slashTrail.minVertexDistance = 0.12f;
            slashTrail.startWidth = 0.55f;
            slashTrail.endWidth = 0.04f;
            slashTrail.emitting = false;
            slashTrail.shadowCastingMode = ShadowCastingMode.Off;
            slashTrail.receiveShadows = false;
            var trailMat = new Material(additive);
            Color baseTrail = plus >= 7
                ? new Color(1f, 0.62f, 0.18f, 0.90f)
                : plus >= 5
                    ? new Color(0.32f, 0.85f, 1f, 0.85f)
                    : new Color(1f, 0.96f, 0.82f, 0.72f);
            if (trailMat.HasProperty("_TintColor")) trailMat.SetColor("_TintColor", baseTrail);
            if (trailMat.HasProperty("_Color")) trailMat.color = baseTrail;
            slashTrail.material = trailMat;
            if (cache != null) _ = BindTextureToMaterialAsync(cache, trailMat, "fx/trails/mirage_texture_normal.png");

            // Weapon Alchemy Glow aura (+5 / +7 / +9+) — ZERO square boxes!
            // Uses edge-masked radial sprites (alpha = 0 at ALL 4 borders) in SimulationSpace.Local
            // hugging the blade segment (ai_start -> ai_end) tightly.
            Color glowColor = GetAlchemyGlowColor(plus);
            if (glowColor.a <= 0.01f) return;

            string flameTex = "fx/particles_v23/flame_wisp_soft.png";
            string radialTex = "fx/particles_v23/soft_glow_radial.png";

            // Suppress unused warning on radialTex while keeping exact texture lookup available
            _ = radialTex;
            // Compact tight blade flame wisps (local space along ai_start -> ai_end)
            var auraGo = new GameObject($"AlchemyGlow_Plus{plus}");
            auraGo.transform.SetParent(weaponHost.transform, false);
            auraGo.transform.localPosition = midLocal;
            auraGo.transform.localRotation = bladeRot;
            var ps = auraGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.10f);
            main.startSize = new ParticleSystem.MinMaxCurve(plus >= 7 ? 0.14f : 0.12f, plus >= 7 ? 0.28f : 0.22f);
            main.startColor = new Color(glowColor.r, glowColor.g, glowColor.b, plus >= 7 ? 0.85f : 0.72f);
            main.maxParticles = plus >= 7 ? 28 : 18;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = plus >= 9 ? 28f : plus >= 7 ? 22f : 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.08f, bladeLen * 0.88f, 0.08f);

            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.94f, 0.76f), 0f), new GradientColorKey(glowColor, 0.45f), new GradientColorKey(glowColor * 0.85f, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.28f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;

            var szOver = ps.sizeOverLifetime;
            szOver.enabled = true;
            szOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.0f), new Keyframe(1f, 0.15f)));

            var psr = auraGo.GetComponent<ParticleSystemRenderer>();
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            var glowMat = new Material(additive);
            if (glowMat.HasProperty("_TintColor")) glowMat.SetColor("_TintColor", glowColor);
            if (glowMat.HasProperty("_Color")) glowMat.color = glowColor;
            psr.material = glowMat;
            if (cache != null) _ = BindTextureToMaterialAsync(cache, glowMat, flameTex);

            // Subtle thin inner additive core shimmer hugging the blade (no boxy giant capsule!)
            var ribGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ribGo.name = "AlchemyBladeCore";
            ribGo.transform.SetParent(weaponHost.transform, false);
            ribGo.transform.localPosition = midLocal;
            ribGo.transform.localRotation = bladeRot;
            ribGo.transform.localScale = new Vector3(0.11f, bladeLen * 0.48f, 0.11f);
            var col = ribGo.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var rr = ribGo.GetComponent<Renderer>();
            rr.shadowCastingMode = ShadowCastingMode.Off;
            rr.receiveShadows = false;
            var ribMat = new Material(additive);
            Color ribCol = new Color(glowColor.r, glowColor.g, glowColor.b, plus >= 7 ? 0.24f : 0.18f);
            if (ribMat.HasProperty("_TintColor")) ribMat.SetColor("_TintColor", ribCol);
            if (ribMat.HasProperty("_Color")) ribMat.color = ribCol;
            rr.material = ribMat;
            if (cache != null) _ = BindTextureToMaterialAsync(cache, ribMat, GetAlchemyGlowTexturePath(plus));
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (string.Equals(c.name, targetName, StringComparison.OrdinalIgnoreCase))
                    return c;
                var found = FindChildRecursive(c, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static async Task BindTextureToMaterialAsync(AssetCacheManager cache, Material mat, string relPath)
        {
            try
            {
                byte[] bytes = await cache.LoadBytesAsync(relPath);
                if (bytes == null || bytes.Length == 0 || mat == null) return;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes, false))
                    mat.mainTexture = tex;
                else
                    UnityEngine.Object.Destroy(tex);
            }
            catch { }
        }

        #endregion

        #region Elemental Skill VFX, Combat Hit Sparks, Level-Up & Berserk Aura

        public void SpawnHitSparks(Vector3 pos, bool crit)
        {
            var prof = ResolveSkillProfile("hit_spark");
            string tex = prof != null && !string.IsNullOrEmpty(prof.tex1) ? prof.tex1 : "fx/particles_v23/spark_radial.png";
            Color col = crit ? new Color(1f, 0.78f, 0.20f, 1f) : new Color(1f, 0.92f, 0.65f, 0.95f);
            SpawnBurst("HitSparks", pos, tex, true, col, crit ? 18 : 10, 3.8f, 0.32f, crit ? 0.56f : 0.40f, 0.8f);
        }

        public void SpawnSkillVfx(string skillOrGroup, Vector3 casterPos, Vector3 targetPos, bool isSelf = true)
        {
            if (HideOtherPlayersVfx && !isSelf) return;
            var p = ResolveSkillProfile(skillOrGroup);
            if (p != null && !string.IsNullOrEmpty(p.tex1))
            {
                Color c1 = ParseHex(p.c1, new Color(1f, 0.72f, 0.30f, 0.95f));
                Color c2 = ParseHex(p.c2, new Color(1f, 0.92f, 0.65f, 0.90f));
                float dur = Mathf.Clamp(p.dur, 0.38f, 1.5f);
                float sc = Mathf.Clamp(p.sc, 0.9f, 3.2f);
                string anc = p.anc ?? "target";

                if (anc == "projectile" && (targetPos - casterPos).sqrMagnitude > 2.2f)
                {
                    // Multi-layered elemental projectile flying from caster to target + ground rune at caster
                    if (!string.IsNullOrEmpty(p.ring))
                        SpawnGroundMagicCircle(casterPos, p.ring, c1, 0.75f, 0.95f, sc * 1.15f, 110f);
                    SpawnProjectile(casterPos + Vector3.up * 1.25f, targetPos + Vector3.up * 1.15f, p, 0.26f);
                    return;
                }
                if (anc == "ground" || anc == "body")
                {
                    // Run #33: 1.5x visibility boost for Buffs / Shields / Grass Walk / River Fire Force
                    float bSc = sc * 1.50f;
                    if (!string.IsNullOrEmpty(p.ring))
                        SpawnGroundMagicCircle(casterPos, p.ring, c1, dur * 1.18f, 1.05f, bSc * 1.20f, 95f);
                    SpawnBurst("BuffLayer1", casterPos + Vector3.up * 1.25f, p.tex1, p.add, c1, 14, 1.9f, dur * 0.90f, bSc * 0.56f, dur + 0.3f);
                    if (!string.IsNullOrEmpty(p.tex2))
                        SpawnBurst("BuffLayer2", casterPos + Vector3.up * 0.55f, p.tex2, p.add, c2, 18, 2.7f, dur * 0.95f, bSc * 0.38f, dur + 0.3f);
                    return;
                }
                if (anc == "weapon")
                {
                    // Run #33: 1.5x visibility boost for Elemental Imbues (River Fire / Ice / Lightning Force)
                    float iSc = sc * 1.50f;
                    if (!string.IsNullOrEmpty(p.ring))
                        SpawnGroundMagicCircle(casterPos, p.ring, c1, 0.95f, 0.95f, iSc * 0.98f, 130f);
                    SpawnBurst("ImbueBlade", casterPos + Vector3.up * 1.22f, p.tex1, p.add, c1, 14, 2.2f, dur * 0.85f, iSc * 0.52f, dur + 0.3f);
                    if (!string.IsNullOrEmpty(p.tex2))
                        SpawnBurst("ImbueSwirl", casterPos + Vector3.up * 1.25f, p.tex2, p.add, c2, 16, 2.9f, dur * 0.78f, iSc * 0.38f, dur + 0.3f);
                    return;
                }

                // Weapon / melee multi-layered slash + sparks + subtle target ring
                if (!string.IsNullOrEmpty(p.ring))
                    SpawnGroundMagicCircle(targetPos, p.ring, c1, 0.50f, 0.5f, sc * 0.82f, 140f);
                SpawnBurst("SkillSlash1", targetPos + Vector3.up * 1.15f, p.tex1, p.add, c1, 6, 1.2f, dur * 0.65f, sc * 0.95f, dur + 0.2f);
                if (!string.IsNullOrEmpty(p.tex2))
                    SpawnBurst("SkillSpark2", targetPos + Vector3.up * 1.1f, p.tex2, p.add, c2, 14, 4.4f, dur * 0.72f, sc * 0.32f, dur + 0.2f);
                return;
            }

            // Fallback (before patch v32 downloads)
            SpawnBurst("FallbackSlash", targetPos + Vector3.up * 1.1f, "fx/particles_v23/spark_radial.png", true,
                new Color(1f, 0.68f, 0.26f, 0.95f), 14, 3.8f, 0.42f, 0.75f, 0.7f);
        }

        private void SpawnProjectile(Vector3 start, Vector3 end, SkillVfxProfileDto profile, float duration)
        {
            var go = new GameObject("SkillProjectile");
            go.transform.SetParent(transform, false);
            go.transform.position = start;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.24f;
            main.startSpeed = 0.2f;
            main.startSize = Mathf.Clamp(profile.sc * 0.42f, 0.45f, 1.35f);
            Color c1 = ParseHex(profile.c1, new Color(1f, 0.55f, 0.18f, 1f));
            main.startColor = c1;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 55f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.18f;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.material = GetParticleMaterial(profile.tex1, profile.add, c1);
            ps.Play();
            _projectiles.Add(new ActiveProjectile { Go = go, Start = start, End = end, Age = 0f, Duration = duration, Profile = profile });
        }

        private void SpawnGroundMagicCircle(Vector3 pos, string texPath, Color color, float duration, float startScale, float endScale, float spinDeg)
        {
            var go = new GameObject("MagicCircle");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y + 0.10f, pos.z);
            go.transform.localScale = new Vector3(startScale, 1f, startScale);

            var mf = go.AddComponent<MeshFilter>();
            var q = new Mesh { name = "CircleQuad" };
            q.vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f) };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            q.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            q.RecalculateBounds();
            mf.sharedMesh = q;

            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var mat = new Material(_additiveShader);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", color);
            if (mat.HasProperty("_Color")) mat.color = color;
            if (!string.IsNullOrEmpty(texPath))
            {
                if (_texCache.TryGetValue(texPath, out var tex) && tex != null) mat.mainTexture = tex;
                else _ = AssignTextureAsync(mat, texPath);
            }
            mr.sharedMaterial = mat;
            _groundCircles.Add(new ActiveCircle { Go = go, Mat = mat, BaseColor = color, Age = 0f, Duration = duration, StartScale = startScale, EndScale = endScale, SpinDeg = spinDeg });
        }

        public void SpawnLevelUpAura(Vector3 pos)
        {
            var p = ResolveSkillProfile("levelup");
            SpawnGroundMagicCircle(pos, p != null ? p.ring : "vfx/sro_particles/rune_01ring.png", new Color(1f, 0.88f, 0.30f, 1f), 1.6f, 0.9f, 3.6f, 80f);
            SpawnBurst("LevelUpSparks", pos + Vector3.up * 0.4f, p != null ? p.tex1 : "fx/textures/eu_firework.png", true,
                new Color(1f, 0.92f, 0.48f, 1f), 26, 4.8f, 1.15f, 0.72f, 1.4f);
        }

        public void SpawnAuraRing(Vector3 pos, Color color, float duration, bool isSelf = true)
        {
            if (HideOtherPlayersVfx && !isSelf) return;
            var p = ResolveSkillProfile("force_buff");
            SpawnGroundMagicCircle(pos, p != null ? p.ring : "vfx/sro_particles/rune_01ring.png", color, duration * 1.20f, 1.05f, 3.45f, 95f);
            SpawnBurst("AuraRise", pos + Vector3.up * 0.30f, p != null ? p.tex2 : "fx/particles_v23/soft_glow_radial.png", true,
                color, 22, 3.1f, duration * 0.90f, 0.60f, duration + 0.4f);
        }

        public void SetBerserkAura(Transform target, bool active)
        {
            _zerkTarget = target;
            if (!active)
            {
                if (_zerkAura != null) _zerkAura.SetActive(false);
                return;
            }
            if (_zerkAura == null)
            {
                _zerkAura = new GameObject("[BerserkAura]");
                _zerkAura.transform.SetParent(transform, false);
                var ps = _zerkAura.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
                main.startColor = new Color(1f, 0.26f, 0.12f, 0.92f);
                main.maxParticles = 32;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission;
                emission.rateOverTime = 26f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.65f;
                var psr = _zerkAura.GetComponent<ParticleSystemRenderer>();
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
                psr.material = GetParticleMaterial("fx/particles_v23/flame_wisp_soft.png", true, new Color(1f, 0.42f, 0.14f, 0.88f));
            }
            _zerkAura.SetActive(true);
            if (_zerkTarget != null) _zerkAura.transform.position = _zerkTarget.position + Vector3.up * 0.9f;
        }

        private void SpawnBurst(string name, Vector3 pos, string texPath, bool additive, Color col,
            int count, float speed, float life, float size, float destroyAfter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size);
            main.startColor = col;
            main.maxParticles = count;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
                new[] { new GradientAlphaKey(col.a, 0f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.material = GetParticleMaterial(texPath, additive, col);

            ps.Play();
            Destroy(go, Mathf.Max(0.4f, destroyAfter));
        }

        /// <summary>
        /// Iconic vertical Silkroad Seal of Star / Moon / Sun (SOX) ground drop light pillar.
        /// Uses ONLY Mobile/Particles/Additive (zero Standard shaders).
        /// </summary>
        public void SpawnSoxDropPillar(Vector3 worldPos)
        {
            var root = new GameObject("SoxDropPillar");
            root.transform.SetParent(transform, false);
            root.transform.position = worldPos;

            Shader add = _additiveShader != null ? _additiveShader : Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default");
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "SoxBeam";
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            beam.transform.localScale = new Vector3(0.42f, 5.5f, 0.42f);
            var col = beam.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var br = beam.GetComponent<Renderer>();
            br.shadowCastingMode = ShadowCastingMode.Off;
            br.receiveShadows = false;
            var mat = new Material(add);
            Color gold = new Color(1f, 0.84f, 0.24f, 0.42f);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", gold);
            if (mat.HasProperty("_Color")) mat.color = gold;
            br.material = mat;

            SpawnAuraRing(worldPos + Vector3.up * 0.12f, new Color(1f, 0.88f, 0.28f, 0.95f), 2.5f);
            SpawnBurst("SoxSparks", worldPos + Vector3.up * 0.6f, "fx/particles_v23/soft_glow_radial.png", true,
                new Color(1f, 0.88f, 0.30f, 0.95f), 22, 2.2f, 1.4f, 0.32f, 2.2f);
            Destroy(root, 12f);
        }

        #endregion
    }
}
