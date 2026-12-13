using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>The play area inside a ring-shaped tube lying flat around this object (the sewer).</summary>
    public class PlayAreaTube : MonoBehaviour, IPlayArea
    {
        [Tooltip("From the ring's center to the middle of the tube.")]
        public float ringRadius = 800f;
        [Tooltip("From the tube's middle to its wall.")]
        public float tubeRadius = 150f;
        [Tooltip("How far inside the wall still counts as inside.")]
        public float margin = 12f;

        public bool Contains(Vector3 spot)
        {
            Vector3 local = transform.InverseTransformPoint(spot);
            float fromMiddle = new Vector2(new Vector2(local.x, local.z).magnitude - ringRadius, local.y).magnitude;
            return fromMiddle < tubeRadius - margin;
        }

        /// <summary>The nearest point on the tube's middle line.</summary>
        public Vector3 Inside(Vector3 spot)
        {
            Vector3 local = transform.InverseTransformPoint(spot);
            Vector3 flat = new(local.x, 0f, local.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.back;
            return transform.TransformPoint(flat.normalized * ringRadius);
        }

        /// <summary>The middle of the tube at this angle, in world space.</summary>
        public Vector3 MiddleAt(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return transform.TransformPoint(new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)) * ringRadius);
        }

        /// <summary>How far round the ring a spot is, 0 to 360 (the same angle MiddleAt takes).</summary>
        public float DegreesAt(Vector3 spot)
        {
            Vector3 local = transform.InverseTransformPoint(spot);
            return Mathf.Repeat(Mathf.Atan2(local.x, -local.z) * Mathf.Rad2Deg, 360f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Palette.TealGlow;
            for (int i = 0; i < 64; i++) Gizmos.DrawLine(MiddleAt(i * 360f / 64f), MiddleAt((i + 1) * 360f / 64f));
        }
    }
}
