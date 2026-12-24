// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Util;
using HarmonyLib;
using Reagents;
using Stationeers.PrefabKit;

namespace MoreMicroprocessors;

/// <summary>
/// Constructs and injects Tier 1 and Tier 2 Electronics Printer recipes for all custom microprocessors.
/// Hooks <see cref="DynamicThingRecipeComparable.GenerateRecipieList"/> so custom recipes are captured in
/// <c>_initialAllRecipes</c> and survive <c>RecoverRecipe</c> resets.
/// </summary>
[HarmonyPatch(typeof(DynamicThingRecipeComparable), nameof(DynamicThingRecipeComparable.GenerateRecipieList))]
internal static class ChipRecipeRegistrar {
	/// <summary>
	/// Injects missing chip recipes right before the Electronics Printer rebuilds its recipe list.
	/// </summary>
	[HarmonyPrefix]
	private static void GenerateRecipieListPrefix(DynamicThingRecipeComparable __instance) {
		if (__instance != null && __instance == ElectronicsPrinter.RecipeComparable) {
			InjectMissingRecipes(__instance);
		}
	}

	/// <summary>
	/// Injects Tier 1 and Tier 2 Electronics Printer recipes for all custom chips and refreshes the list if any were added.
	/// </summary>
	public static void RegisterRecipes() {
		DynamicThingRecipeComparable printerRecipes = ElectronicsPrinter.RecipeComparable;
		if (printerRecipes != null && InjectMissingRecipes(printerRecipes)) {
			printerRecipes.GenerateRecipieList();
		}
	}

	/// <summary>
	/// Injects any missing custom chip recipes into <paramref name="printerRecipes"/> without rebuilding the list.
	/// </summary>
	private static bool InjectMissingRecipes(DynamicThingRecipeComparable printerRecipes) {
		bool anyAdded = false;
		foreach (ChipSpec spec in ChipSpecRegistry.AllSpecs) {
			if (spec.IsVanilla || !TryBuildRecipe(spec, out Recipe recipe)) {
				continue;
			}

			MachineTier tier = GetMachineTier(spec.Tier);
			if (PrefabRecipeHelper.TryInjectRecipe(printerRecipes, spec.PrefabName, recipe, tier, refreshList: false)) {
				anyAdded = true;
			}
		}

		return anyAdded;
	}

	/// <summary>
	/// Maps a chip progression tier to the Electronics Printer tier required to fabricate it.
	/// </summary>
	public static MachineTier GetMachineTier(ChipTier tier) {
		return tier == ChipTier.High || tier == ChipTier.Ultra
			? MachineTier.TierTwo
			: MachineTier.TierOne;
	}

	/// <summary>
	/// Constructs the Electronics Printer ingredient recipe for a custom microprocessor specification.
	/// </summary>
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
