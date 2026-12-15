using System.Collections;
using UnityEngine;

namespace WhackAMole
{
    public class Mole : MonoBehaviour
    {
        public enum MoleState { Hidden, Rising, Up, Sinking, Bonked }

        public MoleState State { get; private set; } = MoleState.Hidden;
        public bool IsGolden { get; private set; }
        public System.Action<Mole> Popped;

        const float HiddenY = -1.15f, UpY = 0.12f, RiseTime = 0.16f, SinkTime = 0.22f, BodyTop = 0.6f;

        Transform mover, visual, stars;
        Renderer[] fur;
        float rise, upTimer, upDuration, seed;

        public bool IsHittable =>
            State == MoleState.Up || ((State == MoleState.Rising || State == MoleState.Sinking) && rise > 0.4f);

        public float TopY => transform.position.y + mover.localPosition.y + BodyTop * mover.localScale.y;

        public void Build()
        {
            mover = new GameObject("Mover").transform;
            mover.SetParent(transform, false);
            visual = new GameObject("Visual").transform;
            visual.SetParent(mover, false);
            visual.localRotation = Quaternion.Euler(12f, 0f, 0f);

            var body = WorldBuilder.Prim(PrimitiveType.Capsule, "Govde", visual, Vector3.zero, new Vector3(0.8f, 0.6f, 0.8f), Palette.MoleBody);
            WorldBuilder.Prim(PrimitiveType.Sphere, "Gogus", visual, new Vector3(0f, -0.05f, -0.28f), new Vector3(0.55f, 0.62f, 0.3f), Palette.MoleBelly);
            WorldBuilder.Prim(PrimitiveType.Sphere, "Burun", visual, new Vector3(0f, 0.18f, -0.36f), new Vector3(0.32f, 0.24f, 0.3f), Palette.MoleBelly);
            WorldBuilder.Prim(PrimitiveType.Sphere, "BurunUcu", visual, new Vector3(0f, 0.25f, -0.52f), Vector3.one * 0.12f, Palette.MoleNose);
            WorldBuilder.Prim(PrimitiveType.Cube, "Dis", visual, new Vector3(0f, 0.07f, -0.49f), new Vector3(0.1f, 0.08f, 0.03f), Palette.UiLight);
            WorldBuilder.Prim(PrimitiveType.Sphere, "GozL", visual, new Vector3(-0.14f, 0.37f, -0.32f), Vector3.one * 0.09f, Palette.Ink);
            WorldBuilder.Prim(PrimitiveType.Sphere, "GozR", visual, new Vector3(0.14f, 0.37f, -0.32f), Vector3.one * 0.09f, Palette.Ink);
            var earL = WorldBuilder.Prim(PrimitiveType.Sphere, "KulakL", visual, new Vector3(-0.28f, 0.5f, -0.04f), new Vector3(0.15f, 0.15f, 0.07f), Palette.MoleBody);
            var earR = WorldBuilder.Prim(PrimitiveType.Sphere, "KulakR", visual, new Vector3(0.28f, 0.5f, -0.04f), new Vector3(0.15f, 0.15f, 0.07f), Palette.MoleBody);
            WorldBuilder.Prim(PrimitiveType.Sphere, "PatiL", visual, new Vector3(-0.26f, -0.02f, -0.37f), new Vector3(0.19f, 0.12f, 0.15f), Palette.MoleBelly);
            WorldBuilder.Prim(PrimitiveType.Sphere, "PatiR", visual, new Vector3(0.26f, -0.02f, -0.37f), new Vector3(0.19f, 0.12f, 0.15f), Palette.MoleBelly);
            fur = new[] { body.GetComponent<Renderer>(), earL.GetComponent<Renderer>(), earR.GetComponent<Renderer>() };

            stars = new GameObject("Yildizlar").transform;
            stars.SetParent(visual, false);
            stars.localPosition = new Vector3(0f, 0.85f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                WorldBuilder.Prim(PrimitiveType.Cube, "Yildiz", stars, new Vector3(Mathf.Cos(a) * 0.32f, 0f, Mathf.Sin(a) * 0.32f),
                    Vector3.one * 0.11f, Palette.Accent, new Vector3(45f, 0f, 45f), shadows: false);
            }
            stars.gameObject.SetActive(false);

            seed = Random.value * 10f;
            ApplyRise();
        }

        public void Pop(float upTime, bool golden)
        {
            if (State != MoleState.Hidden) return;
            IsGolden = golden;
            var mat = WorldBuilder.Mat(golden ? Palette.Accent : Palette.MoleBody);
            foreach (var r in fur) r.sharedMaterial = mat;
            upDuration = upTime;
            State = MoleState.Rising;
            Popped?.Invoke(this);
        }

        public void Bonk()
        {
            if (State == MoleState.Hidden || State == MoleState.Bonked) return;
            StopAllCoroutines();
            StartCoroutine(BonkRoutine());
        }

        public void Retreat()
        {
            if (State == MoleState.Rising || State == MoleState.Up) State = MoleState.Sinking;
        }

        public void ForceHide()
        {
            StopAllCoroutines();
            State = MoleState.Hidden;
            rise = 0f;
            mover.localScale = Vector3.one;
            stars.gameObject.SetActive(false);
            visual.localRotation = Quaternion.Euler(12f, 0f, 0f);
            ApplyRise();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (State)
            {
                case MoleState.Rising:
                    rise += dt / RiseTime;
                    if (rise >= 1f) { rise = 1f; State = MoleState.Up; upTimer = upDuration; }
                    break;
                case MoleState.Up:
                    upTimer -= dt;
                    if (upTimer <= 0f) State = MoleState.Sinking;
                    break;
                case MoleState.Sinking:
                    rise -= dt / SinkTime;
                    if (rise <= 0f) { rise = 0f; State = MoleState.Hidden; }
                    break;
            }

            if (State == MoleState.Bonked) return;
            ApplyRise();

            // Nothing is statuary: a nervous little look-around while up.
            float t = Time.time + seed;
            float k = State == MoleState.Hidden ? 0f : rise;
            visual.localRotation = Quaternion.Euler(12f + Mathf.Sin(t * 4f) * 3f * k, Mathf.Sin(t * 5f) * 12f * k, Mathf.Sin(t * 7f) * 3f * k);
        }

        void ApplyRise()
        {
            float e = State == MoleState.Rising ? Ease.OutBack(rise) : rise;
            mover.localPosition = new Vector3(0f, Mathf.LerpUnclamped(HiddenY, UpY, e), 0f);
        }

        IEnumerator BonkRoutine()
        {
            State = MoleState.Bonked;
            stars.gameObject.SetActive(true);
            var squash = new Vector3(1.3f, 0.55f, 1.3f);
            var settle = new Vector3(1.1f, 0.8f, 1.1f);
            yield return Ease.Tween(0.06f, k => mover.localScale = Vector3.LerpUnclamped(Vector3.one, squash, k), Ease.OutCubic, false);

            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                stars.localRotation = Quaternion.Euler(0f, t * 720f, 0f);
                mover.localScale = Vector3.Lerp(squash, settle, t / 0.35f);
                yield return null;
            }

            float from = rise;
            yield return Ease.Tween(0.15f, k =>
            {
                rise = Mathf.Lerp(from, 0f, k);
                ApplyRise();
            }, Ease.InCubic, false);

            stars.gameObject.SetActive(false);
            mover.localScale = Vector3.one;
            rise = 0f;
            State = MoleState.Hidden;
            ApplyRise();
        }
    }
}
