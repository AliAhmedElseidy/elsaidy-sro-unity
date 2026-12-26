using System;
using System.Collections.Generic;

namespace Elsaidy.Sro.World
{
    public struct MasteryDef
    {
        public string Id;
        public string Name;
        public string Race;
        public string Icon;

        public MasteryDef(string id, string name, string race, string icon)
        {
            Id = id; Name = name; Race = race; Icon = icon;
        }
    }

    public struct SkillDef
    {
        public string SkillId;
        public string GroupId;
        public string Name;
        public string Mastery;
        public int ReqMastery;
        public int SpCost;
        public string Icon;
        public float CooldownSec;

        public SkillDef(string skillId, string groupId, string name, string mastery, int reqMastery, int spCost, string icon, float cooldownSec = 3f)
        {
            SkillId = skillId; GroupId = groupId; Name = name; Mastery = mastery;
            ReqMastery = reqMastery; SpCost = spCost; Icon = icon; CooldownSec = cooldownSec;
        }
    }

    public struct MallItemDef
    {
        public string ItemId;
        public string Label;
        public int Jade;
        public int Qty;

        public MallItemDef(string itemId, string label, int jade, int qty = 1)
        {
            ItemId = itemId; Label = label; Jade = jade; Qty = qty;
        }
    }

    public struct ShopStockItem
    {
        public string ItemId;
        public string Label;
        public int PriceGold;

        public ShopStockItem(string itemId, string label, int priceGold)
        {
            ItemId = itemId; Label = label; PriceGold = priceGold;
        }
    }

    public struct TeleportDestDef
    {
        public string DestId;
        public string Label;
        public int CostGold;

        public TeleportDestDef(string destId, string label, int costGold)
        {
            DestId = destId; Label = label; CostGold = costGold;
        }
    }

    public struct MapPinDef
    {
        public string Id;
        public string Label;
        public string Kind; // "monster" | "npc" | "zone"
        public int Level;
        public float X;
        public float Z;

        public MapPinDef(string id, string label, string kind, int level, float x, float z)
        {
            Id = id; Label = label; Kind = kind; Level = level; X = x; Z = z;
        }
    }

    /// <summary>
    /// Static gameplay catalogs verified directly from /opt/sro-mobile/app/server/data/.
    /// </summary>
    [Serializable]
    public class ItemTooltipEntry
    {
        public string id;
        public string n;
        public int d;
        public int lvl;
        public string r;
        public string t;
        public string sl;
        public string rar;
        public int paMin;
        public int paMax;
        public int maMin;
        public int maMax;
        public float pd;
        public float md;
        public int blk;
        public int ar;
        public int pr;
        public int cr;
        public int dur;
        public float paAbs;
        public float maAbs;
        public float ppPa;
        public float ppMa;
        public float ppPd;
        public float ppMd;
        public float ppAbs;
        public int buy;
        public int sell;
        public string desc;
    }

    [Serializable]
    public class ItemTooltipCatalogDto
    {
        public int version;
        public ItemTooltipEntry[] items;
    }

    [Serializable]
    public class SkillNameEntry
    {
        public string k;
        public string n;
        public string kind; // "attack" | "buff" | "imbue" | "passive"
        public string el;   // "fire" | "cold" | "light" | "bicheon" | "heuksal" | "pacheon" | "force" | "eu"
    }

    [Serializable]
    public class SkillNamesCatalogDto
    {
        public int version;
        public int count;
        public SkillNameEntry[] skills;
    }

    public static class GameCatalogs
    {
        private static Dictionary<string, ItemTooltipEntry> _itemTooltipMap;
        private static bool _tooltipCatalogLoading;
        private static Dictionary<string, SkillNameEntry> _skillNameMap;
        private static bool _skillNameCatalogLoading;

        public static bool HasItemTooltipCatalog => _itemTooltipMap != null && _itemTooltipMap.Count > 0;
        public static bool HasSkillNamesCatalog => _skillNameMap != null && _skillNameMap.Count > 0;

        public static async System.Threading.Tasks.Task EnsureItemTooltipCatalogLoadedAsync(AssetCacheManager cache)
        {
            if (HasItemTooltipCatalog || _tooltipCatalogLoading || cache == null) return;
            _tooltipCatalogLoading = true;
            try
            {
                var dto = await cache.LoadJsonAsync<ItemTooltipCatalogDto>("data/items_tooltip_catalog.json");
                RegisterItemTooltips(dto);
            }
            catch { }
            finally { _tooltipCatalogLoading = false; }
        }

        public static void RegisterItemTooltips(ItemTooltipCatalogDto dto)
        {
            if (dto?.items == null || dto.items.Length == 0) return;
            var map = new Dictionary<string, ItemTooltipEntry>(dto.items.Length, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < dto.items.Length; i++)
            {
                var e = dto.items[i];
                if (e != null && !string.IsNullOrEmpty(e.id))
                    map[e.id] = e;
            }
            _itemTooltipMap = map;
        }

        public static async System.Threading.Tasks.Task EnsureSkillNamesCatalogLoadedAsync(AssetCacheManager cache)
        {
            if (HasSkillNamesCatalog || _skillNameCatalogLoading || cache == null) return;
            _skillNameCatalogLoading = true;
            try
            {
                var dto = await cache.LoadJsonAsync<SkillNamesCatalogDto>("data/skill_names_en.json");
                RegisterSkillNames(dto);
            }
            catch { }
            finally { _skillNameCatalogLoading = false; }
        }

        public static void RegisterSkillNames(SkillNamesCatalogDto dto)
        {
            if (dto?.skills == null || dto.skills.Length == 0) return;
            var map = new Dictionary<string, SkillNameEntry>(dto.skills.Length, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < dto.skills.Length; i++)
            {
                var e = dto.skills[i];
                if (e != null && !string.IsNullOrEmpty(e.k) && !string.IsNullOrEmpty(e.n))
                    map[e.k] = e;
            }
            _skillNameMap = map;
        }

        private static string StripTrailingRank(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            int idx = s.LastIndexOf('_');
            if (idx > 0 && idx < s.Length - 1)
            {
                bool allDigits = true;
                for (int i = idx + 1; i < s.Length; i++)
                    if (!char.IsDigit(s[i])) { allDigits = false; break; }
                if (allDigits) return s.Substring(0, idx);
            }
            return s;
        }

