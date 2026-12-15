// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Reflection;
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

		MethodInfo registerFull = apiType.GetMethod(
			"RegisterChipLimits",
			BindingFlags.Public | BindingFlags.Static,
			binder: null,
			types: new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(int), typeof(string) },
			modifiers: null
		);

		MethodInfo registerWithStack = registerFull == null
			? apiType.GetMethod(
				"RegisterChipLimits",
				BindingFlags.Public | BindingFlags.Static,
				binder: null,
				types: new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(string) },
				modifiers: null
			)
			: null;

		MethodInfo registerLegacy = registerFull == null && registerWithStack == null
			? apiType.GetMethod(
				"RegisterChipLimits",
				BindingFlags.Public | BindingFlags.Static,
				binder: null,
				types: new[] { typeof(string), typeof(int), typeof(int), typeof(string) },
				modifiers: null
			)
			: null;

		if (registerFull == null && registerWithStack == null && registerLegacy == null) {
			return;
		}

		try {
			foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
				if (registerFull != null) {
					registerFull.Invoke(null, new object[] { spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.StackSize, spec.OpsPerTick, spec.ShortCode });
				} else if (registerWithStack != null) {
					registerWithStack.Invoke(null, new object[] { spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.StackSize, spec.ShortCode });
				} else {
					registerLegacy.Invoke(null, new object[] { spec.PrefabName, spec.MaxLines, spec.MaxBytes, spec.ShortCode });
				}
			}
			MoreMicroprocessorsPlugin.Log?.LogInfo(
				$"Registered {ChipSpecRegistry.AllSpecs.Length} chip limit profiles with Delightful Diegetics."
			);
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogWarning($"Failed to register chip limits with Delightful Diegetics: {ex.Message}");
		}
	}

	/// <summary>Disposes the assembly probe on plugin shutdown.</summary>
	public static void Dispose() => ApiProbe.Dispose();
}
