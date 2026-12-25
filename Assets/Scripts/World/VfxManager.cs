using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Lightweight mobile VFX manager using ONLY 1-pass mobile shaders
    /// (Mobile/Particles/Additive, Mobile/Particles/Alpha Blended, Unlit/Texture)
    /// and authentic vSRO 1.188 textures from fx/trails, fx/flipbooks, fx/itemoption, fx/textures & sky.
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        private AssetCacheManager _cache;
        private readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        private Shader _additiveShader;
        private Shader _alphaShader;
        private Shader _unlitTexShader;
        private Shader _unlitColorShader;

        private GameObject _skyDome;
        private Transform _cloudLayer;
        private GameObject _zerkAura;
        private Transform _zerkTarget;
        private Camera _followCam;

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

            // Vertex-colored gradient dome (deep azure zenith -> sunlit warm Silkroad horizon)
            var gradGo = new GameObject("SkyGradient");
            gradGo.transform.SetParent(_skyDome.transform, false);
            var mf = gradGo.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildInvertedSkySphere(220f, 20, 12);
            var mr = gradGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var gradMat = new Material(Shader.Find("Sprites/Default") ?? _unlitColorShader);
            mr.material = gradMat;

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

        public static Color GetAlchemyGlowColor(int plus)
        {
            if (plus >= 9) return new Color(0.88f, 0.25f, 1.0f, 0.90f);   // violet/crimson +9+
            if (plus >= 7) return new Color(1.0f, 0.56f, 0.14f, 0.95f);   // fiery gold/orange +7/+8
            if (plus >= 5) return new Color(0.24f, 0.80f, 1.0f, 0.85f);   // cyan/blue +5/+6
            return Color.clear;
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
            if (cache != null) _ = BindTextureToMaterialAsync(cache, ribMat, radialTex);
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
            Color col = crit ? new Color(1f, 0.78f, 0.20f, 1f) : new Color(1f, 0.92f, 0.65f, 0.95f);
            SpawnBurst("HitSparks", pos, "fx/particles_v23/spark_radial.png", true, col, crit ? 18 : 10, 3.8f, 0.32f, 0.42f, 0.8f);
        }

        public void SpawnSkillVfx(string skillOrGroup, Vector3 casterPos, Vector3 targetPos)
        {
            string s = (skillOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("fire"))
            {
                SpawnBurst("FireBurst", targetPos + Vector3.up * 1.1f, "fx/textures/fireball.png", true,
                    new Color(1f, 0.42f, 0.10f, 0.95f), 18, 3.2f, 0.55f, 1.35f, 1.1f);
                SpawnBurst("FireEmbers", casterPos + Vector3.up * 1.0f, "fx/textures/01sparkles.png", true,
                    new Color(1f, 0.66f, 0.16f, 0.90f), 14, 2.8f, 0.65f, 0.36f, 0.9f);
            }
            else if (s.Contains("light") || s.Contains("volt") || s.Contains("thunder"))
            {
                SpawnBurst("LightningBolt", targetPos + Vector3.up * 1.3f, "fx/flipbooks/lightning_strike_a.png", true,
                    new Color(0.75f, 0.92f, 1f, 1f), 6, 1.2f, 0.30f, 2.4f, 0.6f);
                SpawnBurst("LightningSparks", targetPos + Vector3.up * 1.1f, "fx/textures/lightning_01.png", true,
                    new Color(0.45f, 0.86f, 1f, 0.95f), 14, 4.6f, 0.35f, 0.72f, 0.8f);
            }
            else if (s.Contains("cold") || s.Contains("ice") || s.Contains("frost"))
            {
                SpawnBurst("ColdRing", targetPos + Vector3.up * 0.25f, "fx/particles_v23/ring_01.png", true,
                    new Color(0.42f, 0.86f, 1f, 0.92f), 4, 0.2f, 0.55f, 2.2f, 0.8f);
                SpawnBurst("IceShards", targetPos + Vector3.up * 1.1f, "fx/particles_v23/spark_radial.png", true,
                    new Color(0.68f, 0.94f, 1f, 0.95f), 16, 4.0f, 0.52f, 0.45f, 0.9f);
            }
            else if (s.Contains("heal") || s.Contains("buff") || s.Contains("shield") || s.Contains("defense"))
            {
                SpawnAuraRing(casterPos, new Color(1f, 0.86f, 0.35f, 0.95f), 1.0f);
            }
            else
            {
                // Bicheon golden-crimson slash arc burst + sparks
                SpawnBurst("BicheonSlash", targetPos + Vector3.up * 1.2f, "fx/textures/cross-sword-001.png", true,
                    new Color(1f, 0.64f, 0.22f, 1f), 5, 1.0f, 0.30f, 2.1f, 0.5f);
                SpawnBurst("BicheonSparks", targetPos + Vector3.up * 1.1f, "fx/textures/01sparkles.png", true,
                    new Color(1f, 0.34f, 0.18f, 0.95f), 16, 4.5f, 0.38f, 0.45f, 0.7f);
            }
        }

        public void SpawnLevelUpAura(Vector3 pos)
        {
            SpawnAuraRing(pos, new Color(1f, 0.88f, 0.30f, 1f), 1.6f);
            SpawnBurst("LevelUpSparks", pos + Vector3.up * 0.4f, "fx/textures/eu_firework.png", true,
                new Color(1f, 0.92f, 0.48f, 1f), 26, 4.8f, 1.15f, 0.72f, 1.4f);
        }

        public void SpawnAuraRing(Vector3 pos, Color color, float duration)
        {
            SpawnBurst("AuraRing", pos + Vector3.up * 0.35f, "fx/textures/magic-jin001.png", true,
                color, 3, 0.9f, duration, 3.0f, duration + 0.3f);
            SpawnBurst("AuraRise", pos + Vector3.up * 0.2f, "fx/textures/n-light-y.png", true,
                color, 18, 2.6f, duration * 0.85f, 0.42f, duration + 0.3f);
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

        #endregion
    }
}
