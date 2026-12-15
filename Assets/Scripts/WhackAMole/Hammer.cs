using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WhackAMole
{
    // The mouse is the mallet: it follows the cursor, and a left click swings it.
    public class Hammer : MonoBehaviour
    {
        public WhackGame game;
        public Camera cam;
        public float hoverY = 1.35f;
        public float idleRaise = 30f;
        public Vector2 boundsX = new(-3.6f, 3.6f);
        public Vector2 boundsZ = new(-3.3f, 3.2f);

        const float HeadHalf = 0.32f;
        static readonly Vector3 GripOffset = new(0.35f, 0.45f, -2.0f);

        Vector3 target;
        float raise, headY;
        bool swinging, inputEnabled;
        int enabledFrame;
        Transform marker;

        public void Build()
        {
            float len = GripOffset.magnitude;
            WorldBuilder.Prim(PrimitiveType.Cylinder, "Sap", transform, new Vector3(0f, 0f, len * 0.5f), new Vector3(0.13f, len * 0.5f, 0.13f), Palette.HammerHandle, new Vector3(90f, 0f, 0f));
            WorldBuilder.Prim(PrimitiveType.Cylinder, "Tutamak", transform, new Vector3(0f, 0f, 0.3f), new Vector3(0.17f, 0.3f, 0.17f), Palette.HammerHead, new Vector3(90f, 0f, 0f));
            WorldBuilder.Prim(PrimitiveType.Cylinder, "Bas", transform, new Vector3(0f, 0f, len), new Vector3(0.62f, HeadHalf, 0.62f), Palette.HammerHead);
            WorldBuilder.Prim(PrimitiveType.Cylinder, "Bant", transform, new Vector3(0f, 0.22f, len), new Vector3(0.65f, 0.035f, 0.65f), Palette.Ink);
            WorldBuilder.Prim(PrimitiveType.Cylinder, "Bant", transform, new Vector3(0f, -0.22f, len), new Vector3(0.65f, 0.035f, 0.65f), Palette.Ink);

            marker = WorldBuilder.Prim(PrimitiveType.Cylinder, "Nisan", null, Vector3.zero, new Vector3(0.28f, 0.006f, 0.28f), Palette.Ink, shadows: false).transform;
            marker.SetParent(transform.parent, true);
            ResetPose();
        }

        public void SetInputEnabled(bool on)
        {
            inputEnabled = on;
            enabledFrame = Time.frameCount;
        }

        public void ResetPose()
        {
            StopAllCoroutines();
            swinging = false;
            raise = idleRaise;
            headY = hoverY;
        }

        void OnEnable() { if (marker != null) marker.gameObject.SetActive(true); }
        void OnDisable() { if (marker != null) marker.gameObject.SetActive(false); }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null || Time.timeScale == 0f) return;

            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, new Vector3(0f, hoverY, 0f));
            if (!swinging && plane.Raycast(ray, out float d))
            {
                var p = ray.GetPoint(d);
                target = new Vector3(Mathf.Clamp(p.x, boundsX.x, boundsX.y), 0f, Mathf.Clamp(p.z, boundsZ.x, boundsZ.y));
            }

            if (inputEnabled && !swinging && Time.frameCount > enabledFrame && mouse.leftButton.wasPressedThisFrame)
                StartCoroutine(Swing());

            ApplyPose();
        }

        void ApplyPose()
        {
            var head = new Vector3(target.x, headY, target.z);
            var grip = head + GripOffset;
            transform.SetPositionAndRotation(grip, Quaternion.LookRotation(head - grip, Vector3.up) * Quaternion.Euler(-raise, 0f, 0f));
            if (marker != null)
                marker.position = new Vector3(target.x, game.GroundHeightAt(target) + 0.02f, target.z);
        }

        IEnumerator Swing()
        {
            swinging = true;
            var mole = game.FindMoleAt(target);
            float impactY = (mole != null ? mole.TopY : game.GroundHeightAt(target)) + HeadHalf;
            float startRaise = raise, startY = headY;

            yield return Ease.Tween(0.07f, k =>
            {
                raise = Mathf.LerpUnclamped(startRaise, -4f, k);
                headY = Mathf.Lerp(startY, impactY, k);
            }, Ease.InCubic, false);

            game.OnHammerImpact(new Vector3(target.x, impactY - HeadHalf, target.z));
            yield return new WaitForSeconds(0.06f);

            yield return Ease.Tween(0.16f, k =>
            {
                raise = Mathf.Lerp(-4f, idleRaise, k);
                headY = Mathf.Lerp(impactY, hoverY, k);
            }, Ease.OutCubic, false);
            swinging = false;
        }
    }
}
