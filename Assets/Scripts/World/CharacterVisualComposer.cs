using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Elsaidy.Sro.Net;
using GLTFast;
using UnityEngine;

namespace Elsaidy.Sro.World
{
    /// <summary>
    /// Composes equipped Silkroad Avatars, Armor sets, Weapons, and Shields onto a base character .glb.
    /// Retargets SkinnedMeshRenderer bones directly onto the animated Bip01 skeleton of base.glb
    /// so avatars and armor animate seamlessly in BOTH the live 3D world and CharacterPreview3D.
    /// </summary>
    public class CharacterVisualComposer
    {
        private readonly AssetCacheManager _cache;
        private readonly GameObject _charModelRoot;
        private readonly Dictionary<string, Transform> _boneMap = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
        private readonly List<GameObject> _attachedParts = new List<GameObject>();
        private TrailRenderer _weaponTrail;
        private string _lastSignature;
        private int _applyVersion;

        public void SetWeaponTrailEmitting(bool active)
        {
            if (_weaponTrail != null)
                _weaponTrail.emitting = active;
        }

        public CharacterVisualComposer(AssetCacheManager cache, GameObject charModelRoot)
        {
            _cache = cache;
            _charModelRoot = charModelRoot;
            IndexSkeletonAndBody();
        }

        private void IndexSkeletonAndBody()
        {
            _boneMap.Clear();
            _bodyRenderers.Clear();
            if (_charModelRoot == null) return;

            var allTransforms = _charModelRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                var t = allTransforms[i];
                if (!string.IsNullOrEmpty(t.name) && !_boneMap.ContainsKey(t.name))
                    _boneMap[t.name] = t;
            }

            var rends = _charModelRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
                _bodyRenderers.Add(rends[i]);
        }

        public void ClearAttached()
        {
            _weaponTrail = null;
            for (int i = 0; i < _attachedParts.Count; i++)
            {
                if (_attachedParts[i] != null)
                    UnityEngine.Object.Destroy(_attachedParts[i]);
            }
            _attachedParts.Clear();
            for (int i = 0; i < _bodyRenderers.Count; i++)
            {
                if (_bodyRenderers[i] != null)
                    _bodyRenderers[i].enabled = true;
            }
        }

