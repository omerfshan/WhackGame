using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WhackAMole
{
    // All sounds are synthesized at startup, so no audio files are needed.
    public class SynthAudio : MonoBehaviour
    {
        const int SR = 44100;
        const float Tau = Mathf.PI * 2f;

        AudioSource hit, voice, ui;
        AudioClip whack, squeak, chime, thud, pop, tick, begin, win, lose;
        System.Random rng = new(7);

        public void Build()
        {
            hit = NewSource();
            voice = NewSource();
            ui = NewSource();

            whack = Make("whack", 0.22f, t =>
                Mathf.Sin(Tau * (150f * t - 120f * t * t)) * Mathf.Exp(-t * 22f) * 0.85f + Noise() * Mathf.Exp(-t * 70f) * 0.45f);

            squeak = Make("squeak", 0.16f, t =>
                Mathf.Sin(Tau * (900f * t + 2000f * t * t) + Mathf.Sin(Tau * 30f * t) * 2f) * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.3f);

            chime = Make("chime", 0.4f, t => (Tone(t, 0f, 1318.5f, 14f) + Tone(t, 0.08f, 1975.5f, 9f)) * 0.3f);

            float lp = 0f;
            thud = Make("thud", 0.18f, t =>
            {
                lp += (Noise() - lp) * 0.08f;
                return lp * 2.5f * Mathf.Exp(-t * 30f) + Mathf.Sin(Tau * 80f * t) * Mathf.Exp(-t * 25f) * 0.5f;
            });

            pop = Make("pop", 0.08f, t => Mathf.Sin(Tau * (350f * t + 2500f * t * t)) * Mathf.Sin(Mathf.PI * t / 0.08f) * 0.22f);
            tick = Make("tick", 0.05f, t => Mathf.Sin(Tau * 2000f * t) * Mathf.Exp(-t * 90f) * 0.35f);
            begin = Make("begin", 0.35f, t => (Tone(t, 0f, 783.99f, 10f) + Tone(t, 0.09f, 1046.5f, 7f)) * 0.3f);
            win = Make("win", 0.9f, t =>
                (Tone(t, 0f, 523.25f, 8f) + Tone(t, 0.11f, 659.25f, 8f) + Tone(t, 0.22f, 783.99f, 8f) + Tone(t, 0.33f, 1046.5f, 4f)) * 0.28f);
            lose = Make("lose", 1.0f, t =>
                (Tone(t, 0f, 392f, 6f) + Tone(t, 0.2f, 329.63f, 6f) + Tone(t, 0.4f, 261.63f * (1f - Mathf.Max(0f, t - 0.4f) * 0.08f), 3f)) * 0.28f);
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        public void Whack() { hit.pitch = Random.Range(0.9f, 1.1f); hit.PlayOneShot(whack, 0.9f); }
        public void Thud() { hit.pitch = Random.Range(0.9f, 1.1f); hit.PlayOneShot(thud, 0.7f); }
        public void Squeak(bool golden) { voice.pitch = Random.Range(0.92f, 1.12f); voice.PlayOneShot(golden ? chime : squeak); }
        public void Pop() { voice.pitch = Random.Range(0.9f, 1.15f); voice.PlayOneShot(pop, 0.6f); }
        public void Tick() => ui.PlayOneShot(tick);
        public void Begin() => ui.PlayOneShot(begin);
        public void Win() => ui.PlayOneShot(win);
        public void Lose() => ui.PlayOneShot(lose);

        float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static float Tone(float t, float start, float freq, float decay)
        {
            if (t < start) return 0f;
            float u = t - start;
            float env = Mathf.Min(1f, u / 0.005f) * Mathf.Exp(-u * decay);
            return (Mathf.Sin(Tau * freq * u) + 0.3f * Mathf.Sin(Tau * freq * 2f * u)) * env;
        }

        static AudioClip Make(string name, float dur, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(SR * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float fadeOut = Mathf.Clamp01((dur - t) / 0.01f);
                data[i] = Mathf.Clamp(f(t) * fadeOut, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
