using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceCowboy
{
    /// <summary>
    /// Third-person camera behind the craft. It keeps the Unity version's feel: it sits up and back
    /// (the old radius and phi) and lerps after the craft, so it lags a little and catches up. Like the
    /// web version it follows on its own, so you never have to steer it. It follows the ship's full 3D
    /// orientation, so it stays behind the ship through climbs and loops, with the same lag.
    /// It never goes through anything solid: a wall, pillar or building between the ship and the camera pulls
    /// the camera in front of it, and it's held above the ground.
    /// </summary>

    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        public HoverCraft target;

        [Header("Where it sits")]
        [Tooltip("How far from the craft (the old camera's radius).")]
        public float distance = 25f;
        [Tooltip("Angle down from straight overhead (the old camera's phi). 90 = level with the craft.")]
        [Range(10f, 90f)] public float pitch = 70f;
        [Tooltip("How far ahead of the craft it looks, so you can see where you're going.")]
        public float lookAhead = 12f;
        public float lookHeight = 2f;

        [Header("Lag")]
        [Tooltip("How quickly the position catches up (1/s). Lower = more lag. The old camera used 5.")]
        public float followSpeed = 5f;
        [Tooltip("How quickly it turns to match the ship's orientation (1/s).")]
        public float turnSpeed = 6f;

        [Header("Keeping clear")]
        [Tooltip("The camera always stays at least this far above the ground.")]
        public float groundClearance = 3f;
        [Tooltip("How far it keeps from walls and anything else solid between it and the ship.")]
        public float wallClearance = 1.5f;

        Vector3 position;
        Vector3 look;
        Quaternion orientation = Quaternion.identity;
        Vector3 cameraUp = Vector3.up;
        DesertTerrain ground;
        static readonly RaycastHit[] wallHits = new RaycastHit[16];

        /// <summary>Cut straight to the spot behind the craft (after a reset).</summary>
        public void Snap()
        {
            orientation = target.transform.rotation;
            Desired(out position, out look);
            Apply(position, look);
        }

        void LateUpdate()
        {
            if (!target) return;
            float dt = Time.deltaTime;

            // Frame-rate independent smoothing: the same lag at 60 Hz and 144 Hz.
            float swing = 1f - Mathf.Exp(-turnSpeed * dt);
            orientation = Quaternion.Slerp(orientation, target.transform.rotation, swing);
            Desired(out var wantPosition, out var wantLook);
            float follow = 1f - Mathf.Exp(-followSpeed * dt);
            position = Vector3.Lerp(position, wantPosition, follow);
            look = Vector3.Lerp(look, wantLook, follow);
            Apply(position, look);
        }

        void Desired(out Vector3 wantPosition, out Vector3 wantLook)
        {
            Vector3 craft = target.transform.position;
            Quaternion around = orientation;
            cameraUp = around * Vector3.up;

            Vector3 back = around * Vector3.back;
            float p = pitch * Mathf.Deg2Rad;
            wantPosition = craft + back * (distance * Mathf.Sin(p)) + cameraUp * (distance * Mathf.Cos(p));
            wantLook = craft + (around * Vector3.forward) * lookAhead + cameraUp * lookHeight;
        }

        void Apply(Vector3 at, Vector3 lookAt)
        {
            at = InFrontOfWalls(AboveGround(at));
            transform.position = at;
            transform.rotation = Quaternion.LookRotation(lookAt - at, cameraUp);
        }

        /// <summary>
        /// If something solid is between the ship and the camera spot (a wall, a pillar, a building, a cloud),
        /// bring the camera in to just in front of it. Ships and targets don't count.
        /// </summary>
        Vector3 InFrontOfWalls(Vector3 at)
        {
            Vector3 from = target.transform.position;
            Vector3 line = at - from;
            float length = line.magnitude;
            if (length < 0.01f) return at;
            Vector3 along = line / length;
            int count = Physics.SphereCastNonAlloc(from, wallClearance, along, wallHits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = length;
            for (int i = 0; i < count; i++)
            {
                var hit = wallHits[i];
                if (hit.distance <= 0f) continue; // started inside it (the ship's own collider)
                if (hit.collider.GetComponentInParent<Damageable>()) continue; // ships and targets
                nearest = Mathf.Min(nearest, hit.distance);
            }
            return from + along * nearest;
        }

        /// <summary>Lift a camera spot out of the ground if a climb has swung it underground. Works on any map.</summary>
        Vector3 AboveGround(Vector3 at)
        {
            // The desert can answer exactly without a ray; any other map's ground is found by looking straight down.
            if (!ground) ground = FindFirstObjectByType<DesertTerrain>();
            float floor;
            if (ground)
            {
                Vector3 local = ground.transform.InverseTransformPoint(at);
                floor = ground.transform.TransformPoint(new Vector3(local.x, ground.LocalHeightAt(local.x, local.z), local.z)).y;
            }
            else floor = ArenaMap.GroundBelow(at).y;
            at.y = Mathf.Max(at.y, floor + groundClearance);
            return at;
        }
    }
}
