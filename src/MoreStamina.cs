using System;
using System.Globalization;
using System.IO;
using HarmonyLib;
using UnityEngine;

// true = vanilla compatible: players without the mod can still join.
[ContentWarningPlugin(ModInfo.Owner + "." + ModInfo.Name, ModInfo.Version, true)]
public class MoreStamina
{
    public static float Multiplier = 3f;

    static MoreStamina()
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(typeof(MoreStamina).Assembly.Location), "config.txt");
            if (File.Exists(path)) Multiplier = ParseMultiplier(File.ReadAllLines(path), Multiplier);
        }
        catch (Exception e) { Debug.LogException(e); }
        Debug.Log("[MoreStamina] Loaded, sprint lasts " + Multiplier + "x as long");
    }

    public static float ParseMultiplier(string[] lines, float fallback)
    {
        foreach (string line in lines)
        {
            string[] kv = line.Split('=');
            float v;
            if (kv.Length == 2 && kv[0].Trim() == "StaminaMultiplier" &&
                float.TryParse(kv[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) &&
                v >= 1f && v <= 1000f)
                return v;
        }
        return fallback;
    }

    // Gives back part of any stamina drained this frame. Regeneration is untouched.
    public static float Adjust(float before, float after, float multiplier)
    {
        return after < before ? before - (before - after) / multiplier : after;
    }
}

[HarmonyPatch(typeof(PlayerController), "Update")]
public static class PlayerControllerUpdatePatch
{
    static void Prefix(Player ___player, out float __state)
    {
        __state = ___player != null && ___player.data != null ? ___player.data.currentStamina : 0f;
    }

    static void Postfix(Player ___player, float __state)
    {
        if (___player == null || ___player.data == null || !___player.data.isLocal) return;
        ___player.data.currentStamina = MoreStamina.Adjust(__state, ___player.data.currentStamina, MoreStamina.Multiplier);
    }
}
