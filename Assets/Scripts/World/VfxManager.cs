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
        public float lockSec;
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

    [Serializable]
    public class SkillAnimMapEntryDto
    {
        public string g;   // groupId
        public string r;   // role
        public string c;   // verified clip name inside base.glb
        public string t;   // verified particles_full/textures/*.png
        public float[] col;
        public string a;   // archetype: SlashArc|LightningBolt|FirePillar|IceShards|ShieldDome|WindRibbon|HitBurst
        public string hx;  // colorHex (#RRGGBB)
        public float d;    // cast/swing animation lock duration (0.55..1.15s)
    }

    [Serializable]
    public class SkillAnimMapDto
    {
        public int version;
        public int totalSkillIds;
        public int totalGroups;
        public string[] verifiedClips;
        public string[] archetypes;
        public SkillAnimMapEntryDto[] groups;
    }

    /// <summary>
    /// Run #41 Authentic Silkroad VFX Engine — 7 distinct multi-layered 3D archetypes
    /// (SlashArc, LightningBolt, FirePillar, IceShards, ShieldDome, WindRibbon, HitBurst).
    /// Zero flat white floor ring placeholders. Zero new shaders: strictly uses
    /// Mobile/Particles/Additive, Mobile/Particles/Alpha Blended, Unlit/Texture, Unlit/Color.
    /// Every texture path is verified directly in vsro_full_particles_v40.zip (particles_full/textures/).
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        // Verified texture constants (checked directly inside extracted_pk2/Particles/textures/)
        private const string TexSlashArc = "particles_full/textures/gumgisangin.png";
        private const string TexBladeWave = "particles_full/textures/blade02.png";
        private const string TexSpark = "particles_full/textures/01sparkles.png";
        private const string TexLightningBolt = "particles_full/textures/chain_lightning_b.png";
        private const string TexLightningArc = "particles_full/textures/etc_mirage_lightning.png";
        private const string TexLightningYellow = "particles_full/textures/etc_mirage_lightning-y.png";
        private const string TexFireColumn = "particles_full/textures/fire.png";
        private const string TexFireEmber = "particles_full/textures/fire2.png";
        private const string TexFireMirage = "particles_full/textures/etc_mirage_fire.png";
        private const string TexFirework = "particles_full/textures/eu_firework.png";
        private const string TexIceSpike = "particles_full/textures/ice-one.png";
        private const string TexIceShard = "particles_full/textures/ice-piece.png";
        private const string TexIceSmoke = "particles_full/textures/ice-smoke.png";
        private const string TexShieldDome = "particles_full/textures/shield_sphere.png";
        private const string TexShieldRune = "particles_full/textures/shield-001.png";
        private const string TexWindCyan = "particles_full/textures/cho-wind-02-sb.png";
        private const string TexWindBlue = "particles_full/textures/cho-wind-02-b.png";
        private const string TexHitFlash = "particles_full/textures/circle_hit.png";
        private const string TexHitStreak = "particles_full/textures/white_line01.png";
        private const string TexSkyDay = "env_map/skybox/cloud1.png";
        private const string TexSkyFallback = "env/sro_sky_day.png";
        private const string TexCloudRing = "sky/cloud1.png";
        private const string TexSunHalo = "sky/lens1.png";

        private AssetCacheManager _cache;
        private readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SkillVfxProfileDto> _vfxProfiles = new Dictionary<string, SkillVfxProfileDto>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SkillAnimMapEntryDto> _skillAnimMap = new Dictionary<string, SkillAnimMapEntryDto>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _verifiedClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _manifestLoadStarted;
        private Shader _additiveShader;
        private Shader _alphaShader;
        private Shader _unlitTexShader;

        private GameObject _skyDome;
        private Material _skyDomeTexMat;
        private Transform _cloudLayer;
        private GameObject _zerkAura;
        private Transform _zerkTarget;
        private Camera _followCam;
        public bool HideOtherPlayersVfx { get; set; }
        public bool LowParticles { get; set; }

        private struct ActiveFxMesh
        {
            public GameObject Go;
            public Material Mat;
            public Color BaseColor;
            public float Age;
            public float Duration;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Vector3 SpinDegPerSec;
            public Vector3 MoveVel;
            public float FadeInFrac;
            public bool DestroyMat;
        }
        private readonly List<ActiveFxMesh> _activeMeshes = new List<ActiveFxMesh>();

        private struct ActiveProjectile
        {
            public GameObject Go;
            public Vector3 Start;
            public Vector3 End;
            public float Age;
            public float Duration;
            public string Archetype;
            public Color Color;
        }
        private readonly List<ActiveProjectile> _projectiles = new List<ActiveProjectile>();

        private Mesh _arcMesh;
        private Mesh _crossedBeamMesh;
        private Mesh _domeMesh;
        private Mesh _spikeMesh;
        private Mesh _spiralRibbonMesh;
        private Mesh _unitQuadMesh;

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
            _ = EnsureVfxManifestLoadedAsync();
        }

        public async Task EnsureVfxManifestLoadedAsync(bool forceReload = false)
        {
            if (_cache == null || (_manifestLoadStarted && !forceReload && _skillAnimMap.Count > 0)) return;
            _manifestLoadStarted = true;
            try
            {
                var animMap = await _cache.LoadJsonAsync<SkillAnimMapDto>("data/skill_vfx_anim_map.json");
                if (animMap?.groups != null)
                {
                    _skillAnimMap.Clear();
                    for (int i = 0; i < animMap.groups.Length; i++)
                    {
                        var g = animMap.groups[i];
                        if (g != null && !string.IsNullOrEmpty(g.g))
                            _skillAnimMap[g.g] = g;
                    }
                    if (animMap.verifiedClips != null)
                        for (int i = 0; i < animMap.verifiedClips.Length; i++)
                            if (!string.IsNullOrEmpty(animMap.verifiedClips[i])) _verifiedClips.Add(animMap.verifiedClips[i]);
                }

                var man = await _cache.LoadJsonAsync<SkillVfxManifestDto>("data/skill_vfx_manifest.json");
                if (man?.entries != null)
                {
                    for (int i = 0; i < man.entries.Length; i++)
                    {
                        var e = man.entries[i];
                        if (e != null && !string.IsNullOrEmpty(e.k))
                            _vfxProfiles[e.k] = e;
                    }
                }
                if (_skyDomeTexMat != null)
                    await ApplySkyTextureAsync();
            }
            catch { }
        }

        private async Task ApplySkyTextureAsync()
        {
            if (_skyDomeTexMat == null || _cache == null) return;
            // Run #45 (41208.mp4): Keep authentic Silkroad azure daytime gradient on the sphere (#3B74B8 -> #87B8E0 -> #D6E6F2)
            // and blend the real Map.pk2 cloud texture on CloudLayer with balanced contrast so horizon never blows out white!
            _skyDomeTexMat.mainTexture = GetAzureSkyGradientTexture();
        }

        private static Texture2D _azureSkyTex;
        private static Texture2D GetAzureSkyGradientTexture()
        {
            if (_azureSkyTex != null) return _azureSkyTex;
            const int w = 16, h = 256;
            _azureSkyTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color zenith = new Color(0.231f, 0.455f, 0.722f, 1f);  // #3B74B8
            Color midSky = new Color(0.529f, 0.722f, 0.878f, 1f);  // #87B8E0
            Color horizon = new Color(0.839f, 0.902f, 0.949f, 1f); // #D6E6F2
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                // Sphere UV: v=0.5 is horizon, v=1.0 is zenith
                float t = Mathf.Clamp01((v - 0.44f) / 0.52f);
                Color col = t < 0.52f
                    ? Color.Lerp(horizon, midSky, t / 0.52f)
                    : Color.Lerp(midSky, zenith, (t - 0.52f) / 0.48f);
                for (int x = 0; x < w; x++) px[y * w + x] = col;
            }
            _azureSkyTex.SetPixels(px);
            _azureSkyTex.Apply(false, false);
            return _azureSkyTex;
        }

        private bool TryLookupSkillAnimMap(string skillOrGroup, out SkillAnimMapEntryDto entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(skillOrGroup) || _skillAnimMap.Count == 0) return false;
            string raw = skillOrGroup.Trim();
            if (_skillAnimMap.TryGetValue(raw, out entry)) return true;
            int idx = raw.LastIndexOf('_');
            if (idx > 0 && idx < raw.Length - 1)
            {
                bool allDigits = true;
                for (int i = idx + 1; i < raw.Length; i++)
                    if (!char.IsDigit(raw[i])) { allDigits = false; break; }
                if (allDigits && _skillAnimMap.TryGetValue(raw.Substring(0, idx), out entry))
                    return true;
            }
            return false;
        }

        public bool TryGetSkillAnimProfile(string skillOrGroup, out string clip1, out string clip2, out float lockSec)
        {
            if (TryLookupSkillAnimMap(skillOrGroup, out var exact) && !string.IsNullOrEmpty(exact.c))
            {
                clip1 = exact.c;
                clip2 = exact.r == "shield" ? "block" : (exact.r == "buff" ? "ready" : (exact.a == "LightningBolt" ? "wakeup" : "attack03"));
                lockSec = Mathf.Clamp(exact.d > 0.1f ? exact.d : 0.78f, 0.55f, 1.15f);
                return true;
            }
            // Distinct category fallback mapped to real verified clips in CH/EU base.glb
            string s = (skillOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("thunder") || s.Contains("storm") || s.Contains("chundung")) { clip1 = "wakeup"; clip2 = "attack04"; lockSec = 0.88f; return true; }
            if (s.Contains("shield") || s.Contains("wall") || s.Contains("bingbyeok")) { clip1 = "block"; clip2 = "ready"; lockSec = 0.70f; return true; }
            if (s.Contains("chain") || s.Contains("heaven")) { clip1 = "skill_chain"; clip2 = "attack03"; lockSec = 0.90f; return true; }
            if (s.Contains("geomgi") || s.Contains("evil") || s.Contains("cut")) { clip1 = "attack03"; clip2 = "cut"; lockSec = 0.80f; return true; }
            if (s.Contains("grass") || s.Contains("gyeonggong") || s.Contains("speed")) { clip1 = "idle_alt"; clip2 = "ready"; lockSec = 0.65f; return true; }
            if (s.Contains("fire")) { clip1 = "skill_smash"; clip2 = "attack03"; lockSec = 0.84f; return true; }
            if (s.Contains("cold") || s.Contains("ice")) { clip1 = "attack02"; clip2 = "attack04"; lockSec = 0.80f; return true; }
            if (s.Contains("spear") || s.Contains("heuksal")) { clip1 = "attack02_spear"; clip2 = "attack03_spear"; lockSec = 0.84f; return true; }
            if (s.Contains("bow") || s.Contains("pacheon")) { clip1 = "attack01_bow"; clip2 = "ready_bow"; lockSec = 0.72f; return true; }
            if (s.Contains("heal") || s.Contains("cure")) { clip1 = "sit_stand"; clip2 = "ready"; lockSec = 0.72f; return true; }
            clip1 = "skill_smash"; clip2 = "attack02"; lockSec = 0.78f;
            return true;
        }

        private void ResolveArchetype(string skillOrGroup, out string archetype, out Color tint)
        {
            if (TryLookupSkillAnimMap(skillOrGroup, out var exact) && !string.IsNullOrEmpty(exact.a))
            {
                archetype = exact.a;
                if (!string.IsNullOrEmpty(exact.hx) && ColorUtility.TryParseHtmlString(exact.hx, out Color pc))
                    tint = pc;
                else if (exact.col != null && exact.col.Length >= 3)
                    tint = new Color(exact.col[0], exact.col[1], exact.col[2], 1f);
                else
                    tint = DefaultArchetypeColor(archetype);
                return;
            }
            string s = (skillOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("thunder") || s.Contains("lightning") || s.Contains("volt") || s.Contains("chundung")) archetype = "LightningBolt";
            else if (s.Contains("fire") && !s.Contains("wall")) archetype = "FirePillar";
            else if (s.Contains("cold") || s.Contains("ice") || s.Contains("frost")) archetype = s.Contains("wall") || s.Contains("bingbyeok") || s.Contains("shield") ? "ShieldDome" : "IceShards";
            else if (s.Contains("shield") || s.Contains("wall") || s.Contains("guard") || s.Contains("protect")) archetype = "ShieldDome";
            else if (s.Contains("grass") || s.Contains("wind") || s.Contains("speed") || s.Contains("gyeonggong") || s.Contains("heal") || s.Contains("cure")) archetype = "WindRibbon";
            else if (s.Contains("smash") || s.Contains("pierce") || s.Contains("bow") || s.Contains("stun")) archetype = "HitBurst";
            else archetype = "SlashArc";
            tint = DefaultArchetypeColor(archetype);
        }

        private static Color DefaultArchetypeColor(string arch)
        {
            switch (arch)
            {
                case "LightningBolt": return new Color(0.50f, 0.84f, 1.00f, 1f);
                case "FirePillar": return new Color(1.00f, 0.36f, 0.12f, 1f);
                case "IceShards": return new Color(0.32f, 0.82f, 1.00f, 1f);
                case "ShieldDome": return new Color(1.00f, 0.84f, 0.38f, 1f);
                case "WindRibbon": return new Color(0.34f, 1.00f, 0.72f, 1f);
                case "HitBurst": return new Color(1.00f, 0.78f, 0.34f, 1f);
                default: return new Color(1.00f, 0.76f, 0.32f, 1f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_skyDome != null && _followCam != null)
            {
                _skyDome.transform.position = _followCam.transform.position;
                if (_cloudLayer != null) _cloudLayer.Rotate(0f, 0.8f * dt, 0f, Space.Self);
            }
            if (_zerkAura != null && _zerkAura.activeSelf && _zerkTarget != null)
                _zerkAura.transform.position = _zerkTarget.position + Vector3.up * 0.9f;

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var pr = _projectiles[i];
                pr.Age += dt;
                float t = Mathf.Clamp01(pr.Age / Mathf.Max(0.05f, pr.Duration));
                if (pr.Go != null)
                    pr.Go.transform.position = Vector3.Lerp(pr.Start, pr.End, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.45f);
                if (t >= 1f)
                {
                    if (pr.Go != null) Destroy(pr.Go);
                    TriggerArchetypeAt(pr.Archetype, pr.End, pr.End, pr.Color);
                    _projectiles.RemoveAt(i);
                }
                else _projectiles[i] = pr;
            }

            for (int i = _activeMeshes.Count - 1; i >= 0; i--)
            {
                var am = _activeMeshes[i];
                am.Age += dt;
                float t = Mathf.Clamp01(am.Age / Mathf.Max(0.05f, am.Duration));
                if (am.Go != null)
                {
                    am.Go.transform.localScale = Vector3.Lerp(am.StartScale, am.EndScale, t);
                    am.Go.transform.position += am.MoveVel * dt;
                    if (am.SpinDegPerSec.sqrMagnitude > 0.01f)
                        am.Go.transform.Rotate(am.SpinDegPerSec * dt, Space.Self);
                }
                if (am.Mat != null)
                {
                    float fi = Mathf.Max(0.05f, am.FadeInFrac);
                    float a = am.BaseColor.a * (t < fi ? (t / fi) : Mathf.Clamp01(1f - (t - fi) / Mathf.Max(0.05f, 1f - fi)));
                    Color c = new Color(am.BaseColor.r, am.BaseColor.g, am.BaseColor.b, a);
                    if (am.Mat.HasProperty("_TintColor")) am.Mat.SetColor("_TintColor", c);
                    if (am.Mat.HasProperty("_Color")) am.Mat.color = c;
                }
                if (t >= 1f)
                {
                    if (am.Go != null) Destroy(am.Go);
                    if (am.DestroyMat && am.Mat != null) Destroy(am.Mat);
                    _activeMeshes.RemoveAt(i);
                }
                else _activeMeshes[i] = am;
            }
        }

        public async Task<Texture2D> LoadTextureAsync(string relPath)
        {
            if (_cache == null || string.IsNullOrEmpty(relPath)) return null;
            if (_texCache.TryGetValue(relPath, out var existing) && existing != null) return existing;
            byte[] bytes = await _cache.LoadBytesAsync(relPath);
            if (bytes == null || bytes.Length == 0) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (!tex.LoadImage(bytes, false)) { Destroy(tex); return null; }
            _texCache[relPath] = tex;
            return tex;
        }

        public Material GetParticleMaterial(string texRelPath, bool additive, Color tint)
        {
            string key = $"{texRelPath}|{additive}|{ColorUtility.ToHtmlStringRGBA(tint)}";
            if (_matCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var mat = CreateFxMaterial(texRelPath, additive, tint);
            _matCache[key] = mat;
            return mat;
        }

        private Material CreateFxMaterial(string texRelPath, bool additive, Color tint)
        {
            Shader sh = additive ? _additiveShader : _alphaShader;
            var mat = new Material(sh);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", tint);
            if (mat.HasProperty("_Color")) mat.color = tint;
            if (!string.IsNullOrEmpty(texRelPath))
            {
                if (_texCache.TryGetValue(texRelPath, out var tex) && tex != null) mat.mainTexture = tex;
                else _ = AssignTextureAsync(mat, texRelPath);
            }
            return mat;
        }

        private async Task AssignTextureAsync(Material mat, string relPath)
        {
            var tex = await LoadTextureAsync(relPath);
            if (tex != null && mat != null) mat.mainTexture = tex;
        }

        #region Atmospheric Silkroad Sky Dome

        public void EnsureSilkroadSkyDome(Camera cam)
        {
            _followCam = cam;
            if (_skyDome != null) return;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.369f, 0.494f, 0.639f, 1f); // #5E7EA3 crisp Silkroad sky (zero white flash)
            }

            _skyDome = new GameObject("[SilkroadSkyDome]");
            _skyDome.transform.SetParent(transform, false);

            var gradGo = new GameObject("SkyGradient");
            gradGo.transform.SetParent(_skyDome.transform, false);
            gradGo.AddComponent<MeshFilter>().sharedMesh = BuildInvertedSkySphere(220f, 24, 14);
            var mr = gradGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            _skyDomeTexMat = new Material(_unlitTexShader) { mainTexture = GetAzureSkyGradientTexture() };
            mr.material = _skyDomeTexMat;
            _ = ApplySkyTextureAsync();

            var cloudGo = new GameObject("CloudLayer");
            cloudGo.transform.SetParent(_skyDome.transform, false);
            cloudGo.transform.localPosition = new Vector3(0f, 48f, 0f);
            cloudGo.AddComponent<MeshFilter>().sharedMesh = BuildInvertedCloudCap(185f, 16);
            var cmr = cloudGo.AddComponent<MeshRenderer>();
            cmr.shadowCastingMode = ShadowCastingMode.Off; cmr.receiveShadows = false;
            cmr.material = GetParticleMaterial(TexSkyDay, false, new Color(0.95f, 0.96f, 0.98f, 0.28f));
            _cloudLayer = cloudGo.transform;

            var sunGo = new GameObject("SunHalo");
            sunGo.transform.SetParent(_skyDome.transform, false);
            Vector3 sunDir = Quaternion.Euler(46f, -38f, 0f) * Vector3.back;
            sunGo.transform.localPosition = sunDir.normalized * 195f;
            sunGo.transform.LookAt(Vector3.zero);
            sunGo.AddComponent<MeshFilter>().sharedMesh = GetUnitQuadMesh();
            sunGo.transform.localScale = new Vector3(54f, 54f, 1f);
            var smr = sunGo.AddComponent<MeshRenderer>();
            smr.shadowCastingMode = ShadowCastingMode.Off; smr.receiveShadows = false;
            smr.material = GetParticleMaterial(TexSunHalo, true, new Color(1f, 0.90f, 0.65f, 0.75f));
        }

        private static Mesh BuildInvertedSkySphere(float radius, int lonSeg, int latSeg)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int y = 0; y <= latSeg; y++)
            {
                float v = (float)y / latSeg;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                for (int x = 0; x <= lonSeg; x++)
                {
                    float u = (float)x / lonSeg;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * cp * radius, sp * radius, Mathf.Sin(theta) * cp * radius));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = lonSeg + 1;
            for (int y = 0; y < latSeg; y++)
                for (int x = 0; x < lonSeg; x++)
                {
                    int i0 = y * stride + x, i1 = i0 + 1, i2 = i0 + stride, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            var m = new Mesh { name = "SkyDome" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildInvertedCloudCap(float radius, int segs)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -16f, Mathf.Sin(a) * radius));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                if (i > 0) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
            }
            var m = new Mesh { name = "CloudCap" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateBounds();
            return m;
        }

        #endregion

        #region Procedural 3D VFX Mesh Builders (Cached)

        private Mesh GetUnitQuadMesh()
        {
            if (_unitQuadMesh != null) return _unitQuadMesh;
            var m = new Mesh { name = "VfxQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            _unitQuadMesh = m;
            return m;
        }

        private Mesh GetCrossedBeamMesh()
        {
            if (_crossedBeamMesh != null) return _crossedBeamMesh;
            var m = new Mesh { name = "VfxCrossedBeam" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f),
                new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 1f, -0.5f), new Vector3(0f, 1f, 0.5f)
            };
            m.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1)
            };
            // Double-sided so visible from all camera angles
            m.triangles = new[]
            {
                0,2,1, 1,2,3,  0,1,2, 1,3,2,
                4,6,5, 5,6,7,  4,5,6, 5,7,6
            };
            m.RecalculateBounds();
            _crossedBeamMesh = m;
            return m;
        }

        private Mesh GetArcRibbonMesh()
        {
            if (_arcMesh != null) return _arcMesh;
            const int segs = 14;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 12];
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float ang = Mathf.Lerp(-72f, 72f, t) * Mathf.Deg2Rad;
                float rIn = 1.05f, rOut = 2.35f;
                verts[i * 2] = new Vector3(Mathf.Sin(ang) * rIn, 0f, Mathf.Cos(ang) * rIn);
                verts[i * 2 + 1] = new Vector3(Mathf.Sin(ang) * rOut, 0.16f, Mathf.Cos(ang) * rOut);
                uvs[i * 2] = new Vector2(t, 0f);
                uvs[i * 2 + 1] = new Vector2(t, 1f);
                if (i < segs)
                {
                    int b = i * 2, k = i * 12;
                    tris[k] = b; tris[k+1] = b+1; tris[k+2] = b+2;
                    tris[k+3] = b+1; tris[k+4] = b+3; tris[k+5] = b+2;
                    tris[k+6] = b; tris[k+7] = b+2; tris[k+8] = b+1;
                    tris[k+9] = b+1; tris[k+10] = b+2; tris[k+11] = b+3;
                }
            }
            var m = new Mesh { name = "VfxSlashArc" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris; m.RecalculateBounds();
            _arcMesh = m;
            return m;
        }

        private Mesh GetHemisphereDomeMesh()
        {
            if (_domeMesh != null) return _domeMesh;
            const int lon = 18, lat = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float v = (float)y / lat;
                float phi = v * Mathf.PI * 0.56f;
                float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                for (int x = 0; x <= lon; x++)
                {
                    float u = (float)x / lon;
                    float th = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(th) * cp, sp * 1.65f, Mathf.Sin(th) * cp));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int st = lon + 1;
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int i0 = y * st + x, i1 = i0 + 1, i2 = i0 + st, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            var m = new Mesh { name = "VfxShieldDome" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateBounds();
            _domeMesh = m;
            return m;
        }

        private Mesh GetSpikeMesh()
        {
            if (_spikeMesh != null) return _spikeMesh;
            var m = new Mesh { name = "VfxIceSpike" };
            m.vertices = new[]
            {
                new Vector3(0f, 1.9f, 0f),
                new Vector3(-0.24f, 0f, -0.24f),
                new Vector3(0.24f, 0f, -0.24f),
                new Vector3(0.24f, 0f, 0.24f),
                new Vector3(-0.24f, 0f, 0.24f)
            };
            m.uv = new[] { new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            m.triangles = new[] { 0,1,2, 0,2,3, 0,3,4, 0,4,1 };
            m.RecalculateBounds();
            _spikeMesh = m;
            return m;
        }

        private Mesh GetSpiralRibbonMesh()
        {
            if (_spiralRibbonMesh != null) return _spiralRibbonMesh;
            const int segs = 28;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 12];
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float a = t * Mathf.PI * 3.0f;
                float r = Mathf.Lerp(0.85f, 1.25f, t);
                float y = t * 1.9f;
                verts[i * 2] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                verts[i * 2 + 1] = new Vector3(Mathf.Cos(a) * r, y + 0.36f, Mathf.Sin(a) * r);
                uvs[i * 2] = new Vector2(t * 2f, 0f);
                uvs[i * 2 + 1] = new Vector2(t * 2f, 1f);
                if (i < segs)
                {
                    int b = i * 2, k = i * 12;
                    tris[k] = b; tris[k+1] = b+1; tris[k+2] = b+2;
                    tris[k+3] = b+1; tris[k+4] = b+3; tris[k+5] = b+2;
                    tris[k+6] = b; tris[k+7] = b+2; tris[k+8] = b+1;
                    tris[k+9] = b+1; tris[k+10] = b+2; tris[k+11] = b+3;
                }
            }
            var m = new Mesh { name = "VfxWindRibbon" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris; m.RecalculateBounds();
            _spiralRibbonMesh = m;
            return m;
        }

        private GameObject SpawnFxMesh(string name, Mesh mesh, Vector3 pos, Quaternion rot, string texPath,
            bool additive, Color col, float duration, Vector3 startScale, Vector3 endScale,
            Vector3 spinDegPerSec, Vector3 moveVel, float fadeInFrac = 0.14f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = startScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var mat = CreateFxMaterial(texPath, additive, col);
            mr.sharedMaterial = mat;
            _activeMeshes.Add(new ActiveFxMesh
            {
                Go = go,
                Mat = mat,
                BaseColor = col,
                Age = 0f,
                Duration = duration,
                StartScale = startScale,
                EndScale = endScale,
                SpinDegPerSec = spinDegPerSec,
                MoveVel = moveVel,
                FadeInFrac = fadeInFrac,
                DestroyMat = true
            });
            return go;
        }

        #endregion

        #region 7 Authentic Silkroad VFX Archetypes (ZERO Flat White Floor Rings!)

        public void SpawnSkillVfx(string skillOrGroup, Vector3 casterPos, Vector3 targetPos, bool isSelf = true)
        {
            PlaySkillVfx(skillOrGroup, casterPos, targetPos, isSelf);
        }

        public void PlaySkillVfx(string skillId, Vector3 casterPos, Vector3 targetPos, bool isSelf = true)
        {
            if (HideOtherPlayersVfx && !isSelf) return;
            ResolveArchetype(skillId, out string archetype, out Color tint);

            float distSq = (targetPos - casterPos).sqrMagnitude;
            if ((archetype == "LightningBolt" || archetype == "FirePillar" || archetype == "IceShards") && distSq > 9f)
            {
                SpawnProjectile(casterPos + Vector3.up * 1.25f, targetPos + Vector3.up * 1.0f, archetype, tint, 0.22f);
                return;
            }
            TriggerArchetypeAt(archetype, casterPos, targetPos, tint);
        }

        private void TriggerArchetypeAt(string archetype, Vector3 casterPos, Vector3 targetPos, Color tint)
        {
            Vector3 fwd = targetPos - casterPos;
            fwd.y = 0f;
            Quaternion lookRot = fwd.sqrMagnitude > 0.04f ? Quaternion.LookRotation(fwd.normalized) : Quaternion.identity;

            switch (archetype)
            {
                case "SlashArc":
                    SpawnFxMesh("Vfx_SlashArc1", GetArcRibbonMesh(), casterPos + Vector3.up * 1.15f,
                        lookRot * Quaternion.Euler(14f, 0f, -18f), TexSlashArc, true, new Color(tint.r, tint.g, tint.b, 0.94f),
                        0.36f, new Vector3(0.62f, 0.62f, 0.62f), new Vector3(1.28f, 1.12f, 1.28f), new Vector3(0f, 360f, 0f), Vector3.zero, 0.12f);
                    SpawnFxMesh("Vfx_SlashArc2", GetArcRibbonMesh(), casterPos + Vector3.up * 1.32f,
                        lookRot * Quaternion.Euler(-16f, -35f, 20f), TexBladeWave, true, new Color(1f, 0.90f, 0.60f, 0.84f),
                        0.30f, new Vector3(0.50f, 0.52f, 0.50f), new Vector3(1.12f, 1.02f, 1.12f), new Vector3(0f, -420f, 0f), Vector3.zero, 0.10f);
                    SpawnBurst("SlashSparks", targetPos + Vector3.up * 1.1f, TexSpark, true, tint, 12, 4.2f, 0.34f, 0.42f, 0.65f);
                    break;

                case "LightningBolt":
                    // Run #42: Narrow jagged electric cyan-blue bolt (0.22m-0.40m core, NEVER a giant white wall!)
                    SpawnFxMesh("Vfx_BoltMain", GetCrossedBeamMesh(), targetPos, Quaternion.Euler(0f, 22f, 0f),
                        TexLightningBolt, true, new Color(0.22f, 0.71f, 1.00f, 0.96f), 0.38f,
                        new Vector3(0.22f, 11.5f, 0.22f), new Vector3(0.40f, 11.5f, 0.40f), new Vector3(0f, 210f, 0f), Vector3.zero, 0.06f);
                    SpawnFxMesh("Vfx_BoltArc", GetCrossedBeamMesh(), targetPos, Quaternion.Euler(0f, 67f, 0f),
                        TexLightningArc, true, new Color(0.22f, 0.71f, 1.00f, 0.88f), 0.32f,
                        new Vector3(0.18f, 9.0f, 0.18f), new Vector3(0.34f, 9.0f, 0.34f), new Vector3(0f, -260f, 0f), Vector3.zero, 0.08f);
                    SpawnBurst("BoltSparks", targetPos + Vector3.up * 0.45f, TexLightningArc, true, new Color(0.22f, 0.71f, 1.00f, 0.96f), 16, 4.8f, 0.40f, 0.44f, 0.75f);
                    break;

                case "FirePillar":
                    // Deep orange-red rising fiery column
                    SpawnFxMesh("Vfx_FireCol", GetCrossedBeamMesh(), targetPos, Quaternion.identity,
                        TexFireColumn, true, new Color(1.00f, 0.26f, 0.06f, 0.92f), 0.64f,
                        new Vector3(0.85f, 1.2f, 0.85f), new Vector3(1.55f, 5.8f, 1.55f), new Vector3(0f, 220f, 0f), new Vector3(0f, 0.8f, 0f), 0.12f);
                    SpawnFxMesh("Vfx_FireCore", GetCrossedBeamMesh(), targetPos, Quaternion.Euler(0f, 45f, 0f),
                        TexFireMirage, true, new Color(1.00f, 0.46f, 0.10f, 0.84f), 0.50f,
                        new Vector3(0.55f, 0.8f, 0.55f), new Vector3(1.15f, 4.4f, 1.15f), new Vector3(0f, -280f, 0f), new Vector3(0f, 1.2f, 0f), 0.10f);
                    SpawnBurst("FireEmbers", targetPos + Vector3.up * 0.6f, TexFireEmber, true, new Color(1f, 0.34f, 0.08f, 0.94f), 18, 3.8f, 0.68f, 0.48f, 1.0f);
                    break;

                case "IceShards":
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Vector3 off = new Vector3(Mathf.Cos(a) * 0.75f, 0f, Mathf.Sin(a) * 0.75f);
                        Quaternion tilt = Quaternion.Euler(Mathf.Sin(a) * 24f, i * 60f, -Mathf.Cos(a) * 24f);
                        SpawnFxMesh($"Vfx_IceSpike_{i}", GetSpikeMesh(), targetPos + off, tilt,
                            TexIceSpike, true, new Color(0.24f, 0.84f, 1f, 0.90f), 0.68f,
                            new Vector3(0.52f, 0.14f, 0.52f), new Vector3(0.95f, 1.45f, 0.95f), Vector3.zero, Vector3.zero, 0.12f);
                    }
                    SpawnBurst("IceMist", targetPos + Vector3.up * 0.7f, TexIceSmoke, false, new Color(0.42f, 0.88f, 1f, 0.56f), 14, 2.5f, 0.78f, 0.88f, 1.1f);
                    SpawnBurst("IceCrystals", targetPos + Vector3.up * 0.9f, TexIceShard, true, new Color(0.32f, 0.86f, 1f, 0.94f), 12, 4.2f, 0.52f, 0.38f, 0.85f);
                    break;

                case "ShieldDome":
                    // Translucent 3D curved dome (alpha 0.36, range 0.32-0.42) hugging the character body
                    SpawnFxMesh("Vfx_ShieldDome", GetHemisphereDomeMesh(), casterPos + Vector3.up * 0.1f, Quaternion.identity,
                        TexShieldDome, false, new Color(tint.r, tint.g, tint.b, 0.36f), 0.98f,
                        new Vector3(0.92f, 0.92f, 0.92f), new Vector3(1.42f, 1.38f, 1.42f), new Vector3(0f, 95f, 0f), Vector3.zero, 0.18f);
                    SpawnFxMesh("Vfx_ShieldRune", GetCrossedBeamMesh(), casterPos + Vector3.up * 0.25f, Quaternion.identity,
                        TexShieldRune, true, new Color(tint.r, tint.g, tint.b, 0.38f), 0.82f,
                        new Vector3(1.25f, 1.6f, 1.25f), new Vector3(1.75f, 2.1f, 1.75f), new Vector3(0f, -150f, 0f), Vector3.zero, 0.16f);
                    SpawnBurst("ShieldSparks", casterPos + Vector3.up * 1.1f, TexSpark, true, tint, 10, 2.0f, 0.58f, 0.30f, 0.9f);
                    break;

                case "WindRibbon":
                    SpawnFxMesh("Vfx_WindRibbon1", GetSpiralRibbonMesh(), casterPos + Vector3.up * 0.1f, Quaternion.identity,
                        TexWindCyan, true, new Color(tint.r, tint.g, tint.b, 0.90f), 0.92f,
                        new Vector3(0.82f, 0.75f, 0.82f), new Vector3(1.42f, 1.25f, 1.42f), new Vector3(0f, 340f, 0f), new Vector3(0f, 0.45f, 0f), 0.14f);
                    SpawnFxMesh("Vfx_WindRibbon2", GetSpiralRibbonMesh(), casterPos + Vector3.up * 0.2f, Quaternion.Euler(0f, 180f, 0f),
                        TexWindBlue, true, new Color(0.55f, 1f, 0.88f, 0.78f), 0.84f,
                        new Vector3(0.95f, 0.85f, 0.95f), new Vector3(1.62f, 1.38f, 1.62f), new Vector3(0f, -290f, 0f), new Vector3(0f, 0.65f, 0f), 0.14f);
                    SpawnBurst("WindTrails", casterPos + Vector3.up * 0.9f, TexSpark, true, tint, 14, 2.8f, 0.62f, 0.35f, 0.9f);
                    break;

                default: // HitBurst
                    SpawnHitSparks(targetPos + Vector3.up * 1.15f, true, tint);
                    break;
            }
        }

        public void SpawnHitSparks(Vector3 pos, bool crit)
        {
            SpawnHitSparks(pos, crit, crit ? new Color(1f, 0.82f, 0.22f, 1f) : new Color(1f, 0.94f, 0.72f, 0.95f));
        }

        private void SpawnHitSparks(Vector3 pos, bool crit, Color col)
        {
            float sz = crit ? 1.85f : 1.05f;
            SpawnFxMesh("Vfx_HitFlash", GetUnitQuadMesh(), pos, Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)),
                TexHitFlash, true, new Color(col.r, col.g, col.b, crit ? 0.95f : 0.78f), 0.24f,
                new Vector3(sz * 0.4f, sz * 0.4f, 1f), new Vector3(sz, sz, 1f), Vector3.zero, Vector3.zero, 0.08f);
            SpawnFxMesh("Vfx_HitStreak", GetCrossedBeamMesh(), pos - Vector3.up * 0.45f, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 180f), 32f),
                TexHitStreak, true, new Color(1f, 0.96f, 0.82f, 0.88f), 0.20f,
                new Vector3(0.28f, sz * 0.8f, 0.28f), new Vector3(0.55f, sz * 1.55f, 0.55f), Vector3.zero, Vector3.zero, 0.06f);
            SpawnBurst("HitBurstSparks", pos, TexSpark, true, col, crit ? 18 : 10, crit ? 5.2f : 3.6f, 0.34f, crit ? 0.52f : 0.36f, 0.65f);
        }

        private void SpawnProjectile(Vector3 start, Vector3 end, string archetype, Color tint, float duration)
        {
            string tex = archetype == "LightningBolt" ? TexLightningArc : (archetype == "IceShards" ? TexIceShard : TexFireEmber);
            var go = new GameObject($"Proj_{archetype}");
            go.transform.SetParent(transform, false);
            go.transform.position = start;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.startLifetime = 0.20f; main.startSpeed = 0.2f;
            main.startSize = 0.65f; main.startColor = tint; main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 60f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.16f;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.shadowCastingMode = ShadowCastingMode.Off; psr.receiveShadows = false;
            psr.material = GetParticleMaterial(tex, true, tint);
            ps.Play();
            _projectiles.Add(new ActiveProjectile { Go = go, Start = start, End = end, Age = 0f, Duration = duration, Archetype = archetype, Color = tint });
        }

        public void SpawnLevelUpAura(Vector3 pos)
        {
            SpawnFxMesh("Vfx_LvlPillar", GetCrossedBeamMesh(), pos, Quaternion.identity,
                TexFireColumn, true, new Color(1f, 0.88f, 0.32f, 0.92f), 1.35f,
                new Vector3(1.2f, 1.8f, 1.2f), new Vector3(2.4f, 8.2f, 2.4f), new Vector3(0f, 160f, 0f), Vector3.zero, 0.14f);
            SpawnFxMesh("Vfx_LvlDome", GetHemisphereDomeMesh(), pos + Vector3.up * 0.1f, Quaternion.identity,
                TexShieldDome, true, new Color(1f, 0.90f, 0.40f, 0.72f), 1.20f,
                new Vector3(0.8f, 0.8f, 0.8f), new Vector3(2.6f, 2.4f, 2.6f), new Vector3(0f, 120f, 0f), Vector3.zero, 0.12f);
            SpawnBurst("LevelUpSparks", pos + Vector3.up * 0.4f, TexFirework, true, new Color(1f, 0.92f, 0.48f, 1f), 28, 5.2f, 1.15f, 0.72f, 1.5f);
        }

        public void SpawnAuraRing(Vector3 pos, Color color, float duration, bool isSelf = true)
        {
            if (HideOtherPlayersVfx && !isSelf) return;
            // Replaces flat white floor ring with sleek rising dome + wind ribbon!
            SpawnFxMesh("Vfx_AuraDome", GetHemisphereDomeMesh(), pos + Vector3.up * 0.08f, Quaternion.identity,
                TexShieldDome, true, new Color(color.r, color.g, color.b, 0.62f), Mathf.Clamp(duration, 0.6f, 1.4f),
                new Vector3(0.85f, 0.85f, 0.85f), new Vector3(1.65f, 1.55f, 1.65f), new Vector3(0f, 95f, 0f), Vector3.zero, 0.15f);
            SpawnBurst("AuraRise", pos + Vector3.up * 0.35f, TexSpark, true, color, 16, 2.6f, duration * 0.85f, 0.42f, duration + 0.35f);
        }

        public void SetBerserkAura(Transform target, bool active)
        {
            _zerkTarget = target;
            if (!active) { if (_zerkAura != null) _zerkAura.SetActive(false); return; }
            if (_zerkAura == null)
            {
                _zerkAura = new GameObject("[BerserkAura]");
                _zerkAura.transform.SetParent(transform, false);
                var ps = _zerkAura.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.88f);
                main.startColor = new Color(1f, 0.26f, 0.12f, 0.90f);
                main.maxParticles = 32; main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission; emission.rateOverTime = 26f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 0.65f;
                var psr = _zerkAura.GetComponent<ParticleSystemRenderer>();
                psr.shadowCastingMode = ShadowCastingMode.Off; psr.receiveShadows = false;
                psr.material = GetParticleMaterial(TexFireEmber, true, new Color(1f, 0.42f, 0.14f, 0.88f));
            }
            _zerkAura.SetActive(true);
            if (_zerkTarget != null) _zerkAura.transform.position = _zerkTarget.position + Vector3.up * 0.9f;
        }

        private void SpawnBurst(string name, Vector3 pos, string texPath, bool additive, Color col,
            int count, float speed, float life, float size, float destroyAfter)
        {
            if (LowParticles) count = Mathf.Max(4, count / 2);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = true;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size);
            main.startColor = col; main.maxParticles = count;
            var emission = ps.emission; emission.enabled = true; emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.35f;
            var colOver = ps.colorOverLifetime; colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
                new[] { new GradientAlphaKey(col.a, 0f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.shadowCastingMode = ShadowCastingMode.Off; psr.receiveShadows = false;
            psr.material = GetParticleMaterial(texPath, additive, col);
            ps.Play();
            Destroy(go, Mathf.Max(0.4f, destroyAfter));
        }

        public void SpawnSoxDropPillar(Vector3 worldPos)
        {
            var root = new GameObject("SoxDropPillar");
            root.transform.SetParent(transform, false);
            root.transform.position = worldPos;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "SoxBeam";
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            beam.transform.localScale = new Vector3(0.42f, 5.5f, 0.42f);
            var col = beam.GetComponent<Collider>(); if (col != null) Destroy(col);
            var br = beam.GetComponent<Renderer>();
            br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;
            var mat = CreateFxMaterial(TexSpark, true, new Color(1f, 0.84f, 0.24f, 0.46f));
            br.material = mat;
            SpawnAuraRing(worldPos + Vector3.up * 0.12f, new Color(1f, 0.88f, 0.28f, 0.92f), 1.4f);
            SpawnBurst("SoxSparks", worldPos + Vector3.up * 0.6f, TexSpark, true, new Color(1f, 0.88f, 0.30f, 0.95f), 22, 2.2f, 1.4f, 0.34f, 2.2f);
            Destroy(root, 12f);
        }

        #endregion
    }
}
