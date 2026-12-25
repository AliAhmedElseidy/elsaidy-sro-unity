# Elsaidy Silkroad Mobile — Unity 3D Client

Android Unity 3D client targeting **Unity 2022.3.62f3 LTS** (`IL2CPP`, `ARM64`, API 24+) connecting to the live server at `https://hag.elsaidy.org` (`wss://hag.elsaidy.org/ws`, `proto: 10`).

> **New developers:** start with **[HANDOFF.md](HANDOFF.md)** for the complete architecture map, VPS/backend details, critical do-not-break guardrails, keystore setup, and operational runbooks.

## Progress Checklist
- [x] **Phase 1 — Bootable Online MVP**
  - Headless GitHub Actions build (`RageAgainstThePixel/unity-setup@v3` + `activate-unity-license@v3` Personal license)
  - IL2CPP ARM64 APK with lightweight always-included shaders (`UI/Default`, `Sprites/Default`, `Unlit/Color`, `Unlit/Texture`, `Mobile/Diffuse`)
  - Live REST auth (`register`, `login`, `session`, `characters`, `enter`) & WebSocket `{t, d, q}` framing
  - Touch controls (floating left joystick, drag orbit, pinch zoom, tap target) + dark-slate/antique-gold (`#b89858`) runtime uGUI
- [x] **Phase 2 — Authentic Jangan 3D World + Local Disk Cache**
  - Compact `ScrollRect`-wrapped Login card for 19.5:9 / 20:9 landscape phones
  - Persistent local downloader/cache (`Application.persistentDataPath/sro_cache/`) with `.gz` decompression, retries, and deduplication
  - Exact `MMHF` v1 `heights.bin` parser + `splat/jangan_province.bin` chunked terrain meshes using real `ground/tiles/*.png` palette sampling on `Mobile/Diffuse`
  - Spatial-bucket `statics.json` distance streaming (~110m load / ~150m unload) with prototype caching via glTFast
  - Real `.glb` player characters (`assets/characters/<style>/base.glb`), Jangan monsters (via `modelmap.json`), and NPCs with `com.unity.cloud.ktx` + custom `AndroidSafeMaterialGenerator`
  - Loading progress overlay & fallback ground plane while terrain streams in
- [x] **Phase 3 — Visual Polish + Core Mobile MMORPG Systems**
  - 360° bright lighting: opposite-azimuth soft fill `Directional Light` + `AmbientMode.Trilight`
  - Cached real Silkroad icons (`assets/icons/*.png`, `ui/cursors/pick.png`) & Jangan `.ogg` music with mute toggle
  - Equipped weapon `.glb` attachment on player right hand bone (`Bip01 R HandMid` / `Bip01 R Hand`)
  - Floating combat damage numbers, world-space entity nameplates/HP bars, and bottom full-width EXP bar
  - Gold-rimmed circular radar minimap with live red/green/blue dots + `INV`/`CHAR`/`AUTO`/`SFX` buttons
  - Slim 3-line chat log + expandable Chat drawer (`World`/`Whisper`/`System`)
  - Inventory & Character modal (`INV`/`CHAR`) with stats, 15 equipment slots, and 32-slot bag grid (tap to use/equip)
  - `AUTO` hunt toggle (auto-target, approach, attack, loot, HP potion `< 55%`)
