using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Your fighter's special.</summary>
    public class SpecialSlot : MonoBehaviour
    {
        public const int StreakToCharge = 3;

        public Fighter Fighter { get; private set; }
        public int Streak { get; private set; }
        public bool Charged { get; private set; }

        [Header("Looks")]
        [Tooltip("The Tank's shield; sized to the ship's collider at Play, so any model fits.")]
        public GameObject shieldBubble;
        [Tooltip("The Phantom's see-through look, put on every part of the model.")]
        public Material ghost;
        [Tooltip("One of the Hopper's portals.")]
        public GameObject portal;
        [Tooltip("The Sniper's beam, one unit long; stretched to reach what it hit.")]
        public GameObject beamCannon;

        [Header("Cyberattack (the Hacker's)")]
        [Tooltip("Enemies this close have their controls jammed.")]
        public float cyberattackRange = 350f;
        [Tooltip("Seconds their controls stay dead.")]
        public float cyberattackSeconds = 5f;

        internal FighterMovement craft;
        internal CraftInput input;
        internal Damageable health;
        internal Hud hud;
        internal Func<ArenaMap> map;
        internal Func<IEnumerable<Transform>> enemies;
        Power active;
        GameObject bubble;

        public static SpecialSlot Attach(FighterMovement craft, Fighter fighter, Hud hud, Func<ArenaMap> map, Func<IEnumerable<Transform>> enemies)
        {
            var slot = craft.GetComponent<SpecialSlot>();
            slot.hud = hud;
            slot.map = map;
            slot.enemies = enemies;
            slot.SetFighter(fighter);
            return slot;
        }

        /// <summary>A new fighter (or a new match): no streak, no charge, nothing running.</summary>
        public void SetFighter(Fighter fighter)
        {
            Stop();
            Fighter = fighter;
            Streak = 0;
            Charged = false;
        }

        void OnEnable()
        {
            Damageable.AnyDied += Noticed;
        }

        void OnDisable()
        {
            Damageable.AnyDied -= Noticed;
            Stop();
            if (hud) hud.SetStreakRing(0f, Color.white, false);
        }

        void Awake()
        {
            craft = GetComponent<FighterMovement>();
            input = GetComponent<CraftInput>();
            health = GetComponent<Damageable>();
        }

        void Start()
        {
            // Damaged comes just before Died, so a special is ended before the ship breaks apart (and the Phantom's see-through look is gone before the wreck copies the ship's materials).
            health.Damaged += (_, _) =>
            {
                if (!health.IsDead) return;
                Stop();
                Streak = 0;
                Charged = false;
            };
        }

        void Noticed(Damageable victim, GameObject source)
        {
            if (Fighter == null || source != craft.gameObject || victim == health) return;
            Streak++;
            if (Streak % StreakToCharge == 0 && !Charged && active == null) Charged = true;
        }

        void Update()
        {
            if (Fighter == null) return;
            bool live = craft.controlsEnabled && !health.IsDead;
            if (live && input.TakeSpecial())
            {
                if (active != null) active.Pressed();
                else if (Charged)
                {
                    Charged = false;
                    active = Power.For(Fighter.special, this);
                    active.Begin();
                }
                else hud.NudgeStreakRing(); // not ready yet
            }
            if (active != null && !active.Tick(Time.deltaTime)) Stop();

            ShowShield();
            ShowRing();
        }

        /// <summary>The ring around the aim cursor: fills with each kill in a row, pulses when the special is ready.</summary>
        void ShowRing()
        {
            if (active != null) hud.SetStreakRing(Mathf.Clamp01(active.Fraction), Palette.Yellow, false);
            else if (Charged) hud.SetStreakRing(1f, Palette.Yellow, true);
            else hud.SetStreakRing((Streak % StreakToCharge) / (float)StreakToCharge, Palette.Amber, false);
        }

        void Stop()
        {
            if (active == null) return;
            active.End();
            active = null;
        }

        /// <summary>A see-through bubble around the ship while it has a shield (the Tank's).</summary>
        void ShowShield()
        {
            bool on = health.Shield > 0f && !health.IsDead;
            if (on && !bubble && shieldBubble)
            {
                var box = craft.GetComponent<BoxCollider>();
                float size = box ? box.size.magnitude * 1.1f : 14f;
                bubble = Instantiate(shieldBubble, craft.transform);
                bubble.name = "Shield"; // a bot's copy of the model leaves this out
                bubble.transform.localPosition = box ? box.center : Vector3.zero;
                bubble.transform.localScale = Vector3.one * size;
            }
            if (!on && bubble) Destroy(bubble);
        }

        void OnDestroy()
        {
            if (bubble) Destroy(bubble);
        }
    }

    // --- The specials ----------------------------------------------------------------------------

    /// <summary>One use of a special, from when it's fired until it ends.</summary>
    abstract class Power
    {
        protected const float Duration = 30f;
        protected SpecialSlot slot;
        protected float left = Duration;

        public static Power For(SpecialKind kind, SpecialSlot slot)
        {
            Power power = kind switch
            {
                SpecialKind.Spy => new SpyPower(),
                SpecialKind.Phantom => new PhantomPower(),
                SpecialKind.Hopper => new HopperPower(),
                SpecialKind.Sniper => new SniperPower(),
                SpecialKind.Tank => new TankPower(),
                SpecialKind.Hacker => new HackerPower(),
                _ => new RacerPower(),
            };
            power.slot = slot;
            return power;
        }

        /// <summary>How much is left, 1 (just fired) to 0 (over).</summary>
        public virtual float Fraction => left / Duration;
        public virtual void Begin() { }
        /// <summary>Called every frame.</summary>
        public virtual bool Tick(float dt) => (left -= dt) > 0f;
        /// <summary>The special button was pressed again while it's running.</summary>
        public virtual void Pressed() { }
        public virtual void End() { }

        protected Transform Ship => slot.craft.transform;
        protected Vector3 ShipCentre
        {
            get
            {
                var box = slot.craft.GetComponent<BoxCollider>();
                return box ? Ship.TransformPoint(box.center) : Ship.position;
            }
        }
    }

    /// <summary>Spy: every enemy is marked on screen, even behind walls, for 30 seconds.</summary>
    class SpyPower : Power
    {
        readonly List<Vector3> spots = new();

        public override bool Tick(float dt)
        {
            spots.Clear();
            foreach (var enemy in slot.enemies()) if (enemy && enemy.gameObject.activeInHierarchy) spots.Add(enemy.position);
            slot.hud.SetMarkers(spots, Palette.Blush);
            return base.Tick(dt);
        }

        public override void End() => slot.hud.SetMarkers(null, Color.white);
    }

    /// <summary>Phantom: for 30 seconds the ship is a see-through ghost that flies through walls, and bullets pass through it.</summary>
    class PhantomPower : Power
    {
        readonly List<(Renderer part, Material[] materials)> looks = new();
        Collider[] colliders;
        Vector3 lastClear, lastInside;
        bool bounded; // started inside the map's edges, so it's kept inside them

        public override void Begin()
        {
            colliders = Ship.GetComponents<Collider>();
            foreach (var c in colliders) c.enabled = false;
            var model = Ship.Find("BankPivot") ?? Ship;
            foreach (var part in model.GetComponentsInChildren<Renderer>())
            {
                if (part.GetComponentInParent<TowedBanner>()) continue;
                looks.Add((part, part.sharedMaterials));
                var swapped = new Material[part.sharedMaterials.Length];
                for (int i = 0; i < swapped.Length; i++) swapped[i] = slot.ghost;
                part.sharedMaterials = swapped;
            }
            lastClear = lastInside = Ship.position;
            // A map whose play area doesn't cover where you are (drawn off to one side) can't hold you in: without this check you'd be snapped back every frame and couldn't move at all.
            var map = slot.map();
            bounded = map && map.Contains(Ship.position);
        }

        public override bool Tick(float dt)
        {
            var map = slot.map();
            Vector3 here = Ship.position;
            if (bounded && map && !map.Contains(here))
            {
                // Through walls, but not out of the map: back to the last spot inside it, still moving (only the part of the speed heading out is dropped).
                var body = Ship.GetComponent<Rigidbody>();
                Vector3 outward = (here - lastInside).normalized;
                body.position = lastInside;
                Ship.position = lastInside;
                body.linearVelocity -= outward * Mathf.Max(0f, Vector3.Dot(body.linearVelocity, outward));
            }
            else lastInside = here;
            if (!Overlapping()) lastClear = Ship.position;
            return base.Tick(dt);
        }

        bool Overlapping()
        {
            var box = slot.craft.GetComponent<BoxCollider>();
            if (!box) return false;
            var hits = Physics.OverlapBox(Ship.TransformPoint(box.center), Vector3.Scale(box.size, Ship.lossyScale) / 2f,
                Ship.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits) if (!hit.transform.IsChildOf(Ship)) return true;
            return false;
        }

        public override void End()
        {
            foreach (var (part, materials) in looks) if (part) part.sharedMaterials = materials;
            if (Overlapping())
            {
                var body = Ship.GetComponent<Rigidbody>();
                body.position = lastClear;
                body.linearVelocity = Vector3.zero;
                Ship.position = lastClear;
            }
            foreach (var c in colliders) if (c) c.enabled = true;
        }
    }

    /// <summary>Hopper: the first press opens a portal just ahead of you; press again to open its partner somewhere else.</summary>
    class HopperPower : Power
    {
        const float Radius = 24f, ReuseSeconds = 1f; // Radius matches the Portal prefab's ring
        Transform first, second;
        Vector3 lastSpot;
        float sinceJump = ReuseSeconds;
        readonly List<GameObject> made = new();

        public override void Begin()
        {
            first = Open("Portal A");
            lastSpot = Ship.position;
        }

        public override void Pressed()
        {
            if (second) return;
            second = Open("Portal B");
            left = Duration; // the pair lasts 30 seconds from now
        }

        Transform Open(string name)
        {
            var portal = UnityEngine.Object.Instantiate(slot.portal, ShipCentre + Ship.forward * 45f, Quaternion.LookRotation(Ship.forward, Vector3.up));
            portal.name = name;
            made.Add(portal);
            return portal.transform;
        }

        public override bool Tick(float dt)
        {
            sinceJump += dt;
            Vector3 now = Ship.position;
            if (second && sinceJump >= ReuseSeconds)
            {
                if (Through(first, lastSpot, now)) Jump(second);
                else if (Through(second, lastSpot, now)) Jump(first);
            }
            lastSpot = Ship.position;
            return base.Tick(dt);
        }

        static bool Through(Transform portal, Vector3 from, Vector3 to)
        {
            float before = Vector3.Dot(from - portal.position, portal.forward);
            float after = Vector3.Dot(to - portal.position, portal.forward);
            if (Mathf.Sign(before) == Mathf.Sign(after) || before == after) return false;
            return Vector3.Distance(Vector3.Lerp(from, to, before / (before - after)), portal.position) < Radius;
        }

        void Jump(Transform exit)
        {
            // Far enough out that the camera, behind the ship, isn't still behind the portal.
            slot.craft.Warp(exit.position + exit.forward * 45f, exit.rotation);
            var follow = FollowCamera.Of(slot.craft);
            if (follow) follow.Snap();
            sinceJump = 0f;
        }

        public override void End()
        {
            foreach (var thing in made) if (thing) UnityEngine.Object.Destroy(thing);
        }
    }

    /// <summary>Sniper: one huge laser shot straight ahead that destroys the first ship it hits.</summary>
    class SniperPower : Power
    {
        const float Range = 5000f, Show = 0.7f;
        GameObject beam;
        Material look;
        float brightness;
        public override float Fraction => left / Show;

        public override void Begin()
        {
            left = Show;
            var body = slot.craft.GetComponent<Rigidbody>();
            Vector3 from = ShipCentre + Ship.forward * 6f;
            float distance = Range;
            if (Projectile.Cast(from, Ship.forward, Range, body, out var hit))
            {
                distance = hit.distance;
                var target = hit.collider.GetComponentInParent<Damageable>();
                if (target && !target.IsDead && !target.SameTeamAs(slot.craft.gameObject))
                    target.TakeDamage(1000000f, slot.craft.gameObject);
            }

            beam = UnityEngine.Object.Instantiate(slot.beamCannon, from + Ship.forward * distance, Quaternion.LookRotation(Ship.forward));
            beam.transform.localScale = new Vector3(1f, 1f, distance);
            look = beam.GetComponent<Renderer>().material; // its own copy, to fade
            brightness = look.GetFloat("_Intensity");
            for (int i = 0; i < 20; i++)
                ShipFx.Emit(from + Ship.forward * Mathf.Min(distance, 80f) * UnityEngine.Random.value, UnityEngine.Random.insideUnitSphere * 25f, 0.4f, 0.4f, ShipFx.Spark());
        }

        public override bool Tick(float dt)
        {
            left -= dt;
            if (look) look.SetFloat("_Intensity", brightness * Mathf.Clamp01(left / Show));
            return left > 0f;
        }

        public override void End()
        {
            if (beam) UnityEngine.Object.Destroy(beam);
            if (look) UnityEngine.Object.Destroy(look);
        }
    }

    /// <summary>Tank: for 30 seconds, ramming another ship destroys it.</summary>
    class TankPower : Power
    {

        public override void Begin()
        {
            slot.health.AddShield(slot.health.maxHealth);
            slot.craft.Crashed += Ram;
        }

        void Ram(Collision collision)
        {
            var other = collision.collider.GetComponentInParent<Damageable>();
            if (!other || other == slot.health || other.IsDead || other.SameTeamAs(slot.craft.gameObject)) return;
            other.TakeDamage(1000000f, slot.craft.gameObject);
            ShipFx.Emit(collision.GetContact(0).point, Vector3.zero, 6f, 0.15f, Color.white);
        }

        public override void End() => slot.craft.Crashed -= Ram;
    }

    /// <summary>Racer: a 30-second tank of nitro.</summary>
    class RacerPower : Power
    {

        public override bool Tick(float dt)
        {
            bool burning = slot.input.SpecialHeld && slot.craft.controlsEnabled;
            slot.craft.nitro = burning;
            if (burning)
            {
                left -= dt;
                if (UnityEngine.Random.value < 0.6f)
                    ShipFx.Emit(Ship.position - Ship.forward * 6f, -Ship.forward * 30f, 0.5f, 0.2f, ShipFx.Spark());
            }
            return left > 0f;
        }

        public override void End() => slot.craft.nitro = false;
    }

    /// <summary>Hacker: every enemy within range loses its controls for a few seconds (bots fly straight on, sink and can't shoot).</summary>
    class HackerPower : Power
    {
        const float Show = 0.6f;
        public override float Fraction => left / Show;

        public override void Begin()
        {
            left = Show;
            Vector3 here = ShipCentre;
            foreach (var enemy in slot.enemies())
            {
                if (!enemy || !enemy.gameObject.activeInHierarchy) continue;
                if ((enemy.position - here).sqrMagnitude > slot.cyberattackRange * slot.cyberattackRange) continue;
                if (enemy.TryGetComponent(out BotPilot bot)) bot.Jam(slot.cyberattackSeconds);
                if (enemy.TryGetComponent(out FighterMovement craft) && craft != slot.craft) craft.Jam(slot.cyberattackSeconds);
            }
            for (int i = 0; i < 60; i++) // a burst of sparks out to the edge of its reach
                ShipFx.Emit(here, UnityEngine.Random.onUnitSphere * slot.cyberattackRange * 1.5f, 0.6f, 0.6f, Palette.TealGlow);
        }
    }
}
