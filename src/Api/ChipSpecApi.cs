// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects.Electrical;

namespace MoreMicroprocessors;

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
