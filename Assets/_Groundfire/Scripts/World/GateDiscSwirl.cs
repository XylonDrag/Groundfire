// Groundfire — gate disc swirl (2026-12-05, build #154 — Jesse:
// "make ALL of the jumpgates have an animated swirl lighting
// effect — but keep their looks and colors").
//
// The disc's picture is NOT rotationally symmetric — the ring arcs
// at the rim and the emblem plaque at the top must stay where they
// are — so a continuous spin would swing the ring around the gate
// and read as a bug. The disc therefore twists gently back and
// forth instead: +/-8 deg about its own normal (local Z), one full
// twist every ~7 s, so the spiral arms in the middle of the picture
// wind and unwind while the ring at the rim only sways a little
// and the picture returns to its exact rest pose twice per cycle.
// Same mechanism as the Kahdor portal's spiral disc (in-plane
// rotation about the disc normal), slower and oscillating because
// the gate picture has to keep its orientation. The #152 alpha
// pulse is untouched — the swirl is motion on top of it — and the
// disc's colours and image are never re-tinted, re-cropped or
// replaced: this component touches only the disc's rotation.
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Swirls a jump-gate energy disc (2026-12-05, build #154).
    /// Attach to the disc GameObject; rotates it about its own
    /// normal in a slow oscillation. No per-gate state to save.
    /// </summary>
    internal class GateDiscSwirl : MonoBehaviour
    {
        // +/-8 deg — the ring arcs at the rim sway ~2 m at the
        // 17 m rim, the vortex arms in the middle twist visibly,
        // and the picture never leaves its rest orientation.
        private const float SwirlAmplitudeDegrees = 8f;

        // ~0.9 rad/s — one full twist every ~7 s. Slow and
        // stately: the gates are calm energy, not the Kahdor
        // portal's 120 deg/s vortex.
        private const float SwirlSpeed = 0.9f;

        private float phase;

        public static void Attach(GameObject disc)
        {
            GateDiscSwirl swirl = disc.AddComponent<GateDiscSwirl>();
            // Each gate twists on its own phase, so the gates do
            // not all move in lockstep. Deterministic from the
            // disc's world position (no Random state to depend on).
            Vector3 p = disc.transform.position;
            swirl.phase = p.x * 0.01f + p.z * 0.013f;
        }

        private void Update()
        {
            float angle = SwirlAmplitudeDegrees * Mathf.Sin(Time.time * SwirlSpeed + phase);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