        public async Task ApplyEquipmentAsync(string gender, EquipSlotsDto equip, bool force = false)
        {
            if (_cache == null || _charModelRoot == null || equip == null) return;

            string sig = BuildSignature(gender, equip);
            if (!force && sig == _lastSignature) return;
            _lastSignature = sig;

            int version = ++_applyVersion;

            // Collect requested parts (avatar Dress/Hat override visual armor underneath)
            bool hasAvatarDress = equip.avatarDress != null && !string.IsNullOrEmpty(equip.avatarDress.itemId);
            bool hasAvatarHat = equip.avatarHat != null && !string.IsNullOrEmpty(equip.avatarHat.itemId);

            var skinnedQueue = new List<(string itemId, string relPath, string[] hides)>();
            var hiddenParts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void QueueSkinned(InvItemDto item)
            {
                if (item == null || string.IsNullOrEmpty(item.itemId)) return;
                if (GameCatalogs.ResolveGearGlb(item.itemId, gender, out string rel, out string[] hides))
                {
                    skinnedQueue.Add((item.itemId, rel, hides));
                    if (hides != null)
                    {
                        for (int h = 0; h < hides.Length; h++)
                            hiddenParts.Add(hides[h]);
                    }
                }
            }

            bool wearingWingDress = false;
            if (hasAvatarDress)
            {
                QueueSkinned(equip.avatarDress);
                // Keep shoulder/gloves hidden unless avatar dress leaves hands bare
                if (equip.avatarDress.itemId.IndexOf("devil_wing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    equip.avatarDress.itemId.IndexOf("angel_wing", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    wearingWingDress = true;
                    // Also check wing.glb companion mesh if present
                    string wingFolder = equip.avatarDress.itemId.IndexOf("devil_wing", StringComparison.OrdinalIgnoreCase) >= 0
                        ? "devil_wing_dress"
                        : "angel_wing_dress";
                    skinnedQueue.Add((equip.avatarDress.itemId + "_wing", $"items/avatars/{wingFolder}/wing.glb", null));
                }
            }
            else
            {
                QueueSkinned(equip.chest);
                QueueSkinned(equip.shoulder);
                QueueSkinned(equip.pants);
                QueueSkinned(equip.gloves);
                QueueSkinned(equip.boots);
            }

            if (hasAvatarHat)
                QueueSkinned(equip.avatarHat);
            else
                QueueSkinned(equip.head);

            // Run #39 Bug 1: Suppress back pole/flag/broom accessory (e.g. avatar_admiral_attach) when wearing a wing dress
            // so stray golden poles never clip through Angel/Devil wings!
            if (equip.avatarAttach != null && !string.IsNullOrEmpty(equip.avatarAttach.itemId) && !wearingWingDress)
                QueueSkinned(equip.avatarAttach);

            // Download & instantiate all skinned parts BEFORE swapping so there is zero naked flicker
            var newParts = new List<GameObject>();
            bool loadedDress = false;

            for (int i = 0; i < skinnedQueue.Count; i++)
            {
                var entry = skinnedQueue[i];
                if (version != _applyVersion || _charModelRoot == null)
                {
                    DestroyList(newParts);
                    return;
                }
                bool ok = await LoadAndRetargetSkinnedAsync(entry.itemId, entry.relPath, newParts);
                if (ok && hasAvatarDress && entry.itemId == equip.avatarDress.itemId)
                    loadedDress = true;
            }

            // Weapon attachment + exact bone grip orientation + Alchemy Glow (+5/+7/+9+) & Slash Trail
            TrailRenderer newTrail = null;
            if (equip.weapon != null && !string.IsNullOrEmpty(equip.weapon.itemId) &&
                GameCatalogs.ResolveWeaponGlb(equip.weapon.itemId, out string wRel))
            {
                if (version != _applyVersion || _charModelRoot == null) { DestroyList(newParts); return; }
                ResolveWeaponAttachment(equip.weapon.itemId, out string[] boneCands, out Vector3 wPos, out Quaternion wRot);
                var weaponHost = await LoadBoneAttachmentAsync(equip.weapon.itemId, wRel,
                    boneCands, wPos, wRot, newParts);
                if (weaponHost != null)
                {
                    GameCatalogs.TryGetItemTooltip(equip.weapon.itemId, out var wtt);
                    WeaponGlowController.Attach(weaponHost, equip.weapon.plus, wtt?.rar, _cache, out newTrail);
                }
            }

            // Shield attachment (Bip01 L Hand / Bip01 L Forearm) — flipped 180 deg from Run #23 so ornate front face
            // of Gamri Taegeuk Shield faces OUTWARD and arm-strap/handle sits against the forearm!
            if (equip.shield != null && !string.IsNullOrEmpty(equip.shield.itemId) &&
                GameCatalogs.ResolveWeaponGlb(equip.shield.itemId, out string shRel))
            {
                if (version != _applyVersion || _charModelRoot == null) { DestroyList(newParts); return; }
                await LoadBoneAttachmentAsync(equip.shield.itemId, shRel,
                    new[] { "Bip01 L Hand", "Bip01 L Forearm" }, Vector3.zero, Quaternion.identity, newParts);
            }

            if (version != _applyVersion || _charModelRoot == null)
            {
                DestroyList(newParts);
                return;
            }

            // Swap cleanly
            ClearAttached();
            _attachedParts.AddRange(newParts);
            _weaponTrail = newTrail;

            // Hide covered naked base body meshes (never hide face!)
            if (newParts.Count > 0 && (!hasAvatarDress || loadedDress))
            {
                for (int i = 0; i < _bodyRenderers.Count; i++)
                {
                    var r = _bodyRenderers[i];
                    if (r == null) continue;
                    string n = r.gameObject.name.ToLowerInvariant();
                    if (n.Contains("face")) continue;
                    foreach (string part in hiddenParts)
                    {
                        if (n.Contains(part))
                        {
                            r.enabled = false;
                            break;
                        }
                    }
                }
            }
        }

        private async Task<bool> LoadAndRetargetSkinnedAsync(string itemId, string relPath, List<GameObject> outParts)
        {
            GameObject tempRoot = null;
            try
            {
                string localPath = await _cache.EnsureFileAsync(relPath);
                if (string.IsNullOrEmpty(localPath) || _charModelRoot == null) return false;

                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                if (!await gltf.Load(new Uri(localPath).AbsoluteUri))
                {
                    Debug.LogWarning($"[CharacterVisualComposer] glTFast load failed: {relPath}");
                    return false;
                }

                tempRoot = new GameObject($"TempGear_{itemId}");
                tempRoot.transform.SetParent(_charModelRoot.transform, false);
                tempRoot.transform.localPosition = Vector3.zero;
                tempRoot.transform.localRotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                if (!await gltf.InstantiateMainSceneAsync(tempRoot.transform))
                {
                    UnityEngine.Object.Destroy(tempRoot);
                    return false;
                }

                var smrs = tempRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (smrs != null && smrs.Length > 0)
                {
                    bool isWingCompanion = itemId.EndsWith("_wing", StringComparison.OrdinalIgnoreCase);
                    int mappedTotal = 0;
                    for (int i = 0; i < smrs.Length; i++)
                    {
                        var smr = smrs[i];
                        var origBones = smr.bones;
                        var newBones = new Transform[origBones.Length];
                        for (int b = 0; b < origBones.Length; b++)
                        {
                            if (origBones[b] != null && TryFindBone(origBones[b].name, out var mapped))
                            {
                                newBones[b] = mapped;
                                mappedTotal++;
                            }
                            else
                                newBones[b] = origBones[b];
                        }
                        smr.bones = newBones;

                        if (smr.rootBone != null && TryFindBone(smr.rootBone.name, out var mappedRoot))
                            smr.rootBone = mappedRoot;
                        else if (TryFindBone("Bip01 Spine1", out var spineRoot))
                            smr.rootBone = spineRoot;
                        else if (TryFindBone("Bip01", out var bipRoot))
                            smr.rootBone = bipRoot;

                        smr.updateWhenOffscreen = true;

                        // If a wing companion uses custom Bone23..Bone20 rig (0 Bip01 matches), keep it parented to Bip01 Spine1!
                        if (isWingCompanion && mappedTotal == 0 && TryFindBone("Bip01 Spine1", out var wingAnchor))
                        {
                            tempRoot.name = $"GearWing_{itemId}";
                            tempRoot.transform.SetParent(wingAnchor, false);
                            tempRoot.transform.localPosition = Vector3.zero;
                            tempRoot.transform.localRotation = Quaternion.identity;
                            var wMot = tempRoot.AddComponent<ProceduralAttachMotion>();
                            wMot.IsWing = true;
                            outParts.Add(tempRoot);
                            return true;
                        }

                        // Reparent skinned mesh directly onto player model root (keeps bindposes intact!)
                        smr.gameObject.transform.SetParent(_charModelRoot.transform, false);
                        smr.gameObject.transform.localPosition = Vector3.zero;
                        smr.gameObject.transform.localRotation = Quaternion.identity;
                        smr.gameObject.transform.localScale = Vector3.one;
                        smr.gameObject.name = $"Gear_{itemId}_{i}";
                        outParts.Add(smr.gameObject);
                    }
                    UnityEngine.Object.Destroy(tempRoot);
                    return true;
                }

                // Fallback: non-skinned mesh inside avatar/armor GLB (e.g. wing/cape/hat attached to bone)
                tempRoot.name = $"GearStatic_{itemId}";
                string lowId = (itemId ?? string.Empty).ToLowerInvariant();
                if ((lowId.Contains("wing") || lowId.Contains("cape") || lowId.Contains("cloak") || lowId.Contains("attach") || lowId.Contains("feather")) &&
                    TryFindBone("Bip01 Spine1", out var spine))
                {
                    tempRoot.transform.SetParent(spine, false);
                    var mot = tempRoot.AddComponent<ProceduralAttachMotion>();
                    mot.IsWing = lowId.Contains("wing") || lowId.Contains("feather");
                }
                else if (lowId.Contains("hat") && TryFindBone("Bip01 Head", out var headBone))
                {
                    tempRoot.transform.SetParent(headBone, false);
                }
                outParts.Add(tempRoot);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterVisualComposer] Gear load error ({relPath}): {ex.Message}");
                if (tempRoot != null) UnityEngine.Object.Destroy(tempRoot);
                return false;
            }
        }

