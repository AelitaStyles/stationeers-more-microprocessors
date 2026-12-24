// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using Stationeers.PrefabKit;

namespace MoreMicroprocessors;

/// <summary>
/// Registers the Recatek Microprocessors comparison guide via <see cref="PrefabStationpedia"/>.
/// </summary>
internal static class ChipStationpediaRegistrar {
	/// <summary>
	/// Registers the Recatek Microprocessors Stationpedia guide page.
	/// </summary>
	public static void Register() {
		PrefabStationpedia.RegisterGuide(
			ChipSpec.ComparisonPageKey,
			"Recatek Microprocessors",
			BuildComparisonPageText,
			importantPage: true,
			sortPriority: 10
		);
	}

	/// <summary>
	/// Builds the full Stationpedia comparison article covering all seven Recatek chip models.
	/// </summary>
	private static string BuildComparisonPageText() {
		StringBuilder sb = new();
		sb.AppendLine("Recatek's {THING:ItemIntegratedCircuit10} became the off-world automation standard mostly because it was cheap enough to lose to a stray pressure wave. Naturally, Recatek's product division expanded the range in both directions, trading program capacity against execution speed from bare smelted metals up to turbine superalloys.");
		sb.AppendLine();
		sb.AppendLine("All seven models keep 18 registers (r0 to r15, sp, ra) and fit every standard programmable chip slot. Oversized scripts fail with a compile error instead of truncating, leaving your source code intact to re-import.");
		sb.AppendLine();
		sb.AppendLine("<b>Low Tier (Electronics Printer Tier 1, 256 stack)</b>");
		AppendSpecLine(sb, ChipSpecRegistry.Ic08, "Iron, Copper, Gold");
		sb.AppendLine();
		sb.AppendLine("<b>Mid Tier (Electronics Printer Tier 1, 512 stack)</b>");
		AppendSpecLine(sb, ChipSpecRegistry.Ic10, "Gold, Steel, Electrum, Solder");
		AppendSpecLine(sb, ChipSpecRegistry.Ic8S, "Gold, Steel, Electrum, Solder, Silicon");
		sb.AppendLine();
		sb.AppendLine("<b>High Tier (Electronics Printer Tier 2, 1024 stack)</b>");
		AppendSpecLine(sb, ChipSpecRegistry.Ic20, "Gold, Electrum, Constantan, Silicon, Solder");
		AppendSpecLine(sb, ChipSpecRegistry.Ic1S, "Gold, Electrum, Invar, Silicon, Solder");
		sb.AppendLine();
		sb.AppendLine("<b>Ultra Tier (Electronics Printer Tier 2, 2048 stack)</b>");
		AppendSpecLine(sb, ChipSpecRegistry.Ic2S, "Gold, Electrum, Inconel, Astroloy, Silicon");
		AppendSpecLine(sb, ChipSpecRegistry.Ic1X, "Gold, Electrum, Stellite, Waspaloy, Silicon");
		sb.AppendLine();
		sb.AppendLine("<b>Engineering Notes</b>");
		sb.AppendLine("- <b>Low Power:</b> Use {THING:ItemIntegratedCircuit08} for airlocks, lighting, and simple controllers before smelting alloys.");
		sb.AppendLine("- <b>Large Scripts:</b> Use {THING:ItemIntegratedCircuit20} or {THING:ItemIntegratedCircuit2S} for station-wide control and deep stacks.");
		sb.AppendLine("- <b>High Speed:</b> Use {THING:ItemIntegratedCircuit8S}, {THING:ItemIntegratedCircuit1S}, or {THING:ItemIntegratedCircuit1X} (\"IC10 eXtreme\") for fast loops. High-draw chips radiate more heat; cool enclosed server rooms.");
		sb.AppendLine("- <b>Non-Housing Slots:</b> Wired machines with IC slots add or subtract the chip's wattage delta from their base draw. Battery-powered holders (suits, AIMEe, tablets, toolbelts) scale their 5 W chip drain proportionally to the chip's rated wattage.");
		return sb.ToString().TrimEnd();
	}

	/// <summary>
	/// Appends a formatted summary bullet for a single chip model and its crafting materials.
	/// </summary>
	private static void AppendSpecLine(StringBuilder sb, ChipSpec spec, string materials) {
		sb.Append("- {THING:")
			.Append(spec.PrefabName)
			.Append("}: ")
			.Append(spec.MaxLines).Append(" lines, ")
			.Append(spec.MaxBytes).Append(" B, ")
			.Append(spec.OpsPerTick).Append(" ops/tick, ")
			.Append(spec.StackSize).Append(" stack, ")
			.AppendFormat(CultureInfo.InvariantCulture, "{0:0} W", spec.PowerWatts)
			.Append(" (").Append(materials).AppendLine(")");
	}
}
