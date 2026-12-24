// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Reflection;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Stationeers.PrefabKit;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Clones vanilla <c>ItemIntegratedCircuit10</c> into the six custom microprocessor prefabs,
/// applies optional custom embedded meshes (falling back to HSV-tinted placeholders),
/// registers Stationpedia localisation, and injects Electronics Printer recipes.
/// </summary>
internal static class ChipPrefabRegistrar {
	private static readonly EmbeddedAssetPack AssetPack = new(
		Assembly.GetExecutingAssembly(),
		"MoreMicroprocessors.Assets."
	);

	private static bool _prefabsRegistered;

	/// <summary>
	/// Registers all custom microprocessor prefabs, localisation, Stationpedia guide, and Electronics Printer recipes.
	/// Safe to call repeatedly; latches only once vanilla <c>ItemIntegratedCircuit10</c> is loaded.
	/// </summary>
	public static void Register() {
		ChipSpecRegistry.EnsureHashesInitialised();

		try {
			RegisterLocalisations();
			ChipStationpediaRegistrar.Register();
			DelightfulDiegeticsCompat.RegisterAllChipLimits();

			if (!_prefabsRegistered && RegisterCustomPrefabs()) {
				_prefabsRegistered = true;
			}

			ChipRecipeRegistrar.RegisterRecipes();
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogError($"Failed to register microprocessor prefabs: {ex}");
		}
	}

	/// <summary>
	/// Re-attempts localisation and Electronics Printer recipe injection once XML data files finish loading.
	/// </summary>
	public static void EnsureRecipesRegistered() {
		try {
			RegisterLocalisations();
			DelightfulDiegeticsCompat.RegisterAllChipLimits();
			ChipRecipeRegistrar.RegisterRecipes();
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogError($"Failed to inject Electronics Printer recipes: {ex}");
		}
	}

	/// <summary>
	/// Clears prefab registration caches on <c>Prefab.Clear</c>.
	/// </summary>
	public static void ResetPrefabs() {
		_prefabsRegistered = false;
		DelightfulDiegeticsCompat.Reset();
		PrefabCloneHelper.Reset();
	}

	/// <summary>
	/// Unloads the embedded asset pack and clears caches on plugin shutdown.
	/// </summary>
	public static void Shutdown() {
		ResetPrefabs();
		PrefabLocalization.Reset();
		PrefabStationpedia.Reset();
		AssetPack.Unload();
	}

	/// <summary>
	/// Registers display names and descriptions for all microprocessors (including the vanilla IC10).
	/// </summary>
	private static void RegisterLocalisations() {
		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			int hash = Animator.StringToHash(spec.PrefabName);
			PrefabLocalization.RegisterThing(hash, spec.DisplayName, spec.BuildDescription());
		}
	}

	/// <summary>
	/// Clones <c>ItemIntegratedCircuit10</c> into each custom chip prefab and applies custom models or fallback tints.
	/// Returns <c>true</c> when vanilla prefabs are ready and cloning ran; <c>false</c> to retry later.
	/// </summary>
	private static bool RegisterCustomPrefabs() {
		ProgrammableChip vanillaSource = Prefab.Find<ProgrammableChip>(ChipSpecRegistry.VanillaIc10PrefabName);
		if (vanillaSource == null || Prefab.PrefabsGameObject == null) {
			return false;
		}

		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			if (!spec.IsVanilla) {
				RegisterCustomPrefab(spec, vanillaSource);
			}
		}

		return true;
	}

	/// <summary>
	/// Clones <paramref name="vanillaSource"/> for a single custom chip specification if not already registered.
	/// </summary>
	private static void RegisterCustomPrefab(ChipSpec spec, ProgrammableChip vanillaSource) {
		int prefabHash = Animator.StringToHash(spec.PrefabName);
		if (Prefab.Find<ProgrammableChip>(spec.PrefabName) != null) {
			return;
		}

		GameObject customModel = !PrefabRegistryHelper.IsHeadless
			? AssetPack.LoadModel(spec.BundleAssetCandidates)
			: null;

		MachineTier tier = ChipRecipeRegistrar.GetMachineTier(spec.Tier);
		float? accentHue = customModel == null ? spec.FallbackAccentHue : null;

		ProgrammableChip cloned = PrefabCloneHelper.CloneAndRegister<ProgrammableChip>(
			sourceName: ChipSpecRegistry.VanillaIc10PrefabName,
			prefabName: spec.PrefabName,
			prefabHash: prefabHash,
			displayName: spec.DisplayName,
			targetAccentHue: accentHue,
			thumbnailName: $"{spec.PrefabName}_Thumb",
			generatedThumbnail: out _,
			configure: chip => ApplyBundleModel(chip, customModel, vanillaSource),
			tier: tier,
			thumbnailViewDir: new Vector3(0.52f, 0.34f, 0.78f),
			thumbnailRollDeg: -32f,
			thumbnailSize: 512
		);

		if (cloned == null) {
			MoreMicroprocessorsPlugin.Log?.LogWarning($"Failed to clone prefab for {spec.PrefabName}.");
			return;
		}

		MoreMicroprocessorsPlugin.Log?.LogInfo(
			$"Registered {spec.ShortCode} ({spec.PrefabName}, {spec.MaxLines}L/{spec.MaxBytes}B, {spec.OpsPerTick} ops/tick, {spec.StackSize} stack, {spec.PowerWatts:0}W)"
				+ GetVisualSourceTag(customModel)
		);
	}

	/// <summary>Returns a concise log tag describing which visual representation was applied to a cloned chip.</summary>
	private static string GetVisualSourceTag(GameObject customModel) {
		if (PrefabRegistryHelper.IsHeadless) {
			return " [headless]";
		}
		return customModel != null ? " [custom model]" : " [tinted placeholder]";
	}

	/// <summary>
	/// Instantiates a custom embedded model onto a cloned chip when running on a client with a valid model asset.
	/// </summary>
	private static void ApplyBundleModel(ProgrammableChip chip, GameObject customModel, ProgrammableChip vanillaSource) {
		if (customModel == null || PrefabRegistryHelper.IsHeadless) {
			return;
		}

		PrefabMaterialHelper.InstantiateBundleModel(
			chip,
			customModel,
			vanillaSource,
			eulerCorrection: new Vector3(180f, 0f, 180f),
			alignToVanillaBounds: true
		);
	}
}
