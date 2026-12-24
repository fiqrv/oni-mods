using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace BlueprintMod
{
    /// <summary>Save Blueprint and Paste Blueprint at the end of the tool bar.</summary>
    [HarmonyPatch(typeof(ToolMenu), "CreateBasicTools")]
    public static class ToolMenu_CreateBasicTools_Patch
    {
        public static void Postfix(ToolMenu __instance)
        {
            try
            {
                Debug.Log("[BlueprintMod] Native tool icon sprites: " + string.Join(", ", new[] { "icon_action_dig", "icon_action_cancel" }
                    .Select(n => Assets.GetSprite(n)).Where(s => s != null).Select(s => $"{s.name} {s.rect.width}x{s.rect.height}")));
                Add(__instance, "Save Blueprint", "save_blueprint", "icon_action_store", "BlueprintCopyTool",
                    "Save Blueprint (Ctrl+Shift+C)\n\nDrag a box over buildings to save them as a blueprint");
                Add(__instance, "Paste Blueprint", "paste_blueprint", "icon_action_building_disabled", "BlueprintPasteTool",
                    "Paste Blueprint (Ctrl+Shift+V)\n\nPlace a saved blueprint as build orders");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BlueprintMod] Could not add the tool bar buttons: " + e);
            }
        }

        private static void Add(ToolMenu menu, string name, string icon, string fallback, string tool, string tooltip)
        {
            string sprite = LoadIcon(icon) ?? fallback;
            menu.basicTools.Add(ToolMenu.CreateToolCollection(new LocString(name), sprite, Action.NumActions, tool, new LocString(tooltip), false));
        }

        // Called by reflection: the ReadOnlySpan overload next to it doesn't compile against .NET Framework.
        private static readonly System.Reflection.MethodInfo loadImage =
            AccessTools.Method(typeof(ImageConversion), "LoadImage", new[] { typeof(Texture2D), typeof(byte[]) });

        /// <summary>Registers icons\name.png from the mod's folder as a game sprite. Null if it isn't there.</summary>
        private static string LoadIcon(string name)
        {
            string id = "BlueprintMod_" + name;
            if (Assets.Sprites.ContainsKey(id))
                return id;
            string file = Path.Combine(BlueprintModMain.ModPath, "icons", name + ".png");
            if (!File.Exists(file))
                return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = id, filterMode = FilterMode.Trilinear };
            if (!(bool)loadImage.Invoke(null, new object[] { texture, File.ReadAllBytes(file) }))
                return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            sprite.name = id;
            Assets.Sprites.Add(id, sprite);
            return id;
        }
    }
}
