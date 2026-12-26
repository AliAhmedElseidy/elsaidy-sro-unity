# Elsaidy Silkroad Online Mobile — Module Map & Lock Registry

> Last updated: **Run #46 (FINAL MERGED) — Seamless Terrain, SroTerrainDetail Shader, Map.pk2 Water, Overhead Nameplates & Live-Test Fixes** (`2026-12-26`)
> Purpose: Prevent future runs from breaking working systems by documenting **exact files, PK2 assets, modular extension Hooks, and LOCKED status** for every UI and World module.

---

## 1. Modular Extension Hooks (Plug In Without Reworking Core UI)

| Hook Name | Location | Signature / Rect | Designed For |
| --- | --- | --- | --- |
| **`RightOverlayAnchor`** | [RuntimeUI.cs](Assets/Scripts/UI/RuntimeUI.cs) | `public RectTransform RightOverlayAnchor` (`0.70..0.92, 0.42..0.585`, non-blocking) | Fortress War timers, Kill Counter, live DPS Meter overlays |
| **`ActionBarHookRoot`** / **`RegisterActionBarHook`** | [RuntimeUI.cs](Assets/Scripts/UI/RuntimeUI.cs) | `RegisterActionBarHook(id, label, iconPath, onClick, goldRim)` (`0.545..0.865, 0.502..0.568`) | Extra circular quick-action buttons (Job mode, Event, Cape, Ride) |
| **`RegisterInventoryActionHook`** | [RuntimeUI.cs](Assets/Scripts/UI/RuntimeUI.cs) / [RuntimeModals.cs](Assets/Scripts/UI/RuntimeModals.cs) | `RegisterInventoryActionHook(id, Func<int, InvItemDto, bool> interceptor)` | Intercepting bag taps cleanly (**Alchemy** already registered via `"alchemy"`; plug Stall/Trade/Auction/Exchange here) |
| **`RegisterInventoryTooltipAction`** | [RuntimeUI.cs](Assets/Scripts/UI/RuntimeUI.cs) | `RegisterInventoryTooltipAction(label, match, onClick)` | Adding contextual tooltip actions without editing Inventory |

---

## 2. Core & Network Modules

| Module | Files | Key Responsibility | Status |
| --- | --- | --- | --- |
| **Core Bootstrap & Config** | `Assets/Scripts/Core/ProtocolConfig.cs`, `GameBootstrap.cs`, `BuildInfo.cs` | Live endpoints (`hag.elsaidy.org`, `proto: 10`), vSRO↔Unity coords, app versioning | **LOCKED** |
| **In-App Auto-Updater** | `Assets/Scripts/Core/AppUpdater.cs`, `Assets/Plugins/Android/ElsaidyUpdate.androidlib/`, `UpdateFileProvider.java` | GitHub Releases + VPS mirror APK updates, Android 8+ install prompt | **LOCKED** |
| **REST Auth & Characters** | `Assets/Scripts/Net/SroApiClient.cs` | Register, login, session refresh, character CRUD, enter ticket | **LOCKED** |
| **WebSocket + Real Ping RTT** | `Assets/Scripts/Net/SroWsClient.cs` | `{t,d,q}` framing, `Stopwatch.GetTimestamp()` RTT inside `OnMessage` + `volatile int LatestPingMs` + EMA smoothing | **LOCKED** |
| **Touch & Camera Controls** | `Assets/Scripts/Input/TouchControls.cs` | Virtual joystick, camera orbit/pinch zoom, `SphereCastNonAlloc` collision, `2D/3D/3D+` | **LOCKED** |
| **Build Pipeline & Shaders** | `Assets/Editor/BuildScript.cs`, `Assets/Shaders/SroTerrainDetail.shader`, `Assets/link.xml`, `Packages/manifest.json`, `.github/workflows/build-unity-apk.yml` | Exact **9** lightweight shaders (`8` built-in + `Elsaidy/SroTerrainDetail`, excludes `Standard`/`StandardSpecular`/`Legacy`/`Particles/Standard Surface`), `com.unity.modules.particlesystem`, CI `libxml2` step, keystore signing | **LOCKED** |

---

## 3. World, Audio, VFX & PK2 Asset Modules

