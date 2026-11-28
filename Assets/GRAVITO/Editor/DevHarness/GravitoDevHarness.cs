// GRAVITO development harness (Editor only, separate assembly with no references to game code,
// so it keeps working while the game code has compile errors).
//
//  Logs/gravito_compile.log  – compiler errors/warnings of the last compilation (Assets/GRAVITO only)
//  Logs/gravito_console.log  – console errors, exceptions and "[GRAVITO]" messages
//  Logs/gravito_remote.log   – executed remote commands
//  Temp/gravito_cmd.txt      – command file (one command per line), consumed when read:
//      refresh | open <scene path> | menu <menu path> | play | stop | wait <seconds>
//      shot <file path> [w h]  (renders Camera.main + UI to a PNG, default 1080x1920, play mode) | background
//      tick <seconds> (pump the player loop while unfocused) | clearlogs | log <text> | status | bootstrap
//
// Create "Temp/gravito_harness_off" to disable the remote command watcher.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravito.DevHarness
{
    [InitializeOnLoad]
    internal static class CompileLog
    {
        private const string LogPath = "Logs/gravito_compile.log";

        static CompileLog()
        {
            CompilationPipeline.compilationStarted += OnStarted;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyFinished;
            CompilationPipeline.compilationFinished += OnFinished;
            Append("[" + Now() + "] domain loaded (scripts compiled and reloaded)\n");
        }

        private static string Now()
        {
            return DateTime.Now.ToString("HH:mm:ss");
        }

        private static void Append(string text)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.AppendAllText(LogPath, text, Encoding.UTF8);
            }
            catch (Exception)
            {
                // logging must never break the editor
            }
        }

        private static void OnStarted(object context)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllText(LogPath, "[" + Now() + "] compilation started\n", Encoding.UTF8);
            }
            catch (Exception)
            {
            }
        }

        private static void OnAssemblyFinished(string assemblyPath, CompilerMessage[] messages)
        {
            StringBuilder sb = new StringBuilder();
            int errors = 0;
            int warnings = 0;
            foreach (CompilerMessage m in messages)
            {
                bool ours = m.file != null && m.file.Replace('\\', '/').Contains("Assets/GRAVITO");
                if (m.type == CompilerMessageType.Error)
                {
                    errors++;
                    sb.Append("  ERROR ").Append(m.file).Append('(').Append(m.line).Append(',').Append(m.column).Append("): ")
                      .Append(m.message).Append('\n');
                }
                else if (ours)
                {
                    warnings++;
                    sb.Append("  warn  ").Append(m.file).Append('(').Append(m.line).Append("): ").Append(m.message).Append('\n');
                }
            }
            Append("[" + Now() + "] " + Path.GetFileName(assemblyPath) + ": " + errors + " error(s), " + warnings + " warning(s)\n" + sb);
        }

        private static void OnFinished(object context)
        {
            Append("[" + Now() + "] compilation finished\n");
        }
    }

    [InitializeOnLoad]
    internal static class ConsoleLog
    {
        private const string LogPath = "Logs/gravito_console.log";
        private static readonly object Gate = new object();

        static ConsoleLog()
        {
            Application.logMessageReceivedThreaded += OnLog;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            bool ours = condition != null && condition.StartsWith("[GRAVITO]");
            if (type == LogType.Log && !ours)
            {
                return;
            }
            if (type == LogType.Warning && !ours && condition != null && !condition.Contains("GRAVITO") && !condition.Contains("Gravito"))
            {
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append('[').Append(DateTime.Now.ToString("HH:mm:ss.fff")).Append("] ").Append(type).Append(": ").Append(condition).Append('\n');
            if ((type == LogType.Exception || type == LogType.Error || type == LogType.Assert) && !string.IsNullOrEmpty(stackTrace))
            {
                string[] lines = stackTrace.Split('\n');
                for (int i = 0; i < lines.Length && i < 8; i++)
                {
                    if (lines[i].Length > 0)
                    {
                        sb.Append("    ").Append(lines[i]).Append('\n');
                    }
                }
            }

            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory("Logs");
                    File.AppendAllText(LogPath, sb.ToString(), Encoding.UTF8);
                }
                catch (Exception)
                {
                }
            }
        }
    }

    [InitializeOnLoad]
    internal static class RemoteCommands
    {
        private const string CommandPath = "Temp/gravito_cmd.txt";
        private const string OffSwitch = "Temp/gravito_harness_off";
        private const string LogPath = "Logs/gravito_remote.log";
        private const string QueueKey = "Gravito.DevHarness.Queue";
        private const string WaitKey = "Gravito.DevHarness.WaitUntil";

        private static double nextPoll;

        static RemoteCommands()
        {
            EditorApplication.update += Tick;
        }

        private static void Log(string text)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.AppendAllText(LogPath, "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + "\n", Encoding.UTF8);
            }
            catch (Exception)
            {
            }
        }

        private static double Now()
        {
            // Survives domain reloads (unlike EditorApplication.timeSinceStartup? it also survives, but be explicit).
            return EditorApplication.timeSinceStartup;
        }

        private const string PumpKey = "Gravito.DevHarness.PumpUntil";
        private static double pumpUntil = -1.0;
        private static bool pausedByPump;
        private static int stepped;

        private static void Tick()
        {
            double now = Now();

            // While "tick" is active, keep the player loop running even when the editor window is not focused.
            if (pumpUntil < 0.0)
            {
                double.TryParse(SessionState.GetString(PumpKey, "0"), out pumpUntil);
            }
            bool pumping = EditorApplication.isPlaying && now < pumpUntil;
            if (pumping && !UnityEditorInternal.InternalEditorUtility.isApplicationActive)
            {
                // The editor does not advance play mode while unfocused: pause and single-step frames instead.
                if (!EditorApplication.isPaused)
                {
                    EditorApplication.isPaused = true;
                    pausedByPump = true;
                }
                EditorApplication.Step();
                stepped++;
            }
            else if (pausedByPump && EditorApplication.isPaused)
            {
                // Focused again (or pumping ended): give play mode back.
                EditorApplication.isPaused = false;
                pausedByPump = false;
            }

            if (now < nextPoll)
            {
                return;
            }
            nextPoll = now + 0.25;

            if (File.Exists(OffSwitch))
            {
                return;
            }

            string queue = SessionState.GetString(QueueKey, "");
            if (File.Exists(CommandPath))
            {
                try
                {
                    string incoming = File.ReadAllText(CommandPath);
                    File.Delete(CommandPath);
                    queue = queue + (queue.Length > 0 && !queue.EndsWith("\n") ? "\n" : "") + incoming.Replace("\r", "");
                    SessionState.SetString(QueueKey, queue);
                    Log("received commands");
                }
                catch (Exception e)
                {
                    Log("read failed: " + e.Message);
                    return;
                }
            }

            if (queue.Trim().Length == 0)
            {
                return;
            }

            double waitUntil;
            double.TryParse(SessionState.GetString(WaitKey, "0"), out waitUntil);
            if (now < waitUntil)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            // Pop one command.
            int nl = queue.IndexOf('\n');
            string line = (nl >= 0 ? queue.Substring(0, nl) : queue).Trim();
            queue = nl >= 0 ? queue.Substring(nl + 1) : "";
            SessionState.SetString(QueueKey, queue);
            if (line.Length == 0 || line.StartsWith("#"))
            {
                return;
            }

            Execute(line, now);
        }

        /// <summary>
        /// Renders Camera.main (with overlay canvases temporarily switched to camera space) into a
        /// RenderTexture and saves a PNG. Works while the editor window is not focused.
        /// </summary>
        private static bool CaptureCamera(string path, int w, int h)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return false;
            }
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            RenderMode[] modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                if (canvases[i].isRootCanvas && canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = cam;
                    canvases[i].planeDistance = cam.nearClipPlane + 0.05f;
                }
            }
            Canvas.ForceUpdateCanvases();
            RenderTexture previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].isRootCanvas)
                {
                    canvases[i].renderMode = modes[i];
                }
            }

            RenderTexture active = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            return true;
        }

        private static void Execute(string line, double now)
        {
            int sp = line.IndexOf(' ');
            string cmd = (sp >= 0 ? line.Substring(0, sp) : line).ToLowerInvariant();
            string arg = sp >= 0 ? line.Substring(sp + 1).Trim() : "";
            try
            {
                switch (cmd)
                {
                    case "refresh":
                        AssetDatabase.Refresh();
                        Log("refresh");
                        break;
                    case "open":
                        if (EditorApplication.isPlaying)
                        {
                            Log("open skipped (playing)");
                            break;
                        }
                        EditorSceneManager.OpenScene(arg, OpenSceneMode.Single);
                        Log("open " + arg);
                        break;
                    case "menu":
                        Log("menu " + arg + " -> " + EditorApplication.ExecuteMenuItem(arg));
                        break;
                    case "play":
                        EditorApplication.isPlaying = true;
                        Log("play");
                        break;
                    case "stop":
                        EditorApplication.isPlaying = false;
                        Log("stop");
                        break;
                    case "wait":
                        double seconds;
                        double.TryParse(arg, out seconds);
                        SessionState.SetString(WaitKey, (now + seconds).ToString("R"));
                        Log("wait " + seconds);
                        break;
                    case "shot":
                        if (!EditorApplication.isPlaying)
                        {
                            Log("shot skipped (not playing)");
                            break;
                        }
                        string dir = Path.GetDirectoryName(arg.Split(' ')[0]);
                        if (!string.IsNullOrEmpty(dir))
                        {
                            Directory.CreateDirectory(dir);
                        }
                        string[] shotArgs = arg.Split(' ');
                        int sw = shotArgs.Length >= 3 ? int.Parse(shotArgs[1]) : 1080;
                        int sh = shotArgs.Length >= 3 ? int.Parse(shotArgs[2]) : 1920;
                        Log(CaptureCamera(shotArgs[0], sw, sh) ? "shot " + arg : "shot failed (no camera)");
                        break;
                    case "background":
                        PlayerSettings.runInBackground = true;
                        Application.runInBackground = true;
                        Log("runInBackground on");
                        break;
                    case "clearlogs":
                        foreach (string f in new[] { "Logs/gravito_console.log", "Logs/gravito_remote.log" })
                        {
                            if (File.Exists(f))
                            {
                                File.Delete(f);
                            }
                        }
                        Log("logs cleared");
                        break;
                    case "log":
                        Log("note: " + arg);
                        break;
                    case "status":
                        Log("status playing=" + EditorApplication.isPlaying + " paused=" + EditorApplication.isPaused +
                            " focused=" + UnityEditorInternal.InternalEditorUtility.isApplicationActive +
                            " compiling=" + EditorApplication.isCompiling + " updating=" + EditorApplication.isUpdating +
                            " frame=" + Time.frameCount + " stepped=" + stepped + " scene=" + EditorSceneManager.GetActiveScene().path);
                        break;
                    case "tick":
                        double tickSeconds;
                        double.TryParse(arg, out tickSeconds);
                        pumpUntil = tickSeconds <= 0.0 ? 0.0 : now + tickSeconds;
                        SessionState.SetString(PumpKey, pumpUntil.ToString("R"));
                        Log("tick " + tickSeconds + "s");
                        break;
                    case "bootstrap":
                        // Calls Gravito.EditorTools.GravitoBootstrap.BuildAll(true) without a compile-time reference.
                        bool invoked = false;
                        foreach (System.Reflection.Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            Type t = asm.GetType("Gravito.EditorTools.GravitoBootstrap");
                            if (t != null)
                            {
                                t.GetMethod("BuildAll").Invoke(null, new object[] { true });
                                invoked = true;
                                break;
                            }
                        }
                        Log(invoked ? "bootstrap done" : "bootstrap type not found");
                        break;
                    default:
                        Log("unknown command: " + line);
                        break;
                }
            }
            catch (Exception e)
            {
                Log("FAILED " + line + " : " + e.GetType().Name + " " + e.Message);
            }
        }
    }
}
