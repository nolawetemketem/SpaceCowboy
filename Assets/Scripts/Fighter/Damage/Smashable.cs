using UnityEngine;
using FMODUnity;

namespace SpaceCowboy
{
    /// <summary>A target that breaks when a ship flies into it, which flies straight through (its collider is a trigger; shots still hit it).</summary>
    [RequireComponent(typeof(Damageable))]
    public class Smashable : MonoBehaviour
    {
        Damageable health;

        void Awake()
        {
            health = GetComponent<Damageable>();
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var ship = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<Damageable>() : null;
            if (!ship || ship.IsDead || health.IsDead) return;
            health.TakeDamage(health.Health + health.Shield, ship.gameObject);
        }

        void OnDestroy()
        {
            AudioManager.instance.PlayOneShot(FMODEvents.instance.targetCollectedSound, this.transform.position);
        }
    }
}
