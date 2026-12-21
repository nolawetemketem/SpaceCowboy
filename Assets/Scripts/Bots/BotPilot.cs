using System;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;
using UnityEngine.PlayerLoop;

namespace SpaceCowboy
{
    /// <summary>A computer pilot for the empty seats in a match.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(ShipWeapon), typeof(Damageable))]
    [RequireComponent(typeof(StudioEventEmitter))]
    
    public class BotPilot : MonoBehaviour
    {
        [field: SerializeField] private EventInstance playerFighterSound;
        [field: SerializeField] private StudioEventEmitter eventEmitter;

        [Header("Flying")]
        [Tooltip("Units per second, cruising.")]
        public float cruiseSpeed = 95f;
        [Tooltip("Units per second while chasing someone far away.")]
        public float chaseSpeed = 118f;
        [Tooltip("How fast it turns, in degrees per second.")]
        public float turnRate = 80f;
        [Tooltip("It stays at least this high above the ground.")]
        public float minHeight = 25f;
        [Tooltip("Speed at which its wings fully hold it up against the map's gravity; slower, it sags.")]
        public float liftSpeed = 60f;
        [Tooltip("Its speed while its controls are jammed (a cyberattack): slow enough to sink.")]
        public float jammedSpeed = 35f;
        const float ShipRadius = 5f; // about half the ship's width, for keeping it out of walls

        [Header("Fighting")]
        [Tooltip("It notices enemies this close.")]
        public float sightRange = 1100f;
        [Tooltip("It fires when its nose is within this many degrees of where it's aiming.")]
        public float fireCone = 4f;
        [Tooltip("Seconds its aim must be on target before it starts firing (its reaction time).")]
        public float reaction = 0.35f;
        [Tooltip("Seconds of firing, then seconds of rest.")]
        public float burst = 1.1f, rest = 0.7f;
        [Tooltip("Closer than this it breaks away rather than ramming.")]
        public float breakAwayDistance = 55f;

        [Tooltip("Wider cone and no bursts, for targets that don't dodge (a race's drones).")]
        public bool quickTrigger;

        /// <summary>Where to head (the next gate, a flag), or null to hunt. Set by the mode.</summary>
        public Func<Vector3?> goal;
        /// <summary>Everyone this pilot fights. Set by the Roster.</summary>
        public Func<IEnumerable<Damageable>> enemies;
        public ArenaMap map;

        Rigidbody rb;
        ShipWeapon weapon;
        float kickLeft, slowLeft, jamLeft, sink;
        Damageable health;

        Damageable target;
        Vector3 targetLastSeen, targetVelocity;
        Vector3 patrolSpot;
        float lookAgain, onTarget, burstClock, breakAwayLeft;
        Vector3 breakAwayDirection;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            weapon = GetComponent<ShipWeapon>();
            health = GetComponent<Damageable>();
            lookAgain = UnityEngine.Random.value * 0.5f;
        }

        void Start() {
            PickPatrolSpot();
            // playerFighterSound = AudioManager.instance.CreateEventInstance(FMODEvents.instance.fighterSound);
            eventEmitter = AudioManager.instance.InitializeEventEmitter(FMODEvents.instance.fighterSound, this.gameObject);
            eventEmitter.OverrideAttenuation = true;
            eventEmitter.OverrideMaxDistance = 300;
            eventEmitter.Play();
        }

        void FixedUpdate()
        {
            if (enemies == null) return;
            float dt = Time.fixedDeltaTime;
            if (health.IsDead) // wrecked, waiting to come back
            {
                weapon.triggerHeld = false;
                target = null;
                sink = jamLeft = 0f;
                return;
            }

            lookAgain -= dt;
            if (lookAgain <= 0f)
            {
                target = Nearest();
                lookAgain = 0.5f;
            }
            if (target && !CanSee(target)) target = null;
            if (target) TrackTarget(dt);

            Vector3 here = transform.position;
            float speed;
            Vector3 aimAt;
            Vector3? heading = goal?.Invoke();
            Vector3 wanted = heading.HasValue ? GoTo(heading.Value, here, out speed, out aimAt) : Steer(here, out speed, out aimAt);
            // A race's boost ring or nitro, and its shock.
            kickLeft -= dt;
            slowLeft -= dt;
            if (kickLeft > 0f) speed *= 1.45f;
            if (slowLeft > 0f) speed *= 0.5f;
            wanted = Avoid(here, wanted, speed);
            jamLeft -= dt;
            bool jammed = jamLeft > 0f;
            if (jammed)
            {
                // Controls dead: straight on, engines down, guns quiet.
                wanted = transform.forward;
                speed = jammedSpeed;
                if (UnityEngine.Random.value < 0.3f) ShipFx.Emit(here, UnityEngine.Random.insideUnitSphere * 15f, 0.4f, 0.3f, Palette.TealGlow);
            }

            // Turn toward the wanted heading at the turn rate, banking into the turn.
            Quaternion facing = Quaternion.LookRotation(wanted, Vector3.up);
            float turnSide = Vector3.Dot(transform.right, wanted);
            facing *= Quaternion.Euler(0f, 0f, -turnSide * 50f);
            Quaternion turned = Quaternion.RotateTowards(rb.rotation, facing, turnRate * dt);
            rb.MoveRotation(turned);
            Vector3 ahead = turned * Vector3.forward;
            if (map) speed = Mathf.Max(speed * 0.3f, speed - map.gravity * ahead.y * 0.6f); // climbing costs speed, diving gains it, like yours
            rb.MovePosition(here + KeepOutOfWalls(here, (ahead * speed + Vector3.down * Sag(speed, dt)) * dt));

            if (jammed) weapon.triggerHeld = false;
            else Shoot(here, aimAt, dt);


            UpdateSound();
        }

