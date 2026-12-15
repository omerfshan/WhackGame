using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WhackAMole
{
    public enum RunState { Ready, Running, Paused, Won, Lost }

    // The single owner of run state. When SampleScene starts it builds the whole game:
    // garden, holes, moles, mallet, UI and sound.
    [DefaultExecutionOrder(-100)]
    public class WhackGame : MonoBehaviour
    {
        [Header("Goal and time")]
        public int targetScore = 30;
        public float runSeconds = 45f;

        [Header("Difficulty (start -> end)")]
        public float spawnIntervalStart = 0.85f;
        public float spawnIntervalEnd = 0.4f;
        public float upTimeStart = 1.15f;
        public float upTimeEnd = 0.6f;
        public int maxUpStart = 2;
        public int maxUpEnd = 3;
        [Range(0f, 1f)] public float goldenChance = 0.12f;
        public int goldenPoints = 3;

        [Header("Feel")]
        public float hitShake = 0.16f;
        public float missShake = 0.06f;
        public float hitStop = 0.06f;

        public RunState State { get; private set; } = RunState.Ready;
        public int Score { get; private set; }
        public float TimeLeft { get; private set; }
        public event System.Action<RunState> StateChanged;

        static readonly Vector3 PlayCamPos = new(0f, 9f, -7.8f);
        static readonly Vector3 PlayCamLook = new(0f, 0f, 0.4f);
        static readonly Vector3 TitleCenter = new(0f, 0.4f, 0.6f);
        const float HoleRadius = 0.75f;

        readonly List<Mole> moles = new();
        Camera cam;
        Hammer hammer;
        Hud hud;
        SynthAudio sfx;
        float spawnTimer, titlePopTimer, endTimer, shakeTime, shakeDur, shakeAmp;
        int lastSpawn = -1, lastTickSecond = -1;
        Vector3 camPos;
        Quaternion camRot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name != "SampleScene") return;
            if (FindAnyObjectByType<WhackGame>() != null) return;
            new GameObject("WhackGame").AddComponent<WhackGame>();
        }

        void Awake()
        {
            SetupCamera();
            WorldBuilder.SetupLighting();
            WorldBuilder.BuildEnvironment(transform);

            var holes = new GameObject("Delikler").transform;
            holes.SetParent(transform, false);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                var p = new Vector3((col - 1) * 2.3f, 0f, (1 - row) * 2.0f);
                WorldBuilder.BuildHole(holes, p);
                var go = new GameObject("Kostebek");
                go.transform.SetParent(holes, false);
                go.transform.localPosition = p + Vector3.up * 0.3f;
                var m = go.AddComponent<Mole>();
                m.Build();
                m.Popped = OnMolePopped;
                moles.Add(m);
            }

            var audioGo = new GameObject("Ses");
            audioGo.transform.SetParent(transform, false);
            sfx = audioGo.AddComponent<SynthAudio>();
            sfx.Build();

            var hammerGo = new GameObject("Tokmak");
            hammerGo.transform.SetParent(transform, false);
            hammer = hammerGo.AddComponent<Hammer>();
            hammer.game = this;
            hammer.cam = cam;
            hammer.Build();

            var hudGo = new GameObject("Arayuz", typeof(RectTransform));
            hudGo.transform.SetParent(transform, false);
            hud = hudGo.AddComponent<Hud>();
            hud.Build(targetScore, runSeconds);

            ResetRun();
            SetState(RunState.Ready, true);
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 150f;
            TitlePose(0f, out camPos, out camRot);
            cam.transform.SetPositionAndRotation(camPos, camRot);
        }

        static void TitlePose(float t, out Vector3 pos, out Quaternion rot)
        {
            float a = Mathf.Sin(t * 0.12f) * 0.45f;
            pos = TitleCenter + new Vector3(Mathf.Sin(a) * 11f, 6.2f, -Mathf.Cos(a) * 11f);
            rot = Quaternion.LookRotation(TitleCenter + Vector3.up * 0.6f - pos);
        }

        void OnDisable()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
        }

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool restart = kb != null && kb.rKey.wasPressedThisFrame;

            switch (State)
            {
                case RunState.Ready:
                    TickTitleMoles();
                    if (click) StartRun();
                    break;
                case RunState.Running:
                    if (esc) { Pause(true); break; }
                    TickRun();
                    break;
                case RunState.Paused:
                    if (esc) Pause(false);
                    else if (restart) StartRun();
                    break;
                case RunState.Won:
                case RunState.Lost:
                    endTimer += Time.unscaledDeltaTime;
                    if (endTimer > 0.7f && (click || restart)) StartRun();
                    break;
            }
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Vector3 tp;
            Quaternion tr;
            if (State == RunState.Ready) TitlePose(Time.unscaledTime, out tp, out tr);
            else { tp = PlayCamPos; tr = Quaternion.LookRotation(PlayCamLook - PlayCamPos); }

            float k = 1f - Mathf.Exp(-5f * dt);
            camPos = Vector3.Lerp(camPos, tp, k);
            camRot = Quaternion.Slerp(camRot, tr, k);

            Vector3 shake = Vector3.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                shake = Random.insideUnitSphere * shakeAmp * Mathf.Clamp01(shakeTime / shakeDur);
            }
            cam.transform.SetPositionAndRotation(camPos + shake, camRot);
        }

        // ---- run flow ----

        void ResetRun()
        {
            Score = 0;
            TimeLeft = runSeconds;
            spawnTimer = 0.6f;
            lastSpawn = -1;
            lastTickSecond = -1;
            endTimer = 0f;
            foreach (var m in moles) m.ForceHide();
            hud.SetScore(0, targetScore, false);
            hud.SetTime(runSeconds, false);
            hud.ClearFloaters();
        }

        void StartRun()
        {
            ResetRun();
            Time.timeScale = 1f;
            SetState(RunState.Running);
            sfx.Begin();
            hud.Flash(Palette.UiLight, 0.35f, 0.25f);
        }

        void Pause(bool on)
        {
            Time.timeScale = on ? 0f : 1f;
            SetState(on ? RunState.Paused : RunState.Running);
        }

        void EndRun(bool won)
        {
            if (State != RunState.Running) return;
            Time.timeScale = 1f;
            foreach (var m in moles) m.Retreat();
            hud.SetEnd(won, Score, targetScore, runSeconds - TimeLeft);
            SetState(won ? RunState.Won : RunState.Lost);
            if (won)
            {
                sfx.Win();
                hud.Flash(Palette.Accent, 0.6f);
                Debris.Burst(new Vector3(0f, 1.2f, 0.4f), 45, new[] { Palette.Accent, Palette.Flower, Palette.UiLight, Palette.Sky }, 8f, 0.16f, 1.6f);
            }
            else
            {
                sfx.Lose();
                hud.Flash(Palette.Shadow, 0.4f, 0.3f);
            }
        }

        void SetState(RunState s, bool immediate = false)
        {
            State = s;
            bool playing = s == RunState.Running || s == RunState.Paused;
            if (playing && !hammer.gameObject.activeSelf)
            {
                hammer.gameObject.SetActive(true);
                hammer.ResetPose();
            }
            else if (!playing) hammer.gameObject.SetActive(false);
            hammer.SetInputEnabled(s == RunState.Running);
            Cursor.visible = s != RunState.Running;
            hud.SetScreens(s, immediate);
            StateChanged?.Invoke(s);
        }

        void TickRun()
        {
            float dt = Time.deltaTime;
            TimeLeft = Mathf.Max(0f, TimeLeft - dt);
            float p = 1f - TimeLeft / runSeconds;

            int up = 0;
            foreach (var m in moles) if (m.State != Mole.MoleState.Hidden) up++;
            int maxUp = Mathf.RoundToInt(Mathf.Lerp(maxUpStart, maxUpEnd, p));

            spawnTimer -= dt;
            if (spawnTimer <= 0f && up < maxUp)
            {
                SpawnMole(Mathf.Lerp(upTimeStart, upTimeEnd, p), Random.value < goldenChance);
                spawnTimer = Mathf.Lerp(spawnIntervalStart, spawnIntervalEnd, p) * Random.Range(0.75f, 1.25f);
            }

            bool warn = TimeLeft <= 5f;
            hud.SetTime(TimeLeft, warn);
            int sec = Mathf.CeilToInt(TimeLeft);
            if (warn && sec > 0 && sec != lastTickSecond)
            {
                lastTickSecond = sec;
                sfx.Tick();
            }

            if (TimeLeft <= 0f) EndRun(false);
        }

        void TickTitleMoles()
        {
            titlePopTimer -= Time.deltaTime;
            if (titlePopTimer > 0f) return;
            titlePopTimer = Random.Range(0.9f, 1.6f);
            SpawnMole(1.3f, Random.value < 0.2f);
        }

        void SpawnMole(float upTime, bool golden)
        {
            var candidates = new List<int>();
            for (int i = 0; i < moles.Count; i++)
                if (moles[i].State == Mole.MoleState.Hidden && i != lastSpawn) candidates.Add(i);
            if (candidates.Count == 0) return;
            int pick = candidates[Random.Range(0, candidates.Count)];
            lastSpawn = pick;
            moles[pick].Pop(golden ? upTime * 0.8f : upTime, golden);
        }

        void OnMolePopped(Mole m)
        {
            if (State == RunState.Running) sfx.Pop();
        }

        // ---- the mallet ----

        public Mole FindMoleAt(Vector3 p)
        {
            Mole best = null;
            float bestD = HoleRadius;
            foreach (var m in moles)
            {
                if (!m.IsHittable) continue;
                var mp = m.transform.position;
                float d = Vector2.Distance(new Vector2(mp.x, mp.z), new Vector2(p.x, p.z));
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        public float GroundHeightAt(Vector3 p)
        {
            foreach (var m in moles)
            {
                var mp = m.transform.position;
                if (Vector2.Distance(new Vector2(mp.x, mp.z), new Vector2(p.x, p.z)) < HoleRadius) return 0.3f;
            }
            return 0.05f;
        }

        public void OnHammerImpact(Vector3 p)
        {
            if (State != RunState.Running) return;
            var m = FindMoleAt(p);
            if (m != null)
            {
                int pts = m.IsGolden ? goldenPoints : 1;
                Score += pts;
                m.Bonk();
                sfx.Whack();
                sfx.Squeak(m.IsGolden);
                Debris.Burst(p + Vector3.up * 0.1f, 10, new[] { Palette.Soil, Palette.MoleBelly }, 4f, 0.12f, 0.6f);
                Debris.Burst(p + Vector3.up * 0.3f, m.IsGolden ? 14 : 6, new[] { Palette.Accent, Palette.UiLight }, 5f, 0.1f, 0.5f);
                Shake(hitShake, 0.15f);
                StartCoroutine(HitStop(hitStop));
                hud.FloatText(cam.WorldToScreenPoint(p + Vector3.up * 0.6f), "+" + pts, m.IsGolden ? Palette.Accent : Palette.UiLight);
                hud.SetScore(Score, targetScore, true);
                if (Score >= targetScore) EndRun(true);
            }
            else
            {
                sfx.Thud();
                Debris.Burst(p + Vector3.up * 0.05f, 6, new[] { Palette.Soil, Palette.GrassDark }, 2.5f, 0.09f, 0.45f);
                Shake(missShake, 0.1f);
            }
        }

        void Shake(float amp, float dur)
        {
            shakeAmp = amp;
            shakeDur = dur;
            shakeTime = dur;
        }

        IEnumerator HitStop(float dur)
        {
            if (State != RunState.Running || dur <= 0f) yield break;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(dur);
            if (State == RunState.Running) Time.timeScale = 1f;
        }
    }
}
