using UnityEngine;

namespace SecondSky
{
    /// <summary>Holds Mira's sword and rapier, sheathed across the back or drawn in the right hand.</summary>
    public sealed class WeaponMount : MonoBehaviour
    {
        [SerializeField] private CharacterRig rig;
        [SerializeField] private Transform[] weapons = new Transform[0];
        [SerializeField] private Vector3 handOffset = new(0f, -0.04f, 0.02f);
        [SerializeField] private Vector3 handEuler = new(80f, 0f, 0f);
        [SerializeField] private Vector3 backOffset = new(0.12f, 0.05f, -0.2f);
        [SerializeField] private Vector3 backEuler = new(0f, 0f, 205f);

        public int Current { get; private set; }
        public bool Drawn { get; private set; }

        public void Configure(CharacterRig characterRig, params Transform[] weaponModels)
        {
            rig = characterRig;
            weapons = weaponModels;
            Apply();
        }

        private void Start() => Apply();

        public void Switch()
        {
            if (weapons.Length == 0) return;
            Current = (Current + 1) % weapons.Length;
            Apply();
        }

        public void SetDrawn(bool drawn)
        {
            Drawn = drawn;
            Apply();
        }

        private void Apply()
        {
            if (rig == null) return;
            var hand = rig.Bone("HandR");
            var chest = rig.Bone("Chest");
            for (int i = 0; i < weapons.Length; i++)
            {
                var weapon = weapons[i];
                if (weapon == null) continue;
                bool active = i == Current;
                weapon.gameObject.SetActive(active);
                if (!active) continue;

                var anchor = Drawn ? hand : chest;
                if (anchor == null) continue;
                weapon.SetParent(anchor, false);
                // Offsets are expressed in character space so they survive whatever joint basis glTFast produced.
                Quaternion characterToAnchor = Quaternion.Inverse(anchor.rotation) * rig.transform.rotation;
                weapon.localPosition = characterToAnchor * (Drawn ? handOffset : backOffset);
                weapon.localRotation = characterToAnchor * Quaternion.Euler(Drawn ? handEuler : backEuler);
            }
        }
    }
}
