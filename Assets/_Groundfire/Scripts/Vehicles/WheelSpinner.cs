// 2026-12-04 build #95 (Jesse): "Every vehicle that has wheels, it should
// appear that the wheels are spinning when the vehicle is driving."
//
// WheelInfo marks one spinning wheel (a pivot whose local X axis is the
// wheel axle); WheelSpinner rotates every WheelInfo under the vehicle
// while it is DRIVING (ground mode, moving). Rotation is about the axle,
// angular velocity = ground speed / wheel radius, forward when driving
// forward, backward when reversing. Wheels do NOT spin while flying,
// diving, or parked. Front-wheel steering is NOT part of this build.
//
// Speed comes from the transform delta (not VehicleController.Speed):
// NPCs are moved directly by NpcAI (position += direction * speed * dt)
// and never update the controller's Speed, so the controller value
// would read zero for them. The delta also covers the player, the
// autopilot and hill-jump airtime (IsFlying stays false in a jump, so
// the wheels keep spinning in the air — realistic).
//
// Direction: the axle is local +X and forward is +Z, so forward driving
// needs positive rotation about +X (the top of the wheel moves toward
// +Z). Verified: rotating (0, R, 0) about +X by a small positive angle
// moves it toward +Z (z' = R sin(angle) > 0).
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Marker on one wheel pivot. Radius is in BASE metres (mesh units
    /// times the Body scale, set by the builder); the spinner multiplies
    /// by the vehicle root's scale at runtime so a Model Settings
    /// rescale stays correct.
    /// </summary>
    public class WheelInfo : MonoBehaviour
    {
        public float Radius = 0.35f;
    }

    /// <summary>
    /// Spins every WheelInfo under this vehicle while it is driving.
    /// Added by VehicleBuilder.AttachCommonComponents only when the
    /// vehicle actually has wheels (no WheelInfo = no spinner).
    /// </summary>
    public class WheelSpinner : MonoBehaviour
    {
        // Teleport guard: a jump / Kahdor / gate move is far faster than
        // any drive (top ground speed is ~50 m/s); treat it as a
        // teleport, reset the reference position and do not spin.
        private const float TeleportSpeed = 80f;
        // Below this ground speed the vehicle is parked: no spin.
        private const float ParkedSpeed = 0.02f;
        private const float TwoPi = Mathf.PI * 2f;

        private VehicleController _controller;
        private WheelInfo[] _wheels;
        private Transform[] _wheelTransforms;
        private float[] _angles;
        private Vector3 _prevPos;
        private bool _hasPrev;

        private void Awake()
        {
            _controller = GetComponent<VehicleController>();
            FindWheels();
            _prevPos = transform.position;
            _hasPrev = true;
        }

        private void FindWheels()
        {
            _wheels = GetComponentsInChildren<WheelInfo>(true);
            if (_wheels == null || _wheels.Length == 0)
            {
                _wheelTransforms = new Transform[0];
                _angles = new float[0];
                return;
            }
            _wheelTransforms = new Transform[_wheels.Length];
            _angles = new float[_wheels.Length];
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheelTransforms[i] = _wheels[i].transform;
                _angles[i] = 0f;
            }
        }

        private void Update()
        {
            if (_wheels == null || _wheels.Length == 0)
            {
                // Wheels added after Awake (should not happen — the
                // builder adds them before this component) — re-scan
                // once; if there are still none, there is nothing to spin.
                FindWheels();
                if (_wheels == null || _wheels.Length == 0)
                {
                    _prevPos = transform.position;
                    return;
                }
            }
            if (_controller == null)
            {
                _controller = GetComponent<VehicleController>();
            }

            Vector3 pos = transform.position;
            if (!_hasPrev)
            {
                _prevPos = pos;
                _hasPrev = true;
                return;
            }
            float dt = Time.deltaTime;
            Vector3 delta = pos - _prevPos;
            _prevPos = pos;
            if (dt <= 0f)
            {
                return;
            }

            // Signed ground speed along the vehicle's forward axis.
            float speed = Vector3.Dot(delta, transform.forward) / dt;
            if (Mathf.Abs(speed) > TeleportSpeed)
            {
                return;
            }
            // Flying / diving: wheels do not spin (the vehicle is not
            // driving). No controller (should not happen for a drivable
            // vehicle) means ground mode: spin on speed alone.
            if (_controller != null && (_controller.IsFlying || _controller.IsDiving))
            {
                return;
            }
            if (Mathf.Abs(speed) < ParkedSpeed)
            {
                return;
            }

            // Wheel radius in world metres: base radius times the
            // vehicle root's current scale (Model Settings rescale).
            float rootScale = transform.lossyScale.x;
            if (rootScale <= 0f)
            {
                rootScale = 1f;
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                float radiusWorld = _wheels[i].Radius * rootScale;
                if (radiusWorld <= 0.001f)
                {
                    continue;
                }
                _angles[i] += speed * dt / radiusWorld;
                if (_angles[i] >= TwoPi || _angles[i] <= -TwoPi)
                {
                    _angles[i] = Mathf.Repeat(_angles[i], TwoPi);
                }
                _wheelTransforms[i].localRotation =
                    Quaternion.AngleAxis(_angles[i] * Mathf.Rad2Deg, Vector3.right);
            }
        }
    }
}
