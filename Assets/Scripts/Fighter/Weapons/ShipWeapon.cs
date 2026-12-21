using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace SpaceCowboy
{

    /// <summary>A gun you can put on any ship.</summary>
    public class ShipWeapon : MonoBehaviour
    {

        /// <summary>Bullets aim no closer than this, so they don't splay outward when something is right in front.</summary>
        const float MinAimDistance = 40f;

        [Header("Firing")]
        [Tooltip("Shots per second while the trigger is held.")]
        public float fireRate = 10f;
        [Tooltip("Units per second.")]
        public float bulletSpeed = 650f;
        [Tooltip("How far a shot travels before it disappears.")]
        public float range = 900f;
        [Tooltip("Health a shot takes from anything that has a Damageable component.")]
        public float damage = 10f;
        [Tooltip("How hard a shot shoves what it hits (other ships).")]
        public float knockback = 0.6f;
        [Tooltip("Random inaccuracy, in degrees.")]
        public float spread = 0.35f;

        [Header("Heat")]
        [Tooltip("Seconds of holding fire before the guns overheat.")]
        public float heatLimit = 7f;
        [Tooltip("Seconds to cool from overheated back to cold while not firing.")]
        public float coolTime = 3f;
        [Tooltip("Overheating forces the guns to stop for this many seconds; after that you can fire again at any point while they cool.")]
        public float overheatPause = 1.5f;

        [Header("Look")]
        [Tooltip("The bolt it fires: its mesh, material and light.")]
        public Projectile boltPrefab;

        [Header("Barrels")]
        [Tooltip("Where shots come from; they take turns. Leave empty for two barrels at the front of the ship's collider, " +
                 "so any ship model works without setup.")]
        public Transform[] muzzles;

        [Tooltip("True fires.")]
        public bool triggerHeld;

        Rigidbody body;
        CraftInput input;
        FighterMovement craft;
        BoxCollider box;
        Vector3[] autoBarrels;
        int nextBarrel;
        float cooldown;
        Transform bulletRoot;
        readonly Stack<Projectile> spare = new();
        float lockedFor; // seconds left of the forced stop after overheating

        /// <summary>How hot the guns are: 0 cold, 1 overheated.</summary>
        public float Heat { get; private set; }
        /// <summary>Overheated: the guns can't fire until the forced stop is over.</summary>
        public bool Overheated => lockedFor > 0f;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            input = GetComponent<CraftInput>();
            craft = GetComponent<FighterMovement>();
            box = GetComponent<BoxCollider>();
        }

        void Start() {
    
        }

        void Update()
        {
            if (input) triggerHeld = input.FireHeld && (!craft || craft.controlsEnabled);

            // Holding fire heats the guns; letting go cools them. Full heat forces a stop.
            float dt = Time.deltaTime;
            lockedFor = Mathf.Max(0f, lockedFor - dt);
            bool firing = triggerHeld && lockedFor <= 0f;
            if (firing && (Heat += dt / Mathf.Max(heatLimit, 0.01f)) >= 1f)
            {
                Heat = 1f;
                lockedFor = overheatPause;
                firing = false;
            }
            else if (!firing) Heat = Mathf.Max(0f, Heat - dt / Mathf.Max(coolTime, 0.01f));

            cooldown -= dt;
            if (!firing)
            {
                cooldown = Mathf.Max(cooldown, 0f);
                return;
            }
            while (cooldown <= 0f)
            {
                Fire();
                cooldown += 1f / fireRate;
            }
        }

        Vector3 Centre => box ? transform.TransformPoint(box.center) : transform.position;

        /// <summary>A shot of this weapon landed on something with health.</summary>
        public event System.Action<Damageable> LandedHit;
        /// <summary>A shot of this weapon finished something off.</summary>
        public event System.Action<Damageable> Destroyed;

        /// <summary>Called by this weapon's bullets when they damage something.</summary>
        public void ReportHit(Damageable target)
        {
            LandedHit?.Invoke(target);
            if (target.IsDead) Destroyed?.Invoke(target);
        }

        /// <summary>Where shots are headed: the first thing straight ahead of the nose, or the end of their range.</summary>
        public Vector3 Aim(out Damageable target)
        {
            Vector3 from = Centre;
            target = null;
            float distance = range;
            if (Projectile.Cast(from, transform.forward, range, body, out var hit))
            {
                distance = Mathf.Max(hit.distance, MinAimDistance);
                target = hit.collider.GetComponentInParent<Damageable>();
            }
            return from + transform.forward * distance;
        }

        void Fire()
        {
            if (!boltPrefab) return;
            Vector3 muzzle = NextMuzzle();
            Vector3 direction = (Aim(out _) - muzzle).normalized;
            Vector2 miss = Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
            direction = (direction + transform.right * miss.x + transform.up * miss.y).normalized;

            var bullet = spare.Count > 0 ? spare.Pop() : MakeBullet();
            bullet.Launch(this, body, muzzle, direction);

            AudioManager.instance.PlayOneShot(FMODEvents.instance.laserBulletSound, this.transform.position);

            // A few sparks spit from the barrel, riding along with the ship.
            Vector3 shipVelocity = body ? body.linearVelocity : Vector3.zero;
            for (int i = 0; i < 3; i++)
                ShipFx.Emit(muzzle, shipVelocity + (direction + Random.insideUnitSphere * 0.4f) * Random.Range(15f, 35f),
                    Random.Range(0.12f, 0.25f), Random.Range(0.05f, 0.12f), ShipFx.SparkHot);
        }

        /// <summary>Sparks where a bolt hits something, thrown back off the surface.</summary>
        public void ShowImpact(Vector3 point, Vector3 normal)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector3 velocity = (normal + Random.insideUnitSphere * 0.9f).normalized * Random.Range(8f, 35f);
                ShipFx.Emit(point + normal * 0.2f, velocity, Random.Range(0.15f, 0.35f), Random.Range(0.15f, 0.4f), ShipFx.Spark());
            }
        }

        Vector3 NextMuzzle()
        {
            nextBarrel++;
            if (muzzles != null && muzzles.Length > 0) return muzzles[nextBarrel % muzzles.Length].position;
            if (autoBarrels == null)
            {
                float side = box ? box.size.x * 0.2f : 1f;
                Vector3 front = box ? box.center + Vector3.forward * (box.size.z / 2f) : Vector3.zero;
                autoBarrels = new[] { front + Vector3.left * side, front + Vector3.right * side };
            }
            return transform.TransformPoint(autoBarrels[nextBarrel % autoBarrels.Length]);
        }

        Projectile MakeBullet()
        {
            if (!bulletRoot) bulletRoot = new GameObject(name + " Bullets").transform;
            return Instantiate(boltPrefab, bulletRoot);
        }

        /// <summary>A bullet that's done goes back to be reused.</summary>
        public void Return(Projectile bullet)
        {
            bullet.gameObject.SetActive(false);
            spare.Push(bullet);
        }
    }
}
