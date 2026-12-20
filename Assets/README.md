# Assets

- `Assets/Raw/`: Dumped game assets (gitignored). Populated by `./build.sh --dump <pattern>` (`.blend` prefabs + textures, `.wav` audio).
- `Assets/Source/`: Editable sources (`.blend`, `.fbx`, DAW projects, unedited audio, layered textures).
- `Assets/Build/`: Runtime assets built by `./build.sh --assets` (`.glb.gz`/`.glb`, `.dds.gz`/`.dds`/`.png`, `.wav`). Files under `Assets/Build/` embed into the DLL as `MoreMicroprocessors.Assets.<RelativePath>` and load via `EmbeddedAssetPack`.
