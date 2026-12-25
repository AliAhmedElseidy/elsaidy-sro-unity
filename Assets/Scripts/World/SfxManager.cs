using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Pooled 6-voice AudioSource SFX manager loading authentic vSRO 1.188 .ogg clips
    /// from AssetCacheManager with in-memory caching. Strictly respects SfxEnabled.
    /// </summary>
    public class SfxManager : MonoBehaviour
    {
        private const int VoiceCount = 6;
        private AssetCacheManager _cache;
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loading = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int _nextVoice;
        private Func<bool> _isSfxEnabled;

        public void Initialize(AssetCacheManager cache, Func<bool> isSfxEnabled)
        {
            _cache = cache;
            _isSfxEnabled = isSfxEnabled;

            for (int i = 0; i < VoiceCount; i++)
            {
                var go = new GameObject($"SfxVoice_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f; // crisp 2D mobile mix
                _voices[i] = src;
            }
        }

        private bool CanPlay()
        {
            if (_cache == null) return false;
            return _isSfxEnabled == null || _isSfxEnabled();
        }

        public void Play(string relativeSoundPath, float volume = 0.65f, float pitchMin = 0.96f, float pitchMax = 1.04f)
        {
            if (!CanPlay() || string.IsNullOrEmpty(relativeSoundPath)) return;

            if (_clipCache.TryGetValue(relativeSoundPath, out var clip) && clip != null)
            {
                PlayClip(clip, volume, pitchMin, pitchMax);
                return;
            }

            if (_loading.Contains(relativeSoundPath)) return;
            _ = LoadAndPlayAsync(relativeSoundPath, volume, pitchMin, pitchMax);
        }

        private async Task LoadAndPlayAsync(string relPath, float volume, float pitchMin, float pitchMax)
        {
            _loading.Add(relPath);
            try
            {
                var clip = await _cache.LoadAudioClipAsync(relPath, AudioType.OGGVORBIS);
                if (clip != null)
                {
                    _clipCache[relPath] = clip;
                    if (CanPlay())
                        PlayClip(clip, volume, pitchMin, pitchMax);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SfxManager] Failed loading {relPath}: {ex.Message}");
            }
            finally
            {
                _loading.Remove(relPath);
            }
        }

        private void PlayClip(AudioClip clip, float volume, float pitchMin, float pitchMax)
        {
            AudioSource voice = null;
            for (int i = 0; i < VoiceCount; i++)
            {
                int idx = (_nextVoice + i) % VoiceCount;
                if (_voices[idx] != null && !_voices[idx].isPlaying)
                {
                    voice = _voices[idx];
                    _nextVoice = (idx + 1) % VoiceCount;
                    break;
                }
            }
            if (voice == null)
            {
                voice = _voices[_nextVoice % VoiceCount];
                _nextVoice = (_nextVoice + 1) % VoiceCount;
            }
            if (voice == null) return;

            voice.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            voice.volume = Mathf.Clamp01(volume);
            voice.clip = clip;
            voice.Play();
        }

        public void PrewarmCoreSfx()
        {
            if (_cache == null) return;
            string[] core =
            {
                "sounds/batswordswing2.ogg",
                "sounds/batswordhit1n.ogg",
                "sounds/batswordhit2n.ogg",
                "sounds/batcrihit.ogg",
                "sounds/batblock1.ogg",
                "sounds/csk_sword_swing_a.ogg",
                "sounds/csk_fire_ready.ogg",
                "sounds/csk_light_bolt_hit.ogg",
                "sounds/csk_cold_binggong_hit.ogg",
                "sounds/itpickup.ogg",
                "sounds/itlevelup.ogg"
            };
            for (int i = 0; i < core.Length; i++)
                _ = PreloadAsync(core[i]);
        }

        private async Task PreloadAsync(string relPath)
        {
            if (_clipCache.ContainsKey(relPath) || _loading.Contains(relPath)) return;
            _loading.Add(relPath);
            try
            {
                var clip = await _cache.LoadAudioClipAsync(relPath, AudioType.OGGVORBIS);
                if (clip != null) _clipCache[relPath] = clip;
            }
            catch { }
            finally { _loading.Remove(relPath); }
        }

        // Authentic vSRO combat & skill helpers
        public void PlayWeaponSwing(string weaponClass)
        {
            if (weaponClass == "spear")
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batspearswing1.ogg" : "sounds/batspearswing2.ogg", 0.58f);
            else if (weaponClass == "bow")
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batbowswing1.ogg" : "sounds/batbowswing2.ogg", 0.58f);
            else if (weaponClass == "staff")
                Play("sounds/batstaffswing.ogg", 0.55f);
            else
                Play("sounds/batswordswing2.ogg", 0.58f);
        }

        public void PlayCombatHit(string weaponClass, bool crit, bool blocked)
        {
            if (blocked)
            {
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batblock1.ogg" : "sounds/batblock2.ogg", 0.72f);
                return;
            }
            if (crit)
            {
                Play("sounds/batcrihit.ogg", 0.85f, 0.98f, 1.04f);
                return;
            }
            if (weaponClass == "spear")
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batspearhit1n.ogg" : "sounds/batspearhit2n.ogg", 0.65f);
            else if (weaponClass == "bow")
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batbowhit1n.ogg" : "sounds/batbowhit2n.ogg", 0.65f);
            else if (weaponClass == "staff")
                Play("sounds/batstaffhit1n.ogg", 0.65f);
            else
                Play(UnityEngine.Random.value < 0.5f ? "sounds/batswordhit1n.ogg" : "sounds/batswordhit2n.ogg", 0.66f);
        }

        public void PlaySkillCast(string elementOrGroup)
        {
            string s = (elementOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("fire"))
                Play(UnityEngine.Random.value < 0.5f ? "sounds/csk_fire_ready.ogg" : "sounds/csk_fire_fiecraze_swing.ogg", 0.78f);
            else if (s.Contains("light") || s.Contains("volt") || s.Contains("thunder"))
                Play(UnityEngine.Random.value < 0.5f ? "sounds/csk_light_bolt_hit.ogg" : "sounds/csk_light_gwantong_swing.ogg", 0.78f);
            else if (s.Contains("cold") || s.Contains("ice") || s.Contains("frost"))
                Play(UnityEngine.Random.value < 0.5f ? "sounds/csk_cold_ready.ogg" : "sounds/csk_cold_icewind.ogg", 0.78f);
            else if (s.Contains("heal") || s.Contains("force") || s.Contains("recovery"))
                Play("sounds/csk_heal_johwa_act.ogg", 0.76f);
            else if (s.Contains("shield") || s.Contains("guard") || s.Contains("buff"))
                Play("sounds/csk_defense_ready_a.ogg", 0.72f);
            else
                Play(UnityEngine.Random.value < 0.5f ? "sounds/csk_sword_swing_a.ogg" : "sounds/csk_sword_swing_gumgi.ogg", 0.78f);
        }

        public void PlaySkillImpact(string elementOrGroup)
        {
            string s = (elementOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("fire"))
                Play("sounds/csk_fire_gigong_hit.ogg", 0.78f);
            else if (s.Contains("light") || s.Contains("volt"))
                Play("sounds/csk_light_gigong_hit.ogg", 0.78f);
            else if (s.Contains("cold") || s.Contains("ice"))
                Play("sounds/csk_cold_binggong_hit.ogg", 0.78f);
            else
                Play("sounds/csk_sword_hit_a.ogg", 0.74f);
        }

        public void PlayBuffOrZerk() => Play("sounds/csk_defense_ready_a.ogg", 0.80f, 0.94f, 1.0f);
        public void PlayLevelUp() => Play("sounds/itlevelup.ogg", 0.90f, 1f, 1f);
        public void PlayLootPickup() => Play("sounds/itpickup.ogg", 0.72f, 0.97f, 1.05f);
        public void PlayGoldPickup() => Play("sounds/itgold.ogg", 0.68f, 0.98f, 1.04f);
        public void PlayPotion() => Play("sounds/itpotiondrink.ogg", 0.65f, 0.97f, 1.04f);
        public void PlayUiTap() => Play("sounds/itscroll.ogg", 0.25f, 1.15f, 1.25f);
        public void PlayAlchemyStart() => Play("sounds/elixir_use.ogg", 0.78f, 0.98f, 1.02f);
        public void PlayAlchemySuccess() => Play("sounds/elixir_suc.ogg", 0.88f, 1f, 1f);
        public void PlayAlchemyFail() => Play("sounds/elixir_fail.ogg", 0.84f, 0.98f, 1.02f);
        public void PlayReturnCast() => Play("sounds/itscroll.ogg", 0.75f, 0.92f, 1.0f);
    }
}
