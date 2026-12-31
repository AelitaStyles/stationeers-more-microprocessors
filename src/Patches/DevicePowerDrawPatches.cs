// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Scripts.Networks;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Pipes;
using HarmonyLib;
using Stationeers.ModKit;

namespace MoreMicroprocessors;

/// <summary>
/// Scales active power draw (and consequently waste heat) of wired <see cref="ICircuitHolder"/> devices
/// based on the installed microprocessor's speed and tier specification.
/// Targets <see cref="Device.GetUsedPower"/> as well as every concrete <see cref="ICircuitHolder"/>
/// subclass that overrides <c>GetUsedPower</c>.
/// </summary>
[HarmonyPatch]
internal static class DevicePowerDrawPatches {
	/// <summary>
	/// Resolves <c>GetUsedPower(CableNetwork)</c> across <see cref="Device"/> and every wired
	/// <see cref="ICircuitHolder"/> subclass that overrides it directly.
	/// </summary>
	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> TargetMethods() {
		Type[] signature = { typeof(CableNetwork) };
		foreach (MethodBase method in HarmonyOverrideFinder.FindConcreteOverrides<Device>(nameof(Device.GetUsedPower), signature)) {
			if (method.DeclaringType == typeof(Device) || typeof(ICircuitHolder).IsAssignableFrom(method.DeclaringType)) {
				yield return method;
			}
		}
	}

	/// <summary>
	/// Adjusts active wattage returned by <c>GetUsedPower</c> for circuit holders running a custom chip.
	/// </summary>
	[HarmonyPostfix]
	private static void Postfix(Device __instance, ref float __result) {
		if (__result <= 0f || __instance is not ICircuitHolder holder) {
			return;
		}

		// Off-thread safe: CircuitHolderHelper inspects managed slots directly without Unity GetComponent calls.
		if (CircuitHolderHelper.TryGetChip(holder, out ProgrammableChip chip)
			&& ChipSpecRegistry.TryGetByPrefabHash(chip.PrefabHash, out ChipSpec spec)) {
			__result = ChipLimitHelper.ComputeAdjustedPower(__result, spec);
		}
	}
}
