# More Microprocessors Agent Notes

## Architecture
- `src/Core/ChipSpec.cs`, `ChipSpecRegistry.Catalogue.cs`, `ChipLimitHelper.cs`: Pure C# chip specs, limit checks, and power-delta maths (compiled directly into `tests/MoreMicroprocessors.Tests.csproj`).
- `src/Core/ChipSpecRegistry.cs` & `src/Api/ChipSpecApi.cs`: Unity `PrefabHash` lookup (initialised in `Awake` / `OnPrefabsLoaded`, read-only during simulation) and public `ChipSpecApi` for zero-dependency soft reflection from companion mods.
- `src/Prefabs/ChipPrefabRegistrar.cs`, `ChipRecipeRegistrar.cs`, `ChipStationpediaRegistrar.cs`: Clones `ItemIntegratedCircuit10` (keeping `ProgrammableChip` and `ProgrammableChipSaveData`), swaps custom `.glb.gz`/`.glb` models from `EmbeddedAssetPack` via `PrefabMaterialHelper.InstantiateBundleModel` (falling back to HSV tints), renders front-facing 512px thumbnails, registers localisation and the `RecatekMicroprocessorsPage` comparison guide, and injects `ElectronicsPrinter` Tier 1/2 recipes via `GenerateRecipieList` prefix and `AfterLoadDataFiles`.
- `src/Patches/ProgrammableChipPatches.cs`: Resizes `_Stack` via `FieldRefAccess`, overrides `Execute(ref int runCount)`, rejects over-limit `SetSourceCode` with `PayloadOverflow` (preserving `SourceCode` for re-import), and appends tooltip detail to both `AppendErrorsToActionInstance` and `GetErrorCode`.
- `src/Patches/DevicePowerDrawPatches.cs` & `BatteryPowerDrawPatches.cs`: Thread-safe `GetUsedPower` postfixes across `Device` and overriding `ICircuitHolder` devices (`AirConditioner`, `FiltrationMachineBase`, `IndustrialFiltration`, `Fermenter`), plus proportional battery-drain scaling on portable holders (suits, AIMEe, tablets, toolbelts).
- `src/Patches/InputSourceCodePatches.cs` & `src/Compat/Ic10EditorCompat.cs`: Dynamic vanilla editor limits with isolated inactive row pooling and `KeyCode.Delete`-safe transpilers; stands down when `StationeersIC10Editor` is loaded.
- `src/Patches/SourceTransferPatches.cs`: Extends `IntegratedCircuitHeader.TimeOut` to 5 s for 32 KB chunked transfers and guards `IntegratedCircuitUpdate.Process` against late or out-of-bounds fragments.

## Build & Deploy
- `net48`, `LangVersion latest`, `Krafs.Publicizer` (`CS0436` suppressed). Imports `../stationeers-modkit/StationeersModKit.props` and `../stationeers-prefabkit/StationeersPrefabKit.props`.
- `VersionInfo.g.cs` is generated from git tags; never edit or commit.
- Build/test/deploy: `./build.sh` (0 warnings, 0 errors; auto-runs `tests/MoreMicroprocessors.Tests.csproj`; atomic `.tmp` + `mv -f` deploy).
- Assets: `./build.sh --assets` converts `Assets/Source/` into runtime assets under `Assets/Build/` (`.glb.gz`/`.glb`, `.dds.gz`/`.dds`/`.png`, `.wav`), which auto-embed as `MoreMicroprocessors.Assets.<RelativePath>` and load via `EmbeddedAssetPack`.

## Stationeers Invariants
- No custom `*SaveData` subclass; all chips use vanilla `ProgrammableChipSaveData`.
- `LaunchPadBooster`: `Networking.Required = true`, `VersionValidators.SameMinor(BoosterMod)`.
- Guard visuals, embedded assets, materials, thumbnails, and UI with `!GameManager.IsBatchMode`.
- Keep `Device.GetUsedPower` and `ProgrammableChip.Execute` patches strictly off-thread safe (no Unity APIs or `GetComponent`).
- Register session/prefab/shutdown teardown on `ModLifecycle`.

## Conventions
- Tabs, file-scoped namespace `MoreMicroprocessors`, MIT header, British English in comments/UI.
