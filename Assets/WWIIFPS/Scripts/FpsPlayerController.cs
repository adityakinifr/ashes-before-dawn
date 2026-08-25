using UnityEngine;
using UnityEngine.InputSystem;

namespace WWIIFPS
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FpsPlayerController : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float walkSpeed = 3.4f;
        [SerializeField] private float sprintSpeed = 5.6f;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float jumpHeight = 0.75f;
        [SerializeField] private float gravity = -22f;

        private CharacterController characterController;
        private float verticalVelocity;
        private float cameraPitch;
        private float nextFootstepTime;
        private AudioSource footstepAudio;
        private Camera viewCamera;

        public void Configure(Transform newCameraPivot)
        {
            cameraPivot = newCameraPivot;
        }

        public void SetViewPitch(float pitch)
        {
            cameraPitch = Mathf.Clamp(pitch, -85f, 85f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
        }

        public void AddViewKick(float upwardPitch, float yaw)
        {
            cameraPitch = Mathf.Clamp(cameraPitch - upwardPitch, -85f, 85f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
            }
            transform.Rotate(Vector3.up * yaw);
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            footstepAudio = gameObject.AddComponent<AudioSource>();
            footstepAudio.playOnAwake = false;
            footstepAudio.spatialBlend = 0f;
            footstepAudio.volume = 0.34f;
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            }

            if (Cursor.lockState == CursorLockMode.Locked && cameraPivot != null)
            {
                Vector2 mouseDelta = mouse.delta.ReadValue() * mouseSensitivity;
                cameraPitch = Mathf.Clamp(cameraPitch - mouseDelta.y, -85f, 85f);
                cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
                transform.Rotate(Vector3.up * mouseDelta.x);
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed) vertical += 1f;

            Vector3 movement = (transform.right * horizontal + transform.forward * vertical).normalized;
            float speed = keyboard.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
            if (viewCamera == null && cameraPivot != null)
                viewCamera = cameraPivot.GetComponent<Camera>();
            if (viewCamera != null)
            {
                float targetFov = movement.sqrMagnitude > 0.1f && keyboard.leftShiftKey.isPressed
                    ? 68f : 64f;
                viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov,
                    1f - Mathf.Exp(-5.8f * Time.deltaTime));
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (characterController.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = movement * speed + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);

            if (characterController.isGrounded && movement.sqrMagnitude > 0.1f &&
                Time.time >= nextFootstepTime)
            {
                nextFootstepTime = Time.time + (keyboard.leftShiftKey.isPressed ? 0.31f : 0.46f);
                footstepAudio.pitch = Random.Range(0.92f, 1.08f);
                footstepAudio.PlayOneShot(ProceduralCombatAudio.WetStoneFootstep, 0.72f);
            }

            if (transform.position.y < -10f)
            {
                transform.SetPositionAndRotation(new Vector3(0f, 1f, -12f), Quaternion.identity);
                verticalVelocity = 0f;
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
