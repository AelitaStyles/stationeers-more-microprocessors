// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Concurrent;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using HarmonyLib;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Runtime patches for <see cref="ProgrammableChip"/> covering per-tier stack sizing,
/// per-model execution speed, over-limit source rejection, and clear error tooltips.
/// </summary>
internal static class ProgrammableChipPatches {
	private static readonly AccessTools.FieldRef<ProgrammableChip, double[]> StackFieldRef =
		AccessTools.FieldRefAccess<ProgrammableChip, double[]>("_Stack");

	private static readonly ConcurrentDictionary<long, string> LimitErrorMessages = new();

	/// <summary>
	/// Clears per-session over-limit error messages on world unload or plugin shutdown.
	/// </summary>
	public static void ClearSessionState() {
		LimitErrorMessages.Clear();
	}

	/// <summary>
	/// Resizes <paramref name="chip"/>'s backing <c>_Stack</c> array to match its <see cref="ChipSpec.StackSize"/>.
	/// </summary>
	internal static void EnsureStackSize(ProgrammableChip chip) {
		if (ReferenceEquals(chip, null)) {
			return;
		}
		if (!ChipSpecRegistry.TryGetByPrefabHash(chip.PrefabHash, out ChipSpec spec)) {
			return;
		}

		ref double[] stack = ref StackFieldRef(chip);
		if (stack != null && stack.Length == spec.StackSize) {
			return;
		}

		double[] resized = new double[spec.StackSize];
		if (stack != null) {
			int copyLen = Math.Min(stack.Length, resized.Length);
			Array.Copy(stack, resized, copyLen);
		}
		stack = resized;
	}

	/// <summary>
	/// Ensures newly instantiated chips receive their tier-appropriate stack array.
	/// </summary>
	[HarmonyPatch(typeof(Item), nameof(Item.Awake))]
	private static class ItemAwakePatch {
		/// <summary>
		/// Resizes the stack when an awakened item is a <see cref="ProgrammableChip"/>.
		/// </summary>
		[HarmonyPostfix]
		private static void Postfix(Item __instance) {
			if (__instance is ProgrammableChip chip) {
				EnsureStackSize(chip);
			}
		}
	}

	/// <summary>
	/// Ensures stack capacity is sized before saved stack entries are deserialised.
	/// </summary>
	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.DeserializeSave))]
	private static class DeserializeSavePatch {
		/// <summary>
		/// Resizes the stack prior to save deserialisation.
		/// </summary>
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance) {
			EnsureStackSize(__instance);
		}
	}

	/// <summary>
	/// Ensures callers querying stack size always observe the chip's tier-adjusted capacity.
	/// </summary>
	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.GetStackSize))]
	private static class GetStackSizePatch {
		/// <summary>
		/// Resizes the stack if not yet initialised before returning its length.
		/// </summary>
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance) {
			EnsureStackSize(__instance);
		}
	}

	/// <summary>
	/// Overrides per-tick instruction budget to match the installed chip's clock tier.
	/// </summary>
	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.Execute))]
	private static class ExecutePatch {
		/// <summary>
		/// Replaces <paramref name="runCount"/> with the chip's <see cref="ChipSpec.OpsPerTick"/>.
		/// </summary>
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance, ref int runCount) {
			if (ChipSpecRegistry.TryGetByPrefabHash(__instance.PrefabHash, out ChipSpec spec)) {
				runCount = spec.OpsPerTick;
			}
		}
	}

	/// <summary>
	/// Enforces per-chip line and byte limits when loading source code, preserving oversized code for re-import.
	/// </summary>
	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.SetSourceCode), typeof(string))]
	private static class SetSourceCodePatch {
		/// <summary>
		/// Rejects source code exceeding the chip's limits with a <c>PayloadOverflow</c> compile error.
		/// </summary>
		[HarmonyPrefix]
		private static bool Prefix(ProgrammableChip __instance, string sourceCode) {
			EnsureStackSize(__instance);

			ChipSpec spec = ChipSpecRegistry.GetSpec(__instance);
			if (spec == null) {
				LimitErrorMessages.TryRemove(__instance.ReferenceId, out _);
				return true;
			}

			string text = sourceCode ?? string.Empty;
			if (ChipLimitHelper.FitsWithinLimits(text, spec, out _, out _, out string errorMessage)) {
				LimitErrorMessages.TryRemove(__instance.ReferenceId, out _);
				return true;
			}

			RejectOversizedSource(__instance, spec, text, errorMessage);
			return false;
		}

		/// <summary>
		/// Marks the chip with a <c>PayloadOverflow</c> compile error while preserving raw source code for re-import.
		/// </summary>
		private static void RejectOversizedSource(ProgrammableChip chip, ChipSpec spec, string text, string errorMessage) {
			chip._LinesOfCode.Clear();
			chip._Aliases.Clear();
			chip._Defines.Clear();
			chip._JumpTags.Clear();
			chip._ErrorType = ProgrammableChipException.ICExceptionType.None;
			chip._ErrorLineNumber = 0;
			if (chip._Registers != null
				&& chip._StackPointerIndex >= 0
				&& chip._StackPointerIndex < chip._Registers.Length) {
				chip._Registers[chip._StackPointerIndex] = 0.0;
			}
			chip.SourceCode = new AsciiString(text);
			chip.CompileErrorLineNumber = (ushort)Math.Min(spec.MaxLines, ushort.MaxValue);
			chip.CompileErrorType = ProgrammableChipException.ICExceptionType.PayloadOverflow;
			if (chip.CircuitHousing != null
				&& (chip.CircuitHousing is not UnityEngine.Object housingObj || housingObj != null)) {
				chip.CircuitHousing.RaiseError(1);
			}
			chip._NextAddr = 0;
			chip.ParentSlot?.RefreshQuantity();

			LimitErrorMessages[chip.ReferenceId] = errorMessage;
		}
	}

	/// <summary>
	/// Appends detailed line/byte limit failure messages to the chip's hover tooltip.
	/// </summary>
	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.AppendErrorsToActionInstance))]
	private static class AppendErrorsPatch {
		/// <summary>
		/// Adds the stored over-limit error message to <paramref name="actionInstance"/> when present.
		/// </summary>
		[HarmonyPostfix]
		private static void Postfix(ProgrammableChip __instance, Thing.DelayedActionInstance actionInstance) {
			if (actionInstance == null || !__instance.CompilationError) {
				return;
			}

			if (LimitErrorMessages.TryGetValue(__instance.ReferenceId, out string message) && !string.IsNullOrEmpty(message)) {
				actionInstance.AppendStateMessage(message);
			}
		}
	}
}
