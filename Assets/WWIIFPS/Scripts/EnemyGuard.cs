using System.Collections;
using UnityEngine;

namespace WWIIFPS
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class EnemyGuard : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Light muzzleFlash;
        [SerializeField] private ParticleSystem muzzleBlast;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float health = 100f;
        [SerializeField] private float detectionRange = 30f;
        [SerializeField] private float attackRange = 22f;
        [SerializeField] private float movementSpeed = 1.35f;
        [SerializeField] private float secondsBetweenShots = 1.8f;
        [SerializeField] private float damagePerShot = 9f;

        private CharacterController characterController;
        private Transform hips;
        private Transform spine;
        private Transform leftUpperLeg;
        private Transform rightUpperLeg;
        private Transform leftKnee;
        private Transform rightKnee;
        private Transform leftShoulder;
        private Transform rightShoulder;
        private Transform head;
        private Transform rifleRig;
        private float nextShotTime;
        private float nextTacticalDecision;
        private float coverMoveUntil;
        private float coverMoveSpeed;
        private float crouchUntil;
        private Vector3 tacticalDestination;
        private Vector3 hipsRestPosition;
        private Quaternion leftUpperLegRest;
        private Quaternion rightUpperLegRest;
        private Quaternion leftKneeRest;
        private Quaternion rightKneeRest;
        private Quaternion spineRest;
        private Quaternion leftShoulderRest;
        private Quaternion rightShoulderRest;
        private Quaternion headRest;
        private Quaternion rifleRest;
        private float animationPhase;
        private float standingControllerHeight;
        private Vector3 standingControllerCenter;
        private bool movingToCover;
        private bool isDead;
        private AudioSource weaponAudio;

        public bool IsDead => isDead;

        public void Configure(Transform target, PlayerVitals vitals, Transform muzzlePoint,
            Light flash, ParticleSystem blast, LineRenderer shotTracer, Transform soldierVisual)
        {
            player = target;
            playerVitals = vitals;
            muzzle = muzzlePoint;
            muzzleFlash = flash;
            muzzleBlast = blast;
            tracer = shotTracer;
            visualRoot = soldierVisual;
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            standingControllerHeight = characterController.height;
            standingControllerCenter = characterController.center;
            visualRoot ??= FindNamed(transform, "Authored German Rifleman");
            hips = FindNamed(transform, "Rig_Hips");
            spine = FindNamed(transform, "Rig_Spine");
            leftUpperLeg = FindNamed(transform, "Rig_LeftUpperLeg");
            rightUpperLeg = FindNamed(transform, "Rig_RightUpperLeg");
            leftKnee = FindNamed(transform, "Rig_LeftKnee");
            rightKnee = FindNamed(transform, "Rig_RightKnee");
            leftShoulder = FindNamed(transform, "Rig_LeftShoulder");
            rightShoulder = FindNamed(transform, "Rig_RightShoulder");
            head = FindNamed(transform, "Rig_Head");
            rifleRig = FindNamed(transform, "Rig_Rifle");
            if (hips != null) hipsRestPosition = hips.localPosition;
            if (leftUpperLeg != null) leftUpperLegRest = leftUpperLeg.localRotation;
            if (rightUpperLeg != null) rightUpperLegRest = rightUpperLeg.localRotation;
            if (leftKnee != null) leftKneeRest = leftKnee.localRotation;
            if (rightKnee != null) rightKneeRest = rightKnee.localRotation;
            if (spine != null) spineRest = spine.localRotation;
            if (leftShoulder != null) leftShoulderRest = leftShoulder.localRotation;
            if (rightShoulder != null) rightShoulderRest = rightShoulder.localRotation;
            if (head != null) headRest = head.localRotation;
            if (rifleRig != null) rifleRest = rifleRig.localRotation;
            animationPhase = Random.Range(0f, Mathf.PI * 2f);
            nextTacticalDecision = Time.time + Random.Range(0.8f, 2.1f);
            weaponAudio = gameObject.AddComponent<AudioSource>();
            weaponAudio.playOnAwake = false;
            weaponAudio.spatialBlend = 1f;
            weaponAudio.minDistance = 3f;
            weaponAudio.maxDistance = 65f;
            weaponAudio.rolloffMode = AudioRolloffMode.Logarithmic;
            weaponAudio.volume = 0.60f;

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (tracer != null)
            {
                tracer.positionCount = 0;
            }

            muzzleBlast?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (isDead || player == null || playerVitals == null || playerVitals.IsDead)
            {
                return;
            }

            Vector3 targetPoint = player.position + Vector3.up * 0.65f;
            Vector3 offset = targetPoint - (transform.position + Vector3.up * 1.4f);
            float distance = offset.magnitude;
            if (distance > detectionRange)
            {
                AnimateStance(false, false);
                transform.Rotate(0f, Mathf.Sin(Time.time * 0.45f) * 8f * Time.deltaTime, 0f);
                return;
            }

            Vector3 flatDirection = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            if (flatDirection.sqrMagnitude > 0.01f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(flatDirection);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRotation,
                    150f * Time.deltaTime);
            }

            bool clearShot = Physics.Raycast(transform.position + Vector3.up * 1.4f, offset.normalized,
                out RaycastHit hit, detectionRange, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<PlayerVitals>() != null;

            if (movingToCover)
            {
                Vector3 coverOffset = Vector3.ProjectOnPlane(tacticalDestination - transform.position, Vector3.up);
                if (coverOffset.sqrMagnitude < 0.22f || Time.time >= coverMoveUntil)
                {
                    movingToCover = false;
                    crouchUntil = Time.time + Random.Range(1.0f, 1.75f);
                    nextTacticalDecision = crouchUntil + Random.Range(0.65f, 1.3f);
                    AnimateStance(false, true);
                    return;
                }

                Vector3 coverDirection = coverOffset.normalized;
                Vector3 guardedRunDirection = Vector3.Slerp(coverDirection, flatDirection, 0.22f).normalized;
                if (guardedRunDirection.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(guardedRunDirection), 260f * Time.deltaTime);
                }
                Vector3 coverVelocity = coverDirection * coverMoveSpeed;
                characterController.SimpleMove(coverVelocity);
                AnimateStance(true, false);
                return;
            }

            if (Time.time < crouchUntil)
            {
                AnimateStance(false, true);
                return;
            }

            if (Time.time >= nextTacticalDecision)
            {
                SelectTacticalAction(distance, clearShot);
                if (movingToCover || Time.time < crouchUntil)
                {
                    AnimateStance(movingToCover, !movingToCover);
                    return;
                }
            }

            bool advancing = distance > attackRange * 0.70f && clearShot;
            if (advancing) characterController.SimpleMove(transform.forward * movementSpeed);
            AnimateStance(advancing, false);

            if (distance <= attackRange && clearShot && Time.time >= nextShotTime)
            {
                nextShotTime = Time.time + secondsBetweenShots;
                StartCoroutine(ShowShot(targetPoint));
            }
        }

        private void SelectTacticalAction(float distance, bool clearShot)
        {
            nextTacticalDecision = Time.time + Random.Range(2.0f, 3.6f);
            float choice = Random.value;

            if (choice < 0.38f || !clearShot && choice < 0.58f)
            {
                crouchUntil = Time.time + Random.Range(0.85f, 1.65f);
                return;
            }

            if (choice < 0.84f)
            {
                if (TrySelectPhysicalCover(out tacticalDestination))
                {
                    movingToCover = true;
                    coverMoveSpeed = Random.Range(2.15f, 2.65f);
                    coverMoveUntil = Time.time + Random.Range(1.65f, 2.8f);
                    return;
                }

                float currentSide = Mathf.Abs(transform.position.x) > 1.1f
                    ? Mathf.Sign(transform.position.x)
                    : (Random.value < 0.5f ? -1f : 1f);
                float coverX = currentSide * Random.Range(4.8f, 6.25f);
                float depthShift = distance < attackRange * 0.65f
                    ? Random.Range(-3.8f, -1.8f)
                    : Random.Range(-1.3f, 3.2f);
                tacticalDestination = new Vector3(coverX, transform.position.y,
                    Mathf.Clamp(transform.position.z + depthShift, -20f, 60f));
                movingToCover = true;
                coverMoveSpeed = Random.Range(2.15f, 2.65f);
                coverMoveUntil = Time.time + Random.Range(1.35f, 2.3f);
                return;
            }

            crouchUntil = Time.time + Random.Range(0.45f, 0.85f);
        }

        private bool TrySelectPhysicalCover(out Vector3 destination)
        {
            destination = transform.position;
            if (player == null)
            {
                return false;
            }

            Vector3 awayFromPlayer = Vector3.ProjectOnPlane(transform.position - player.position,
                Vector3.up).normalized;
            if (awayFromPlayer.sqrMagnitude < 0.01f) awayFromPlayer = -transform.forward;

            float bestScore = float.MinValue;
            bool found = false;
            Vector3 playerEye = player.position + Vector3.up * 1.35f;
            for (int sample = 0; sample < 12; sample++)
            {
                float radius = Mathf.Lerp(2.4f, 6.2f, (sample % 4) / 3f);
                float angle = -105f + sample * 19f + Random.Range(-7f, 7f);
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * awayFromPlayer;
                Vector3 candidate = transform.position + direction * radius;
                candidate.x = Mathf.Clamp(candidate.x, -7.2f, 7.2f);
                candidate.z = Mathf.Clamp(candidate.z, -22f, 61f);

                if (!Physics.Raycast(candidate + Vector3.up * 2.2f, Vector3.down,
                        out RaycastHit groundHit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                candidate.y = groundHit.point.y;
                Vector3 capsuleBottom = candidate + Vector3.up * 0.38f;
                Vector3 capsuleTop = candidate + Vector3.up * 1.48f;
                if (Physics.CheckCapsule(capsuleBottom, capsuleTop, 0.31f, ~0,
                        QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                Vector3 candidateEye = candidate + Vector3.up * 1.25f;
                if (!Physics.Linecast(candidateEye, playerEye, out RaycastHit coverHit, ~0,
                        QueryTriggerInteraction.Ignore) ||
                    coverHit.collider.GetComponentInParent<PlayerVitals>() != null)
                {
                    continue;
                }

                float protection = Mathf.Clamp01(1f - coverHit.distance /
                    Mathf.Max(0.1f, Vector3.Distance(candidateEye, playerEye)));
                float travelPenalty = Vector3.Distance(transform.position, candidate) * 0.07f;
                float score = protection * 1.6f - travelPenalty + Random.Range(0f, 0.18f);
                if (score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                destination = candidate;
                found = true;
            }

            return found;
        }

        private void AnimateStance(bool moving, bool crouching)
        {
            float blend = 1f - Mathf.Exp(-9f * Time.deltaTime);
            float gait = moving ? Mathf.Sin(Time.time * 10f) : 0f;
            float breath = Mathf.Sin(Time.time * 1.65f + animationPhase);
            float hipDrop = crouching ? 0.21f : moving ? 0.025f + Mathf.Abs(gait) * 0.018f : 0f;

            float targetControllerHeight = crouching ? standingControllerHeight * 0.72f :
                standingControllerHeight;
            characterController.height = Mathf.Lerp(characterController.height, targetControllerHeight,
                blend);
            characterController.center = standingControllerCenter + Vector3.down *
                ((standingControllerHeight - characterController.height) * 0.5f);

            if (hips != null)
            {
                Vector3 target = hipsRestPosition + Vector3.down * hipDrop;
                target.x += moving ? gait * 0.010f : breath * 0.0025f;
                hips.localPosition = Vector3.Lerp(hips.localPosition, target, blend);
            }

            if (spine != null)
            {
                Quaternion target = spineRest * Quaternion.Euler(
                    (crouching ? -7f : moving ? 2f : 0f) + breath * 0.55f,
                    moving ? gait * 1.4f : 0f,
                    moving ? gait * 1.8f : breath * 0.32f);
                spine.localRotation = Quaternion.Slerp(spine.localRotation, target, blend * 0.72f);
            }

            if (head != null)
            {
                float watch = !moving && !crouching
                    ? Mathf.Sin(Time.time * 0.52f + animationPhase) * 1.8f
                    : 0f;
                Quaternion target = headRest * Quaternion.Euler(breath * 0.20f, watch, -watch * 0.14f);
                head.localRotation = Quaternion.Slerp(head.localRotation, target, blend * 0.55f);
            }

            if (leftShoulder != null)
            {
                Quaternion target = leftShoulderRest * Quaternion.Euler(
                    moving ? -gait * 7f : crouching ? -3.5f : breath * 0.25f, 0f, 0f);
                leftShoulder.localRotation = Quaternion.Slerp(leftShoulder.localRotation, target, blend * 0.62f);
            }
            if (rightShoulder != null)
            {
                Quaternion target = rightShoulderRest * Quaternion.Euler(
                    moving ? gait * 7f : crouching ? -3.5f : -breath * 0.25f, 0f, 0f);
                rightShoulder.localRotation = Quaternion.Slerp(rightShoulder.localRotation, target, blend * 0.62f);
            }

            if (rifleRig != null)
            {
                Quaternion target = rifleRest * Quaternion.Euler(
                    crouching ? -2.8f : moving ? Mathf.Abs(gait) * 0.8f : breath * 0.18f,
                    0f, moving ? gait * 0.65f : 0f);
                rifleRig.localRotation = Quaternion.Slerp(rifleRig.localRotation, target, blend * 0.70f);
            }

            float crouchThigh = crouching ? -31f : 0f;
            float crouchKnee = crouching ? 57f : 0f;
            float stride = moving ? gait * 19f : 0f;
            float kneeLiftLeft = moving ? Mathf.Max(0f, -gait) * 23f : 0f;
            float kneeLiftRight = moving ? Mathf.Max(0f, gait) * 23f : 0f;

            if (leftUpperLeg != null)
            {
                Quaternion target = leftUpperLegRest * Quaternion.Euler(crouchThigh + stride, 0f, 0f);
                leftUpperLeg.localRotation = Quaternion.Slerp(leftUpperLeg.localRotation, target, blend);
            }
            if (rightUpperLeg != null)
            {
                Quaternion target = rightUpperLegRest * Quaternion.Euler(crouchThigh - stride, 0f, 0f);
                rightUpperLeg.localRotation = Quaternion.Slerp(rightUpperLeg.localRotation, target, blend);
            }
            if (leftKnee != null)
            {
                Quaternion target = leftKneeRest * Quaternion.Euler(crouchKnee + kneeLiftLeft, 0f, 0f);
                leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, target, blend);
            }
            if (rightKnee != null)
            {
                Quaternion target = rightKneeRest * Quaternion.Euler(crouchKnee + kneeLiftRight, 0f, 0f);
                rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, target, blend);
            }
        }

        public void TakeDamage(float amount)
        {
            TakeDamage(amount, -transform.forward, transform.position + Vector3.up * 1.2f);
        }

        public void TakeDamage(float amount, Vector3 shotDirection, Vector3 hitPoint)
        {
            if (isDead)
            {
                return;
            }

            health -= amount;
            if (health <= 0f)
            {
                isDead = true;
                StopAllCoroutines();
                characterController.enabled = false;
                if (muzzleFlash != null) muzzleFlash.enabled = false;
                if (tracer != null) tracer.positionCount = 0;
                muzzleBlast?.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                foreach (Collider childCollider in GetComponentsInChildren<Collider>())
                {
                    childCollider.enabled = false;
                }

                DropRifle(shotDirection);
                StartCoroutine(DeathCollapse(shotDirection, hitPoint));
            }
            else
            {
                StartCoroutine(Flinch(shotDirection));
            }
        }

        private void DropRifle(Vector3 shotDirection)
        {
            if (rifleRig == null)
            {
                return;
            }

            Transform droppedRifle = rifleRig;
            rifleRig = null;
            droppedRifle.SetParent(null, true);
            BoxCollider rifleCollider = droppedRifle.gameObject.AddComponent<BoxCollider>();
            rifleCollider.center = new Vector3(0f, 0.46f, 0.04f);
            rifleCollider.size = new Vector3(0.16f, 1.18f, 0.13f);
            Rigidbody body = droppedRifle.gameObject.AddComponent<Rigidbody>();
            body.mass = 3.6f;
            body.linearDamping = 0.22f;
            body.angularDamping = 0.16f;
            Vector3 impulseDirection = Vector3.ProjectOnPlane(shotDirection, Vector3.up).normalized;
            if (impulseDirection.sqrMagnitude < 0.01f) impulseDirection = transform.forward;
            body.AddForce(impulseDirection * 1.45f + Vector3.up * 0.85f, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * 2.4f, ForceMode.Impulse);
            Destroy(droppedRifle.gameObject, 35f);
        }

        private IEnumerator ShowShot(Vector3 targetPoint)
        {
            float distance = Vector3.Distance(transform.position, targetPoint);
            float hitChance = Mathf.Lerp(0.74f, 0.43f, Mathf.InverseLerp(7f, attackRange, distance));
            bool shotHits = Random.value <= hitChance;
            Vector3 aimedPoint = shotHits
                ? targetPoint + Random.insideUnitSphere * 0.055f
                : targetPoint + new Vector3(Random.Range(-1.25f, 1.25f), Random.Range(-0.65f, 1.05f),
                    Random.Range(-0.20f, 0.20f));
            if (weaponAudio != null) weaponAudio.pitch = Random.Range(0.965f, 1.045f);
            weaponAudio?.PlayOneShot(ProceduralCombatAudio.RifleShot, 0.58f);
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = true;
            }

            muzzleBlast?.Play();
            if (muzzle != null)
            {
                ImpactEffects.SpawnRifleDischarge(muzzle.position,
                    (aimedPoint - muzzle.position).normalized);
            }

            bool showTracer = tracer != null && muzzle != null && Random.value < 0.08f;
            if (showTracer)
            {
                tracer.positionCount = 2;
                tracer.SetPosition(0, muzzle.position);
                Vector3 tracerEnd = Vector3.Lerp(muzzle.position, aimedPoint, 0.14f);
                tracerEnd += Random.insideUnitSphere * 0.035f;
                tracer.SetPosition(1, tracerEnd);
            }

            Quaternion visualRest = visualRoot != null ? visualRoot.localRotation : Quaternion.identity;
            if (visualRoot != null)
            {
                visualRoot.localRotation = visualRest * Quaternion.Euler(-2.8f, 0f, 0.8f);
            }

            yield return new WaitForSeconds(0.038f);
            if (shotHits && !isDead && playerVitals != null && !playerVitals.IsDead)
            {
                playerVitals.TakeDamage(damagePerShot, transform.position);
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (tracer != null)
            {
                tracer.positionCount = 0;
            }

            float recoilTime = 0f;
            while (visualRoot != null && recoilTime < 0.11f && !isDead)
            {
                recoilTime += Time.deltaTime;
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, visualRest,
                    Mathf.Clamp01(recoilTime / 0.11f));
                yield return null;
            }

            if (visualRoot != null && !isDead) visualRoot.localRotation = visualRest;
            yield return new WaitForSeconds(0.24f);
            if (!isDead)
            {
                if (weaponAudio != null) weaponAudio.pitch = Random.Range(0.975f, 1.035f);
                weaponAudio?.PlayOneShot(ProceduralCombatAudio.BoltAction, 0.36f);
                Vector3 casingPosition = rifleRig != null
                    ? rifleRig.position + transform.right * 0.08f + Vector3.up * 0.03f
                    : transform.position + Vector3.up * 1.15f;
                EjectedCasing.Spawn(casingPosition, transform.right, transform.forward);
            }
        }

        private IEnumerator Flinch(Vector3 shotDirection)
        {
            if (spine == null)
            {
                yield break;
            }

            Quaternion rest = spine.localRotation;
            float side = Mathf.Sign(Vector3.Dot(transform.right, shotDirection));
            Quaternion recoil = rest * Quaternion.Euler(-8f, side * 5f, side * -9f);
            float elapsed = 0f;
            while (elapsed < 0.09f && !isDead)
            {
                elapsed += Time.deltaTime;
                spine.localRotation = Quaternion.Slerp(rest, recoil, Mathf.SmoothStep(0f, 1f, elapsed / 0.09f));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < 0.18f && !isDead)
            {
                elapsed += Time.deltaTime;
                spine.localRotation = Quaternion.Slerp(recoil, rest, Mathf.SmoothStep(0f, 1f, elapsed / 0.18f));
                yield return null;
            }

            if (!isDead) spine.localRotation = rest;
        }

        private IEnumerator DeathCollapse(Vector3 shotDirection, Vector3 hitPoint)
        {
            Vector3 planarForce = Vector3.ProjectOnPlane(shotDirection, Vector3.up).normalized;
            if (planarForce.sqrMagnitude < 0.01f) planarForce = -transform.forward;
            planarForce = (planarForce + transform.right * Random.Range(-0.38f, 0.38f)).normalized;
            planarForce = FindClearCollapseDirection(planarForce);
            float side = Mathf.Sign(Vector3.Dot(transform.right, planarForce));
            if (Mathf.Approximately(side, 0f)) side = 1f;

            Vector3 startPosition = transform.position;
            Quaternion startRotation = transform.rotation;
            Quaternion hipsRest = hips != null ? hips.localRotation : Quaternion.identity;
            Quaternion spineRest = spine != null ? spine.localRotation : Quaternion.identity;
            Quaternion leftKneeRest = leftKnee != null ? leftKnee.localRotation : Quaternion.identity;
            Quaternion rightKneeRest = rightKnee != null ? rightKnee.localRotation : Quaternion.identity;
            Quaternion leftShoulderRest = leftShoulder != null ? leftShoulder.localRotation : Quaternion.identity;
            Quaternion rightShoulderRest = rightShoulder != null ? rightShoulder.localRotation : Quaternion.identity;
            Quaternion headCollapseRest = head != null ? head.localRotation : Quaternion.identity;

            float elapsed = 0f;
            while (elapsed < 0.24f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 0.24f);
                // A brief knee buckle sells the hit without pulling the character root below
                // the road before the fall even begins.
                transform.position = Vector3.Lerp(startPosition, startPosition + Vector3.down * 0.055f, t);
                if (hips != null) hips.localRotation = Quaternion.Slerp(hipsRest,
                    hipsRest * Quaternion.Euler(8f, 0f, side * 7f), t);
                if (spine != null) spine.localRotation = Quaternion.Slerp(spineRest,
                    spineRest * Quaternion.Euler(-14f, side * 8f, side * -12f), t);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKneeRest,
                    leftKneeRest * Quaternion.Euler(35f, 0f, -5f), t);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKneeRest,
                    rightKneeRest * Quaternion.Euler(48f, 0f, 6f), t);
                yield return null;
            }

            Vector3 fallStart = transform.position;
            // The guard root is at the character's centre/pelvis, not at the soles.  The old
            // fall treated it like a foot-level pivot, so the final pose was left nearly a metre
            // above the street.  Find the real surface below the guard and lower the pelvis to a
            // body-width above it while the character rotates into the collapse.
            float groundHeight = startPosition.y - standingControllerHeight * 0.5f;
            if (TryFindGroundBelow(startPosition, out RaycastHit groundHit))
            {
                groundHeight = groundHit.point.y;
            }

            Vector3 localHipPivot = Vector3.zero;
            Vector3 hipStart = fallStart;
            Vector3 hipEnd = startPosition + planarForce * 0.31f +
                             transform.right * side * Random.Range(0.04f, 0.14f);
            hipEnd.y = groundHeight + 0.25f;
            float forwardAlignment = Vector3.Dot(transform.forward, planarForce);
            float pitch = forwardAlignment >= 0f ? 81f : -82f;
            float roll = side * Random.Range(18f, 27f);
            Quaternion settleRotation = startRotation * Quaternion.Euler(pitch, side * 8f, roll);
            Vector3 settlePosition = hipEnd - settleRotation * localHipPivot;
            elapsed = 0f;
            bool impactPlayed = false;
            while (elapsed < 0.78f)
            {
                elapsed += Time.deltaTime;
                float linearT = Mathf.Clamp01(elapsed / 0.78f);
                float t = Mathf.SmoothStep(0f, 1f, linearT);
                float impactArc = Mathf.Sin(linearT * Mathf.PI) * 0.115f * (1f - linearT * 0.58f);
                float rotationT = Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(0.05f, 0.92f, linearT));
                Quaternion currentRotation = Quaternion.Slerp(startRotation, settleRotation, rotationT);
                Vector3 currentHip = Vector3.Lerp(hipStart, hipEnd, t) + Vector3.up * impactArc;
                transform.SetPositionAndRotation(currentHip - currentRotation * localHipPivot,
                    currentRotation);
                if (!impactPlayed && linearT >= 0.76f)
                {
                    impactPlayed = true;
                    AudioSource.PlayClipAtPoint(ProceduralCombatAudio.BodyImpact,
                        currentHip, 0.48f);
                }
                if (hips != null) hips.localRotation = Quaternion.Slerp(hips.localRotation,
                    hipsRest * Quaternion.Euler(6f, side * 4f, side * 9f), t);
                if (spine != null) spine.localRotation = Quaternion.Slerp(spine.localRotation,
                    spineRest * Quaternion.Euler(-9f, side * 7f, side * -13f), t);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation,
                    leftKneeRest * Quaternion.Euler(side > 0f ? 34f : 64f, 0f, -7f), t);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation,
                    rightKneeRest * Quaternion.Euler(side > 0f ? 67f : 31f, 0f, 8f), t);
                if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Slerp(leftShoulderRest,
                    leftShoulderRest * Quaternion.Euler(42f, -13f, -48f), Mathf.Clamp01(t * 1.35f));
                if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Slerp(rightShoulderRest,
                    rightShoulderRest * Quaternion.Euler(-29f, 16f, 52f), Mathf.Clamp01(t * 1.35f));
                if (head != null) head.localRotation = Quaternion.Slerp(headCollapseRest,
                    headCollapseRest * Quaternion.Euler(17f, side * 8f, side * -12f),
                    Mathf.Clamp01(t * 1.2f));
                yield return null;
            }

            transform.SetPositionAndRotation(settlePosition, settleRotation);
            settlePosition = SnapVisibleBodyToGround(settlePosition);
            transform.position = settlePosition;

            // Let the body finish under its own apparent weight instead of freezing on the
            // exact contact frame.  The short secondary settle folds the limbs at different
            // rates and adds a little shoulder/hip twist, which reads far less like a rigid
            // mannequin while keeping the deterministic, collider-free death system cheap.
            Vector3 finalPosition = settlePosition + planarForce * 0.028f + Vector3.down * 0.022f;
            Quaternion finalRotation = settleRotation * Quaternion.Euler(2f, side * 3f, side * 5f);
            Quaternion hipsContact = hips != null ? hips.localRotation : Quaternion.identity;
            Quaternion spineContact = spine != null ? spine.localRotation : Quaternion.identity;
            Quaternion leftKneeContact = leftKnee != null ? leftKnee.localRotation : Quaternion.identity;
            Quaternion rightKneeContact = rightKnee != null ? rightKnee.localRotation : Quaternion.identity;
            Quaternion leftShoulderContact = leftShoulder != null
                ? leftShoulder.localRotation : Quaternion.identity;
            Quaternion rightShoulderContact = rightShoulder != null
                ? rightShoulder.localRotation : Quaternion.identity;
            Quaternion headContact = head != null ? head.localRotation : Quaternion.identity;
            elapsed = 0f;
            while (elapsed < 0.34f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.34f));
                transform.SetPositionAndRotation(Vector3.Lerp(settlePosition, finalPosition, t),
                    Quaternion.Slerp(settleRotation, finalRotation, t));
                if (hips != null) hips.localRotation = Quaternion.Slerp(hipsContact,
                    hipsRest * Quaternion.Euler(13f, side * 9f, side * 14f), t);
                if (spine != null) spine.localRotation = Quaternion.Slerp(spineContact,
                    spineRest * Quaternion.Euler(-17f, side * 13f, side * -20f), t);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKneeContact,
                    leftKneeRest * Quaternion.Euler(side > 0f ? 43f : 73f, 0f, -9f), t);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKneeContact,
                    rightKneeRest * Quaternion.Euler(side > 0f ? 76f : 39f, 0f, 10f), t);
                if (leftShoulder != null) leftShoulder.localRotation = Quaternion.Slerp(leftShoulderContact,
                    leftShoulderRest * Quaternion.Euler(54f, -18f, -61f), t);
                if (rightShoulder != null) rightShoulder.localRotation = Quaternion.Slerp(rightShoulderContact,
                    rightShoulderRest * Quaternion.Euler(-37f, 22f, 64f), t);
                if (head != null) head.localRotation = Quaternion.Slerp(headContact,
                    headCollapseRest * Quaternion.Euler(24f, side * 16f, side * -18f), t);
                yield return null;
            }

            transform.SetPositionAndRotation(finalPosition, finalRotation);
            transform.position = SnapVisibleBodyToGround(finalPosition);
        }

        private Vector3 SnapVisibleBodyToGround(Vector3 candidatePosition)
        {
            transform.position = candidatePosition;
            if (!TryFindGroundBelow(candidatePosition, out RaycastHit groundHit))
            {
                return candidatePosition;
            }

            Renderer[] bodyRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>()
                : GetComponentsInChildren<Renderer>();
            float lowestVisiblePoint = float.PositiveInfinity;
            foreach (Renderer bodyRenderer in bodyRenderers)
            {
                if (bodyRenderer.enabled && bodyRenderer.gameObject.activeInHierarchy)
                {
                    lowestVisiblePoint = Mathf.Min(lowestVisiblePoint, bodyRenderer.bounds.min.y);
                }
            }

            if (float.IsPositiveInfinity(lowestVisiblePoint))
            {
                return candidatePosition;
            }

            const float clothClearance = 0.012f;
            float verticalCorrection = groundHit.point.y + clothClearance - lowestVisiblePoint;
            candidatePosition.y += Mathf.Clamp(verticalCorrection, -0.55f, 0.55f);
            return candidatePosition;
        }

        private bool TryFindGroundBelow(Vector3 position, out RaycastHit groundHit)
        {
            RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * 1.65f,
                Vector3.down, 4.5f, ~0, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.PositiveInfinity;
            groundHit = default;
            bool found = false;
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<EnemyGuard>() != null ||
                    hit.rigidbody != null && !hit.rigidbody.isKinematic ||
                    hit.normal.y < 0.35f || hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                groundHit = hit;
                found = true;
            }

            return found;
        }

        private Vector3 FindClearCollapseDirection(Vector3 preferredDirection)
        {
            Vector3 preferred = Vector3.ProjectOnPlane(preferredDirection, Vector3.up).normalized;
            if (preferred.sqrMagnitude < 0.01f) preferred = -transform.forward;
            float[] angles = { 0f, 38f, -38f, 76f, -76f, 118f, -118f, 180f };
            Vector3 origin = transform.position + Vector3.up * 0.72f;
            foreach (float angle in angles)
            {
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * preferred;
                if (!Physics.SphereCast(origin, 0.27f, direction, out RaycastHit hit, 0.78f,
                        ~0, QueryTriggerInteraction.Ignore) ||
                    hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    return direction.normalized;
                }
            }
            return preferred;
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name || root.name.EndsWith(name)) return root;
            foreach (Transform child in root)
            {
                Transform match = FindNamed(child, name);
                if (match != null) return match;
            }
            return null;
        }
    }
}
