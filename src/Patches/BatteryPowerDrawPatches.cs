// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Clothing;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using HarmonyLib;
using Stationeers.ModKit;

namespace MoreMicroprocessors;

/// <summary>
/// Scales per-tick battery drain on portable, battery-powered <see cref="ICircuitHolder"/> items
/// (suits, AIMEe, tablets, and toolbelts) proportionally to the installed microprocessor's wattage.
/// </summary>
internal static class BatteryPowerDrawPatches {
	/// <summary>
	/// Captures the holder's current battery charge before vanilla <c>Execute()</c> runs,
	/// returning <see cref="float.NaN"/> when no custom-wattage chip or battery is present.
	/// </summary>
	internal static float CapturePreTickCharge(ICircuitHolder holder, BatteryCell battery) {
		if (battery == null || !TryGetScaledDrain(holder, out _)) {
			return float.NaN;
		}

		return battery.PowerStored;
	}

	/// <summary>
	/// Adjusts the holder's battery charge after vanilla <c>Execute()</c> deducts its flat 2.5 J,
	/// replacing that deduction with the chip's proportionally scaled drain.
	/// </summary>
	internal static void ApplyScaledBatteryDrain(ICircuitHolder holder, BatteryCell battery, float chargeBefore) {
		if (float.IsNaN(chargeBefore) || battery == null) {
			return;
		}

		// Only adjust when vanilla Execute() actually ran and deducted energy this tick.
		if (battery.PowerStored >= chargeBefore || !TryGetScaledDrain(holder, out float targetDrain)) {
			return;
		}

		battery.PowerStored = Math.Max(0f, chargeBefore - targetDrain);
	}

	/// <summary>
	/// Resolves the installed chip's per-tick battery drain when it differs from the vanilla 2.5 J baseline.
	/// </summary>
	private static bool TryGetScaledDrain(ICircuitHolder holder, out float targetDrain) {
		if (CircuitHolderHelper.TryGetChip(holder, out ProgrammableChip chip)
			&& ChipSpecRegistry.TryGetByPrefabHash(chip.PrefabHash, out ChipSpec spec)
			&& !spec.IsVanilla) {
			targetDrain = ChipLimitHelper.ComputeBatteryDrainPerTick(spec);
			return true;
		}

		targetDrain = ChipLimitHelper.VanillaBatteryDrainPerTick;
		return false;
	}

	/// <summary>
	/// Scales chip battery drain inside standard spacesuits (<see cref="SuitBase"/>).
	/// </summary>
	[HarmonyPatch(typeof(SuitBase), nameof(SuitBase.Execute))]
	internal static class SuitBaseExecutePatch {
		/// <summary>Snapshots battery charge before vanilla execution.</summary>
		[HarmonyPrefix]
		private static void Prefix(SuitBase __instance, out float __state) {
			__state = CapturePreTickCharge(__instance, __instance.Battery);
		}

		/// <summary>Replaces the vanilla 2.5 J deduction with the chip's scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(SuitBase __instance, float __state) {
			ApplyScaledBatteryDrain(__instance, __instance.Battery, __state);
		}
	}

	/// <summary>
	/// Scales chip battery drain inside hardsuits (<see cref="AdvancedSuit"/>), which define their own <c>Execute</c>.
	/// </summary>
	[HarmonyPatch(typeof(AdvancedSuit), nameof(AdvancedSuit.Execute))]
	internal static class AdvancedSuitExecutePatch {
		/// <summary>Snapshots battery charge before vanilla execution.</summary>
		[HarmonyPrefix]
		private static void Prefix(AdvancedSuit __instance, out float __state) {
			__state = CapturePreTickCharge(__instance, __instance.Battery);
		}

		/// <summary>Replaces the vanilla 2.5 J deduction with the chip's scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(AdvancedSuit __instance, float __state) {
			ApplyScaledBatteryDrain(__instance, __instance.Battery, __state);
		}
	}

	/// <summary>
	/// Scales chip battery drain inside mining robots (<see cref="RobotMining"/> / AIMEe).
	/// </summary>
	[HarmonyPatch(typeof(RobotMining), nameof(RobotMining.Execute))]
	internal static class RobotMiningExecutePatch {
		/// <summary>Snapshots battery charge before vanilla execution.</summary>
		[HarmonyPrefix]
		private static void Prefix(RobotMining __instance, out float __state) {
			__state = CapturePreTickCharge(__instance, __instance.Battery);
		}

		/// <summary>Replaces the vanilla 2.5 J deduction with the chip's scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(RobotMining __instance, float __state) {
			ApplyScaledBatteryDrain(__instance, __instance.Battery, __state);
		}
	}

	/// <summary>
	/// Scales chip battery drain inside <see cref="AdvancedTablet"/> devices.
	/// </summary>
	[HarmonyPatch(typeof(AdvancedTablet), nameof(AdvancedTablet.Execute))]
	internal static class AdvancedTabletExecutePatch {
		/// <summary>Snapshots battery charge before vanilla execution.</summary>
		[HarmonyPrefix]
		private static void Prefix(AdvancedTablet __instance, out float __state) {
			__state = CapturePreTickCharge(__instance, __instance.Battery);
		}

		/// <summary>Replaces the vanilla 2.5 J deduction with the chip's scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(AdvancedTablet __instance, float __state) {
			ApplyScaledBatteryDrain(__instance, __instance.Battery, __state);
		}
	}

	/// <summary>
	/// Scales chip battery drain inside <see cref="SurvivalToolbelt"/> items.
	/// </summary>
	[HarmonyPatch(typeof(SurvivalToolbelt), nameof(SurvivalToolbelt.Execute))]
	internal static class SurvivalToolbeltExecutePatch {
		/// <summary>Snapshots battery charge before vanilla execution.</summary>
		[HarmonyPrefix]
		private static void Prefix(SurvivalToolbelt __instance, out float __state) {
			__state = CapturePreTickCharge(__instance, __instance.Battery);
		}

		/// <summary>Replaces the vanilla 2.5 J deduction with the chip's scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(SurvivalToolbelt __instance, float __state) {
			ApplyScaledBatteryDrain(__instance, __instance.Battery, __state);
		}
	}
}
