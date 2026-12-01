using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Gravito.Sim;
using UnityEngine;

namespace Gravito
{
    /// <summary>
    /// Editor-only scripted play for automated checks (inert in player builds).
    /// Reads "Temp/gravito_play.txt" while playing; one command per line:
    ///   stage &lt;index|id&gt; | start | briefing | aim &lt;deg&gt; &lt;power&gt; | window &lt;t&gt; | anchor &lt;x&gt; &lt;y&gt; |
    ///   push &lt;x&gt; &lt;y&gt; | burn &lt;t&gt; | clearburn | reset | hint | mode &lt;aim|anchor|burn|push&gt; | launch | retry |
    ///   abort | next | ff &lt;0|1&gt; | select &lt;0|1&gt; | wait &lt;seconds&gt; | waitflight
    /// (Screenshots: use the editor harness command "shot" in Temp/gravito_cmd.txt.)
    /// Flight results are appended to "Logs/gravito_play.log".
    /// </summary>
    public class DevPlayCommands : MonoBehaviour
    {
#if UNITY_EDITOR
        private const string CommandPath = "Temp/gravito_play.txt";
        private const string LogPath = "Logs/gravito_play.log";

        private readonly Queue<string> queue = new Queue<string>();
        private float nextPoll;
        private float waitUntil;
        private bool waitFlight;

        private void Start()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.FlightEnded += OnFlightEnded;
            }
        }

        private void OnDestroy()
        {
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.FlightEnded -= OnFlightEnded;
            }
        }

        private void OnFlightEnded(FlightState f)
        {
            MissionManager m = MissionManager.Instance;
            Log(string.Format(CultureInfo.InvariantCulture,
                "RESULT stage={0} status={1} stars={2} t={3:0.000} v={4:0.000} beacons={5} pos=({6:0.000},{7:0.000}) attempts={8}",
                m.Stage.id, f.status, m.LastStars, f.FlightTime, f.arrivalSpeed, f.beacons, f.position.x, f.position.y, m.Attempts));
            waitFlight = false;
        }

        private static void Log(string line)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.AppendAllText(LogPath, "[" + System.DateTime.Now.ToString("HH:mm:ss") + "] " + line + "\n");
            }
            catch (IOException)
            {
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + 0.2f;
                if (File.Exists(CommandPath))
                {
                    try
                    {
                        foreach (string l in File.ReadAllLines(CommandPath))
                        {
                            if (l.Trim().Length > 0)
                            {
                                queue.Enqueue(l.Trim());
                            }
                        }
                        File.Delete(CommandPath);
                    }
                    catch (IOException)
                    {
                    }
                }
            }

            MissionManager m = MissionManager.Instance;
            while (queue.Count > 0 && m != null && Time.unscaledTime >= waitUntil && !waitFlight)
            {
                Execute(m, queue.Dequeue());
            }
        }

        private void Execute(MissionManager m, string line)
        {
            string[] a = line.Split(' ');
            CultureInfo ci = CultureInfo.InvariantCulture;
            try
            {
                switch (a[0])
                {
                    case "stage":
                        if (a[1] == StageLibrary.SandboxId) m.LoadSandbox();
                        else
                        {
                            int index;
                            m.LoadEditorStage(int.TryParse(a[1], out index) ? index : StageLibrary.IndexOf(a[1]));
                        }
                        break;
                    case "start": m.BeginAiming(); break;
                    case "briefing": m.ShowBriefing(); break;
                    case "aim": m.SetAim(float.Parse(a[1], ci), float.Parse(a[2], ci)); break;
                    case "window": m.SetLaunchTime(float.Parse(a[1], ci)); break;
                    case "anchor": m.PlaceAnchor(new Vector2(float.Parse(a[1], ci), float.Parse(a[2], ci)), false); break;
                    case "push": m.PlaceAnchor(new Vector2(float.Parse(a[1], ci), float.Parse(a[2], ci)), true); break;
                    case "burn": m.SetBurnTime(float.Parse(a[1], ci)); break;
                    case "clearburn": m.ClearBurn(); break;
                    case "reset": m.ResetPlan(); break;
                    case "hint":
                        m.RevealHint();
                        Log("HINT stage=" + m.Stage.id + " tier=" + m.HintTier + " regions=" + m.HintRegions.Count
                            + " answerSamples=" + m.AnswerGhostSamples.Count);
                        break;
                    case "mode":
                        switch (a[1])
                        {
                            case "anchor": m.SetMode(ToolMode.Anchor); break;
                            case "burn": m.SetMode(ToolMode.Burn); break;
                            case "push": m.SetMode(ToolMode.Push); break;
                            default: m.SetMode(ToolMode.Aim); break;
                        }
                        break;
                    case "launch": m.Launch(); break;
                    case "retry": m.Retry(); break;
                    case "abort": m.Abort(); break;
                    case "next": m.LoadNext(); break;
                    case "ff": m.FastForward = a[1] == "1"; break;
                    case "select":
                        if (MissionHUD.Instance != null) MissionHUD.Instance.ShowSelect(a[1] == "1");
                        break;
                    case "wait": waitUntil = Time.unscaledTime + float.Parse(a[1], ci); break;
                    case "waitflight": waitFlight = m.State == MissionState.Flying; break;
                    default:
                        Log("unknown: " + line);
                        return;
                }
                Log("ok: " + line);
            }
            catch (System.Exception e)
            {
                Log("FAILED: " + line + " -> " + e.GetType().Name + ": " + e.Message);
            }
        }
#endif
    }
}
