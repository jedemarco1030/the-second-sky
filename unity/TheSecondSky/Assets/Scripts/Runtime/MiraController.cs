using SecondSky.Core;
using UnityEngine;

namespace SecondSky
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MiraController : MonoBehaviour
    {
        [SerializeField] private CharacterRig rig;
        [SerializeField] private WeaponMount weapons;
        [SerializeField] private FollowCamera followCamera;

        private CharacterController _body;
        private float _heading;
        private float _verticalSpeed;
        private Vector3 _velocity;

        public HarborInput Input { get; private set; }
        public bool Frozen { get; set; }
        public float Speed => new Vector3(_velocity.x, 0f, _velocity.z).magnitude;

        public void Configure(CharacterRig characterRig, WeaponMount mount, FollowCamera cam)
        {
            rig = characterRig;
            weapons = mount;
            followCamera = cam;
        }

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _heading = transform.eulerAngles.y;
            Input = new HarborInput();
        }

        private void OnDestroy() => Input?.Dispose();

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector2 stick = Frozen ? Vector2.zero : Input.ReadMove();
            float yaw = followCamera != null ? followCamera.Yaw : 0f;
            var (dx, dz) = Movement.CameraRelative(stick.x, stick.y, yaw);
            var wish = new Vector3(dx, 0f, dz) * Movement.WalkSpeed;

            _velocity.x = Movement.Damp(_velocity.x, wish.x, 14f, dt);
            _velocity.z = Movement.Damp(_velocity.z, wish.z, 14f, dt);

            if (wish.sqrMagnitude > 0.01f)
                _heading = Movement.TurnToward(_heading, Movement.HeadingOf(dx, dz), Movement.TurnRate * dt);
            transform.rotation = Quaternion.Euler(0f, _heading, 0f);

            _verticalSpeed = _body.isGrounded ? -2f : _verticalSpeed - 20f * dt;
            _body.Move(new Vector3(_velocity.x, _verticalSpeed, _velocity.z) * dt);

            if (rig != null) rig.SetSpeed(Speed);

            if (!Frozen && weapons != null)
            {
                if (Input.TogglePressed()) weapons.SetDrawn(!weapons.Drawn);
                if (Input.SwitchPressed()) weapons.Switch();
            }
        }
    }
}
