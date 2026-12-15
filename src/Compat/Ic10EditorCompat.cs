// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Stationeers.ModKit;

namespace MoreMicroprocessors;

/// <summary>
/// Cached soft-reflection detector for <c>StationeersIC10Editor</c> (zero compile-time dependency).
/// When installed, our vanilla <c>InputSourceCode</c> UI patches stand down automatically so there
/// are no Harmony conflicts; per-chip limits remain enforced inside <c>ProgrammableChip.SetSourceCode</c>.
/// </summary>
internal static class Ic10EditorCompat {
	private static readonly SoftTypeProbe PluginProbe = new("StationeersIC10Editor.IC10EditorPlugin");

	/// <summary><c>true</c> when <c>StationeersIC10Editor</c> is loaded in the current session.</summary>
	public static bool IsInstalled => PluginProbe.IsPresent;

	/// <summary>Disposes the assembly probe and resets cached state on plugin shutdown.</summary>
	public static void Dispose() => PluginProbe.Dispose();
}
