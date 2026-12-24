// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Assets.Scripts;
using Assets.Scripts.Localization2;
using Assets.Scripts.Objects.Electrical;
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
	private static Transform _poolParent;
	private static ChipSpec _activeSpec = ChipSpecRegistry.Ic10;

	/// <summary>
	/// Clears cached pooled editor rows and the inactive pool container on plugin shutdown or scene reset.
	/// </summary>
	public static void ClearSessionState() {
		foreach (EditorLineOfCode row in PooledLines.Where(r => r != null)) {
			Object.Destroy(row.gameObject);
		}
		PooledLines.Clear();
		if (_poolParent != null) {
			Object.Destroy(_poolParent.gameObject);
			_poolParent = null;
		}
		_activeSpec = ChipSpecRegistry.Ic10;
	}

	/// <summary>
	/// Returns the active editor's current maximum line count, falling back to the selected chip spec
	/// (or vanilla 128 lines when <c>StationeersIC10Editor</c> owns the editor).
	/// </summary>
	internal static int GetActiveMaxLines() {
		InputSourceCode instance = InputSourceCode.Instance;
		if (instance != null && instance.LinesOfCode != null && instance.LinesOfCode.Count > 0) {
			return instance.LinesOfCode.Count;
		}
		return Ic10EditorCompat.IsInstalled
			? InputSourceCode.MAX_LINES
			: (_activeSpec?.MaxLines ?? ChipSpecRegistry.Ic10.MaxLines);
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
			if (Ic10EditorCompat.IsInstalled
				|| PrefabRegistryHelper.IsHeadless
				|| InputSourceCode.InputState != InputPanelState.None) {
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
		/// Expands or shrinks the editor's visible line rows to <paramref name="targetLines"/> using an isolated pool.
		/// </summary>
		private static void ResizeEditorLines(InputSourceCode editor, int targetLines) {
			if (editor == null || editor.LinesOfCode == null || editor.LineOfCodePrefab == null || editor.LineParent == null) {
				return;
			}

			PruneDestroyedPooledLines(editor);
			ExpandEditorLines(editor, targetLines);
			ShrinkEditorLines(editor, targetLines);
			InputSourceCode.SortLines();
			EnsureCurrentLineValid(editor);
		}

		/// <summary>
		/// Removes any destroyed or foreign-editor Unity objects from the local editor row pool.
		/// </summary>
		private static void PruneDestroyedPooledLines(InputSourceCode editor) {
			for (int i = PooledLines.Count - 1; i >= 0; i--) {
				EditorLineOfCode row = PooledLines[i];
				if (row == null || row.Parent != editor) {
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
				if (row.LineNumber != null) {
					row.LineNumber.text = $"{index}.";
				}
				row.name = $"~LineOfCode_{index}";
				ClearLineText(row);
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
				// Reparent back into LineParent so EditorLineOfCode.GetIndex() (GetSiblingIndex) stays exact.
				pooled.RectTransform.SetParent(editor.LineParent, worldPositionStays: false);
				pooled.gameObject.SetActive(true);
				pooled.RectTransform.SetAsLastSibling();
				return pooled;
			}

			EditorLineOfCode row = Object.Instantiate(editor.LineOfCodePrefab, editor.LineParent);
			row.Parent = editor;
			TMP_InputField inputField = row.InputField != null ? row.InputField : row.GetComponent<TMP_InputField>();
			if (inputField != null) {
				inputField.characterLimit = InputSourceCode.LINE_LENGTH_LIMIT;
			}
			return row;
		}

		/// <summary>
		/// Moves surplus rows past <paramref name="targetLines"/> out of <see cref="InputSourceCode.LineParent"/>
		/// into an inactive pool container so <see cref="EditorLineOfCode.GetIndex"/> never counts pooled rows.
		/// </summary>
		private static void ShrinkEditorLines(InputSourceCode editor, int targetLines) {
			if (editor.LinesOfCode.Count <= targetLines) {
				return;
			}

			Transform pool = EnsurePoolParent(editor);
			while (editor.LinesOfCode.Count > targetLines) {
				int last = editor.LinesOfCode.Count - 1;
				EditorLineOfCode row = editor.LinesOfCode[last];
				editor.LinesOfCode.RemoveAt(last);
				if (row != null) {
					ClearLineText(row);
					row.gameObject.SetActive(false);
					row.RectTransform.SetParent(pool, worldPositionStays: false);
					PooledLines.Add(row);
				}
			}
		}

		/// <summary>
		/// Clears a row's text fields without triggering <c>onValueChanged</c> reformat and file-size cascades.
		/// </summary>
		private static void ClearLineText(EditorLineOfCode row) {
			if (row.InputField != null) {
				row.InputField.SetTextWithoutNotify(string.Empty);
			}
			if (row.InputText != null) {
				row.InputText.text = string.Empty;
			}
			if (row.FormattedText != null) {
				row.FormattedText.text = string.Empty;
			}
		}

		/// <summary>
		/// Ensures an inactive container exists outside <see cref="InputSourceCode.LineParent"/> for pooled rows.
		/// </summary>
		private static Transform EnsurePoolParent(InputSourceCode editor) {
			if (_poolParent != null && _poolParent.parent == editor.transform) {
				return _poolParent;
			}

			GameObject container = new("MoreMicroprocessors_LinePool");
			container.SetActive(false);
			container.transform.SetParent(editor.transform, worldPositionStays: false);
			_poolParent = container.transform;
			return _poolParent;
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
		/// Joins non-null editor lines, applies ASCII parsing, trims trailing blank lines, and clamps to <paramref name="maxBytes"/>.
		/// </summary>
		private static string BuildClampedSource(List<EditorLineOfCode> lines, int maxBytes) {
			StringBuilder sb = new();
			foreach (EditorLineOfCode item in lines) {
				if (item == null || item.InputField == null) {
					continue;
				}
				sb.AppendLine(AsciiString.ParseLine(item.InputField.text, InputSourceCode.LINE_LENGTH_LIMIT));
			}

			string text = sb.ToString().TrimEnd();
			if (text.Length > maxBytes) {
				text = text.Substring(0, maxBytes).TrimEnd();
			}
			return text;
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
	/// Replaces the hardcoded 127 last-line indices in <see cref="InputSourceCode.HandleInput"/> with a dynamic lookup
	/// while leaving <c>Input.GetKeyDown(KeyCode.Delete)</c> (which also encodes 127) untouched.
	/// </summary>
	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.HandleInput))]
	private static class HandleInputTranspiler {
		private static readonly MethodInfo GetKeyDownMethod =
			AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), new[] { typeof(KeyCode) });

		/// <summary>
		/// Rewrites line-index constant <c>127</c> loads to call <see cref="GetActiveLastLineIndex"/>,
		/// skipping the <see cref="KeyCode.Delete"/> argument passed to <see cref="Input.GetKeyDown(KeyCode)"/>.
		/// </summary>
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
			MethodInfo getLastIndex = AccessTools.Method(typeof(InputSourceCodePatches), nameof(GetActiveLastLineIndex));
			List<CodeInstruction> list = new(instructions);
			int replaced = 0;

			for (int i = 0; i < list.Count; i++) {
				CodeInstruction next = i + 1 < list.Count ? list[i + 1] : null;
				if (list[i].LoadsConstant(127) && !IsGetKeyDownCall(next)) {
					list[i].opcode = OpCodes.Call;
					list[i].operand = getLastIndex;
					replaced++;
				}
			}

			if (replaced != 2) {
				MoreMicroprocessorsPlugin.Log?.LogWarning(
					$"InputSourceCode.HandleInput transpiler replaced {replaced} last-line constant(s) (expected 2)."
				);
			}

			return list;
		}

		/// <summary>Returns <c>true</c> when <paramref name="instruction"/> calls <see cref="Input.GetKeyDown(KeyCode)"/>.</summary>
		private static bool IsGetKeyDownCall(CodeInstruction instruction) {
			return instruction != null
				&& (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
				&& Equals(instruction.operand, GetKeyDownMethod);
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
			MethodInfo getMaxLines = AccessTools.Method(typeof(InputSourceCodePatches), nameof(GetActiveMaxLines));
			List<CodeInstruction> list = new(instructions);
			int replaced = 0;

			for (int i = 0; i < list.Count; i++) {
				if (list[i].LoadsConstant(128)) {
					list[i].opcode = OpCodes.Call;
					list[i].operand = getMaxLines;
					replaced++;
				}
			}

			if (replaced != 1) {
				MoreMicroprocessorsPlugin.Log?.LogWarning(
					$"InputSourceCode.RemoveLine transpiler replaced {replaced} line-limit constant(s) (expected 1)."
				);
			}

			return list;
		}
	}
}
