using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Your bunker in space (the Bunker prefab): where the ship rests, where the home camera sits, and the launch out of the bay.</summary>
    public class Bunker : MonoBehaviour
    {
        [Header("Required")]
        [Tooltip("The ship rests here, facing out of the bay.")]
        [SerializeField] Transform pad;
        [SerializeField] Transform homeCamera;

        [Header("Tuning")]
        [Tooltip("Sets the launch's scale: about the ship's length.")]
        [SerializeField] float shipLength = 14f;
        [SerializeField] float launchSeconds = 3.2f;
        [Tooltip("The home camera's slow drift.")]
        [SerializeField] float drift = 0.12f;

        public float LaunchDuration => launchSeconds;
        public Pose ShipPose => new(pad.position, pad.rotation);

        /// <summary>The home camera's spot, drifting a little so the bunker feels alive.</summary>
        public Pose HomeCamera(float t) => new(
            homeCamera.position + homeCamera.rotation * new Vector3(Mathf.Sin(t * 0.3f), Mathf.Sin(t * 0.23f) * 0.5f, 0f) * drift,
            homeCamera.rotation * Quaternion.Euler(Mathf.Sin(t * 0.17f) * 0.4f, Mathf.Sin(t * 0.21f) * 0.6f, 0f));

        /// <summary>The ship's pose t seconds into the launch: it lifts, then rockets out of the bay.</summary>
        public Pose LaunchPose(float t)
        {
            float s = shipLength;
            Vector3 bay = pad.forward, right = pad.right;
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)) * s * 0.35f;
            float go = Mathf.Max(0f, t - 0.5f);
            float along = go * go * s * 7f + go * s * 1.5f;
            float climb = go * go * s * 1.4f;
            float sideways = go * go * s * 1.1f;
            Vector3 position = pad.position + Vector3.up * (lift + climb) + bay * along + right * sideways;
            Vector3 heading = (bay * (go * s * 14f + s * 1.5f) + Vector3.up * (go * s * 2.8f) + right * (go * s * 2.2f)).normalized;
            return new Pose(position, Quaternion.LookRotation(heading));
        }
    }
}
