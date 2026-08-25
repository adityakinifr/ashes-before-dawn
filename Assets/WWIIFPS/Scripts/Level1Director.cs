using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WWIIFPS
{
    public sealed class Level1Director : MonoBehaviour
    {
        private enum MissionStage
        {
            Approach,
            DisableRadio,
            RecoverPiat,
            ReachSquare,
            DefeatPanzer,
            Complete
        }

        [SerializeField] private Transform player;
        [SerializeField] private Rifle rifle;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private GameObject fieldRadio;
        [SerializeField] private GameObject piatCache;
        [SerializeField] private TankDuelController tankDuel;

        private MissionStage stage;
        private string objective;
        private string objectiveDetail;
        private string interactionPrompt;
        private string storyMessage;
        private float storyMessageUntil;
        private float missionStartedAt;
        private float objectivePulseUntil;
        private float controlsHintUntil;
        private float interactionHoldProgress;
        private bool controlsPinned;
        private bool missionComplete;

        private GUIStyle objectiveStyle;
        private GUIStyle smallStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle promptStyle;
        private GUIStyle titleStyle;
        private GUIStyle completeStyle;
        private GUIStyle buttonStyle;
        private GUIStyle controlsStyle;
        private GUIStyle objectiveDetailStyle;
        private GUIStyle waypointStyle;
        private GUIStyle waypointDistanceStyle;
        private Font displayFont;
        private Font bodyFont;
        private Camera playerCamera;
        private Transform lucia;
        private Transform panzerRearArmor;
        private float uiScale = 1f;
        private float canvasWidth;
        private float canvasHeight;

        public void Configure(Transform playerTransform, Rifle playerRifle, PlayerVitals vitals,
            GameObject radio, GameObject cache, TankDuelController duel)
        {
            player = playerTransform;
            rifle = playerRifle;
            playerVitals = vitals;
            fieldRadio = radio;
            piatCache = cache;
            tankDuel = duel;
        }

        private void Start()
        {
            displayFont = Resources.Load<Font>("Fonts/Oswald");
            bodyFont = Resources.Load<Font>("Fonts/SourceSans3");
            playerCamera = player != null ? player.GetComponentInChildren<Camera>() : Camera.main;
            GameObject luciaObject = GameObject.Find("Lucia Bianchi");
            lucia = luciaObject != null ? luciaObject.transform : null;
            foreach (TankDamageZone damageZone in FindObjectsByType<TankDamageZone>())
            {
                if (damageZone.IsRearArmor)
                {
                    panzerRearArmor = damageZone.transform;
                    break;
                }
            }
            missionStartedAt = Time.time;
            controlsHintUntil = Time.time + 10f;
            SetObjective(MissionStage.Approach, "FOLLOW LUCIA TO THE SOUTH GATE",
                "Stay close to Lucia. She will lead you into the village.");
            ShowStory("LUCIA BIANCHI", "The tower is their eyes. The radio is their voice.", 7f);
        }

        private void Update()
        {
            interactionPrompt = string.Empty;
            if (!PlayerTankController.IsAnyTankControlled && Keyboard.current != null &&
                Keyboard.current.f1Key.wasPressedThisFrame)
            {
                bool wasExpanded = controlsPinned || Time.time < controlsHintUntil;
                controlsHintUntil = 0f;
                controlsPinned = !wasExpanded;
            }

            if (playerVitals != null && playerVitals.IsDead)
            {
                if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                return;
            }

            if (player == null || missionComplete)
            {
                return;
            }

            UpdateObjectiveBeacon();

#if UNITY_EDITOR
            if (Keyboard.current != null && (Keyboard.current.f4Key.wasPressedThisFrame ||
                    Keyboard.current.kKey.wasPressedThisFrame))
            {
                Collider nearestArchitecture = null;
                float nearestArchitectureDistance = float.MaxValue;
                foreach (BoxCollider candidate in FindObjectsByType<BoxCollider>())
                {
                    string candidateName = candidate.gameObject.name.ToLowerInvariant();
                    string parentName = candidate.transform.parent != null
                        ? candidate.transform.parent.name.ToLowerInvariant()
                        : string.Empty;
                    bool architecture = candidateName.Contains("stone house") ||
                        parentName.Contains("stone house") || parentName.Contains("church") ||
                        parentName.Contains("south gate");
                    if (!architecture) continue;
                    float distance = Vector3.Distance(player.position, candidate.bounds.center);
                    if (distance >= nearestArchitectureDistance) continue;
                    nearestArchitectureDistance = distance;
                    nearestArchitecture = candidate;
                }

                if (nearestArchitecture != null && playerCamera != null)
                {
                    Vector3 origin = playerCamera.transform.position;
                    Vector3 targetPoint = nearestArchitecture.bounds.center;
                    targetPoint.y = Mathf.Clamp(origin.y + 0.35f,
                        nearestArchitecture.bounds.min.y + 0.4f,
                        nearestArchitecture.bounds.max.y - 0.4f);
                    Vector3 direction = (targetPoint - origin).normalized;
                    Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                    if (flatDirection.sqrMagnitude > 0.01f)
                        player.rotation = Quaternion.LookRotation(flatDirection, Vector3.up);
                    player.GetComponent<FpsPlayerController>()?.SetViewPitch(
                        -Mathf.Asin(direction.y) * Mathf.Rad2Deg);
                    if (nearestArchitecture.Raycast(new Ray(origin, direction),
                            out RaycastHit architectureHit, 120f))
                    {
                        ImpactEffects.Spawn(architectureHit, true);
                        Vector3 tangent = Vector3.Cross(architectureHit.normal, Vector3.up).normalized;
                        if (tangent.sqrMagnitude < 0.01f)
                            tangent = player.right;
                        Vector3 bulletTarget = architectureHit.point + tangent * 0.82f + Vector3.up * 0.48f;
                        Vector3 bulletDirection = (bulletTarget - origin).normalized;
                        if (nearestArchitecture.Raycast(new Ray(origin, bulletDirection),
                                out RaycastHit bulletHit, 120f))
                            ImpactEffects.Spawn(bulletHit, false);
                        ShowStory("PLAYTEST",
                            "Localized 75 mm breach and rifle-strike preview. This shortcut only exists in the Unity Editor.",
                            4f);
                    }
                }
            }

            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
            {
                GameObject lucia = GameObject.Find("Lucia Bianchi");
                if (lucia != null)
                {
                    Vector3 closeView = lucia.transform.position + lucia.transform.forward * 1.85f;
                    CharacterController controller = player.GetComponent<CharacterController>();
                    if (controller != null) controller.enabled = false;
                    player.position = new Vector3(closeView.x, 1f, closeView.z);
                    Vector3 direction = lucia.transform.position + Vector3.up * 1.28f -
                                        (player.position + Vector3.up * 0.65f);
                    direction.y = 0f;
                    if (direction.sqrMagnitude > 0.01f)
                    {
                        player.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    }
                    if (controller != null) controller.enabled = true;
                    player.GetComponent<FpsPlayerController>()?.SetViewPitch(7f);
                    playerVitals.SetDebugInvulnerable(true);
                }
            }

            if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                player.position = new Vector3(0f, 1f, -40f);
                player.rotation = Quaternion.identity;
                if (controller != null) controller.enabled = true;
                playerVitals.SetDebugInvulnerable(true);
                ShowStory("PLAYTEST", "South gate architecture inspection active.", 3f);
            }

            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                PlayerTankController playerTank = FindAnyObjectByType<PlayerTankController>();
                playerTank?.EnterForPlaytest();
                ShowStory("PLAYTEST", "Direct Sherman takeover active. This shortcut only exists in the Unity Editor.", 4f);
            }

            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                player.position = new Vector3(-2.8f, 1f, 5.8f);
                player.rotation = Quaternion.identity;
                if (controller != null) controller.enabled = true;
                playerVitals.SetDebugInvulnerable(true);
                ShowStory("PLAYTEST", "Enemy tactical behavior test active. F6 focuses and F7 drops the nearest guard.", 5f);
            }

            if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
            {
                EnemyGuard nearest = FindNearestGuard();
                if (nearest != null)
                {
                    Vector3 viewingSide = Vector3.ProjectOnPlane(
                        player.position - nearest.transform.position, Vector3.up).normalized;
                    if (viewingSide.sqrMagnitude < 0.01f) viewingSide = -nearest.transform.forward;
                    Vector3 closeView = FindSafeGuardInspectionPosition(nearest, viewingSide);
                    CharacterController controller = player.GetComponent<CharacterController>();
                    if (controller != null) controller.enabled = false;
                    player.position = closeView;
                    if (controller != null) controller.enabled = true;
                    Vector3 direction = nearest.transform.position + Vector3.up * 1.25f -
                                        (player.position + Vector3.up * 0.65f);
                    direction.y = 0f;
                    if (direction.sqrMagnitude > 0.01f)
                    {
                        player.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    }
                    playerVitals.SetDebugInvulnerable(true);
                }
            }

            if (Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
            {
                EnemyGuard nearest = FindNearestGuard();
                if (nearest != null)
                {
                    Vector3 viewDirection = nearest.transform.right;
                    Vector3 closeView = FindSafeGuardInspectionPosition(nearest, viewDirection);
                    CharacterController controller = player.GetComponent<CharacterController>();
                    if (controller != null) controller.enabled = false;
                    player.position = closeView;
                    Vector3 lookDirection = nearest.transform.position + Vector3.up * 1.1f -
                                            (player.position + Vector3.up * 0.65f);
                    lookDirection.y = 0f;
                    if (lookDirection.sqrMagnitude > 0.01f)
                        player.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                    if (controller != null) controller.enabled = true;
                    playerVitals.SetDebugInvulnerable(true);
                    nearest.TakeDamage(999f, nearest.transform.forward,
                        nearest.transform.position + Vector3.up * 1.2f);
                    rifle?.RegisterHitConfirmation(true);
                }
            }

            if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null)
                {
                    controller.enabled = false;
                }

                player.position = new Vector3(0f, 1f, 58f);
                if (controller != null)
                {
                    controller.enabled = true;
                }

                rifle.GivePiat(2);
                foreach (EnemyGuard guard in FindObjectsByType<EnemyGuard>())
                {
                    guard.enabled = false;
                }
                stage = MissionStage.ReachSquare;
                ShowStory("PLAYTEST", "Tank encounter jump active. This shortcut only exists in the Unity Editor.", 4f);
            }

            if (Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame &&
                stage == MissionStage.DefeatPanzer)
            {
                tankDuel.RegisterPiatHit(true);
            }
