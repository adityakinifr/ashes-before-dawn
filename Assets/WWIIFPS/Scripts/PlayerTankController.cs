using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WWIIFPS
{
    public sealed class PlayerTankController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private FpsPlayerController infantryMovement;
        [SerializeField] private Rifle infantryWeapon;
        [SerializeField] private PrototypeHud infantryHud;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform weaponRig;
        [SerializeField] private Transform cameraMount;
        [SerializeField] private TankActor tankActor;
        [SerializeField] private Transform turret;
        [SerializeField] private Transform gunBarrel;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Light muzzleFlash;
        [SerializeField] private ParticleSystem muzzleBlast;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private ParticleSystem engineSmoke;
        [SerializeField] private float maximumForwardSpeed = 6.2f;
        [SerializeField] private float maximumReverseSpeed = 3.1f;
        [SerializeField] private float acceleration = 4.2f;
        [SerializeField] private float turnSpeed = 38f;

        private CharacterController infantryController;
        private PlayerVitals playerVitals;
        private Transform originalCameraParent;
        private Vector3 originalCameraLocalPosition;
        private Quaternion originalCameraLocalRotation;
        private Vector3 barrelRestPosition;
        private Quaternion barrelRestRotation;
        private float currentSpeed;
        private float gunPitch;
        private float turretYaw;
        private float nextCannonShot;
        private float fireRequestedUntil;
        private float cannonTraverseError;
        private float cameraRecoil;
        private float enteredAt;
        private float controlsHintUntil;
        private float movementBlockedUntil;
        private Quaternion turretAimCorrection = Quaternion.identity;
        private bool controlsPinned;
        private bool externalCamera = true;
        private bool isDriving;
        private bool firing;
        private bool tutorialMoved;
        private bool tutorialAimed;
        private bool tutorialFired;
        private float tutorialCompleteUntil;
        private readonly RaycastHit[] movementHits = new RaycastHit[24];
        private Font displayFont;
        private Font bodyFont;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle promptStyle;
        private GUIStyle tutorialTitleStyle;
        private GUIStyle tutorialBodyStyle;

        public static bool IsAnyTankControlled { get; private set; }
        public bool IsDriving => isDriving;

#if UNITY_EDITOR
        public void EnterForPlaytest()
        {
            if (!isDriving) EnterTank();
        }
#endif

        public void Configure(Transform playerTransform, FpsPlayerController movement, Rifle weapon,
            PrototypeHud hud, Camera camera, Transform firstPersonWeaponRig, Transform tankCameraMount,
            TankActor actor, Transform turretTransform, Transform barrelTransform, Transform muzzleTransform,
            Light flash, ParticleSystem blast, LineRenderer shotTracer, ParticleSystem smoke)
        {
            player = playerTransform;
            infantryMovement = movement;
            infantryWeapon = weapon;
            infantryHud = hud;
            playerCamera = camera;
            weaponRig = firstPersonWeaponRig;
            cameraMount = tankCameraMount;
            tankActor = actor;
            turret = turretTransform;
            gunBarrel = barrelTransform;
            muzzle = muzzleTransform;
            muzzleFlash = flash;
            muzzleBlast = blast;
            tracer = shotTracer;
            engineSmoke = smoke;

            infantryController = player != null ? player.GetComponent<CharacterController>() : null;
            playerVitals = player != null ? player.GetComponent<PlayerVitals>() : null;
            if (playerCamera != null)
            {
                originalCameraParent = playerCamera.transform.parent;
                originalCameraLocalPosition = playerCamera.transform.localPosition;
                originalCameraLocalRotation = playerCamera.transform.localRotation;
            }
            if (gunBarrel != null)
            {
                barrelRestPosition = gunBarrel.localPosition;
                barrelRestRotation = gunBarrel.localRotation;
            }
        }

        private void Awake()
        {
            displayFont = Resources.Load<Font>("Fonts/Oswald");
            bodyFont = Resources.Load<Font>("Fonts/SourceSans3");
            // Configure() is called by the editor scene builder. Object references serialize,
            // but these private runtime caches do not, so reconstruct them when the scene loads.
            // Without this, dismounting detached the camera to world origin and cannon recoil
            // returned the imported barrel toward local (0,0,0).
            infantryController = player != null ? player.GetComponent<CharacterController>() : null;
            playerVitals = player != null ? player.GetComponent<PlayerVitals>() : null;
            if (playerCamera != null)
            {
                originalCameraParent = playerCamera.transform.parent;
                originalCameraLocalPosition = playerCamera.transform.localPosition;
                originalCameraLocalRotation = playerCamera.transform.localRotation;
            }
            if (gunBarrel != null)
            {
                barrelRestPosition = gunBarrel.localPosition;
                barrelRestRotation = gunBarrel.localRotation;
            }
        }

        private void OnDisable()
        {
            IsAnyTankControlled = false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null || player == null)
            {
                return;
            }

            if (playerVitals != null && playerVitals.IsDead)
            {
                if (isDriving)
                {
                    isDriving = false;
                    IsAnyTankControlled = false;
                    currentSpeed = 0f;
                    if (engineSmoke != null)
                        engineSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    tankActor?.SetPlayerEngineActive(false);
                }
                return;
            }

            if (!isDriving)
            {
                if (Vector3.Distance(player.position, transform.position) <= 4.6f &&
                    keyboard.eKey.wasPressedThisFrame)
                {
                    EnterTank();
                }
                return;
            }

            player.position = transform.position + Vector3.up * 1.1f;
            tankActor?.SetAimTarget(null);

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                bool lockCursor = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockCursor;
            }

            if (keyboard.f1Key.wasPressedThisFrame)
            {
                bool wasExpanded = controlsPinned || Time.time < controlsHintUntil;
                controlsHintUntil = 0f;
                controlsPinned = !wasExpanded;
            }

            if (keyboard.eKey.wasPressedThisFrame && Time.time - enteredAt > 0.55f)
            {
                ExitTank();
                return;
            }

            float throttle = (keyboard.wKey.isPressed ? 1f : 0f) -
                             (keyboard.sKey.isPressed ? 1f : 0f);
            float steering = (keyboard.dKey.isPressed ? 1f : 0f) -
                             (keyboard.aKey.isPressed ? 1f : 0f);
            float targetSpeed = throttle >= 0f
                ? throttle * maximumForwardSpeed
                : throttle * maximumReverseSpeed;
            if (keyboard.spaceKey.isPressed) targetSpeed = 0f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
            if (Mathf.Abs(throttle) < 0.01f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 1.35f * Time.deltaTime);
            }

            if (keyboard.spaceKey.isPressed)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 4f * Time.deltaTime);
            }

            float mobility = Mathf.Lerp(0.72f, 1f,
                Mathf.Clamp01(Mathf.Abs(currentSpeed) / maximumForwardSpeed));
            // Keep A/D screen-relative and predictable in both gears: D always turns the hull
            // clockwise, A always turns it anticlockwise.  Reversing the steering sign with the
            // gearbox felt like the controls had suddenly swapped when backing out of an alley.
            float turnThisFrame = steering * turnSpeed * mobility * Time.deltaTime;
            transform.Rotate(0f, turnThisFrame, 0f);
            if (Mathf.Abs(currentSpeed) <= 0.12f) tankActor?.AnimatePivot(turnThisFrame);
            float movementThisFrame = currentSpeed * Time.deltaTime;
            Vector3 movementDelta = transform.forward * movementThisFrame;
            if (CanMove(movementDelta))
            {
                transform.position += movementDelta;
                tankActor?.AnimateRunningGear(movementThisFrame);
                if (Mathf.Abs(currentSpeed) > 0.65f) tutorialMoved = true;
            }
            else
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 6f * Time.deltaTime);
                if (Mathf.Abs(throttle) > 0.01f) movementBlockedUntil = Time.time + 0.75f;
            }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                externalCamera = !externalCamera;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                turretYaw = 0f;
                gunPitch = 0f;
            }

            bool powertrainActive = Mathf.Abs(currentSpeed) > 0.20f || Mathf.Abs(steering) > 0.05f;
            if (powertrainActive)
            {
                if (engineSmoke != null && !engineSmoke.isPlaying) engineSmoke.Play();
            }
            else if (engineSmoke != null && engineSmoke.isPlaying)
            {
                engineSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            float engineLoad = Mathf.Max(Mathf.Abs(currentSpeed) / maximumForwardSpeed,
                Mathf.Abs(steering) * 0.42f);
            tankActor?.SetPlayerEngineLoad(engineLoad);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = mouse.delta.ReadValue();
                if (tutorialMoved && look.sqrMagnitude > 1.5f) tutorialAimed = true;
                turretYaw = Mathf.Repeat(turretYaw + look.x * 0.085f + 180f, 360f) - 180f;
                gunPitch = Mathf.Clamp(gunPitch - look.y * 0.065f, -9f, 17f);
                if (gunBarrel != null)
                {
                    gunBarrel.localRotation = barrelRestRotation * Quaternion.Euler(gunPitch, 0f, 0f);
                }
            }

            if (turret != null)
            {
                Vector3 desiredDirection = Quaternion.AngleAxis(turretYaw, transform.up) * transform.forward;
                Vector3 currentMuzzleDirection = Vector3.ProjectOnPlane(
                    muzzle.position - gunBarrel.position, transform.up).normalized;
                if (currentMuzzleDirection.sqrMagnitude > 0.01f)
                {
                float traverseDelta = Vector3.SignedAngle(currentMuzzleDirection,
                    desiredDirection, transform.up);
                cannonTraverseError = Mathf.Abs(traverseDelta);
                float traverseStep = Mathf.Clamp(traverseDelta,
                    -62f * Time.deltaTime, 62f * Time.deltaTime);
                turret.Rotate(transform.up, traverseStep, Space.World);
            }
            else
            {
                cannonTraverseError = 0f;
            }
            }
            if (cameraMount != null)
            {
                Vector3 baseCameraOffset = externalCamera
                    ? new Vector3(0f, 2.75f, -6.35f)
                    : new Vector3(0.42f, 3.75f, -1.35f);
                float runningRumble = Mathf.Clamp01(Mathf.Abs(currentSpeed) / maximumForwardSpeed);
                baseCameraOffset.x += Mathf.Sin(Time.time * 8.2f) * 0.018f * runningRumble;
                baseCameraOffset.y += (Mathf.Sin(Time.time * 11.3f) +
                    Mathf.Sin(Time.time * 6.7f) * 0.55f) * 0.018f * runningRumble;
                cameraRecoil = Mathf.MoveTowards(cameraRecoil, 0f, 2.8f * Time.deltaTime);
                float recoilRattle = Mathf.Sin(Time.time * 83f) * cameraRecoil;
                baseCameraOffset += new Vector3(recoilRattle * 0.045f,
                    cameraRecoil * 0.09f, -cameraRecoil * 0.26f);
                Vector3 cameraTarget = Quaternion.Euler(0f, turretYaw, 0f) * baseCameraOffset;
                if (externalCamera) cameraTarget = ResolveChaseCameraCollision(cameraTarget);
                cameraMount.localPosition = Vector3.Lerp(cameraMount.localPosition, cameraTarget,
                    1f - Mathf.Exp(-8f * Time.deltaTime));
                cameraMount.localRotation = Quaternion.Euler(gunPitch * 0.72f, turretYaw, 0f);
                bool sightZoom = mouse.rightButton.isPressed;
                float targetFieldOfView = sightZoom
                    ? (externalCamera ? 45f : 39f)
                    : (externalCamera ? 62f : 54f);
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView,
                    targetFieldOfView + cameraRecoil * 1.4f,
                    1f - Mathf.Exp(-7f * Time.deltaTime));
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                // Preserve a short gunner request while the powered traverse finishes laying
                // the cannon. This avoids magical sideways shells without making the controls
                // feel unresponsive when the player clicks just before the reticles settle.
                fireRequestedUntil = Time.time + 1.35f;
            }
            if (!firing && Time.time >= nextCannonShot && Time.time <= fireRequestedUntil &&
                cannonTraverseError <= 1.6f)
            {
                fireRequestedUntil = 0f;
                StartCoroutine(FireCannon());
            }
        }

        private void EnterTank()
        {
            isDriving = true;
            IsAnyTankControlled = true;
            enteredAt = Time.time;
            controlsHintUntil = 0f;
            controlsPinned = false;
            currentSpeed = 0f;
            tutorialMoved = false;
            tutorialAimed = false;
            tutorialFired = false;
            tutorialCompleteUntil = 0f;
            externalCamera = true;
            InitializeTurretAimCorrection();
            turretYaw = 0f;
            infantryMovement.enabled = false;
            infantryWeapon.enabled = false;
            if (infantryHud != null) infantryHud.enabled = false;
            if (weaponRig != null) weaponRig.gameObject.SetActive(false);
            if (infantryController != null) infantryController.enabled = false;

            playerCamera.transform.SetParent(cameraMount, false);
            playerCamera.transform.localPosition = Vector3.zero;
            playerCamera.transform.localRotation = Quaternion.identity;
            cameraMount.localPosition = new Vector3(0f, 2.75f, -6.35f);
            playerCamera.fieldOfView = 62f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            tankActor?.SetAimTarget(null);
            tankActor?.SetPlayerEngineActive(true);
            FindAnyObjectByType<Level1Director>()?.PlayerEnteredSherman();
        }

        private void InitializeTurretAimCorrection()
        {
            if (turret == null || gunBarrel == null || muzzle == null)
            {
                turretAimCorrection = Quaternion.identity;
                return;
            }

            Vector3 visualForward = Vector3.ProjectOnPlane(muzzle.position - gunBarrel.position,
                transform.up).normalized;
            turretAimCorrection = visualForward.sqrMagnitude > 0.01f
                ? Quaternion.Inverse(Quaternion.LookRotation(visualForward, transform.up)) * turret.rotation
                : Quaternion.identity;
        }

        private bool CanMove(Vector3 delta)
        {
            float distance = delta.magnitude;
            if (distance < 0.001f)
            {
                return true;
            }

            int count = Physics.BoxCastNonAlloc(transform.position + Vector3.up * 1.25f,
                new Vector3(1.20f, 1.08f, 2.48f), delta.normalized, movementHits,
                transform.rotation, distance + 0.08f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider obstacle = movementHits[i].collider;
                if (obstacle == null || obstacle.transform == transform || obstacle.transform.IsChildOf(transform))
                {
                    continue;
                }
                return false;
            }
            return true;
        }

        private Vector3 ResolveChaseCameraCollision(Vector3 desiredLocalOffset)
        {
            Vector3 pivot = transform.TransformPoint(new Vector3(0f, 2.45f, 0f));
            Vector3 desiredWorld = transform.TransformPoint(desiredLocalOffset);
            Vector3 offset = desiredWorld - pivot;
            float distance = offset.magnitude;
            if (distance < 0.01f)
            {
                return desiredLocalOffset;
            }

            int count = Physics.SphereCastNonAlloc(pivot, 0.22f, offset / distance, movementHits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                Collider obstacle = movementHits[i].collider;
                if (obstacle == null || obstacle.transform == transform ||
                    obstacle.transform.IsChildOf(transform))
                {
                    continue;
                }
                nearest = Mathf.Min(nearest, movementHits[i].distance);
            }

            if (nearest >= distance)
            {
                return desiredLocalOffset;
            }

            Vector3 safeWorld = pivot + offset.normalized * Mathf.Max(0.75f, nearest - 0.24f);
            return transform.InverseTransformPoint(safeWorld);
        }

        private void ExitTank()
        {
            isDriving = false;
            IsAnyTankControlled = false;
            currentSpeed = 0f;
            if (engineSmoke != null) engineSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            tankActor?.SetPlayerEngineActive(false);

            playerCamera.transform.SetParent(originalCameraParent, false);
            playerCamera.transform.localPosition = originalCameraLocalPosition;
            playerCamera.transform.localRotation = originalCameraLocalRotation;
            playerCamera.fieldOfView = 64f;

            player.position = FindSafeDismountPosition();
            player.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (infantryController != null) infantryController.enabled = true;
            infantryMovement.enabled = true;
            infantryWeapon.enabled = true;
            if (infantryHud != null) infantryHud.enabled = true;
            if (weaponRig != null) weaponRig.gameObject.SetActive(true);
            FindAnyObjectByType<Level1Director>()?.PlayerExitedSherman();
        }

        private Vector3 FindSafeDismountPosition()
        {
            float rootClearance = infantryController != null
                ? infantryController.height * 0.5f - infantryController.center.y +
                  infantryController.skinWidth + 0.035f
                : 1.0f;
            Vector3[] localOffsets =
            {
                new Vector3(3.4f, 0f, -0.30f),
                new Vector3(-3.4f, 0f, -0.30f),
                new Vector3(0f, 0f, -3.65f)
            };
            foreach (Vector3 localOffset in localOffsets)
            {
                Vector3 candidate = transform.TransformPoint(localOffset);
                Vector3 rayOrigin = new Vector3(candidate.x, transform.position.y + 4f, candidate.z);
                RaycastHit[] groundHits = Physics.RaycastAll(rayOrigin, Vector3.down, 8f, ~0,
                    QueryTriggerInteraction.Ignore);
                float groundY = float.NegativeInfinity;
                foreach (RaycastHit ground in groundHits)
                {
                    if (ground.collider == null || ground.normal.y < 0.62f) continue;
                    Transform hitTransform = ground.collider.transform;
                    if (hitTransform == transform || hitTransform.IsChildOf(transform) ||
                        hitTransform == player || hitTransform.IsChildOf(player)) continue;
                    // Reject cellar/valley geometry below the street and balconies or rubble
                    // high above it. The crew exit must remain on the tank's current road tier.
                    if (ground.point.y < transform.position.y - 0.55f ||
                        ground.point.y > transform.position.y + 1.15f) continue;
                    groundY = Mathf.Max(groundY, ground.point.y);
                }
                if (float.IsNegativeInfinity(groundY)) continue;

                // This CharacterController is centred on the player root, rather than beginning
                // at the feet. Place the root a half-height above the sampled road; adding only a
                // few centimetres here put half the soldier below the street after dismounting.
                candidate.y = groundY + rootClearance;
                float radius = infantryController != null ? infantryController.radius * 0.92f : 0.30f;
                float halfSegment = infantryController != null
                    ? Mathf.Max(0f, infantryController.height * 0.5f - radius)
                    : 0.62f;
                Vector3 controllerCenter = candidate + (infantryController != null
                    ? infantryController.center : Vector3.zero);
                Vector3 capsuleBottom = controllerCenter - Vector3.up * halfSegment;
                Vector3 capsuleTop = controllerCenter + Vector3.up * halfSegment;
                if (!Physics.CheckCapsule(capsuleBottom, capsuleTop, radius, ~0,
                        QueryTriggerInteraction.Ignore))
                {
                    return candidate;
                }
            }

            // The route is deliberately wider on the right, so retain a deterministic fallback
            // if temporary debris or a moving actor occupies every checked crew exit.
            return transform.position + transform.right * 3.4f + Vector3.up * rootClearance;
        }

        private IEnumerator FireCannon()
        {
            AudioSource.PlayClipAtPoint(ProceduralCombatAudio.CannonShot, transform.position, 0.95f);
            firing = true;
            tutorialFired = true;
            tutorialCompleteUntil = Time.time + 4f;
            cameraRecoil = 1f;
            nextCannonShot = Time.time + 2.7f;
            if (muzzleFlash != null) muzzleFlash.enabled = true;
            muzzleBlast?.Play();

            if (muzzle != null)
            {
                Vector3 shellDirection = gunBarrel != null
                    ? (muzzle.position - gunBarrel.position).normalized
                    : muzzle.forward;
                ImpactEffects.SpawnCannonDischarge(muzzle.position, shellDirection);
                TankShellProjectile.Launch(muzzle.position, shellDirection, transform, true);
            }
            if (gunBarrel != null)
            {
                gunBarrel.localPosition = barrelRestPosition - Vector3.forward * 0.19f;
            }

            yield return new WaitForSeconds(0.075f);
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            if (tracer != null) tracer.positionCount = 0;

            float elapsed = 0f;
            while (gunBarrel != null && elapsed < 0.28f)
            {
                elapsed += Time.deltaTime;
                gunBarrel.localPosition = Vector3.Lerp(gunBarrel.localPosition, barrelRestPosition,
                    1f - Mathf.Exp(-13f * Time.deltaTime));
                yield return null;
            }
            if (gunBarrel != null) gunBarrel.localPosition = barrelRestPosition;
            firing = false;
        }

        private void OnGUI()
        {
            if (player == null || playerVitals != null && playerVitals.IsDead) return;
            EnsureStyles();
            float scale = Mathf.Max(0.5f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (!isDriving)
            {
                if (Vector3.Distance(player.position, transform.position) <= 4.6f)
                {
                    Rect prompt = new Rect(width * 0.5f - 215f, height * 0.68f, 430f, 62f);
                    DrawPanel(prompt, new Color(0.025f, 0.04f, 0.04f, 0.93f));
                    DrawPanel(new Rect(prompt.x, prompt.y, prompt.width, 2f),
                        new Color(0.90f, 0.64f, 0.22f, 0.96f));
                    GUI.Label(new Rect(prompt.x, prompt.y + 5f, prompt.width, 30f),
                        "PRESS [ E ]  —  TAKE COMMAND OF BRIAR ROSE", promptStyle);
                    GUI.Label(new Rect(prompt.x, prompt.y + 34f, prompt.width, 22f),
                        "DRIVE  •  AIM THE TURRET  •  FIRE THE 75 MM", tutorialBodyStyle);
                }
                GUI.matrix = previous;
                return;
            }

            bool expanded = controlsPinned || Time.time < controlsHintUntil;
            Rect card = expanded
                ? new Rect(width - 354f, 20f, 332f, 402f)
                : new Rect(width - 154f, 20f, 132f, 30f);
            DrawPanel(card, expanded
                ? new Color(0.13f, 0.15f, 0.14f, 0.98f)
                : new Color(0.018f, 0.030f, 0.032f, 0.82f));
            if (expanded)
            {
                GUI.Label(new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 24f),
                    "SHERMAN III  •  F1 TO HIDE", titleStyle);
                GUI.Label(new Rect(card.x + 18f, card.y + 39f, card.width - 36f, card.height - 45f),
                    "DRIVE\n" +
                    "W  Forward        S  Reverse\n" +
                    "A  Turn left       D  Turn right\n" +
                    "A / D while stopped  Neutral pivot\n" +
                    "SPACE  Brake quickly\n\n" +
                    "TURRET & CREW\n" +
                    "MOUSE  Aim independently\n" +
                    "WHITE CROSS  Aim    AMBER SIGHT  Gun laid\n" +
                    "LMB  Fire cannon     RMB  Hold sight zoom\n" +
                    "R  Recenter turret / camera\n" +
                    "C  Chase / hatch camera     E  Dismount\n" +
                    "REVERSE: A stays left; D stays right.\n" +
                    "ESC  Release / recapture cursor", bodyStyle);
            }
            else
            {
                GUI.Label(card, "F1  CONTROLS", titleStyle);
            }

            DrawTankTutorial(width, height);
            if (Time.time < movementBlockedUntil)
            {
                Rect blocked = new Rect(width * 0.5f - 150f, height * 0.61f, 300f, 38f);
                DrawPanel(blocked, new Color(0.12f, 0.035f, 0.018f, 0.90f));
                GUI.Label(blocked, "HULL BLOCKED  —  TURN CLEAR", promptStyle);
            }
            DrawCommanderAimCue(width * 0.5f, height * 0.5f);
            Vector2 boreReticle = GetBoreReticlePosition(scale, width, height);
            DrawTankReticle(boreReticle.x, boreReticle.y);
            Rect status = new Rect(width - 318f, height - 88f, 296f, 64f);
            DrawPanel(status, new Color(0.018f, 0.030f, 0.032f, 0.88f));
            float reloadRemaining = Mathf.Max(0f, nextCannonShot - Time.time);
            float reloadProgress = reloadRemaining <= 0f ? 1f : 1f - reloadRemaining / 2.7f;
            DrawPanel(new Rect(status.x, status.y, status.width * Mathf.Clamp01(reloadProgress), 3f),
                reloadRemaining <= 0f ? new Color(0.86f, 0.62f, 0.23f, 0.95f)
                    : new Color(0.48f, 0.42f, 0.28f, 0.92f));
            string cannonStatus = reloadRemaining > 0f
                ? $"75 MM M3  •  RELOADING {reloadRemaining:0.0} S"
                : cannonTraverseError > 1.6f
                    ? $"75 MM M3  •  LAYING GUN {Mathf.CeilToInt(cannonTraverseError)}°"
                    : "75 MM M3  •  AP READY";
            GUI.Label(new Rect(status.x, status.y + 4f, status.width, 28f),
                cannonStatus, titleStyle);
            string gear = Mathf.Abs(currentSpeed) < 0.08f ? "NEUTRAL" : currentSpeed > 0f ? "FORWARD" : "REVERSE";
            GUI.Label(new Rect(status.x, status.y + 31f, status.width, 25f),
                $"{Mathf.RoundToInt(Mathf.Abs(currentSpeed) * 3.6f)} KM/H  •  {gear}  •  {(externalCamera ? "CHASE" : "HATCH")}",
                titleStyle);
            GUI.matrix = previous;
        }

        private void DrawTankTutorial(float width, float height)
        {
            string step;
            string heading;
            string instruction;
            if (!tutorialMoved)
            {
                step = "TANK TUTORIAL  •  1 OF 3";
                heading = "GET BRIAR ROSE MOVING";
                instruction = "Hold W to drive forward. A / D turn left and right. SPACE brakes.";
            }
            else if (!tutorialAimed)
            {
                step = "TANK TUTORIAL  •  2 OF 3";
                heading = "AIM THE TURRET";
                instruction = "Move the mouse. The white cross is your view; the amber sight is the cannon.";
            }
            else if (!tutorialFired)
            {
                step = "TANK TUTORIAL  •  3 OF 3";
                heading = "LAY THE GUN AND FIRE";
                instruction = "Place the amber sight on target. When AP READY appears, press left click.";
            }
            else if (Time.time < tutorialCompleteUntil)
            {
                step = "CREW READY";
                heading = "BRIAR ROSE ANSWERS TO YOU";
                instruction = "Full controls remain under F1. Right click holds the gunsight zoom.";
            }
            else
            {
                return;
            }

            // Keep the guided lesson above the cinematic subtitle band. Both systems can speak
            // immediately after entering Briar Rose, and sharing the bottom edge made two clear
            // messages look like one crowded panel.
            Rect card = new Rect(22f, height - 258f, Mathf.Min(430f, width * 0.42f), 104f);
            DrawPanel(card, new Color(0.020f, 0.033f, 0.034f, 0.94f));
            DrawPanel(new Rect(card.x, card.y, card.width, 3f),
                new Color(0.90f, 0.64f, 0.22f, 0.96f));
            GUI.Label(new Rect(card.x + 16f, card.y + 9f, card.width - 32f, 18f),
                step, tutorialTitleStyle);
            GUI.Label(new Rect(card.x + 16f, card.y + 30f, card.width - 32f, 28f),
                heading, tutorialTitleStyle);
            GUI.Label(new Rect(card.x + 16f, card.y + 59f, card.width - 32f, 39f),
                instruction, tutorialBodyStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = displayFont,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.93f, 0.91f, 0.82f) }
            };
            bodyStyle = new GUIStyle(titleStyle)
            {
                font = bodyFont,
                fontSize = 16,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.99f, 0.94f) }
            };
            promptStyle = new GUIStyle(titleStyle)
            {
                fontSize = 18,
                normal = { textColor = new Color(1f, 0.78f, 0.30f) }
            };
            tutorialTitleStyle = new GUIStyle(titleStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.96f, 0.85f, 0.54f) }
            };
            tutorialBodyStyle = new GUIStyle(bodyStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                normal = { textColor = new Color(0.92f, 0.92f, 0.87f) }
            };
        }

        private static void DrawPanel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void DrawTankReticle(float x, float y)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 0.77f, 0.30f, 0.90f);
            GUI.DrawTexture(new Rect(x - 22f, y - 1f, 12f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + 10f, y - 1f, 12f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y - 22f, 2f, 12f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y + 10f, 2f, 12f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 2f, y - 2f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private Vector2 GetBoreReticlePosition(float scale, float width, float height)
        {
            if (playerCamera == null || muzzle == null || gunBarrel == null)
            {
                return new Vector2(width * 0.5f, height * 0.5f);
            }

            Vector3 direction = (muzzle.position - gunBarrel.position).normalized;
            if (direction.sqrMagnitude < 0.1f)
            {
                return new Vector2(width * 0.5f, height * 0.5f);
            }

            Vector3 endPoint = muzzle.position + direction * 240f;
            int hitCount = Physics.RaycastNonAlloc(muzzle.position, direction, movementHits, 240f, ~0,
                QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = movementHits[i].collider;
                if (collider == null || collider.transform == transform ||
                    collider.transform.IsChildOf(transform) || movementHits[i].distance >= nearest)
                {
                    continue;
                }
                nearest = movementHits[i].distance;
                endPoint = movementHits[i].point;
            }

            Vector3 screenPoint = playerCamera.WorldToScreenPoint(endPoint);
            if (screenPoint.z <= 0f)
            {
                return new Vector2(width * 0.5f, height * 0.5f);
            }
            return new Vector2(screenPoint.x / scale, height - screenPoint.y / scale);
        }

        private static void DrawCommanderAimCue(float x, float y)
        {
            Color old = GUI.color;
            GUI.color = new Color(0.94f, 0.94f, 0.88f, 0.48f);
            GUI.DrawTexture(new Rect(x - 4f, y - 0.5f, 8f, 1f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 0.5f, y - 4f, 1f, 8f), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
