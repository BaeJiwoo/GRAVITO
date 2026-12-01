using Gravito.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravito
{
    /// <summary>Plays music and responds to live mission events independently of the preview and visuals.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MissionManager))]
    public sealed class MissionAudio : MonoBehaviour
    {
        private MissionManager mission;
        private AudioSource music;
        private AudioSource effects;
        private AudioClip launch;
        private AudioClip burn;
        private AudioClip beacon;
        private AudioClip wormhole;
        private AudioClip success;
        private AudioClip collision;
        private AudioClip impact;
        private AudioClip failure;
        private AudioClip select;
        private ToolMode lastMode;
        private int lastAnchorCount;
        private bool hadBurn;

        // Attach at runtime so saved and freshly bootstrapped scenes use the same audio setup.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach(MissionManager.Instance);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            MissionManager activeMission = MissionManager.Instance;
            if (activeMission != null && activeMission.gameObject.scene.handle == scene.handle)
            {
                Attach(activeMission);
            }
        }

        private static void Attach(MissionManager activeMission)
        {
            if (activeMission != null && activeMission.GetComponent<MissionAudio>() == null)
            {
                activeMission.gameObject.AddComponent<MissionAudio>();
            }
        }

        private void Awake()
        {
            mission = GetComponent<MissionManager>();
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                Camera mainCamera = Camera.main;
                GameObject listenerHost = mainCamera != null ? mainCamera.gameObject : gameObject;
                listenerHost.AddComponent<AudioListener>();
            }

            music = CreateSource(0.3f);
            music.clip = LoadClip("Orbit");
            music.loop = true;
            effects = CreateSource(0.45f);
            launch = LoadClip("Launch");
            burn = LoadClip("Burn");
            beacon = LoadClip("Collect");
            wormhole = LoadClip("Wormhole");
            success = LoadClip("Success");
            collision = LoadClip("Collision");
            impact = LoadClip("Impact");
            failure = LoadClip("Failure");
            select = LoadClip("Select");
        }

        private AudioSource CreateSource(float volume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        private static AudioClip LoadClip(string fileName)
        {
            return Resources.Load<AudioClip>("Audio/" + fileName);
        }

        private void OnEnable()
        {
            Progress.SettingsChanged += ApplyVolumes;
            ApplyVolumes();
            RememberPlan();
            mission.StageLoaded += RememberPlan;
            mission.PlanChanged += OnPlanChanged;
            mission.StateChanged += OnStateChanged;
            mission.BurnFired += OnBurnFired;
            mission.BeaconCollected += OnBeaconCollected;
            mission.WormholeJumped += OnWormholeJumped;
            mission.FlightEnded += OnFlightEnded;
            if (music.clip != null)
            {
                music.Play();
            }
        }

        private void OnDisable()
        {
            Progress.SettingsChanged -= ApplyVolumes;
            mission.StageLoaded -= RememberPlan;
            mission.PlanChanged -= OnPlanChanged;
            mission.StateChanged -= OnStateChanged;
            mission.BurnFired -= OnBurnFired;
            mission.BeaconCollected -= OnBeaconCollected;
            mission.WormholeJumped -= OnWormholeJumped;
            mission.FlightEnded -= OnFlightEnded;
            music.Stop();
            effects.Stop();
        }

        private void ApplyVolumes()
        {
            music.volume = 0.3f * Progress.MusicVolume;
            effects.volume = 0.45f * Progress.EffectsVolume;
        }

        private void RememberPlan()
        {
            lastMode = mission.Mode;
            lastAnchorCount = mission.Anchors.Count;
            hadBurn = mission.Plan.HasBurn;
        }

        private void OnPlanChanged()
        {
            if (lastMode != mission.Mode || lastAnchorCount != mission.Anchors.Count || hadBurn != mission.Plan.HasBurn)
            {
                Play(select);
                RememberPlan();
            }
        }

        private void OnStateChanged()
        {
            if (mission.State == MissionState.Flying)
            {
                Play(launch);
            }
        }

        private void OnBurnFired(Vector2 position) { Play(burn); }
        private void OnBeaconCollected(int index) { Play(beacon); }
        private void OnWormholeJumped(Vector2 entry, Vector2 exit) { Play(wormhole); }

        private void OnFlightEnded(FlightState flight)
        {
            switch (flight.status)
            {
                case FlightStatus.Docked: Play(success); break;
                case FlightStatus.Crashed: Play(collision); break;
                case FlightStatus.TooFast: Play(impact); break;
                case FlightStatus.Lost:
                case FlightStatus.Timeout: Play(failure); break;
            }
        }

        private void Play(AudioClip clip)
        {
            if (clip != null)
            {
                effects.PlayOneShot(clip);
            }
        }
    }
}
