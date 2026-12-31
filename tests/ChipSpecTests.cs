// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Linq;
using MoreMicroprocessors;
using Xunit;

namespace MoreMicroprocessors.Tests;

/// <summary>
/// Unit tests covering the microprocessor catalogue, source-limit validation, and power-scaling maths.
/// </summary>
public sealed class ChipSpecTests {
	/// <summary>
	/// Verifies all seven chip models have unique prefab names, unique 4-character short codes, and name lookups.
	/// </summary>
	[Fact]
	public void AllSpecs_HasSevenUniqueFourCharModels() {
		Assert.Equal(7, ChipSpecRegistry.AllSpecs.Length);

		HashSet<string> prefabNames = new();
		HashSet<string> shortCodes = new();

		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			Assert.Equal(4, spec.ShortCode.Length);
			Assert.True(prefabNames.Add(spec.PrefabName), $"Duplicate PrefabName: {spec.PrefabName}");
			Assert.True(shortCodes.Add(spec.ShortCode), $"Duplicate ShortCode: {spec.ShortCode}");
			Assert.True(ChipSpecRegistry.TryGetByPrefabName(spec.PrefabName, out ChipSpec lookedUp));
			Assert.Same(spec, lookedUp);
		}
	}

	/// <summary>
	/// Verifies each chip model's line, byte, ops/tick, stack, and wattage specifications match the tier matrix.
	/// </summary>
	[Theory]
	[InlineData("ItemIntegratedCircuit08", 256, 8192, 128, 256, 35f)]
	[InlineData("ItemIntegratedCircuit10", 512, 16384, 128, 512, 50f)]
	[InlineData("ItemIntegratedCircuit8S", 256, 8192, 256, 512, 75f)]
	[InlineData("ItemIntegratedCircuit20", 1024, 32768, 128, 1024, 75f)]
	[InlineData("ItemIntegratedCircuit1S", 512, 16384, 256, 1024, 110f)]
	[InlineData("ItemIntegratedCircuit2S", 1024, 32768, 256, 2048, 150f)]
	[InlineData("ItemIntegratedCircuit1X", 512, 16384, 512, 2048, 220f)]
	public void Specs_MatchExpectedTierMatrix(
		string prefabName,
		int expectedLines,
		int expectedBytes,
		int expectedOps,
		int expectedStack,
		float expectedWatts
	) {
		Assert.True(ChipSpecRegistry.TryGetByPrefabName(prefabName, out ChipSpec spec));
		Assert.Equal(expectedLines, spec.MaxLines);
		Assert.Equal(expectedBytes, spec.MaxBytes);
		Assert.Equal(expectedOps, spec.OpsPerTick);
		Assert.Equal(expectedStack, spec.StackSize);
		Assert.Equal(expectedWatts, spec.PowerWatts);
	}

	/// <summary>
	/// Verifies empty source and exact line/byte boundary inputs are accepted without errors.
	/// </summary>
	[Fact]
	public void FitsWithinLimits_AcceptsEmptyAndExactBoundary() {
		Assert.True(ChipLimitHelper.FitsWithinLimits(string.Empty, ChipSpecRegistry.Ic08, out int lines, out int bytes, out string err));
		Assert.Equal(0, lines);
		Assert.Equal(0, bytes);
		Assert.Null(err);

		string exact256Lines = string.Join("\n", Enumerable.Repeat("yield", 256));
		Assert.True(ChipLimitHelper.FitsWithinLimits(exact256Lines, ChipSpecRegistry.Ic08, out lines, out bytes, out err));
		Assert.Equal(256, lines);
		Assert.Null(err);

		string exact8192Bytes = new string('a', 8192);
		Assert.True(ChipLimitHelper.FitsWithinLimits(exact8192Bytes, ChipSpecRegistry.Ic08, out lines, out bytes, out err));
		Assert.Equal(1, lines);
		Assert.Equal(8192, bytes);
		Assert.Null(err);
	}

	/// <summary>
	/// Verifies line, byte, and combined overruns are rejected with messages naming the chip model and counts,
	/// and that a <c>null</c> spec accepts input without error.
	/// </summary>
	[Fact]
	public void FitsWithinLimits_RejectsLineAndByteOverrunsWithClearMessage() {
		string overLines = string.Join("\n", Enumerable.Repeat("yield", 257));
		Assert.False(ChipLimitHelper.FitsWithinLimits(overLines, ChipSpecRegistry.Ic08, out int lines, out _, out string lineErr));
		Assert.Equal(257, lines);
		Assert.Contains("IC08", lineErr);
		Assert.Contains("257/256", lineErr);

		string overBytes = new string('a', 8193);
		Assert.False(ChipLimitHelper.FitsWithinLimits(overBytes, ChipSpecRegistry.Ic08, out _, out int bytes, out string byteErr));
		Assert.Equal(8193, bytes);
		Assert.Contains("IC08", byteErr);
		Assert.Contains("8193/8192", byteErr);

		string overBoth = string.Join("\n", Enumerable.Repeat(new string('a', 40), 257));
		Assert.False(ChipLimitHelper.FitsWithinLimits(overBoth, ChipSpecRegistry.Ic08, out int bothLines, out int bothBytes, out string bothErr));
		Assert.Equal(257, bothLines);
		Assert.True(bothBytes > 8192);
		Assert.Contains("257/256 lines", bothErr);
		Assert.Contains("/8192 B", bothErr);

		Assert.True(ChipLimitHelper.FitsWithinLimits(overBoth, null, out _, out _, out string nullErr));
		Assert.Null(nullErr);
	}

	/// <summary>
	/// Verifies overflow compile-error line reporting points to the first illegal line or last line on byte overrun.
	/// </summary>
	[Fact]
	public void ComputeOverflowErrorLine_ReportsAccurateLineIndex() {
		Assert.Equal((ushort)256, ChipLimitHelper.ComputeOverflowErrorLine(300, ChipSpecRegistry.Ic08));
		Assert.Equal((ushort)9, ChipLimitHelper.ComputeOverflowErrorLine(10, ChipSpecRegistry.Ic08));
		Assert.Equal((ushort)0, ChipLimitHelper.ComputeOverflowErrorLine(0, ChipSpecRegistry.Ic08));
		Assert.Equal((ushort)0, ChipLimitHelper.ComputeOverflowErrorLine(10, null));
	}

	/// <summary>
	/// Verifies active housing power draw scales by each chip's wattage delta relative to the vanilla IC10 baseline.
	/// </summary>
	[Fact]
	public void ComputeAdjustedPower_ScalesRelativeToVanillaHousing() {
		Assert.Equal(0f, ChipLimitHelper.ComputeAdjustedPower(0f, ChipSpecRegistry.Ic1X));
		Assert.Equal(35f, ChipLimitHelper.ComputeAdjustedPower(50f, ChipSpecRegistry.Ic08));
		Assert.Equal(50f, ChipLimitHelper.ComputeAdjustedPower(50f, ChipSpecRegistry.Ic10));
		Assert.Equal(220f, ChipLimitHelper.ComputeAdjustedPower(50f, ChipSpecRegistry.Ic1X));
		// Vanilla IC10 preserves low-wattage base power without clamping up.
		Assert.Equal(0.5f, ChipLimitHelper.ComputeAdjustedPower(0.5f, ChipSpecRegistry.Ic10));
		// Higher-base device (for example, 100 W) applies the delta cleanly.
		Assert.Equal(85f, ChipLimitHelper.ComputeAdjustedPower(100f, ChipSpecRegistry.Ic08));
		Assert.Equal(270f, ChipLimitHelper.ComputeAdjustedPower(100f, ChipSpecRegistry.Ic1X));
		// Never drops below 1 W when active for a custom chip.
		Assert.Equal(1f, ChipLimitHelper.ComputeAdjustedPower(10f, ChipSpecRegistry.Ic08));
	}

	/// <summary>
	/// Verifies battery-powered holder drain scales proportionally relative to the vanilla 2.5 J/tick (5 W) IC10 draw.
	/// </summary>
	[Fact]
	public void ComputeBatteryDrainPerTick_ScalesProportionallyToChipWattage() {
		Assert.Equal(2.5f, ChipLimitHelper.ComputeBatteryDrainPerTick(null));
		Assert.Equal(1.75f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic08), precision: 3);
		Assert.Equal(2.5f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic10), precision: 3);
		Assert.Equal(3.75f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic8S), precision: 3);
		Assert.Equal(5.5f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic1S), precision: 3);
		Assert.Equal(7.5f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic2S), precision: 3);
		Assert.Equal(11.0f, ChipLimitHelper.ComputeBatteryDrainPerTick(ChipSpecRegistry.Ic1X), precision: 3);
	}

	/// <summary>
	/// Verifies post-tick battery charge adjustment handles normal drain, low-charge clamping,
	/// concurrent charge changes, and skipped ticks.
	/// </summary>
	[Fact]
	public void ComputePostTickBatteryCharge_HandlesAllEdgeCases() {
		// Normal IC1X drain (11 J/tick): 100 -> 97.5 (vanilla) -> 89.0 (adjusted).
		Assert.Equal(89.0f, ChipLimitHelper.ComputePostTickBatteryCharge(100f, 97.5f, 11.0f), precision: 3);
		// Normal IC08 drain (1.75 J/tick): 100 -> 97.5 (vanilla) -> 98.25 (adjusted).
		Assert.Equal(98.25f, ChipLimitHelper.ComputePostTickBatteryCharge(100f, 97.5f, 1.75f), precision: 3);
		// Near-empty battery (2.0 J) with IC08 (1.75 J): vanilla clamps to 0, adjusted restores 0.25 J.
		Assert.Equal(0.25f, ChipLimitHelper.ComputePostTickBatteryCharge(2.0f, 0f, 1.75f), precision: 3);
		// Near-empty battery (1.0 J) with IC08 (1.75 J): clamps cleanly at 0 J.
		Assert.Equal(0f, ChipLimitHelper.ComputePostTickBatteryCharge(1.0f, 0f, 1.75f), precision: 3);
		// Preserves an extra 10 J concurrent drain applied during Execute().
		Assert.Equal(88.25f, ChipLimitHelper.ComputePostTickBatteryCharge(100f, 87.5f, 1.75f), precision: 3);
		// Skipped tick (no vanilla deduction) leaves battery untouched.
		Assert.Equal(50f, ChipLimitHelper.ComputePostTickBatteryCharge(50f, 50f, 11.0f), precision: 3);
		Assert.Equal(50f, ChipLimitHelper.ComputePostTickBatteryCharge(float.NaN, 50f, 11.0f), precision: 3);
	}

	[Fact]
	public void AllSpecs_MatchSharedIc10ChipProfileCatalogue() {
		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			Assert.True(Stationeers.Compiler.Ic10ChipProfile.TryParse(spec.ShortCode, out var shared));
			Assert.Same(shared, spec.Profile);
			Assert.Equal(shared.MaxLines, spec.MaxLines);
			Assert.Equal(shared.MaxBytes, spec.MaxBytes);
			Assert.Equal(shared.OpsPerTick, spec.OpsPerTick);
			Assert.Equal(shared.StackSize, spec.StackSize);
		}
	}
}
