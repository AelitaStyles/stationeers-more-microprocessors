// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Concurrent;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using HarmonyLib;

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
		ChipSpec spec = ChipSpecRegistry.GetSpec(chip);
		if (spec == null) {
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

	[HarmonyPatch(typeof(Item), nameof(Item.Awake))]
	private static class ItemAwakePatch {
		[HarmonyPostfix]
		private static void Postfix(Item __instance) {
			if (__instance is ProgrammableChip chip) {
				EnsureStackSize(chip);
			}
		}
	}

	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.DeserializeSave))]
	private static class DeserializeSavePatch {
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance) {
			EnsureStackSize(__instance);
		}
	}

	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.GetStackSize))]
	private static class GetStackSizePatch {
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance) {
			EnsureStackSize(__instance);
		}
	}

	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.Execute))]
	private static class ExecutePatch {
		[HarmonyPrefix]
		private static void Prefix(ProgrammableChip __instance, ref int runCount) {
			if (ChipSpecRegistry.TryGetByPrefabHash(__instance.PrefabHash, out ChipSpec spec)) {
				runCount = spec.OpsPerTick;
			}
		}
	}

	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.SetSourceCode), new[] { typeof(string) })]
	private static class SetSourceCodePatch {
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

			// Reject oversized code with a compile error while preserving SourceCode for re-import.
			__instance._LinesOfCode.Clear();
			__instance._Aliases.Clear();
			__instance._Defines.Clear();
			__instance._JumpTags.Clear();
			__instance._ErrorType = ProgrammableChipException.ICExceptionType.None;
			__instance._ErrorLineNumber = 0;
			__instance._Registers[__instance._StackPointerIndex] = 0.0;
			__instance.SourceCode = new AsciiString(text);
			__instance.CompileErrorLineNumber = (ushort)Math.Min(spec.MaxLines, ushort.MaxValue);
			__instance.CompileErrorType = ProgrammableChipException.ICExceptionType.PayloadOverflow;
			__instance.CircuitHousing?.RaiseError(1);
			__instance._NextAddr = 0;
			__instance.ParentSlot?.RefreshQuantity();

			LimitErrorMessages[__instance.ReferenceId] = errorMessage;
			return false;
		}
	}

	[HarmonyPatch(typeof(ProgrammableChip), nameof(ProgrammableChip.AppendErrorsToActionInstance))]
	private static class AppendErrorsPatch {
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
