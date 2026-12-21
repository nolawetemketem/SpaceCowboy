using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceCowboy
{
    /// <summary>Third-person camera behind the craft.</summary>

    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        public FighterMovement target;

        [Header("Where it sits")]
        [Tooltip("How far from the craft (the old camera's radius).")]
        public float distance = 25f;
        [Tooltip("Angle down from straight overhead (the old camera's phi).")]
        [Range(10f, 90f)] public float pitch = 70f;
        [Tooltip("How far ahead of the craft it looks, so you can see where you're going.")]
        public float lookAhead = 12f;
        public float lookHeight = 2f;

        [Header("Lag")]
        [Tooltip("How quickly the position catches up (1/s).")]
        public float followSpeed = 5f;
        [Tooltip("How quickly it turns to match the ship's orientation (1/s).")]
        public float turnSpeed = 6f;

        [Header("Keeping clear")]
        [Tooltip("The camera always stays at least this far above the ground.")]
        public float groundClearance = 3f;
        [Tooltip("How far it keeps from walls and anything else solid between it and the ship.")]
        public float wallClearance = 1.5f;

        [Header("Respawn")]
        [Tooltip("Seconds the camera takes to glide from where it was to behind the respawned ship.")]
        public float glideSeconds = 1.2f;

        Vector3 position;
        Vector3 look;
        Quaternion orientation = Quaternion.identity;
        Vector3 cameraUp = Vector3.up;
        static readonly RaycastHit[] wallHits = new RaycastHit[16];
        Vector3 glideFrom;
        Quaternion glideFromTurn;
        float glided = -1f; // seconds into a glide; below 0 when not gliding

        /// <summary>The camera following this craft, if any.</summary>
        public static FollowCamera Of(FighterMovement craft)
        {
            foreach (var follow in FindObjectsByType<FollowCamera>(FindObjectsSortMode.None))
                if (follow.target == craft) return follow;
            return null;
        }

        /// <summary>Cut straight to the spot behind the craft (after a reset).</summary>
        public void Snap()
        {
            glided = -1f;
            orientation = target.transform.rotation;
            Desired(out position, out look);
            Apply(position, look);
        }

        /// <summary>Glide from where the camera is now to behind the craft (after a respawn), instead of cutting.</summary>
        public void Glide()
        {
            glideFrom = transform.position;
            glideFromTurn = transform.rotation;
            glided = 0f;
            orientation = target.transform.rotation;
            Desired(out position, out look);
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
            if (glided < 0f) return;
            float k = Mathf.SmoothStep(0f, 1f, (glided += dt) / Mathf.Max(glideSeconds, 0.01f));
            if (k >= 1f) glided = -1f;
            else transform.SetPositionAndRotation(AboveGround(Vector3.Lerp(glideFrom, transform.position, k)), Quaternion.Slerp(glideFromTurn, transform.rotation, k));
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

        /// <summary>Pulls the camera in front of anything solid between it and the ship.</summary>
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

        /// <summary>Lift a camera spot out of the ground if a climb has swung it underground.</summary>
        Vector3 AboveGround(Vector3 at)
        {
            float floor = ArenaMap.GroundBelow(at).y;
            at.y = Mathf.Max(at.y, floor + groundClearance);
            return at;
        }
    }
}