#endif

            switch (stage)
            {
                case MissionStage.Approach:
                    if (player.position.z > -5f)
                    {
                        SetObjective(MissionStage.DisableRadio, "REACH THE ARTILLERY RADIO",
                            "Follow the RADIO marker to the red signal lamp, then hold E.");
                        ShowStory("LUCIA BIANCHI",
                            "The field set is beneath the red lamp. Get close and hold E to cut the transmission.",
                            7f);
                    }
                    break;

                case MissionStage.DisableRadio:
                    HandleInteraction(fieldRadio, "ARTILLERY RADIO", "DISABLING ARTILLERY RADIO",
                        1.1f, DisableRadio);
                    break;

                case MissionStage.RecoverPiat:
                    HandleInteraction(piatCache, "PIAT CACHE", "RECOVERING THE PIAT",
                        0.65f, RecoverPiat);
                    break;

                case MissionStage.ReachSquare:
                    if (player.position.z > 56f)
                    {
                        SetObjective(MissionStage.DefeatPanzer,
                            "FLANK THE PANZER IV — STRIKE ITS REAR ARMOR",
                            "Equip the PIAT with 2. Frontal hits will not penetrate.");
                        tankDuel.BeginDuel();
                    }
                    break;
            }
        }

#if UNITY_EDITOR
        private Vector3 FindSafeGuardInspectionPosition(EnemyGuard guard, Vector3 preferredDirection)
        {
            Vector3 preferred = Vector3.ProjectOnPlane(preferredDirection, Vector3.up).normalized;
            if (preferred.sqrMagnitude < 0.01f) preferred = -guard.transform.forward;
            CharacterController controller = player.GetComponent<CharacterController>();
            float radius = controller != null ? controller.radius * 0.92f : 0.31f;
            float halfSegment = controller != null
                ? Mathf.Max(0f, controller.height * 0.5f - radius)
                : 0.62f;
            float rootClearance = controller != null
                ? controller.height * 0.5f - controller.center.y + controller.skinWidth + 0.035f
                : 1f;
            float[] angles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            foreach (float angle in angles)
            {
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * preferred;
                Vector3 candidate = guard.transform.position + direction * 3.75f;
                Vector3 rayOrigin = candidate + Vector3.up * 3f;
                RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 6f, ~0,
                    QueryTriggerInteraction.Ignore);
                float groundY = float.NegativeInfinity;
                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider == null || hit.normal.y < 0.62f) continue;
                    Transform hitTransform = hit.collider.transform;
                    if (hitTransform == guard.transform || hitTransform.IsChildOf(guard.transform) ||
                        hitTransform == player || hitTransform.IsChildOf(player)) continue;
                    if (hit.point.y < -0.2f || hit.point.y > 1.15f) continue;
                    groundY = Mathf.Max(groundY, hit.point.y);
                }
                if (float.IsNegativeInfinity(groundY)) continue;
                candidate.y = groundY + rootClearance;

                Vector3 center = candidate + (controller != null ? controller.center : Vector3.zero);
                Vector3 bottom = center - Vector3.up * halfSegment;
                Vector3 top = center + Vector3.up * halfSegment;
                if (Physics.CheckCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore))
                    continue;

                // Sweep a torso-width corridor rather than only a thin ray to the face. This
                // rejects angles where a wall edge leaves the head visible but hides half the
                // uniform—the exact kind of misleading close-up this debug tool is meant to avoid.
                Vector3 sightStart = guard.transform.position + Vector3.up * 1.20f + direction * 0.68f;
                Vector3 sightEnd = candidate + Vector3.up * 0.68f;
                Vector3 sightVector = sightEnd - sightStart;
                if (Physics.SphereCast(sightStart, 0.28f, sightVector.normalized,
                        out _, sightVector.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                return candidate;
            }

            return new Vector3(guard.transform.position.x + preferred.x * 3.75f,
                1f, guard.transform.position.z + preferred.z * 3.75f);
        }

        private EnemyGuard FindNearestGuard()
        {
            EnemyGuard nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (EnemyGuard guard in FindObjectsByType<EnemyGuard>())
            {
                float distance = Vector3.Distance(player.position, guard.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = guard;
                }
            }
            return nearest;
        }
