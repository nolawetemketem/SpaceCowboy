using System;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>A bot's ship (the Bot Craft prefab): its seat color, the hit flash, and the wreck and return.</summary>
    [RequireComponent(typeof(Damageable), typeof(Rigidbody), typeof(ShipDestruction))]
    public class BotShip : MonoBehaviour
    {
        const float FlashSeconds = 0.08f;

        [Tooltip("Holds the model; it breaks apart when destroyed.")]
        [SerializeField] Transform model;

        /// <summary>The wreck is gone: time to come back.</summary>
        public event Action<BotShip> WreckGone;
        public BotPilot Pilot { get; private set; }
        public Damageable Health => health;

        Damageable health;
        Rigidbody body;
        ShipDestruction destruction;
        Material hull, accent;
        Color hullColor, accentColor;
        float flash;

        void Awake()
        {
            health = GetComponent<Damageable>();
            body = GetComponent<Rigidbody>();
            destruction = GetComponent<ShipDestruction>();
            Pilot = GetComponent<BotPilot>();

            // Each bot gets its own copies, so it can wear its seat's color.
            foreach (var part in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = part.sharedMaterials;
                bool engine = part.name.Contains("Engine");
                if (engine) accent ??= new Material(materials[0]);
                else hull ??= new Material(materials[0]);
                for (int m = 0; m < materials.Length; m++) materials[m] = engine ? accent : hull;
                part.sharedMaterials = materials;
            }

            destruction.Setup(model);
            health.Damaged += (_, _) =>
            {
                flash = health.IsDead ? 0f : FlashSeconds;
                Paint();
            };
            destruction.WreckGone += () => WreckGone?.Invoke(this);
            destruction.Materialized += Paint;
        }

        /// <summary>The hull in this color, the engines a darker shade.</summary>
        public void SetColor(Color color)
        {
            hullColor = color;
            accentColor = Color.Lerp(color, Color.black, 0.4f);
            Paint();
        }

        /// <summary>Go to a spot, facing a point.</summary>
        public void PlaceAt(Vector3 spot, Vector3 lookAt)
        {
            Quaternion rotation = Quaternion.LookRotation(lookAt - spot, Vector3.up);
            body.position = spot;
            body.rotation = rotation;
            transform.SetPositionAndRotation(spot, rotation);
            if (destruction.Wrecked) destruction.Materialize();
            else health.Restore();
        }

        void Update()
        {
            if (flash <= 0f) return;
            flash -= Time.deltaTime;
            if (flash <= 0f) Paint();
        }

        /// <summary>White for a moment when hit; otherwise reddening as health runs out.</summary>
        void Paint()
        {
            float hurt = health.IsDead ? 0f : 1f - health.Health / health.maxHealth;
            if (hull) hull.SetColor("_BaseColor", flash > 0f ? Color.white : Color.Lerp(hullColor, Palette.Blush, hurt));
            if (accent) accent.SetColor("_BaseColor", flash > 0f ? Color.white : accentColor);
        }

        void OnDestroy()
        {
            Destroy(hull);
            Destroy(accent);
        }
    }
}
