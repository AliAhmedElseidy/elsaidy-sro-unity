using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// LOCKED Authentic vSRO Weapon +Glow &amp; SOX Radiant Aura Controller (Run #38B).
    /// Strictly uses lightweight Mobile/Particles/Additive (zero new shaders!).
    /// Tiers match Media.pk2 itemtypenumber.txt:
    ///   +3/+4  : Icy-blue soft blade glow
    ///   +5/+6  : Royal violet/purple glow
    ///   +7/+8  : Golden-amber flame glow + rising sparks
    ///   +9/+10 : Electric cyan/blue glow + dense glowing trail
    ///   +11/+12 or SOS/SOM/SUN : Intense crimson-gold / SOX radiant aura
    /// Works identically on live world characters AND CharacterPreview3D.
    /// </summary>
    public class WeaponGlowController : MonoBehaviour
    {
        public int PlusLevel { get; private set; }
        public string Rarity { get; private set; }
        public TrailRenderer SlashTrail { get; private set; }

        private const string FlameTexPath = "fx/particles_v23/flame_wisp_soft.png";
        private const string SparkTexPath = "fx/particles_v23/soft_glow_radial.png";
        private const string TrailTexPath = "fx/trails/mirage_texture_normal.png";

        public static bool IsSoxRarity(string rarity)
        {
            if (string.IsNullOrEmpty(rarity)) return false;
            string low = rarity.ToLowerInvariant();
            return low.Contains("star") || low.Contains("moon") || low.Contains("sun") ||
                   low.Contains("sos") || low.Contains("som") || low.Contains("sox") || low.Contains("seal");
        }

        public static int ResolveVisualTier(int plus, string rarity)
        {
            bool sox = IsSoxRarity(rarity);
            if (plus >= 11 || (sox && plus >= 9)) return 5;
            if (sox) return Mathf.Max(4, plus >= 7 ? 5 : 4);
            if (plus >= 9) return 4;
            if (plus >= 7) return 3;
            if (plus >= 5) return 2;
            if (plus >= 3) return 1;
            return 0;
        }

        public static Color GetTierPrimaryColor(int tier)
        {
            switch (tier)
            {
                case 1: return new Color(0.36f, 0.78f, 1.00f, 0.80f); // +3/+4 icy-blue
                case 2: return new Color(0.66f, 0.34f, 1.00f, 0.86f); // +5/+6 royal violet/purple
                case 3: return new Color(1.00f, 0.68f, 0.14f, 0.92f); // +7/+8 golden-amber
                case 4: return new Color(0.16f, 0.90f, 1.00f, 0.96f); // +9/+10 electric cyan/blue
                case 5: return new Color(1.00f, 0.30f, 0.14f, 1.00f); // +11/+12 or SOX crimson-gold
                default: return Color.clear;
            }
        }

        public static Color GetTierSecondaryColor(int tier)
        {
            switch (tier)
            {
                case 1: return new Color(0.75f, 0.94f, 1.00f, 0.75f);
                case 2: return new Color(0.88f, 0.60f, 1.00f, 0.85f);
                case 3: return new Color(1.00f, 0.92f, 0.42f, 0.94f);
                case 4: return new Color(0.62f, 0.98f, 1.00f, 0.96f);
                case 5: return new Color(1.00f, 0.86f, 0.28f, 1.00f);
                default: return Color.clear;
            }
        }

        public static WeaponGlowController Attach(GameObject weaponHost, int plus, string rarity, AssetCacheManager cache, out TrailRenderer slashTrail)
        {
            slashTrail = null;
            if (weaponHost == null) return null;

            var ctrl = weaponHost.GetComponent<WeaponGlowController>();
            if (ctrl == null) ctrl = weaponHost.AddComponent<WeaponGlowController>();
            ctrl.PlusLevel = plus;
            ctrl.Rarity = rarity ?? string.Empty;
            ctrl.BuildVisuals(cache);
            slashTrail = ctrl.SlashTrail;
            return ctrl;
        }

        private void BuildVisuals(AssetCacheManager cache)
        {
            // Clean any previous child FX on re-attach
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (c != null && (c.name == "WeaponSlashTrail" || c.name.StartsWith("WeaponGlow_", StringComparison.Ordinal)))
                    Destroy(c.gameObject);
            }

            Shader additive = Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            MeasureBladeSegment(out Vector3 startLocal, out Vector3 tipLocal);
            Vector3 midLocal = (startLocal + tipLocal) * 0.5f;
            Vector3 bladeVec = tipLocal - startLocal;
            float bladeLen = Mathf.Max(1.6f, bladeVec.magnitude);
            Quaternion bladeRot = bladeVec.sqrMagnitude > 0.001f
                ? Quaternion.FromToRotation(Vector3.up, bladeVec.normalized)
                : Quaternion.identity;

            int tier = ResolveVisualTier(PlusLevel, Rarity);
            Color primary = GetTierPrimaryColor(tier);
            Color secondary = GetTierSecondaryColor(tier);

            // 1) Crisp additive slash trail (activated during swings/skills; denser on +9/+10/+11/SOX)
            var trailGo = new GameObject("WeaponSlashTrail");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = tipLocal;
            SlashTrail = trailGo.AddComponent<TrailRenderer>();
            SlashTrail.time = tier >= 4 ? 0.30f : tier >= 3 ? 0.25f : 0.20f;
            SlashTrail.minVertexDistance = tier >= 4 ? 0.08f : 0.12f;
            SlashTrail.startWidth = tier >= 5 ? 0.72f : tier >= 4 ? 0.65f : 0.52f;
            SlashTrail.endWidth = 0.04f;
            SlashTrail.emitting = false;
            SlashTrail.shadowCastingMode = ShadowCastingMode.Off;
            SlashTrail.receiveShadows = false;
            var trailMat = new Material(additive);
            Color trailCol = tier > 0 ? primary : new Color(1f, 0.96f, 0.82f, 0.70f);
            SetMatColor(trailMat, trailCol);
            SlashTrail.material = trailMat;
            if (cache != null) _ = BindTextureAsync(cache, trailMat, TrailTexPath);

            if (tier <= 0) return;

            // 2) Core smooth blade aura wisps (Run #40: authentic option_texture13/14/15/20, sleek scale, zero chunky fireballs!)
            string optTexPath = PlusLevel >= 11 ? "fx/itemoption/option_texture15.png"
                : (PlusLevel == 10 || PlusLevel == 7) ? "fx/itemoption/option_texture20.png"
                : (PlusLevel == 9 || PlusLevel == 6) ? "fx/itemoption/option_texture14.png"
                : "fx/itemoption/option_texture13.png";
            var auraGo = new GameObject($"WeaponGlow_Aura_T{tier}");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = midLocal;
            auraGo.transform.localRotation = bladeRot;
            var ps = auraGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(tier >= 5 ? 0.36f : 0.28f, tier >= 5 ? 0.56f : 0.44f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, tier >= 4 ? 0.10f : 0.06f);
            float baseSize = tier >= 5 ? 0.18f : tier >= 4 ? 0.15f : tier >= 3 ? 0.13f : 0.10f;
            main.startSize = new ParticleSystem.MinMaxCurve(baseSize * 0.65f, baseSize * 1.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(primary, secondary);
            main.maxParticles = tier >= 5 ? 36 : tier >= 4 ? 28 : tier >= 3 ? 22 : 16;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = tier >= 5 ? 34f : tier >= 4 ? 26f : tier >= 3 ? 20f : tier == 2 ? 14f : 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.055f + tier * 0.010f, bladeLen * 0.90f, 0.055f + tier * 0.010f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(secondary, 0f), new GradientColorKey(primary, 0.55f), new GradientColorKey(primary, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.68f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            var auraMat = new Material(additive);
            SetMatColor(auraMat, new Color(primary.r, primary.g, primary.b, primary.a * 0.85f));
            rend.material = auraMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            if (cache != null) _ = BindTextureAsync(cache, auraMat, optTexPath);

            // 3) Rising sparks / radiant SOX embers (+7/+8, +9/+10, +11/+12, SOS/SOM/SUN)
            if (tier >= 3)
            {
                var sparkGo = new GameObject($"WeaponGlow_Sparks_T{tier}");
                sparkGo.transform.SetParent(transform, false);
                sparkGo.transform.localPosition = midLocal;
                sparkGo.transform.localRotation = bladeRot;
                var sp = sparkGo.AddComponent<ParticleSystem>();
                var sMain = sp.main;
                sMain.loop = true;
                sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
                sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, tier >= 5 ? 0.65f : 0.42f);
                sMain.startSize = new ParticleSystem.MinMaxCurve(0.035f, tier >= 5 ? 0.09f : 0.068f);
                sMain.startColor = new ParticleSystem.MinMaxGradient(Color.white, secondary);
                sMain.maxParticles = tier >= 5 ? 28 : 16;
                sMain.simulationSpace = ParticleSystemSimulationSpace.Local;

                var sEm = sp.emission;
                sEm.rateOverTime = tier >= 5 ? 26f : tier == 4 ? 18f : 12f;

                var sShape = sp.shape;
                sShape.shapeType = ParticleSystemShapeType.Box;
                sShape.scale = new Vector3(0.16f, bladeLen * 0.85f, 0.16f);

                var sRend = sp.GetComponent<ParticleSystemRenderer>();
                var sparkMat = new Material(additive);
                SetMatColor(sparkMat, secondary);
                sRend.material = sparkMat;
                sRend.shadowCastingMode = ShadowCastingMode.Off;
                sRend.receiveShadows = false;
                if (cache != null) _ = BindTextureAsync(cache, sparkMat, SparkTexPath);
            }
        }

        private void MeasureBladeSegment(out Vector3 startLocal, out Vector3 tipLocal)
        {
            startLocal = new Vector3(0f, 0f, 1.5f);
            tipLocal = new Vector3(0f, 0f, 8.5f);

            // 1) Prefer exact Joymax ai_start -> ai_end markers when present & separated cleanly
            Transform aiStart = FindChildRecursive(transform, "ai_start");
            Transform aiEnd = FindChildRecursive(transform, "ai_end");
            if (aiStart != null && aiEnd != null)
            {
                Vector3 s = transform.InverseTransformPoint(aiStart.position);
                Vector3 e = transform.InverseTransformPoint(aiEnd.position);
                if ((e - s).sqrMagnitude >= 0.25f)
                {
                    startLocal = s;
                    tipLocal = e;
                    return;
                }
            }

            // 2) Run #39 Bug 7a: Compute TRUE local blade bounds from MeshFilter.sharedMesh.bounds
            //    (NEVER Renderer.bounds world-space AABB, which skews/shrinks when rotated in hand!)
            var mfs = GetComponentsInChildren<MeshFilter>(true);
            if (mfs != null && mfs.Length > 0)
            {
                bool hasAny = false;
                Vector3 lMin = Vector3.zero, lMax = Vector3.zero;
                for (int i = 0; i < mfs.Length; i++)
                {
                    var mf = mfs[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    Bounds b = mf.sharedMesh.bounds;
                    Vector3 bc = b.center;
                    Vector3 be = b.extents;
                    for (int cx = -1; cx <= 1; cx += 2)
                    {
                        for (int cy = -1; cy <= 1; cy += 2)
                        {
                            for (int cz = -1; cz <= 1; cz += 2)
                            {
                                Vector3 cornerWorld = mf.transform.TransformPoint(new Vector3(bc.x + cx * be.x, bc.y + cy * be.y, bc.z + cz * be.z));
                                Vector3 p = transform.InverseTransformPoint(cornerWorld);
                                if (!hasAny) { lMin = p; lMax = p; hasAny = true; }
                                else
                                {
                                    lMin = Vector3.Min(lMin, p);
                                    lMax = Vector3.Max(lMax, p);
                                }
                            }
                        }
                    }
                }
                if (hasAny)
                {
                    Vector3 size = lMax - lMin;
                    Vector3 center = (lMin + lMax) * 0.5f;
                    // Skip handle/grip (~first 22% of blade axis) so glow starts on the steel blade, never at the wrist!
                    if (size.z >= size.y && size.z >= size.x)
                    {
                        startLocal = new Vector3(center.x, center.y, lMin.z + size.z * 0.22f);
                        tipLocal = new Vector3(center.x, center.y, lMax.z);
                    }
                    else if (size.y >= size.x)
                    {
                        startLocal = new Vector3(center.x, lMin.y + size.y * 0.22f, center.z);
                        tipLocal = new Vector3(center.x, lMax.y, center.z);
                    }
                    else
                    {
                        startLocal = new Vector3(lMin.x + size.x * 0.22f, center.y, center.z);
                        tipLocal = new Vector3(lMax.x, center.y, center.z);
                    }
                }
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, targetName, StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void SetMatColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", col);
            if (mat.HasProperty("_Color")) mat.color = col;
        }

        private static async Task BindTextureAsync(AssetCacheManager cache, Material mat, string relPath)
        {
            if (cache == null || mat == null || string.IsNullOrEmpty(relPath)) return;
            try
            {
                byte[] bytes = await cache.LoadBytesAsync(relPath);
                if (bytes == null || bytes.Length == 0 || mat == null) return;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                if (tex.LoadImage(bytes, false))
                {
                    tex.Apply(false, true);
                    if (mat != null) mat.mainTexture = tex;
                }
                else
                {
                    Destroy(tex);
                }
            }
            catch (Exception) { }
        }
    }
}
