using UnityEngine;
using FMODUnity;
using FMOD.Studio;

namespace SpaceCowboy
{
    /// <summary>Flight physics: pitch and yaw point the nose, throttle drives along it (see Fly).</summary>

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(StudioEventEmitter))]
    public class FighterMovement : MonoBehaviour
    {
        // [field: SerializeField] private EventInstance playerFighterSound;
        [field: SerializeField] private StudioEventEmitter engineEmitter;
        [field: SerializeField] private EventInstance impactEventInstance;

        [Header("Flight")]

        [Tooltip("How fast the nose swings up and down (degrees/s).")]
        public float flightPitchRate = 130f;
        [Tooltip("How fast the nose swings left and right (degrees/s).")]
        public float flightYawRate = 110f;
        [Tooltip("Turn rates × this when nearly stopped: slow ships turn quicker.")]
        public float slowTurnBoost = 1.25f;
        [Tooltip("Turn rates × this at top speed: fast ships turn slower and wider (roll isn't affected).")]
        public float fastTurnShare = 0.65f;
        [Tooltip("How snappily the ship reaches those rates and stops (1/s).")]
        public float flightTurnResponse = 7f;
        [Tooltip("Share of sideways drift turned toward the nose each physics step: high keeps steering quick.")]
        [Range(0f, 1f)] public float flightGrip = 0.06f;
        [Tooltip("Top speed of a continuous roll on the right stick (degrees/s); let go and it settles on the nearest quarter turn.")]
        public float flightRollRate = 420f;
        [Tooltip("How snappily the stick roll starts and stops (1/s); higher than the turns, so it feels sensitive.")]
        public float flightRollResponse = 16f;
        [Tooltip("How quickly the ship settles its roll onto the nearest quarter turn (1/s): level, on its side, or upside down.")]
        public float flightRollLeveling = 2.5f;
        [Tooltip("Air drag at top speed (m/s²). It grows with speed², so a fast ship slows quickly but a slower one coasts a long way.")]
        public float airDrag = 20f;
        [Tooltip("Air drag × (1 + this) off the throttle: the engines hold you back a little when they idle.")]
        public float coastDrag = 0.1f;
        [Tooltip("A slight steady drag (1/s), so a drifting ship eventually settles.")]
        public float settleDrag = 0.02f;

        [Header("Quick Flips")]
        [Tooltip("Top speed of a flip (degrees/s).")]
        public float flipSpeed = 600f;
        [Tooltip("How sharply a flip starts and stops (degrees/s²).")]
        public float flipSnap = 6000f;
        [Tooltip("Still holding the stick or key after this many seconds turns a 90° flip into a 180°.")]
        public float flipHoldTime = 0.16f;

        [Header("Gravity ")]
        [Tooltip("Airspeed at which the wings fully hold the ship up (m/s), throttle or not: let go at speed and you keep flying, sinking as you slow.")]
        public float liftSpeed = 60f;
        [Tooltip("Share of gravity the wings still hold with the ship on its side.")]
        [Range(0f, 1f)] public float rolledLift = 0.3f;
        [Tooltip("How quickly the nose tips into the fall once the wings let go (1/s).")]
        public float fallNoseDrop = 2.5f;

        [Header("Driving ")]
        [Tooltip("Top forward speed from throttle alone.")]
        public float topSpeed = 125f;
        [Tooltip("Forward push (m/s²). Air drag eats into it at speed, so it's set high enough to reach " +
                 "top speed in about a second and a half.")]
        public float forwardThrust = 130f;
        [Tooltip("Slowing push when braking while moving forward (m/s²).")]
        public float brake = 96f;
        [Tooltip("Reverse push once stopped (m/s²), and its top speed.")]
        public float reverseAcceleration = 38f;
        public float maxReverseSpeed = 32f;


        [Header("Body")]
        [Tooltip("Fit the box collider around the whole model when the game starts, so no part (the bottom " +
                 "engines, the wingtips) can sink into the ground.")]
        public bool fitColliderToModel = true;

        [Header("Boost (boost rings, nitro)")]
        [Tooltip("While boosted: push = forwardThrust × this.")]
        public float boostAccelerationMultiplier = 2.5f;
        [Tooltip("While boosted: top speed = topSpeed × this.")]
        public float boostTopSpeedMultiplier = 1.5f;

        [Header("Crashes")]
        [Tooltip("Share of the tumbling spin from a crash that the craft keeps.")]
        [Range(0f, 1f)] public float crashSpin = 0.3f;
        [Tooltip("Hitting scenery or the ground slower than this (m/s, straight into it) does no harm.")]
        public float safeImpactSpeed = 25f;
        [Tooltip("Damage for each m/s of impact above the safe speed (falls count).")]
        public float crashDamage = 1.2f;

        [Header("Look")]
        [Tooltip("How far the model leans into turns (degrees).")]
        public float maxBank = 25f;

        [Tooltip("Off while parked, travelling, counting down or in a menu: the craft ignores the controls.")]
        public bool controlsEnabled = true;

        /// <summary>While true, the ship pushes as hard and as fast as a boost (the Racer's nitro).</summary>
        [System.NonSerialized] public bool nitro;

        /// <summary>The map's pull (m/s²), read from its ArenaMap at start; 0 = none.</summary>
        [System.NonSerialized] public float gravity;

        /// <summary>The ship hit something: the collision, for crashes and ramming.</summary>
        public event System.Action<Collision> Crashed;


        Rigidbody rb;
        CraftInput input;
        Damageable health;
        [SerializeField, Tooltip("Holds the model; it leans into turns.")] Transform bankPivot;
        float bank;
        float kickLeft, slowLeft, jamLeft;
        readonly RaycastHit[] hits = new RaycastHit[8];

        // The flip in progress, if any.
        bool flipping;
        Vector2Int flipDirection;
        Quaternion flipStart;
        Vector3 flipAxis;
        float flipSign, flipTarget, flipAngle, flipRate, flipHeldFor;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            input = GetComponent<CraftInput>();
            health = GetComponent<Damageable>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            // Continuous collisions: even a fast drop can't skip through the ground between physics steps.
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (fitColliderToModel) FitCollider();
            rb.useGravity = false;
            rb.linearDamping = settleDrag;
            rb.angularDamping = 0f; // Fly() sets the turn rates itself
        }

        void Start()
        {
            // playerFighterSound = AudioManager.instance.CreateEventInstance(FMODEvents.instance.fighterSound);
            engineEmitter = AudioManager.instance.InitializeEventEmitter(FMODEvents.instance.fighterSound, this.gameObject);
            engineEmitter.OverrideAttenuation = true;
            engineEmitter.OverrideMaxDistance = 300;
            engineEmitter.Play();

            impactEventInstance = AudioManager.instance.CreateEventInstance(FMODEvents.instance.impactSound);



            
            var map = ArenaMap.In(gameObject.scene);
            if (map) gravity = map.gravity;
        }

        /// <summary>One physics step of space flight: point the nose, then thrust along it.</summary>
        void Fly()
        {
            float dt = Time.fixedDeltaTime;
            jamLeft -= dt;
            bool live = controlsEnabled && input && jamLeft <= 0f;
            float throttle = live ? input.Throttle : 0f;
            float steer = live ? input.Steer : 0f;
            float nose = live ? input.Pitch : 0f;
            float rollStick = live ? input.Roll : 0f;

            Vector3 forward = rb.rotation * Vector3.forward;
            Vector3 right = rb.rotation * Vector3.right;
            Vector3 up = rb.rotation * Vector3.up;
            Vector3 velocity = rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(velocity, forward);

            Vector3 flat = new Vector3(forward.x, 0f, forward.z);

            // --- Wings: airspeed holds you up, throttle or not; as you slow they hold less and you sink.
            float lift = gravity > 0f ? Mathf.SmoothStep(0f, 1f, forwardSpeed / Mathf.Max(liftSpeed, 1f)) : 1f;

            bool flipped = UpdateFlip(dt);
            if (!flipped)
            {
                // Turns are quicker slow and wider fast, like anything heavy in motion.
                float turnScale = Mathf.Lerp(slowTurnBoost, fastTurnShare, Mathf.Clamp01(velocity.magnitude / Mathf.Max(topSpeed, 1f)));
                Vector3 targetSpin = (right * (-nose * flightPitchRate) + up * (steer * flightYawRate)) * (turnScale * Mathf.Deg2Rad);
                // Settle the roll onto the nearest quarter turn (level, on its side or upside down), so a flip's roll stays put and loops stay clean.
                const float quarter = Mathf.PI / 2f;
                float roll = Mathf.Atan2(right.y, up.y);
                float rollError = roll - Mathf.Round(roll / quarter) * quarter;
                // Rolling on the stick spins it round its nose (right is a negative turn); let go and it settles.
                targetSpin += forward * (-rollStick * flightRollRate * Mathf.Deg2Rad - rollError * flightRollLeveling * flat.magnitude * (1f - Mathf.Abs(rollStick)));
                // Falling with the wings gone, the nose tips into the fall (unless you're pitching), so a drop becomes a dive.
                if (velocity.sqrMagnitude > 1f)
                {
                    float pathError = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Vector3.Cross(forward, velocity.normalized), right), -1f, 1f));
                    targetSpin += right * (pathError * fallNoseDrop * (1f - lift) * (1f - Mathf.Abs(nose)) * Mathf.Clamp01(velocity.magnitude / 20f));
                }
                Vector3 spinError = targetSpin - rb.angularVelocity;
                Vector3 rollSpinError = forward * Vector3.Dot(spinError, forward);
                rb.AddTorque((spinError - rollSpinError) * flightTurnResponse + rollSpinError * flightRollResponse, ForceMode.Acceleration);
            }

            // --- Forward and back, along wherever the nose points. A light squeeze is a light push.
            float thrust = 0f;
            if (throttle > 0f && forwardSpeed < topSpeed)
                thrust = forwardThrust * throttle;
            else if (throttle < 0f)
            {
                if (forwardSpeed > 2f) thrust = brake * throttle;
                else if (forwardSpeed > -maxReverseSpeed) thrust = reverseAcceleration * throttle;
            }

            // --- Boosted from outside (a boost ring, or the Racer's nitro): a harder push to a higher top speed.
            if (kickLeft > 0f) kickLeft -= dt;
            if ((kickLeft > 0f || nitro) && forwardSpeed < topSpeed * boostTopSpeedMultiplier)
                thrust += forwardThrust * boostAccelerationMultiplier;
            // --- Slowed (a race's shock): no push past half speed, and the ship drags down to it.
            if (slowLeft > 0f)
            {
                slowLeft -= dt;
                if (forwardSpeed > topSpeed * 0.5f)
                {
                    thrust = Mathf.Min(thrust, 0f);
                    rb.linearVelocity *= 1f - 1.5f * dt;
                }
            }
            rb.AddForce(forward * thrust, ForceMode.Acceleration);

            // --- Air drag: grows with speed², against the motion, so momentum carries until something stops it.
            float speedNow = velocity.magnitude;
            if (speedNow > 0.1f)
            {
                float idle = 1f + coastDrag * (1f - Mathf.Clamp01(throttle));
                float speedShare = speedNow / Mathf.Max(topSpeed, 1f);
                rb.AddForce(-velocity / speedNow * (airDrag * speedShare * speedShare * idle), ForceMode.Acceleration);
            }

            // --- Gravity (only in play, so a parked, paused or finished ship holds still; a jammed one falls).
            //     The wings cancel the pull across them, never along the nose: climbing costs speed, diving gains it.
            if (controlsEnabled && gravity > 0f)
            {
                Vector3 pull = Vector3.down * gravity;
                Vector3 held = up * Vector3.Dot(pull, up) + right * (Vector3.Dot(pull, right) * rolledLift);
                rb.AddForce(pull - held * lift, ForceMode.Acceleration);
            }

            // --- Grip: turn part of the drift toward the nose. The speed is redirected, not lost, so
            //     turning doesn't slow you down. (Knocked mostly sideways by a crash, the slide just fades.)
            //     A flip spins the ship without changing where it's headed, so there's no grip until it ends.
            //     Grip is the wings' doing, so it fades as you slow and a fall stays a fall.
            if (!flipped)
            {
                float along = Vector3.Dot(velocity, forward);
                Vector3 drift = velocity - forward * along;
                Vector3 keptDrift = drift * (1f - flightGrip * lift);
                if (Mathf.Abs(along) > drift.magnitude)
                    along = Mathf.Sign(along) * Mathf.Sqrt(Mathf.Max(0f, velocity.sqrMagnitude - keptDrift.sqrMagnitude));
                rb.linearVelocity = forward * along + keptDrift;
            }

            // --- Lean into turns (the model only), more at speed.
            float speedFactor = Mathf.Min(1f, 0.3f + Mathf.Abs(forwardSpeed) / (topSpeed * 0.5f));
            bank += (-steer * maxBank * speedFactor - bank) * (1f - Mathf.Exp(-8f * dt));

            // Near the ground, lean only as far as the wingtips have room, so they never dip into it.
            float? ground = GroundDistance(rb.position, halfSpan - bottom + 2f);
            if (ground.HasValue && halfSpan > 0f)
            {
                float room = Mathf.Asin(Mathf.Clamp01((ground.Value + bottom) / halfSpan)) * Mathf.Rad2Deg;
                bank = Mathf.Clamp(bank, -room, room);
            }
        }

        /// <summary>Start or continue a quick flip.</summary>
        bool UpdateFlip(float dt)
        {
            Vector2Int direction = default;
            bool pressed = controlsEnabled && jamLeft <= 0f && input && input.TakeFlip(out direction);
            // Up/down flips are off for now; remove this line to bring them back.
            if (direction.y != 0) pressed = false;
            if (pressed && !flipping)
            {
                flipping = true;
                flipDirection = direction;
                flipStart = rb.rotation;
                bool nose = direction.y != 0;
                flipAxis = nose ? Vector3.right : Vector3.forward;
                // Up tips the nose up and right rolls to the right: both are negative turns around their axes.
                flipSign = nose ? -direction.y : -direction.x;
                flipTarget = 90f;
                flipAngle = flipRate = flipHeldFor = 0f;
            }
            else if (pressed && direction == flipDirection) flipTarget = 180f;
            if (!flipping) return false;

            flipHeldFor += dt;
            if (flipHeldFor >= flipHoldTime && input && input.IsFlipHeld(flipDirection)) flipTarget = 180f;

            // Speed up to flipSpeed, and slow in time to land exactly on the target.
            float remaining = flipTarget - flipAngle;
            float brakeSpeed = Mathf.Max(Mathf.Sqrt(2f * flipSnap * remaining), 60f);
            flipRate = Mathf.Min(flipRate + flipSnap * dt, flipSpeed, brakeSpeed);
            flipAngle = Mathf.Min(flipTarget, flipAngle + flipRate * dt);

            rb.angularVelocity = Vector3.zero;
            rb.MoveRotation(flipStart * Quaternion.AngleAxis(flipSign * flipAngle, flipAxis));
            if (flipAngle >= flipTarget) flipping = false;
            return true;
        }

        void FixedUpdate()
        {
            Fly();

            UpdateSound();
        }

        // The collider's half-width and how far its bottom sits below the craft's origin (negative = below).
        float halfSpan, bottom;

        /// <summary>Fit the box collider around every part of the model (in the craft's own space).</summary>
        void FitCollider()
        {
            var box = GetComponent<BoxCollider>();
            if (!box) return;
            bool any = false;
            var bounds = new Bounds();
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
                    var local = transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(local, Vector3.zero); any = true; }
                    else bounds.Encapsulate(local);
                }
            }
            if (!any) return;
            // A little extra underneath, for the bottom engines when they open on the brake.
            bounds.min -= new Vector3(0f, bounds.size.y * 0.08f, 0f);
            box.center = bounds.center;
            box.size = bounds.size;
            halfSpan = bounds.extents.x;
            bottom = bounds.min.y;
        }

        void LateUpdate()
        {
            bankPivot.localRotation = Quaternion.Euler(0f, 0f, bank);
        }

        void OnCollisionEnter(Collision collision)
        {
            // if (Haze.Bounce(collision, rb)) return; // a haze cloud: springs you back out, it's not a crash

            // Keep the knock (the bounce and the yaw), but take away most of the tumble.
            Vector3 spin = rb.angularVelocity;
            Vector3 yaw = Vector3.up * spin.y;
            rb.angularVelocity = yaw + (spin - yaw) * crashSpin;
            // Scenery and the ground hurt in a hard hit; other ships only knock you about.
            if (health && !collision.collider.GetComponentInParent<Damageable>())
            {
                float impact = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
                if (impact > safeImpactSpeed) health.TakeDamage((impact - safeImpactSpeed) * crashDamage, null);
                
                impactEventInstance.setParameterByName(FMODEvents.FIGHTER_PARAM_RPM, 3 * rb.linearVelocity.magnitude);
                impactEventInstance.start();
                impactEventInstance.release();
            }

            Crashed?.Invoke(collision);
        }

        /// <summary>Jump to a spot facing a new way, keeping the ship's speed (a portal).</summary>
        public void Warp(Vector3 position, Quaternion rotation)
        {
            float speed = rb.linearVelocity.magnitude;
            rb.position = position;
            rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            rb.linearVelocity = rotation * Vector3.forward * speed;
            rb.angularVelocity = Vector3.zero;
            flipping = false;
        }

        /// <summary>A push like a boost for this many seconds, from outside (a boost ring, nitro).</summary>
        public void Kick(float seconds) => kickLeft = Mathf.Max(kickLeft, seconds);

        /// <summary>Held to half speed for this many seconds (a shock in a race).</summary>
        public void Slow(float seconds) => slowLeft = Mathf.Max(slowLeft, seconds);

        /// <summary>Controls dead for this many seconds (a cyberattack).</summary>
        public void Jam(float seconds) => jamLeft = Mathf.Max(jamLeft, seconds);

        /// <summary>How fast the ship is going.</summary>
        public float Speed => rb ? rb.linearVelocity.magnitude : 0f;

        /// <summary>Back to a spot, level and still, at normal hover height, (Training reset).</summary>
        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            rb.position = position;
            rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            kickLeft = slowLeft = jamLeft = 0f;
            flipping = false;
            bank = 0f;
            if (input) input.Clear();
        }

        /// <summary>Distance down to the first solid, unmoving thing (ground, rocks, goal posts), or null if nothing is within reach.</summary>
        float? GroundDistance(Vector3 origin, float reach)
        {
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, reach, ~0, QueryTriggerInteraction.Ignore);
            float? nearest = null;
            for (int i = 0; i < count; i++)
            {
                var body = hits[i].rigidbody;
                if (body != null && !body.isKinematic) continue;
                if (Haze.IsCloud(hits[i].collider)) continue; // clouds aren't ground to hover on
                if (nearest == null || hits[i].distance < nearest) nearest = hits[i].distance;
            }
            return nearest;
        }
        private void UpdateSound()
        {
            engineEmitter.SetParameter(FMODEvents.FIGHTER_PARAM_RPM, 3 * rb.linearVelocity.magnitude);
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
    }
}