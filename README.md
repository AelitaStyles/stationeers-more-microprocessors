# More Microprocessors

Stationeers BepInEx / StationeersLaunchPad mod adding six programmable microprocessors alongside a rebalanced IC10.

## Chip Specifications

All models keep 18 registers (`r0` to `r15`, `sp`, `ra`) and fit any vanilla `ProgrammableChip` slot. Oversized scripts fail with a compile error (`PayloadOverflow`) while preserving source code for re-import.

- **IC08** (Tier 1, base ingots): 256 lines, 8 KB, 128 ops/tick, 256 stack, 35 W
- **IC10** (Tier 1, vanilla recipe): 512 lines, 16 KB, 128 ops/tick, 512 stack, 50 W
- **IC8S** (Tier 1): 256 lines, 8 KB, 256 ops/tick, 512 stack, 75 W
- **IC20** (Tier 2): 1024 lines, 32 KB, 128 ops/tick, 1024 stack, 75 W
- **IC1S** (Tier 2): 512 lines, 16 KB, 256 ops/tick, 1024 stack, 110 W
- **IC2S** (Tier 2, superalloys): 1024 lines, 32 KB, 256 ops/tick, 2048 stack, 150 W
- **IC1X** (Tier 2, superalloys): 512 lines, 16 KB, 512 ops/tick, 2048 stack, 220 W

## Editor & Multiplayer Compatibility

- **Vanilla editor (`InputSourceCode`):** Dynamically resizes rows and byte cap to the selected chip.
- **Delightful Diegetics:** Queries per-chip limits via `MoreMicroprocessors.ChipSpecApi`.
- **StationeersIC10Editor:** Vanilla editor UI patches yield automatically when detected; chips still enforce their own limits on export.
- **Multiplayer:** Uses `LaunchPadBooster` (`Networking.Required`, `SameMinor` validation) and extends `IntegratedCircuitHeader` fragment timeout to 5 s for 32 KB transfers.

## Building

Requires `stationeers-modkit` and `stationeers-prefabkit` cloned alongside this repository.

```bash
./build.sh            # Build Release, run unit tests, deploy
./build.sh --assets   # Convert Assets/Source/ -> Assets/Build/ (.glb.gz/.dds.gz/.wav), then build/test/deploy
```

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). AI tools are used for C# coding assistance only; design, review, and in-game testing are human-led. No AI-generated art, models, or audio.

## Licence

[MIT License](LICENSE).
