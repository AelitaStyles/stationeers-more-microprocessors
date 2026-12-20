// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using Assets.Scripts;
using Assets.Scripts.Localization2;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Electrical;
using Assets.Scripts.Objects.Items;
using Assets.Scripts.Objects.Motherboards;
using Assets.Scripts.UI;
using Assets.Scripts.Util;
using HarmonyLib;
using Stationeers.ModKit;
using Stationeers.PrefabKit;
using TMPro;
using UnityEngine;

namespace MoreMicroprocessors;

/// <summary>
/// Adapts the vanilla <see cref="InputSourceCode"/> editor UI to the currently selected chip's
/// line and byte limits when <c>StationeersIC10Editor</c> is not installed.
/// </summary>
internal static class InputSourceCodePatches {
	private static readonly List<EditorLineOfCode> PooledLines = new();
	private static ChipSpec _activeSpec = ChipSpecRegistry.Ic10;

	/// <summary>
	/// Clears cached pooled editor rows on plugin shutdown or scene reset.
	/// </summary>
	public static void ClearSessionState() {
		foreach (EditorLineOfCode row in PooledLines.Where(r => r != null)) {
			Object.Destroy(row.gameObject);
		}
		PooledLines.Clear();
		_activeSpec = ChipSpecRegistry.Ic10;
	}

	/// <summary>
	/// Returns the active editor's current maximum line count, falling back to the selected chip spec.
	/// </summary>
	internal static int GetActiveMaxLines() {
		InputSourceCode instance = InputSourceCode.Instance;
		if (instance != null && instance.LinesOfCode != null && instance.LinesOfCode.Count > 0) {
			return instance.LinesOfCode.Count;
		}
		return _activeSpec?.MaxLines ?? ChipSpecRegistry.Ic10.MaxLines;
	}

	/// <summary>
	/// Returns the zero-based index of the last valid line in the active editor.
	/// </summary>
	internal static int GetActiveLastLineIndex() {
		return GetActiveMaxLines() - 1;
	}

	/// <summary>
	/// Resizes the vanilla code editor row list whenever the input panel opens for a selected chip.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.ShowInputPanel))]
	private static class ShowInputPanelPatch {
		/// <summary>
		/// Detects the active chip and resizes the editor rows before the panel becomes visible.
		/// </summary>
		[HarmonyPrefix]
		private static void Prefix() {
			if (Ic10EditorCompat.IsInstalled || PrefabRegistryHelper.IsHeadless) {
				return;
			}

			InputSourceCode instance = InputSourceCode.Instance;
			if (instance == null) {
				return;
			}

			_activeSpec = ResolveSelectedSpec(instance);
			ResizeEditorLines(instance, _activeSpec.MaxLines);
		}

		/// <summary>
		/// Resolves the <see cref="ChipSpec"/> for the chip currently selected in the computer's motherboard dropdown.
		/// </summary>
		private static ChipSpec ResolveSelectedSpec(InputSourceCode editor) {
			ProgrammableChipMotherboard pcm = editor == null ? null : editor.PCM;
			if (pcm != null && pcm._circuitHolders != null && pcm._dropdown != null) {
				int idx = pcm._dropdown.SelectedIndex;
				if (idx >= 0 && idx < pcm._circuitHolders.Count) {
					ProgrammableChip chip = CircuitHolderHelper.GetChip(pcm._circuitHolders[idx]);
					ChipSpec spec = ChipSpecRegistry.GetSpec(chip);
					if (spec != null) {
						return spec;
					}
				}
			}
			return ChipSpecRegistry.Ic10;
		}

		/// <summary>
		/// Expands or shrinks the editor's visible line rows to <paramref name="targetLines"/> using a local pool.
		/// </summary>
		private static void ResizeEditorLines(InputSourceCode editor, int targetLines) {
			if (editor == null || editor.LinesOfCode == null || editor.LineOfCodePrefab == null || editor.LineParent == null) {
				return;
			}

			PruneDestroyedPooledLines();
			ExpandEditorLines(editor, targetLines);
			ShrinkEditorLines(editor, targetLines);
			EnsureCurrentLineValid(editor);
		}

