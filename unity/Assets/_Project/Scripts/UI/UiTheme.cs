using System;
using BustWars.Core.Bust;
using BustWars.Core.Match;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>The font and the pictures of the interface, filled by the editor menu "Bust Wars/Make Interface Pictures".</summary>
    [NoAutoStaticsCleanup] // Current is only a cache of an asset that never changes
    public sealed class UiTheme : ScriptableObject
    {
        public const string ResourceName = "UiTheme";

        [Serializable]
        public struct Icon
        {
            public string id; // item, shop article, or "heart"
            public Sprite sprite;
        }

        [SerializeField] private Font font;
        [SerializeField] private Icon[] icons = Array.Empty<Icon>();
        [Tooltip("One face per BustMood.")]
        [SerializeField] private Sprite[] blueFaces = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] orangeFaces = Array.Empty<Sprite>();

        private static UiTheme _current;

        public static UiTheme Current
        {
            get
            {
                if (_current == null) _current = Resources.Load<UiTheme>(ResourceName);
                return _current;
            }
        }

        public Font Font => font;

        /// <summary>The picture of an item or an article, null when it has none.</summary>
        public static Sprite IconOf(string id)
        {
            if (Current == null) return null;
            foreach (Icon i in Current.icons)
                if (i.id == id) return i.sprite;
            return null;
        }

        /// <summary>Bustus's face for a mood, in the colors of his team.</summary>
        public static Sprite FaceOf(Team team, BustMood mood)
        {
            if (Current == null) return null;
            Sprite[] faces = team == Team.Blue ? Current.blueFaces : Current.orangeFaces;
            return (int)mood < faces.Length ? faces[(int)mood] : null;
        }

        public void Set(Font newFont, Icon[] newIcons, Sprite[] blue, Sprite[] orange)
        {
            font = newFont;
            icons = newIcons;
            blueFaces = blue;
            orangeFaces = orange;
        }
    }
}
