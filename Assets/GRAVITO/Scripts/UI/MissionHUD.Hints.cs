using UnityEngine;
using UnityEngine.UI;

namespace Gravito
{
    public partial class MissionHUD
    {
        private FuiFrame guideFrame;
        private Text guideLabel;
        private int shownGuideTier = -1;
        private bool shownGuideFlash;

        private void BuildHintAction(StageDefinition stage, Button reset, float y, float inner)
        {
            guideFrame = null;
            guideLabel = null;
            shownGuideTier = -1;
            if (stage.isSandbox) return;

            const float side = 164f;
            const float guideWidth = 210f;
            TL(RT(reset), Pad, y, side, RowHeight);
            var guide = MakeButton(aimGroup, "", 27, false, Fui.TR | Fui.BL, out guideLabel, out guideFrame);
            TL(RT(guide), Pad + side + Gap, y, guideWidth, RowHeight);
            guide.onClick.AddListener(() =>
            {
                failHint = null;
                MissionManager.Instance.RevealHint();
            });
            TL(RT(launchButton), Pad + side + guideWidth + Gap * 2f, y,
                inner - side * 2f - guideWidth - Gap * 3f, RowHeight);
            TL(RT(removeButton), Pad + inner - side, y, side, RowHeight);
        }

        private void RefreshHintAction(MissionManager mission)
        {
            if (guideFrame == null) return;
            int tier = mission.HintTier;
            bool flash = HintGuide.ShouldHighlight(mission.Stage, mission.HintFailures, tier)
                && Mathf.Repeat(Time.unscaledTime, 1.4f) < 0.7f;
            if (tier == shownGuideTier && flash == shownGuideFlash) return;

            shownGuideFlash = flash;
            shownGuideTier = tier;
            guideFrame.Set(flash ? UIFactory.Warn : UIFactory.AccentDim,
                tier >= 2 ? UIFactory.Violet : UIFactory.Line);
            guideLabel.color = flash ? UIFactory.TextOnAccent : UIFactory.TextMain;
            switch (tier)
            {
                case 0: guideLabel.text = "HINT 1"; break;
                case 1: guideLabel.text = "HINT 2\nMAP"; break;
                case 2: guideLabel.text = "HINT 3\n★★ MAX"; break;
                default: guideLabel.text = "REPLAY\nGHOST"; break;
            }
        }
    }
}
