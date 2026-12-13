using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>The play area inside a sphere around this object (a barrier, a cave).</summary>
    public class PlayAreaSphere : MonoBehaviour, IPlayArea
    {
        [Tooltip("From this object's center to the wall.")]
        public float radius = 750f;
        [Tooltip("How far inside the wall still counts as inside.")]
        public float margin = 15f;

        public bool Contains(Vector3 spot) => Vector3.Distance(spot, transform.position) < radius - margin;
        public Vector3 Inside(Vector3 spot) => transform.position;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Palette.TealGlow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
