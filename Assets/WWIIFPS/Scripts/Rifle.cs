using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WWIIFPS
{
    public sealed class Rifle : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Light muzzleFlash;
        [SerializeField] private ParticleSystem muzzleBlast;
        [SerializeField] private LineRenderer bulletTrail;
        [SerializeField] private GameObject rifleModel;
        [SerializeField] private GameObject piatModel;
        [SerializeField] private int magazineSize = 10;
        [SerializeField] private float damage = 50f;
        [SerializeField] private float range = 120f;
        [SerializeField] private float secondsBetweenShots = 0.82f;
        [SerializeField] private float reloadDuration = 2.25f;

        private int ammunition;
        private float nextShotTime;
        private bool isReloading;
        private bool hasPiat;
        private bool piatEquipped;
        private int piatAmmunition;
        private AudioSource weaponAudio;

        public int Ammunition => piatEquipped ? piatAmmunition : ammunition;
        public int MagazineSize => piatEquipped ? 2 : magazineSize;
        public bool IsReloading => isReloading;
        public bool HasPiat => hasPiat;
        public bool PiatEquipped => piatEquipped;
        public string WeaponName => piatEquipped ? "PIAT" : "LEE-ENFIELD";
        public float LastHitConfirmationTime { get; private set; } = -100f;
        public bool LastHitWasKill { get; private set; }

        public void RegisterHitConfirmation(bool killed)
        {
            LastHitConfirmationTime = Time.time;
            LastHitWasKill = killed;
        }

        public void Configure(Camera camera, Transform muzzlePoint, Light flash, ParticleSystem blast,
            LineRenderer trail)
        {
            playerCamera = camera;
            muzzle = muzzlePoint;
            muzzleFlash = flash;
            muzzleBlast = blast;
            bulletTrail = trail;
        }

        public void ConfigureWeaponModels(GameObject primaryWeaponModel, GameObject antiTankWeaponModel)
        {
            rifleModel = primaryWeaponModel;
            piatModel = antiTankWeaponModel;
            UpdateWeaponModels();
        }

        public void GivePiat(int ammunitionCount)
        {
            hasPiat = true;
            piatAmmunition = Mathf.Max(1, ammunitionCount);
            SelectWeapon(true);
        }

        private void Awake()
        {
            weaponAudio = gameObject.AddComponent<AudioSource>();
            weaponAudio.playOnAwake = false;
            weaponAudio.spatialBlend = 0f;
            weaponAudio.volume = 0.72f;
            ammunition = magazineSize;
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (bulletTrail != null)
            {
                bulletTrail.positionCount = 0;
            }

            muzzleBlast?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            UpdateWeaponModels();
        }

        private void Update()
        {
            if (Keyboard.current == null || Mouse.current == null)
            {
                return;
            }

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                SelectWeapon(false);
            }

            if (hasPiat && Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                SelectWeapon(true);
            }

            if (!piatEquipped && Keyboard.current.rKey.wasPressedThisFrame &&
                ammunition < magazineSize && !isReloading)
            {
                StartCoroutine(Reload());
            }

            if (Cursor.lockState == CursorLockMode.Locked &&
                Mouse.current.leftButton.wasPressedThisFrame &&
                Time.time >= nextShotTime &&
                !isReloading)
            {
                if (piatEquipped && piatAmmunition > 0)
                {
                    FirePiat();
                }
                else if (!piatEquipped && ammunition > 0)
                {
                    FireRifle();
                }
                else if (!piatEquipped)
                {
                    StartCoroutine(Reload());
                }
            }
        }

        private void FireRifle()
        {
            if (weaponAudio != null) weaponAudio.pitch = Random.Range(0.975f, 1.035f);
            weaponAudio?.PlayOneShot(ProceduralCombatAudio.RifleShot, 0.72f);
            ammunition--;
            nextShotTime = Time.time + secondsBetweenShots;

            Vector3 origin = playerCamera.transform.position;
            Vector3 direction = playerCamera.transform.forward;
            Vector3 endPoint = origin + direction * range;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                ImpactEffects.Spawn(hit);
                TargetDummy target = hit.collider.GetComponentInParent<TargetDummy>();
                if (target != null)
                {
                    target.TakeDamage(damage);
                }

                EnemyGuard guard = hit.collider.GetComponentInParent<EnemyGuard>();
                if (guard != null)
                {
                    guard.TakeDamage(damage, direction, hit.point);
                    RegisterHitConfirmation(guard.IsDead);
                }
            }

            StartCoroutine(ShowShot(endPoint, 0.040f, 0.011f, false));
        }

        private void FirePiat()
        {
            if (weaponAudio != null) weaponAudio.pitch = Random.Range(0.97f, 1.025f);
            weaponAudio?.PlayOneShot(ProceduralCombatAudio.PiatShot, 0.82f);
            piatAmmunition--;
            nextShotTime = Time.time + 2.6f;

            Vector3 origin = playerCamera.transform.position;
            Vector3 direction = playerCamera.transform.forward;
            Vector3 launchPosition = muzzle != null ? muzzle.position : origin + direction * 0.55f;
            PiatProjectile.Launch(launchPosition, direction);
            StartCoroutine(ShowShot(origin + direction * 12f, 0.09f, 0.028f, true));
        }

        private IEnumerator ShowShot(Vector3 endPoint, float duration, float trailWidth, bool heavyRecoil)
        {
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = true;
            }

            muzzleBlast?.Play();
            if (muzzle != null)
            {
                Vector3 dischargeDirection = (endPoint - muzzle.position).normalized;
                if (heavyRecoil)
                    ImpactEffects.SpawnPiatDischarge(muzzle.position, dischargeDirection);
                else
                    ImpactEffects.SpawnRifleDischarge(muzzle.position, dischargeDirection);
            }
            playerCamera?.GetComponentInParent<FpsPlayerController>()?.AddViewKick(
                heavyRecoil ? 3.6f : 1.12f,
                Random.Range(heavyRecoil ? -0.82f : -0.28f, heavyRecoil ? 0.82f : 0.28f));

            bool showTrail = bulletTrail != null && muzzle != null && !heavyRecoil && Random.value < 0.12f;
            if (showTrail)
            {
                bulletTrail.startWidth = trailWidth;
                bulletTrail.endWidth = trailWidth * 0.18f;
                bulletTrail.positionCount = 2;
                bulletTrail.SetPosition(0, muzzle.position);
                bulletTrail.SetPosition(1, Vector3.Lerp(muzzle.position, endPoint, 0.18f));
            }

            Vector3 restPosition = transform.localPosition;
            Quaternion restRotation = transform.localRotation;
            transform.localPosition = restPosition + Vector3.back * (heavyRecoil ? 0.17f : 0.068f) +
                Vector3.down * (heavyRecoil ? 0.042f : 0.016f);
            transform.localRotation = restRotation * Quaternion.Euler(heavyRecoil ? -7.8f : -3.1f,
                heavyRecoil ? 1.8f : Random.Range(-0.7f, 0.7f), 0f);

            yield return new WaitForSeconds(duration);

            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = false;
            }

            if (bulletTrail != null)
            {
                bulletTrail.positionCount = 0;
            }

            float recoveryDuration = heavyRecoil ? 0.26f : 0.12f;
            float elapsed = 0f;
            Vector3 recoilPosition = transform.localPosition;
            Quaternion recoilRotation = transform.localRotation;
            while (elapsed < recoveryDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / recoveryDuration);
                transform.localPosition = Vector3.Lerp(recoilPosition, restPosition, t);
                transform.localRotation = Quaternion.Slerp(recoilRotation, restRotation, t);
                yield return null;
            }

            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            if (!heavyRecoil)
            {
                // The No.4 is bolt-action.  Give the report room to breathe, then visibly and
                // audibly work the bolt before the next shot can be fired.
                yield return new WaitForSeconds(0.10f);
                if (weaponAudio != null) weaponAudio.pitch = Random.Range(0.985f, 1.025f);
                weaponAudio?.PlayOneShot(ProceduralCombatAudio.BoltAction, 0.64f);
                Vector3 casingPosition = muzzle != null
                    ? muzzle.position - transform.forward * 0.54f + transform.right * 0.06f
                    : transform.position + transform.right * 0.10f;
                EjectedCasing.Spawn(casingPosition, transform.right, transform.forward);
                Vector3 boltPosition = restPosition + new Vector3(0.022f, -0.012f, -0.035f);
                Quaternion boltRotation = restRotation * Quaternion.Euler(2.8f, 3.5f, -4.8f);
                elapsed = 0f;
                const float boltOutDuration = 0.13f;
                while (elapsed < boltOutDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / boltOutDuration);
                    transform.localPosition = Vector3.Lerp(restPosition, boltPosition, t);
                    transform.localRotation = Quaternion.Slerp(restRotation, boltRotation, t);
                    yield return null;
                }
                elapsed = 0f;
                const float boltHomeDuration = 0.15f;
                while (elapsed < boltHomeDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / boltHomeDuration);
                    transform.localPosition = Vector3.Lerp(boltPosition, restPosition, t);
                    transform.localRotation = Quaternion.Slerp(boltRotation, restRotation, t);
                    yield return null;
                }
                transform.localPosition = restPosition;
                transform.localRotation = restRotation;
            }
        }

        private IEnumerator Reload()
        {
            isReloading = true;
            Vector3 restPosition = transform.localPosition;
            Quaternion restRotation = transform.localRotation;
            Vector3 inspectionPosition = restPosition + new Vector3(-0.055f, -0.12f, -0.10f);
            Quaternion inspectionRotation = restRotation * Quaternion.Euler(11f, -9f, 8f);
            float elapsed = 0f;
            const float lowerDuration = 0.24f;
            while (elapsed < lowerDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / lowerDuration);
                transform.localPosition = Vector3.Lerp(restPosition, inspectionPosition, t);
                transform.localRotation = Quaternion.Slerp(restRotation, inspectionRotation, t);
                yield return null;
            }

            weaponAudio?.PlayOneShot(ProceduralCombatAudio.BoltAction, 0.78f);
            yield return new WaitForSeconds(Mathf.Max(0.2f, reloadDuration - 0.54f));

            elapsed = 0f;
            const float returnDuration = 0.30f;
            while (elapsed < returnDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / returnDuration);
                transform.localPosition = Vector3.Lerp(inspectionPosition, restPosition, t);
                transform.localRotation = Quaternion.Slerp(inspectionRotation, restRotation, t);
                yield return null;
            }
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            ammunition = magazineSize;
            isReloading = false;
        }

        private void SelectWeapon(bool usePiat)
        {
            piatEquipped = usePiat && hasPiat;
            isReloading = false;
            UpdateWeaponModels();
        }

        private void UpdateWeaponModels()
        {
            if (rifleModel != null)
            {
                rifleModel.SetActive(!piatEquipped);
            }

            if (piatModel != null)
            {
                piatModel.SetActive(piatEquipped && hasPiat);
            }
        }
    }
}
