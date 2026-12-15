// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

namespace MoreMicroprocessors;

/// <summary>
/// Progression tier for a programmable microprocessor.
/// </summary>
public enum ChipTier {
	Low = 0,
	Mid = 1,
	High = 2,
	Ultra = 3
}

/// <summary>
/// Immutable hardware and crafting specification for a programmable microprocessor model.
/// </summary>
public sealed class ChipSpec {
	public string PrefabName { get; }
	public string ShortCode { get; }
	public string DisplayName { get; }
	public string FlavourText { get; }
	public ChipTier Tier { get; }
	public bool IsVanilla { get; }
	public int MaxLines { get; }
	public int MaxBytes { get; }
	public int OpsPerTick { get; }
	public int StackSize { get; }
	public float PowerWatts { get; }
	public float? FallbackAccentHue { get; }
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
	/// Stationpedia page key for the Recatek Microprocessors comparison guide.
	/// </summary>
	public const string ComparisonPageKey = "RecatekMicroprocessorsPage";

	/// <summary>
	/// Builds the Stationpedia and tooltip description for this chip.
	/// </summary>
	public string BuildDescription() {
		return $"{FlavourText}\n"
			+ $"{MaxLines} lines / {MaxBytes} bytes | {OpsPerTick} ops/tick | {StackSize} stack | {PowerWatts:0} W\n"
			+ $"{{LINK:{ComparisonPageKey};Compare Recatek models}}";
	}
}