        private void UpdateSound()
        {
            
            eventEmitter.SetParameter(FMODEvents.FIGHTER_PARAM_RPM, 3 * rb.linearVelocity.magnitude);

            // if (rb.linearVelocity.x != 0)
            // {
                // PLAYBACK_STATE playbackState;
                // playerFighterSound.getPlaybackState(out playbackState);
                // if (playbackState.Equals(PLAYBACK_STATE.STOPPED))
                // {
                //     playerFighterSound.start();
                //     Debug.Log("playerFighterSound Started");
                // }
            // }

            // else
            // {
                // playerFighterSound.stop(STOP_MODE.ALLOWFADEOUT);
            // }
        }

        // --- Choosing a target --------------------------------------------------------------------

        Damageable Nearest()
        {
            Damageable best = null;
            float bestDistance = sightRange;
            foreach (var enemy in enemies())
            {
                if (!CanSee(enemy)) continue;
                // With somewhere to be, it only takes shots on the way.
                if (goal != null && Vector3.Angle(transform.forward, enemy.transform.position - transform.position) > 50f) continue;
                float distance = Vector3.Distance(transform.position, enemy.transform.position);
                if (distance < bestDistance)
                {
                    best = enemy;
                    bestDistance = distance;
                }
            }
            if (best != target && best) targetLastSeen = best.transform.position;
            if (best != target) targetVelocity = Vector3.zero;
            return best;
        }

        /// <summary>Alive, in range, and not a ghost.</summary>
        bool CanSee(Damageable enemy) =>
            enemy && enemy != health && enemy.Targetable
            && (enemy.transform.position - transform.position).sqrMagnitude < sightRange * sightRange
            && !Haze.Hides(transform.position, enemy.transform.position); // hiding in (or behind) a haze cloud

        /// <summary>How fast the target is going, worked out from where it was (works for any ship, kinematic or not).</summary>
        void TrackTarget(float dt)
        {
            Vector3 now = target.transform.position;
            Vector3 velocity = (now - targetLastSeen) / dt;
            if (velocity.sqrMagnitude > 400f * 400f) velocity = Vector3.zero; // it was put back at a spawn
            targetVelocity = Vector3.Lerp(targetVelocity, velocity, 0.2f);
            targetLastSeen = now;
        }

        // --- Flying ---------------------------------------------------------------------------------

        /// <summary>Which way to go and how fast, and where the guns should point.</summary>
        Vector3 Steer(Vector3 here, out float speed, out Vector3 aimAt)
        {
            speed = cruiseSpeed;
            aimAt = here + transform.forward * 100f;

            if (breakAwayLeft > 0f)
            {
                breakAwayLeft -= Time.fixedDeltaTime;
                speed = chaseSpeed;
                return breakAwayDirection;
            }

            if (!target)
            {
                if ((patrolSpot - here).sqrMagnitude < 90f * 90f) PickPatrolSpot();
                return (patrolSpot - here).normalized;
            }

            // Lead the shot: where the target will be when a bullet gets there.
            Vector3 there = target.transform.position;
            float distance = Vector3.Distance(here, there);
            float flight = distance / Mathf.Max(weapon.bulletSpeed, 1f);
            aimAt = there + targetVelocity * flight;

            if (distance < breakAwayDistance)
            {
                // Too close: peel off to the side and up, then come round again.
                Vector3 away = (here - there).normalized;
                breakAwayDirection = (away + transform.right * (UnityEngine.Random.value < 0.5f ? -1f : 1f) + Vector3.up * 0.4f).normalized;
                breakAwayLeft = 1.4f;
                return breakAwayDirection;
            }
            speed = distance > 300f ? chaseSpeed : Mathf.Lerp(cruiseSpeed * 0.8f, cruiseSpeed, distance / 300f);
            return (aimAt - here).normalized;
        }

        /// <summary>How fast it's falling: the wings hold it up by airspeed, like yours, so it sinks only as it slows.</summary>
        float Sag(float speed, float dt)
        {
            float gravity = map ? map.gravity : 0f;
            float lift = Mathf.SmoothStep(0f, 1f, speed / Mathf.Max(liftSpeed, 1f));
            sink = Mathf.Max(0f, sink + (gravity * (1f - lift) - sink * 3f * lift) * dt);
            return sink;
        }