| Module | Files | PK2 / Pack Assets | Status |
| --- | --- | --- | --- |
| **Cache & Delta Patcher** | `Assets/Scripts/World/AssetCacheManager.cs` | `packs.json` v22 (`jangan_full_v5` + deltas `v31..v45`, **`vsro_resinfo_ui_v45.zip`** `237.2 KB` / `30` files `required:true` stamp `vsro_resinfo_ui_v45.done`, `vsro_resinfo_ui_v43_r2.zip`, `vsro_core_systems_v42.zip`, `vsro_combat_vfx_donwhang_v41.zip`, `vsro_full_particles_v40.zip`, clean `vsro_clean_media_p1/p2_v40b.zip` `required:false`) | **LOCKED** |
| **World Streaming, Collisions & Ground-Snap** | `Assets/Scripts/World/JanganWorldLoader.cs` | Seamless world-space `SampleTilePixel` (zero 3m seam), VRAM-safe near-`1024` (`3×3`)/far-`512` chunks + `Apply(true, true)` + `DestroyChunkObject()`, `Elsaidy/SroTerrainDetail` terrain & lit cutout foliage, animated `Map.pk2` (`.m`) water planes (`server/world.json`: `13` JG + `3` DW rects w/ `oaho_water_01.png`), High-only major building soft shadows, exact JG+DW 102-tile palettes, `740 + 671` OBB colliders, crate/barrel/cart/jar excluded before walkable keywords | **LOCKED** |
| **Entity & Lobby World Manager** | `Assets/Scripts/World/WorldManager.cs` | `ShowMyName` (`PlayerPrefs`, default ON), `SyncFogToCull` (`0.52f`/`0.94f`), `Camera.main.fieldOfView = 48f`, `SkillAnimLockUntil` lock, `CrossFade(0.08f)`, collision-slide movement, dynamic zone banners/music, Login camera pullback (`r=25.5m`, `+2.8m`), `ContactShadow` quads | **LOCKED** |
| **3D Equipment, Animated Avatars & Preview** | `Assets/Scripts/World/CharacterVisualComposer.cs`, `CharacterPreview3D.cs` | Suppresses back pole/flag clip on wing dresses, custom-rig `wing.glb` → `Bip01 Spine1`, `RefreshEquipment()` live preview update | **LOCKED** |
| **Catalogs & English Names** | `Assets/Scripts/World/GameCatalogs.cs` *(zero `UnityEngine`!)* | `data/items_tooltip_catalog.json` (2,860 items), `data/skill_names_en.json` (3,703 skills), `data/quests_catalog_all.json` (81 quests / 16 dailies), deduplicated Pirate Hat | **LOCKED** |
| **SFX & BGM Engine** | `Assets/Scripts/World/SfxManager.cs` | 57 combat/skill/UI `.ogg` SFX, `Music.pk2` `maintheme_cut.ogg`, `v36b_jangan_town.ogg`, `v36b_jangan_field.ogg` | **LOCKED** |
| **Particles, 7 VFX Archetypes & Weapon +Glow** | `Assets/Scripts/World/VfxManager.cs`, `Assets/Scripts/World/WeaponGlowController.cs` | Zero flat white floor ring; 7 3D archetypes (`SlashArc`, `LightningBolt`, `FirePillar`, `IceShards`, `ShieldDome`, `WindRibbon`, `HitBurst`) bound to **`data/skill_vfx_anim_map.json`** (`437` groups / `23` verified clips) + `particles_full/textures/*.png`; sleek `option_texture13/14/15/20` blade aura | **LOCKED** |

---

## 4. UI Modules (Exact 1:1 JOB SRO Mobile — Zero LayoutGroup / ContentSizeFitter / ScrollRect / Mask)

