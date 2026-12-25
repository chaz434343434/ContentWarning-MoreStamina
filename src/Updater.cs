using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

// Looks for a newer release on GitHub when the main menu opens and installs it. It is used from the next game start.
// Turn it off with AutoUpdate=false in config.txt. This file is the same in all of these mods.
public class Updater : MonoBehaviour
{
    const string Releases = "https://github.com/" + ModInfo.Owner + "/" + ModInfo.Repository + "/releases/";
    const string NoticeKey = "ContentWarningModNotices"; // shared by these mods, so their lines do not overlap

    static bool started;
    string notice;
    int row;
    GUIStyle style;

    public static void StartOnce()
    {
        if (started) return;
        started = true;
        try
        {
            string folder = Path.GetDirectoryName(typeof(Updater).Assembly.Location);
            UpdateFiles.CleanUp(folder);
            if (!UpdateFiles.IsEnabled(Path.Combine(folder, "config.txt"))) { Log("automatic updates are off"); return; }
            GameObject o = new GameObject(ModInfo.Name + " updater");
            DontDestroyOnLoad(o);
            Updater u = o.AddComponent<Updater>();
            u.StartCoroutine(u.Run(folder));
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    static void Log(string text) { Debug.Log("[" + ModInfo.Name + "] Updater: " + text); }

    IEnumerator Run(string folder)
    {
        byte[] data = null;
        yield return Download(Releases + "latest/download/update.txt", 15, d => data = d);
        if (data == null) { Destroy(gameObject); yield break; }
        UpdateFiles update = UpdateFiles.Parse(System.Text.Encoding.UTF8.GetString(data));
        if (update == null) { Log("update.txt is not readable, skipped"); Destroy(gameObject); yield break; }
        if (!update.IsNewerThan(ModInfo.Version)) { Log("version " + ModInfo.Version + " is up to date"); Destroy(gameObject); yield break; }

        Log("downloading version " + update.Version);
        Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
        foreach (string name in update.Hashes.Keys)
        {
            data = null;
            yield return Download(Releases + "download/v" + update.Version + "/" + name, 60, d => data = d);
            if (!update.Matches(name, data)) { Log(name + " did not arrive intact, update skipped"); Destroy(gameObject); yield break; }
            files[name] = data;
        }
        try { UpdateFiles.Install(folder, files); }
        catch (Exception e) { Debug.LogException(e); Log("could not replace the files, still on " + ModInfo.Version); Destroy(gameObject); yield break; }
        Log("version " + update.Version + " installed, used from the next start");
        ShowNotice(ModInfo.Name + " was updated to " + update.Version + ". Restart the game to use it.");
    }

    static IEnumerator Download(string url, int seconds, Action<byte[]> done)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = seconds;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success) done(request.downloadHandler.data);
            else Log("no answer from GitHub (" + request.error + ")");
        }
    }

    void ShowNotice(string text)
    {
        object shared = AppDomain.CurrentDomain.GetData(NoticeKey);
        row = shared is int ? (int)shared : 0;
        AppDomain.CurrentDomain.SetData(NoticeKey, row + 1);
        notice = text;
    }

    void OnGUI()
    {
        if (notice == null) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
        style.fontSize = Mathf.Max(14, Screen.height / 45);
        float h = style.fontSize * 1.6f;
        Rect line = new Rect(0f, 10f + row * h, Screen.width, h);
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(line.x + 2f, line.y + 2f, line.width, line.height), notice, style);
        style.normal.textColor = new Color(1f, 0.84f, 0.61f);
        GUI.Label(line, notice, style);
        // Out of the way once a game is running.
        if (Photon.Pun.PhotonNetwork.InRoom) Destroy(gameObject);
    }
}

[HarmonyPatch(typeof(MainMenuHandler), "Awake")]
public static class UpdaterPatch { static void Postfix() { Updater.StartOnce(); } }