        private async Task<GameObject> LoadBoneAttachmentAsync(string itemId, string relPath, string[] boneCandidates,
            Vector3 localPos, Quaternion localRot, List<GameObject> outParts)
        {
            try
            {
                Transform targetBone = null;
                for (int i = 0; i < boneCandidates.Length; i++)
                {
                    if (_boneMap.TryGetValue(boneCandidates[i], out var b))
                    {
                        targetBone = b;
                        break;
                    }
                }
                if (targetBone == null) return null;

                string localPath = await _cache.EnsureFileAsync(relPath);
                if (string.IsNullOrEmpty(localPath) || _charModelRoot == null) return null;

                var gltf = new GltfImport(materialGenerator: AndroidSafeMaterialGenerator.Instance);
                if (!await gltf.Load(new Uri(localPath).AbsoluteUri)) return null;

                var host = new GameObject($"Attach_{itemId}");
                host.transform.SetParent(targetBone, false);
                host.transform.localPosition = localPos;
                host.transform.localRotation = localRot;
                host.transform.localScale = Vector3.one;

                if (await gltf.InstantiateMainSceneAsync(host.transform))
                {
                    outParts.Add(host);
                    return host;
                }
                UnityEngine.Object.Destroy(host);
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterVisualComposer] Attach error ({relPath}): {ex.Message}");
                return null;
            }
        }

        private static void ResolveWeaponAttachment(string itemId, out string[] boneCandidates, out Vector3 localPos, out Quaternion localRot)
        {
            string low = (itemId ?? string.Empty).ToLowerInvariant();
            localPos = Vector3.zero;
            // Fixed 180-degree backward flip spotted in Run #22 live APK screenshots:
            // Rotating +90 on X flips weapon +Z (ai_start -> ai_end) straight FORWARD out of the fist
            // (away from the elbow/back) in BOTH live 3D world and CharacterPreview3D.
            if (low.Contains("bow") || low.Contains("cbow"))
            {
                boneCandidates = new[] { "Bip01 L Hand", "Bip01 L Forearm" };
                localRot = Quaternion.Euler(90f, 180f, 180f);
            }
            else if (low.Contains("spear") || low.Contains("glavie") || low.Contains("tblade"))
            {
                boneCandidates = new[] { "Bip01 R HandMid", "Bip01 R Hand" };
                localRot = Quaternion.Euler(90f, 180f, 180f);
            }
            else if (low.Contains("blade"))
            {
                boneCandidates = new[] { "Bip01 R HandMid", "Bip01 R Hand" };
                localRot = Quaternion.Euler(88.41f, -93.46f, -92.67f);
            }
            else
            {
                // Chinese / European swords, daggers, staves: blade points cleanly forward out of fist
                boneCandidates = new[] { "Bip01 R HandMid", "Bip01 R Hand" };
                localRot = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        private bool TryFindBone(string rawName, out Transform bone)
        {
            bone = null;
            if (string.IsNullOrEmpty(rawName)) return false;
            if (_boneMap.TryGetValue(rawName, out bone)) return true;
            string trimmed = rawName.Trim();
            if (_boneMap.TryGetValue(trimmed, out bone)) return true;
            int colon = trimmed.LastIndexOf(':');
            if (colon >= 0 && colon + 1 < trimmed.Length && _boneMap.TryGetValue(trimmed.Substring(colon + 1), out bone))
                return true;
            // Normalized fallback (ignore spaces/underscores)
            string norm = trimmed.Replace(" ", string.Empty).Replace("_", string.Empty);
            foreach (var kv in _boneMap)
            {
                if (string.Equals(kv.Key.Replace(" ", string.Empty).Replace("_", string.Empty), norm, StringComparison.OrdinalIgnoreCase))
                {
                    bone = kv.Value;
                    return true;
                }
            }
            return false;
        }

        private static string BuildSignature(string gender, EquipSlotsDto e)
        {
            return $"{gender}|{e.avatarDress?.itemId}|{e.avatarHat?.itemId}|{e.avatarAttach?.itemId}|" +
                   $"{e.head?.itemId}|{e.shoulder?.itemId}|{e.chest?.itemId}|{e.gloves?.itemId}|" +
                   $"{e.pants?.itemId}|{e.boots?.itemId}|{e.weapon?.itemId}+{e.weapon?.plus ?? 0}|{e.shield?.itemId}";
        }

        private static void DestroyList(List<GameObject> list)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) UnityEngine.Object.Destroy(list[i]);
            list.Clear();
        }
    }

    /// <summary>
    /// Lightweight continuous procedural flutter/sway for attached avatar wings, feathers, capes, and back accessories.
    /// Zero allocations in LateUpdate.
    /// </summary>
    public class ProceduralAttachMotion : MonoBehaviour
    {
        public bool IsWing;
        private Quaternion _baseRot;
        private float _phase;

        private void Awake()
        {
            _baseRot = transform.localRotation;
            _phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void LateUpdate()
        {
            float t = Time.time;
            if (IsWing)
            {
                float flap = Mathf.Sin(t * 2.8f + _phase) * 5.2f;
                float breathe = Mathf.Cos(t * 1.4f + _phase) * 2.0f;
                transform.localRotation = _baseRot * Quaternion.Euler(breathe, 0f, flap);
            }
            else
            {
                float sway = Mathf.Sin(t * 2.0f + _phase) * 3.8f;
                float twist = Mathf.Cos(t * 1.25f + _phase) * 1.8f;
                transform.localRotation = _baseRot * Quaternion.Euler(sway, twist, 0f);
            }
        }
    }
}
