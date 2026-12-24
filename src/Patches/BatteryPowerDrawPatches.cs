// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Reflection;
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
	private static readonly Type[] TargetTypes = {
		typeof(SuitBase),
		typeof(AdvancedSuit),
		typeof(RobotMining),
		typeof(AdvancedTablet),
		typeof(SurvivalToolbelt)
	};

	/// <summary>
	/// Pre-tick battery charge and target drain carried from a holder's <c>Execute</c> prefix to its postfix.
	/// </summary>
	internal readonly struct BatteryTickState {
		/// <summary>Sentinel state indicating no battery adjustment is needed for the tick.</summary>
		public static readonly BatteryTickState Inactive = new(float.NaN, 0f);

		/// <summary>Battery charge captured immediately before vanilla <c>Execute()</c> ran.</summary>
		public readonly float ChargeBefore;

		/// <summary>Scaled per-tick battery drain (in joules) for the installed custom chip.</summary>
		public readonly float TargetDrain;

		/// <summary>Creates a captured battery tick state.</summary>
		public BatteryTickState(float chargeBefore, float targetDrain) {
			ChargeBefore = chargeBefore;
			TargetDrain = targetDrain;
		}

		/// <summary><c>true</c> when a valid pre-tick charge and custom chip drain were captured.</summary>
		public bool IsActive => !float.IsNaN(ChargeBefore);
	}

	/// <summary>
	/// Harmony patch targeting <c>Execute()</c> across all portable battery-powered <see cref="ICircuitHolder"/> types.
	/// </summary>
	[HarmonyPatch]
	private static class ExecutePatch {
		/// <summary>
		/// Resolves <c>Execute()</c> on every portable <see cref="ICircuitHolder"/> that deducts
		/// battery energy per simulation tick.
		/// </summary>
		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> TargetMethods() {
			foreach (Type type in TargetTypes) {
				MethodInfo method = AccessTools.DeclaredMethod(type, nameof(ICircuitHolder.Execute), Type.EmptyTypes);
				if (method != null) {
					yield return method;
				}
			}
		}

		/// <summary>Snapshots battery charge and chip drain before vanilla <c>Execute()</c> runs.</summary>
		[HarmonyPrefix]
		private static void Prefix(object __instance, out BatteryTickState __state) {
			__state = __instance is ICircuitHolder holder && __instance is IBatteryPowered powered
				? CapturePreTickState(holder, GetBatteryFromSlot(powered.BatterySlot))
				: BatteryTickState.Inactive;
		}

		/// <summary>Replaces vanilla's flat 2.5 J deduction with the chip's proportionally scaled drain.</summary>
		[HarmonyPostfix]
		private static void Postfix(object __instance, BatteryTickState __state) {
			if (__instance is IBatteryPowered powered) {
				ApplyScaledBatteryDrain(GetBatteryFromSlot(powered.BatterySlot), __state);
			}
		}

		/// <summary>
		/// Safely resolves the battery occupant from <paramref name="slot"/> without throwing when the slot is null.
		/// </summary>
		private static BatteryCell GetBatteryFromSlot(Slot slot) =>
			slot != null ? slot.Get() as BatteryCell : null;
	}

	/// <summary>
	/// Captures the holder's battery charge and scaled chip drain before vanilla <c>Execute()</c> runs,
	/// returning <see cref="BatteryTickState.Inactive"/> when no custom-wattage chip or battery is present.
	/// </summary>
	internal static BatteryTickState CapturePreTickState(ICircuitHolder holder, BatteryCell battery) {
		if (!battery.IsAlive() || !TryGetScaledDrain(holder, out float targetDrain)) {
			return BatteryTickState.Inactive;
		}

		return new BatteryTickState(battery.PowerStored, targetDrain);
	}

	/// <summary>
	/// Replaces vanilla's flat 2.5 J deduction with the chip's proportionally scaled drain
	/// once <c>Execute()</c> completes, preserving any concurrent charge changes.
	/// </summary>
	internal static void ApplyScaledBatteryDrain(BatteryCell battery, BatteryTickState state) {
		if (!state.IsActive || !battery.IsAlive()) {
			return;
		}

		float after = battery.PowerStored;
		float adjusted = ChipLimitHelper.ComputePostTickBatteryCharge(state.ChargeBefore, after, state.TargetDrain);
		if (Math.Abs(adjusted - after) > 1e-6f) {
			battery.PowerStored = adjusted;
		}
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
}
