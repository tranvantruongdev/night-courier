using System.Collections.Generic;
using UnityEngine;

namespace NightCourier.Art
{
    /// <summary>
    /// The sprites in Resources/Art by file name, loaded once. A missing name is logged as an error, so a typo
    /// fails the PlayMode smoke test instead of drawing nothing.
    /// </summary>
    public static class GameArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var sprite) && sprite != null)
            {
                return sprite;
            }

            sprite = Resources.Load<Sprite>("Art/" + name);
            if (sprite == null)
            {
                Debug.LogError($"[NightCourier] Missing sprite Resources/Art/{name}");
            }

            Cache[name] = sprite;
            return sprite;
        }
    }
}
