// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using Assets.Scripts.Objects.Electrical;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Runtime Unity hash lookup for <see cref="ChipSpecRegistry"/>.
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
