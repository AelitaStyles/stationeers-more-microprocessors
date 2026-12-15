// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LaunchPadBooster;
using LaunchPadBooster.Networking;
using Stationeers.ModKit;
using StationeersMods.Interface;
using ThisAssembly;

namespace MoreMicroprocessors;

/// <summary>
/// BepInEx plugin entry point for More Microprocessors.
/// </summary>
[StationeersMod(PluginGuid, PluginName, PluginVersion)]
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class MoreMicroprocessorsPlugin : BaseUnityPlugin {
	public const string PluginGuid = ModInfo.AssemblyGuid;
	public const string PluginName = ModInfo.AssemblyName;
	public const string PluginVersion = ModInfo.Version;
	public const string PluginVersionGit = ModInfo.VersionGit;
	public static readonly string PluginBuildTime =
		ThingLifetime.ParseBuildTime(ModInfo.BuiltTime)
			.ToLocalTime()
			.ToString("o", CultureInfo.InvariantCulture);
	internal static ManualLogSource Log { get; private set; }
	internal static Mod BoosterMod { get; private set; }
	internal static Harmony HarmonyInstance { get; private set; }
	internal static ModLifecycle Lifecycle { get; } = new();

	/// <summary>
	/// Initialises logging, LaunchPadBooster registration, lifecycle hooks, and Harmony patches.
	/// </summary>
	private void Awake() {
		Log = Logger;

		try {
			Log.LogInfo(
				$"Awake (Guid: {PluginGuid}, Version: {PluginVersionGit}, BuildTime: {PluginBuildTime})"
			);

			ChipSpecRegistry.EnsureHashesInitialised();

			BoosterMod = new Mod(PluginGuid, PluginVersion);
			BoosterMod.Networking.Required = true;
			BoosterMod.Networking.VersionValidator = VersionValidators.SameMinor(BoosterMod);

			Lifecycle.Clear();
			Lifecycle.OnPrefabsLoaded(ChipPrefabRegistrar.Register);
			Lifecycle.OnAfterLoadDataFiles(ChipPrefabRegistrar.EnsureRecipesRegistered);
			Lifecycle.OnClearWorld(ProgrammableChipPatches.ClearSessionState);
			Lifecycle.OnClearWorld(InputSourceCodePatches.ClearSessionState);
			Lifecycle.OnClearPrefabs(ChipPrefabRegistrar.ResetPrefabs);
			Lifecycle.OnShutdown(() => {
				ProgrammableChipPatches.ClearSessionState();
				InputSourceCodePatches.ClearSessionState();
				ChipPrefabRegistrar.Shutdown();
				Ic10EditorCompat.Dispose();
				DelightfulDiegeticsCompat.Dispose();
			});

			HarmonyInstance = new Harmony(PluginGuid);
			HarmonyInstance.PatchAll();
			Lifecycle.Patch(HarmonyInstance, ex => Log?.LogError($"Error during lifecycle callback: {ex}"));
		} catch (Exception ex) {
			Log.LogError($"Error during Awake: {ex}");
		}
	}

	/// <summary>
	/// Releases runtime state and Harmony patches when the plugin unloads.
	/// </summary>
	private void OnDestroy() {
		Log.LogInfo($"OnDestroy (Version: {PluginVersionGit})");
		Lifecycle.RunShutdown(ex => Log?.LogError($"Error during OnDestroy: {ex}"));
		Lifecycle.Clear();
		HarmonyInstance?.UnpatchSelf();
		HarmonyInstance = null;
	}
}
