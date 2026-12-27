using System.Collections.Generic;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Non-localized layers only. Bounds and input are in the caller's screen coordinates.
    internal static class PanelArt
    {
        static readonly Dictionary<string,Texture2D> textures = new Dictionary<string,Texture2D>();

        internal static void Draw(string name, Rect bounds, bool pressed = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!textures.TryGetValue(name, out var texture) || !texture)
            {
                texture = Resources.Load<Texture2D>("Panels/" + name);
                textures[name] = texture;
            }
            var tint = pressed ? new Color(.77f,.78f,.86f,1) : Color.white;
            GUI.DrawTexture(bounds, texture, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
        }
    }
}
