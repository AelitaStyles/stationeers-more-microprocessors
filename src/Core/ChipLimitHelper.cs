// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Text;

namespace MoreMicroprocessors;

/// <summary>
/// Pure C# validation and power-scaling helpers for programmable microprocessors.
/// </summary>
public static class ChipLimitHelper {
	/// <summary>
	/// Baseline active wattage of a vanilla <c>CircuitHousing</c> running an IC10.
	/// </summary>
	public const float VanillaHousingWatts = 50f;

	/// <summary>
	/// Baseline battery energy (in joules) deducted per 0.5 s tick by vanilla battery-powered
	/// circuit holders (suits, AIMEe, tablets, toolbelts) running an IC10 (5 W equivalent).
	/// </summary>
	public const float VanillaBatteryDrainPerTick = 2.5f;

	/// <summary>
	/// Counts lines and ASCII byte length of <paramref name="sourceCode"/> using the same
	/// newline semantics as <c>ProgrammableChip.SetSourceCode</c>.
	/// </summary>
	public static void MeasureSource(string sourceCode, out int lineCount, out int byteCount) {
		if (string.IsNullOrEmpty(sourceCode)) {
			lineCount = 0;
			byteCount = 0;
			return;
		}

		byteCount = Encoding.ASCII.GetByteCount(sourceCode);

		int lines = 1;
		for (int i = 0; i < sourceCode.Length; i++) {
			if (sourceCode[i] == '\n') {
				lines++;
			}
		}

		lineCount = lines;
	}

	/// <summary>
	/// Checks whether <paramref name="sourceCode"/> fits within <paramref name="spec"/>'s line and byte budgets.
	/// </summary>
	public static bool FitsWithinLimits(
		string sourceCode,
		ChipSpec spec,
		out int lineCount,
		out int byteCount,
		out string errorMessage
	) {
		MeasureSource(sourceCode, out lineCount, out byteCount);

		if (spec == null) {
			errorMessage = null;
			return true;
		}

		bool linesOver = lineCount > spec.MaxLines;
		bool bytesOver = byteCount > spec.MaxBytes;

		if (!linesOver && !bytesOver) {
			errorMessage = null;
			return true;
		}

		if (linesOver && bytesOver) {
			errorMessage = $"Exceeds {spec.ShortCode} limit ({lineCount}/{spec.MaxLines} lines, {byteCount}/{spec.MaxBytes} B)";
		} else if (linesOver) {
			errorMessage = $"Exceeds {spec.ShortCode} line limit ({lineCount}/{spec.MaxLines} lines)";
		} else {
			errorMessage = $"Exceeds {spec.ShortCode} byte limit ({byteCount}/{spec.MaxBytes} B)";
		}

		return false;
	}

	/// <summary>
	/// Adjusts a circuit holder's active power draw based on the installed chip's wattage delta
	/// relative to the vanilla 50 W IC10 baseline.
	/// </summary>
	public static float ComputeAdjustedPower(float baseUsedPower, ChipSpec spec) {
		if (baseUsedPower <= 0f || spec == null || spec.IsVanilla) {
			return baseUsedPower;
		}

		float delta = spec.PowerWatts - VanillaHousingWatts;
		if (Math.Abs(delta) < 1e-6f) {
			return baseUsedPower;
		}

		float adjusted = baseUsedPower + delta;
		return Math.Max(1f, adjusted);
	}

	/// <summary>
	/// Computes per-tick battery drain (in joules) for battery-powered circuit holders,
	/// scaled proportionally to <paramref name="spec"/>'s wattage relative to the vanilla 50 W IC10.
	/// </summary>
	public static float ComputeBatteryDrainPerTick(ChipSpec spec) {
		if (spec == null) {
			return VanillaBatteryDrainPerTick;
		}

		float scaled = VanillaBatteryDrainPerTick * (spec.PowerWatts / VanillaHousingWatts);
		return Math.Max(0.1f, scaled);
	}

	/// <summary>
	/// Replaces vanilla's flat 2.5 J tick deduction with <paramref name="targetDrain"/> while preserving
	/// any concurrent charge changes applied during execution.
	/// </summary>
	public static float ComputePostTickBatteryCharge(float chargeBefore, float chargeAfterVanilla, float targetDrain) {
		if (float.IsNaN(chargeBefore) || chargeAfterVanilla >= chargeBefore) {
			return chargeAfterVanilla;
		}

		float actualVanillaDrain = Math.Min(chargeBefore, VanillaBatteryDrainPerTick);
		float adjustment = targetDrain - actualVanillaDrain;
		return Math.Max(0f, chargeAfterVanilla - adjustment);
	}

	/// <summary>
	/// Computes the 0-based compile error line index reported when <paramref name="lineCount"/>
	/// or byte length exceeds <paramref name="spec"/>'s budget.
	/// </summary>
	public static ushort ComputeOverflowErrorLine(int lineCount, ChipSpec spec) {
		if (spec == null) {
			return 0;
		}

		int offendingLine = lineCount > spec.MaxLines
			? spec.MaxLines
			: Math.Max(0, lineCount - 1);
		return (ushort)Math.Min(offendingLine, ushort.MaxValue);
	}
}
