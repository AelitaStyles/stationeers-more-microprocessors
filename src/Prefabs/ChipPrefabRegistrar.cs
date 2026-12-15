// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System;
using System.Reflection;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Util;
using Reagents;
using Stationeers.PrefabKit;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Clones vanilla <c>ItemIntegratedCircuit10</c> into the six new microprocessor prefabs,
/// applies optional custom AssetBundle meshes (falling back to HSV-tinted placeholders),
/// registers Stationpedia localisation, and injects Electronics Printer recipes.
/// </summary>
internal static class ChipPrefabRegistrar {
	private const string BundleName = "moremicroprocessors";
	private const string BundleResourceName = "MoreMicroprocessors.Assets.moremicroprocessors.assets";

	private static readonly EmbeddedBundleHandle BundleHandle = new(
		Assembly.GetExecutingAssembly(),
		BundleName,
		BundleResourceName
	);

	private static bool _prefabsRegistered;

	/// <summary>
	/// Registers all custom microprocessor prefabs, localisation, and Electronics Printer recipes.
	/// Safe to call repeatedly; idempotent per prefab-load cycle.
	/// </summary>
	public static void Register() {
		ChipSpecRegistry.EnsureHashesInitialised();

		try {
			RegisterLocalizations();
			StationpediaPatches.Register();
			DelightfulDiegeticsCompat.RegisterAllChipLimits();

			if (!_prefabsRegistered) {
				_prefabsRegistered = true;
				RegisterCustomPrefabs();
			}

			RegisterRecipes();
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogError($"Failed to register microprocessor prefabs: {ex}");
		}
	}

	/// <summary>
	/// Re-attempts Electronics Printer recipe injection once XML data files finish loading.
	/// </summary>
	public static void EnsureRecipesRegistered() {
		try {
			RegisterLocalizations();
			RegisterRecipes();
		} catch (Exception ex) {
			MoreMicroprocessorsPlugin.Log?.LogError($"Failed to inject Electronics Printer recipes: {ex}");
		}
	}

	/// <summary>
	/// Clears prefab registration caches on <c>Prefab.Clear</c>.
	/// </summary>
	public static void ResetPrefabs() {
		_prefabsRegistered = false;
		PrefabCloneHelper.Reset();
	}

	/// <summary>
	/// Releases the embedded AssetBundle handle and caches on plugin shutdown.
	/// </summary>
	public static void Shutdown() {
		ResetPrefabs();
		PrefabLocalization.Reset();
		PrefabStationpedia.Reset();
		BundleHandle.Unload(unloadAllLoadedObjects: true);
	}

