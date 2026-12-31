using SecondSky.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SecondSky
{
    /// <summary>
    /// Screen-space-camera uGUI so the objective, prompt and dialogue render into camera
    /// captures as well as the game view. Styling mirrors the Godot panel (navy fill, gold rim).
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        public static readonly Color Navy = new(0.08f, 0.13f, 0.19f, 0.94f);
        public static readonly Color Gold = new(0.89f, 0.76f, 0.48f, 1f);
        public static readonly Color Paper = new(0.97f, 0.93f, 0.84f, 1f);

        private Camera _camera;
        private Text _objective;
        private RectTransform _prompt;
        private Text _promptText;
        private RectTransform _box;
        private Text _speaker;
        private Text _line;
        private Vector3 _promptWorld;

        public void Build(Camera cam)
        {
            _camera = cam;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var objective = Panel("Objective", new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(610f, 178f));
            Label(objective, "Header", "\u25c6  PORT CALLOWAY", 26, Gold, new Vector2(34f, -18f), new Vector2(540f, 40f));
            _objective = Label(objective, "Text", "", 34, Paper, new Vector2(34f, -62f), new Vector2(550f, 100f));

            _prompt = Panel("Prompt", new Vector2(0f, 0f), Vector2.zero, new Vector2(270f, 70f));
            _prompt.anchorMin = _prompt.anchorMax = Vector2.zero;
            _promptText = Label(_prompt, "Text", "", 32, Paper, new Vector2(22f, -12f), new Vector2(240f, 50f));
            _prompt.gameObject.SetActive(false);

            _box = Panel("Dialogue", new Vector2(0.5f, 0f), new Vector2(-640f, 260f), new Vector2(1280f, 220f));
            _speaker = Label(_box, "Speaker", "", 30, Gold, new Vector2(40f, -22f), new Vector2(600f, 44f));
            _line = Label(_box, "Line", "", 34, Paper, new Vector2(40f, -74f), new Vector2(1200f, 130f));
            _box.gameObject.SetActive(false);
        }

        public void SetObjective(string text) => _objective.text = text;

        public void SetPrompt(string text, Vector3 world)
        {
            bool show = !string.IsNullOrEmpty(text);
            _prompt.gameObject.SetActive(show);
            if (!show) return;
            _promptText.text = text;
            _promptWorld = world + Vector3.up * 2.6f;
        }

        public void ShowLine(Line line)
        {
            _box.gameObject.SetActive(true);
            _speaker.text = line.Speaker.ToUpperInvariant();
            _line.text = line.Text;
        }

        public void HideLine() => _box.gameObject.SetActive(false);

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (_prompt == null || !_prompt.gameObject.activeSelf || _camera == null) return;
            Vector3 viewport = _camera.WorldToViewportPoint(_promptWorld);
            // Keep the whole panel on screen and clear of the objective card in the top-left corner.
            float width = 1920f * Aspect();
            float x = Mathf.Clamp(viewport.x * width - 135f, 24f, width - 270f - 24f);
            float y = Mathf.Clamp(viewport.y * 1080f, 24f, 1080f - 260f);
            _prompt.anchoredPosition = new Vector2(x, y);
        }

        private float Aspect() => _camera.aspect / (16f / 9f);

        private RectTransform Panel(string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = Navy;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(3f, -3f);
            return rect;
        }

        private static Text Label(RectTransform parent, string name, string text, int size, Color color,
            Vector2 position, Vector2 extent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = extent;
            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.color = color;
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.1f;
            return label;
        }
    }
}
