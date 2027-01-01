using UnityEngine;

namespace CatchUp
{
    internal sealed class TransitionUI
    {
        private readonly RectTransform black;
        private readonly AudioManager audio;
        private bool started;

        internal TransitionUI(FlowUI ui, Transform page, RectTransform root, bool timedOut)
        {
            audio = AudioManager.Instance;
            audio.StopBgm();
            LeadIn = timedOut ? 0.65f : 0f;
            if (timedOut)
                ui.Text(root, "來不及了！", 0, 0, 900, 160, 88, Color.white).gameObject.AddComponent<UnityEngine.UI.Outline>();
            black = FlowUI.Cover(page, Color.black);
            black.gameObject.SetActive(false);
            Tick(0f);
        }

        private float LeadIn { get; }

        internal bool Tick(float elapsed)
        {
            if (!started && elapsed >= LeadIn)
            {
                started = true;
                black.gameObject.SetActive(true);
                audio.PlaySfx(AudioKeys.DoorClose);
                audio.PlaySfx(AudioKeys.Bus);
            }

            return elapsed >= LeadIn + 3f;
        }
    }
}