	private static void RegisterLocalizations() {
		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			int hash = Animator.StringToHash(spec.PrefabName);
			PrefabLocalization.RegisterThing(hash, spec.DisplayName, spec.BuildDescription());
		}
	}

	private static void RegisterCustomPrefabs() {
		ProgrammableChip vanillaSource = Prefab.Find<ProgrammableChip>(ChipSpecRegistry.VanillaIc10PrefabName);
		if (vanillaSource == null) {
			MoreMicroprocessorsPlugin.Log?.LogWarning(
				$"Could not find {ChipSpecRegistry.VanillaIc10PrefabName}; skipping custom chip registration."
			);
			return;
		}

		bool hasBundle = !PrefabRegistryHelper.IsHeadless
			&& BundleHandle.Load(
				msg => MoreMicroprocessorsPlugin.Log?.LogInfo(msg),
				msg => MoreMicroprocessorsPlugin.Log?.LogWarning(msg)
			) != null;

		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			if (spec.IsVanilla) {
				continue;
			}

			int prefabHash = Animator.StringToHash(spec.PrefabName);
			if (Prefab.Find<ProgrammableChip>(spec.PrefabName) != null) {
				continue;
			}

			GameObject customModel = hasBundle
				? BundleHandle.FindAsset(spec.BundleAssetCandidates)
				: null;

			MachineTier tier = GetMachineTier(spec.Tier);
			float? accentHue = customModel == null ? spec.FallbackAccentHue : null;

			ProgrammableChip cloned = PrefabCloneHelper.CloneAndRegister<ProgrammableChip>(
				sourceName: ChipSpecRegistry.VanillaIc10PrefabName,
				prefabName: spec.PrefabName,
				prefabHash: prefabHash,
				displayName: spec.DisplayName,
				targetAccentHue: accentHue,
				thumbnailName: $"{spec.PrefabName}_Thumb",
				generatedThumbnail: out _,
				configure: chip => {
					if (customModel != null && !PrefabRegistryHelper.IsHeadless) {
						PrefabMaterialHelper.InstantiateBundleModel(
							chip,
							customModel,
							vanillaSource,
							eulerCorrection: new Vector3(90f, 0f, 0f),
							alignToVanillaBounds: true
						);
					}
				},
				tier: tier,
				thumbnailViewDir: new Vector3(0.52f, 0.34f, 0.78f),
				thumbnailRollDeg: -32f,
				thumbnailSize: 512
			);

			if (cloned == null) {
				MoreMicroprocessorsPlugin.Log?.LogWarning($"Failed to clone prefab for {spec.PrefabName}.");
				continue;
			}

			MoreMicroprocessorsPlugin.Log?.LogInfo(
				$"Registered {spec.ShortCode} ({spec.PrefabName}, {spec.MaxLines}L/{spec.MaxBytes}B, {spec.OpsPerTick} ops/tick, {spec.StackSize} stack, {spec.PowerWatts:0}W)"
					+ (customModel != null ? " [custom bundle model]" : " [tinted placeholder]")
			);
		}
	}

	private static void RegisterRecipes() {
		DynamicThingRecipeComparable printerRecipes = ElectronicsPrinter.RecipeComparable;
		if (printerRecipes == null) {
			return;
		}

		bool anyAdded = false;
		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			if (spec.IsVanilla) {
				continue;
			}

			if (!TryBuildRecipe(spec, out Recipe recipe)) {
				continue;
			}

			MachineTier tier = GetMachineTier(spec.Tier);
			if (PrefabRecipeHelper.TryInjectRecipe(printerRecipes, spec.PrefabName, recipe, tier, refreshList: false)) {
				anyAdded = true;
			}
		}

		if (anyAdded) {
			printerRecipes.GenerateRecipieList();
		}
	}

	private static MachineTier GetMachineTier(ChipTier tier) {
		return tier == ChipTier.High || tier == ChipTier.Ultra
			? MachineTier.TierTwo
			: MachineTier.TierOne;
	}

	private static bool TryBuildRecipe(ChipSpec spec, out Recipe recipe) {
		if (spec == ChipSpecRegistry.Ic08) {
			recipe = new Recipe {
				Time = 20f,
				Energy = 2000f,
				Iron = 5f,
				Copper = 10f,
				Gold = 5f
			};
			return true;
		}

		if (spec == ChipSpecRegistry.Ic8S) {
			recipe = new Recipe {
				Time = 45f,
				Energy = 4500f,
				Gold = 8f,
				Steel = 4f,
				Electrum = 6f,
				Solder = 2f,
				Silicon = 4f
			};
			return true;
		}

		if (spec == ChipSpecRegistry.Ic20) {
			recipe = new Recipe {
				Time = 60f,
				Energy = 6000f,
				Gold = 12f,
				Electrum = 6f,
				Constantan = 6f,
				Silicon = 4f,
				Solder = 4f
			};
			return true;
		}

		if (spec == ChipSpecRegistry.Ic1S) {
			recipe = new Recipe {
				Time = 60f,
				Energy = 6000f,
				Gold = 12f,
				Electrum = 6f,
				Invar = 6f,
				Silicon = 4f,
				Solder = 4f
			};
			return true;
		}

		if (spec == ChipSpecRegistry.Ic2S) {
			recipe = new Recipe {
				Time = 80f,
				Energy = 8000f,
				Gold = 15f,
				Electrum = 8f,
				Inconel = 6f,
				Astroloy = 4f,
				Silicon = 6f
			};
			return true;
		}

		if (spec == ChipSpecRegistry.Ic1X) {
			recipe = new Recipe {
				Time = 90f,
				Energy = 10000f,
				Gold = 15f,
				Electrum = 8f,
				Stellite = 6f,
				Waspaloy = 4f,
				Silicon = 6f
			};
			return true;
		}

		recipe = default;
		return false;
	}
}