        public static bool TryGetSkillEntry(string idOrGroup, out SkillNameEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(idOrGroup) || _skillNameMap == null) return false;
            string raw = idOrGroup.Trim();
            if (_skillNameMap.TryGetValue(raw, out entry)) return true;
            string noRank = StripTrailingRank(raw);
            if (!string.Equals(noRank, raw, StringComparison.OrdinalIgnoreCase) && _skillNameMap.TryGetValue(noRank, out entry)) return true;
            return false;
        }

        public static string GetSkillDisplayName(string idOrGroup)
        {
            if (string.IsNullOrEmpty(idOrGroup)) return string.Empty;
            if (TryGetSkillEntry(idOrGroup, out var e) && !string.IsNullOrEmpty(e.n)) return e.n;
            string noRank = StripTrailingRank(idOrGroup.Trim());
            if (TryFindSkillByGroup(noRank, out var sd) && !string.IsNullOrEmpty(sd.Name)) return sd.Name;
            // Friendly fallback stripping raw ch_/eu_/_a suffixes
            string clean = noRank.Replace("ch_", "").Replace("eu_", "");
            if (clean.EndsWith("_a", StringComparison.OrdinalIgnoreCase) || clean.EndsWith("_b", StringComparison.OrdinalIgnoreCase)
                || clean.EndsWith("_c", StringComparison.OrdinalIgnoreCase) || clean.EndsWith("_d", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 2);
            return FormatItemName(clean);
        }

        public static string GetSkillKind(string idOrGroup)
        {
            if (TryGetSkillEntry(idOrGroup, out var e) && !string.IsNullOrEmpty(e.kind))
                return e.kind;
            string s = (idOrGroup ?? string.Empty).ToLowerInvariant();
            if (s.Contains("passive")) return "passive";
            if (s.Contains("gigongta") || s.Contains("imbue")) return "imbue";
            if (s.Contains("shield") || s.Contains("ganggi") || s.Contains("gongup") || s.Contains("gyeonggong") ||
                s.Contains("gwantong") || s.Contains("icewall") || s.Contains("wall") || s.Contains("hwabyeok") ||
                s.Contains("bingbyeok") || s.Contains("heal") || s.Contains("cure") || s.Contains("guard") ||
                s.Contains("buff") || s.Contains("speedup") || s.Contains("harmony") || s.Contains("cycle") || s.Contains("call"))
                return "buff";
            return "attack";
        }

        public static string GetMallItemDisplayName(MallItemDef it)
        {
            if (!string.IsNullOrEmpty(it.ItemId) && TryGetItemTooltip(it.ItemId, out var tt) && !string.IsNullOrEmpty(tt.n))
                return it.Qty > 1 ? $"{tt.n} x{it.Qty}" : tt.n;
            return !string.IsNullOrEmpty(it.Label) ? it.Label : GetItemDisplayName(it.ItemId);
        }

        public static bool TryGetItemTooltip(string itemId, out ItemTooltipEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(itemId) || _itemTooltipMap == null) return false;
            return _itemTooltipMap.TryGetValue(itemId.Trim(), out entry);
        }

