// Groundfire — Void planet storm (2026-12-05, build #154 — Jesse:
// "it should always be dark on Void Planet... and stormy with
// purple lightning bolts coming down from a stormy cloudy sky").
//
// The storm lives on the Void PLANET surface only: purple
// lightning bolts strike down from the low cloud layer to the
// terrain near the player, with a purple light flash. Visual +
// flash ONLY — no damage, no gameplay effect, no sound (no
// thunder clip exists and none was asked for). Strikes land
// 120–250 m from the player, never on the player, every 8–20 s
// at random. The bolt is a jagged LineRenderer from the cloud
// base (y ≈ 160 m, the low cloud layer) to the terrain; the flash
// is a purple PointLight at the strike point that flickers with
// the bolt and dies with it.
//
// Gating: the storm only runs while the current world is Void AND
// the player is out of space (Void space has no storm — the sky
// there is the space rendering). Created once by Ensure() from
// WorldTheme.Apply; Update hides the bolt + flash whenever the
// gate closes, so travelling away and back just resumes it.
using UnityEngine;

namespace Groundfire
{
    internal class VoidStorm : MonoBehaviour
    {
        // Strike every 8–20 s at random (Jesse: periodic strikes;
        // no existing weather interval to follow).
        private const float MinStrikeIntervalSeconds = 8f;
        private const float MaxStrikeIntervalSeconds = 20f;

        // Strikes land 120–250 m from the player — close enough to
        // see clearly, never on the player.
        private const float MinStrikeDistance = 120f;
        private const float MaxStrikeDistance = 250f;

        // The low cloud layer sits at y 150–200 (TownBuilder
        // BuildClouds); bolts start at its base.
        private const float CloudBaseY = 160f;

        // Bolt: 7 points, jagged +/-7 m. Visible in two flicker
        // windows (0–0.07 s and 0.12–0.24 s), then gone.
        private const int BoltPointCount = 7;
        private const float BoltJitter = 7f;
        private const float BoltWidth = 0.55f;
        private const float BoltFirstWindowSeconds = 0.07f;
        private const float BoltSecondWindowStartSeconds = 0.12f;
        private const float BoltLifetimeSeconds = 0.24f;

        // Flash: purple-white PointLight at the strike point, range
        // 220 m. Intensity 80 is a first-pass value in the
        // project's point light convention (DiveLights fill 40 at
        // 14 m) — judge it on the phone; the const is the tuning
        // knob. 2026-12-06 (build #181 — bright purple-pink sky):
        // the bolt was pure violet (0.72, 0.30, 1.00) against dark
        // storm clouds (RGB distance 1.07); against the new bright
        // pink clouds (0.90, 0.45, 0.75) it read DARKER than its
        // background (lum 0.44 vs 0.57, distance 0.34), so the
        // bolt is now pale lavender-white (1.00, 0.85, 1.00, lum
        // 0.89, distance 0.48) — still purple-tinted, but brighter
        // than the clouds it strikes through. The flash light takes
        // the same colour.
        private static readonly Color BoltColor = new Color(1.00f, 0.85f, 1.00f);
        private const float FlashIntensity = 80f;
        private const float FlashRange = 220f;

        private static VoidStorm instance;

        private LineRenderer bolt;
        private Light flash;
        private float nextStrikeTime;
        private float strikeStartTime;

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("VoidStorm");
            instance = go.AddComponent<VoidStorm>();
            instance.BuildBoltAndFlash();
        }

        private void BuildBoltAndFlash()
        {
            // First strike a few seconds after the storm starts,
            // not on the very first frame (the loading screen).
            nextStrikeTime = Time.time + Random.Range(4f, 10f);

            GameObject boltObject = new GameObject("VoidLightningBolt");
            boltObject.transform.SetParent(transform, false);
            bolt = boltObject.AddComponent<LineRenderer>();
            bolt.positionCount = BoltPointCount;
            bolt.startWidth = BoltWidth;
            bolt.endWidth = BoltWidth;
            bolt.useWorldSpace = true;
            bolt.enabled = false;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader != null)
            {
                Material boltMat = new Material(shader);
                boltMat.SetColor("_BaseColor", BoltColor);
                bolt.material = boltMat;
            }

            GameObject flashObject = new GameObject("VoidLightningFlash");
            flashObject.transform.SetParent(transform, false);
            flash = flashObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = BoltColor;
            flash.range = FlashRange;
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
        }

        private void Update()
        {
            bool stormActive = WorldTheme.CurrentWorld == WorldId.Void
                && !JumpGateSystem.IsInSpace
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null;
            if (!stormActive)
            {
                HideBoltAndFlash();
                return;
            }
            if (Time.time >= nextStrikeTime && !bolt.enabled && flash.intensity <= 0f)
            {
                Strike();
            }
            if (bolt.enabled || flash.intensity > 0f)
            {
                float t = Time.time - strikeStartTime;
                bool visible = t < BoltFirstWindowSeconds
                    || (t >= BoltSecondWindowStartSeconds && t < BoltLifetimeSeconds);
                bolt.enabled = visible;
                flash.intensity = visible ? FlashIntensity : 0f;
                if (t >= BoltLifetimeSeconds)
                {
                    HideBoltAndFlash();
                    nextStrikeTime = Time.time + Random.Range(MinStrikeIntervalSeconds, MaxStrikeIntervalSeconds);
                }
            }
        }

        private void Strike()
        {
            Vector3 playerPos = GameManager.Instance.PlayerVehicle.transform.position;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(MinStrikeDistance, MaxStrikeDistance);
            float x = playerPos.x + Mathf.Cos(angle) * dist;
            float z = playerPos.z + Mathf.Sin(angle) * dist;
            float groundY = TerrainGenerator.SampleHeight(x, z);
            Vector3 top = new Vector3(x, CloudBaseY, z);
            Vector3 bottom = new Vector3(x, groundY, z);
            Vector3[] points = new Vector3[BoltPointCount];
            for (int i = 0; i < BoltPointCount; i++)
            {
                float f = (float)i / (BoltPointCount - 1);
                Vector3 p = Vector3.Lerp(top, bottom, f);
                if (i > 0 && i < BoltPointCount - 1)
                {
                    p.x += Random.Range(-BoltJitter, BoltJitter);
                    p.z += Random.Range(-BoltJitter, BoltJitter);
                }
                points[i] = p;
            }
            bolt.SetPositions(points);
            flash.transform.position = bottom;
            strikeStartTime = Time.time;
            bolt.enabled = true;
            flash.intensity = FlashIntensity;
        }

        private void HideBoltAndFlash()
        {
            if (bolt != null)
            {
                bolt.enabled = false;
            }
            if (flash != null)
            {
                flash.intensity = 0f;
            }
        }
    }
}
