using System;
using System.Globalization;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Shore;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Ending
{
    public sealed class ResultPanel : MonoBehaviour
    {
        [field: SerializeField] public Canvas PanelCanvas { get; private set; }
        [field: SerializeField] public Button RetryButton { get; private set; }
        [field: SerializeField] public Button TitleButton { get; private set; }
        public string SummaryText => summary != null ? summary.text : string.Empty;
        [SerializeField] private Text summary;
        [SerializeField] private SceneFlow flow;
        [SerializeField] private Transform head;
        private RunStats displayedStats;
        private bool displayedBasket;
        private bool headsetPlaced;
        private void PlaceResults()
        {
            if (!HeadsetUiMaterial.IsHeadset) { WorldSpaceUI.PlaceInFront(PanelCanvas.transform, head); return; }
            if (head == null || headsetPlaced) return;
            if (PanelCanvas.transform.Find("Result Backdrop") == null)
            {
                var backdrop = RoundedPanel.Create(PanelCanvas.transform, "Result Backdrop", Vector2.zero,
                    new Vector2(1200f, 900f), EyesOnTheLight.Story.StoryPanel.Backdrop);
                backdrop.transform.SetAsFirstSibling();
            }
            PanelCanvas.transform.localScale = Vector3.one * 0.001f;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward = Quaternion.Euler(0f, 28f, 0f) * forward;
            PanelCanvas.transform.SetPositionAndRotation(head.position + forward * 1.6f, Quaternion.LookRotation(forward, Vector3.up));
            HeadsetUiMaterial.Apply(PanelCanvas); headsetPlaced = true;
        }

        public void Configure(SceneFlow sceneFlow, Transform cameraHead, Font font = null)
        {
            Localization.Changed -= RefreshSummary;
            Localization.Changed += RefreshSummary;
            flow = sceneFlow;
            head = cameraHead;
            if (PanelCanvas == null)
            {
                PanelCanvas = WorldSpaceUI.CreateCanvas("Results", transform, new Vector2(1200f, 900f),
                    head != null ? head.GetComponent<Camera>() : null, true);
                summary = WorldSpaceUI.CreateText(PanelCanvas.transform, "Run Results", string.Empty,
                    new Vector2(0f, 80f), new Vector2(1100f, 600f), 48, font);
                RetryButton = WorldSpaceUI.CreateButton(PanelCanvas.transform, "retry",
                    new Vector2(-220f, -340f), Retry, font);
                TitleButton = WorldSpaceUI.CreateButton(PanelCanvas.transform, "title",
                    new Vector2(220f, -340f), ReturnToTitle, font);
                PanelCanvas.gameObject.SetActive(false);
            }
            UiFont.Apply(PanelCanvas, font);
            WorldSpaceUI.PlaceInFront(PanelCanvas.transform, head);
            BindButtons();
        }

        private void OnEnable() { UiFont.Apply(PanelCanvas); BindButtons(); Localization.Changed -= RefreshSummary; Localization.Changed += RefreshSummary; }
        private void OnDisable() => Localization.Changed -= RefreshSummary;
        private void OnDestroy() => Localization.Changed -= RefreshSummary;
        private void BindButtons()
        {
            if (RetryButton != null)
            {
                RetryButton.onClick.RemoveListener(Retry);
                RetryButton.onClick.AddListener(Retry);
            }
            if (TitleButton != null)
            {
                TitleButton.onClick.RemoveListener(ReturnToTitle);
                TitleButton.onClick.AddListener(ReturnToTitle);
            }
        }

        public void Show(RunStats stats = null)
        {
            if (PanelCanvas == null) Configure(flow, head != null ? head : Camera.main != null ? Camera.main.transform : null);
            stats = stats ?? RunStats.Current;
            displayedStats = stats;
            displayedBasket = ShoreRunProgress.BasketLoaded;
            RefreshSummary();
            PlaceResults();
            PanelCanvas.gameObject.SetActive(true);
        }
        private void RefreshSummary()
        {
            if (this == null) { Localization.Changed -= RefreshSummary; return; }
            var stats = displayedStats;
            if (stats == null || summary == null) return;
            int hits = 0;
            int dodges = 0;
            foreach (int count in stats.HitsPerType.Values) hits += count;
            foreach (int count in stats.DodgesPerType.Values) dodges += count;
            summary.text = Localization.Format("result_summary", Localization.Text("time"), FormatTime(stats.Time),
                Localization.Text("rescues"), stats.Rescues, Localization.Text("dodged"), dodges,
                Localization.Text("hits"), hits, Localization.Format("stars", FormatStars(stats.GetStarRating())));
            if (displayedBasket) summary.text += "\n" + Localization.Format("badge_format", Localization.Text("badge_baskets"));
        }

        public void Hide() { if (PanelCanvas != null) PanelCanvas.gameObject.SetActive(false); }
        public void Retry() => (flow != null ? flow : SceneFlow.EnsureInstance()).GoTo(SceneNames.S1_Boat);
        public void ReturnToTitle() => (flow != null ? flow : SceneFlow.EnsureInstance()).GoTo(SceneNames.S0_Lakeshore);

        public static string FormatTime(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f) seconds = 0f;
            long wholeSeconds = (long)Math.Floor(Math.Min(seconds, int.MaxValue));
            return (wholeSeconds / 60).ToString(CultureInfo.InvariantCulture) + ":"
                + (wholeSeconds % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        public static string FormatStars(int stars)
        {
            int count = Math.Max(0, Math.Min(3, stars));
            return new string('★', count) + new string('☆', 3 - count);
        }
    }
}
