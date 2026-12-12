using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using UnityEngine;

namespace EyesOnTheLight.Ending
{
    public sealed class EndingSequence : MonoBehaviour
    {
        public static string EndingText => Localization.Text("ending");
        public WeatherController weather;
        public Subtitle subtitle;
        public ResultPanel resultPanel;
        public AudioSource narration;
        public float resultDelay = 4f;
        [SerializeField] private Transform head;
        [SerializeField] private SceneFlow flow;
        private float elapsed;
        private bool begun;
        private bool shown;

        public void Configure(SceneFlow sceneFlow, Transform cameraHead, Subtitle subtitles = null,
            ResultPanel panel = null, WeatherController weatherController = null, AudioSource narrationSource = null,
            Font font = null)
        {
            flow = sceneFlow;
            head = cameraHead;
            subtitle = subtitles;
            weather = weatherController;
            narration = narrationSource;
            resultPanel = panel;
            if (resultPanel == null)
            {
                resultPanel = new GameObject("Result Panel").AddComponent<ResultPanel>();
                resultPanel.transform.SetParent(transform, false);
            }
            resultPanel.Configure(flow, head, font);
            resultPanel.Hide();
            if (subtitle == null)
            {
                subtitle = new GameObject("Ending Subtitle").AddComponent<Subtitle>();
                subtitle.transform.SetParent(transform, false);
                subtitle.Configure(head, font);
            }
        }

        private void Start() { if (!begun) Begin(); }
        public void Begin()
        {
            if (begun) return;
            if (resultPanel == null) Configure(flow, head != null ? head : Camera.main != null ? Camera.main.transform : null,
                subtitle, resultPanel, weather, narration);
            begun = true;
            elapsed = 0f;
            RunStats.Current.StopTimer();
            if (weather == null) weather = FindAnyObjectByType<WeatherController>();
            weather?.SetCalm();
            GameAudio.Play("rescue_swell", Vector3.zero, false);
            if (subtitle != null) subtitle.Configure(head, UiFont.Default);
            subtitle?.ShowKey("ending");
            if (narration != null && narration.clip != null) narration.Play();
        }

        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (!begun || shown || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            elapsed += dt;
            if (elapsed < resultDelay) return;
            shown = true;
            subtitle?.Clear();
            resultPanel.Show(RunStats.Current);
        }
    }
}
