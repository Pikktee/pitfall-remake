using System.Collections.Generic;
using Pitfall.Core;
using Pitfall.InputControls;
using Pitfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>
    /// Logik des „Steuerung"-Screens: zeigt die aktuelle Belegung des gewählten
    /// Schemas (Tastatur ODER Controller), erlaubt das interaktive Umbelegen jeder
    /// Aktion (<see cref="InputActionRebindingExtensions.PerformInteractiveRebinding"/>),
    /// das Umschalten des Schemas und das Zurücksetzen. Änderungen werden über
    /// <see cref="InputRebinding"/> dauerhaft gespeichert und wirken im Spiel.
    ///
    /// Die UI-Zeilen sind ein fester Pool (Label/Wert/Button); je nach Schema werden
    /// die benötigten Zeilen befüllt, der Rest ausgeblendet.
    /// </summary>
    public class ControlsScreenController : MonoBehaviour
    {
        [SerializeField] private Text schemeLabel;
        [SerializeField] private Button schemeToggleButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button backButton;

        [SerializeField] private GameObject[] rows;
        [SerializeField] private Text[] rowLabels;
        [SerializeField] private Text[] rowValues;
        [SerializeField] private Button[] rowButtons;

        private GameInput _input;
        private string _scheme;
        private InputActionRebindingExtensions.RebindingOperation _rebind;

        private struct RowDef
        {
            public string Label;
            public InputAction Action;
            // Alle Bindings dieser Aktion/Richtung im aktiven Schema. Bei Tastatur hat
            // jede Richtung ZWEI (z. B. W und Pfeil-hoch) – beim Umbelegen werden alle
            // auf die neue Taste gezogen, damit die alte Dublette nicht unsichtbar weiterwirkt.
            public int[] BindingIndices;
        }

        private void Awake()
        {
            _input = new GameInput();
            InputRebinding.ApplyOverrides(_input.asset);
            _scheme = InputRebinding.PreferredScheme;
        }

        private void Start()
        {
            if (schemeToggleButton != null) schemeToggleButton.onClick.AddListener(ToggleScheme);
            if (resetButton != null) resetButton.onClick.AddListener(ResetAll);
            if (backButton != null) backButton.onClick.AddListener(Back);
            BuildRows();
        }

        private void OnDestroy()
        {
            _rebind?.Dispose();
            _input?.Dispose();
        }

        private List<RowDef> BuildDefs()
        {
            var defs = new List<RowDef>();
            InputAction move = _input.Player.Move;
            InputAction jump = _input.Player.Jump;

            if (_scheme == InputRebinding.GamepadScheme)
            {
                defs.Add(MakeDef("Bewegen", move, FindBindings(move, InputRebinding.GamepadScheme, null)));
                defs.Add(MakeDef("Springen", jump, FindBindings(jump, InputRebinding.GamepadScheme, null)));
            }
            else
            {
                defs.Add(MakeDef("Hoch / Klettern", move, FindBindings(move, InputRebinding.KeyboardScheme, "up")));
                defs.Add(MakeDef("Runter / Klettern", move, FindBindings(move, InputRebinding.KeyboardScheme, "down")));
                defs.Add(MakeDef("Links", move, FindBindings(move, InputRebinding.KeyboardScheme, "left")));
                defs.Add(MakeDef("Rechts", move, FindBindings(move, InputRebinding.KeyboardScheme, "right")));
                defs.Add(MakeDef("Springen / Greifen", jump, FindBindings(jump, InputRebinding.KeyboardScheme, null)));
            }
            return defs;
        }

        private static RowDef MakeDef(string label, InputAction action, int[] indices)
            => new RowDef { Label = label, Action = action, BindingIndices = indices };

        /// <summary>Alle (nicht-komposit) Bindings einer Aktion im Schema, optional gefiltert auf eine Komposit-Teilrichtung (up/down/left/right). Bei Tastatur sind das zwei pro Richtung (Buchstabe + Pfeiltaste).</summary>
        private static int[] FindBindings(InputAction action, string group, string partName)
        {
            var result = new List<int>();
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding b = bindings[i];
                if (b.isComposite)
                    continue;
                if (string.IsNullOrEmpty(b.groups) || !b.groups.Contains(group))
                    continue;
                if (partName != null)
                {
                    if (!b.isPartOfComposite || !string.Equals(b.name, partName, System.StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                else if (b.isPartOfComposite)
                {
                    continue;
                }
                result.Add(i);
            }
            return result.ToArray();
        }

        private void BuildRows()
        {
            if (schemeLabel != null)
                schemeLabel.text = _scheme == InputRebinding.GamepadScheme
                    ? "Aktuelles Schema: Controller"
                    : "Aktuelles Schema: Tastatur";

            List<RowDef> defs = BuildDefs();
            int n = rows != null ? rows.Length : 0;
            for (int i = 0; i < n; i++)
            {
                bool active = i < defs.Count;
                if (rows[i] != null) rows[i].SetActive(active);
                if (!active)
                    continue;

                RowDef def = defs[i];
                if (rowLabels != null && i < rowLabels.Length && rowLabels[i] != null)
                    rowLabels[i].text = def.Label;
                if (rowValues != null && i < rowValues.Length && rowValues[i] != null)
                    rowValues[i].text = DisplayFor(def);

                if (rowButtons != null && i < rowButtons.Length && rowButtons[i] != null)
                {
                    Button btn = rowButtons[i];
                    RowDef captured = def;
                    Text valueText = (rowValues != null && i < rowValues.Length) ? rowValues[i] : null;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => StartRebind(captured, valueText));
                }
            }
        }

        private static string DisplayFor(RowDef def)
        {
            if (def.BindingIndices == null || def.BindingIndices.Length == 0)
                return "—";
            return def.Action.GetBindingDisplayString(def.BindingIndices[0],
                InputBinding.DisplayStringOptions.DontIncludeInteractions);
        }

        private void StartRebind(RowDef def, Text valueText)
        {
            if (_rebind != null || def.BindingIndices == null || def.BindingIndices.Length == 0)
                return;

            int primary = def.BindingIndices[0];
            if (valueText != null)
                valueText.text = "… drücke Taste";

            def.Action.Disable();
            var op = def.Action.PerformInteractiveRebinding(primary)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough("<Keyboard>/escape");

            // Maustasten IMMER ausschließen: sonst würde ein Klick (zum Abbrechen)
            // als Belegung übernommen UND verschluckt -> die UI bekäme ihn nicht.
            if (_scheme == InputRebinding.GamepadScheme)
                op = op.WithControlsExcluding("<Keyboard>").WithControlsExcluding("<Mouse>");
            else
                op = op.WithControlsExcluding("<Gamepad>").WithControlsExcluding("<Mouse>");

            op.OnComplete(o =>
                {
                    // Etwaige Dubletten (z. B. Pfeiltaste neben WASD) auf dieselbe neue
                    // Taste ziehen, damit die alte Belegung nicht unsichtbar weiterwirkt.
                    string newPath = def.Action.bindings[primary].effectivePath;
                    for (int k = 1; k < def.BindingIndices.Length; k++)
                        def.Action.ApplyBindingOverride(def.BindingIndices[k], newPath);

                    o.Dispose();
                    _rebind = null;
                    def.Action.Enable();
                    InputRebinding.SaveOverrides(_input.asset);
                    BuildRows();
                })
                .OnCancel(o =>
                {
                    o.Dispose();
                    _rebind = null;
                    def.Action.Enable();
                    BuildRows();
                })
                .Start();
            _rebind = op;
        }

        private void ToggleScheme()
        {
            _scheme = _scheme == InputRebinding.GamepadScheme
                ? InputRebinding.KeyboardScheme
                : InputRebinding.GamepadScheme;
            InputRebinding.PreferredScheme = _scheme;
            BuildRows();
        }

        private void ResetAll()
        {
            InputRebinding.ResetOverrides(_input.asset);
            BuildRows();
        }

        private void Back()
        {
            InputRebinding.SaveOverrides(_input.asset);
            SceneNavigator.Load(SceneNavigator.MainMenu);
        }
    }
}
