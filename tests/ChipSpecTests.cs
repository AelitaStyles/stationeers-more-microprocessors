// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Linq;
using MoreMicroprocessors;
using Xunit;

namespace MoreMicroprocessors.Tests;

/// <summary>
/// Unit tests covering the microprocessor catalogue, source-limit validation, and power-scaling math.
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
	/// Verifies line and byte limit overruns are rejected with messages naming the chip model and counts.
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
		// Higher-base device (e.g. 100 W) applies the delta cleanly.
		Assert.Equal(85f, ChipLimitHelper.ComputeAdjustedPower(100f, ChipSpecRegistry.Ic08));
		Assert.Equal(270f, ChipLimitHelper.ComputeAdjustedPower(100f, ChipSpecRegistry.Ic1X));
		// Never drops below 1 W when active.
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
}
