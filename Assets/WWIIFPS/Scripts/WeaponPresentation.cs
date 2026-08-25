using UnityEngine;
using UnityEngine.InputSystem;

namespace WWIIFPS
{
    public sealed class WeaponPresentation : MonoBehaviour
    {
        [SerializeField] private Transform rifleVisual;
        [SerializeField] private Transform piatVisual;

        private Vector3 rifleRestPosition;
        private Quaternion rifleRestRotation;
        private Vector3 piatRestPosition;
        private Quaternion piatRestRotation;
        private Vector2 smoothedMouseSway;
        private float bobPhase;

        public void Configure(Transform rifle, Transform piat)
        {
            rifleVisual = rifle;
            piatVisual = piat;
            CaptureRestPose();
        }

        private void Awake()
        {
            CaptureRestPose();
        }

        private void CaptureRestPose()
        {
            if (rifleVisual != null)
            {
                rifleRestPosition = rifleVisual.localPosition;
                rifleRestRotation = rifleVisual.localRotation;
            }
            if (piatVisual != null)
            {
                piatRestPosition = piatVisual.localPosition;
                piatRestRotation = piatVisual.localRotation;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null || PlayerTankController.IsAnyTankControlled)
            {
                return;
            }

            Vector2 rawMouse = Vector2.ClampMagnitude(mouse.delta.ReadValue() * 0.12f, 3.5f);
            smoothedMouseSway = Vector2.Lerp(smoothedMouseSway, rawMouse,
                1f - Mathf.Exp(-12f * Time.deltaTime));
            bool moving = keyboard.wKey.isPressed || keyboard.aKey.isPressed ||
                          keyboard.sKey.isPressed || keyboard.dKey.isPressed;
            float moveBlend = moving ? 1f : 0f;
            float pace = keyboard.leftShiftKey.isPressed ? 10.6f : 7.4f;
            if (moving) bobPhase += Time.deltaTime * pace;

            float horizontalBob = Mathf.Sin(bobPhase) * 0.012f * moveBlend;
            float verticalBob = (Mathf.Cos(bobPhase * 2f) - 1f) * 0.007f * moveBlend;
            float breathing = Mathf.Sin(Time.time * 1.65f) * 0.0025f;
            Vector3 positionOffset = new Vector3(horizontalBob - smoothedMouseSway.x * 0.0018f,
                verticalBob + breathing + smoothedMouseSway.y * 0.0014f, 0f);
            Quaternion rotationOffset = Quaternion.Euler(
                -smoothedMouseSway.y * 0.42f + verticalBob * 48f,
                -smoothedMouseSway.x * 0.52f,
                -horizontalBob * 62f);

            ApplyMotion(rifleVisual, rifleRestPosition, rifleRestRotation, positionOffset, rotationOffset);
            ApplyMotion(piatVisual, piatRestPosition, piatRestRotation, positionOffset * 0.72f,
                Quaternion.Slerp(Quaternion.identity, rotationOffset, 0.62f));
        }

        private static void ApplyMotion(Transform target, Vector3 restPosition, Quaternion restRotation,
            Vector3 positionOffset, Quaternion rotationOffset)
        {
            if (target == null) return;
            float blend = 1f - Mathf.Exp(-13f * Time.deltaTime);
            target.localPosition = Vector3.Lerp(target.localPosition, restPosition + positionOffset, blend);
            target.localRotation = Quaternion.Slerp(target.localRotation,
                restRotation * rotationOffset, blend);
        }
    }
}