		/// <summary>
		/// Removes any destroyed Unity objects from the local editor row pool.
		/// </summary>
		private static void PruneDestroyedPooledLines() {
			for (int i = PooledLines.Count - 1; i >= 0; i--) {
				if (PooledLines[i] == null) {
					PooledLines.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Appends pooled or newly instantiated rows until the editor reaches <paramref name="targetLines"/>.
		/// </summary>
		private static void ExpandEditorLines(InputSourceCode editor, int targetLines) {
			while (editor.LinesOfCode.Count < targetLines) {
				int index = editor.LinesOfCode.Count;
				EditorLineOfCode row = AcquireOrCreateLine(editor);
				row.LineNumber.text = $"{index}.";
				row.name = $"~LineOfCode_{index}";
				row.InputField.text = string.Empty;
				editor.LinesOfCode.Add(row);
			}
		}

		/// <summary>
		/// Reclaims a pooled editor line row or instantiates a fresh one when the pool is empty.
		/// </summary>
		private static EditorLineOfCode AcquireOrCreateLine(InputSourceCode editor) {
			if (PooledLines.Count > 0) {
				int last = PooledLines.Count - 1;
				EditorLineOfCode pooled = PooledLines[last];
				PooledLines.RemoveAt(last);
				pooled.gameObject.SetActive(true);
				pooled.RectTransform.SetAsLastSibling();
				return pooled;
			}

			EditorLineOfCode row = Object.Instantiate(editor.LineOfCodePrefab, editor.LineParent);
			row.Parent = editor;
			TMP_InputField inputField = row.GetComponent<TMP_InputField>();
			if (inputField != null) {
				inputField.characterLimit = InputSourceCode.LINE_LENGTH_LIMIT;
			}
			return row;
		}

		/// <summary>
		/// Moves surplus rows past <paramref name="targetLines"/> into the inactive pool.
		/// </summary>
		private static void ShrinkEditorLines(InputSourceCode editor, int targetLines) {
			while (editor.LinesOfCode.Count > targetLines) {
				int last = editor.LinesOfCode.Count - 1;
				EditorLineOfCode row = editor.LinesOfCode[last];
				editor.LinesOfCode.RemoveAt(last);
				if (row != null) {
					row.InputField.text = string.Empty;
					row.gameObject.SetActive(false);
					PooledLines.Add(row);
				}
			}
		}

		/// <summary>
		/// Resets <see cref="EditorLineOfCode.CurrentLine"/> to row zero if the previous selection was removed.
		/// </summary>
		private static void EnsureCurrentLineValid(InputSourceCode editor) {
			if (editor.LinesOfCode.Count > 0 && (EditorLineOfCode.CurrentLine == null || !editor.LinesOfCode.Contains(EditorLineOfCode.CurrentLine))) {
				EditorLineOfCode.CurrentLine = editor.LinesOfCode[0];
			}
		}
	}

	/// <summary>
	/// Replaces vanilla's fixed byte truncation in <see cref="InputSourceCode.Copy"/> with the active chip's byte limit.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.Copy))]
	private static class CopyPatch {
		/// <summary>
		/// Concatenates editor lines and clamps output to the selected chip's <see cref="ChipSpec.MaxBytes"/>.
		/// </summary>
		[HarmonyPrefix]
		private static bool Prefix(ref string __result) {
			if (Ic10EditorCompat.IsInstalled || PrefabRegistryHelper.IsHeadless) {
				return true;
			}

			InputSourceCode instance = InputSourceCode.Instance;
			if (instance == null || instance.LinesOfCode == null) {
				return true;
			}

			int maxBytes = _activeSpec?.MaxBytes ?? ChipSpecRegistry.Ic10.MaxBytes;
			__result = BuildClampedSource(instance.LinesOfCode, maxBytes);
			return false;
		}

		/// <summary>
		/// Joins non-null editor lines, applies ASCII parsing, and clamps the resulting text to <paramref name="maxBytes"/>.
		/// </summary>
		private static string BuildClampedSource(List<EditorLineOfCode> lines, int maxBytes) {
			StringBuilder sb = new();
			foreach (EditorLineOfCode item in lines) {
				if (item == null || item.InputField == null) {
					continue;
				}
				sb.AppendLine(AsciiString.ParseLine(item.InputField.text, InputSourceCode.LINE_LENGTH_LIMIT));
			}

			string text = sb.ToString();
			if (text.Length > maxBytes) {
				text = text.Substring(0, maxBytes);
			}
			return text.TrimEnd();
		}
	}

	/// <summary>
	/// Updates the editor's file-size indicator and submit button state against the active chip's byte limit.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.UpdateFileSize))]
	private static class UpdateFileSizePatch {
		/// <summary>
		/// Refreshes the displayed byte budget and disables submission when the script exceeds the chip limit.
		/// </summary>
		[HarmonyPostfix]
		private static void Postfix(InputSourceCode __instance) {
			if (Ic10EditorCompat.IsInstalled || PrefabRegistryHelper.IsHeadless || __instance == null) {
				return;
			}

			int maxBytes = _activeSpec?.MaxBytes ?? ChipSpecRegistry.Ic10.MaxBytes;
			int fileSize = __instance._fileSize;

			if (__instance.SizeText != null) {
				__instance.SizeText.text = GameStrings.CodeEditorFileSize.AsString(
					StringManager.Get(fileSize),
					StringManager.Get(maxBytes)
				);
				__instance.SizeText.color = fileSize > maxBytes ? Color.red : Color.white;
			}

			if (__instance.SubmitButton != null) {
				__instance.SubmitButton.interactable = fileSize <= maxBytes;
			}
		}
	}

	/// <summary>
	/// Replaces the hardcoded 127 last-line index in <see cref="InputSourceCode.HandleInput"/> with a dynamic lookup.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.HandleInput))]
	private static class HandleInputTranspiler {
		/// <summary>
		/// Rewrites constant <c>127</c> loads to call <see cref="GetActiveLastLineIndex"/>.
		/// </summary>
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
			var getLastIndex = AccessTools.Method(typeof(InputSourceCodePatches), nameof(GetActiveLastLineIndex));
			foreach (CodeInstruction code in instructions) {
				if (code.LoadsConstant(127)) {
					code.opcode = OpCodes.Call;
					code.operand = getLastIndex;
				}
				yield return code;
			}
		}
	}

	/// <summary>
	/// Replaces the hardcoded 128 line-count bound in <see cref="InputSourceCode.RemoveLine"/> with a dynamic lookup.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.RemoveLine))]
	private static class RemoveLineTranspiler {
		/// <summary>
		/// Rewrites constant <c>128</c> loads to call <see cref="GetActiveMaxLines"/>.
		/// </summary>
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
			var getMaxLines = AccessTools.Method(typeof(InputSourceCodePatches), nameof(GetActiveMaxLines));
			foreach (CodeInstruction code in instructions) {
				if (code.LoadsConstant(128)) {
					code.opcode = OpCodes.Call;
					code.operand = getMaxLines;
				}
				yield return code;
			}
		}
	}
}