- [x] **Showcase Build (Run #13)**
  - Authentic Silkroad Jangan lobby artwork (`ground/baked/jangan/s_3_2.jpg`) with subtle Ken Burns pan + dark vignette, lobby music (`music/jangan_town.ogg`), header badge, version tag, and `CLEAR CACHE` button
  - Full Character Creation (`POST /api/v1/characters`) & Deletion (`DELETE /api/v1/characters/:id`) UI matching `charcreate.js` (race, gender, 16 styles with cached portrait preview, armor class, race weapons)
  - First-launch local patcher (`jangan_pack_v1.done` stamp) caching Jangan core + ~81 town/gate/dragon `.glb`s (`~250m` around `9650,1520`) + core NPCs/mobs/music/icons for 0 MB repeat launches
  - HUD polish: circular gold-bordered Character Portrait on Top-Left frame, clean NPC target bar (no red HP bar / no `Lv.0`), bright active `AUTO` glow, and official `ui/underbar/` icons
- [x] **Master Polish & Gameplay Build (Run #14)**
  - Complete Silkroad Mobile / JOB SRO HUD redesign (pure normalized anchors, zero LayoutGroups/Masks): portrait + 5 Zerk orbs + buff row, `TALK / OPEN` NPC target button, `N/E/S/W` compass minimap, `SKL`/`INV`/`CHAR`/`F10` stack, `AUTO`/`SLEEP`/`SFX` toggles, double-ring joystick, 4-line color-coded chat, `F1–F4` × 8 persistent skill hotbar with cooldowns, HP/MP potion counts, `LOOT`/`TGT`/`ZERK`/`ATK`
  - Live 3D rotating Character + Weapon preview (`RenderTexture` → `RawImage`) in Create Character (`CharacterPreview3D.cs`)
  - Working Skills & Masteries modal (`SKL`), F10 Item Mall (`F10`), and NPC Shop/Teleport/Dialog modal (`npcshops.json` / `teleporters.json` / `mall.buy` / `mastery.raise` / `skill.learn` / `skill.cast`)
  - Terrain chunk texture flash fix (neutral olive/earth base initialization)
- [x] **Performance Overhaul, ZIP Resource Packs & SROM Arabia UX Master Pass (Run #15)**
  - Versioned ZIP packs hosted on `/assets/packs/` (`jangan_core_v1.zip`, `jangan_full_v1.zip`, `packs.json`) with Nginx `immutable` cache headers for Cloudflare CDN (`no-cache, must-revalidate` on `packs.json`)
  - Streaming disk-to-disk ZIP pack downloader (`DownloadHandlerFile`) + background `Task.Run` extraction (`System.IO.Compression`, zip-slip guarded, preserved in `Assets/link.xml`) + `Settings -> Download Packs`
  - 3-Canvas UI split (`StaticHudCanvas`, `DynamicHudCanvas` with zero `GraphicRaycaster`, `ModalCanvas`), `raycastTarget = false` on all non-interactive elements, `0.18s` throttled dynamic updates & change-checked string caching
  - Time-sliced `.glb` decoding/instantiation (max 2 models/frame) + `"ENTERING JANGAN..."` fade overlay (up to `2.5s` or until center terrain chunk splat texture applies)
  - Right-side Hamburger Menu Drawer (`≡`: `GROWTH` / `WORLD & AUTO` / `SYSTEM`)
  - Clickable Top-Left Portrait -> 3D `CHAR` modal (reusing `CharacterPreview3D`) + live `STR`/`INT` stat point allocation (`stats.allocate` / `stats.update`)
  - Auto-Hunt & Auto-Potion Config modal (`COMBAT` / `RECOVERY` tabs, persisted in `PlayerPrefs`), Camera Mode toggle (`2D / 3D / 3D+`), 2-Column Interactive Jangan Zone Map + Auto-Walk (`MONSTERS` / `NPCs` / `WORLD`), Settings modal (`AUDIO` / `GRAPHICS` / `PACKS` / `ACCOUNT`), and procedural flat 3D Target Selection Ring mesh (`Unlit/Color`, red/green)
- [x] **Authentic Ornate Silkroad UI Overhaul & Real Parchment Maps (Run #16)**
  - Converted north-up authentic vSRO maps into Unity-compatible JPGs under `/assets/map_unity/` (`world_parchment.jpg`, `jangan_town.jpg`, `jangan_minimap.jpg`, `jangan_province.jpg`, `donwhang.jpg`, `hotan.jpg`, `samarkand.jpg`, `jangan_parchment.jpg`) and rebuilt `jangan_core_v2.zip` (`packs.json` v2) including `ui/equip/`, `ui/underbar/`, `ui/cursors/`, `ui/markers/`, and `map/ui/`
  - New procedural ornate UI theme engine (`Assets/Scripts/UI/SilkroadTheme.cs`): 9-sliced obsidian/antique-gold bevel panels with corner diamonds, bronze-gold metallic headers, gold/dark/red bevel buttons, tab sprites, glossy vertical HP/MP/EXP bars, high-res 256×256 metallic circle medallions, recessed slots, glowing crystal Zerk orbs, borderless fading chat gradient, directional player chevron, and spotlight backdrop
  - Floating Top-Left Character Medallion (zero boxy rectangle!) with arcing crystal Zerk orbs, glossy crimson HP / sapphire MP bars, shadowed HUD typography, and sleek `3D+` camera pill
  - Real-time circular scrolling Jangan radar minimap (zero `Mask` component!) with `N/E/S/W` ornate compass bezel, rotating player arrow, and crisp aspect-locked circular dots; clean `≡`/`F10`/`INV`/`SKL` strip and `AUTO`/`⚙`/`SLP`/`SFX` row
  - Real vSRO empty equipment slot silhouettes (`ui/equip/slot_*.png`) in both `INV` and `3D CHAR` Profile, spotlight background behind live 3D rotating character, and exact square/3:1 parchment Silkroad Map with circular clickable pins for Auto-Walk
- [x] **3D Avatar/Armor Composition & Map/Skill Fixes (Run #17)**
  - New `CharacterVisualComposer.cs` retargeting equipped Silkroad Avatar & Armor `SkinnedMeshRenderer`s onto the animated `Bip01` skeleton of `base.glb` (hiding covered base body parts while preserving face) + attaching weapons (`Bip01 R HandMid`) & shields (`Bip01 L Hand`), wired in both `WorldManager.cs` and `CharacterPreview3D.cs` (`ShowEquipped`)
  - Upgraded `GameCatalogs.cs` with tier-stripping `ResolveWeaponGlb`, `ResolveGearGlb` (avatars + heavy/light/clothes/robe sets), and gender-aware `ResolveItemIconPath`
  - Fixed giant yellow player arrow on full-screen Jangan Zone Map (`24×24` fixed `RectTransform` without `AspectRatioFitter` stretching)
  - Guarded `WorldManager.CastSkillGroup()` with `HasLearnedSkillGroup()` so unlearned skills show `"Learn this skill first in SKL"` instead of `Server: ERR_UNKNOWN_SKILL`
  - Upgraded DB character `"Elsaidy"` to **Lv.80** (`STR 260`, `INT 140`, `50` stat pts, `500k` SP, `50M` Gold, `50,000` Silk / `5M` Jade, Bicheon/Cold/Lightning/Fire Lv.80, 51 skills, `sword08_c +7`, `shield08_c +5`, `heavy08_*_c +5`, full Admiral Avatar set + Devil/Angel Wing dresses in bag, 500× HP & MP pots)

- [x] **In-App Auto-Update, Signing, Auto-Release & Handoff (Run #18)**
- [x] **Original vSRO 1.188 Combat SFX, 41 Animations, Elemental Skill VFX, Weapon +7 Glow & Sky/Fog (Run #20)**
  - Rebuilt `jangan_core_v3.zip` (`61.90 MB`, `1,863` files, `packs.json` v3, `jangan_core_v3.done` stamp) adding 97 authentic vSRO assets: 57 combat/skill/buff/UI `.ogg` SFX, 7 `fx/trails/*.png`, 6 `fx/flipbooks/*.png`, 3 `fx/itemoption/*.png`, 22 `fx/textures/*.png`, and `sky/{cloud1,lens1}.png`
  - Added lightweight 1-pass shaders `"Mobile/Particles/Additive"` and `"Mobile/Particles/Alpha Blended"` to `BuildScript.cs` (8 total; actively excludes `Standard`, `Legacy Shaders/Diffuse`, and `Particles/Standard Surface`) and preserved `UnityEngine.ParticleSystemModule` in `Assets/link.xml`
  - New `SfxManager.cs` (pooled 6-voice `AudioSource` manager with clip cache, strictly respecting `SfxEnabled` / `elsaidy_sfx_on`) wired to swings, hits, crits (`batcrihit.ogg`), blocks, Bicheon/Fire/Lightning/Cold casts & impacts, buffs/Zerk, level-up, potions, loot pickup, and UI tap
  - New `VfxManager.cs` + `CharacterVisualComposer.cs` weapon alchemy glow (`+5` cyan, `+7` fiery gold/orange, `+9+` violet/crimson using `fx/itemoption/option_texture*.png`) & slash `TrailRenderer` (`fx/trails/mirage_texture_normal.png`) visible in BOTH the 3D world and 3D Character Profile, elemental skill bursts (Bicheon/Fire/Lightning/Cold), hit sparks, level-up/buff aura rings, and continuous Berserk flame aura
  - Full 41-animation combat cycling in `WorldManager.cs` (`attack01..04` + `_spear`/`_bow`/`_unarmed`, `skill_smash`/`skill_chain`, `ready` combat stance, `hit`/`block`, `pickup`, `die`)
  - Procedural Silkroad Sky Dome (zenith-to-horizon gradient + drifting `sky/cloud1.png` + golden sun halo `sky/lens1.png`) + warm sunlit linear horizon fog (`fogStartDistance = 65f`, `fogEndDistance = 175f`)
- [x] **Run #22 — Final Master Polish: CI libxml2 Fix, 4 Live Bug Fixes, Full Jangan Pack v2 & Authentic Media.pk2 Artwork**
  - Added `Ensure Unity Linux runtime libs (libxml2)` safety step before `Build Android APK` in `.github/workflows/build-unity-apk.yml`
  - Fixed **Sword Grip Orientation** (`CharacterVisualComposer.cs` aligns `+Z` weapon blade forward along `Bip01 R HandMid +Y`; `VfxManager.cs` anchors `+7` golden flame aura, blade ribbon, and slash trail directly to Joymax `ai_start` → `ai_end` nodes)
  - Fixed **Real Silk Balance** (`SroWsClient.cs` handles `exch.wallet` (`jadeUnits`), `WorldManager.cs` derives `SelfSilk = SelfJadeUnits / 10000`, showing real `50,000` Silk in `CHAR` and `F10` without modifying Node.js)
  - Upgraded **Terrain Sharpness** (`JanganWorldLoader.cs`: `512×512` chunk textures, `64×64` tile patterns, mipmaps ON, `FilterMode.Bilinear`, `anisoLevel = 4`)
  - Added pure-C# **`ArabicFixer.cs`** (Unicode Presentation Forms-B contextual shaping, Lam-Alef ligatures, RTL reordering for mixed Arabic/English) wired into `RuntimeUI.cs` chat
  - Extracted authentic vSRO 1.188 paintings from `Media.pk2` via `/opt/sro-mobile/tools/extract_v22_artwork.py` (`login_bg.jpg`, `charselect_bg.jpg`, `loading_jangan.jpg`, `1280×720`) and wired them into Login / CharSelect / Entering Jangan loading screens
  - Built unified **`jangan_full_v2.zip`** (`291.26 MB`, `2,678` files, `packs.json` v4, `jangan_full_v2.done` stamp) and raised Medium/High static draw distances to `120m` / `165m`
- [x] **Run #23 — Authentic PK2 Overhaul, Weapon/Glow/Zerk/NPC Fixes, Blended Terrain & Gate-Aware Auto-Walk**
  - Cross-linked PK2 extractor `/opt/sro-mobile/tools/extract_v23_pk2_assets.py` exporting 37 `Media.pk2` UI PNGs (`ui/sro_ui/*`), watermark-free `1280×720` `login_bg.jpg` (crimson scroll warrior, zero Vietnamese text), `loading_jangan.jpg` (edge-to-edge Jangan Palace, zero black bars/text), `charselect_bg.jpg`, 102/102 `Map.pk2` `tile2d` ground textures (`terrain_tiles/*.jpg` + `tiles_manifest.json`), and 9 radial edge-masked VFX sprites (`fx/particles_v23/*`, `alpha = 0` at all 4 borders)
  - Built unified **`jangan_full_v3.zip`** (`348.98 MB`, `2,827` files, `packs.json` v5, `jangan_full_v3.done` stamp), verified `HTTP/2 200` + `immutable` on Cloudflare CDN
  - Fixed **180° backward sword flip** (`CharacterVisualComposer.cs`) for world + `CharacterPreview3D`; fixed **+7 blade glow square boxes** (`VfxManager.cs`: edge-masked `flame_wisp_soft.png` & `soft_glow_radial.png`, `SimulationSpace.Local`, compact `0.14–0.28` wisps hugging `ai_start -> ai_end`, plus Berserk flame aura)
  - Fixed **Zerk 5/5 orb desync** (`WorldManager.cs`, `RuntimeUI.cs`: clamped `0..5`, reset on zone exit, ZERK button shows `0/5` until ready) and **Storage Keeper Jinsan `ERR_NOT_FOUND`** (`WorldManager.SelectTarget` no longer sends `target.set` for NPCs/drops)
  - Upgraded **Jangan ground terrain** (`JanganWorldLoader.cs`: authentic 128×128 `Map.pk2` tiles + smooth 4-neighbor bilinear splat blending with crisp Jangan marble courtyards)
  - Authentic **`Media.pk2` UI & 3D Preview Polish** (`SilkroadTheme.cs`, `RuntimeUI.cs`, `RuntimeModals.cs`, `RuntimeSromPanels.cs`, `CharacterPreview3D.cs`): cohesive `pmi_window` top-left unit frame, `tw_type1` target bar, sleek `target_ring_soft.png` decal, clamped mob nameplates away from minimap, `CAM` moved beside minimap, micro-labels (`MENU`/`MALL`/`BAG`/`SKL`/`CAM`/`AUTO`/`CFG`/`SLP`/`SFX`), ~85% compact bottom-right skill cluster, `[LEARNED Lv.X]` badge in SKL, lower-center classic Login box (`ELSAIDY • ONLINE`), full-bleed `loading_jangan.jpg` outside `SafeArea`, live drag-to-rotate 3D preview on **Select Character** and **Create Character** (facing camera, dressed immediately in Heavy/Light/Clothes + Weapon, human-readable names)
  - Labeled **Jangan Map** landmarks (`Jangan Town`, `South/North/West/East Gate`, `Mangyang Field`, `Tiger Mtn Path`, `River / Ferry`) + **gate-aware Auto-Walk** routing through the nearest Jangan town gate when crossing city walls
- [x] **Run #24 — Pixel-Perfect vSRO HUD, Single Zerk Orb, Touch-Scroll "S" Skills Window, Shield Fix & Combat Anim Lock**
  - Fixed `pmi_jahwan_burn.png` multi-frame sprite sheet artifact by creating crisp single crystal orb `ui/sro_ui/pmi_jahwan_orb_single.png` + `pmi_jahwan_glow_single.png`, and exported full **437-group** `data/skills_ui_catalog.json` (`77.2 KB`) into **`jangan_full_v4.zip`** (`349.00 MB`, `2,830` files, `packs.json` v6, `jangan_full_v4.done`)
  - Pixel-perfect **vSRO HUD** (`RuntimeUI.cs`, `SilkroadTheme.cs`): aspect-locked `pmi_window` (`220:76`) with Name/Lv inside header, HP/MP strictly inside recessed slots, 5 curved Zerk orbs wrapping portrait ring arc, Gold balance below, Buffs to the right; aspect-locked `tw_type1` (`200:72`) Target Window with mob gem icon, HP/Max & `Lv.X  General`; stacked `Jangan / X:Y` minimap with `+`/`-` zoom rim buttons & 2 horizontal action rows (`CHAR`/`BAG`/`SKL`/`MALL`/`MENU` + `CAM`/`AUTO`/`CFG`/`TGT`/`SFX`); **2-ring curved arc 8-skill wheel** around crimson/gold Attack button with `F1–F4` edge tabs & `ZERK` above Attack; HP/MP/PICK quick strip beside bottom-center chat; `FPS | EXP` strip above slim green EXP bar
  - Redesigned **Authentic vSRO "S" Skills Window** (`RuntimeModals.cs`): left column of 7 masteries with real `icons/sro_mastery_*.png` icons, total mastery cap, SP balance, and `[LEVEL UP MASTERY]`; right panel with horizontal **Skill Series rows**, learned level badges (`Lv.X` via `WorldManager.GetLearnedSkillLevel`), inline `[+]` learn/upgrade buttons, **custom finger touch-drag vertical scrolling with inertia** (`SkillScrollDragHandler`, zero `ScrollRect`/`Mask`), and bottom Inspect & Slot 1–8 Assign bar
  - Fixed **Shield 180° flip** (`CharacterVisualComposer.cs`), added **combat animation lock** (`CombatAnimLock`: `0.62s` attacks, `0.85s` skills, `glavie` support) + monster `damage01`/`damage02` hit reactions (`WorldManager.cs`), cached per-character equipped loadouts in `PlayerPrefs` for **dressed 3D Select Character** (`CharacterPreview3D.cs`), plus `0.85s` floating damage pops (`!` crits / green heals), `2.5s` ornate **Zone/Gate Entry Banner**, and pulsing purple-crimson **Berserk screen edge-glow vignette**
- [x] **Run #25 — Live v0.1.24 Video Bugfix Pass**
  - **Skills Modal Tap-to-Select & Assign** (`RuntimeModals.cs`): removed the full-screen `DragSurface` raycast blocker; added non-blocking `SkillScrollDragHandler` (`IBeginDrag`/`IDrag`/`IEndDrag`/`IPointerClick`, `< 14px` tap threshold) on viewport + every skill tile + `[+]` button, gold border selection highlight, confirmation toast (`"Assigned <Skill> to F1 Slot 1"`), and authentic English `SeriesEnglishTitles` replacing romanized Korean codes (`fire_ganggi`, `cold_gigongta`, `sword_geomgi`, etc.)
  - **Pixel-Perfect `pmi_window` Portrait, Zerk Orbs & Nameplate Clamp** (`RuntimeUI.cs`): CPU circular alpha mask (`ApplyCircularPortraitAsync`, zero Unity `Mask`), PNG-measured exact coordinates for portrait hole (`0.068..0.286, 0.276..0.908`), HP/MP slots (`0.364..0.918`), and 5 curved Zerk orb sockets; clamped mob nameplates away from BOTH top-left `pmi_window` (`nx < 0.34 && ny > 0.72`) and top-right minimap (`nx > 0.75 && ny > 0.48`)
  - **Real Top-Right Row 1 Icons** (`RuntimeUI.cs`): replaced `C/B/S/M/≡` letters with `ub_new_character.png`, `ub_new_inventory.png`, `ub_new_skill.png`, `ub_new_mall.png`, and `ui/sro_ui/ub_menu_button.png` + `CHAR`/`BAG`/`SKL`/`MALL`/`MENU` micro-labels
  - **Fixed Naked Create & Select Character 3D** (`CharacterPreview3D.cs`, `GameCatalogs.cs`): root cause was `_ha`/`_ba`/`_la`/`_fa` vs `ResolveGearGlb` expecting `_head`/`_chest`/`_pants`/`_boots`; fixed both sides so all 6 starter armor pieces + weapon render immediately on both Create & Select Character (never naked!)
  - **Auto-Clear Distant NPC & Stairs Camera Clamp** (`WorldManager.cs`): auto-clears active NPC target > `18m` away (hiding `TALK / OPEN` + top target bar) and clamps camera `Y >= groundAtCam + 1.35f` on Jangan stairs
- [x] **Run #26 — Live v0.1.25 Fixes: Skills Tap/Drag/Auto-Fill, Portrait Anchor, ZERK Spacing, Unified Buff/Hotbar Icons & Walkable Stairs**
  - **Skills Modal (`S`)** (`RuntimeModals.cs`): disabled `raycastTarget` on decorative tile children, fired `OnTap` reliably in `OnPointerUp` (`< 15px` threshold), added draggable title bar (`ModalWindowDragHandler`), `▲`/`▼` backup scroll buttons, and `AutoPopulateHotbarIfEmpty()` filling F1 slots 1–8 with top learned combat skills & active buffs
  - **Top-Left Portrait Fix** (`RuntimeUI.cs`): removed buggy `AspectRatioFitter` on `Portrait` inside `pmi_window` (which overrode anchors to `(0.5, 0.5)` and shifted Elsaidy right behind HP/MP bars); now exact `48×48` locked inside left black ring `(0.068..0.286, 0.276..0.908)`
  - **ZERK vs Slot 4 Separation** (`RuntimeUI.cs`): tightened Slot 4/8 arc positions and shifted `BtnZERK_Zone` cleanly to `(0.934..0.988, 0.276..0.372)` with crisp spacing around Slot 4, Slot 8, Attack, and ZERK
  - **Unified Skill/Buff Icon Lookup & Live Active Buff Bar** (`RuntimeModals.cs`, `RuntimeUI.cs`, `WorldManager.cs`): built `_skillIconLookup`/`_skillNameLookup` from all **437** groups in `data/skills_ui_catalog.json` (by full ID, group ID, and rank-stripped base); eliminated empty black buff boxes & missing F1–F4 icons; added interactive `BuffRow` on `_staticHudRoot` with live countdown timers (`14m`, `58s`, `9s`), final-10s pulse, auto-expiry, tap tooltip (`"<Name> • MM:SS remaining"`), and `Xs` skill wheel cooldowns
  - **Walkable Jangan Stairs / Bridges / Plazas** (`JanganWorldLoader.cs`, `WorldManager.cs`): added `WalkableSurface` + lightweight `MeshCollider` on walkable static architecture; upgraded `ResolveGroundY` to raycast downward from `refY + 2.2m` picking `Mathf.Max(terrainY, hitY)` within step-up range (`<= refY + 1.8m`) with smooth Y transitions (`18f * dt`)
- [x] **Run #27 — 4×4 Silkroad Menu, Live Alchemy/Storage/Pets/Uniques/Return/Revive, F10 3D Try-On, Cinematic Loading/Login/CharSelect & Pack v5**
  - Extracted 44 authentic `Media.pk2` icons/frames via `/opt/sro-mobile/tools/extract_v27_pk2_ui.py` into `ui/sro_menu/` (menu grid icons, Alchemy slots/lamps/FX, Mall frames, `outer_blackbar_up/down`, `outer_arrow_left/right`, `return_gauge`, ornate `death_banner.png`) + horse/pet `.ogg` SFX into **`jangan_full_v5.zip`** (`349.98 MB`, `2,877` files, `packs.json` v7, `jangan_full_v5.done`, CRC PASS, HTTP/2 200)
  - Replaced right-side text drawer with centered **ornate 4×4 Silkroad Icon Menu Grid** (`RuntimeSromPanels.cs`) with direct `LOGOUT TO LOGIN` bar
  - Wired full live server protocols (`SroWsClient.cs`, `WorldManager.cs`, `GameCatalogs.cs`, `SfxManager.cs`) and new **`RuntimeSystemsModals.cs`** (`partial class RuntimeUI`): **Alchemy (++)** (`item.enhance` / `stone.apply` + `alcm_slot_open` / success & fail flash + `elixir_suc.ogg` / `elixir_fail.ogg`), **Storage / Warehouse** (`bank.depositItem`/`withdrawItem`/`depositGold`/`withdrawGold`, normalizing `npc_ch_warehouse_w` → `npc_ch_warehouse`), **Pets & Mounts** (`mount.use`/`dismount`, `pet.summon`/`dismiss`/`settings`, `gpet.summon`/`dismiss`/`command`), **Unique Boss Timers & Ranking** (all 6 Uniques live countdown + `unique.board` + `sys.unique.*` killer tracking), **Return Scroll Casting Gauge** (`return.start`/`cancel`), and **Silkroad "You Have Died" Modal** (`respawn.request` / `revive.offer` / `revive.respond`)
  - Upgraded **F10 Item Mall** (`RuntimeModals.cs`) to a **3-column Silkroad Mall** (`Avatars`/`Pets`/`Boosts`/`Consumables`/`Alchemy` — all 22 real server avatars & 5 pets!) with live drag-to-rotate **3D Avatar Try-On Preview** (`CharacterPreview3D`) + `[RESET LOOK]`
  - Cinematic **Loading**, **Classic vSRO Login** (`ID` / `PW` / `Server: ELSAIDY (ONLINE)` / `[Connect]` / `[Sign Up]` / `[Exit]` / `[Remember me]` + Ken Burns pan/zoom), and **Full-Screen 3D Character Select** (large centered hero, top-left header, top-right `[Log out]` + HP/MP/Lv info card, `<` `>` arrows, bottom `[DELETE] | [START] | [CREATE]`)
  - GitHub Actions auto-versioning (`github.run_number` → `BuildInfo.cs` + `bundleVersionCode`/`bundleVersion`), optional permanent release keystore signing (graceful debug fallback), `permissions: contents: write`, and rolling `latest` GitHub Release (`Elsaidy.apk` + `app-version.json`)
  - New `Assets/Scripts/Core/AppUpdater.cs` checking GitHub Releases (with VPS fallback at `https://hag.elsaidy.org/assets/downloads/app-version.json`), streaming via `DownloadHandlerFile`, handling Android 8+ unknown-apps prompt, and installing via dependency-free `UpdateFileProvider.java` + `ElsaidyUpdate.androidlib`
  - Wired into Login screen (`v{BuildInfo.VersionName}` badge, silent check, glowing gold `UPDATE AVAILABLE` button + progress bar) and Settings → `ACCOUNT` (`CHECK FOR UPDATE` + progress bar)
  - Full developer handoff guide at [HANDOFF.md](HANDOFF.md)

## Project Layout
- `HANDOFF.md` — Full architecture, guardrails, and operational runbooks
- `Assets/Scripts/Core/` — `ProtocolConfig.cs`, `BuildInfo.cs`, `AppUpdater.cs`, `GameBootstrap.cs`
- `Assets/Scripts/Net/` — `SroApiClient.cs`, `SroWsClient.cs`
- `Assets/Scripts/World/` — `AssetCacheManager.cs`, `JanganWorldLoader.cs`, `CharacterPreview3D.cs`, `CharacterVisualComposer.cs`, `GameCatalogs.cs`, `WorldManager.cs`
- `Assets/Scripts/Input/` — `TouchControls.cs`
- `Assets/Scripts/UI/` — `SilkroadTheme.cs`, `ArabicFixer.cs`, `RuntimeUI.cs`, `RuntimeModals.cs`, `RuntimeSromPanels.cs`, `RuntimeSystemsModals.cs`
- `Assets/Plugins/Android/` — `ElsaidyUpdate.androidlib/`, `UpdateFileProvider.java`
- `Assets/Editor/` — `BuildScript.cs` (`BuildScript.BuildAndroid`)

## CI Build
GitHub Actions workflow: `.github/workflows/build-unity-apk.yml`
Required repository secrets: `UNITY_EMAIL`, `UNITY_PASSWORD`
Optional signing secrets (recommended — see [HANDOFF.md](HANDOFF.md)): `ANDROID_KEYSTORE_B64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASS`
Artifact: `Elsaidy-Unity-APK` (`Builds/Android/Elsaidy-Unity.apk`)
Rolling Release: `latest` (`Elsaidy.apk`, `app-version.json`)
