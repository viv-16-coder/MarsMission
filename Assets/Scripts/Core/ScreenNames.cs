// AI-assisted: Claude Code
using System;

namespace MarsMission
{
    /// <summary>
    /// The one list of screen names. Use these with ScreenManager.Instance.Show(ScreenNames.Strike) so screens written
    /// by different people never reference each other's classes. Each name equals its ScreenId (enforced by nameof).
    /// </summary>
    public static class ScreenNames
    {
        public const string Title = nameof(ScreenId.Title);
        public const string DesignRoom = nameof(ScreenId.DesignRoom);
        public const string Takeoff = nameof(ScreenId.Takeoff);
        public const string Transit = nameof(ScreenId.Transit);
        public const string Strike = nameof(ScreenId.Strike);
        public const string Landing = nameof(ScreenId.Landing);
        public const string Descent = nameof(ScreenId.Descent);
        public const string Base = nameof(ScreenId.Base);
        public const string Debrief = nameof(ScreenId.Debrief);
        public const string Sources = nameof(ScreenId.Sources);

        /// <summary>Every screen name, in flow order.</summary>
        public static readonly string[] All = { Title, DesignRoom, Takeoff, Transit, Strike, Landing, Descent, Base, Debrief, Sources };

        /// <summary>The name for a ScreenId.</summary>
        public static string Of(ScreenId id) => id.ToString();

        /// <summary>Maps a screen name (case-insensitive, for example "Strike") to its ScreenId.</summary>
        public static bool TryGetId(string name, out ScreenId id)
        {
            id = ScreenId.Title;
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    id = (ScreenId)Enum.Parse(typeof(ScreenId), All[i]);
                    return true;
                }
            }
            return false;
        }
    }
}