#endif

        private void HandleInteraction(GameObject target, string targetName, string actionName,
            float holdDuration, System.Action action)
        {
            if (target == null)
            {
                interactionHoldProgress = 0f;
                return;
            }

            float distance = Vector3.Distance(player.position, target.transform.position);
            if (distance < 7f && distance >= 3.2f)
            {
                interactionPrompt = $"{targetName}  •  {Mathf.CeilToInt(distance)} M  —  MOVE CLOSER";
                interactionHoldProgress = 0f;
            }
            if (distance < 3.2f)
            {
                bool holding = Keyboard.current != null && Keyboard.current.eKey.isPressed;
                interactionHoldProgress = holding
                    ? Mathf.Min(holdDuration, interactionHoldProgress + Time.deltaTime)
                    : Mathf.MoveTowards(interactionHoldProgress, 0f, Time.deltaTime * 2.4f);
                float progress = Mathf.Clamp01(interactionHoldProgress / holdDuration);
                interactionPrompt = progress > 0.01f
                    ? $"HOLD [ E ]   {actionName}   {Mathf.RoundToInt(progress * 100f)}%"
                    : $"HOLD [ E ]   {actionName}";
                if (interactionHoldProgress >= holdDuration)
                {
                    interactionHoldProgress = 0f;
                    action();
                }
            }
            else if (distance >= 7f)
            {
                interactionHoldProgress = 0f;
            }
        }

        private void DisableRadio()
        {
            foreach (Light lightComponent in fieldRadio.GetComponentsInChildren<Light>())
            {
                lightComponent.enabled = false;
            }

            foreach (Renderer rendererComponent in fieldRadio.GetComponentsInChildren<Renderer>())
            {
                rendererComponent.material.color *= 0.45f;
            }

            SetObjective(MissionStage.RecoverPiat, "RECOVER THE PARTISAN PIAT",
                "Transmission stopped. Follow the PIAT marker to the old cooper's yard.");
            ShowStory("LUCIA BIANCHI",
                "Radio disabled. Their artillery has lost us. Follow my chalk marks to the PIAT.", 7f);
        }

        private void RecoverPiat()
        {
            rifle.GivePiat(2);
            foreach (Light lightComponent in piatCache.GetComponentsInChildren<Light>())
            {
                lightComponent.enabled = false;
            }

            SetObjective(MissionStage.ReachSquare, "REACH THE VILLAGE SQUARE",
                "Continue north along the main street to support Briar Rose.");
            ShowStory("ARJUN RAO", "PIAT recovered. Two bombs. Moving north to the square.", 6f);
        }

        public void ReportArmorDeflection()
        {
            ShowStory("ARJUN RAO", "Frontal armor held. I need the rear engine plate.", 4f);
        }

        public void ReportRearArmorHit()
        {
            objective = "HOLD COVER — BRIAR ROSE IS TAKING THE SHOT";
            objectiveDetail = "The Panzer is disabled. Keep clear of Briar Rose's firing line.";
            objectivePulseUntil = Time.time + 4f;
            ShowStory("SERGEANT VALE", "That stopped him! Traverse is clear—firing!", 5f);
        }

        public void PlayerEnteredSherman()
        {
            if (missionComplete)
            {
                return;
            }

            SetObjective(MissionStage.DefeatPanzer, "COMMAND BRIAR ROSE — DESTROY THE PANZER IV",
                "Drive with WASD. Aim the turret with the mouse and fire with left click.");
            tankDuel.BeginDuel();
            ShowStory("SERGEANT VALE", "Rao, take the commander's sight. Driver answers to you!", 6f);
        }

        public void PlayerExitedSherman()
        {
            if (!missionComplete && stage == MissionStage.DefeatPanzer)
            {
                objective = "FLANK THE PANZER IV — STRIKE ITS REAR ARMOR";
                objectiveDetail = "Equip the PIAT with 2 and hit the rear engine plate.";
                objectivePulseUntil = Time.time + 2f;
            }
        }

        public void CompleteMission()
        {
            missionComplete = true;
            stage = MissionStage.Complete;
            objective = "MISSION COMPLETE";
            PrototypeHud hud = player != null ? player.GetComponent<PrototypeHud>() : null;
            if (hud != null)
            {
                hud.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowStory("ARJUN RAO", "This is not a retreat plan. It is a list of what they mean to leave behind.", 12f);
        }

        private void SetObjective(MissionStage newStage, string newObjective,
            string newObjectiveDetail = "")
        {
            stage = newStage;
            objective = newObjective;
            objectiveDetail = newObjectiveDetail;
            objectivePulseUntil = Time.time + 3.5f;
        }

        private void UpdateObjectiveBeacon()
        {
            if (stage != MissionStage.DisableRadio || fieldRadio == null)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f);
            foreach (Light signalLamp in fieldRadio.GetComponentsInChildren<Light>())
            {
                if (!signalLamp.enabled) continue;
                signalLamp.color = Color.Lerp(new Color(0.72f, 0.035f, 0.015f),
                    new Color(1f, 0.20f, 0.055f), pulse);
                signalLamp.intensity = Mathf.Lerp(2.2f, 3.4f, pulse);
                signalLamp.range = Mathf.Lerp(5.2f, 6.8f, pulse);
            }
        }

        private bool TryGetWaypoint(out Vector3 worldPosition, out string label)
        {
            worldPosition = Vector3.zero;
            label = string.Empty;
            switch (stage)
            {
                case MissionStage.Approach when lucia != null:
                    worldPosition = lucia.position + Vector3.up * 1.85f;
                    label = "LUCIA";
                    return true;
                case MissionStage.DisableRadio when fieldRadio != null:
                    worldPosition = fieldRadio.transform.position + Vector3.up * 2.25f;
                    label = "ARTILLERY RADIO";
                    return true;
                case MissionStage.RecoverPiat when piatCache != null:
                    worldPosition = piatCache.transform.position + Vector3.up * 1.95f;
                    label = "PIAT CACHE";
                    return true;
                case MissionStage.ReachSquare:
                    worldPosition = new Vector3(0f, 1.8f, 61f);
                    label = "VILLAGE SQUARE";
                    return true;
                case MissionStage.DefeatPanzer when PlayerTankController.IsAnyTankControlled &&
                                                    tankDuel != null &&
                                                    tankDuel.PanzerTransform != null:
                    worldPosition = tankDuel.PanzerTransform.position + Vector3.up * 2.45f;
                    label = "PANZER IV";
                    return true;
                case MissionStage.DefeatPanzer when panzerRearArmor != null:
                    worldPosition = panzerRearArmor.position + Vector3.up * 0.45f;
                    label = "REAR ENGINE PLATE";
                    return true;
                default:
                    return false;
            }
        }

        public void ShowStory(string speaker, string message, float duration)
        {
            storyMessage = $"{speaker}:  {message}";
            storyMessageUntil = Time.time + duration;
        }

        private void OnGUI()
        {
            uiScale = Mathf.Max(0.5f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            canvasWidth = Screen.width / uiScale;
            canvasHeight = Screen.height / uiScale;

            EnsureStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));

            if (playerVitals != null && playerVitals.IsDead && !missionComplete)
            {
                DrawFullScreenOverlay("ARJUN HAS FALLEN", "RESTART MISSION", () =>
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name));
                GUI.matrix = previousMatrix;
                return;
            }

            if (missionComplete)
            {
                DrawFullScreenOverlay("THE SILENT BELL", "RETURN TO MAIN MENU", () =>
                    SceneManager.LoadScene("Frontend"), "MISSION COMPLETE");
                GUI.matrix = previousMatrix;
                return;
            }

            if (Time.time - missionStartedAt < 6f)
            {
                float age = Time.time - missionStartedAt;
                float alpha = Mathf.Clamp01(Mathf.Min(age, 6f - age));
                Color old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(new Rect(0f, canvasHeight * 0.20f, canvasWidth, 56f), "LEVEL 1", smallStyle);
                GUI.Label(new Rect(0f, canvasHeight * 0.20f + 42f, canvasWidth, 72f), "THE SILENT BELL", titleStyle);
                GUI.Label(new Rect(0f, canvasHeight * 0.20f + 108f, canvasWidth, 32f),
                    "SAN CELESTE  •  18 MARCH 1944  •  04:40 HOURS", smallStyle);
                GUI.color = old;
            }

            float objectiveWidth = Mathf.Min(520f, canvasWidth * 0.48f);
            Color panelColor = Time.time < objectivePulseUntil
                ? new Color(0.20f, 0.16f, 0.07f, 0.88f)
                : new Color(0.02f, 0.035f, 0.04f, 0.78f);
            DrawPanel(new Rect(22f, 20f, objectiveWidth, 96f), panelColor);
            GUI.Label(new Rect(38f, 27f, objectiveWidth - 32f, 21f),
                GetObjectiveProgressLabel(), smallStyle);
            GUI.Label(new Rect(38f, 50f, objectiveWidth - 32f, 32f), objective, objectiveStyle);
            GUI.Label(new Rect(38f, 78f, objectiveWidth - 32f, 28f), objectiveDetail,
                objectiveDetailStyle);

            DrawControlsCard();
            DrawWaypoint();

            if (!string.IsNullOrEmpty(interactionPrompt))
            {
                float width = Mathf.Min(500f, canvasWidth - 80f);
                DrawPanel(new Rect(canvasWidth * 0.5f - width * 0.5f, canvasHeight * 0.70f, width, 48f),
                    new Color(0.04f, 0.05f, 0.04f, 0.90f));
                GUI.Label(new Rect(canvasWidth * 0.5f - width * 0.5f, canvasHeight * 0.70f, width, 48f),
                    interactionPrompt, promptStyle);
                if (interactionHoldProgress > 0f)
                {
                    float required = stage == MissionStage.DisableRadio ? 1.1f : 0.65f;
                    DrawPanel(new Rect(canvasWidth * 0.5f - width * 0.5f,
                            canvasHeight * 0.70f + 45f,
                            width * Mathf.Clamp01(interactionHoldProgress / required), 3f),
                        new Color(0.95f, 0.67f, 0.20f, 0.98f));
                }
            }

            if (Time.time < storyMessageUntil && !string.IsNullOrEmpty(storyMessage))
            {
                float width = Mathf.Min(860f, canvasWidth - 100f);
                Rect subtitleRect = new Rect(canvasWidth * 0.5f - width * 0.5f, canvasHeight - 130f, width, 54f);
                DrawPanel(subtitleRect, new Color(0.01f, 0.015f, 0.02f, 0.86f));
                GUI.Label(subtitleRect, storyMessage, subtitleStyle);
            }

            GUI.matrix = previousMatrix;
        }

        private void DrawWaypoint()
        {
            if (player == null || !TryGetWaypoint(out Vector3 worldPosition, out string label))
            {
                return;
            }

            if (playerCamera == null)
            {
                playerCamera = player.GetComponentInChildren<Camera>();
                if (playerCamera == null) return;
            }

            Vector3 viewport = playerCamera.WorldToViewportPoint(worldPosition);
            bool behind = viewport.z <= 0f;
            if (behind)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            bool onScreen = !behind && viewport.x > 0.07f && viewport.x < 0.93f &&
                            viewport.y > 0.12f && viewport.y < 0.84f;
            float x = Mathf.Clamp(viewport.x * canvasWidth, 92f, canvasWidth - 92f);
            float y = Mathf.Clamp((1f - viewport.y) * canvasHeight, 132f, canvasHeight - 138f);
            float distance = Vector3.Distance(player.position, worldPosition);
            float pulse = 0.72f + Mathf.Sin(Time.time * 3.8f) * 0.16f;
            bool threatMarker = stage == MissionStage.DefeatPanzer;
            Color markerColor = threatMarker
                ? new Color(0.88f, 0.19f, 0.075f, pulse + 0.08f)
                : new Color(0.94f, 0.66f, 0.20f, pulse);

            if (onScreen)
            {
                DrawPanel(new Rect(x - 14f, y - 1f, 9f, 2f), markerColor);
                DrawPanel(new Rect(x + 5f, y - 1f, 9f, 2f), markerColor);
                DrawPanel(new Rect(x - 1f, y - 14f, 2f, 9f), markerColor);
                DrawPanel(new Rect(x - 1f, y + 5f, 2f, 9f), markerColor);
                GUI.Label(new Rect(x - 110f, y + 16f, 220f, 22f), label, waypointStyle);
                GUI.Label(new Rect(x - 110f, y + 36f, 220f, 20f),
                    $"{Mathf.CeilToInt(distance)} M", waypointDistanceStyle);
                return;
            }

            string direction = viewport.x < 0.08f ? "<  " : viewport.x > 0.92f ? "  >" :
                viewport.y > 0.84f ? "  ^" : "  v";
            Rect edgeCard = new Rect(x - 90f, y - 22f, 180f, 48f);
            DrawPanel(edgeCard, new Color(0.025f, 0.04f, 0.04f, 0.92f));
            DrawPanel(new Rect(edgeCard.x, edgeCard.y, edgeCard.width, 2f), markerColor);
            GUI.Label(new Rect(edgeCard.x + 8f, edgeCard.y + 5f, edgeCard.width - 16f, 20f),
                direction + label, waypointStyle);
            GUI.Label(new Rect(edgeCard.x + 8f, edgeCard.y + 25f, edgeCard.width - 16f, 18f),
                $"{Mathf.CeilToInt(distance)} M", waypointDistanceStyle);
        }

        private string GetObjectiveProgressLabel()
        {
            // The briefing has four promises. Keep the live HUD tied to that same structure so
            // a new player always knows whether they are still infiltrating or have reached the
            // final tank encounter; the square approach and duel are both the fourth promise.
            return stage switch
            {
                MissionStage.Approach => "MISSION STEP 1 OF 4  •  INFILTRATE",
                MissionStage.DisableRadio => "MISSION STEP 2 OF 4  •  SILENCE THE RADIO",
                MissionStage.RecoverPiat => "MISSION STEP 3 OF 4  •  RECOVER THE PIAT",
                MissionStage.ReachSquare => "MISSION STEP 4 OF 4  •  SUPPORT BRIAR ROSE",
                MissionStage.DefeatPanzer => "MISSION STEP 4 OF 4  •  DEFEAT THE PANZER",
                MissionStage.Complete => "MISSION COMPLETE",
                _ => "CURRENT OBJECTIVE"
            };
        }

        private void DrawControlsCard()
        {
            if (PlayerTankController.IsAnyTankControlled)
            {
                return;
            }

            bool expanded = controlsPinned || Time.time < controlsHintUntil;
            float width = expanded ? 320f : 132f;
            float height = expanded ? 260f : 30f;
            Rect card = new Rect(canvasWidth - width - 22f, 20f, width, height);
            DrawPanel(card, expanded
                ? new Color(0.13f, 0.15f, 0.14f, 0.98f)
                : new Color(0.018f, 0.030f, 0.033f, 0.82f));

            if (!expanded)
            {
                GUI.Label(card, "F1  CONTROLS", smallStyle);
                return;
            }

            GUI.Label(new Rect(card.x + 16f, card.y + 10f, card.width - 32f, 22f),
                "FIELD CONTROLS  •  F1 TO HIDE", smallStyle);
            GUI.Label(new Rect(card.x + 20f, card.y + 39f, card.width - 40f, card.height - 48f),
                "W A S D     Move\n" +
                "MOUSE       Look / aim\n" +
                "SHIFT       Sprint\n" +
                "SPACE       Jump\n" +
                "LMB         Fire\n" +
                "R           Reload\n" +
                "1 / 2       Rifle / PIAT\n" +
                "E           Interact\n" +
                "ESC         Release cursor", controlsStyle);
        }

        private void DrawFullScreenOverlay(string heading, string buttonText, System.Action onButton,
            string kicker = "MISSION FAILED")
        {
            DrawPanel(new Rect(0f, 0f, canvasWidth, canvasHeight), new Color(0.01f, 0.015f, 0.02f, 0.82f));
            GUI.Label(new Rect(0f, canvasHeight * 0.32f, canvasWidth, 32f), kicker, smallStyle);
            GUI.Label(new Rect(0f, canvasHeight * 0.32f + 34f, canvasWidth, 82f), heading, completeStyle);
            if (GUI.Button(new Rect(canvasWidth * 0.5f - 145f, canvasHeight * 0.58f, 290f, 48f),
                    buttonText, buttonStyle))
            {
                onButton();
            }
        }

        private void EnsureStyles()
        {
            if (objectiveStyle != null)
            {
                return;
            }

            smallStyle = new GUIStyle(GUI.skin.label)
            {
                font = displayFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.72f, 0.68f, 0.52f) }
            };
            objectiveStyle = new GUIStyle(GUI.skin.label)
            {
                font = displayFont,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.93f, 0.84f) }
            };
            objectiveDetailStyle = new GUIStyle(GUI.skin.label)
            {
                font = bodyFont,
                fontSize = 14,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                normal = { textColor = new Color(0.82f, 0.83f, 0.78f) }
            };
            subtitleStyle = new GUIStyle(objectiveStyle)
            {
                font = bodyFont,
                fontSize = 18,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            promptStyle = new GUIStyle(subtitleStyle)
            {
                font = displayFont,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.80f, 0.33f) }
            };
            titleStyle = new GUIStyle(subtitleStyle)
            {
                font = displayFont,
                fontStyle = FontStyle.Bold,
                fontSize = 42
            };
            completeStyle = new GUIStyle(titleStyle)
            {
                fontSize = 48,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = displayFont,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            buttonStyle.normal.background = SolidTexture(new Color(0.035f, 0.052f, 0.054f, 0.98f));
            buttonStyle.hover.background = SolidTexture(new Color(0.11f, 0.14f, 0.13f, 0.98f));
            buttonStyle.active.background = SolidTexture(new Color(0.22f, 0.17f, 0.075f, 0.98f));
            buttonStyle.normal.textColor = new Color(0.93f, 0.91f, 0.84f);
            buttonStyle.hover.textColor = Color.white;
            controlsStyle = new GUIStyle(subtitleStyle)
            {
                font = bodyFont,
                fontSize = 16,
                alignment = TextAnchor.UpperLeft,
                wordWrap = false,
                normal = { textColor = new Color(1f, 0.99f, 0.94f) }
            };
            waypointStyle = new GUIStyle(objectiveStyle)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.88f, 0.53f) }
            };
            waypointDistanceStyle = new GUIStyle(objectiveDetailStyle)
            {
                font = displayFont,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.93f, 0.84f) }
            };
        }

        private static void DrawPanel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static Texture2D SolidTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
