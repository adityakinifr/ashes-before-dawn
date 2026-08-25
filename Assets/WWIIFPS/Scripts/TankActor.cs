using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WWIIFPS
{
    public sealed class TankActor : MonoBehaviour
    {
        [SerializeField] private Transform turret;
        [SerializeField] private Transform gunBarrel;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Light muzzleFlash;
        [SerializeField] private ParticleSystem muzzleBlast;
        [SerializeField] private LineRenderer tracer;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private ParticleSystem explosion;
        [SerializeField] private float driveSpeed = 4.2f;
        [SerializeField] private float turretTraverseSpeed = 32f;
        [SerializeField] private bool useGermanPowertrain;

        private Transform aimTarget;
        private Vector3 barrelRestPosition;
        private AudioSource cannonAudio;
        private AudioSource engineAudio;
        private AudioSource trackAudio;
        private Transform[] runningGear;
        private Quaternion turretAimCorrection = Quaternion.identity;
        private bool destroyed;

        public Transform AimPoint => turret != null ? turret : transform;

        public void Configure(Transform turretTransform, Transform barrelTransform, Transform muzzleTransform,
            Light flash, ParticleSystem blast, LineRenderer shotTracer, ParticleSystem smokeSystem,
            ParticleSystem explosionSystem, bool germanPowertrain = false)
        {
            turret = turretTransform;
            gunBarrel = barrelTransform;
            muzzle = muzzleTransform;
            muzzleFlash = flash;
            muzzleBlast = blast;
            tracer = shotTracer;
            smoke = smokeSystem;
            explosion = explosionSystem;
            useGermanPowertrain = germanPowertrain;
            if (gunBarrel != null) barrelRestPosition = gunBarrel.localPosition;
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            if (tracer != null) tracer.positionCount = 0;
            muzzleBlast?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void EnsureAudio()
        {
            if (cannonAudio != null)
            {
                return;
            }

            cannonAudio = gameObject.AddComponent<AudioSource>();
            cannonAudio.playOnAwake = false;
            cannonAudio.spatialBlend = 1f;
            cannonAudio.minDistance = 7f;
            cannonAudio.maxDistance = 180f;
            cannonAudio.volume = 0.90f;
            engineAudio = gameObject.AddComponent<AudioSource>();
            engineAudio.clip = useGermanPowertrain
                ? ProceduralCombatAudio.PanzerEngine
                : ProceduralCombatAudio.TankEngine;
            engineAudio.loop = true;
            engineAudio.playOnAwake = false;
            engineAudio.spatialBlend = 1f;
            engineAudio.minDistance = 4f;
            engineAudio.maxDistance = 80f;
            engineAudio.volume = 0.34f;
            trackAudio = gameObject.AddComponent<AudioSource>();
            trackAudio.clip = ProceduralCombatAudio.TankTrackClatter;
            trackAudio.loop = true;
            trackAudio.playOnAwake = false;
            trackAudio.spatialBlend = 1f;
            trackAudio.minDistance = 3f;
            trackAudio.maxDistance = 64f;
            trackAudio.volume = 0f;
        }

        private void Awake()
        {
            if (gunBarrel != null)
            {
                barrelRestPosition = gunBarrel.localPosition;
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (tracer != null)
            {
                tracer.positionCount = 0;
            }

            smoke?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            explosion?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ImpactEffects.UpgradeVehicleSmoke(smoke);
            InitializeTurretAimCorrection();
            EnsureAudio();
            List<Transform> wheels = new List<Transform>();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                string childName = child.name;
                bool roadOrReturnWheel = childName.StartsWith("Wheel_") &&
                    !childName.Contains("StaticCombined") && !childName.Contains("Spare");
                bool endWheelPivot = childName.Contains("Sprocket") || childName.Contains("Idler");
                if ((roadOrReturnWheel || endWheelPivot) && !childName.Contains("Bolt"))
                {
                    wheels.Add(child);
                }
            }
            runningGear = wheels.ToArray();
        }

        private void Update()
        {
            if (destroyed || turret == null || aimTarget == null)
            {
                return;
            }

            Vector3 worldDirection = Vector3.ProjectOnPlane(aimTarget.position - turret.position, transform.up);
            if (worldDirection.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector3 currentMuzzleDirection = Vector3.ProjectOnPlane(
                muzzle.position - gunBarrel.position, transform.up).normalized;
            if (currentMuzzleDirection.sqrMagnitude < 0.01f)
            {
                return;
            }

            float traverseDelta = Vector3.SignedAngle(currentMuzzleDirection, worldDirection, transform.up);
            float traverseStep = Mathf.Clamp(traverseDelta,
                -turretTraverseSpeed * Time.deltaTime, turretTraverseSpeed * Time.deltaTime);
            turret.Rotate(transform.up, traverseStep, Space.World);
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
            if (visualForward.sqrMagnitude < 0.01f)
            {
                turretAimCorrection = Quaternion.identity;
                return;
            }

            turretAimCorrection = Quaternion.Inverse(
                Quaternion.LookRotation(visualForward, transform.up)) * turret.rotation;
        }

        public void SetAimTarget(Transform target)
        {
            aimTarget = target;
        }

        public IEnumerator DriveTo(Vector3 destination)
        {
            SetPlayerEngineActive(true);
            while (!destroyed && Vector3.Distance(transform.position, destination) > 0.12f)
            {
                Vector3 flatOffset = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
                if (flatOffset.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(flatOffset), 36f * Time.deltaTime);
                }

                Vector3 previousPosition = transform.position;
                transform.position = Vector3.MoveTowards(transform.position, destination,
                    driveSpeed * Time.deltaTime);
                AnimateRunningGear(Vector3.Distance(previousPosition, transform.position));
                yield return null;
            }
            SetPlayerEngineActive(false);
        }

        public void SetPlayerEngineActive(bool active)
        {
            if (engineAudio == null)
            {
                return;
            }

            if (active && !engineAudio.isPlaying) engineAudio.Play();
            else if (!active && engineAudio.isPlaying) engineAudio.Stop();
            if (active && trackAudio != null && !trackAudio.isPlaying) trackAudio.Play();
            else if (!active && trackAudio != null && trackAudio.isPlaying) trackAudio.Stop();
        }

        public void SetPlayerEngineLoad(float normalizedLoad)
        {
            if (engineAudio == null)
            {
                return;
            }

            if (!engineAudio.isPlaying) engineAudio.Play();
            float load = Mathf.Clamp01(normalizedLoad);
            engineAudio.pitch = Mathf.Lerp(0.76f, 1.16f, load);
            engineAudio.volume = Mathf.Lerp(0.27f, 0.40f, load);
            if (trackAudio != null)
            {
                if (!trackAudio.isPlaying) trackAudio.Play();
                trackAudio.pitch = Mathf.Lerp(0.82f, 1.22f, load);
                trackAudio.volume = Mathf.Lerp(0f, 0.17f, Mathf.InverseLerp(0.08f, 0.82f, load));
            }
        }

        public void AnimateRunningGear(float signedDistance)
        {
            if (runningGear == null || Mathf.Abs(signedDistance) < 0.0001f)
            {
                return;
            }

            float angle = signedDistance / 0.34f * Mathf.Rad2Deg;
            foreach (Transform wheel in runningGear)
            {
                if (wheel != null) wheel.Rotate(angle, 0f, 0f, Space.Self);
            }
            if (engineAudio != null)
            {
                engineAudio.pitch = Mathf.Lerp(0.86f, 1.18f, Mathf.Clamp01(Mathf.Abs(signedDistance) * 18f));
            }
            if (trackAudio != null)
            {
                if (!trackAudio.isPlaying) trackAudio.Play();
                float trackLoad = Mathf.Clamp01(Mathf.Abs(signedDistance) * 32f);
                trackAudio.pitch = Mathf.Lerp(0.86f, 1.18f, trackLoad);
                trackAudio.volume = Mathf.Lerp(0.035f, 0.17f, trackLoad);
            }
        }

        public void AnimatePivot(float signedTurnDegrees)
        {
            if (runningGear == null || Mathf.Abs(signedTurnDegrees) < 0.0001f)
            {
                return;
            }

            float wheelAngle = signedTurnDegrees * 4.4f;
            foreach (Transform wheel in runningGear)
            {
                if (wheel == null) continue;
                string wheelName = wheel.name;
                bool leftSide = wheelName.Contains("_L_") || wheelName.Contains("_-1_") ||
                                wheelName.EndsWith("_-1");
                wheel.Rotate(leftSide ? wheelAngle : -wheelAngle, 0f, 0f, Space.Self);
            }
            if (engineAudio != null)
            {
                engineAudio.pitch = Mathf.Lerp(engineAudio.pitch, 1.05f, 0.18f);
            }
            if (trackAudio != null)
            {
                if (!trackAudio.isPlaying) trackAudio.Play();
                trackAudio.pitch = Mathf.Lerp(trackAudio.pitch, 0.96f, 0.22f);
                trackAudio.volume = Mathf.Lerp(trackAudio.volume, 0.14f, 0.22f);
            }
        }

        public void FireAt(Transform target)
        {
            if (!destroyed && target != null)
            {
                StartCoroutine(FireSequence(target));
            }
        }

        public void SetDamaged()
        {
            smoke?.Play();
        }

        public void DestroyVehicle()
        {
            if (destroyed)
            {
                return;
            }

            destroyed = true;
            SetPlayerEngineActive(false);
            smoke?.Play();
            explosion?.Play();
            ImpactEffects.SpawnVehicleExplosion(transform.position);
            if (turret != null)
            {
                turret.localRotation *= Quaternion.Euler(-8f, 18f, 4f);
            }

            foreach (Renderer vehicleRenderer in GetComponentsInChildren<Renderer>())
            {
                if (!(vehicleRenderer is ParticleSystemRenderer))
                {
                    vehicleRenderer.material.color *= 0.32f;
                }
            }
        }

        private IEnumerator FireSequence(Transform target)
        {
            cannonAudio?.PlayOneShot(ProceduralCombatAudio.CannonShot, 0.95f);
            Vector3 endPoint = target.position + Vector3.up * 1.25f;
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = true;
            }
            muzzleBlast?.Play();

            if (muzzle != null)
            {
                Vector3 shellDirection = (endPoint - muzzle.position).normalized;
                ImpactEffects.SpawnCannonDischarge(muzzle.position, shellDirection);
                TankShellProjectile.Launch(muzzle.position, shellDirection, transform, false);
            }

            if (gunBarrel != null)
            {
                gunBarrel.localPosition = barrelRestPosition - Vector3.forward * 0.16f;
            }

            yield return new WaitForSeconds(0.10f);

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (tracer != null)
            {
                tracer.positionCount = 0;
            }

            float recovery = 0f;
            while (gunBarrel != null && recovery < 0.28f)
            {
                recovery += Time.deltaTime;
                gunBarrel.localPosition = Vector3.Lerp(gunBarrel.localPosition, barrelRestPosition,
                    1f - Mathf.Exp(-13f * Time.deltaTime));
                yield return null;
            }
            if (gunBarrel != null) gunBarrel.localPosition = barrelRestPosition;
        }
    }
}
