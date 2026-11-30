// Groundfire — world bounds warning (DESIGN.md §1).
// Shows the HUD warning "Turn back — edge of the Dustlands" past 950 m.
// The clamp itself (|x|,|z| <= 980) lives in VehicleController (W2) —
// this script only warns, it never moves the vehicle.
using UnityEngine;

namespace Groundfire
{
    public class WorldBounds : MonoBehaviour
    {
        private float warnTimer;

        private void Update()
        {
            Transform target = PlayerTransform();
            if (target == null)
            {
                return;
            }
            // 2026-11-29 jump gate: the player is 8 km out in space
            // — the ground-world edge warning does not apply there.
            if (JumpGateSystem.IsInSpace)
            {
                return;
            }
            Vector3 p = target.position;
            float d = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
            if (d <= WorldData.WarningDistance)
            {
                return;
            }
            warnTimer -= Time.deltaTime;
            if (warnTimer > 0f)
            {
                return;
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Turn back — edge of the Dustlands", 2f);
            }
            warnTimer = 2f;
        }

        private Transform PlayerTransform()
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                return GameManager.Instance.PlayerVehicle.transform;
            }
            if (Camera.main != null)
            {
                return Camera.main.transform;
            }
            return null;
        }
    }
}
