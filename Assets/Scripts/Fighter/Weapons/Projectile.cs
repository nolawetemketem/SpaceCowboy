using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>One bullet.</summary>
    public class Projectile : MonoBehaviour
    {
        [Tooltip("How long the bolt is.")]
        public float length = 14f;

        static readonly RaycastHit[] hits = new RaycastHit[16];

        ShipWeapon weapon;
        Rigidbody shooter;
        Vector3 direction;
        float distanceLeft;

        public void Launch(ShipWeapon from, Rigidbody ownBody, Vector3 position, Vector3 heading)
        {
            weapon = from;
            shooter = ownBody;
            direction = heading;
            distanceLeft = from.range;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
            Stretch();
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (!weapon)
            {
                Destroy(gameObject); // the ship that fired it is gone
                return;
            }
            float step = weapon.bulletSpeed * Time.deltaTime;
            if (Cast(transform.position, direction, step, shooter, out var hit))
            {
                Hit(hit);
                return;
            }
            transform.position += direction * step;
            distanceLeft -= step;
            Stretch();
            if (distanceLeft <= 0f) weapon.Return(this);
        }

        /// <summary>The bolt grows out of the barrel to its full length, instead of starting with its tail inside the ship.</summary>
        void Stretch()
        {
            float travelled = weapon.range - distanceLeft;
            transform.localScale = new Vector3(1f, 1f, Mathf.Clamp(travelled, 0.5f, length));
        }

        void Hit(RaycastHit hit)
        {
            weapon.ShowImpact(hit.point, hit.normal);
            var target = hit.collider.GetComponentInParent<Damageable>();
            if (target && !target.IsDead && !target.SameTeamAs(weapon.gameObject))
            {
                target.TakeDamage(weapon.damage, weapon.gameObject);
                weapon.ReportHit(target);
            }
            if (hit.rigidbody && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(direction * weapon.knockback, hit.point, ForceMode.Impulse);
            weapon.Return(this);
        }

        /// <summary>The nearest solid thing along a line, skipping the ship that's shooting and invisible trigger zones (but not trigger targets).</summary>
        public static bool Cast(Vector3 from, Vector3 direction, float distance, Rigidbody shooter, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            int count = Physics.RaycastNonAlloc(from, direction, hits, distance, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (shooter && hits[i].rigidbody == shooter) continue;
                if (hits[i].collider.isTrigger && !hits[i].collider.TryGetComponent<Damageable>(out _)) continue;
                if (found && hits[i].distance >= nearest.distance) continue;
                nearest = hits[i];
                found = true;
            }
            return found;
        }
    }
}
