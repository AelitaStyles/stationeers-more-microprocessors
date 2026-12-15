// Copyright (c) 2026 Aelita Styles
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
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
		PooledLines.Clear();
		_activeSpec = ChipSpecRegistry.Ic10;
	}

	internal static int GetActiveMaxLines() {
		InputSourceCode instance = InputSourceCode.Instance;
		if (instance != null && instance.LinesOfCode != null && instance.LinesOfCode.Count > 0) {
			return instance.LinesOfCode.Count;
		}
		return _activeSpec?.MaxLines ?? ChipSpecRegistry.Ic10.MaxLines;
	}

	internal static int GetActiveLastLineIndex() {
		return GetActiveMaxLines() - 1;
	}

	private static ChipSpec ResolveSelectedSpec(InputSourceCode editor) {
		ProgrammableChipMotherboard pcm = editor?.PCM;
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

	private static void ResizeEditorLines(InputSourceCode editor, int targetLines) {
		if (editor == null || editor.LinesOfCode == null || editor.LineOfCodePrefab == null || editor.LineParent == null) {
			return;
		}

		// Clean any destroyed pooled entries.
		for (int i = PooledLines.Count - 1; i >= 0; i--) {
			if (PooledLines[i] == null) {
				PooledLines.RemoveAt(i);
			}
		}

		while (editor.LinesOfCode.Count < targetLines) {
			int index = editor.LinesOfCode.Count;
			EditorLineOfCode row;
			if (PooledLines.Count > 0) {
				int last = PooledLines.Count - 1;
				row = PooledLines[last];
				PooledLines.RemoveAt(last);
				row.gameObject.SetActive(true);
				row.RectTransform.SetAsLastSibling();
			} else {
				row = Object.Instantiate(editor.LineOfCodePrefab, editor.LineParent);
				row.Parent = editor;
				TMP_InputField inputField = row.GetComponent<TMP_InputField>();
				if (inputField != null) {
					inputField.characterLimit = InputSourceCode.LINE_LENGTH_LIMIT;
				}
			}

			row.LineNumber.text = $"{index}.";
			row.name = $"~LineOfCode_{index}";
			row.InputField.text = string.Empty;
			editor.LinesOfCode.Add(row);
		}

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

		if (editor.LinesOfCode.Count > 0 && (EditorLineOfCode.CurrentLine == null || !editor.LinesOfCode.Contains(EditorLineOfCode.CurrentLine))) {
			EditorLineOfCode.CurrentLine = editor.LinesOfCode[0];
		}
	}

	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.ShowInputPanel))]
	private static class ShowInputPanelPatch {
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
	}

	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.Copy))]
	private static class CopyPatch {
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
			StringBuilder sb = new();
			foreach (EditorLineOfCode item in instance.LinesOfCode) {
				sb.AppendLine(AsciiString.ParseLine(item.InputField.text, InputSourceCode.LINE_LENGTH_LIMIT));
			}

			string text = sb.ToString();
			if (text.Length > maxBytes) {
				text = text.Substring(0, maxBytes);
			}

			__result = text.TrimEnd();
			return false;
		}
	}

	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.UpdateFileSize))]
	private static class UpdateFileSizePatch {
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

	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.HandleInput))]
	private static class HandleInputTranspiler {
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

	[HarmonyPatch(typeof(InputSourceCode), nameof(InputSourceCode.RemoveLine))]
	private static class RemoveLineTranspiler {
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
