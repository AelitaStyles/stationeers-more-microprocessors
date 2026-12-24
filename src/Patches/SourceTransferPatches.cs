// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Networking;
using Assets.Scripts.Objects.Electrical;
using HarmonyLib;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Multiplayer safeguards for large (up to 32 KB) chunked IC10 source transfers:
/// extends <see cref="IntegratedCircuitHeader"/> reassembly timeout to 5 seconds and guards
/// <see cref="IntegratedCircuitUpdate"/> against late or out-of-bounds fragments.
/// </summary>
internal static class SourceTransferPatches {
	private const float ExtendedTimeoutSeconds = 5f;

	/// <summary>
	/// Extends <see cref="IntegratedCircuitHeader.TimeOut"/> so 64-chunk (32 KB) transfers survive higher latency.
	/// </summary>
	[HarmonyPatch(typeof(IntegratedCircuitHeader), nameof(IntegratedCircuitHeader.TimeOut))]
	private static class HeaderTimeOutPatch {
		/// <summary>
		/// Evaluates chunk-reassembly expiry against <see cref="ExtendedTimeoutSeconds"/> instead of vanilla's 1 s window.
		/// </summary>
		[HarmonyPrefix]
		private static bool Prefix(IntegratedCircuitHeader __instance, ref bool __result) {
			__result = __instance._receivedTime + ExtendedTimeoutSeconds < Time.time;
			return false;
		}
	}

	/// <summary>
	/// Drops late or malformed <see cref="IntegratedCircuitUpdate"/> chunks when the target buffer
	/// has already been cleared (for example, after a transfer timeout or chip destruction).
	/// </summary>
	[HarmonyPatch(typeof(IntegratedCircuitUpdate), nameof(IntegratedCircuitUpdate.Process))]
	private static class FragmentProcessPatch {
		/// <summary>
		/// Skips vanilla chunk copying when the target <see cref="ISourceCode"/> or reassembly buffer is absent or full.
		/// </summary>
		[HarmonyPrefix]
		private static bool Prefix(IntegratedCircuitUpdate __instance) {
			byte[] fragment = __instance.SourceCodeFragment;
			if (fragment == null) {
				return false;
			}

			ISourceCode target = Referencable.Find<ISourceCode>(__instance.Id);
			char[] buffer = target?.SourceCodeCharArray;
			if (buffer == null) {
				return false;
			}

			int writePtr = target.SourceCodeWritePointer;
			return writePtr >= 0 && writePtr + fragment.Length <= buffer.Length;
		}
	}
}
