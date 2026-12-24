// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace MoreMicroprocessors;

/// <summary>
/// Pure C# specification catalogue for all programmable microprocessors (shared with unit tests).
/// </summary>
public static partial class ChipSpecRegistry {
	/// <summary>Vanilla IC10 prefab name cloned as the base for custom microprocessors.</summary>
	public const string VanillaIc10PrefabName = "ItemIntegratedCircuit10";

	/// <summary>Low-tier budget controller (256 lines, 8 KB, 128 ops/tick, 256 stack, 35 W).</summary>
	public static readonly ChipSpec Ic08 = new(
		prefabName: "ItemIntegratedCircuit08",
		shortCode: "IC08",
		displayName: "Integrated Circuit (IC08)",
		flavourText: "Recatek's cost-reduced controller. Bare smelted metals, half the memory, lower draw. Built for airlocks and tight budgets.",
		tier: ChipTier.Low,
		isVanilla: false,
		maxLines: 256,
		maxBytes: 8192,
		opsPerTick: 128,
		stackSize: 256,
		powerWatts: 35f,
		fallbackAccentHue: 0.08f, // Warm copper/amber
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit08", "IC08" }
	);

	/// <summary>Rebalanced vanilla IC10 workhorse (512 lines, 16 KB, 128 ops/tick, 512 stack, 50 W).</summary>
	public static readonly ChipSpec Ic10 = new(
		prefabName: VanillaIc10PrefabName,
		shortCode: "IC10",
		displayName: "Integrated Circuit (IC10)",
		flavourText: "Recatek's standard MIPS workhorse. Quietly revised to 512 lines after years of field-engineer complaints.",
		tier: ChipTier.Mid,
		isVanilla: true,
		maxLines: 512,
		maxBytes: 16384,
		opsPerTick: 128,
		stackSize: 512,
		powerWatts: 50f,
		fallbackAccentHue: null,
		bundleAssetCandidates: Array.Empty<string>()
	);

	/// <summary>Overclocked Tier 1 controller (256 lines, 8 KB, 256 ops/tick, 512 stack, 75 W).</summary>
	public static readonly ChipSpec Ic8S = new(
		prefabName: "ItemIntegratedCircuit8S",
		shortCode: "IC8S",
		displayName: "Integrated Circuit (IC8S)",
		flavourText: "Overclocked IC08 silicon. Cramped program memory, double execution speed. Made for tight, fast control loops.",
		tier: ChipTier.Mid,
		isVanilla: false,
		maxLines: 256,
		maxBytes: 8192,
		opsPerTick: 256,
		stackSize: 512,
		powerWatts: 75f,
		fallbackAccentHue: 0.16f, // Gold/yellow
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit8S", "IC8S" }
	);

	/// <summary>Extended-memory Tier 2 controller (1024 lines, 32 KB, 128 ops/tick, 1024 stack, 75 W).</summary>
	public static readonly ChipSpec Ic20 = new(
		prefabName: "ItemIntegratedCircuit20",
		shortCode: "IC20",
		displayName: "Integrated Circuit (IC20)",
		flavourText: "Extended-memory controller with Constantan interconnects for large, station-wide scripts and deeper stacks.",
		tier: ChipTier.High,
		isVanilla: false,
		maxLines: 1024,
		maxBytes: 32768,
		opsPerTick: 128,
		stackSize: 1024,
		powerWatts: 75f,
		fallbackAccentHue: 0.56f, // Cobalt blue
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit20", "IC20" }
	);

	/// <summary>High-speed Tier 2 IC10 variant (512 lines, 16 KB, 256 ops/tick, 1024 stack, 110 W).</summary>
	public static readonly ChipSpec Ic1S = new(
		prefabName: "ItemIntegratedCircuit1S",
		shortCode: "IC1S",
		displayName: "Integrated Circuit (IC1S)",
		flavourText: "Invar-stabilised high-speed IC10 variant. Double execution speed and expanded stack without thermal drift.",
		tier: ChipTier.High,
		isVanilla: false,
		maxLines: 512,
		maxBytes: 16384,
		opsPerTick: 256,
		stackSize: 1024,
		powerWatts: 110f,
		fallbackAccentHue: 0.46f, // Cyan/teal
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit1S", "IC1S" }
	);

	/// <summary>Superalloy flagship controller (1024 lines, 32 KB, 256 ops/tick, 2048 stack, 150 W).</summary>
	public static readonly ChipSpec Ic2S = new(
		prefabName: "ItemIntegratedCircuit2S",
		shortCode: "IC2S",
		displayName: "Integrated Circuit (IC2S)",
		flavourText: "Recatek's Inconel-Astroloy flagship. Maximum code capacity, deep stack, and double clock speed in one package.",
		tier: ChipTier.Ultra,
		isVanilla: false,
		maxLines: 1024,
		maxBytes: 32768,
		opsPerTick: 256,
		stackSize: 2048,
		powerWatts: 150f,
		fallbackAccentHue: 0.78f, // Violet/purple
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit2S", "IC2S" }
	);

	/// <summary>Quadruple-speed superalloy die (512 lines, 16 KB, 512 ops/tick, 2048 stack, 220 W).</summary>
	public static readonly ChipSpec Ic1X = new(
		prefabName: "ItemIntegratedCircuit1X",
		shortCode: "IC1X",
		displayName: "Integrated Circuit (IC1X)",
		flavourText: "Marketed as the \"IC10 eXtreme\". Stellite-Waspaloy die running at quadruple speed. Draws 220 W; bring cooling.",
		tier: ChipTier.Ultra,
		isVanilla: false,
		maxLines: 512,
		maxBytes: 16384,
		opsPerTick: 512,
		stackSize: 2048,
		powerWatts: 220f,
		fallbackAccentHue: 0.96f, // Crimson/red
		bundleAssetCandidates: new[] { "ItemIntegratedCircuit1X", "IC1X" }
	);

	/// <summary>
	/// All supported microprocessor specifications in progression order.
	/// </summary>
	public static readonly ChipSpec[] AllSpecs = {
		Ic08,
		Ic10,
		Ic8S,
		Ic20,
		Ic1S,
		Ic2S,
		Ic1X
	};

	private static readonly Dictionary<string, ChipSpec> ByPrefabName = BuildNameMap();

	/// <summary>
	/// Builds the case-sensitive prefab-name lookup table from <see cref="AllSpecs"/>.
	/// </summary>
	private static Dictionary<string, ChipSpec> BuildNameMap() {
		Dictionary<string, ChipSpec> map = new(StringComparer.Ordinal);
		foreach (ChipSpec spec in AllSpecs) {
			map[spec.PrefabName] = spec;
		}
		return map;
	}

	/// <summary>
	/// Looks up a <see cref="ChipSpec"/> by exact prefab name.
	/// </summary>
	public static bool TryGetByPrefabName(string prefabName, out ChipSpec spec) {
		if (string.IsNullOrEmpty(prefabName)) {
			spec = null;
			return false;
		}
		return ByPrefabName.TryGetValue(prefabName, out spec);
	}
}
