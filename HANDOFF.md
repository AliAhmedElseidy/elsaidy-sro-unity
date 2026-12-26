# Elsaidy Silkroad Mobile — Developer Handoff Guide

> [!IMPORTANT]
> **PROJECT RULE (MANDATORY — `2026-12-26`):**
> Every screen, window, and area must follow the original client in `/opt/sro-mobile/extracted_pk2/`. **No invented design.** Unreadable or exe-only values: mark **`UNKNOWN`** and ask. Only allowed changes:
> 1. Wide-screen anchoring
> 2. Touch targets `>= 48` (reference pixels)
> 3. Mobile touch controls
> 4. `ELSAIDY` name
>
> See [`CLIENT_PARITY.md`](CLIENT_PARITY.md) for the complete screen-by-screen audit, `UNKNOWN` list, reusable `resinfo` parser/renderer plan, and phased order of work.

> Last updated: **Run #49 (Phase 0 + Phase 1) — Reusable `ResInfoLayoutRenderer` Engine + Clean Login Screen Parity** (`2026-12-26`)
>
> **Run #49 (Phase 0 + Phase 1) Summary (`packs.json` v25 — Engine + Login Screen ONLY; zero changes to CharSelect/CharCreate/HUD/modals):**
> - **Tools (`tools/compile_resinfo_layout.py` + `tools/exe_only_overrides.json`, synced code-only to `unity-app/tools/`):** Compiles `Media/resinfo/pstitle.txt` (priority over `.2dt`), skips copyright sprites (`blackbar_down_copyright.ddj`, `blackbar_up_18.ddj`), flags/replaces Vietnamese-baked outer sprites (`text-connect`, `list_button`, `server_window`, `logo`, `logo-big`) with clean English/`ELSAIDY` metadata, keeps Channel row (`y=116`) hidden, and records all `sro_client.exe`-only rects/font sizes/camera framing explicitly marked `"source": "our estimate"`. Zero commercial fonts shipped (`LegacyRuntime.ttf` + OS `Roboto` Arabic fallback retained).
> - **CDN Pack `vsro_resinfo_engine_v49b.zip`** (`required: true`, `stamp: vsro_resinfo_engine_v49.done`, `1` file `data/resinfo_layouts_v49.json`, `3,331` B, `CRC=PASS`, `HTTP/2 200`): Pure compiled JSON only — zero PK2 art, copyrights, or commercial fonts.
> - **Reusable Renderer (`Assets/Scripts/UI/ResInfoLayoutRenderer.cs`):** Generic `Media/resinfo/*.txt` JSON layout builder (`BuildSection`, `ApplyAnchors`, `ApplyTouchFloor` `>= 48×48`, `GetCheckmarkSprite`, 4-state `N/H/P/D` via `ResInfoSkinLoader`). ZERO `LayoutGroup`, `ContentSizeFitter`, `ScrollRect`, `Mask`, or `RectMask2D`; exact `9` shaders preserved.
> - **All 6 v0.1.53 Phone Login Issues Fixed (`RuntimeUI.cs`, `WorldManager.cs`, `JanganWorldLoader.cs`):**
>   1. Wide non-clipping south-side Login camera (`±16°` sway @ `46m`, `camY=+13.5`, `pivotY=+10.5` framing full `~24.3m`-tall Golden Dragon Statue & Jangan South Gate; replaced 360° clipping spin).
>   2. Clean English `"CONNECT"` header (Vietnamese `text-connect.png` skipped).
>   3. Full-bleed dark top/bottom bars (`_loginBleedBars` on `_canvas`, behind notches) with thin gold trim; interactive content strictly inside `SafeArea`.
>   4. Clean text-free 4-state server dropdown button with crisp centered `"▼"` (Vietnamese `list_button.png` skipped) + clean text-free `"SELECT SERVER"` popup (Vietnamese `server_window.png` skipped).
>   5. Bright `IvoryText` Bold `"Remember me"` row with gold-bordered checkbox + crisp procedural `"✓"` checkmark.
>   6. Empty bottom status strip (`LoginStatusDeco`) starts hidden and shows only when non-empty.
>
> **Run #48 (Task 2) Summary (`packs.json` v24 — Login / Server Select ONLY; zero changes to CharSelect/CharCreate/HUD/modals/world):**
> - **CDN Pack `vsro_login_ui_v48.zip`** (`required: true`, `stamp: vsro_login_ui_v48.done`, `17` files, `108,909` B, `CRC=PASS`, `HTTP/2 200 immutable`): `v48_login_window.png` (`288×140`), `v48_text_connect.png` (`164×48`), `v48_login_deco.png` (`320×24`), `v48_outer_btn{,_focus,_press,_disable}.png` (`91×40`), `v48_list_btn{,_focus,_press,_disable}.png` (`48×24`), `v48_server_window.png` (`240×340`), `v48_server_select.png`, `v48_server_rollover.png`, `v48_com_btn_{focus,disable}.png` (`76×24`), and `data/login_skin_manifest_v48.json`.
> - **`ResInfoSkinLoader.cs`:** Added `EnsureLoadedLoginV48Async()` + `Apply4StateButton()` wiring all 4 states (`Normal`, `Hover/Focus` → `highlightedSprite`/`selectedSprite`, `Pressed`, `Disabled`).
> - **`RuntimeUI.cs` (`BuildLoginPanel`):** Exact `pstitle.txt` Login layout (`login_window` `288×140` aspect → `499×252px`, `Connect`/`Sign Up`/`Exit` below box at `50px` tall, `GDR_STA_CHANNELMESSAGE` yellow `#FFFF83` status strip w/ `ArabicFixer`, `GDR_STA_TITLE` `text-connect.png`, `GDR_BTN_SERVER` `list_button` toggling `GDR_STA_SERVERWINDOW` Server Select popup, ALL hit-boxes **`>= 48×48` ref px**, `SetLoginButtonsInteractable(false)` during auth requests so `Disabled` sprite activates cleanly).
>
> **Run #47 (Task 1) Summary (`packs.json` v23 — Region `(168,97)` Lightmap + Continuous Outer Moat; zero UI/system changes):**
> - **CDN Pack `vsro_lightmap_sg_v47.zip`** (`required: true`, `stamp: vsro_lightmap_sg_v47.done`, `1` file `lightmaps/97_168.jpg`, `51,176` B, `CRC=PASS`, `HTTP/2 200 immutable`): Extracted `512×512` DXT1 DDS at offset `9236` of `/opt/sro-mobile/extracted_pk2/Map/97/168.t`, flipped vertically (`FLIP_TOP_BOTTOM`) for Unity `uv=(0,0)` → `(W=9504, S=1440)` / `uv=(1,1)` → `(E=9792, N=1728)`. Verified across all 8 dihedral orientations against real `97/168.o2` footprints & `96×96` shadow grid (`g96 r=+0.9291`, `bldg=+0.1736`, `tree=+0.1582`, `pond=+0.2115`, `min=140.7 / max=255.0`).
> - **Shader & Loader (`SroTerrainDetail.shader`, `JanganWorldLoader.cs`):** Added optional `_LightmapTex` / `_LightmapRect` / `_UseLightmap` (still exact **9** shaders, no `.m` vertex brightness double-darkening); applied strictly to terrain chunks overlapping region `(168, 97)` (`X=9504..9792`, `Z=1440..1728`, chunks `cx=39..41, cz=24..26`), foliage untouched (`_UseLightmap=0`), explicit `Destroy()` in `Unload()`.
> - **South Wall Outer Moat Water Fix (`JanganWorldLoader.cs`, `world.json` w/ `.bak_v47`):** Merged `(9168..9600)` + missing `(9600..9696)` + `(9696..10080)` → continuous `(9168..10080, 1344..1392, -3.0)`.
>
> **Run #46 (FINAL MERGED) Summary (3 local commits → 1 push; pure C# + 1 lightweight shader; `packs.json` v22 untouched):**
> - **Part 1 (`78a3fe3`) — Extended Overhead Nameplates (`RuntimeUI.cs`, `WorldManager.cs`, `RuntimeSromPanels.cs`):** Extended existing `MaxNameplates = 14` system (no second system) for **local + remote** players: gold `<GuildName>`, bright white Name, color-coded `⚔ [PvP RED/BLUE/YELLOW/BLACK]` badge, clamped distance scaling (`0.74..1.04`) & head-clear vertical offset + **`"Show My Name (Overhead)"`** toggle in Settings → Graphics (`PlayerPrefs "elsaidy_show_my_name"`, default ON).
> - **Part 2 (`50469d7`) — PC-Grade 3D World Visuals (`SroTerrainDetail.shader`, `BuildScript.cs`, `JanganWorldLoader.cs`, `WorldManager.cs`):**
>   - **Fixed 3m Terrain Seam Bug**: Removed `+ gx*32` / `+ gz*32` cell jump in `SampleTilePixel`; switched to continuous world-space UV `wx * 32f`, `wz * 32f` (zero seams across 3m cells & 96m chunks).
>   - **Exact `9` Shaders Total**: Added lightweight single-variant Built-in RP shader `Assets/Shaders/SroTerrainDetail.shader` (`"Elsaidy/SroTerrainDetail"`, directional wrap + ambient + `#pragma multi_compile_fog` + optional `_Cutoff` for lit cutout foliage, `Cull Off`); `BuildScript.cs` & `verify_unity_all.py` strictly enforce **9** shaders and forbid `Standard` / `StandardSpecular` / `Legacy Shaders/Diffuse` / `Particles/Standard Surface`.
>   - **VRAM-Safe High-Res Terrain**: `1024×1024` ONLY on immediate `3×3` near chunks, `512×512` distant chunks, `tex.Apply(true, true)` freeing CPU copy immediately, and explicit `DestroyChunkObject()` freeing mesh/texture/material on unload/clear (also fixed `WarmPaletteColorsNearAsync` 5-arg `BuildChunkTexture` call).
>   - **Animated Water Planes (Exact `Map.pk2` `.m` Heights)**: `13` JG + `3` DW rects from `/opt/sro-mobile/app/server/world.json` (`y = -3.0/-4.95/-4.5/-0.45` JG, `-18.0/-25.5` DW) using cached `ground/tiles/oaho_water_01.png` on `Mobile/Particles/Alpha Blended` with smooth UV scroll.
>   - **Fog-to-Cull Sync, High-Only Building Shadows & FOV 48°**: `SyncFogToCull(cullDist)` (`start = 0.52f`, `end = 0.94f`) across Low `65m` / Med `105m` / High `150m`; `LightShadows.Soft` (`0.48f`) on `_sunLight` + major buildings ONLY on High; `Camera.main.fieldOfView = 48f`.
> - **Part 3 — Live-Test Fixes (`RuntimeSocialModals.cs`, `JanganWorldLoader.cs`) & Docs:** Replaced hardcoded `"in Jangan"` Trade/Stall empty copy with live `_world.ZoneName`; excluded `crate`/`box`/`barrel`/`cart`/`jar`/`pot`/`sack`/`chest` **before** walkable keywords in `IsWalkableStaticKey` so players slide around crates near Storage-Keeper Paedo instead of climbing on top.
>
> **Run #45 Summary (`packs.json` v22 — Bold Carved Bronze/Gold Silkroad Client Art, `pixelsPerUnitMultiplier = 0.40f`, Login Padding, Dragon Framing & Azure Skybox):**
> - **CDN Pack `vsro_resinfo_ui_v45.zip`** (`required: true`, `stamp: vsro_resinfo_ui_v45.done`, `30` files, **`242,863` B / `237.2 KB`**, `CRC=PASS`, `HTTP/2 200 immutable`; built via `/opt/sro-mobile/tools/build_v45_authentic_ui.py`):
>   - Fixed `41205.mp4`/`41208.mp4` flat-black hairline root cause: `29` crisp carved bronze/gold/granite 9-slice sprites (`game_window` filigree corners, `sframe_wnd` slate-gold header, `mgame_wnd` bronze header, `com_bg_tile_k` stone granite, `com_close_icon_box` bronze slots, `com_mid_button03`/`com_button` riveted buttons, iconic teal-cyan `com_tab_on`, `com_windowclose` gold `X`) calibrated specifically for **`Image.pixelsPerUnitMultiplier = 0.40f`**!
> - **Unity UI & Skybox Upgrades (`ResInfoSkinLoader.cs`, `SilkroadTheme.cs`, `RuntimeUI.cs`, `JanganWorldLoader.cs`, `VfxManager.cs`, `WorldManager.cs`):**
>   - Enforced `Image.type = Sliced` + `pixelsPerUnitMultiplier = 0.40f` across ALL window frames, sub-panels, headers, slots, inputs, tabs, buttons, tooltips, gold badge, chat frame, and action bar.
>   - **Login Card Padding**: Widened (`0.325..0.675`) with `+18px` inner horizontal margin (`0.105..0.895`) so `"ID"`, `"PW"`, `"Server"`, and `"Remember me"` clear the carved gold border cleanly.
>   - **Char Select Camera Framing**: Pulled back to `z=-6.4f`, lifted `lookAt.y=2.35f` so the Golden Dragon Statue head clears the top cleanly.
>   - **Authentic Azure Silkroad Skybox**: Procedural vertical gradient sphere (`#3B74B8` zenith → `#87B8E0` mid → `#D6E6F2` horizon) + balanced `Map.pk2` `cloud1.png` (`alpha 0.28f`) active on Login/CharSelect & JG/DW gameplay, fog matched cleanly (`#B8C9D8` JG / `#D8C7A8` DW).
>
> **Run #44 Summary (Open Beta v1.0 Launch Ready — 5 Live-Video Fixes, Starter Pack, Unique Rewards & Official `/download` Page):**
> - **5 Live Polish Fixes (`41197.mp4` & `41194.jpg`):**
>   1. `GameBootstrap.cs`: Forces `Camera.main.clearFlags = SolidColor` + sky-blue `#5E7EA3` in `Awake()` BEFORE patching starts (zero white sky behind Dragon Statue).
>   2. `WorldManager.cs` & `RuntimeUI.cs`: Replaced solid white Cape cylinder with procedural hollow 36-segment colored ring mesh (`alpha 0.35`, `Mobile/Particles/Alpha Blended`) + `[RED CAPE]` / `[BLUE CAPE]` / `[YELLOW CAPE]` / `[BLACK CAPE]` nameplate badge.
>   3. `WorldManager.cs` & `RuntimeUI.cs`: Upgraded `TargetNearestHostile` to `30m` horizontal XZ distance checking live active entities (`!Dead && Hp > 0`).
>   4. `sistem_beceri.js` & `WorldManager.cs`: Explicit Bicheon `sword`/`blade` allowance + `SysNoticeDto.text`/`display` + `HandleServerError` now parses `dto.key` (`err.skill.requires_downed` → `"Target must be knocked down first"` instead of misleading weapon error!).
>   5. `WorldManager.cs`: Quietly suppresses repetitive `ERR_COOLDOWN` / `ERR_BUSY` toast spam during normal taps.
> - **Open Beta v1.0 Server & Launch Experience (`.bak_v44` backups, `pm2 sro-mobile` `SQL -> bagli`, `0` errors):**
>   - `routes_auth.js`: Every new character spawns in `jangan_province` with **`50,000` Gold**, **`200` HP Potions** (`hp_potion_02`), **`200` MP Potions** (`mp_potion_02`), **`10` Reverse Return Scrolls**, plus starter weapon, shield & 8-piece armor.
>   - `sistem_dirilis-unique.js`: Tiger Girl (`mob_tigerwoman`, Jangan) & Uruchi (`mob_uruchi`, Donwhang) live with announcements & **Gold + Silk killer rewards** (`+100k Gold / +10 Silk` TG, `+250k Gold / +20 Silk` Uruchi; live timers wired to Unity `UNIQUES` modal).
>   - **Official Bilingual Download Page**: [`https://hag.elsaidy.org/download`](https://hag.elsaidy.org/download) (`/opt/sro-mobile/app/client/download/index.html` + Nginx `location ~* ^/download/?$`, `.bak_v44` backup, `app-version.json` live version readout, direct `Elsaidy.apk` link, Arabic RTL + English LTR 3-step install guide).
>
> **Run #43 Summary (`packs.json` v21 — Complete Authentic Silkroad `Media/resinfo` & `Media/interface` UI Engine + `RESINFO_BINDING_MAP.md`):**
> - **Exhaustive Parse & CDN Pack `vsro_resinfo_ui_v43_r2.zip`** (`required: true`, `stamp: vsro_resinfo_ui_v43.done`, `110` files, **`661,120` B / `645.6 KB`**, `CRC=PASS`, `HTTP/2 200 immutable`; built via `/opt/sro-mobile/tools/build_v43_resinfo_ui.py`):
>   - Parsed ALL **`247`** `/opt/sro-mobile/extracted_pk2/Media/resinfo/*.txt` files (`407` unique `.ddj` refs, `397` PNGs matched on disk).
>   - Pre-stitched **`11`** crisp 1:1 native-pixel 9-slice composite window frames (`game_window`, `frame_sub`, `frameg01_wnd`, `mall_wnd`, `int_window`, `frame_tooltip`, `frame_msg`, `opt_inner_box`, `frame_g_action`, `ub_new_wnd`, `chat_bg` — skipping pitch-black `com_bg_tile_m.png`), **`3`** horizontal bars, **`1`** anti-aliased bronze/gold circular minimap bezel (`v43_mm_bezel.png`), and **`94`** verified direct authentic Joymax PNGs (`109` total, ZERO Joymax copyright/logo assets).
>   - Manifest: `data/resinfo_skin_manifest_v43.json` (`109` sprites w/ exact `[L, B, R, T]` borders, `23` mapped screens).
> - **Unity Skin Engine:** New [`Assets/Scripts/UI/ResInfoSkinLoader.cs`](Assets/Scripts/UI/ResInfoSkinLoader.cs) + wired into `SilkroadTheme.cs`, `JanganWorldLoader.cs`, `RuntimeUI.cs` (`ApplyResInfoSkins()`), and `RuntimePvpModals.cs` (`PlayerActionBar` `~51px` touch-safe height) covering Login, Char Select, Char Create, Loading Bar (`loading_form`/`loading_gauge`), Minimap bezel, Player/Target HUD, Action Bar, Chat, and all 18+ in-game modals with seamless Dark Obsidian fallback & zero `Mask`/`LayoutGroup`/`ScrollRect`.
> - **Documentation:** Created [`RESINFO_BINDING_MAP.md`](RESINFO_BINDING_MAP.md) (all 23 screens + 109 sprites + Run #42 DB/`server_dep` bindings).
> - **Anti-Regression Verifier:** `/opt/sro-mobile/tools/verify_unity_all.py` extended to validate `resinfo_skin_manifest_v43.json` & 100% PNG presence inside `vsro_resinfo_ui_v43_r2.zip`.
>
> **Run #42 Summary (`packs.json` v20 — `SRO_VT_SHARD` Data Bridge, Camera/Lighting/60 FPS, Regen/Auto-Pot, Player Actions, Exchange, Party, Inspect, PvP Cape & 1v1 Duel):**
> - **CDN Pack `vsro_core_systems_v42.zip`** (`required: true`, `stamp: vsro_core_systems_v42.done`, `7` files, **`15,006` B / `14.7 KB`**, `CRC=PASS`, `HTTP/2 200 immutable`; built via `/opt/sro-mobile/tools/build_v42_core_systems.py`):
>   - `data/vsro_runtime_data_v42.json` (`43.2 KB`): **`3,916` `_RefSkill` rows → `542` skill groups** + **`22` potion recovery rows** extracted directly from live `SRO_VT_SHARD`.
>   - `ui/sro_pvp/frpvp_{red,blue,yellow,gray,black,frame01}.png`: authentic Joymax `Media/interface/frpvp/` PvP Cape icons.
> - **Server Patches (backups `.bak_v42`, restarted `pm2 sro-mobile`, `SQL -> bagli`, `0` errors):**
>   - New `/opt/sro-mobile/app/server/sistem_pvp.js`: `pvp.cape`/`pvp.capeUpdate`, `duel.request`/`respond`/`cancel`/`incoming`/`sent`/`start`/`end`/`declined`, `char.inspect`/`char.inspectData`, `pvp.attack` + PvP interception on `combat.attack`/`skill.cast` (town safe-zone protection, 3s countdown protection, KO stops at `1 HP` & restores full HP/MP, 0 item loss, disconnect cleanup).
>   - `gameloop.js` (`#yenilenme`): natural HP/MP regen every `2.5s` (`2.5%` standing / `6%` sitting), broadcasts `vitals.update` whenever not full & alive.
>   - `sistem_envanter.js`: independent `0.8s` cooldown for `hp`/`mp`/`vigor`/`pill` potions + `vitals.update` emission (no `ERR_BUSY` in combat/walking).
>   - `world.js`: broadcasts `cape` in `#varlikPayload` when equipped. `server.js`: dispatches `PVP.handleMessage` and `PVP.onDisconnect`.
> - **Unity Client Polish & Systems:**
>   - `GameBootstrap.cs` & `WorldManager.cs`: `vSyncCount = 0`, `Application.targetFrameRate = 60` (`30` on Low), `1.30x` brisk move speed, Graphics presets Low (`30 FPS / 65m / 50% FX`), Medium (`60 FPS / 105m / Full`), High (`60 FPS / 150m / Full`), plus restored `"Hide Other Players' VFX (Anti-Lag)"` and Auto-Pot HP/MP cycles (`PlayerPrefs`) in Settings → Graphics.
>   - `JanganWorldLoader.cs`: static prop shadow casting/receiving disabled; `LatestDeltaStampName = "vsro_core_systems_v42.done"`; clears trace/duel state in `ClearWorld`.
>   - `VfxManager.cs` & `WorldManager.cs`: sky `#5E7EA3`, `LoginOrbit` `y=6.2f lookAt=3.8f`, camera `SphereCast` `0.35f`, balanced JG (`1.05f #FFF0D0`) / DW (`0.88f #FFE0A8`) lighting + warm desert ambient, narrowed `LightningBolt` (`0.22–0.40m` `#38B6FF`), deep orange-red `FirePillar`, crisp cyan `IceShards`, tight `SlashArc`, translucent `ShieldDome` (`alpha 0.36f`), `LowParticles` halving bursts.
>   - `SroWsClient.cs`, `WorldManager.cs`, `RuntimePvpModals.cs`, `RuntimeUI.cs`, `RuntimeModals.cs`: Target Assist button (`BtnTargetAssist` using verified `ui/sro_menu/menu_npc.png`, `25m`), auto-approach/auto-face into DB skill range (`3.2m`/`11.5m` fallback), Player Target Action Bar `[EXG][TRACE][PARTY][PM][INSPECT][DUEL]`, Trace Cancel pill, Dark Obsidian Equipment Inspect Modal, PvP Cape picker (registered via `RegisterActionBarHook("cape")`) + nameplate badges + 3D aura, and 1v1 Duel invite/countdown (`3 - 2 - 1 - FIGHT!`) & victory banner.
> - **Live WS Smoke Test (`127.0.0.1:3000`, temp accounts deleted afterward):** **100% PASS** — Auth/Enter, PvP Cape (`red`/`blue`), Inspect, Party (`members=2`), **Atomic Gold+Item Exchange** (`50,000 → 37,655 / 62,345`, qty `10→8 / 10→12`), Natural Regen (`119 → 124`), **Instant Potion Heal in Duel** (`160 → 200`, `errs=0`), and 1v1 Duel KO (`blockedEarly=true`, full HP/MP restored).
> - **Anti-Regression Verifier:** `/opt/sro-mobile/tools/verify_unity_all.py` updated to include `RuntimePvpModals.cs` + Run #42 core pack checks — **`100% PASS (0 errors)`**.
>
> **Run #41 Summary (`packs.json` v19 — Final Engine Lock: Distinct Skill Anims, 7 VFX Archetypes, Solid Colliders, Walkable Bridges & Donwhang Complete Fix):**
> - **CDN Pack `vsro_combat_vfx_donwhang_v41.zip`** (`required: true`, `stamp: vsro_combat_vfx_donwhang_v41.done`, `107` files, **`748,673` B / `731.1 KB`**, `CRC=PASS`, `HTTP/2 200 immutable`; built via `/opt/sro-mobile/tools/build_v41_combat_donwhang.py`).
> - **Distinct Skill Animations (`23` verified clips, `0` unverified):** Rebuilt `data/skill_vfx_anim_map.json` (`437` groups / `3,256` skill IDs, CH+EU safe) + added `WorldEntity.SkillAnimLockUntil` (`0.55–1.15s`) so `HandleCombatEvent`, `Idle`, `Run`, and basic attacks NEVER overwrite active skill animations mid-swing; `CrossFade(0.08f)` with rewind restart on same-clip chain.
> - **7 Authentic 3D VFX Archetypes (zero flat white floor ring!):** Rewrote `VfxManager.cs` using verified `particles_full/textures/*.png` and ONLY `Mobile/Particles/Additive` + `Mobile/Particles/Alpha Blended`: `SlashArc (68)`, `LightningBolt (39)`, `FirePillar (39)`, `IceShards (31)`, `ShieldDome (122)`, `WindRibbon (60)`, `HitBurst (78)`.
> - **Solid Wall/Building Collisions + Walkable Bridges:** Computed rotated 2D OBB footprints straight from real static `.glb` vertex bounds (`jangan_colliders_v41.json`: **`740`** OBBs / `49.1 KB`; `donwhang_colliders_v41.json`: **`671`** OBBs / `44.9 KB`); smooth 3-iteration circle-vs-OBB slide resolution + spawn safety unstick in `JanganWorldLoader.cs` & `WorldManager.cs`; `IsWalkableStaticKey` updated for `_brid`/`_brg`/`ferry`/`enter`/`bld_w_cd` with `convex=false` `MeshCollider` + `normal.y >= 0.35f`.
> - **Donwhang 3D Complete Fixes:** Loaded exact 102-tile `donwhang_palette.json` + all `102` crisp 128×128 JPGs (eliminating Jangan-palette mismatch); fixed Donwhang blank green minimap (`map_unity/donwhang.jpg` w/ exact `DwMapMinX..MaxZ` bounds); dynamic loading & zone banners (`DONWHANG — Stone Cave Province` / `JANGAN — Capital of China`); wired Guild Manager Ryukang (`npc_wc_guild`) → Guild modal and `gate_npc_wc_*` → Teleport modal.
> - **Permanent Anti-Regression Verifier:** `/opt/sro-mobile/tools/verify_unity_all.py` enforces brace/delimiter balance, ALL `_world`/`_ws`/`_cache`/`_vfx`/`_janganLoader`/`_controls` member checks, partial `RuntimeUI` fields, struct arities, exact 8 shaders, zero forbidden UI components, zero `UnityEngine` in `GameCatalogs.cs`, verbatim clip presence in shipped `base.glb`, VFX texture presence in shipped packs, and collider/palette integrity.
>
> ### LOCKED SYSTEMS — DO NOT BREAK (Runs #38–#41)
> | System | Key Files | Status |
> | --- | --- | --- |
> | Golden `"E"` Joystick & Dark Obsidian UI | `SilkroadTheme.cs`, `RuntimeUI.cs` | **LOCKED** |
> | TouchDragController & 2-Side 4×8 Storage | `TouchDragController.cs`, `RuntimeSystemsModals.cs` | **LOCKED** |
> | Reverse Return Scroll & Jangan/DW Gates | `RuntimeModals.cs`, `RuntimeSromPanels.cs`, `GameCatalogs.cs`, server `sistem_donus-isinlanma.js` | **LOCKED** |
> | Alchemy Parchment Header & 8×5 Bag | `RuntimeSystemsModals.cs` | **LOCKED** |
> | Login Camera Pullback, Contact Shadows, Sunlight/Fog/Sky | `WorldManager.cs`, `VfxManager.cs` | **LOCKED** |
> | WeaponGlowController (`+3..+12`/SOX sleek aura) | `WeaponGlowController.cs` | **LOCKED** |
> | AppUpdater & `ElsaidyUpdate.androidlib` | `AppUpdater.cs`, `Assets/Plugins/Android/ElsaidyUpdate.androidlib/` | **LOCKED** |
> | Distinct Skill Anims + `SkillAnimLockUntil` + 7 VFX Archetypes | `VfxManager.cs`, `WorldManager.cs`, `skill_vfx_anim_map.json` | **LOCKED** |
> | Solid OBB Collisions + Walkable Bridges + Donwhang Suite | `JanganWorldLoader.cs`, `RuntimeUI.cs`, `RuntimeModals.cs` | **LOCKED** |
> | Anti-Regression Verifier (`verify_unity_all.py`) | `/opt/sro-mobile/tools/verify_unity_all.py` | **LOCKED** |
> | `SRO_VT_SHARD` Bridge, 60 FPS, Regen/Auto-Pot, Player Actions, Cape & Duel | `RuntimePvpModals.cs`, `WorldManager.cs`, `VfxManager.cs`, `SroWsClient.cs`, server `sistem_pvp.js` | **LOCKED** |
> | Complete ResInfo & Entry-to-Endgame UI Engine + `RESINFO_BINDING_MAP.md` | `ResInfoSkinLoader.cs`, `SilkroadTheme.cs`, `RuntimeUI.cs`, `vsro_resinfo_ui_v43_r2.zip` | **LOCKED** |
> | Open Beta v1.0 Launch Ready (5 Fixes, Starter Pack, Unique Rewards, `/download`) | `GameBootstrap.cs`, `WorldManager.cs`, `RuntimeUI.cs`, `SroWsClient.cs`, server `routes_auth.js`, `sistem_beceri.js`, `sistem_dirilis-unique.js` | **LOCKED** |
> | Bold Carved Silkroad UI (`ppuMult=0.40f`) + Azure Skybox + Dragon Framing (Run #45) | `ResInfoSkinLoader.cs`, `SilkroadTheme.cs`, `RuntimeUI.cs`, `VfxManager.cs`, `WorldManager.cs`, `vsro_resinfo_ui_v45.zip` | **LOCKED** |
>
>
> **Run #40 Summary (`packs.json` v17 — Zero-Filter Media + Particles Copy-Paste, 4 Live `40947.mp4` Fixes & AAA Polish):**
> - **CDN Packs (`/opt/sro-mobile/tools/build_v40_full_media_particles.py`, all `CRC=PASS`):**
>   - `vsro_full_particles_v40.zip` (`required: true`, `stamp: vsro_full_particles_v40.done`): **4,263 files, `49,510,001` B (`47.2 MB`)** — ALL `4,160` `Particles.pk2` files (`particles_full/**`), `Map.pk2` `skybox/`/`weather/`/`water/` (`env_map/**`), golden `"E"` joystick (`ui/sro_ui/v40_joystick_ring.png`, `v40_joystick_e.png`), soft contact shadow (`fx/v40_contact_shadow.png`), `map_unity/donwhang.jpg`, and **`data/skill_vfx_anim_map.json`** (`437` groups / `3,256` skill IDs bound to verified `base.glb` clips + `particles_full/` textures).
>   - `vsro_full_media_p1_v40.zip` (`27,125` files, `368,248,934` B / `351.2 MB`), `vsro_full_media_p2_v40.zip` (`8,133` files, `394,549,401` B / `376.3 MB`), `vsro_full_media_p3_v40.zip` (`3,149` files, `98,638,456` B / `94.1 MB`) — **100% zero-filter copy-paste of ALL `38,407` `Media.pk2` files** (`required: false` so mobile clients don't stall on optional minimaps).
> - **Server Fixes (restarted `pm2 sro-mobile`, `SQL -> bagli`, `0` errors, backups `.bak_v40`):** `teleporters.json` updated with `dest_jg_town`, `dest_dw_town`, `dest_jg_cave`, `dest_dw_cave` on `gate_ch` & `gate_wc`; `sistem_donus-isinlanma.js` patched (`reverseScrollBul(ch)`) so holding `reverse_return_scroll` bypasses premium/60s cooldown & consumes 1 scroll on `kanalTamamla`.
> - **All 4 `40947.mp4` Unity Fixes:** (a) `RuntimeModals.RefreshNpcModal()` strips `"tp_"` prefix + fallback name match + `GameCatalogs.JanganTeleporters` updated with `gate_wc` & Town/Cave destinations; (b) bag `[USE]` on `reverse_return_scroll` opens World Map Reverse drawer (`OpenReverseDrawerOnMap()`) instead of `inv.use` (`ERR_BUSY`); (c) Alchemy parchment uses `Image.Type.Simple`, warm cream fallback, bold `#1E1004` ink, synced via `_alcmParchmentImg` in `ApplyMediaPk2Skins()`; (d) Login orbit camera shifted back/right (`radius = 25.5f`, `y = 7.8f`, `+2.8f` right) so Dragon Statue clears the Login card.
> - **AAA Visual & Lighting Polish (Zero New Shaders):** Warm golden sunlight (`#FFE8BA`, `1.32f`) + gentle fog (`75–195m`); `Map.pk2` `env_map/skybox/cloud1.png` sky dome; soft grounded `ContactShadow` quad (`Mobile/Particles/Alpha Blended`, `fx/v40_contact_shadow.png`) under every Player/NPC/Pet/Mount/Mob; `VfxManager` bound to `data/skill_vfx_anim_map.json`; sleek `option_texture13/14/15/20` blade aura in `WeaponGlowController`; unified Dark Obsidian + silver/gold metallic border (`OrnatePanelSprite` / `OrnateSlotSprite` / `BuildObsidianHeader`); golden `"E"` Elsaidy Joystick; bold outlined Crit/Block popups & skill cooldown numbers.
>
>
> **Run #39 Summary (`packs.json` v16 — `vsro_cap80_assets_v39.zip`):** Built `/opt/sro-mobile/tools/build_v39_cap80_pack.py` reading real unpacked `/opt/sro-mobile/extracted_pk2/` (`86,657` files + `textdata`), packing **338 files / `101.2 MB` (`106,063,516 B`)**, CRC=PASS, Cloudflare `HTTP/2 200 immutable`: 50 CH D1–D9 & 86 EU D1–D8 weapon/shield GLBs, all 46 popular Avatar GLBs + icons, `sro_item_reverse_return_scroll.png`, `option_texture13/14/15/20.png`, clean cropped `loading_jangan_clean.jpg` / `loading_donwhang_clean.jpg` + copyright-free `v39_clean_bottom_bar.png` (removed baked-in Joymax/VDC-Net2E text from `outer_blackbar_down.png`), and complete Donwhang region (`heights/env/statics/splat/music/map/140 DW-only statics/NPCs/mobs`). Added `reverse_return_scroll` (20 Silk, x10) to server `data/items.json` (`itemMall` `Character` tab) & restarted `sro-mobile` cleanly. Fixed **all 9 live bugs from `40853.mp4`**: (1) suppressed `avatarAttach` pole clipping on wing dresses + custom-rig `wing.glb` → `Bip01 Spine1` + `_dress` slot-index priority; (2) copyright-free loading bottom bar + cropped art; (3) horizontal `18°` spawn camera + Quick-Buff bar elevated to `Y 0.685..0.750`; (4) human-readable `FormatServerErrorToast` replacing raw `ERR_VALIDATION`; (5) moved `TouchDragController.EndDrag()` from `OnPointerUp` to `OnEndDrag` (so `OnDrop` receives payload!) + added `TouchDropTarget` directly on `_char3dRaw`; (6) auto-reconnect fetches fresh enter ticket via `_api.EnterCharacter` instead of reusing single-use `resumeToken` (fixes `ERR_AUTH`); (7) `WeaponGlowController` projects local `MeshFilter.sharedMesh.bounds` corners along blade + `CharacterPreview3D.RefreshEquipment()` updates live on `OnEquipmentChanged`; (8) Alchemy parchment header `best-fit` + `SetAsLastSibling()` + `0.19..0.81` wheel icon fit; (9) crisp small map dots (`0.011f` NPC / `0.012f` mob) + **Donwhang** World Map tab & 3D zone loading.
>
> **Run #38B Summary (Pure C# — `packs.json` v15 unchanged):** Permanent `SnapToGroundSurface` + `OnWalkableStaticsSpawned` re-snap across NPCs/Stalls/Mobs/Pets/Player; new LOCKED `TouchDragController.cs` (ghost icon + green drop highlight wired across SKILLS↔HUD, HUD swap, Inventory reorder, Inventory↔Equip/3D Hero, rebuilt 2-side `4×8` Storage/Warehouse grid w/ `+1M`/`-1M`/`ALL IN`, and Alchemy `8×5` Bag→Wheel/Sockets); new LOCKED `WeaponGlowController.cs` (`Mobile/Particles/Additive` `+3..+12` & `SOS/SOM/SUN` tiered glow + sparks + trail) + `ProceduralAttachMotion` wing-flutter/cape-sway; interactive `1.0x–3.5x` pinch-zoom/pan World Map (`RawImage.uvRect`, zero `Mask`) + Reverse Return Scroll confirmation bar (`taction.teleport` / `return.start`); cached `SilkroadTheme.MakeCircularSprite()` mask; real `sro_item_pill_universal_01.png` icon, ~15% compacted skill cluster, borderless collapsible Quick-Buff bar, removed floating top-left Gold box, `alpha 0.40` status pill / `alpha 0.58` chat, bright cyan/gold Inventory Page tab, unclipped stats line, deduplicated `avatar_pirate_hat2`, and `v36b_elsaidy_title.png` + opaque copyright mask on Loading Screen. All v38B modules marked **LOCKED** in `MODULE_MAP.md`.
> Target audience: Any engineer picking up the Android Unity 3D client, CI/CD pipeline, asset pack pipeline, or backend integration.

---

## 1. Executive Overview & Live URLs

**Elsaidy Silkroad Mobile** is a native Android 3D MMORPG client built in **Unity 2022.3.62f3 LTS** (`IL2CPP`, `ARM64`, `Gamma`, `minSdkVersion 24`) that connects directly to the live **vSRO 1.188-based Silkroad Web Game** backend running on the VPS.

| Resource | Value |
| --- | --- |
| Live HTTPS Base URL | `https://hag.elsaidy.org` |
| Live WebSocket URL | `wss://hag.elsaidy.org/ws` (`proto: 10`, `worldId: "world1"`) |
| Assets CDN Base URL | `https://hag.elsaidy.org/assets/` |
| Asset Pack Index | `https://hag.elsaidy.org/assets/packs/packs.json` (`no-cache`) |
| GitHub Repository | `https://github.com/AliAhmedElseidy/elsaidy-sro-unity` (**Public**, HTTP 200) |
| Git SSH Remote | `git@github.com:AliAhmedElseidy/elsaidy-sro-unity.git` (`branch: main`) |
| Primary Update Feed | `https://github.com/AliAhmedElseidy/elsaidy-sro-unity/releases/download/latest/app-version.json` |
| VPS Mirror Update Feed | `https://hag.elsaidy.org/assets/downloads/app-version.json` (`no-cache`) |
| Unity Version | **`2022.3.62f3` LTS** (revision `96770f904ca7`) |
| Android Package ID | `org.elsaidy.sro.unity` |
| FileProvider Authority | `com.elsaidy.sromobile.fileprovider` |
| Product Name | `Elsaidy` |
| Unity Project Path | `/opt/sro-mobile/unity-app/` |
| Backend App Path | `/opt/sro-mobile/app/` (**do not modify gameplay source from Unity tasks**) |

### Coordinate Conversion (`ProtocolConfig.cs` ↔ `server/db.js`)
- `Scale = 0.15f`, `OffX = -38880f`, `OffZ = -26496f`, `RegionSize = 1920f`, sector width `288` units.
- `gameX = 0.15 * (regionX * 1920 + localX) - 38880`
- `gameZ = 0.15 * (regionZ * 1920 + localZ) - 26496`
- `gx = (x + 38880) / 288`, `gz = (z + 26496) / 288`

---

## 2. VPS & Backend Architecture

### Services
- **MSSQL Database (Docker)**: container `sro-mssql` (`mcr.microsoft.com/mssql/server:2022-latest`).
  - `SRO_VT_ACCOUNT`: `TB_User`, `SK_Silk` (`silk_own`).
  - `SRO_VT_SHARD`: `_Char`, `_User`, `_CharSkillMastery`, `_CharSkill`, `_Inventory`, `_Items`, `_RefObjCommon`, `_RefObjItem` (`MaxStack`), `_RefSkill`.
  - `SRO_WEB_GAME`: `WebWallet` (`jadeUnits`: `1 Silk = 100 Jade`, `1 Jade = 100 jadeUnits`), `WebCharInventory` (`Kap='equip'`, slots `8/9/10` hold `avatarDress`/`avatarHat`/`avatarAttach`), `WebCharInventoryEk`, `WebCharStyle`, `WebCharZone`.
- **Node.js Game Server (PM2)**: process `sro-mobile` listening on `127.0.0.1:3000`.
  - Config: `/opt/sro-mobile/app/server/config.json` (note: `db.js` expects `new Db(cfg.sql)`, not `cfg`).
  - Key server files: `server.js`, `gameloop.js`, `combat.js`, `kalicilik.js`, `charcreate.js`, `admin_mall.js`, `routes_auth.js`, `schemas.json`, `db.js`, `data/{items,skills,modelmap,npcshops,teleporters}.json`.
  - Reference formulas: `maxHp = floor(STR * 10 * 1.02^(L-1))`, `maxMp = floor(INT * 10 * 1.02^(L-1))`.
  - Stat allocation WS: C2S `stats.allocate` (`op=32`, `{str, int}` delta) → S2C `stats.update` (`op=146`, `{base:{str, int, unspent}, derived, hp, mp}`).
- **Nginx + Cloudflare CDN**: `/etc/nginx/sites-available/hag.elsaidy.org`
  - `/assets/packs/packs.json` and `/assets/downloads/app-version.json`: `Cache-Control: no-cache, must-revalidate` (`always`) so updates are immediate.
  - `/assets/`, `/icons/`, `/app/`, `/manifests/`, and `\.(glb|png|webp|wasm|woff2|ktx2|bin|gz|zip)$`: `Cache-Control: public, max-age=31536000, immutable` (`always`) so Cloudflare caches heavy static packs at the edge with minimal VPS bandwidth.
  - WebSocket upgrade routes proxied to `127.0.0.1:3000` with `3600s` read/send timeouts.
- **ZIP Resource Packs** (`/opt/sro-mobile/app/client/assets/packs/`):
  - **`pc_ui_overhaul_v34.zip` (Delta Patch v34, Latest)**: **29 files, `347,037` bytes (`338.9 KB`)**, `stamp: pc_ui_overhaul_v34.done`, `required: true` — Complete authentic **PC vSRO 1.188 Joymax bronze/gold/engraved UI overhaul** (`ui/sro_ui/v34_*.png`: `win_frame`, `win_header`, `panel_inner`, `subbox`, `divider`, `slot_empty/selected/equip`, `btn_gold/dark/red/close` normal + pressed pairs, `tab_active/inactive`, `char_sheet_bg`, `inv_gold_bar`, `alchemy_plate`, `skill_tree_bg`, `skill_slot`, `tooltip_frame`, `chat_frame`, `exp_bar_frame/fill`, `skill_wheel_slot`, `login_card`). `HTTP/2 200` `content-length: 347037`.
  - **`elsaidy_master_patch_v32_r2.zip` (Master Delta Patch v32, still active in `"patches"`)**: **72 files, `990,923` bytes (`967.7 KB`)**, `id: elsaidy_master_patch_v32`, `stamp: elsaidy_master_patch_v32.done`, `required: true` — `Particles.pk2` alpha-fixed VFX (**`61`** PNGs under `vfx/sro_particles/*.png`), **`data/skill_vfx_manifest.json`** (**`26`** profiles mapped to verified `base.glb` clips: `41` CH / `56` EU), **`data/skill_names_en.json`** (**`3,703`** real English skill names), **`env/sro_sky_day.png`** (`512×256` daytime azure sky + cumulus clouds), **`ui/sro_ui/v32_chat_bg.png`** (dark obsidian-gold PC vSRO chat box), and 7 social/fortress/macro icons (`v32_ico_*.png`). *(Published under `_r2` filename to bypass Cloudflare's immutable edge cache of an earlier `950,378`-byte build; `HTTP/2 200` `content-length: 990923`.)*
  - `ui_patch_v31.zip` (Delta Patch v31, still active in `"patches"`): **35 files, `209,700` bytes (`204.8 KB`)**, `stamp: ui_patch_v31.done`, `required: true` — unified `Media.pk2` UI pack (13 `v31_*.png` + all 21 `v30_*.png`) + **`data/items_tooltip_catalog.json`** (**`2,860` real vSRO items**, `957.1 KB`). Existing `v32/v33` installs skip the 350 MB base pack, `v31`, and `v32`, downloading **only `v34` (~339 KB)**!
  - `ui_patch_v30.zip` (superseded Delta Patch v30): **21 files, `68,448` bytes (`66.8 KB`)**, kept on disk for backward compatibility.
  - `jangan_full_v5.zip`: **2,877 files, `366,985,524` bytes (`349.98 MB`)**, `required: true` (permanent base pack) — unified full Jangan pack + Run #27: 44 authentic `Media.pk2` `ui/sro_menu/` assets + horse/pet SFX + all v4 assets.
  - `jangan_full_v4.zip`: **2,830 files, `365,957,454` bytes (`349.00 MB`)**, kept on disk for backward compatibility.
  - `jangan_full_v3.zip`: **2,827 files, `365,937,115` bytes (`348.98 MB`)**, kept on disk for backward compatibility.
  - `jangan_full_v2.zip`: **2,678 files, `305,403,723` bytes (`291.26 MB`)**, kept on disk for backward compatibility.
  - `jangan_core_v3.zip`: **1,863 files, `64,910,908` bytes (`61.90 MB`)**, `required: false` — lite fallback pack kept on disk for older APKs.
  - `packs.json`: `version: 11`, lists permanent base `jangan_full_v5`, optional `jangan_core_v3`, and `"patches": [ui_patch_v31, elsaidy_master_patch_v32, pc_ui_overhaul_v34]`.
  - Legacy `jangan_core_v1.zip` (`61,690,384` B) still sits on disk for backward compatibility with older APKs.
- **Converted Unity Parchment Maps** (`/opt/sro-mobile/app/client/assets/map_unity/`):
  - Generated via Python Pillow with verified **north-up** tile seam orientation (`flip_y=True`).
  - Files: `world_parchment.jpg` (`1024×341`), `jangan_town.jpg` (`1024×1024`, `X: 8064..11232, Z: -288..2880`), `jangan_minimap.jpg` (`1024×1024`, `X: 8928..10368, Z: 864..2304`), `jangan_province.jpg`, `jangan_parchment.jpg`, `donwhang.jpg`, `hotan.jpg`, `samarkand.jpg`.
- **VPS APK Downloads Directory**: `/opt/sro-mobile/app/client/assets/downloads/` (served at `https://hag.elsaidy.org/assets/downloads/`).
- **Raw PC Client Reference**: `/opt/sro-mobile/pc-client/VSRO_Client/` (`3.7G`) — original vSRO 1.188 client assets for future zone/UI/audio extraction.

---

## 3. Unity Client Architecture (`/opt/sro-mobile/unity-app/`)

### Key Packages (`Packages/manifest.json`)
- `com.unity.cloud.gltfast`: `6.10.1` (`.glb` runtime loader)
- `com.unity.cloud.ktx`: `3.5.0` (KTX2/BasisU texture decoding inside `.glb`s)
- `com.endel.nativewebsocket`: UPM Git (`wss://` client)
- `com.unity.ugui`: `1.0.0` + built-in Physics, Animation, Audio, ImageConversion, JSONSerialize, UnityWebRequest modules.

### File-by-File Map (`Assets/`)

#### `Assets/Editor/`
- **`ArabicFixer.cs`** (`Elsaidy.Sro.UI`): Pure-C# zero-dependency Arabic contextual shaper (Unicode Presentation Forms-B, Lam-Alef ligatures, RTL mixed-language ordering) applied to `RuntimeUI.cs` chat.
- **`extract_v23_pk2_assets.py`** (`/opt/sro-mobile/tools/`): Cross-linked Run #23 extractor for `Media.pk2` (37 UI PNGs + watermark-free `login_bg.jpg`, `charselect_bg.jpg`, `loading_jangan.jpg`), `Map.pk2` (102/102 Jangan `tile2d/*.ddj` → `terrain_tiles/*.jpg` + `tiles_manifest.json`), and `Particles.pk2` (radial edge-masked `alpha=0` sprites + synthetic `soft_glow_radial.png`, `flame_wisp_soft.png`, `target_ring_soft.png`).
- **`extract_v22_artwork.py`** (`/opt/sro-mobile/tools/`): Decrypts `Media.pk2` (Blowfish `"169841"` with uint32 word-endian swap), strips 20-byte `JMXVDDJ` header, and exports `1280×720` `login_bg.jpg`, `charselect_bg.jpg`, and `loading_jangan.jpg` to `/opt/sro-mobile/app/client/assets/ui/sro_art/`.
- **`BuildScript.cs`** (global namespace): Headless CI entry point `BuildScript.BuildAndroid()`. Reads `APP_VERSION_CODE` / `APP_VERSION_NAME`, syncs `BuildInfo.cs`, configures `org.elsaidy.sro.unity` (`IL2CPP`, `ARM64`, `OptimizeSize`, API 24+, landscape), optionally applies permanent keystore from env vars (gracefully falls back to debug keystore), enforces the 8 lightweight always-included shaders (adding `Mobile/Particles/Additive` and `Mobile/Particles/Alpha Blended`; actively stripping `Standard`, `Legacy Shaders/Diffuse`, and `Particles/Standard Surface`), writes `Assets/Scenes/Main.unity`, builds `Builds/Android/Elsaidy-Unity.apk`.
- **`SfxManager.cs`** (`Elsaidy.Sro.World`): Pooled 6-voice `AudioSource` SFX manager loading authentic vSRO `.ogg` clips with in-memory cache; strictly respects `SfxEnabled`.
- **`VfxManager.cs`** (`Elsaidy.Sro.World`): Lightweight particle/trail VFX manager, `+5/+7/+9+` weapon alchemy glow + slash `TrailRenderer` (`CharacterVisualComposer.cs` -> 3D world + `CharacterPreview3D`), elemental skill bursts (Bicheon/Fire/Lightning/Cold), hit sparks, level-up/buff/Berserk auras, and procedural Silkroad Sky Dome (`sky/cloud1.png` + `sky/lens1.png`).

#### `Assets/Scripts/Core/`
- **`ProtocolConfig.cs`**: Server endpoints, `proto: 10`, `Scale/OffX/OffZ`, REST path constants, WS opcode name constants, `VsroToGame` / `GameToVsro`.
- **`BuildInfo.cs`**: Auto-generated `VersionCode` & `VersionName` updated by CI (`github.run_number` / `0.1.<run_number>`) and `BuildScript.cs`.
- **`AppUpdater.cs`**: In-app APK auto-updater. Checks GitHub Releases `latest/app-version.json?t=<ticks>` with fallback to `hag.elsaidy.org/assets/downloads/app-version.json`. Streams APK via `DownloadHandlerFile` to `Application.persistentDataPath/update/Elsaidy.apk.part`, atomically renames, checks Android 8+ `canRequestPackageInstalls()`, and triggers native package installer via dependency-free `UpdateFileProvider` (with `Application.OpenURL` fallback).
- **`GameBootstrap.cs`**: `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` entry point (`[ElsaidyApp]`, `DontDestroyOnLoad`). Creates `EventSystem` + wires `SroApiClient`, `SroWsClient`, `AssetCacheManager`, `JanganWorldLoader`, `CharacterPreview3D`, `TouchControls`, `WorldManager`, and `RuntimeUI` inside defensive `try/catch` blocks.

#### `Assets/Scripts/Net/`
- **`SroApiClient.cs`**: REST client (`server-info`, `status`, `security-questions`, `register`, `login`, `session`, `logout`, `me`, `characters` list/create/delete, `enter` → WS ticket). Stores saved session in `PlayerPrefs`.
- **`SroWsClient.cs`**: `NativeWebSocket` `{t, d, q}` JSON framing covering `hello → auth → auth.ok → zone.init → zone.ready`, `move.click`/`stop`, `target.set`/`clear`, `combat.attack`/`stop`, `entity.*`, `inventory`/`equip`, `chat.*`, `mastery.raise`, `skill.learn`/`skill.cast`, `mall.*`, `npc.*`/`teleport`, `stats.allocate`/`stats.update`, `buffs.update`, `respawn`.

#### `Assets/Scripts/Input/`
- **`TouchControls.cs`**: Floating joystick vector, single-finger orbit yaw/pitch, 2-finger pinch zoom, tap raycast selection, and `CameraMode` (`2D` fixed 42°, `3D` horizontal orbit 32°, `3D+` free 12°..65°).

#### `Assets/Scripts/World/`
- **`AssetCacheManager.cs`**: Persistent disk cache at `Application.persistentDataPath/sro_cache/`. Fetches `packs.json`, streams ZIP packs via `DownloadHandlerFile`, extracts on background `Task.Run` (`System.IO.Compression`, zip-slip guarded), tracks `<packId>.done` stamps, supports single-file HTTP fallback + cached `Sprite` icon/map loading (`GetTotalCacheBytes`, `ClearAllCache`).
- **`JanganWorldLoader.cs`**: Parses binary `MMHF` v1 `heights.bin` + `splat/jangan_province.bin`, builds chunked terrain meshes with `ground/tiles/*.png` palette sampling on `Mobile/Diffuse` (neutral earth/olive init — zero white flash), distance-streams `statics.json` `.glb`s with prototype caching, exposes `CenterChunkReady` for smooth fade-in.
- **`CharacterVisualComposer.cs`**: Retargets equipped Avatar & Armor `SkinnedMeshRenderer`s onto the animated 43-joint `Bip01` skeleton of `base.glb` (`updateWhenOffscreen = true`), hides covered naked body meshes (never `face`), attaches weapons (`Bip01 R HandMid` / `R Hand`), shields (`Bip01 L Hand` / `L Forearm`), and wings (`wing.glb`). Used in BOTH live world and `CharacterPreview3D`.
- **`CharacterPreview3D.cs`**: Dedicated preview `Camera` + `RenderTexture` with bright 360° spotlight lighting for live rotating character + weapon/avatar preview in Create Character and 3D Character Profile (`ShowEquipped`).
- **`GameCatalogs.cs`**: Client catalogs (skills, masteries, starter gear, Jangan mobs/NPCs, teleport points) + tier-stripping `ResolveWeaponGlb`, `ResolveGearGlb`, and gender-aware `ResolveItemIconPath`.
- **`WorldManager.cs`**: Entity spawning/updates, `AndroidSafeMaterialGenerator` (glTFast PBR/KTX2 → `Mobile/Diffuse` with zero magenta/white models), 2/frame `.glb` time-slicing, 360° dual directional + `AmbientMode.Trilight` lighting, daytime sky/fog, procedural flat 3D Target Selection Ring (`Unlit/Color`, red/green), music/SFX, auto-hunt/potion/loot/walk loops, `HasLearnedSkillGroup()` guard before `skill.cast`.

#### `Assets/Scripts/UI/`
- **`SilkroadTheme.cs`**: Startup procedural sprite generator (cached statically, zero external shaders): 9-sliced obsidian/antique-gold bevel panels with corner diamonds, bronze-gold metallic headers, gold/dark/red buttons, tab sprites, glossy vertical HP/MP/EXP bars, 256×256 metallic circle medallions, recessed slots, ruby-gold Zerk orbs, chat fade gradient, directional chevron arrow, spotlight backdrop.
- **`RuntimeUI.cs`** (`partial`): 3-Canvas architecture (`StaticHudCanvas` sort 10, `DynamicHudCanvas` sort 11 with **no** `GraphicRaycaster`, `ModalCanvas` sort 15) inside `SafeAreaFitter` + `CanvasScaler(1280×720 Expand)`. Houses Login (with version badge, auto-update button/progress bar, lobby art/music), Patcher, Char Select, Create Character (live 3D preview), floating top-left medallion HUD, real-time `128×128` CPU circular scrolling Jangan minimap (zero `Mask`), borderless chat, `F1–F4` × 8 combat cluster, `0.18s` throttled updates with string caching, `"ENTERING JANGAN..."` fade, sleep overlay, error overlay.
- **`RuntimeModals.cs`** (`partial`): `SKL` (Skills & Masteries + slot assign), `INV` (real vSRO `ui/equip/slot_*.png` silhouettes + bag grid), `F10` (Item Mall + Silk balance), `NPC` (Shop Buy/Sell, Teleporter, Dialog), Chat Drawer.
- **`RuntimeSromPanels.cs`** (`partial`): Centered ornate **4×4 Silkroad Icon Menu Grid** (`Media.pk2` icons + direct Logout bar), 3D `CHAR` Profile + `STR`/`INT` stat allocator, Auto-Hunt & Auto-Potion Config (`COMBAT`/`RECOVERY`), 2-Column real parchment Jangan/World Map + Auto-Walk (`24×24` player arrow), Settings (`AUDIO`/`GRAPHICS`/`PACKS`/`ACCOUNT` incl. `CHECK FOR UPDATE` / `UPDATE`).
- **`RuntimeSystemsModals.cs`** (`partial`, Run #27): **Alchemy (++)** (`item.enhance` / `stone.apply` + `alcm_slot_open` / FX flash / `.ogg` SFX), **Storage / Warehouse** (`bank.*` + `npc_ch_warehouse_w` → `npc_ch_warehouse`), **Pets & Mounts** (`mount.*` / `pet.*` / `gpet.*`), **Unique Boss Timers & Ranking** (`unique.timers` / `unique.board`), **Return Scroll Casting Gauge** (`return.start`/`cancel`), and **Silkroad "You Have Died" Modal** (`respawn.request` / `revive.offer` / `revive.respond`).
- **`RuntimeSocialModals.cs`** (`partial`, Run #33): **Guild** (`guild.*`), **Party + Left-Side Party HP HUD** (`party.*`), **Trade** (`trade.*`), **Stall / Player Market** (`stall.*`), **Quests — 81 Quests / 16 Dailies** (`quest.*`), and shared **Accept/Decline Invite Popup**.

#### `Assets/Plugins/Android/`
- **`ElsaidyUpdate.androidlib/`** (`project.properties`, `AndroidManifest.xml`, `res/xml/file_paths.xml`): Unity 2022.3-compliant Android Library plugin declaring `REQUEST_INSTALL_PACKAGES` and `UpdateFileProvider` (loose `Assets/Plugins/Android/res/` is **obsolete and throws an exception** in Unity 2022.3 LTS!).
- **`UpdateFileProvider.java`**: Zero-dependency read-only `ContentProvider` serving APKs strictly from `<externalFilesDir>/update/` or `<filesDir>/update/` with canonical path validation (zero AndroidX Gradle dependency required).

#### `Assets/link.xml`
Preserves `UnityEngine.PhysicsModule`, `UnityEngine.AnimationModule`, `UnityEngine.AudioModule`, `UnityEngine.UnityWebRequestAudioModule`, `UnityEngine.UI`, `System.IO.Compression`, `System.IO.Compression.FileSystem`, `glTFast`, and `Ktx` against IL2CPP stripping.

---

## 4. CRITICAL DO-NOT-BREAK GUARDRAILS

1. **NEVER add `"Standard"` or `"Legacy Shaders/Diffuse"` to `m_AlwaysIncludedShaders`:** It explodes shader variants and hangs GitHub Actions CI for 39+ minutes. Keep ONLY the 8 lightweight shaders in `BuildScript.cs`: `UI/Default`, `Sprites/Default`, `Unlit/Color`, `Unlit/Texture`, `Unlit/Transparent Cutout`, `Mobile/Diffuse`, `Mobile/Particles/Additive`, `Mobile/Particles/Alpha Blended`.
2. **NEVER use `VerticalLayoutGroup`, `HorizontalLayoutGroup`, `GridLayoutGroup`, `ContentSizeFitter`, `ScrollRect`, or `Mask` in programmatic UI:** Causes Run #8-style blank screens / clipping / GC spikes on Android. Always use normalized `anchorMin`/`anchorMax` inside `SafeAreaFitter`.
3. **Preserve `Assets/link.xml`:** Removing `PhysicsModule` breaks `CapsuleCollider`; removing `System.IO.Compression*` breaks ZIP pack extraction; removing `glTFast`/`Ktx` breaks `.glb`/KTX2 models on IL2CPP.
4. **Keep `raycastTarget = false` on non-interactive UI & keep `DynamicHudCanvas` without a `GraphicRaycaster`:** Critical for mobile touch FPS.
5. **Never place `[Header(...)]` on C# auto-properties:** Causes `CS0592` compile error (only valid on fields).
6. **Never use loose `Assets/Plugins/Android/res/`:** Unity 2022.3 throws `OBSOLETE - Providing Android resources in Assets/Plugins/Android/res was removed`. Keep resources inside `*.androidlib/`.
7. **Never commit `*.keystore`, `*.jks`, or passwords:** Already ignored in `.gitignore`. Permanent keystore lives ONLY on VPS at `/root/elsaidy-keystore/elsaidy-release.keystore` (`chmod 600`) and in GitHub Secrets.
8. **Never double-decompress HTTP `Content-Encoding: gzip`:** `UnityWebRequest` auto-decompresses gzip responses when the server sends `Content-Encoding: gzip`.
9. **Keep `m_ColorSpace: 0` (Gamma) and `IL2CPP` + `ARM64` + `OptimizeSize`:** Required for fast CI (~5–6 min), proper UI/shader colors, and modern 64-bit Android compatibility.
10. **Keep `AndroidManifest.xml` authority & `AppUpdater.FileProviderAuthority` identical:** Both must equal `"com.elsaidy.sromobile.fileprovider"`.
11. **Do NOT modify `/opt/sro-mobile/app/server/` or `/opt/sro-mobile/app/client/src/`** during Unity client tasks.

---

## 5. Operational Runbooks

### A. Build & Push Unity Client Changes
```bash
cd /opt/sro-mobile/unity-app
git status
git add -A
git commit -m "Describe change"
GIT_TERMINAL_PROMPT=0 git push origin main
```
SSH deploy key (`/root/.ssh/id_ed25519`) is already configured for `origin`. Every push to `main` automatically triggers `.github/workflows/build-unity-apk.yml`, increments `versionCode = github.run_number` (`0.1.<run_number>`), uploads artifact `Elsaidy-Unity-APK`, and updates the rolling GitHub Release `latest` (`Elsaidy.apk` + `app-version.json`).

### B. Add Permanent Android Keystore Secrets to GitHub
The permanent release keystore has already been generated at `/root/elsaidy-keystore/elsaidy-release.keystore` (`chmod 600`). Until these secrets are added, CI gracefully falls back to Unity's default debug keystore (meaning in-place APK upgrades across CI runs require matching signatures once you add the secrets!).

1. Print secrets privately in Termius:
   ```bash
   cat /root/elsaidy-keystore/SECRETS_TO_ADD_TO_GITHUB.txt
   ```
2. Open GitHub → `AliAhmedElseidy/elsaidy-sro-unity` → **Settings → Secrets and variables → Actions → New repository secret**.
3. Add all 4 secrets exactly as named:
   - `ANDROID_KEYSTORE_B64`
   - `ANDROID_KEYSTORE_PASS`
   - `ANDROID_KEY_ALIAS` (`elsaidy`)
   - `ANDROID_KEY_PASS`
4. Keep an offline encrypted backup of `/root/elsaidy-keystore/elsaidy-release.keystore` — **losing it prevents in-place upgrades of installed APKs.**
5. Verify on the next CI run log: `[BuildScript] Using permanent release keystore (alias: elsaidy).`

*(Required existing Unity secrets: `UNITY_EMAIL`, `UNITY_PASSWORD`.)*

### C. Rebuild & Publish ZIP Resource Packs
1. Place any new Unity-compatible assets under `/opt/sro-mobile/app/client/assets/` (e.g., `map_unity/*.jpg` converted via Pillow from `.webp` since Unity doesn't natively decode WebP cleanly via `ImageConversion.LoadImage`).
2. Package into a **new versioned filename** (e.g., `jangan_core_v3.zip`) using Python `zipfile.ZIP_DEFLATED` with paths relative to `/opt/sro-mobile/app/client/assets/` so extraction into `sro_cache/` matches `AssetCacheManager` paths verbatim.
3. Update `/opt/sro-mobile/app/client/assets/packs/packs.json` (`id`, `url`, `sizeBytes`, `fileCount`, `version`). Never overwrite an old immutable `.zip` filename in place — Cloudflare caches `.zip` with `max-age=31536000, immutable`!
4. Update the pack ID string in `RuntimeUI.cs` (patcher) & `RuntimeSromPanels.cs` (Settings → `PACKS`) when bumping `jangan_core_v*`.
5. No Nginx restart needed for new pack files (only if editing `/etc/nginx/sites-available/hag.elsaidy.org`, then run `nginx -t && systemctl reload nginx`).

### D. Backup & Edit Characters in MSSQL (`sro-mssql`)
Always back up the character row(s) first before writing! Run a quick Node script using the server's own driver (`/opt/sro-mobile/app/server/db.js`):
```bash
node -e '
const fs = require("fs");
const { Db } = require("/opt/sro-mobile/app/server/db.js");
const cfg = JSON.parse(fs.readFileSync("/opt/sro-mobile/app/server/config.json", "utf8"));
(async () => {
  const db = new Db(cfg.sql); // IMPORTANT: pass cfg.sql, NOT cfg!
  const rows = await db.query("SELECT CharID, CharName16, CurLevel, Strength, Intellect, RemainStatPoint, RemainSkillPoint, RemainGold FROM SRO_VT_SHARD.._Char WHERE CharName16 = @n", { n: "Elsaidy" });
  console.log(rows);
  process.exit(0);
})();
'
```
- Remember `_RefObjItem` (not `_RefObjCommon`) stores `MaxStack`.
- `items.json['items']` is an **array**, not a dict.
- Restart `pm2 restart sro-mobile` after offline DB edits if the character or wallet might be cached in memory.

### E. Trigger & Verify In-App Auto-Updates
1. Push a commit to `main` (or manually trigger **Actions → Build Unity Android APK → Run workflow**).
2. Confirm the **Release `latest`** at `https://github.com/AliAhmedElseidy/elsaidy-sro-unity/releases/tag/latest` contains both `Elsaidy.apk` and `app-version.json` with incremented `versionCode`.
3. Optionally mirror `app-version.json` to `/opt/sro-mobile/app/client/assets/downloads/app-version.json` as backup (`Cache-Control: no-cache, must-revalidate` already configured).
4. On Android device with an older APK (`BuildInfo.VersionCode < release.versionCode`):
   - Launch → Login screen silently checks feed → glowing gold **`UPDATE AVAILABLE (v0.1.X)`** button appears top-right.
   - Or open **Menu (`≡`) → Settings → `ACCOUNT` → `CHECK FOR UPDATE`**.
   - On first update (Android 8+), user may be prompted once to enable **Install unknown apps** for Elsaidy; tap `UPDATE` again to install immediately without re-downloading.
   - Note: `UpdateFileProvider` eliminates any `androidx.core` Gradle dependency; if an older device blocks direct intent, `AppUpdater` falls back to `Application.OpenURL(apkUrl)`.

---

## 6. Project Status & Next Roadmap

### Completed Milestones (Runs #1–#18)
- **Runs #1–#9**: Unity `2022.3.62f3` LTS scaffold, GitHub Actions Personal license activation, `IL2CPP ARM64 OptimizeSize`, Gamma color space, stripped `Standard`/`Legacy Shaders/Diffuse` (5–6 min CI builds), fixed `CS0592`, live REST/WS login & combat MVP.
- **Run #10**: `heights.bin` (`MMHF` v1) + `splat/jangan_province.bin` chunked terrain, `statics.json` distance streaming, `AssetCacheManager`, responsive `SafeAreaFitter` + `Expand` CanvasScaler.
- **Run #11**: `Assets/link.xml`, `com.unity.cloud.ktx`, `AndroidSafeMaterialGenerator` (real textures, zero white/magenta `.glb`s), daytime Silkroad sky, circular HUD.
- **Run #12**: 360° dual-light + `AmbientMode.Trilight`, real Silkroad icons, weapon attach, radar minimap, chat drawer, `INV`/`CHAR`, nameplates, floating dmg, EXP bar, Auto-Hunt, Jangan music.
- **Run #13**: Lobby artwork/music, full Character Create/Delete (`charcreate.js`), first-launch patcher, portrait frame, clean NPC target bar.
- **Run #14**: JOB SRO HUD (`F1–F4` × 8 hotbar, Zerk orbs, potion counters, `SLEEP`), live 3D `CharacterPreview3D`, `SKL`/`F10`/NPC modals, terrain base-color flash fix.
- **Run #15**: Versioned ZIP packs (`jangan_core_v1.zip`, `jangan_full_v1.zip`) + Nginx `immutable` CDN caching, background `Task.Run` unzip, 3-Canvas UI split, `0.18s` throttling, 2/frame `.glb` time-slicing, Menu Drawer, 3D `CHAR` + `STR`/`INT` allocator, Auto Config, `2D/3D/3D+` camera, 2-Column Map + Auto-Walk, Settings, 3D Target Ring.
- **Run #16**: `SilkroadTheme.cs` ornate 9-sliced gold/obsidian UI engine, north-up `map_unity/` JPG parchment maps, `jangan_core_v2.zip` (`packs.json` v2), floating portrait medallion, CPU circular scrolling Jangan minimap (zero `Mask`), real `ui/equip/slot_*.png` silhouettes.
- **Run #17**: `CharacterVisualComposer.cs` (43-joint `Bip01` skinned Avatar/Armor retargeting + weapons/shields/wings in world & 3D Profile), tier-stripping `GameCatalogs.cs`, fixed `24×24` map player arrow, `HasLearnedSkillGroup()` guard against `ERR_UNKNOWN_SKILL`, `"Elsaidy"` upgraded to Lv.80 + Admiral Avatar + Elysium Pegasus gear.
- **Run #18**: Permanent VPS Android release keystore generated (never committed), GitHub Actions auto-versioning (`BuildInfo.cs`) + optional keystore signing + rolling `latest` GitHub Release (`Elsaidy.apk` + `app-version.json`), `AppUpdater.cs` + `ElsaidyUpdate.androidlib` + dependency-free `UpdateFileProvider.java`, Login & Settings → `ACCOUNT` auto-update UI, and this handoff guide.

- **Run #32 (`40d9dd8`)**: Master 4-PK2 Delta Patch `elsaidy_master_patch_v32_r2.zip` (`990,923` B / `967.7 KB`, 72 files, `packs.json` v10, keeps `ui_patch_v31`): `61` alpha-fixed `Particles.pk2` PNGs (`vfx/sro_particles/`), `data/skill_vfx_manifest.json` (`26` profiles mapped to verified `base.glb` clips: `41` CH / `56` EU), `data/skill_names_en.json` (`3,703` English skill names), `env/sro_sky_day.png` (`Unlit/Texture` sky dome), dark `ui/sro_ui/v32_chat_bg.png`, and 7 social/fortress/macro icons (`v32_ico_*.png`). Official `Assets/Textures/AppIcon.png` (`512×512`) applied cleanly via `BuildScript.ApplyAndroidAppIcon()`. `GameCatalogs.cs` decoupled from `UnityEngine` (via `AssetCacheManager.LoadJsonAsync<T>`). Multi-layered projectiles + ground magic circles + verified `base.glb` clips in `VfxManager.cs`. Pro 4-Tab Macro (`SETTINGS | ATTACK | BUFF | POTION`), dark PC vSRO chat box (`ALL`/`PARTY`/`GUILD`/`GLOBAL` + `TYPE`), English skill/Mall names everywhere, `SKL` inspect bar & Magic POP greeting fixes, direct 3D NPC tap auto-walk + auto-open, `SphereCastNonAlloc` camera collision, and `SaveCharStatsCache`/`LoadCharStatsCache` real Gold/MaxHP/MaxMP on Character Select.
- **Run #33 (`2c7ac3a`)**: Full **Equip / Unequip** (`inv.move` `bag<->equip` for all 15 slots incl. `AVDR`/`AVHT`/`AVAT` via `GameCatalogs.ResolveEquipSlotIndex`, instant 3D world + preview + cache sync); live top-center color-coded **Ping (ms)** pill (`ping`/`pong` RTT every 3s: green `<90`, yellow `90–180`, red `>180`); **6 v0.1.32 live fixes** (melee range gate + auto-walk + `0.12s` impact VFX sync, Gold sync across HUD/Bag/CharSelect, Macro `0.35s` GCD + `0.15s` CD margin + silent `ERR_NOT_FOUND`/`ERR_COOLDOWN` suppression, hidden brown spawn capsule + `SelfHeroReady` fade gate, `1.5×` Buff/Imbue VFX scale, clean Login layout without misaligned `RESUME`); **Anti-Lag** (`Hide Other Players' VFX` toggle in Settings → `GRAPHICS` + silent WS auto-reconnect with `2/4/6/8/10s` backoff); and **`RuntimeSocialModals.cs`** wiring all 5 live server systems (**Guild**, **Party + Left-Side HP HUD**, **Trade**, **Stall**, **81 Quests / 16 Dailies**) into a crisp **5×4 Silkroad Menu Grid** using `v32_ico_*.png`. No server or CDN pack changes.
- **Run #34 (latest)**: Complete **0-to-100% PC vSRO 1.188 Joymax Bronze/Gold/Engraved UI Overhaul** (`/opt/sro-mobile/tools/extract_v34_pc_ui_overhaul.py`): tiny Delta Patch **`pc_ui_overhaul_v34.zip`** (`347,037` B / `338.9 KB`, `29` visually-verified `ui/sro_ui/v34_*.png` textures, `packs.json` v11 keeping `v31` + `v32`, stamp `pc_ui_overhaul_v34.done`, `HTTP/2 200` `immutable`). Replaced all flat cool-navy code colors across `SilkroadTheme.cs`, `RuntimeUI.cs`, `RuntimeModals.cs`, `RuntimeSromPanels.cs`, `RuntimeSystemsModals.cs`, and `RuntimeSocialModals.cs` with warm Joymax espresso-bronze (`#14110D`/`#1C1711`/`#241D15`) + antique gold (`#C8A24A`/`#FFD770`), `ApplyPcTextCrisp` outlined text, `SpriteSwap` pressed states (gold/dark/red/close), and per-window plates (`login_card`, `char_sheet_bg`, `inv_gold_bar`, `alchemy_plate`, `skill_tree_bg`, `skill_slot`, `tooltip_frame`, `chat_frame`, `exp_bar_frame/fill`, `skill_wheel_slot`).

- **Run #35 (latest)**: **100% Authentic Raw `Media.pk2/resinfo/` vSRO UI, Full Animations, Exact Weapon Glow & 3D Stall Presentation** (`/opt/sro-mobile/tools/extract_v35_authentic_vsro.py`): fresh immutable delta patch **`authentic_vsro_v35.zip`** (`453,048` B / `442.4 KB`, `51` files, CRC PASS, `packs.json` v12 keeping base + `v31` + `v32` + `v34`, stamp `authentic_vsro_v35.done`, `HTTP/2 200` `immutable`).
  - **Fixed v0.1.34 Blacked-Out Action Wheel Icons**: Built hollow-center `v35_skill_wheel_socket.png` (`alpha = 0` interior), moved `Ring` behind `Icon` (`SetAsFirstSibling()` + `raycastTarget = false`), and prevented `RefreshHotbarVisuals` from blanking valid icons.
  - **Unified Authoritative Gold Sync**: Added `InvUpdateDto.hasGold` (`SroWsClient.cs`), `WorldManager.GetDisplayGold()` (cached + live `SelfGold`), wired across HUD, `CHARACTER & INVENTORY`, `CHARACTER PROFILE`, `Storage`, `NPC Shop`, `Stall`, plus a `0.5s` HUD Gold sync check in `RuntimeUI.Update()`.
  - **Raw Untouched Joymax vSRO 1.188 UI (`Image.color = Color.white`)**: Stitched `game_window` 9-slice frame, `com_bar02` title bar, `com_bg_tile_{b,c,d}`, `frame_tooltip`, `com_button`/`com_mid_button`/`com_red_button`/`com_windowclose`/`com_tab_{on,off}`, `alcm_window_reinforcement` / `alcm_button` / `alcm_slot_open` / `alcm_slot_closed`, `stl_slot_01/03/04`, stitched overhead `v35_stall_banner.png` + `stl_wnd_titleicon`, `pt_box/hp/mp/slot`, `gil_bar01`, `skl_wnd_box`, `mall_mallmark/item_wnd/button/silk_icon`, `ub_exp_bar/50`, `v35_chat_bg.png`. Visually verified via `/tmp/v35_ui_sheet.png` (replaced solid-black `com_bar01` with `com_bar02`, replaced harsh-black `qsl_hriz01_slot_tile` with carved `alcm_slot_open`).
  - **Exact `resinfo/itemtypenumber.txt` Weapon Glow**: Extracted missing `Data.pk2` `option_texture.ddj` + `option_texture15.ddj`; wired `+3/+4` pearl, `+5/+8` rose-magenta, `+6/+9` solar gold-amber, `+7/+10` cobalt-emerald (`option_texture20`), `+11+` radiant violet (`option_texture15`) in `VfxManager.cs` (both 3D world & `CharacterPreview3D`).
  - **Full `base.glb` Animations + `SIT / ACTIONS` Panel**: Verified all **41** `chinaman_warrior/base.glb` clips (`sit`, `sit_breath`, `sit_stand`, `pickup`, `idle_alt`, `wakeup`, `ready`, combos, etc.); added `BtnACT` (Row 2) + `SIT / EMOTES` menu bar button + `ToggleSit()`, `PlayEmote()` (closest `base.glb` pose fallback with status toast), Return Scroll `ready` channeling pose + circle VFX, Revive `wakeup` animation, and 18s `idle_alt` fidget.
  - **3D Stall Presentation & Authentic Stall Window**: Seated `sit_breath` pose + local movement lock while own stall is open (auto-`sit_stand` on close), 3D merchant rug/table/canopy prop textured with `Data.pk2` `euro_streetstall01.ddj` (`models/stall_mat_tex.png`), clickable pooled overhead `v35_stall_banner.png` signboards on `_staticHudRoot`, direct tap on 3D stall/signboard calls `_ws.SendStallEnter(ownerId)`, and raw `v35_stall_*` item rows with icons + tooltips (`GameCatalogs.ResolveItemIconPath`).

### `Media.pk2` Top-Level Inventory Notes (for Run #36+)
`interface: 7,785`, `minimap: 4,482`, `icon: 4,067`, `minimap_d: 2,120`, `icon64: 425`, `resinfo: 247`, `server_dep: 161`, `launcher_wpf: 55`, `launcher: 44`, `res_ui: 42`, `effect: 26`, `script: 20`, `config: 7`, `fonts: 6`, `launcher_europe: 4`.

- **Run #36 (latest)**: **Final 1:1 Authentic vSRO 1.188 UI Closure, `Music.pk2` BGM Crossfade, 10 Animated 3D COS Animals, SOX Drop Pillar & Live Video Bug Fixes** (`/opt/sro-mobile/tools/extract_v36_complete_vsro.py`): fresh immutable delta patch **`authentic_vsro_complete_v36.zip`** (`5,284,962` B / `5.04 MB`, `60` files, CRC PASS, `packs.json` v13 keeping base + `v31` + `v32_r2` + `v34` + `v35`, stamp `authentic_vsro_complete_v36.done`, `HTTP/2 200` `immutable`).
  - **Zero-Blur 1:1 Pre-Tiled Joymax UI & Outer/HUD Upgrades (`Image.color = Color.white`)**: Pre-tiled `com_bg_tile_{a,b,c}` at native 1:1 pixels (`v36_panel_tiled_dark/inner.png`, `v36_subbox_tiled.png`, razor-sharp `v36_win_frame.png`), text-free `interface/outer/` (`button`, `button_press`, `bigarrow_left/right`, `rotate_window`), metallic `ub_window_01` + warm amber/gold `ub_exp_bar_50` EXP bar, `tw_type1` Target Frame + rarity icons (`normal/champion/giant/elite/unique`), `hitcount` Critical/Block callout style, `com_notice_*` centered Notice Banner, auto-cropped `1024×768` **`v36_jangan_worldmap.jpg`**, and all **13** carved-stone `interface/equipment/` empty slot silhouettes (`CHAR` & `INV`). Dropped Vietnamese `logo.ddj` / `server_window.ddj` and Korean `tpt_window_zangan.ddj` after visual inspection of `/tmp/v36_mockup_check.png`.
  - **`Music.pk2` Title BGM & Gate Crossfade**: Extracted `maintheme_cut.ogg` (`814 KB`); `WorldManager.CrossfadeMusic` plays Silkroad Title BGM on Login/CharSelect/CreateChar, `jangan_town.ogg` inside `JanganTownWallRect`, and smoothly crossfades to `jangan_field.ogg` outside Jangan gates.
  - **10 Animated 3D COS Animals + `Media.pk2/icon/cos/` Icons**: Packed `c_horse1..3.glb`, `c_tiger.glb`, `p_rabbit.glb`, `p_cat.glb`, `p_goldpig.glb`, `p_myowon.glb`, `p_wolf_01.glb`, `p_wolf_02.glb` + 12 `cos_*.png` icons and mapped all keys in `WorldManager.ModelMap`. *(Additional Data.pk2-only un-converted meshes documented: `t_camel1.bms`, `t_cow1_01_part1.bms`, `p_bear01_part1.bms`, `p_fox01_part1.bms`, `euro_streetstall01.bms`, `cj_streetstall.bsr`; zero dedicated `chinaman` emote `.ban` files in `Data.pk2`.)*
  - **Overhead `[Guild]` Nameplates & SOX Drop Pillar**: `WorldEntity.GuildName` renders green `[GuildName]` prefix above player names; Seal/SOX/Rare ground drops trigger vertical golden `VfxManager.SpawnSoxDropPillar` + chime SFX + toast.
  - **3 Live Bug Fixes from `40007.mp4`**:
    1. **Stall Minimize (`-`) & `APPLY CHANGES`**: `-` and `X` hide the Stall modal while keeping `OwnStall`, seated `sit_breath` pose, 3D stall prop, and clickable overhead signboard active; tapping own character/stall/signboard or `STALL` icon reopens; `MODIFY` renamed to **`APPLY CHANGES`**.
    2. **Quests `AVAILABLE` & `DAILY` (Lv.80 root cause confirmed in `quest-defs.json`)**: Only `3` quests match Lv.80 (`chain_40/41/42_niya*`) and all `16` dailies cap at `Lv.<=79`; exported read-only `data/quests_catalog_all.json` (81 quests / 16 dailies) so players see live acceptable quests at top plus the full catalog with `[Lv.X-Y]` badges.
    3. **Party Matching `REGISTER`**: Server `sistem_parti.js:827` rejects solo players (`ERR_PARTY_NOT_MEMBER`); tapping `REGISTER` solo now auto-creates a party first, then automatically sends `party.match register` + `sub` refresh once `ActiveParty` arrives!

- **Run #36B (latest)**: **True PC vSRO Login/Lobby, Zero-Blur Compact Semi-Transparent UI, Visible Equipment Silhouettes, Genuine `v36b` Jangan BGM & Real `Data.pk2` 3D Stall/Cow/Camel GLBs** (`/opt/sro-mobile/tools/extract_v36b_fix.py`): fresh immutable delta patch **`authentic_vsro_fix_v36b.zip`** (`2,457,422` B / `2.34 MB`, `6` files, CRC PASS, `packs.json` v14 keeping base + `v31` + `v32_r2` + `v34` + `v35` + `v36`, stamp `authentic_vsro_fix_v36b.done`, `HTTP/2 200` `immutable`).
  - **Root causes fixed from `40160.mp4`**:
    1. **Blurry panels**: `SilkroadTheme.cs` was still loading `v34/v35` `win_frame`, `panel_inner`, `subbox`, and **`v35_slot_empty.png` (`48×48`!)** and stretching `OrnateSlotSprite` across entire modal boxes! Completely removed all 8 blurry tile references from `SilkroadTheme.cs` and wired ONLY crisp `512×512` 1:1 pre-tiled `v36` sprites (`OrnatePanelSprite = v36_win_frame` at `alpha=0.92`, `OrnateSlotSprite = v36_subbox_tiled` at `alpha=0.88`, `PanelTiledInner/Dark` on `SkillTreeBg`/`TooltipBg`/`InputBox`).
    2. **Missing empty equipment silhouettes**: Expanded empty-slot silhouette `Image` across `(0.08..0.92)` at `Color(1,1,1,0.88f)`, hid overlapping text labels when loaded, and mapped `AVDR`/`AVHT`/`AVAT` to `slot_dress` (`EqDressSil`) on both `CHARACTER PROFILE` and `CHARACTER & INVENTORY`.
    3. **Wrong Jangan Town BGM**: `Music.pk2` MD5 matched existing files (`jangan_town.ogg` `64.0s`, `jangan_field.ogg` `61.4s`), but `LoadZoneMusicAsync` checked `ZoneKind == "safe"` (server uses non-`"safe"` for `jangan_province`), playing the field track inside town! Extracted collision-free `music/v36b_jangan_town.ogg` (`470,512B`) & `music/v36b_jangan_field.ogg` (`475,571B`) and switched `LoadZoneMusicAsync` to check `JanganTownWallRect.Contains(...)` directly on spawn and wall crossing.
    4. **Empty dirt Login scene**: `LobbyPlazaAnchor` (`9649, 1645`) orbited 360° behind walls/dirt! Re-anchored to `(9650.9, -4.85, 1550.0)` with a gentle ±12° cinematic pan facing the iconic Jangan Dragon Gate (`wall_cj_jang_gate_dragon` at `9651, 1567.7`), added embossed golden `ui/sro_ui/v36b_elsaidy_title.png` (`768×180`), compact semi-transparent Login & CharSelect cards, and real `interface/outer/` blue-gold Joymax buttons (`v36_outer_btn` / `_press`).
    5. **Primitive cube Stall + missing Cow/Camel GLBs**: Wrote pure-Python `JMXVBMS 0110` → binary glTF 2.0 `.glb` converter with embedded PNG textures (`stall_real.glb` `96,680B` / `619` tris, `t_cow1.glb` `968,800B` / `1,578` tris, `t_camel1.glb` `487,972B` / `1,312` tris); replaced the 4-stick Unity cube stall with `models/stall_real.glb` (`scale=0.21f`) and registered `t_cow1` (`0.065f`) + `t_camel1` (`0.088f`) in `WorldManager.ModelMap`.

- **Run #37 (latest)**: **Complete 11-Screen PC vSRO Compact Design Rebuild & Zero Dirt-Pit Preload** (pure C# — zero CDN pack, `packs.json` v14, or server changes):
  - **Zero Dirt-Pit Preload (`JanganWorldLoader.cs` + `RuntimeUI.cs`)**: Added `PreloadPriorityStaticsAsync(pos, 120f)` before setting `CenterChunkReady = true` (prioritizes `dragon`/`gate`/`plaza`/`floor`/`road`/`wall`/`bld_cj_jang`, loads up to `64` unique prototypes in batches of `4`, bounded by a `5.5s` stopwatch, raises `burstSpawned` cap from `48` → `220`); raised Loading Screen safety cap to `6.0s` and gated `HandleCenterChunkReady()` on `SelfHeroReady` so Frame 1 of Login, CharSelect, and Jangan Town always shows the complete plaza & Dragon Gate.
  - **Compact Login, CharSelect & Clean PC HUD (`RuntimeUI.cs`)**: Login card shrunk to `30%×42%` (`0.35..0.65, 0.14..0.56`) with slim Joymax buttons; CharSelect `[DELETE | START | CREATE]` anchored compact bottom-right (`0.625..0.970, 0.048..0.118`); Top-Right HUD streamlined to ONE 5-icon PC bar (`CHAR, BAG, SKILL, MALL, MENU`) + ONE tiny 3-icon row (`AUTO, ACT, CFG`); Chat compact `33%×18%` (`0.194..0.524, 0.026..0.206`); EXP bar razor-thin (`0..0.020f`); `CreateOrnateHeader` compact PC `13pt`.
  - **True Vertical PC Silkroad Alchemy + Side-by-Side `4×8` Bag (`RuntimeSystemsModals.cs` + `RuntimeModals.cs`)**: Deleted text-row list & `"SET"` buttons; rebuilt vertical floating `ALCHEMY` (`34%×74%`, `0.18..0.52, 0.13..0.87`) with `REINFORCE | ATTRIBUTE` tabs, authentic plate with 3 square icon slots (`TARGET +X`, `ELIXIR/STONE xN`, `POWDER xN`), `0.85s` animated golden `"Reinforcing..."` progress bar, slim `FUSE` / `CLEAR`, and auto-opening right-side `4×8` `INVENTORY` (`36%×74%`, `0.61..0.97, 0.13..0.87`, Gold bar + client-side `Sort` toggle). Tapping gear/elixir/stone/powder in `BAG` drops it straight into Alchemy when Alchemy is open!
  - **Separate Side-by-Side `CHARACTER` (`40%×74%`) + Zero Naked Preview Flash (`RuntimeSromPanels.cs` + `CharacterPreview3D.cs`)**: `CHARACTER` anchored left (`0.03..0.43, 0.13..0.87`) with 6 left + 6 right carved-stone slots, 3 avatar slots below hero, compact full-width stats strip + slim `+PTS`/`BAG` buttons, and `IsOutfitReady` / `OnOutfitReadyChanged` hiding `_char3dRaw` until `ApplyEquipmentAsync` completes. `CloseOtherModals` supports `CHAR + BAG` and `ALCHEMY + BAG` side-by-side.
  - **Auto-Sized Compact Item Details Tooltip (`RuntimeSystemsModals.cs`)**: Width `32%` (`0.34..0.66`), dynamic vertical height `Clamp(0.235 + wrappedLines * 0.027, 0.29, 0.68)` with pixel-proportional header/icon/action bands — zero empty black void at bottom.
  - **Compact PC Floating Sizes for ALL Remaining Modals**: `MENU` `46%×62%` (subtle borderless-gold Joymax tiles, no thick yellow boxes), `SETTINGS` `46%×52%`, `SKILLS` `66%×74%`, `F10 MALL` `66%×74%`, `NPC` `58%×68%`, `MACRO` `62%×72%`, `MAP` `62%×72%`, `STORAGE` `62%×70%`, `PETS` `54%×66%`, `UNIQUES` `54%×66%`, `GUILD` `62%×72%`, `PARTY` `58%×68%`, `TRADE` `62%×70%`, `STALL` `62%×72%`, `QUESTS` `62%×72%`.

- **Run #38 (latest)**: **Complete 5-PK2 Master Index, Real Ping Fix, Modular Hooks, `MODULE_MAP.md` & Exact 1:1 JOB SRO Mobile UI** (`/opt/sro-mobile/tools/dump_all_pk2_master.py`, `/opt/sro-mobile/tools/build_v38_master_ui.py`):
  - **Complete 5-PK2 Master Index (`/opt/sro-mobile/extracted_pk2/pk2_master_index.json`, `6.06 MB`, `86,657` files, `0` failures in `88.9s`)**: `Media.pk2` (`19,499` files / `668.7 MB` — extracted `7,785` `interface/` DDJ→PNG + `247` `resinfo/`), `Particles.pk2` (`3,292` files / `76.4 MB` — extracted all `3,292`, `868` DDJ→PNG), `Data.pk2` (`49,467` files / `2,027.6 MB` — indexed), `Map.pk2` (`14,354` files / `883.0 MB` — indexed), `Music.pk2` (`45` files / `57.3 MB` — extracted all `45`).
  - **Delta Pack `vsro_master_ui_v38.zip`**: `37` files, `412,850` bytes (`403.2 KB`), CRC PASS, `packs.json` **`version: 15`** (base + `v31..v36b` + `v38`), stamp `vsro_master_ui_v38.done`, Cloudflare `HTTP/2 200 immutable`.
  - **Real-Time Ping RTT Fix (`SroWsClient.cs`)**: Outgoing ping timestamped with `Stopwatch.GetTimestamp()`; RTT measured immediately inside `_ws.OnMessage` with `volatile int LatestPingMs` + EMA smoothing (`0.65 / 0.35`), eliminating Unity `Update()` frame delay.
  - **Modular Hooks & `MODULE_MAP.md`**: Added `RightOverlayAnchor`, `ActionBarHookRoot`/`RegisterActionBarHook`, `RegisterInventoryActionHook`, `RegisterInventoryTooltipAction`, and documented every module/file/PK2 asset/hook/LOCKED status in **`MODULE_MAP.md`**.
  - **Exact 1:1 JOB SRO Mobile UI**: Boxless bottom-left status line (`EXP %   FPS   ▂▄▆ XXms`, removed top Ping pill & bottom EXP bar), borderless translucent chat + circular chat bubble (`[Notice]` gold, `[World]` magenta, inline `[SOS]` red), top-center gold announcement strip + Transport/Mount bar, vivid circular skill cluster (`v38_circle_ring*`, 2×4 skills w/ `6.5` decimal CDs, 4 potion/pill/pick circles, 4 `F1–F4` circles, crossed-swords Basic Attack, Imbue + Zerk, draggable 5-slot Quick-Buff bar), minimap + 5 far-right edge circular Joymax icons + 3 square utility icons + `"CH 1 · Classic"` pill, Pet portrait + 2×6 multi-row buff bar + left-edge Party HUD, split `56%×88%` `"Inventory"` (`Page 1-3`, `4×8` silver grid, `Auto Stack`, Gold bar | 3D Hero zero naked flash, 6L+6R, Avatar toggle, `← ○ →`), translucent navy-glass Tooltip (`[Equip/Use]` `[Alchemy]` `[Sell]`), authentic parchment `"ALCHEMY"` (`78%×66%`, `v38_alcm_window`, wheel + 4 stone sockets + `Fuse` | `8×5` `BAG` grid), and clean edge-to-edge `"World Map"` (`76%×84%`, purple Unique countdown pins, `[Mini] [Town map] [World] [Center]`).

### Next Roadmap (Run #39+)
1. **Unique Bosses UI**: Spawn/kill announcements, boss tracker tab on Map/Menu, crown nameplate badge & drop banner for Tiger Girl / Uruchi / Isyutaru / Lord Yarkan / Demon Shaitan.
2. **Job System (Trader / Hunter / Thief)**: Job suit visual switching via `CharacterVisualComposer`, caravan/NPC trade UI, wanted star/rank HUD badges.
3. **Alchemy +1..+12 Weapon/Armor Glow**: Socketed/additive particle & emissive shader glow tiers matched to item `optLevel` (using lightweight particle/unlit materials — never `Standard`!).
4. **Arabic RTL UI Support**: Full Arabic localization toggle + proper Arabic shaping/BiDi helper (no Unity built-in RTL) with Cairo/Noto font fallback.
5. **Donwhang, Hotan & Samarkand ZIP Packs**: Expand `JanganWorldLoader` into a multi-zone loader consuming `donwhang_v1.zip`, `hotan_v1.zip`, and `samarkand_v1.zip` over the same Cloudflare CDN pipeline.
