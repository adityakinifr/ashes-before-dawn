using UnityEngine;

namespace WWIIFPS
{
    public sealed class LuciaGuide : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private float walkingSpeed = 1.55f;
        [SerializeField] private float maximumLeadDistance = 9.5f;

        private readonly Vector3[] route =
        {
            new Vector3(3.2f, 1f, -10f),
            new Vector3(2.7f, 1f, -4.5f),
            new Vector3(1.8f, 1f, 1.2f),
            new Vector3(2.4f, 1f, 6.1f)
        };

        private Transform hips;
        private Transform spine;
        private Transform head;
        private Transform leftUpperLeg;
        private Transform rightUpperLeg;
        private Transform leftKnee;
        private Transform rightKnee;
        private Vector3 hipsRestPosition;
        private Quaternion spineRest;
        private Quaternion headRest;
        private Quaternion leftUpperLegRest;
        private Quaternion rightUpperLegRest;
        private Quaternion leftKneeRest;
        private Quaternion rightKneeRest;
        private int routeIndex = 1;
        private float gaitPhase;

        public void Configure(Transform playerTransform)
        {
            player = playerTransform;
        }

        private void Awake()
        {
            hips = FindNamed(transform, "Rig_Hips");
            spine = FindNamed(transform, "Rig_Spine");
            head = FindNamed(transform, "Rig_Head");
            leftUpperLeg = FindNamed(transform, "Rig_LeftUpperLeg");
            rightUpperLeg = FindNamed(transform, "Rig_RightUpperLeg");
            leftKnee = FindNamed(transform, "Rig_LeftKnee");
            rightKnee = FindNamed(transform, "Rig_RightKnee");
            if (hips != null) hipsRestPosition = hips.localPosition;
            if (spine != null) spineRest = spine.localRotation;
            if (head != null) headRest = head.localRotation;
            if (leftUpperLeg != null) leftUpperLegRest = leftUpperLeg.localRotation;
            if (rightUpperLeg != null) rightUpperLegRest = rightUpperLeg.localRotation;
            if (leftKnee != null) leftKneeRest = leftKnee.localRotation;
            if (rightKnee != null) rightKneeRest = rightKnee.localRotation;
            gaitPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            bool canLead = player != null && routeIndex < route.Length &&
                           Vector3.Distance(player.position, transform.position) <= maximumLeadDistance;
            bool moving = false;
            if (canLead)
            {
                Vector3 offset = route[routeIndex] - transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= 0.12f)
                {
                    routeIndex++;
                }
                else
                {
                    Vector3 direction = offset.normalized;
                    transform.position += direction * walkingSpeed * Time.deltaTime;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(direction), 180f * Time.deltaTime);
                    moving = true;
                }
            }

            if (!moving && routeIndex >= route.Length && player != null)
            {
                Vector3 watchDirection = Vector3.ProjectOnPlane(player.position - transform.position,
                    Vector3.up).normalized;
                if (watchDirection.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(watchDirection), 45f * Time.deltaTime);
                }
            }

            Animate(moving, routeIndex >= route.Length);
        }

        private void Animate(bool moving, bool crouching)
        {
            float blend = 1f - Mathf.Exp(-9f * Time.deltaTime);
            if (moving) gaitPhase += Time.deltaTime * 9.4f;
            float gait = moving ? Mathf.Sin(gaitPhase) : 0f;
            float breath = Mathf.Sin(Time.time * 1.45f + gaitPhase * 0.1f);

            if (hips != null)
            {
                Vector3 target = hipsRestPosition;
                target.y -= crouching ? 0.17f : moving ? 0.018f + Mathf.Abs(gait) * 0.014f : 0f;
                target.x += moving ? gait * 0.009f : breath * 0.002f;
                hips.localPosition = Vector3.Lerp(hips.localPosition, target, blend);
            }
            if (spine != null)
            {
                Quaternion target = spineRest * Quaternion.Euler(crouching ? -6f : moving ? 2.5f : breath * 0.4f,
                    moving ? gait * 1.2f : 0f, moving ? gait * 1.5f : breath * 0.25f);
                spine.localRotation = Quaternion.Slerp(spine.localRotation, target, blend * 0.72f);
            }
            if (head != null)
            {
                Quaternion target = headRest * Quaternion.Euler(breath * 0.15f,
                    moving ? -gait * 0.7f : Mathf.Sin(Time.time * 0.38f) * 1.2f, 0f);
                head.localRotation = Quaternion.Slerp(head.localRotation, target, blend * 0.55f);
            }

            float crouchThigh = crouching ? -25f : 0f;
            float crouchKnee = crouching ? 46f : 0f;
            float stride = gait * 18f;
            float leftLift = moving ? Mathf.Max(0f, -gait) * 22f : 0f;
            float rightLift = moving ? Mathf.Max(0f, gait) * 22f : 0f;
            if (leftUpperLeg != null)
                leftUpperLeg.localRotation = Quaternion.Slerp(leftUpperLeg.localRotation,
                    leftUpperLegRest * Quaternion.Euler(crouchThigh + stride, 0f, 0f), blend);
            if (rightUpperLeg != null)
                rightUpperLeg.localRotation = Quaternion.Slerp(rightUpperLeg.localRotation,
                    rightUpperLegRest * Quaternion.Euler(crouchThigh - stride, 0f, 0f), blend);
            if (leftKnee != null)
                leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation,
                    leftKneeRest * Quaternion.Euler(crouchKnee + leftLift, 0f, 0f), blend);
            if (rightKnee != null)
                rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation,
                    rightKneeRest * Quaternion.Euler(crouchKnee + rightLift, 0f, 0f), blend);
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
