using System.Collections.Generic;
using BustWars.Game.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.InputSystem;

namespace BustWars.Game.Player
{
    /// <summary>
    /// The game's keys, shared by the local player and the settings panel (remapping, GDD section 4).
    /// Keys are physical positions: ZQSD on AZERTY is WASD on QWERTY. Escape, the mouse look and the wheel
    /// are fixed. Remapped keys are saved in the settings.
    /// </summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public static class PlayerControls
    {
        /// <summary>One key the player can change: a text key for its name and the binding it replaces.</summary>
        public readonly struct Rebindable
        {
            public readonly string LabelKey;
            public readonly int LabelArg; // slot number for "keys.slot", else 0
            public readonly InputAction Action;
            public readonly int BindingIndex;

            public Rebindable(string labelKey, InputAction action, int bindingIndex, int labelArg = 0)
            {
                LabelKey = labelKey;
                Action = action;
                BindingIndex = bindingIndex;
                LabelArg = labelArg;
            }
        }

        private static InputActionMap _map;
        private static readonly List<Rebindable> _rebindables = new List<Rebindable>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _map?.Dispose();
            _map = null;
            _rebindables.Clear();
            Version = 0;
        }

        public static InputAction Move { get; private set; }
        public static InputAction Look { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction Crouch { get; private set; }
        public static InputAction Attack { get; private set; }
        public static InputAction Charge { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Drop { get; private set; }
        public static InputAction Rotate { get; private set; }
        public static InputAction Scroll { get; private set; }
        public static InputAction Cancel { get; private set; }
        public static readonly InputAction[] Slots = new InputAction[5];

        public static InputActionMap Map
        {
            get
            {
                if (_map == null) Build();
                return _map;
            }
        }

        /// <summary>The keys shown in the settings, in display order.</summary>
        public static IReadOnlyList<Rebindable> Rebindables
        {
            get
            {
                if (_map == null) Build();
                return _rebindables;
            }
        }

        /// <summary>Goes up each time a key changes: texts that name a key know they are out of date.</summary>
        public static int Version { get; private set; }

        /// <summary>
        /// Saves the remapped keys into the settings (the caller saves the settings), one "action|binding|key" per
        /// line. Not the Input System's own JSON: it finds bindings by an id, and actions made in code get new
        /// random ids at each launch.
        /// </summary>
        public static void StoreOverrides()
        {
            var saved = new System.Text.StringBuilder();
            foreach (InputAction action in Map.actions)
                for (int i = 0; i < action.bindings.Count; i++)
                    if (action.bindings[i].overridePath != null)
                        saved.Append(action.name).Append('|').Append(i).Append('|').Append(action.bindings[i].overridePath).Append('\n');
            SettingsStore.Current.bindings = saved.ToString();
            Version++;
        }

        private static void LoadOverrides(string saved)
        {
            foreach (string line in saved.Split('\n'))
            {
                string[] part = line.Split(new[] { '|' }, 3);
                if (part.Length < 3 || !int.TryParse(part[1], out int index)) continue; // empty or damaged: default key
                InputAction action = _map.FindAction(part[0]);
                if (action != null && index >= 0 && index < action.bindings.Count) action.ApplyBindingOverride(index, part[2]);
            }
        }

        public static void ResetToDefaults()
        {
            Map.RemoveAllBindingOverrides();
            StoreOverrides();
        }

        private static void Build()
        {
            _map = new InputActionMap("Player");
            Move = _map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Look = _map.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            Jump = _map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            Sprint = _map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            Sprint.AddBinding("<Keyboard>/rightShift");
            Crouch = _map.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            Crouch.AddBinding("<Keyboard>/c");
            Attack = _map.AddAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            Charge = _map.AddAction("Charge", InputActionType.Button, "<Mouse>/rightButton");
            Interact = _map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            Drop = _map.AddAction("Drop", InputActionType.Button, "<Keyboard>/g");
            Rotate = _map.AddAction("Rotate", InputActionType.Button, "<Keyboard>/r");
            Scroll = _map.AddAction("Scroll", InputActionType.Value, "<Mouse>/scroll");
            Cancel = _map.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            // Number row by physical position: "1" on QWERTY is "&" on AZERTY, same key.
            for (int i = 0; i < Slots.Length; i++)
                Slots[i] = _map.AddAction($"Slot{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");

            // Bindings 1..4 of Move are the parts of its composite (0 is the composite itself).
            _rebindables.Add(new Rebindable("keys.forward", Move, 1));
            _rebindables.Add(new Rebindable("keys.back", Move, 2));
            _rebindables.Add(new Rebindable("keys.left", Move, 3));
            _rebindables.Add(new Rebindable("keys.right", Move, 4));
            _rebindables.Add(new Rebindable("keys.jump", Jump, 0));
            _rebindables.Add(new Rebindable("keys.sprint", Sprint, 0));
            _rebindables.Add(new Rebindable("keys.crouch", Crouch, 0));
            _rebindables.Add(new Rebindable("keys.attack", Attack, 0));
            _rebindables.Add(new Rebindable("keys.charge", Charge, 0));
            _rebindables.Add(new Rebindable("keys.interact", Interact, 0));
            _rebindables.Add(new Rebindable("keys.drop", Drop, 0));
            _rebindables.Add(new Rebindable("keys.rotate", Rotate, 0));
            for (int i = 0; i < Slots.Length; i++) _rebindables.Add(new Rebindable("keys.slot", Slots[i], 0, i + 1));

            LoadOverrides(SettingsStore.Current.bindings);
        }
    }
}