        public static string GetItemDisplayName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            if (TryGetItemTooltip(itemId, out var e) && !string.IsNullOrEmpty(e.n))
                return e.n;
            return FormatItemName(itemId);
        }

        public static string FormatBlueOpt(int id, float value)
        {
            string val = Math.Abs(value - Math.Round(value)) < 0.001 ? $"{(int)Math.Round(value)}" : $"{value:0.#}";
            if ((id >= 11 && id <= 16) || (id >= 68 && id <= 73) || id == 357) return $"STR +{val}";
            if ((id >= 5 && id <= 10) || (id >= 74 && id <= 79) || id == 358) return $"INT +{val}";
            if ((id >= 17 && id <= 22) || (id >= 164 && id <= 169)) return $"Frostbite Resist +{val}%";
            if ((id >= 23 && id <= 28) || (id >= 170 && id <= 175)) return $"Electric Shock Resist +{val}%";
            if ((id >= 29 && id <= 34) || (id >= 176 && id <= 181)) return $"Burn Resist +{val}%";
            if ((id >= 35 && id <= 40) || (id >= 182 && id <= 187)) return $"Poison Resist +{val}%";
            if ((id >= 41 && id <= 46) || (id >= 188 && id <= 193)) return $"Zombie Resist +{val}%";
            if ((id >= 47 && id <= 52) || (id >= 194 && id <= 199)) return $"Immortal ({val} time(s))";
            if ((id >= 53 && id <= 58) || (id >= 200 && id <= 205)) return $"Steady ({val} time(s))";
            if ((id >= 59 && id <= 64) || (id >= 206 && id <= 211) || id == 363) return $"Lucky ({val} time(s))";
            if ((id >= 80 && id <= 91) || id == 362) return $"Durability +{val}%";
            if (id >= 92 && id <= 103) return $"Attack Rate +{val}%";
            if (id >= 104 && id <= 115) return $"Block Ratio +{val}";
            if (id >= 116 && id <= 127) return $"Parry Critical +{val}";
            if ((id >= 128 && id <= 139) || id == 359) return $"Parry Rate +{val}%";
            if ((id >= 140 && id <= 151) || id == 360) return $"HP +{val}";
            if ((id >= 152 && id <= 163) || id == 361) return $"MP +{val}";
            if (id >= 212 && id <= 223) return $"Astral ({val} time(s))";
            if (id >= 257 && id <= 268) return $"Critical +{val}";
            if (id >= 269 && id <= 280) return $"Blocking Rate +{val}";
            if (id == 246 || (id >= 364 && id <= 366)) return $"STR +{val} (Avatar)";
            if (id == 247 || (id >= 367 && id <= 369)) return $"INT +{val} (Avatar)";
            if (id == 250) return $"HP +{val} (Avatar)";
            if (id == 251) return $"MP +{val} (Avatar)";
            if (id >= 373 && id <= 376) return $"Lucky +{val}% (Avatar)";
            if (id == 248) return $"Attack Rate +{val}% (Avatar)";
            if (id == 249) return $"Parry Rate +{val}% (Avatar)";
            return $"Magic Option #{id} +{val}";
        }
        public static readonly MasteryDef[] Masteries =
        {
            new MasteryDef("bicheon", "Bicheon", "chinese", "sro_mastery_bicheon"),
            new MasteryDef("heuksal", "Heuksal", "chinese", "sro_mastery_heuksal"),
            new MasteryDef("pacheon", "Pacheon", "chinese", "sro_mastery_pacheon"),
            new MasteryDef("cold", "Cold", "chinese", "sro_mastery_cold"),
            new MasteryDef("lightning", "Lightning", "chinese", "sro_mastery_lightning"),
            new MasteryDef("fire", "Fire", "chinese", "sro_mastery_fire"),
            new MasteryDef("force", "Force", "chinese", "sro_mastery_force"),
            new MasteryDef("warrior", "Warrior", "european", "sro_mastery_warrior"),
            new MasteryDef("wizard", "Wizard", "european", "sro_mastery_wizard"),
            new MasteryDef("rogue", "Rogue", "european", "sro_mastery_rogue"),
            new MasteryDef("warlock", "Warlock", "european", "sro_mastery_warlock"),
            new MasteryDef("bard", "Bard", "european", "sro_mastery_bard"),
            new MasteryDef("cleric", "Cleric", "european", "sro_mastery_cleric")
        };

        public static readonly SkillDef[] StarterSkills =
        {
            // Chinese
            new SkillDef("sword_smash_a_1", "sword_smash_a", "Strike Smash", "bicheon", 5, 2, "sro_sword_smash_a", 3f),
            new SkillDef("sword_chain_a_1", "sword_chain_a", "Illusion Chain", "bicheon", 7, 5, "sro_sword_chain_a", 4f),
            new SkillDef("sword_shield_a_1", "sword_shield_a", "Castle Shield", "bicheon", 10, 9, "sro_sword_shield_a", 5f),
            new SkillDef("sword_geomgi_a_1", "sword_geomgi_a", "Soul Cut Blade", "bicheon", 14, 21, "sro_sword_geomgi_a", 4f),

            new SkillDef("spear_pierce_a_1", "spear_pierce_a", "Wolf Bite Spear", "heuksal", 5, 2, "sro_spear_pierce_a", 3f),
            new SkillDef("spear_spin_a_1", "spear_spin_a", "Bloody Fan Storm", "heuksal", 7, 5, "sro_spear_spin_a", 4f),
            new SkillDef("spear_frontarea_a_1", "spear_frontarea_a", "Dancing Demon", "heuksal", 10, 9, "sro_spear_frontarea_a", 4f),
            new SkillDef("spear_stun_a_1", "spear_stun_a", "Soul Spear - Move", "heuksal", 14, 21, "sro_spear_stun_a", 5f),

            new SkillDef("bow_critical_a_1", "bow_critical_a", "Anti Devil Bow", "pacheon", 5, 2, "sro_bow_critical_a", 3f),
            new SkillDef("bow_chain_a_1", "bow_chain_a", "2 Arrow Combo", "pacheon", 7, 5, "sro_bow_chain_a", 4f),
            new SkillDef("bow_call_a_1", "bow_call_a", "White Hawk", "pacheon", 10, 9, "sro_bow_call_a", 12f),
            new SkillDef("bow_pierce_a_1", "bow_pierce_a", "Autumn Wind", "pacheon", 14, 21, "sro_bow_pierce_a", 4f),

            new SkillDef("cold_gigongta_a_1", "cold_gigongta_a", "Ice River Force", "cold", 5, 2, "sro_cold_gigongta_a", 6f),
            new SkillDef("cold_ganggi_a_1", "cold_ganggi_a", "Weak Guard Ice", "cold", 8, 6, "sro_cold_ganggi_a", 8f),
            new SkillDef("cold_gigongjang_a_1", "cold_gigongjang_a", "Cold Wave", "cold", 12, 15, "sro_cold_gigongjang_a", 4f),
            new SkillDef("cold_passive_a_1", "cold_passive_a", "Cold Armor", "cold", 10, 9, "sro_cold_passive_a", 0f),

            new SkillDef("lightning_gigongta_a_1", "lightning_gigongta_a", "Thunder Tiger", "lightning", 5, 2, "sro_lightning_gigongta_a", 6f),
            new SkillDef("lightning_gwantong_a_1", "lightning_gwantong_a", "Piercing Force", "lightning", 8, 6, "sro_lightning_gwantong_a", 10f),
            new SkillDef("lightning_gyeonggong_a_1", "lightning_gyeonggong_a", "Grass Walk", "lightning", 12, 15, "sro_lightning_gyeonggong_a", 12f),
            new SkillDef("lightning_passive_a_1", "lightning_passive_a", "Heaven's Force", "lightning", 10, 9, "sro_lightning_passive_a", 0f),

            new SkillDef("fire_gigongta_a_1", "fire_gigongta_a", "River Fire Force", "fire", 5, 2, "sro_fire_gigongta_a", 6f),
            new SkillDef("fire_shield_a_1", "fire_shield_a", "Fire Shield", "fire", 8, 6, "sro_fire_shield_a", 10f),
            new SkillDef("fire_gongup_a_1", "fire_gongup_a", "Flame Body", "fire", 12, 15, "sro_fire_gongup_a", 12f),
            new SkillDef("fire_passive_a_1", "fire_passive_a", "Flame Devil", "fire", 10, 9, "sro_fire_passive_a", 0f),

            new SkillDef("water_selfheal_a_1", "water_selfheal_a", "Self Breathe Heal", "force", 5, 2, "sro_water_selfheal_a", 5f),
            new SkillDef("water_cure_a_1", "water_cure_a", "Force Cure", "force", 8, 6, "sro_water_cure_a", 6f),
            new SkillDef("water_heal_a_1", "water_heal_a", "Medical Hand", "force", 12, 15, "sro_water_heal_a", 5f),
            new SkillDef("water_passive_a_1", "water_passive_a", "Force Increasing", "force", 10, 9, "sro_water_passive_a", 0f),

            // European
            new SkillDef("warrior_onehanda_strike_a_1", "warrior_onehanda_strike_a", "Slash", "warrior", 4, 2, "sro_warrior_onehanda_strike_a", 3f),
            new SkillDef("warrior_shieldp_attack_a_1", "warrior_shieldp_attack_a", "One-Hand Arms", "warrior", 4, 2, "sro_warrior_shieldp_attack_a", 0f),
            new SkillDef("warrior_shieldp_defense_a_1", "warrior_shieldp_defense_a", "Power Shield", "warrior", 6, 4, "sro_warrior_shieldp_defense_a", 0f),
            new SkillDef("warrior_frenzya_tount_a_1", "warrior_frenzya_tount_a", "Taunting Target", "warrior", 10, 9, "sro_warrior_frenzya_tount_a", 6f),

            new SkillDef("wizard_spiritp_fire_a_1", "wizard_spiritp_fire_a", "Fire Spirit", "wizard", 4, 2, "sro_wizard_spiritp_fire_a", 0f),
            new SkillDef("wizard_spiritp_cold_a_1", "wizard_spiritp_cold_a", "Cold Spirit", "wizard", 4, 2, "sro_wizard_spiritp_cold_a", 0f),
            new SkillDef("wizard_spiritp_earth_a_1", "wizard_spiritp_earth_a", "Earth Spirit", "wizard", 4, 2, "sro_wizard_spiritp_earth_a", 0f),
            new SkillDef("wizard_spiritp_psychic_a_1", "wizard_spiritp_psychic_a", "Lightning Spirit", "wizard", 4, 2, "sro_wizard_spiritp_psychic_a", 0f),

            new SkillDef("rog_bowp_damage_a_1", "rog_bowp_damage_a", "Crossbow Power", "rogue", 4, 2, "sro_rog_bowp_damage_a", 0f),
            new SkillDef("rog_bowp_range_a_1", "rog_bowp_range_a", "Wide Sight", "rogue", 10, 9, "sro_rog_bowp_range_a", 0f),
            new SkillDef("rog_poisona_blade_a_1", "rog_poisona_blade_a", "Poison Weapons", "rogue", 14, 21, "sro_rog_poisona_blade_a", 10f),
            new SkillDef("rog_stealtha_change_a_1", "rog_stealtha_change_a", "Scorn", "rogue", 15, 24, "sro_rog_stealtha_change_a", 8f),

            new SkillDef("warlock_dota_burn_a_1", "warlock_dota_burn_a", "Blaze", "warlock", 4, 2, "sro_warlock_dota_burn_a", 4f),
            new SkillDef("warlock_mindp_damage_a_1", "warlock_mindp_damage_a", "Dark Seed", "warlock", 4, 2, "sro_warlock_mindp_damage_a", 0f),
            new SkillDef("warlock_dota_poison_a_1", "warlock_dota_poison_a", "Toxin", "warlock", 10, 9, "sro_warlock_dota_poison_a", 5f),
            new SkillDef("warlock_razea_physical_a_1", "warlock_razea_physical_a", "Physical Raze", "warlock", 12, 15, "sro_warlock_razea_physical_a", 6f),

            new SkillDef("bard_battlaa_damage_a_1", "bard_battlaa_damage_a", "Horror Chord", "bard", 4, 2, "sro_bard_battlaa_damage_a", 3f),
            new SkillDef("bard_musicp_attpoint_a_1", "bard_musicp_attpoint_a", "Vibration", "bard", 4, 2, "sro_bard_musicp_attpoint_a", 0f),
            new SkillDef("bard_speedupa_mspeed_a_1", "bard_speedupa_mspeed_a", "Moving March", "bard", 10, 9, "sro_bard_speedupa_mspeed_a", 12f),
            new SkillDef("bard_musicp_range_a_1", "bard_musicp_range_a", "Echo", "bard", 10, 9, "sro_bard_musicp_range_a", 0f),

            new SkillDef("cleric_battlea_cross_a_1", "cleric_battlea_cross_a", "Trial Cross", "cleric", 4, 2, "sro_cleric_battlea_cross_a", 3f),
            new SkillDef("cleric_heala_target_a_1", "cleric_heala_target_a", "Healing", "cleric", 4, 2, "sro_cleric_heala_target_a", 4f),
            new SkillDef("cleric_praisep_damage_a_1", "cleric_praisep_damage_a", "Heavenly Rage", "cleric", 4, 2, "sro_cleric_praisep_damage_a", 0f),
            new SkillDef("cleric_rebirtha_target_a_1", "cleric_rebirtha_target_a", "Reverse", "cleric", 10, 9, "sro_cleric_rebirtha_target_a", 15f)
        };

        public static readonly string[] MallTabNames = { "Avatars", "Pets", "Boosts", "Consumables", "Alchemy" };

        public static readonly Dictionary<string, MallItemDef[]> MallTabs = new Dictionary<string, MallItemDef[]>
        {
            ["Avatars"] = new[]
            {
                new MallItemDef("avatar_pirate_dress", "Pirate Dress", 800),
                new MallItemDef("avatar_pirate_hat", "Pirate Hat", 350),
                new MallItemDef("avatar_pirate_attach", "Pirate Accessory", 250),
                new MallItemDef("avatar_admiral_dress", "Admiral Dress", 800),
                new MallItemDef("avatar_admiral_hat", "Admiral Hat", 350),
                new MallItemDef("avatar_admiral_attach", "Admiral Accessory", 250),
                new MallItemDef("avatar_halloween_dress", "Wizard Costume", 800),
                new MallItemDef("avatar_halloween_hat", "Wizard Hat", 350),
                new MallItemDef("avatar_halloween_attach", "Wizard Broom", 250),
                new MallItemDef("avatar_carnival_dress", "Carnival Dress", 800),
                new MallItemDef("avatar_carnival_hat", "Carnival Hat", 350),
                new MallItemDef("avatar_carnival_hat2", "Carnival Hat II", 350),
                new MallItemDef("avatar_carnival_attach", "Carnival Attach", 250),
                new MallItemDef("avatar_ch_wedding_dress", "Imperial Robe", 800),
                new MallItemDef("avatar_ch_wedding_hat", "Imperial Crown", 350),
                new MallItemDef("avatar_eu_wedding_dress", "Wedding Tuxedo", 800),
                new MallItemDef("avatar_eu_wedding_hat", "Glengarry Hat", 350),
                new MallItemDef("avatar_turkey_dress", "Turkey Dress", 800),
                new MallItemDef("avatar_turkey_hat", "Turkey Hat", 350),
                new MallItemDef("avatar_angel_wing_dress_dress", "Angel Wings", 1400),
                new MallItemDef("avatar_devil_wing_dress_dress", "Devil Wings", 1400)
            },
            ["Pets"] = new[]
            {
                new MallItemDef("pet_rabbit_scroll", "Rabbit Grab Pet", 250),
                new MallItemDef("pet_cat_scroll", "Cat Grab Pet", 450),
                new MallItemDef("pet_monkey_scroll", "Monkey Grab Pet", 700),
                new MallItemDef("pet_goldpig_scroll", "Gold Pig Pet", 990),
                new MallItemDef("pet_wolf_white_flute", "White Wolf", 1200)
            },
            ["Boosts"] = new[]
            {
                new MallItemDef("stat_reset_scroll", "Stat Reset Scroll", 100),
                new MallItemDef("mastery_reset_scroll", "Mastery Reset", 100),
                new MallItemDef("repair_hammer", "Repair Hammer", 30),
                new MallItemDef("storage_expansion", "Storage Expand", 100),
                new MallItemDef("carrier_expansion", "Carrier Expand", 150),
                new MallItemDef("profession_scroll_enchanter", "Enchanter Scroll", 300),
                new MallItemDef("profession_scroll_handyman", "Handyman Scroll", 300),
                new MallItemDef("auctioneer", "Auctioneer Pass", 150)
            },
            ["Consumables"] = new[]
            {
                new MallItemDef("hp_potion_05", "HP Pot XL x2000", 1, 2000),
                new MallItemDef("mp_potion_05", "MP Pot XL x2000", 1, 2000),
                new MallItemDef("pill_universal_05", "Uni Pill x1000", 1, 1000),
                new MallItemDef("reverse_return_scroll", "Reverse Return Scroll x10", 20, 10)
            },
            ["Alchemy"] = Array.Empty<MallItemDef>()
        };

        public static readonly Dictionary<string, ShopStockItem[]> JanganShops = new Dictionary<string, ShopStockItem[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["npc_merchant_wang"] = new[]
            {
                new ShopStockItem("hp_potion_01", "HP Pot (XS)", 40),
                new ShopStockItem("hp_potion_02", "HP Pot (S)", 110),
                new ShopStockItem("hp_potion_03", "HP Pot (M)", 240),
                new ShopStockItem("hp_potion_04", "HP Pot (L)", 420),
                new ShopStockItem("hp_potion_05", "HP Pot (XL)", 680),
                new ShopStockItem("mp_potion_01", "MP Pot (XS)", 40),
                new ShopStockItem("mp_potion_02", "MP Pot (S)", 110),
                new ShopStockItem("mp_potion_03", "MP Pot (M)", 240),
                new ShopStockItem("mp_potion_04", "MP Pot (L)", 420),
                new ShopStockItem("mp_potion_05", "MP Pot (XL)", 680)
            },
            ["npc_ch_smith"] = new[]
            {
                new ShopStockItem("sword01", "Copper Sword", 890),
                new ShopStockItem("sword02", "Bronze Sword", 2100),
                new ShopStockItem("blade01", "Steel Blade", 890),
                new ShopStockItem("blade02", "Heavy Blade", 2100),
                new ShopStockItem("spear01", "Wooden Spear", 950),
                new ShopStockItem("glavie01", "Iron Glavie", 950),
                new ShopStockItem("bow01", "Short Bow", 920),
                new ShopStockItem("shield01", "Wood Shield", 600)
            },
            ["npc_ch_armor"] = new[]
            {
                new ShopStockItem("heavy01_head", "Heavy Helm 1", 700),
                new ShopStockItem("heavy01_chest", "Heavy Mail 1", 1100),
                new ShopStockItem("heavy01_pants", "Heavy Legs 1", 900),
                new ShopStockItem("light01_chest", "Protector 1", 950),
                new ShopStockItem("clothes01_chest", "Garment 1", 850),
                new ShopStockItem("clothes01_pants", "Trousers 1", 720)
            },
            ["npc_ch_accessory"] = new[]
            {
                new ShopStockItem("ring01", "Copper Ring", 1200),
                new ShopStockItem("earring01", "Copper Earring", 1200),
                new ShopStockItem("necklace01", "Copper Neck", 1400)
            }
        };

        public static readonly Dictionary<string, TeleportDestDef[]> JanganTeleporters = new Dictionary<string, TeleportDestDef[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["gate_ch"] = new[]
            {
                new TeleportDestDef("gate_wc", "Donwhang", 5000),
                new TeleportDestDef("dest_jg_town", "Jangan Town", 0),
                new TeleportDestDef("dest_jg_cave", "Jangan Cave (Stronghold)", 1000),
                new TeleportDestDef("dest_dw_cave", "Donwhang Cave (Tarim Basin)", 2500)
            },
            ["gate_wc"] = new[]
            {
                new TeleportDestDef("gate_ch", "Jangan", 5000),
                new TeleportDestDef("gate_kt", "Hotan", 5000),
                new TeleportDestDef("dest_dw_town", "Donwhang Town", 0),
                new TeleportDestDef("dest_jg_cave", "Jangan Cave (Stronghold)", 2500),
                new TeleportDestDef("dest_dw_cave", "Donwhang Cave (Tarim Basin)", 1000)
            },
            ["gate_npc_ch_ferry"] = new[] { new TeleportDestDef("gate_npc_wc_ferry", "Western China East Ferry", 500) },
            ["gate_npc_ch_ferry2"] = new[] { new TeleportDestDef("gate_npc_wc_ferry2", "Western West Ferry", 500) },
            ["gate_npc_wc_ferry"] = new[] { new TeleportDestDef("gate_npc_ch_ferry", "China East Ferry", 500) },
            ["gate_npc_wc_ferry2"] = new[] { new TeleportDestDef("gate_npc_ch_ferry2", "China West Ferry", 500) },
            ["gate_npc_wc_ferry3"] = new[] { new TeleportDestDef("gate_npc_kt_ferry2", "Hotan East Ferry", 500) },
            ["gate_npc_wc_ferry4"] = new[] { new TeleportDestDef("gate_npc_kt_ferry3", "Hotan South Ferry", 500) },
            ["gate_npc_ch_soldier_ea2"] = new[]
            {
                new TeleportDestDef("gate_npc_ch_soldier_em1", "Jangan Palace Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_so1", "Jangan South Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_we1", "Jangan West Gate", 0)
            },
            ["gate_npc_ch_soldier_em1"] = new[]
            {
                new TeleportDestDef("gate_npc_ch_soldier_ea2", "Jangan East Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_so1", "Jangan South Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_we1", "Jangan West Gate", 0)
            },
            ["gate_npc_ch_soldier_so1"] = new[]
            {
                new TeleportDestDef("gate_npc_ch_soldier_em1", "Jangan Palace Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_ea2", "Jangan East Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_we1", "Jangan West Gate", 0)
            },
            ["gate_npc_ch_soldier_we1"] = new[]
            {
                new TeleportDestDef("gate_npc_ch_soldier_em1", "Jangan Palace Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_ea2", "Jangan East Gate", 0),
                new TeleportDestDef("gate_npc_ch_soldier_so1", "Jangan South Gate", 0)
            }
        };

        // Verified Jangan monster spots from /opt/sro-mobile/app/server/data/spawns.json
        public static readonly MapPinDef[] JanganMonsterPins =
        {
            new MapPinDef("mob_mangyang", "Mangyang", "monster", 1, 10202f, 1787f),
            new MapPinDef("mob_bigeyeghost_clon", "Small-eyed Ghost", "monster", 2, 10063f, 808f),
            new MapPinDef("mob_bigeyeghost", "Big-eyed Ghost", "monster", 3, 8834f, 287f),
            new MapPinDef("mob_gyo_clon", "Old Weasel", "monster", 4, 10284f, 1499f),
            new MapPinDef("mob_gyo", "Weasel", "monster", 5, 10129f, 2008f),
            new MapPinDef("mob_waterghost", "Water Ghost", "monster", 7, 9939f, 728f),
            new MapPinDef("mob_stoneghost", "Stone Ghost", "monster", 9, 10762f, 642f),
            new MapPinDef("mob_yeoha", "Yeoha", "monster", 10, 8456f, 2128f),
            new MapPinDef("mob_bandit_clon", "Bandit", "monster", 11, 8493f, 143f),
            new MapPinDef("mob_tiger_clon", "Tiger", "monster", 13, 8339f, 1566f)
        };

        // Verified Jangan NPC coordinates from npcshops.json & teleporters.json
        public static readonly MapPinDef[] JanganNpcPins =
        {
            new MapPinDef("gate_npc_ch_soldier_em1", "Soldier Choiyoung [TP]", "npc", 0, 9655f, 1725f),
            new MapPinDef("npc_merchant_wang", "Herbalist Yangyun", "npc", 0, 9742f, 1651f),
            new MapPinDef("npc_ch_smith", "Blacksmith Chulsan", "npc", 0, 9554f, 1651f),
            new MapPinDef("npc_ch_armor", "Armor Trader Mrs Jang", "npc", 0, 9554f, 1603f),
            new MapPinDef("npc_ch_accessory", "Accessory Jinjin", "npc", 0, 9753f, 1602f),
            new MapPinDef("npc_ch_warehouse", "Storage-Keeper Wan", "npc", 0, 9651f, 1588f),
            new MapPinDef("gate_ch", "Jangan Gate [TP]", "npc", 0, 9693f, 1646f)
        };

        // Cap 80 World Zones overview
        public static readonly MapPinDef[] WorldZones =
        {
            new MapPinDef("jangan_province", "Jangan (Lv.1-20)", "zone", 1, 9650f, 1520f),
            new MapPinDef("donwhang_province", "Donwhang (Lv.21-42)", "zone", 21, 5000f, 1600f),
            new MapPinDef("hotan_province", "Hotan (Lv.43-60)", "zone", 43, -1000f, 900f),
            new MapPinDef("samarkand_province", "Samarkand / Takla (61-80)", "zone", 61, -8500f, 2900f)
        };

        public static bool TryFindSkillByGroup(string groupId, out SkillDef def)
        {
            for (int i = 0; i < StarterSkills.Length; i++)
            {
                if (string.Equals(StarterSkills[i].GroupId, groupId, StringComparison.OrdinalIgnoreCase))
                {
                    def = StarterSkills[i];
                    return true;
                }
            }
            def = default;
            return false;
        }

        public static bool ResolveWeaponGlb(string weaponIdOrItemId, out string relPath)
        {
            relPath = null;
            if (string.IsNullOrEmpty(weaponIdOrItemId)) return false;

            string id = weaponIdOrItemId.ToLowerInvariant().Trim();
            string folder = "items/weapons";
            if (id.StartsWith("eu_"))
            {
                folder = "items_eu/weapons";
                id = id.Substring(3);
            }

            // Strip trailing tier/seal suffixes (_b, _c, _bronze, _silver, _gold, _rare)
            int digitIdx = -1;
            for (int i = 0; i < id.Length; i++)
            {
                if (char.IsDigit(id[i])) { digitIdx = i; break; }
            }

            string file;
            if (digitIdx > 0)
            {
                string baseName = id.Substring(0, digitIdx).TrimEnd('_');
                int numEnd = digitIdx;
                while (numEnd < id.Length && char.IsDigit(id[numEnd])) numEnd++;
                string deg = id.Substring(digitIdx, numEnd - digitIdx);
                if (deg.Length == 1) deg = "0" + deg;
                file = $"{baseName}_{deg}";
            }
            else
            {
                file = $"{id}_01";
            }

            relPath = $"{folder}/{file}.glb";
            return true;
        }

        public static bool ResolveGearGlb(string itemId, string gender, out string relPath, out string[] hidesParts)
        {
            relPath = null;
            hidesParts = null;
            if (string.IsNullOrEmpty(itemId)) return false;

            string id = itemId.ToLowerInvariant().Trim();
            string g = string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase) ? "w" : "m";

            // 1. Avatars (items/avatars/<set>/{dress|hat|hat2|attach}_{m|w}.glb)
            if (id.StartsWith("avatar_"))
            {
                string rest = id.Substring("avatar_".Length);
                if (rest.EndsWith("_dress"))
                {
                    string set = rest.Substring(0, rest.Length - "_dress".Length);
                    relPath = $"items/avatars/{set}/dress_{g}.glb";
                    if (set == "pirate" || set == "carnival" || set == "halloween")
                        hidesParts = new[] { "torso_upper", "torso_lower", "pelvis", "thigh", "calf", "arm_upper", "arm_lower" };
                    else
                        hidesParts = new[] { "torso_upper", "torso_lower", "pelvis", "thigh", "calf", "arm_upper" };
                    return true;
                }
                if (rest.EndsWith("_hat2"))
                {
                    string set = rest.Substring(0, rest.Length - "_hat2".Length);
                    relPath = $"items/avatars/{set}/hat2_{g}.glb";
                    hidesParts = new[] { "hair" };
                    return true;
                }
                if (rest.EndsWith("_hat"))
                {
                    string set = rest.Substring(0, rest.Length - "_hat".Length);
                    relPath = $"items/avatars/{set}/hat_{g}.glb";
                    hidesParts = new[] { "hair" };
                    return true;
                }
                if (rest.EndsWith("_attach"))
                {
                    string set = rest.Substring(0, rest.Length - "_attach".Length);
                    relPath = $"items/avatars/{set}/attach_{g}.glb";
                    hidesParts = Array.Empty<string>();
                    return true;
                }
                return false;
            }

            // 2. Armor sets (heavy/light/clothes 01..09)
            string baseFolder = "items";
            if (id.StartsWith("eu_"))
            {
                baseFolder = "items_eu";
                id = id.Substring(3);
            }

            string[] classes = { "heavy", "light", "clothes", "robe" };
            for (int c = 0; c < classes.Length; c++)
            {
                string cls = classes[c];
                if (!id.StartsWith(cls)) continue;
                int afterCls = cls.Length;
                while (afterCls < id.Length && id[afterCls] == '_') afterCls++;
                int degEnd = afterCls;
                while (degEnd < id.Length && char.IsDigit(id[degEnd])) degEnd++;
                if (degEnd == afterCls) return false;
                string deg = id.Substring(afterCls, degEnd - afterCls);
                if (deg.Length == 1) deg = "0" + deg;
                string tail = id.Substring(degEnd).TrimStart('_');

                string partFile = null;
                if (tail.StartsWith("head") || tail == "ha" || tail.StartsWith("ha_")) { partFile = "ha"; hidesParts = new[] { "hair" }; }
                else if (tail.StartsWith("shoulder") || tail == "sa" || tail.StartsWith("sa_")) { partFile = "sa"; hidesParts = Array.Empty<string>(); }
                else if (tail.StartsWith("chest") || tail == "ba" || tail.StartsWith("ba_")) { partFile = "ba"; hidesParts = new[] { "torso_upper", "torso_lower", "arm_upper" }; }
                else if (tail.StartsWith("gloves") || tail == "aa" || tail.StartsWith("aa_")) { partFile = "aa"; hidesParts = new[] { "arm_lower" }; }
                else if (tail.StartsWith("pants") || tail == "la" || tail.StartsWith("la_")) { partFile = "la"; hidesParts = new[] { "pelvis", "thigh" }; }
                else if (tail.StartsWith("boots") || tail == "fa" || tail.StartsWith("fa_")) { partFile = "fa"; hidesParts = new[] { "calf" }; }

                if (partFile != null)
                {
                    relPath = $"{baseFolder}/{cls}_{deg}/{partFile}_{g}.glb";
                    return true;
                }
            }
            return false;
        }

        public static string ResolveItemIconPath(string itemId, string gender)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            string id = itemId.ToLowerInvariant().Trim();
            string g = string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase) ? "w" : "m";

            // Strip tier/seal suffixes (_b, _c, _bronze, _silver, _gold, _rare)
            string[] suffixes = { "_bronze", "_silver", "_gold", "_rare", "_b", "_c" };
            for (int i = 0; i < suffixes.Length; i++)
            {
                if (id.EndsWith(suffixes[i]))
                {
                    id = id.Substring(0, id.Length - suffixes[i].Length);
                    break;
                }
            }

            bool isWearable = id.StartsWith("avatar_") ||
                              id.Contains("heavy0") || id.Contains("light0") || id.Contains("clothes0") || id.Contains("robe0");
            return isWearable ? $"icons/sro_item_{id}_{g}.png" : $"icons/sro_item_{id}.png";
        }

        public static string GetUniqueDisplayName(string monsterId)
        {
            switch ((monsterId ?? string.Empty).ToLowerInvariant())
            {
                case "mob_tigerwoman": return "Tiger Girl";
                case "mob_uruchi": return "Uruchi";
                case "mob_isyutaru": return "Isyutaru";
                case "mob_bonelord": return "Lord Yarkan";
                case "mob_kerberos": return "Cerberus";
                case "mob_ivy": return "Captain Ivy";
                default: return FormatItemName(monsterId);
            }
        }

        public static string GetZoneDisplayName(string zoneId)
        {
            switch ((zoneId ?? string.Empty).ToLowerInvariant())
            {
                case "jangan_province": return "Jangan";
                case "donwhang_province": return "Donwhang";
                case "hotan_province": return "Hotan";
                case "europe_province": return "Constantinople";
                case "samarkand_province": return "Samarkand";
                default: return FormatItemName(zoneId);
            }
        }

        public static readonly MapPinDef[] DonwhangNpcPins =
        {
            new MapPinDef("npc_wc_smith", "Blacksmith (DW)", "npc", 0, 5364f, 3063f),
            new MapPinDef("npc_wc_armor", "Protector Shop (DW)", "npc", 0, 5363f, 3015f),
            new MapPinDef("npc_wc_potion", "Potion Shop (DW)", "npc", 0, 5274f, 3050f),
            new MapPinDef("npc_wc_accessory", "Accessory Shop (DW)", "npc", 0, 5268f, 2991f),
            new MapPinDef("npc_wc_horse", "Stable Keeper (DW)", "npc", 0, 5396f, 3128f),
            new MapPinDef("npc_wc_warehouse", "Storage Keeper (DW)", "npc", 0, 5373f, 2985f),
            new MapPinDef("npc_wc_special", "Special Trader (DW)", "npc", 0, 5243f, 3114f)
        };

        public static readonly MapPinDef[] DonwhangMonsterPins =
        {
            new MapPinDef("mob_devilbug", "Devil Bug", "monster", 22, 7263f, 3221f),
            new MapPinDef("mob_earthghost", "Earth Ghost", "monster", 26, 4800f, 3600f),
            new MapPinDef("mob_blackrobber", "Black Robber", "monster", 30, 4250f, 2650f),
            new MapPinDef("mob_demonhorse", "Demon Horse", "monster", 34, 3485f, 688f),
            new MapPinDef("mob_deserttrunkz", "Desert Trunk", "monster", 36, 4082f, -136f)
        };

        public static bool IsStorageNpcId(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return false;
            string low = npcId.ToLowerInvariant();
            return low.Contains("warehouse") || low.Contains("bank");
        }

        public static string NormalizeStorageNpcId(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return "npc_ch_warehouse";
            string low = npcId.ToLowerInvariant();
            if (low == "npc_ch_warehouse_w" || low.StartsWith("npc_ch_warehouse")) return "npc_ch_warehouse";
            if (low.StartsWith("npc_wc_warehouse")) return "npc_wc_warehouse";
            if (low.StartsWith("npc_kt_warehouse")) return "npc_kt_warehouse";
            if (low.StartsWith("npc_eu_warehouse")) return "npc_eu_warehouse";
            if (low.StartsWith("npc_ca_warehouse")) return "npc_ca_warehouse";
            return npcId;
        }

        public static bool IsEnhanceableEquipment(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (TryGetItemTooltip(itemId, out var e) && !string.IsNullOrEmpty(e.t))
            {
                string t = e.t.ToLowerInvariant();
                if (t == "weapon" || t == "shield" || t == "armor" || t == "accessory") return true;
                if (t == "avatar" || t == "consumable" || t == "elixir" || t == "powder" || t == "petscroll" || t == "mount" || t == "growthpetflute") return false;
            }
            string id = itemId.ToLowerInvariant();
            return id.StartsWith("sword") || id.StartsWith("blade") || id.StartsWith("spear") || id.StartsWith("glavie") ||
                   id.StartsWith("bow") || id.StartsWith("shield") || id.StartsWith("heavy") || id.StartsWith("light") ||
                   id.StartsWith("clothes") || id.StartsWith("robe") || id.StartsWith("eu_") ||
                   id.StartsWith("ring") || id.StartsWith("earring") || id.StartsWith("necklace");
        }

        public static bool IsEquippableItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (TryGetItemTooltip(itemId, out var e) && !string.IsNullOrEmpty(e.t))
            {
                string t = e.t.ToLowerInvariant();
                return t == "weapon" || t == "shield" || t == "armor" || t == "accessory" || t == "avatar";
            }
            string lo = itemId.ToLowerInvariant();
            return lo.StartsWith("avatar_") || IsEnhanceableEquipment(itemId);
        }

        /// <summary>
        /// Maps itemId to server KUSAM_YUVALARI index (0..14):
        /// 0 weapon, 1 shield, 2 head, 3 shoulder, 4 chest, 5 gloves, 6 pants, 7 boots,
        /// 8 avatarDress, 9 avatarHat, 10 avatarAttach, 11 earring, 12 necklace, 13 ringL, 14 ringR.
        /// </summary>
        public static int ResolveEquipSlotIndex(string itemId, out bool isRing)
        {
            isRing = false;
            if (string.IsNullOrEmpty(itemId)) return -1;
            if (TryGetItemTooltip(itemId, out var e) && !string.IsNullOrEmpty(e.sl))
            {
                switch (e.sl)
                {
                    case "weapon": return 0;
                    case "shield": return 1;
                    case "head": return 2;
                    case "shoulder": return 3;
                    case "chest": return 4;
                    case "gloves": return 5;
                    case "pants": return 6;
                    case "boots": return 7;
                    case "avatarDress": return 8;
                    case "avatarHat": return 9;
                    case "avatarAttach": return 10;
                    case "earring": return 11;
                    case "necklace": return 12;
                    case "ring": isRing = true; return 13;
                }
            }
            string lo = itemId.ToLowerInvariant();
            if (lo.StartsWith("avatar_"))
            {
                // Run #39 Bug 1b/5c: Check _dress BEFORE "wing" so avatar_angel/devil_wing_dress_dress maps to slot 8 (avatarDress), NOT slot 10!
                if (lo.EndsWith("_dress") || lo.Contains("_dress_")) return 8;
                if (lo.Contains("hat") || lo.Contains("helm") || lo.Contains("cap") || lo.Contains("crown")) return 9;
                if (lo.Contains("attach") || lo.Contains("wing")) return 10;
                return 8;
            }
            if (lo.Contains("shield")) return 1;
            if (lo.Contains("earring") || lo.Contains("_ear")) return 11;
            if (lo.Contains("necklace") || lo.Contains("_neck")) return 12;
            if (lo.Contains("ring")) { isRing = true; return 13; }
            if (lo.Contains("head") || lo.Contains("helm") || lo.Contains("_ha")) return 2;
            if (lo.Contains("shoulder") || lo.Contains("_sa")) return 3;
            if (lo.Contains("chest") || lo.Contains("body") || lo.Contains("_ba")) return 4;
            if (lo.Contains("glove") || lo.Contains("_aa")) return 5;
            if (lo.Contains("pant") || lo.Contains("leg") || lo.Contains("_la")) return 6;
            if (lo.Contains("boot") || lo.Contains("shoe") || lo.Contains("_fa")) return 7;
            if (lo.Contains("sword") || lo.Contains("blade") || lo.Contains("spear") || lo.Contains("glavie") ||
                lo.Contains("bow") || lo.Contains("staff") || lo.Contains("dagger") || lo.Contains("harp") ||
                lo.Contains("axe") || lo.Contains("crossbow")) return 0;
            return -1;
        }

        public static bool IsElixirItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && itemId.ToLowerInvariant().StartsWith("elixir_");

        public static bool IsPowderItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && itemId.ToLowerInvariant().StartsWith("lucky_powder");

        public static bool IsStoneItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && (itemId.ToLowerInvariant().Contains("stone") || itemId.ToLowerInvariant().Contains("attr_"));

        public static bool IsMountItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && itemId.ToLowerInvariant().StartsWith("horse_");

        public static bool IsGrabPetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            return id.StartsWith("pet_") && id.EndsWith("_scroll");
        }

        public static bool IsGrowthPetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            return id.StartsWith("pet_") && id.EndsWith("_flute");
        }

        public static string FormatItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            string clean = itemId.Replace("mob_", "").Replace("_scroll", "").Replace("_flute", "").Replace('_', ' ').Trim();
            string[] parts = clean.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }
            return string.Join(" ", parts);
        }

        // Run #36: Read-only 81-quest / 16-daily catalog preview (so players see full SRO quest list)
        [Serializable]
        public class QuestPreviewEntry
        {
            public string id;
            public string title;
            public string description;
            public string mobId;
            public string mobName;
            public int count;
            public int minLevel;
            public int maxLevel;
            public int gold;
            public int xp;
            public int sp;
            public string repeatType;
            public string race;
        }

        [Serializable]
        private class QuestPreviewWrapper
        {
            public QuestPreviewEntry[] quests;
        }

        public static readonly List<QuestPreviewEntry> AllQuestPreviews = new List<QuestPreviewEntry>();
        private static bool _questPreviewLoaded;

        public static async System.Threading.Tasks.Task EnsureQuestPreviewCatalogLoadedAsync(AssetCacheManager cache)
        {
            if (_questPreviewLoaded || cache == null) return;
            _questPreviewLoaded = true;
            try
            {
                var data = await cache.LoadJsonAsync<QuestPreviewWrapper>("data/quests_catalog_all.json");
                if (data?.quests != null)
                {
                    AllQuestPreviews.Clear();
                    AllQuestPreviews.AddRange(data.quests);
                }
            }
            catch { }
        }
    }
}
