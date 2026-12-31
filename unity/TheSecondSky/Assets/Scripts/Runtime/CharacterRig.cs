using System.Collections.Generic;
using SecondSky.Core;
using UnityEngine;

namespace SecondSky
{
    /// <summary>
    /// Drives the shared Blender rig (Root, Chest, Head, ArmL/R, LegL/R, KneeL/R ...) from a
    /// procedural <see cref="Pose"/>. Rotations are applied about the character's own right and
    /// forward axes, so the result does not depend on how glTFast oriented each joint.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        [SerializeField] private Transform model;

        private readonly Dictionary<string, Transform> _bones = new();
        private readonly Dictionary<Transform, Quaternion> _rest = new();
        private readonly WalkCycle _cycle = new();
        private Vector3 _modelRest;
        private float _speed;

        public Transform Model => model;
        public bool IsRigged => _bones.ContainsKey("Chest") && _bones.ContainsKey("LegL");

        public void Bind(Transform modelRoot)
        {
            model = modelRoot;
            Cache();
        }

        public Transform Bone(string boneName) =>
            _bones.Count == 0 && model != null ? Cache().Bone(boneName) :
            _bones.TryGetValue(boneName, out var bone) ? bone : null;

        public void SetSpeed(float metresPerSecond) => _speed = metresPerSecond;

        private void Awake()
        {
            if (model != null) Cache();
        }

        private CharacterRig Cache()
        {
            _bones.Clear();
            _rest.Clear();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                _bones.TryAdd(t.name, t);
            foreach (var bone in _bones.Values)
                _rest[bone] = Quaternion.Inverse(transform.rotation) * bone.rotation;
            _modelRest = model.localPosition;
            return this;
        }

        private void LateUpdate()
        {
            if (model == null) return;
            var pose = _cycle.Advance(_speed, Time.deltaTime, Time.time + GetInstanceID() * 0.37f);
            model.localPosition = _modelRest + Vector3.up * pose.Bob;
            if (!IsRigged) return;

            Pitch("Chest", pose.Chest);
            Pitch("Head", pose.Chest + pose.Head);
            Pitch("LegL", -pose.LegL);
            Pitch("LegR", -pose.LegR);
            Pitch("KneeL", -pose.LegL + pose.KneeL);
            Pitch("KneeR", -pose.LegR + pose.KneeR);
            Arm("ArmL", pose.Chest - pose.ArmL, -pose.ArmSpread);
            Arm("ArmR", pose.Chest - pose.ArmR, pose.ArmSpread);
        }

        private void Pitch(string boneName, float degrees)
        {
            if (!_bones.TryGetValue(boneName, out var bone)) return;
            bone.rotation = Quaternion.AngleAxis(degrees, transform.right) * transform.rotation * _rest[bone];
        }

        private void Arm(string boneName, float pitch, float roll)
        {
            if (!_bones.TryGetValue(boneName, out var bone)) return;
            bone.rotation = Quaternion.AngleAxis(roll, transform.forward) *
                            Quaternion.AngleAxis(pitch, transform.right) * transform.rotation * _rest[bone];
        }
    }
}
