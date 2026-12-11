using System;
using UnityEngine;

namespace Groundfire
{

    /// <summary>
    /// One pirate outpost around the Kaamo Club station in space
    /// (2026-12-09, build #308, Jesse: five pirate outposts, each
    /// about 20 m from the Kaamo Club station in space in different
    /// directions, 5,000 hit points each, destructible, each sends
    /// out hostile pirates; destroying all five plus their pirates
    /// awards the Kaamo Club as the player's personal station).
    ///
    /// A static structure, NOT an NPC: no NpcAI (it never moves, never
    /// flies an orbit, never joins a spawner's population). Damage
    /// arrives through the same path as an NPC — the player's primary
    /// raycast finds the collider's VehicleHealth in the parent chain
    /// (VehicleWeapon), missiles home its VehicleHealth (Missile, via
    /// the GameObject overload), and the turret scans it as a hostile
    /// structure (VehicleTurretSystem). 5,000 HP via
    /// VehicleHealth.SetMaxHealth. A world-space health bar (red,
    /// hostile) comes from NpcHealthBars.RegisterOutpost.
    ///
    /// The pirate wing is launched by the manager (KaamoPirateOutposts):
    /// on first hit (OnHit) or when the player closes to
    /// WingLaunchRange — whichever comes first, once per outpost, no
    /// respawns. Death fires VehicleHealth.OnDestroyed once: explosion
    /// FX + sound, health bar unregistered, mesh hidden, collider off,
    /// manager notified (win tracking).
    /// </summary>
    public class KaamoPirateOutpost : MonoBehaviour
    {
        /// <summary>Total hit points, Jesse's number — 5,000 per
        /// outpost, split shield / armour / hull (build #349,
        /// Jesse: the bars deplete shield first, then armour,
        /// then hull). The split preserves the 5,000 total:
        /// 1,250 shield + 1,250 armour + 2,500 hull.</summary>
        public const float MaxHitPoints = 5000f;
        public const float ShieldHitPoints = 1250f;
        public const float ArmourHitPoints = 1250f;
        public const float HullHitPoints = 2500f;

        /// <summary>Outpost mesh scale: the Pirate station mesh is a
        /// 1x1x1 m cube at scale 1, so scale 25 is a 25 m outpost —
        /// clearly smaller than the 140 m Kaamo Club, big enough to
        /// see and hit from 20 m out. Mesh: the Pirate space station
        /// (station_pirates.aem, already staged); no new model.</summary>
        public const float OutpostScale = 25f;

        /// <summary>Outpost index 0-4 (manager order: +X, -X, +Z, -Z, +Y).</summary>
        public int Index { get; private set; }

        /// <summary>True once the wing has launched (range or first hit).</summary>
        public bool WingLaunched { get; private set; }

        /// <summary>True once HP reached 0 (VehicleHealth.Destroyed).</summary>
        public bool IsDestroyed { get { return health != null && health.Destroyed; } }

        public float CurrentHealth { get { return health != null ? health.Health : 0f; } }

        public float CurrentMaxHealth { get { return health != null ? health.MaxHealth : MaxHitPoints; } }

        private VehicleHealth health;
        private GameObject meshRoot;
        private BoxCollider hitCollider;
        private KaamoPirateOutposts manager;
        private bool deathHandled;

