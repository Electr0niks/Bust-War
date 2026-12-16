using UnityEngine.InputSystem;

namespace BustWars.Game.UI
{
    /// <summary>The name of a key as the player reads it, in the settings and in the hints ("E: shop").</summary>
    public static class KeyNames
    {
        // Keyboard keys use the Input System's names (they follow the keyboard layout); mouse buttons are ours.
        public static string Of(InputAction action, int bindingIndex = 0)
        {
            string path = action.bindings[bindingIndex].effectivePath;
            switch (path)
            {
                case "<Mouse>/leftButton": return Localizer.Get("keys.mouseLeft");
                case "<Mouse>/rightButton": return Localizer.Get("keys.mouseRight");
                case "<Mouse>/middleButton": return Localizer.Get("keys.mouseMiddle");
                case "<Mouse>/backButton": return Localizer.Get("keys.mouseBack");
                case "<Mouse>/forwardButton": return Localizer.Get("keys.mouseForward");
                default: return action.GetBindingDisplayString(bindingIndex);
            }
        }
    }
}
