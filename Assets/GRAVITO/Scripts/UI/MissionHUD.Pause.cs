using UnityEngine;
using UnityEngine.UI;

namespace Gravito
{
    public partial class MissionHUD
    {
        private GameObject pauseMenu;
        private Text musicValue, effectsValue, vibrationValue, defaultFineValue;

        private void AddOverlayMenuButton(RectTransform panel)
        {
            Text label;
            FuiFrame frame;
            Button button = MakeButton(panel, "MENU", 24, false, Fui.TL | Fui.BR, out label, out frame);
            TR(RT(frame), 214f, 8f, 122f, 48f);
            button.onClick.AddListener(() => ShowPauseMenu(true));
        }

        public void TogglePauseMenu()
        {
            if (select.activeSelf) ShowSelect(false);
            else ShowPauseMenu(!pauseMenu.activeSelf);
        }

        public void AdvanceFromResult()
        {
            MissionManager mission = MissionManager.Instance;
            if (mission.HasNextStage || mission.StageIndex == StageLibrary.Count - 1) mission.LoadNext();
            else ShowSelect(true);
        }

        private void ShowPauseMenu(bool show)
        {
            if (show) RefreshSettingsText();
            pauseMenu.SetActive(show);
            MissionManager.Instance.SetPaused(show);
        }

        private void BuildPauseMenu()
        {
            RectTransform body, panel;
            pauseMenu = Overlay("PauseMenu", "PAUSED", out body, out panel, 840f, 950f);
            musicValue = AddVolumeRow(body, true, 35f);
            effectsValue = AddVolumeRow(body, false, 148f);

            FuiFrame frame;
            Button vibration = MakeButton(body, "VIBRATION", 31, false, Fui.TL | Fui.BR, out vibrationValue, out frame);
            TL(RT(frame), 54f, 280f, 348f, 100f);
            vibration.onClick.AddListener(() =>
            {
                Progress.SetSettings(Progress.MusicVolume, Progress.EffectsVolume, !Progress.Vibration, Progress.FineDefault);
                RefreshSettingsText();
            });
            Button fine = MakeButton(body, "DEFAULT FINE", 31, false, Fui.TL | Fui.BR, out defaultFineValue, out frame);
            TL(RT(frame), 438f, 280f, 348f, 100f);
            fine.onClick.AddListener(() =>
            {
                bool next = !Progress.FineDefault;
                Progress.SetSettings(Progress.MusicVolume, Progress.EffectsVolume, Progress.Vibration, next);
                FineMode = next;
                RefreshSettingsText();
            });

            Text label;
            Button resume = MakeButton(body, "RESUME", 40, true, Fui.TL | Fui.BR, out label, out frame);
            TL(RT(frame), 54f, 455f, 732f, 110f);
            resume.onClick.AddListener(() => ShowPauseMenu(false));
            Button restart = MakeButton(body, "RESTART MISSION", 34, false, Fui.TL | Fui.BR, out label, out frame);
            TL(RT(frame), 54f, 586f, 732f, 100f);
            restart.onClick.AddListener(() => MissionManager.Instance.RestartStage());
            Button missions = MakeButton(body, "MISSION SELECT", 34, false, Fui.TL | Fui.BR, out label, out frame);
            TL(RT(frame), 54f, 708f, 732f, 100f);
            missions.onClick.AddListener(() => ShowSelect(true));
        }

        private Text AddVolumeRow(RectTransform parent, bool music, float y)
        {
            string name = music ? "MUSIC" : "SFX";
            Text value = UIFactory.Text(name, parent, "", 36, TextAnchor.MiddleLeft, UIFactory.TextMain);
            TL(RT(value), 54f, y, 430f, 94f);
            Text label;
            FuiFrame frame;
            Button down = MakeButton(parent, "−", 44, false, Fui.TL | Fui.BL, out label, out frame);
            TL(RT(frame), 505f, y, 128f, 94f);
            down.onClick.AddListener(() => ChangeVolume(music, -0.1f));
            Button up = MakeButton(parent, "+", 44, false, Fui.TR | Fui.BR, out label, out frame);
            TL(RT(frame), 658f, y, 128f, 94f);
            up.onClick.AddListener(() => ChangeVolume(music, 0.1f));
            return value;
        }

        private void ChangeVolume(bool music, float step)
        {
            int percent = Mathf.RoundToInt((music ? Progress.MusicVolume : Progress.EffectsVolume) * 10f);
            float changed = Mathf.Clamp01(percent / 10f + step);
            Progress.SetSettings(music ? changed : Progress.MusicVolume, music ? Progress.EffectsVolume : changed,
                Progress.Vibration, Progress.FineDefault);
            RefreshSettingsText();
        }

        private void RefreshSettingsText()
        {
            musicValue.text = "MUSIC  " + Mathf.RoundToInt(Progress.MusicVolume * 100f) + "%";
            effectsValue.text = "SFX  " + Mathf.RoundToInt(Progress.EffectsVolume * 100f) + "%";
            vibrationValue.text = "VIBRATION  " + (Progress.Vibration ? "ON" : "OFF");
            defaultFineValue.text = "DEFAULT FINE  " + (Progress.FineDefault ? "ON" : "OFF");
        }
    }
}
