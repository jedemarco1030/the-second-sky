using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondSky
{
    /// <summary>Keyboard and gamepad bindings, plus an override hook used by the recording autopilot.</summary>
    public sealed class HarborInput : System.IDisposable
    {
        public readonly InputAction Move = new("Move", InputActionType.Value);
        public readonly InputAction Interact = new("Interact", InputActionType.Button);
        public readonly InputAction SwitchWeapon = new("SwitchWeapon", InputActionType.Button);
        public readonly InputAction ToggleWeapon = new("ToggleWeapon", InputActionType.Button);

        public System.Func<Vector2> MoveOverride;
        public bool InteractQueued, SwitchQueued, ToggleQueued;

        public HarborInput()
        {
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            Interact.AddBinding("<Keyboard>/e");
            Interact.AddBinding("<Keyboard>/enter");
            Interact.AddBinding("<Keyboard>/space");
            Interact.AddBinding("<Gamepad>/buttonSouth");

            SwitchWeapon.AddBinding("<Keyboard>/q");
            SwitchWeapon.AddBinding("<Gamepad>/buttonWest");

            ToggleWeapon.AddBinding("<Keyboard>/f");
            ToggleWeapon.AddBinding("<Gamepad>/buttonNorth");

            Move.Enable();
            Interact.Enable();
            SwitchWeapon.Enable();
            ToggleWeapon.Enable();
        }

        public Vector2 ReadMove() => MoveOverride?.Invoke() ?? Move.ReadValue<Vector2>();
        public bool InteractPressed() => Consume(ref InteractQueued) | Interact.WasPressedThisFrame();
        public bool SwitchPressed() => Consume(ref SwitchQueued) | SwitchWeapon.WasPressedThisFrame();
        public bool TogglePressed() => Consume(ref ToggleQueued) | ToggleWeapon.WasPressedThisFrame();

        private static bool Consume(ref bool flag)
        {
            bool value = flag;
            flag = false;
            return value;
        }

        public void Dispose()
        {
            Move.Dispose();
            Interact.Dispose();
            SwitchWeapon.Dispose();
            ToggleWeapon.Dispose();
        }
    }
}
