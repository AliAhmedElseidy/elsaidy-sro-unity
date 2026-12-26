# Elsaidy Silkroad Online Mobile — Module Map & Lock Registry

> Last updated: **Run #38** (`2026-12-26`)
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
| **Build Pipeline & Shaders** | `Assets/Editor/BuildScript.cs`, `Assets/link.xml`, `Packages/manifest.json`, `.github/workflows/build-unity-apk.yml` | Exact **8** lightweight shaders, `com.unity.modules.particlesystem`, CI `libxml2` step, keystore signing | **LOCKED** |

---

## 3. World, Audio, VFX & PK2 Asset Modules

| Module | Files | PK2 / Pack Assets | Status |
| --- | --- | --- | --- |
| **Cache & Delta Patcher** | `Assets/Scripts/World/AssetCacheManager.cs` | `packs.json` v15 (`jangan_full_v5` + deltas `v31..v38`, stamp `vsro_master_ui_v38.done`) | **LOCKED** |
| **Jangan World Streaming & Preload** | `Assets/Scripts/World/JanganWorldLoader.cs` | `heights.bin`, `splat/jangan_province.bin`, `terrain_tiles/*.jpg` (`Map.pk2`), 120m `PreloadPriorityStaticsAsync` burst (`5.5s` cap / `220` spawns) | **LOCKED** |
| **Entity & Lobby World Manager** | `Assets/Scripts/World/WorldManager.cs` | `LobbyPlazaAnchor` Dragon Gate, `JanganTownWallRect` BGM switch, `KnownSkills`, `ActivePet`/`ActiveGrowthPet`/`ActiveMount`, `UniqueTimers`, `ModelMap` (`stall_real`, `t_cow1`, `t_camel1`, 10 COS animals) | **ACTIVE** |
| **3D Equipment & Preview** | `Assets/Scripts/World/CharacterVisualComposer.cs`, `CharacterPreview3D.cs` | 43-joint `Bip01` armor/avatar retargeting, weapon/shield attach, `IsOutfitReady` / `OnOutfitReadyChanged` zero naked flash | **LOCKED** |
| **Catalogs & English Names** | `Assets/Scripts/World/GameCatalogs.cs` *(zero `UnityEngine`!)* | `data/items_tooltip_catalog.json` (2,860 items), `data/skill_names_en.json` (3,703 skills), `data/quests_catalog_all.json` (81 quests / 16 dailies) | **LOCKED** |
| **SFX & BGM Engine** | `Assets/Scripts/World/SfxManager.cs` | 57 combat/skill/UI `.ogg` SFX, `Music.pk2` `maintheme_cut.ogg`, `v36b_jangan_town.ogg`, `v36b_jangan_field.ogg` | **LOCKED** |
| **Particles & Weapon Glow VFX** | `Assets/Scripts/World/VfxManager.cs` | 61 `Particles.pk2` PNGs (`vfx/sro_particles/`), `option_texture*` `+3..+11+` glow, SOX drop pillar, verified `base.glb` clips | **LOCKED** |

---

## 4. UI Modules (Exact 1:1 JOB SRO Mobile — Zero LayoutGroup / ContentSizeFitter / ScrollRect / Mask)

| Module | File(s) | PK2 / v38 Assets Used | Hooks Used | Status |
| --- | --- | --- | --- | --- |
| **Theme Engine** | `Assets/Scripts/UI/SilkroadTheme.cs` | `v36` 1:1 tiled frames + `v38` (`circle_ring*`, `circle_disc`, `black_silver_frame`, `slot_silver*`, `navy_tooltip_bg`, `btn_gold_slim`, `parchment_header`, `atk_swords`, `chat_bubble`, `unique_pin`, `alcm_*`, `rot_*`, `ico_*`) | Global sprite registry | **LOCKED** |
| **Arabic RTL Shaping** | `Assets/Scripts/UI/ArabicFixer.cs` | Pure C# Presentation Forms-B + Lam-Alef + mixed RTL reversal | Called by chat renderers | **LOCKED** |
| **Login, Patcher, CharSelect & Create** | `Assets/Scripts/UI/RuntimeUI.cs` | `v36b_elsaidy_title.png`, `v36_outer_btn*`, `v36_outer_arrow_*`, live 3D Jangan Gate | `SelfHeroReady` + `6.0s` fade gate | **LOCKED** |
| **Main HUD (JOB SRO Mobile)** | `Assets/Scripts/UI/RuntimeUI.cs` | `pmi_window`, `tw_type1`, `v38_circle_*`, `v38_atk_swords`, `v38_chat_bubble`, `v38_ico_*` | Exposes `RightOverlayAnchor`, `ActionBarHookRoot` | **ACTIVE** |
| **Split Inventory + 3D Character** | `Assets/Scripts/UI/RuntimeModals.cs`, `RuntimeSromPanels.cs` | `v38_black_silver_frame`, `v38_slot_silver*`, `v38_btn_gold_slim`, `v38_rot_*`, `v38_tab_avatar/equip`, 13 `v36_eq_*` silhouettes | Consumes `RegisterInventoryActionHook` & `IsOutfitReady` | **ACTIVE** |
| **Navy-Glass Item Tooltip** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | `v38_navy_tooltip_bg`, `v38_btn_gold_slim`, `v38_slot_silver` | `[Equip/Use]` `[Alchemy]` `[Sell]` + dynamic height | **ACTIVE** |
| **Parchment Alchemy + 8×5 Bag** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | `v38_alcm_window`, `v38_parchment_header`, `v38_circle_ring_gold`, `v38_slot_silver`, `v38_btn_gold_slim` | Registers `"alchemy"` via `RegisterInventoryActionHook` | **ACTIVE** |
| **World Map + Unique Countdown Pins** | `Assets/Scripts/UI/RuntimeSromPanels.cs` | `v38_black_silver_frame`, `v36_jangan_worldmap.jpg`, `v38_unique_pin`, `map_unity/world_parchment.jpg` | Auto-walk + `[Mini] [Town map] [World] [Center]` | **ACTIVE** |
| **Skills (S) & F10 Item Mall** | `Assets/Scripts/UI/RuntimeModals.cs` | `v36_panel_tiled_inner`, `v31_mall_frame`, `data/skills_ui_catalog.json` | Custom touch drag (zero `ScrollRect`) | **ACTIVE** |
| **5×4 Menu, Macro, Settings, NPC** | `Assets/Scripts/UI/RuntimeSromPanels.cs`, `RuntimeModals.cs` | `ui/sro_menu/*`, `v32_ico_*`, `v36_*` | Central launcher for all modals | **ACTIVE** |
| **Storage, Pets, Uniques, Death, Return** | `Assets/Scripts/UI/RuntimeSystemsModals.cs` | `v36_*`, `ui/sro_menu/*` | Live server WS handlers | **ACTIVE** |
| **Guild, Party HUD, Trade, Stall, Quests** | `Assets/Scripts/UI/RuntimeSocialModals.cs` | `v32_ico_*`, `v35_stall_*`, `data/quests_catalog_all.json` | Left-edge Party HP/MP strip strictly below Hero+Pet | **ACTIVE** |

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
