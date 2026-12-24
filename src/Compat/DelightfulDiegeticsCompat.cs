// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using LaunchPadBooster.Utils;
using Stationeers.ModKit;

namespace MoreMicroprocessors;

/// <summary>
/// Zero-dependency soft-reflection bridge registering all microprocessor limits with
/// <c>DelightfulDiegetics.Ic10ChipLimitsApi</c> when Delightful Diegetics is installed.
/// </summary>
internal static class DelightfulDiegeticsCompat {
	private static readonly SoftTypeProbe ApiProbe = new("DelightfulDiegetics.Ic10ChipLimitsApi");
	private static bool _registered;

	/// <summary>
	/// Registers all <see cref="ChipSpecRegistry.AllSpecs"/> entries with Delightful Diegetics'
	/// IC10 editor, static validator, and optimising compiler if loaded. Safe to call repeatedly;
	/// retries across lifecycle hooks if Delightful Diegetics loads later.
	/// </summary>
	public static void RegisterAllChipLimits() {
		if (_registered || !ApiProbe.TryGetType(out Type apiType)) {
			return;
		}

		if (!CompatUtils.TryMakeDelegate(
			apiType,
			"RegisterChipLimits",
			out Action<string, int, int, int, int, string> register
		)) {
			return;
		}

		try {
			foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
				register(spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.StackSize, spec.OpsPerTick, spec.ShortCode);
			}
			_registered = true;
			MoreMicroprocessorsPlugin.Log?.LogInfo(
				$"Registered {ChipSpecRegistry.AllSpecs.Length} chip limit profiles with Delightful Diegetics."
			);
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogWarning($"Failed to register chip limits with Delightful Diegetics: {ex.Message}");
		}
	}

	/// <summary>Resets registration state so limits are re-pushed after a prefab cycle reset.</summary>
	public static void Reset() => _registered = false;

	/// <summary>Disposes the assembly probe and clears registration state on plugin shutdown.</summary>
	public static void Dispose() {
		_registered = false;
		ApiProbe.Dispose();
	}
}
