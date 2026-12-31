using UnityEngine;

namespace SecondSky
{
    /// <summary>Builds the runtime-only UI before any other component's Start runs.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class HarborBootstrap : MonoBehaviour
    {
        public Camera sceneCamera;
        public DialogueView view;
        public HarborDirector director;
        public MiraController mira;
        public FollowCamera follow;
        public Npc nell;
        public WeaponMount weapons;
        public SkyBackdrop backdrop;

        private bool _ready;

        private void Awake() => Setup();

        public void Setup()
        {
            if (_ready) return;
            _ready = true;
            view.Build(sceneCamera);
        }
    }
}
