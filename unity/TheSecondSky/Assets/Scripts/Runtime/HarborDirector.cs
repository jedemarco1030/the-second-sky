using SecondSky.Core;
using UnityEngine;

namespace SecondSky
{
    public sealed class Npc : MonoBehaviour
    {
        public string displayName = "Nell";
        public float talkRadius = 2.2f;
        public bool canTalk = true;
    }

    /// <summary>Owns story state, the interaction prompt and the Nell conversation.</summary>
    public sealed class HarborDirector : MonoBehaviour
    {
        [SerializeField] private MiraController mira;
        [SerializeField] private Npc nell;
        [SerializeField] private DialogueView view;
        [SerializeField] private float waterfrontHeight = 1.0f;
        [SerializeField] private float waterfrontMinX = 1.5f;

        private readonly HarborStory _story = new();
        private Conversation _talk;

        public HarborStory Story => _story;
        public bool InConversation => _talk != null;

        public void Configure(MiraController player, Npc nellNpc, DialogueView dialogueView)
        {
            mira = player;
            nell = nellNpc;
            view = dialogueView;
        }

        private void Start() => view.SetObjective(_story.Objective);

        private void Update()
        {
            if (mira == null || view == null) return;

            if (!_story.ReachedWaterfront && mira.transform.position.y < waterfrontHeight &&
                mira.transform.position.x > waterfrontMinX)
            {
                _story.MarkWaterfront();
                view.SetObjective(_story.Objective);
            }

            bool interact = mira.Input.InteractPressed();
            if (_talk != null)
            {
                if (interact) Next();
                return;
            }

            bool near = nell != null && nell.canTalk &&
                        Vector3.Distance(Flat(mira.transform.position), Flat(nell.transform.position)) < nell.talkRadius;
            view.SetPrompt(near ? "E  Talk \u00b7 " + nell.displayName : null, near ? nell.transform.position : Vector3.zero);
            if (near && interact) Begin();
        }

        private void Begin()
        {
            _talk = _story.BeginNellTalk();
            mira.Frozen = true;
            Face(mira.transform, nell.transform.position);
            Face(nell.transform, mira.transform.position);
            view.SetPrompt(null, Vector3.zero);
            Next();
        }

        private void Next()
        {
            if (_talk.Advance())
            {
                view.ShowLine(_talk.Current);
                return;
            }
            _talk = null;
            view.HideLine();
            mira.Frozen = false;
            _story.FinishNellTalk();
            view.SetObjective(_story.Objective);
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        private static void Face(Transform who, Vector3 point)
        {
            Vector3 dir = Flat(point - who.position);
            if (dir.sqrMagnitude > 0.001f) who.rotation = Quaternion.LookRotation(dir);
        }
    }
}