| Module | File(s) | PK2 / v38 Assets Used | Hooks Used | Status |
| --- | --- | --- | --- | --- |
| **Theme Engine + Circular Mask** | `Assets/Scripts/UI/SilkroadTheme.cs`, `ResInfoSkinLoader.cs` | Run #45 bold carved bronze/gold/stone Silkroad UI (`vsro_resinfo_ui_v45.zip`, `pixelsPerUnitMultiplier=0.40f` across ALL sliced frames/headers/slots/tabs/buttons/inputs) + v43 109-PNG ResInfo catalog ([`RESINFO_BINDING_MAP.md`](RESINFO_BINDING_MAP.md)), golden `"E"` joystick, cached `MakeCircularSprite()` | Global sprite registry | **LOCKED** |
| **Universal Touch Drag & Drop** | `Assets/Scripts/UI/TouchDragController.cs` | Floating semi-transparent ghost icon (`raycastTarget=false`), green drop-target borders, scroll-safe `SKILLS` drag | SKILLS↔HUD, HUD swap, Bag, Equip, 2-side Storage, Alchemy | **LOCKED** |
| **Arabic RTL Shaping** | `Assets/Scripts/UI/ArabicFixer.cs` | Pure C# Presentation Forms-B + Lam-Alef + mixed RTL reversal | Called by chat renderers | **LOCKED** |
| **Login, Patcher, CharSelect, Loading** | `Assets/Scripts/UI/RuntimeUI.cs` | `v36b_elsaidy_title.png` on Loading & Login, opaque Joymax copyright mask, `v36_outer_btn*`, live 3D Jangan Gate | `SelfHeroReady` + `6.0s` fade gate | **LOCKED** |
| **Main HUD (JOB SRO Mobile)** | `Assets/Scripts/UI/RuntimeUI.cs` | Extended existing overhead nameplates (`MaxNameplates=14`) for self+remote w/ gold `<GuildName>`, white Name, color-coded `⚔ [PvP RED/BLUE/YELLOW/BLACK]` badge & clamped distance scaling; circular masked icons, `sro_item_pill_universal_01.png`, compacted ~15% skill cluster, borderless collapsible Quick-Buffs, no floating Gold box, `alpha 0.58` chat, `alpha 0.40` status pill | Exposes `RightOverlayAnchor`, `ActionBarHookRoot` | **LOCKED** |
| **Split Inventory + 3D Character** | `Assets/Scripts/UI/RuntimeModals.cs`, `RuntimeSromPanels.cs` | `v38_black_silver_frame`, bright cyan/gold active Page tab, unclipped bottom stats, drag-to-equip/unequip/reorder | Consumes `RegisterInventoryActionHook` & `TouchDragController` | **LOCKED** |
| **Navy-Glass Item Tooltip** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | `v38_navy_tooltip_bg`, `v38_btn_gold_slim`, `v38_slot_silver` | `[Equip/Use]` `[Alchemy]` `[Sell]` + dynamic height | **LOCKED** |
| **Parchment Alchemy + 8×5 Bag** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | `v38_alcm_window`, `v38_parchment_header`, drag-drop target wheel & 4 material sockets | Registers `"alchemy"` via `RegisterInventoryActionHook` | **LOCKED** |
| **Pinch-Zoom Map + Reverse Return** | `Assets/Scripts/UI/RuntimeSromPanels.cs` | `RawImage.uvRect` `1.0x–3.5x` pinch/pan (zero `Mask`), `[-]`/`[+]`/`[Center]`/`[Reverse]`, Last Recall/Death + Jangan landmarks, Unique pins | Auto-walk + `taction.teleport` / `return.start` | **LOCKED** |
| **Skills (S) & F10 Item Mall** | `Assets/Scripts/UI/RuntimeModals.cs` | `v36_panel_tiled_inner`, `v31_mall_frame`, `data/skills_ui_catalog.json` | Vertical touch scroll + drag skill straight to HUD | **LOCKED** |
| **5×4 Menu, Macro, Settings, NPC** | `Assets/Scripts/UI/RuntimeSromPanels.cs`, `RuntimeModals.cs` | `ui/sro_menu/*`, `v32_ico_*`, `v36_*` | Central launcher for all modals | **LOCKED** |
| **2-Side 4×8 Storage, Pets, Uniques, Death** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | Dual `4×8` icon grids (Bag\|Storage), drag deposit/withdraw/reorder, `+1M`/`-1M`/`ALL IN` Gold bar | Live server WS handlers | **LOCKED** |
| **Guild, Party HUD, Trade, Stall, Quests** | `Assets/Scripts/UI/RuntimeSocialModals.cs` | `v32_ico_*`, `v35_stall_*`, `data/quests_catalog_all.json` | Left-edge Party HP/MP strip strictly below Hero+Pet | **LOCKED** |
| **Player Actions, Inspect, PvP Cape & 1v1 Duel** | `Assets/Scripts/UI/RuntimePvpModals.cs`, `WorldManager.cs`, server `sistem_pvp.js` | `ui/sro_pvp/frpvp_*.png`, `data/vsro_runtime_data_v42.json`; hollow `0.35` alpha Cape ring + `[COLOR CAPE]` badge | `[EXG][TRACE][PARTY][PM][INSPECT][DUEL]`, registers `"cape"` via `RegisterActionBarHook` | **LOCKED** |
| **Open Beta v1.0 Launch Suite (Run #44)** | `GameBootstrap.cs`, `WorldManager.cs`, `RuntimeUI.cs`, `SroWsClient.cs`, server `routes_auth.js`, `sistem_beceri.js`, `sistem_dirilis-unique.js`, `/download` | Sky `#5E7EA3` clear in `Awake()`, `30m` XZ Target Assist, quiet `ERR_COOLDOWN`/`ERR_BUSY`, `err.skill.requires_downed` toast + Bicheon sword/blade guard, Starter Pack (`50k` Gold, `200 HP/MP`, `10 Reverse`), Unique Gold+Silk rewards, bilingual `/download` page | `https://hag.elsaidy.org/download` | **LOCKED** |

---

## 5. Complete 5-PK2 Master Index (`/opt/sro-mobile/extracted_pk2/`)

Generated by `/opt/sro-mobile/tools/dump_all_pk2_master.py` (`pk2_master_index.json`, `6.06 MB`, **`86,657` total files**):

| Archive | Total Files | Uncompressed Size | Extracted Locally on VPS |
| --- | ---: | ---: | --- |
| `Media.pk2` | `19,499` | `668.7 MB` | `7,785` `interface/` DDJ→PNG + `247` `resinfo/` (`0` failures) |
| `Particles.pk2` | `3,292` | `76.4 MB` | `3,292` files (`868` DDJ→PNG, `0` failures) |
| `Data.pk2` | `49,467` | `2,027.6 MB` | Indexed only (on-demand extraction) |
| `Map.pk2` | `14,354` | `883.0 MB` | Indexed only (on-demand extraction) |
| `Music.pk2` | `45` | `57.3 MB` | `45` `.ogg` files (`0` failures) |
| **TOTAL** | **`86,657`** | **`3,713.0 MB`** | **11,369 files extracted (`0` failures)** |
