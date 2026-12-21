using System;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Anything that can be shot and destroyed.</summary>
    public class Damageable : MonoBehaviour
    {
        public float maxHealth = 100f;
        [Tooltip("Ships on the same team can't hurt each other.")]
        public int team = -1;
        [Tooltip("Health comes back this fast (per second) once it hasn't been hit for regenDelay seconds.")]
        public float regenPerSecond = 0f;
        public float regenDelay = 5f;
        [Tooltip("Above 0: destroyed by this many hits, whatever each hit's damage (race targets).")]
        public int hitsToKill;

        float sinceHit;
        Collider shape;

        public float Health { get; private set; }
        public float Shield { get; private set; }
        public bool IsDead => Health <= 0f;
        /// <summary>Can it be aimed at: alive, switched on, and solid (a Phantom ghost has its collider off).</summary>
        public bool Targetable => !IsDead && isActiveAndEnabled && (!shape || shape.enabled);

        /// <summary>Called after a hit: how much damage, and who did it.</summary>
        public event Action<float, GameObject> Damaged;
        /// <summary>Called once when health runs out, with who landed the last hit.</summary>
        public event Action<GameObject> Died;
        /// <summary>Called when anything dies anywhere, with what died and who did it (for scores and killstreaks).</summary>
        public static event Action<Damageable, GameObject> AnyDied;

        void Awake()
        {
            Health = maxHealth;
            shape = GetComponent<Collider>();
        }

        void Update()
        {
            if (regenPerSecond <= 0f) return;
            sinceHit += Time.deltaTime;
            if (!IsDead && sinceHit > regenDelay && Health < maxHealth)
                Health = Mathf.Min(maxHealth, Health + regenPerSecond * Time.deltaTime);
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (IsDead) return;
            if (hitsToKill > 0) amount = maxHealth / hitsToKill;
            sinceHit = 0f;
            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            Health = Mathf.Max(0f, Health - (amount - absorbed));
            Damaged?.Invoke(amount, source);
            if (!IsDead) return;
            Shield = 0f;
            Died?.Invoke(source);
            AnyDied?.Invoke(this, source);
        }

        /// <summary>Extra health on top that's used up first.</summary>
        public void AddShield(float amount) => Shield += amount;

        /// <summary>Back to full health, no shield (for a respawn).</summary>
        public void Restore()
        {
            Health = maxHealth;
            Shield = 0f;
        }

        /// <summary>Would this hit be friendly fire?</summary>
        public bool SameTeamAs(GameObject other)
        {
            if (team < 0 || !other) return false;
            var them = other.GetComponentInParent<Damageable>();
            return them && them != this && them.team == team;
        }
    }
}
