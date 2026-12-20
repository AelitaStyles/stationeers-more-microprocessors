// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Pipes;
using HarmonyLib;
using Stationeers.ModKit;

namespace MoreMicroprocessors;

/// <summary>
/// Scales active power draw (and consequently waste heat) of <see cref="ICircuitHolder"/> devices
/// based on the installed microprocessor's speed and tier specification.
/// </summary>
[HarmonyPatch(typeof(Device), nameof(Device.GetUsedPower))]
internal static class PowerDrawPatches {
	/// <summary>
	/// Adjusts active wattage returned by <see cref="Device.GetUsedPower"/> for circuit holders running a known chip.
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
