// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LaunchPadBooster;
using LaunchPadBooster.Networking;
using Stationeers.ModKit;
using Stationeers.PrefabKit;
using StationeersMods.Interface;
using ThisAssembly;

namespace MoreMicroprocessors;

/// <summary>
/// BepInEx plugin entry point for More Microprocessors.
/// </summary>
[StationeersMod(PluginGuid, PluginName, PluginVersion)]
[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class MoreMicroprocessorsPlugin : BaseUnityPlugin {
	/// <summary>Unique BepInEx / LaunchPad plugin GUID.</summary>
	public const string PluginGuid = ModInfo.AssemblyGuid;

	/// <summary>Human-readable mod name.</summary>
	public const string PluginName = ModInfo.AssemblyName;

	/// <summary>Semantic version string stamped from git tags.</summary>
	public const string PluginVersion = ModInfo.Version;

	/// <summary>Full git-describe version string including commit hash and dirty state.</summary>
	public const string PluginVersionGit = ModInfo.VersionGit;

	/// <summary>ISO-8601 local build timestamp.</summary>
	public static readonly string PluginBuildTime = ThingLifetime.FormatLocalBuildTime(ModInfo.BuiltTime);

	/// <summary>BepInEx log source bound during <see cref="Awake"/>.</summary>
	internal static ManualLogSource Log { get; private set; }

	/// <summary>LaunchPadBooster mod handle declaring multiplayer requirements.</summary>
	internal static Mod BoosterMod { get; private set; }

	/// <summary>Harmony instance owning this mod's patches.</summary>
	internal static Harmony HarmonyInstance { get; private set; }

	/// <summary>Registry of world, prefab, and shutdown lifecycle callbacks.</summary>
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
			Lifecycle.OnBeforePopulateInputPrefabs(ChipPrefabRegistrar.Register);
			Lifecycle.OnInputPrefabsPopulated(PrefabThumbnailRenderer.SyncAllInputPrefabsThumbnails);
			Lifecycle.OnBeforeStationpediaInitialize(ChipPrefabRegistrar.Register);
			Lifecycle.OnAfterLoadDataFiles(ChipPrefabRegistrar.EnsureRecipesRegistered);
			Lifecycle.OnGenerateRecipeList(ChipRecipeRegistrar.HandleGenerateRecipeList);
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
		Logger?.LogInfo($"OnDestroy (Version: {PluginVersionGit})");
		Lifecycle.RunShutdown(ex => Logger?.LogError($"Error during OnDestroy: {ex}"));
		Lifecycle.Clear();
		HarmonyInstance?.UnpatchSelf();
		HarmonyInstance = null;
	}
}
