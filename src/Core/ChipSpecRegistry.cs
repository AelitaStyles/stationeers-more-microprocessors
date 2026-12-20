// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts.Objects.Electrical;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Runtime Unity hash lookup and cross-mod API extensions for <see cref="ChipSpecRegistry"/>.
/// </summary>
public static partial class ChipSpecRegistry {
	private static volatile Dictionary<int, ChipSpec> _byPrefabHash;

	/// <summary>
	/// Populates the Unity <see cref="Animator.StringToHash"/> lookup table on the main thread.
	/// Safe to call multiple times; the resulting dictionary is read-only during simulation ticks.
	/// </summary>
	public static void EnsureHashesInitialised() {
		if (_byPrefabHash != null) {
			return;
		}

		Dictionary<int, ChipSpec> map = new(AllSpecs.Length);
		foreach (ChipSpec spec in AllSpecs) {
			map[Animator.StringToHash(spec.PrefabName)] = spec;
		}
		_byPrefabHash = map;
	}

	/// <summary>
	/// Looks up a <see cref="ChipSpec"/> by Unity prefab hash (thread-safe after <see cref="EnsureHashesInitialised"/>).
	/// </summary>
	public static bool TryGetByPrefabHash(int prefabHash, out ChipSpec spec) {
		Dictionary<int, ChipSpec> map = _byPrefabHash;
		if (map != null && map.TryGetValue(prefabHash, out spec)) {
			return true;
		}
		spec = null;
		return false;
	}

	/// <summary>
	/// Resolves the <see cref="ChipSpec"/> for a <see cref="ProgrammableChip"/> instance, or <c>null</c>
	/// if the chip is unknown (e.g. from another mod).
	/// </summary>
	public static ChipSpec GetSpec(ProgrammableChip chip) {
		if (chip == null) {
			return null;
		}
		if (TryGetByPrefabHash(chip.PrefabHash, out ChipSpec spec)) {
			return spec;
		}
		if (TryGetByPrefabName(chip.PrefabName, out spec)) {
			return spec;
		}
		return null;
	}
}

/// <summary>
/// Public reflection-friendly API for companion mods (such as Delightful Diegetics) to query
/// per-chip limits without taking a compile-time dependency on More Microprocessors.
/// </summary>
public static class ChipSpecApi {
	/// <summary>
	/// Returns the effective limits for <paramref name="chip"/>. Returns <c>false</c> if
	/// <paramref name="chip"/> is <c>null</c> or not managed by More Microprocessors.
	/// </summary>
	public static bool TryGetChipLimits(
		ProgrammableChip chip,
		out int maxLines,
		out int maxBytes,
		out int opsPerTick,
		out int stackSize
	) {
		ChipSpec spec = ChipSpecRegistry.GetSpec(chip);
		if (spec == null) {
			maxLines = 0;
			maxBytes = 0;
			opsPerTick = 0;
			stackSize = 0;
			return false;
		}

		maxLines = spec.MaxLines;
		maxBytes = spec.MaxBytes;
		opsPerTick = spec.OpsPerTick;
		stackSize = spec.StackSize;
		return true;
	}

	/// <summary>
	/// Returns the short 4-character model code (e.g. <c>IC08</c>, <c>IC1X</c>) for <paramref name="chip"/>,
	/// or <c>null</c> if not managed by More Microprocessors.
	/// </summary>
	public static string GetShortCode(ProgrammableChip chip) {
		return ChipSpecRegistry.GetSpec(chip)?.ShortCode;
	}
}
