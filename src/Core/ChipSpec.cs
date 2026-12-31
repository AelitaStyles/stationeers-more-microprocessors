// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Stationeers.Compiler;
using Stationeers.ModKit;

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
/// Immutable hardware and crafting specification for a programmable microprocessor model,
/// wrapping the shared <see cref="Ic10ChipProfile"/> limits from <c>stationeers-compiler</c>.
/// </summary>
public sealed class ChipSpec {
	/// <summary>Stationpedia page key for the Recatek Microprocessors comparison guide.</summary>
	public const string ComparisonPageKey = "RecatekMicroprocessorsPage";

	/// <summary>Shared compiler/linter hardware limits profile for this microprocessor.</summary>
	public Ic10ChipProfile Profile { get; }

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
	public int MaxLines => Profile.MaxLines;

	/// <summary>Maximum ASCII source byte length accepted by this chip.</summary>
	public int MaxBytes => Profile.MaxBytes;

	/// <summary>Maximum IC10 instructions executed per simulation tick.</summary>
	public int OpsPerTick => Profile.OpsPerTick;

	/// <summary>Number of 64-bit floating-point entries in the chip's internal stack.</summary>
	public int StackSize => Profile.StackSize;

	/// <summary>Rated active wattage in a standard Circuit Housing (vanilla IC10 baseline is 50 W).</summary>
	public float PowerWatts { get; }

	/// <summary>Optional HSV accent hue used when building from source without embedded 3D models.</summary>
	public float? FallbackAccentHue { get; }

	/// <summary>Embedded asset lookup candidates for this chip's custom 3D model.</summary>
	public string[] BundleAssetCandidates { get; }

	/// <summary>
	/// Creates a new microprocessor specification backed by <paramref name="profile"/>.
	/// </summary>
	public ChipSpec(
		Ic10ChipProfile profile,
		string prefabName,
		string shortCode,
		string displayName,
		string flavourText,
		ChipTier tier,
		bool isVanilla,
		float powerWatts,
		float? fallbackAccentHue,
		string[] bundleAssetCandidates
	) {
		Profile = profile ?? throw new ArgumentNullException(nameof(profile));
		PrefabName = prefabName;
		ShortCode = shortCode;
		DisplayName = displayName;
		FlavourText = flavourText;
		Tier = tier;
		IsVanilla = isVanilla;
		PowerWatts = powerWatts;
		FallbackAccentHue = fallbackAccentHue;
		BundleAssetCandidates = bundleAssetCandidates;
	}

	/// <summary>
	/// Builds the Stationpedia and tooltip description for this chip.
	/// </summary>
	public string BuildDescription() {
		string watts = UnitFormatting.FormatPowerWatts(PowerWatts);
		return $"{FlavourText}\n"
			+ $"{MaxLines} lines / {MaxBytes} bytes | {OpsPerTick} ops/tick | {StackSize} stack | {watts}\n"
			+ $"{{LINK:{ComparisonPageKey};Compare Recatek models}}";
	}
}