        /// <summary>Builds the outpost at a world position: Pirate
        /// station mesh (base + emissive, Pirate materials), a 25 m
        /// box collider for the weapon raycasts, and a 5,000 HP
        /// VehicleHealth. Called by the manager; not a prefab.</summary>
        public void Setup(int index, Vector3 worldPosition, KaamoPirateOutposts owner)
        {
            Index = index;
            manager = owner;
            transform.position = worldPosition;
            transform.rotation = Quaternion.identity;

            meshRoot = new GameObject("Mesh");
            meshRoot.transform.SetParent(transform, false);
            meshRoot.transform.localPosition = Vector3.zero;
            meshRoot.transform.localRotation = Quaternion.identity;
            meshRoot.transform.localScale = Vector3.one * OutpostScale;

            Mesh baseMesh = Resources.Load<Mesh>("Stations/PirateStation");
            if (baseMesh != null)
            {
                GameObject baseGO = new GameObject("Base");
                baseGO.transform.SetParent(meshRoot.transform, false);
                baseGO.transform.localPosition = Vector3.zero;
                baseGO.transform.localRotation = Quaternion.identity;
                baseGO.transform.localScale = Vector3.one;
                MeshFilter baseFilter = baseGO.AddComponent<MeshFilter>();
                baseFilter.sharedMesh = baseMesh;
                MeshRenderer baseRenderer = baseGO.AddComponent<MeshRenderer>();
                baseRenderer.sharedMaterial = StationMaterials.PirateStationBase;
            }

            Mesh emissiveMesh = Resources.Load<Mesh>("Stations/PirateStation_Emissive");
            if (emissiveMesh != null)
            {
                GameObject emissiveGO = new GameObject("Emissive");
                emissiveGO.transform.SetParent(meshRoot.transform, false);
                emissiveGO.transform.localPosition = Vector3.zero;
                emissiveGO.transform.localRotation = Quaternion.identity;
                emissiveGO.transform.localScale = Vector3.one;
                MeshFilter emissiveFilter = emissiveGO.AddComponent<MeshFilter>();
                emissiveFilter.sharedMesh = emissiveMesh;
                MeshRenderer emissiveRenderer = emissiveGO.AddComponent<MeshRenderer>();
                emissiveRenderer.sharedMaterial = StationMaterials.PirateStationEmissive;
            }

            // Box collider sized to the mesh (25 m cube): the primary
            // raycast hits this, and GetComponentInParent finds the
            // VehicleHealth below. The station meshes carry no collider
            // of their own (SpaceEnvironment destroys them), so this is
            // the only hit surface — nothing else on the outpost can
            // swallow a shot.
            hitCollider = gameObject.AddComponent<BoxCollider>();
            hitCollider.size = Vector3.one * OutpostScale;
            hitCollider.center = Vector3.zero;
            hitCollider.isTrigger = false;

            health = gameObject.AddComponent<VehicleHealth>();
            health.IsPlayer = false;
            health.SetMaxHealth(HullHitPoints, true);
            // Shield/armour pools (build #349): without these the
            // outpost's shield and armour bars sat empty and only
            // the hull bar moved. Damage drains shield -> armour
            // -> hull in VehicleHealth.ApplyDamage, and
            // NpcHealthBars reads each pool, so the three bars
            // deplete in that order.
            health.SetPools(ShieldHitPoints, ArmourHitPoints, true);
            health.OnHit += OnDamaged;
            health.OnDestroyed += OnDestroyed;

            NpcHealthBars.RegisterOutpost(transform, health);
        }

        /// <summary>First hit (any weapon): launch the wing now if it
        /// has not launched yet (the range trigger is the manager's
        /// Update). A hit on an already-dead outpost never launches.</summary>
        private void OnDamaged(float amount)
        {
            if (IsDestroyed)
            {
                return;
            }
            if (!WingLaunched && manager != null)
            {
                manager.LaunchWing(this);
            }
        }

        /// <summary>Marks the wing launched. The manager spawns the
        /// pirates; this only records the state so it launches once.</summary>
        public void MarkWingLaunched()
        {
            WingLaunched = true;
        }

        private void OnDestroyed()
        {
            if (deathHandled)
            {
                return;
            }
            deathHandled = true;

            RaiderExplosionFX.Spawn(transform.position);
            AudioManager.PlayExplosion();
            NpcHealthBars.UnregisterOutpost(transform);

            // Dead outpost: no mesh, no hit surface, no more damage.
            // The GameObject stays (the manager still counts it) but
            // is inert — the same shape as a destroyed NPC's husk.
            if (meshRoot != null)
            {
                meshRoot.SetActive(false);
            }
            if (hitCollider != null)
            {
                hitCollider.enabled = false;
            }
            if (manager != null)
            {
                manager.OnOutpostDestroyed(this);
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHit -= OnDamaged;
                health.OnDestroyed -= OnDestroyed;
            }
            if (!deathHandled)
            {
                NpcHealthBars.UnregisterOutpost(transform);
            }
        }
    }

}