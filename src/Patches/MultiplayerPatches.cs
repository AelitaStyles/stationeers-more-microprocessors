// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Networking;
using HarmonyLib;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Multiplayer safeguard extending <see cref="IntegratedCircuitHeader"/> fragment reassembly
/// timeout so 32 KB programs (64 chunks of 512 bytes) survive higher-latency connections.
/// </summary>
[HarmonyPatch(typeof(IntegratedCircuitHeader), nameof(IntegratedCircuitHeader.TimeOut))]
internal static class MultiplayerPatches {
	private const float ExtendedTimeoutSeconds = 5f;

	/// <summary>
	/// Evaluates chunk-reassembly expiry against <see cref="ExtendedTimeoutSeconds"/> instead of vanilla's shorter window.
	/// </summary>
	[HarmonyPrefix]
	private static bool Prefix(IntegratedCircuitHeader __instance, ref bool __result) {
		__result = __instance._receivedTime + ExtendedTimeoutSeconds < Time.time;
		return false;
	}
}