        /// <summary>A push for this many seconds (a boost ring, nitro), or held to half speed (a shock).</summary>
        public void Kick(float seconds) => kickLeft = Mathf.Max(kickLeft, seconds);
        public void Slow(float seconds) => slowLeft = Mathf.Max(slowLeft, seconds);
        /// <summary>Controls dead for this many seconds (a cyberattack).</summary>
        public void Jam(float seconds) => jamLeft = Mathf.Max(jamLeft, seconds);

        /// <summary>Flat out for the goal, turning a little toward a target that's nearly ahead.</summary>
        Vector3 GoTo(Vector3 point, Vector3 here, out float speed, out Vector3 aimAt)
        {
            speed = chaseSpeed;
            Vector3 toGate = point - here;
            Vector3 way = toGate.normalized;
            aimAt = here + transform.forward * 100f;
            if (!target) return way;
            Vector3 toTarget = target.transform.position - here;
            aimAt = target.transform.position;
            // Worth a shot only if it's not far off the line and within reach before the gate (or close anyway): then aim straight at it.
            if (toGate.magnitude > 150f && toTarget.magnitude < Mathf.Max(toGate.magnitude, 450f) && Vector3.Angle(way, toTarget) < 40f)
                return toTarget.normalized;
            return way;
        }

        /// <summary>Bend the heading away from the ground, walls and anything straight ahead, and back into the map.</summary>
        Vector3 Avoid(Vector3 here, Vector3 wanted, float speed)
        {
            // Something solid ahead: turn along its surface (and up).
            float look = Mathf.Max(80f, speed * 1.6f);
            if (Physics.SphereCast(here, 6f, transform.forward, out var hit, look, ~0, QueryTriggerInteraction.Ignore)
                && hit.rigidbody != rb && !hit.collider.GetComponentInParent<Damageable>()) // ships: see breaking away
            {
                float urgency = 1f - hit.distance / look;
                wanted = (wanted + hit.normal * (1f + urgency * 3f) + Vector3.up * urgency).normalized;
            }

            // The ground: climb when low.
            float height = here.y - ArenaMap.GroundBelow(here).y;
            if (height < minHeight * 2f)
            {
                float push = Mathf.Clamp01(1f - (height - minHeight) / minHeight);
                wanted = (wanted + Vector3.up * push * 2f).normalized;
            }

            // The map's edge: head back toward the middle of the space (in a ring tube, the tube's middle line).
            if (map && !map.Contains(here + transform.forward * look))
                wanted = (wanted + (map.Inside(here) - here).normalized * 2f).normalized;

            if (wanted.sqrMagnitude < 1e-4f) wanted = transform.forward;
            return wanted;
        }

        /// <summary>Moved directly, not by physics, so solid things and the map edge clip each step here.</summary>
        Vector3 KeepOutOfWalls(Vector3 here, Vector3 move)
        {
            float length = move.magnitude;
            if (length < 1e-5f) return move;
            if (Physics.SphereCast(here, ShipRadius, move / length, out var hit, length + ShipRadius, ~0, QueryTriggerInteraction.Ignore)
                && hit.rigidbody != rb && !hit.collider.GetComponentInParent<Damageable>())
                move = Vector3.ProjectOnPlane(move, hit.normal);

            // Never further out: if this step ends outside the map, it can only go along the edge or back in.
            if (map && !map.Contains(here + move))
            {
                Vector3 outward = (here - map.Inside(here)).normalized;
                move -= outward * Mathf.Max(0f, Vector3.Dot(move, outward));
            }
            return move;
        }

        /// <summary>Somewhere in the map to fly to when there's nobody to fight.</summary>
        void PickPatrolSpot()
        {
            // A random spot within reach; if it's outside the map (in a wall, or the donut's hole in a ring tube), the nearest middle of the map instead.
            Vector3 spot = transform.position + new Vector3(UnityEngine.Random.Range(-500f, 500f), UnityEngine.Random.Range(-60f, 120f), UnityEngine.Random.Range(-500f, 500f));
            patrolSpot = !map || map.Contains(spot) ? spot : map.Inside(spot);
        }

        // --- Shooting -------------------------------------------------------------------------------

        void Shoot(Vector3 here, Vector3 aimAt, float dt)
        {
            float cone = quickTrigger ? fireCone * 2f : fireCone;
            float wait = quickTrigger ? reaction * 0.3f : reaction;
            bool lined = false;
            if (target)
            {
                Vector3 toAim = aimAt - here;
                lined = toAim.magnitude < weapon.range * 0.85f
                        && Vector3.Angle(transform.forward, toAim) < cone
                        && ClearShot(here, target);
            }
            onTarget = lined ? onTarget + dt : 0f;

            // Bursts: fire for a while, rest for a while, while it's on target.
            burstClock += dt;
            if (burstClock > burst + rest) burstClock = 0f;
            weapon.triggerHeld = onTarget >= wait && (quickTrigger || burstClock < burst);
        }

        /// <summary>Nothing solid between the guns and the target (teammates count as in the way).</summary>
        bool ClearShot(Vector3 here, Damageable enemy)
        {
            Vector3 to = enemy.transform.position - here;
            if (!Projectile.Cast(here, to.normalized, to.magnitude, rb, out var hit)) return true;
            var thing = hit.collider.GetComponentInParent<Damageable>();
            return thing == enemy;
        }
    }
}
