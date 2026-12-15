# Assets

- `Assets/Raw/`: Dumped game assets (gitignored). Populated by `./build.sh --dump <pattern>` (`.blend` prefabs + textures, `.wav` audio).
- `Assets/Source/`: Editable sources (`.blend`, DAW projects, unedited audio, layered textures).
- `Assets/Build/`: Files packed into the AssetBundle (`.fbx`, `.wav`, `.ogg`, `.png`, `.prefab`). Subfolders map to bundle paths (`Assets/Build/Audio/click.wav` -> `assets/audio/click.wav`). Export Blender FBX models with `Forward: Z Forward`, `Up: Y Up`, and `Apply Transform` enabled.
- `Assets/<bundle>.assets`: Compiled bundle from `./build.sh --assets`. Any `Assets/*.assets` file is embedded into the DLL as `<AssemblyName>.Assets.<filename>.assets`.
