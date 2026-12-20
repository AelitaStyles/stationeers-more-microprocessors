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

	/// <summary>
	/// Registers all <see cref="ChipSpecRegistry.AllSpecs"/> entries with Delightful Diegetics'
	/// IC10 editor, static validator, and optimising compiler if loaded. Safe to call repeatedly.
	/// </summary>
	public static void RegisterAllChipLimits() {
		if (!ApiProbe.TryGetType(out Type apiType)) {
			return;
		}

		Action<ChipSpec> register = ResolveRegisterAction(apiType);
		if (register == null) {
			return;
		}

		try {
			foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
				register(spec);
			}
			MoreMicroprocessorsPlugin.Log?.LogInfo(
				$"Registered {ChipSpecRegistry.AllSpecs.Length} chip limit profiles with Delightful Diegetics."
			);
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogWarning($"Failed to register chip limits with Delightful Diegetics: {ex.Message}");
		}
	}

	/// <summary>
	/// Binds a strongly-typed delegate to the newest supported <c>RegisterChipLimits</c> overload on <paramref name="apiType"/>.
	/// </summary>
	private static Action<ChipSpec> ResolveRegisterAction(Type apiType) {
		if (CompatUtils.TryMakeDelegate(apiType, "RegisterChipLimits", out Action<string, int, int, int, int, string> reg6)) {
			return spec => reg6(spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.StackSize, spec.OpsPerTick, spec.ShortCode);
		}

		if (CompatUtils.TryMakeDelegate(apiType, "RegisterChipLimits", out Action<string, int, int, int, string> reg5)) {
			return spec => reg5(spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.StackSize, spec.ShortCode);
		}

		if (CompatUtils.TryMakeDelegate(apiType, "RegisterChipLimits", out Action<string, int, int, string> reg4)) {
			return spec => reg4(spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.ShortCode);
		}

		return null;
	}

	/// <summary>Disposes the assembly probe on plugin shutdown.</summary>
	public static void Dispose() => ApiProbe.Dispose();
}
