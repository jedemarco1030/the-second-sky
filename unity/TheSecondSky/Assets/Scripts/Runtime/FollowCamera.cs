using SecondSky.Core;
using UnityEngine;

namespace SecondSky
{
    /// <summary>
    /// Fixed-angle orthographic follow camera matching the Godot harbor rig.
    /// Godot rotation (-35, 15, 0) with -Z forward becomes Unity (35, -15, 0) once Z is mirrored,
    /// and Godot's Camera3D.size (full height, 10) becomes orthographicSize 5.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        public const float Pitch = 35f;
        public const float DefaultYaw = -15f;
        public const float GodotSize = 10f;

        [SerializeField] private Transform target;
        [SerializeField] private float yaw = DefaultYaw;
        [SerializeField] private float distance = 40f;
        public const float GodotFocusHeight = 1.68f;

        [SerializeField] private Vector3 focusOffset = new(0f, GodotFocusHeight, 0f);
        [SerializeField] private float sharpness = 6f;
        [SerializeField] private Vector2 boundsMin = new(-15f, -2f);
        [SerializeField] private Vector2 boundsMax = new(12f, 1.5f);

        private Vector3 _focus;

        public float Yaw => yaw;
        public Vector3 Focus => _focus;

        public void Configure(Transform follow, Vector2 min, Vector2 max)
        {
            target = follow;
            boundsMin = min;
            boundsMax = max;
            Snap();
        }

        private void Awake()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GodotSize * 0.5f;
            Snap();
        }

        public void Snap()
        {
            if (target == null) return;
            _focus = Clamp(target.position + focusOffset);
            Place();
        }

        public void LookAtPoint(Vector3 focus)
        {
            _focus = focus;
            Place();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 goal = Clamp(target.position + focusOffset);
            float dt = Time.deltaTime;
            _focus = new Vector3(
                Movement.Damp(_focus.x, goal.x, sharpness, dt),
                Movement.Damp(_focus.y, goal.y, sharpness, dt),
                Movement.Damp(_focus.z, goal.z, sharpness, dt));
            Place();
        }

        private Vector3 Clamp(Vector3 p) =>
            new(Mathf.Clamp(p.x, boundsMin.x, boundsMax.x), p.y, Mathf.Clamp(p.z, boundsMin.y, boundsMax.y));

        private void Place()
        {
            var rotation = Quaternion.Euler(Pitch, yaw, 0f);
            transform.SetPositionAndRotation(_focus - rotation * Vector3.forward * distance, rotation);
        }
    }
}
