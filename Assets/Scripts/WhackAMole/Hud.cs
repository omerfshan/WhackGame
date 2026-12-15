using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WhackAMole
{
    // Screens (title, in-game, paused, game over) built with uGUI from code.
    public class Hud : MonoBehaviour
    {
        Font font;
        RectTransform root, goalFill, timePanel;
        CanvasGroup hudGroup, titleGroup, pauseGroup, endGroup;
        Text scoreText, timeText, titlePrompt, endBanner, endStats, endPrompt;
        Image flash;
        bool timeWarn;
        float goalShown;
        Coroutine goalCo, punchCo, bannerCo, flashCo;
        readonly Dictionary<CanvasGroup, Coroutine> fades = new();
        readonly List<GameObject> floaters = new();

        public void Build(int target, float seconds)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)transform;

            var panelColor = Palette.WithAlpha(Palette.UiDark, 0.82f);
            var captionColor = Palette.WithAlpha(Palette.UiLight, 0.7f);
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);

            // In-game HUD
            hudGroup = Group("Oyun");
            var sp = Node("PuanPanel", hudGroup.transform, topLeft, topLeft, topLeft, new Vector2(40f, -40f), new Vector2(440f, 150f));
            Img(sp, panelColor);
            Txt(Node("Baslik", sp, topLeft, topLeft, topLeft, new Vector2(26f, -14f), new Vector2(380f, 40f)), "PUAN", 30, captionColor, TextAnchor.UpperLeft, false);
            scoreText = Txt(Node("Puan", sp, topLeft, topLeft, topLeft, new Vector2(26f, -46f), new Vector2(380f, 70f)), "0 / " + target, 64, Palette.UiLight, TextAnchor.UpperLeft);
            var bar = Node("HedefBar", sp, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(-52f, 16f));
            Img(bar, Palette.WithAlpha(Palette.UiLight, 0.18f));
            goalFill = Node("Dolgu", bar, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Img(goalFill, Palette.Accent);

            timePanel = Node("SurePanel", hudGroup.transform, topRight, topRight, topRight, new Vector2(-40f, -40f), new Vector2(260f, 150f));
            Img(timePanel, panelColor);
            Txt(Node("Baslik", timePanel, topRight, topRight, topRight, new Vector2(-26f, -14f), new Vector2(220f, 40f)), "SÜRE", 30, captionColor, TextAnchor.UpperRight, false);
            timeText = Txt(Node("Sure", timePanel, topRight, topRight, topRight, new Vector2(-26f, -46f), new Vector2(220f, 70f)), Mathf.CeilToInt(seconds).ToString(), 64, Palette.UiLight, TextAnchor.UpperRight);

            var bottom = new Vector2(0.5f, 0f);
            Txt(Node("Ipucu", hudGroup.transform, bottom, bottom, bottom, new Vector2(0f, 24f), new Vector2(900f, 40f)), "ESC: duraklat", 26, captionColor, TextAnchor.MiddleCenter);

            // Title
            titleGroup = Group("Baslik");
            Img(Fill("Perde", titleGroup.transform), Palette.WithAlpha(Palette.UiDark, 0.3f));
            var title = Centered(titleGroup.transform, "Isim", "KÖSTEBEK AVI", 150, Palette.Accent, 0.63f);
            title.GetComponent<Shadow>().effectDistance = new Vector2(7f, -7f);
            Centered(titleGroup.transform, "Aciklama", $"Tokmağı fareyle salla: {Mathf.CeilToInt(seconds)} saniyede {target} köstebek vur!", 40, Palette.UiLight, 0.49f);
            Centered(titleGroup.transform, "Altin", "Altın köstebek = 3 puan", 34, Palette.Accent, 0.43f);
            titlePrompt = Centered(titleGroup.transform, "Komut", "BAŞLAMAK İÇİN TIKLA", 46, Palette.UiLight, 0.25f);

            // Paused
            pauseGroup = Group("Duraklat");
            Img(Fill("Perde", pauseGroup.transform), Palette.WithAlpha(Palette.UiDark, 0.72f));
            Centered(pauseGroup.transform, "Baslik", "DURAKLATILDI", 110, Palette.Accent, 0.58f);
            Centered(pauseGroup.transform, "Komut", "ESC: devam et        R: baştan başla", 40, Palette.UiLight, 0.44f);

            // Game over
            endGroup = Group("Son");
            Img(Fill("Perde", endGroup.transform), Palette.WithAlpha(Palette.UiDark, 0.6f));
            endBanner = Centered(endGroup.transform, "Banner", "", 140, Palette.Accent, 0.62f);
            endBanner.GetComponent<Shadow>().effectDistance = new Vector2(7f, -7f);
            endStats = Centered(endGroup.transform, "Istatistik", "", 50, Palette.UiLight, 0.47f);
            endPrompt = Centered(endGroup.transform, "Komut", "TEKRAR OYNAMAK İÇİN TIKLA", 44, Palette.UiLight, 0.3f);

            flash = Img(Fill("Flas", root), Palette.WithAlpha(Palette.Accent, 0f));
        }

        // ---- API ----

        public void SetScreens(RunState s, bool immediate)
        {
            Show(titleGroup, s == RunState.Ready, immediate);
            Show(hudGroup, s == RunState.Running || s == RunState.Paused, immediate);
            Show(pauseGroup, s == RunState.Paused, immediate);
            bool end = s == RunState.Won || s == RunState.Lost;
            Show(endGroup, end, immediate);
            if (end)
            {
                if (bannerCo != null) StopCoroutine(bannerCo);
                bannerCo = StartCoroutine(BannerIn());
            }
        }

        public void SetEnd(bool won, int score, int target, float elapsed)
        {
            endBanner.text = won ? "KAZANDIN!" : "SÜRE BİTTİ!";
            endBanner.color = won ? Palette.Accent : Palette.UiLight;
            endStats.text = won
                ? $"{score} puan, {elapsed:0.0} saniyede"
                : $"{score} / {target} puan topladın";
        }

        public void SetScore(int score, int target, bool animate)
        {
            scoreText.text = $"{score} / {target}";
            float to = target > 0 ? Mathf.Clamp01(score / (float)target) : 0f;
            if (goalCo != null) StopCoroutine(goalCo);
            if (!animate)
            {
                goalShown = to;
                ApplyGoal();
                scoreText.rectTransform.localScale = Vector3.one;
                return;
            }
            float from = goalShown;
            goalCo = StartCoroutine(Ease.Tween(0.3f, k => { goalShown = Mathf.LerpUnclamped(from, to, k); ApplyGoal(); }, Ease.OutCubic));
            if (punchCo != null) StopCoroutine(punchCo);
            punchCo = StartCoroutine(Punch(scoreText.rectTransform, 1.3f, 0.2f));
        }

        public void SetTime(float t, bool warn)
        {
            timeText.text = Mathf.CeilToInt(t).ToString();
            timeText.color = warn ? Palette.Warn : Palette.UiLight;
            timeWarn = warn;
        }

        public void Flash(Color c, float alpha, float duration = 0.15f)
        {
            if (flashCo != null) StopCoroutine(flashCo);
            flashCo = StartCoroutine(Ease.Tween(duration, k => flash.color = Palette.WithAlpha(c, Mathf.Lerp(alpha, 0f, k)), Ease.OutCubic));
        }

        public void FloatText(Vector3 screenPos, string s, Color c)
        {
            if (screenPos.z < 0f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPos, null, out var local);
            var center = new Vector2(0.5f, 0.5f);
            var rt = Node("Yazi", root, center, center, center, local, new Vector2(300f, 100f));
            var t = Txt(rt, s, 76, c, TextAnchor.MiddleCenter);
            floaters.Add(rt.gameObject);
            StartCoroutine(FloatRoutine(rt, t, local));
        }

        public void ClearFloaters()
        {
            foreach (var f in floaters) if (f != null) Destroy(f);
            floaters.Clear();
        }

        // ---- internals ----

        void Update()
        {
            float a = Mathf.Lerp(0.5f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
            titlePrompt.color = Palette.WithAlpha(Palette.UiLight, a);
            endPrompt.color = Palette.WithAlpha(Palette.UiLight, a);
            timePanel.localScale = timeWarn
                ? Vector3.one * (1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI)))
                : Vector3.one;
        }

        void ApplyGoal() => goalFill.anchorMax = new Vector2(goalShown, 1f);

        IEnumerator Punch(RectTransform rt, float peak, float dur)
        {
            yield return Ease.Tween(dur * 0.4f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1f, peak, k), Ease.OutCubic);
            yield return Ease.Tween(dur * 0.6f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(peak, 1f, k), Ease.OutBack);
        }

        IEnumerator BannerIn()
        {
            var rt = endBanner.rectTransform;
            rt.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(0.05f);
            yield return Ease.Tween(0.35f, k => rt.localScale = Vector3.one * k, Ease.OutBack);
        }

        IEnumerator FloatRoutine(RectTransform rt, Text t, Vector2 start)
        {
            var c = t.color;
            yield return Ease.Tween(0.65f, k =>
            {
                rt.anchoredPosition = start + Vector2.up * 90f * Ease.OutCubic(k);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(Mathf.Min(1f, k * 4f)));
                t.color = Palette.WithAlpha(c, 1f - Ease.InCubic(k));
            }, Ease.Linear);
            floaters.Remove(rt.gameObject);
            Destroy(rt.gameObject);
        }

        void Show(CanvasGroup g, bool on, bool immediate)
        {
            float to = on ? 1f : 0f;
            if (fades.TryGetValue(g, out var running) && running != null) StopCoroutine(running);
            if (immediate) { g.alpha = to; return; }
            float from = g.alpha;
            fades[g] = StartCoroutine(Ease.Tween(0.25f, k => g.alpha = Mathf.LerpUnclamped(from, to, k), Ease.OutCubic));
        }

        RectTransform Node(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        RectTransform Fill(string name, Transform parent) =>
            Node(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        CanvasGroup Group(string name)
        {
            var g = Fill(name, root).gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.interactable = false;
            g.blocksRaycasts = false;
            return g;
        }

        Image Img(RectTransform rt, Color c)
        {
            var i = rt.gameObject.AddComponent<Image>();
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        Text Txt(RectTransform rt, string s, int size, Color c, TextAnchor anchor, bool shadow = true)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = Palette.WithAlpha(Palette.UiDark, 0.85f);
                sh.effectDistance = new Vector2(3f, -3f);
            }
            return t;
        }

        Text Centered(Transform parent, string name, string s, int size, Color c, float yAnchor)
        {
            var a = new Vector2(0.5f, yAnchor);
            var rt = Node(name, parent, a, a, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, size * 1.4f));
            return Txt(rt, s, size, c, TextAnchor.MiddleCenter);
        }
    }
}
