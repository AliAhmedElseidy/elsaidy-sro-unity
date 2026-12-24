# Elsaidy Silkroad Mobile — Unity 3D Client

Android Unity 3D client targeting **Unity 2022.3.62f3 LTS** (`IL2CPP`, `ARM64`, API 24+) connecting to the live server at `https://hag.elsaidy.org` (`wss://hag.elsaidy.org/ws`, `proto: 10`).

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
  - Real `.glb` player characters (`assets/characters/<style>/base.glb`), Jangan monsters (via `modelmap.json`), and NPCs with automatic `Mobile/Diffuse`/`Unlit/Color` material sanitization
  - Loading progress overlay & fallback ground plane while terrain streams in

## Project Layout
- `Assets/Scripts/Core/` — `ProtocolConfig.cs`, `GameBootstrap.cs`
- `Assets/Scripts/Net/` — `SroApiClient.cs`, `SroWsClient.cs`
- `Assets/Scripts/World/` — `AssetCacheManager.cs`, `JanganWorldLoader.cs`, `WorldManager.cs`
- `Assets/Scripts/Input/` — `TouchControls.cs`
- `Assets/Scripts/UI/` — `RuntimeUI.cs`
- `Assets/Editor/` — `BuildScript.cs` (`BuildScript.BuildAndroid`)

## CI Build
GitHub Actions workflow: `.github/workflows/build-unity-apk.yml`
Required repository secrets: `UNITY_EMAIL`, `UNITY_PASSWORD`
Artifact: `Elsaidy-Unity-APK` (`Builds/Android/Elsaidy-Unity.apk`)
