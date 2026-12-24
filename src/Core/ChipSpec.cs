// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace MoreMicroprocessors;

/// <summary>
/// Progression tier for a programmable microprocessor.
/// </summary>
public enum ChipTier {
	/// <summary>Entry tier crafted from basic smelted metals.</summary>
	Low = 0,
	/// <summary>Standard Tier 1 electronics tier.</summary>
	Mid = 1,
	/// <summary>Tier 2 alloy electronics tier.</summary>
	High = 2,
	/// <summary>Endgame Tier 2 superalloy tier.</summary>
	Ultra = 3
}

/// <summary>
/// Immutable hardware and crafting specification for a programmable microprocessor model.
/// </summary>
public sealed class ChipSpec {
	/// <summary>Stationpedia page key for the Recatek Microprocessors comparison guide.</summary>
	public const string ComparisonPageKey = "RecatekMicroprocessorsPage";

	/// <summary>Registered Stationeers prefab name (used for save compatibility and hashing).</summary>
	public string PrefabName { get; }

	/// <summary>Four-character model code displayed in editors and error messages (for example, <c>IC08</c>).</summary>
	public string ShortCode { get; }

	/// <summary>Localised display name shown in tooltips, fabricators, and Stationpedia.</summary>
	public string DisplayName { get; }

	/// <summary>Flavour copy shown above the hardware specification summary in Stationpedia.</summary>
	public string FlavourText { get; }

	/// <summary>Progression tier controlling the required Electronics Printer tier.</summary>
	public ChipTier Tier { get; }

	/// <summary><c>true</c> for the rebalanced vanilla IC10; <c>false</c> for cloned mod prefabs.</summary>
	public bool IsVanilla { get; }

	/// <summary>Maximum number of IC10 source lines accepted by this chip.</summary>
	public int MaxLines { get; }

	/// <summary>Maximum ASCII source byte length accepted by this chip.</summary>
	public int MaxBytes { get; }

	/// <summary>Maximum IC10 instructions executed per simulation tick.</summary>
	public int OpsPerTick { get; }

	/// <summary>Number of 64-bit floating-point entries in the chip's internal stack.</summary>
	public int StackSize { get; }

	/// <summary>Rated active wattage in a standard Circuit Housing (vanilla IC10 baseline is 50 W).</summary>
	public float PowerWatts { get; }

	/// <summary>Optional HSV accent hue used when building from source without embedded 3D models.</summary>
	public float? FallbackAccentHue { get; }

	/// <summary>Embedded asset lookup candidates for this chip's custom 3D model.</summary>
	public string[] BundleAssetCandidates { get; }

	/// <summary>
	/// Creates a new microprocessor specification.
	/// </summary>
	public ChipSpec(
		string prefabName,
		string shortCode,
		string displayName,
		string flavourText,
		ChipTier tier,
		bool isVanilla,
		int maxLines,
		int maxBytes,
		int opsPerTick,
		int stackSize,
		float powerWatts,
		float? fallbackAccentHue,
		string[] bundleAssetCandidates
	) {
		PrefabName = prefabName;
		ShortCode = shortCode;
		DisplayName = displayName;
		FlavourText = flavourText;
		Tier = tier;
		IsVanilla = isVanilla;
		MaxLines = maxLines;
		MaxBytes = maxBytes;
		OpsPerTick = opsPerTick;
		StackSize = stackSize;
		PowerWatts = powerWatts;
		FallbackAccentHue = fallbackAccentHue;
		BundleAssetCandidates = bundleAssetCandidates;
	}

	/// <summary>
	/// Builds the Stationpedia and tooltip description for this chip.
	/// </summary>
	public string BuildDescription() {
		string watts = PowerWatts.ToString("0", CultureInfo.InvariantCulture);
		return $"{FlavourText}\n"
			+ $"{MaxLines} lines / {MaxBytes} bytes | {OpsPerTick} ops/tick | {StackSize} stack | {watts} W\n"
			+ $"{{LINK:{ComparisonPageKey};Compare Recatek models}}";
	}
}
