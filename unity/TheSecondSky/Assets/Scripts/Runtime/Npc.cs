using UnityEngine;

namespace SecondSky
{
    /// <summary>A harbor character Mira can approach. Lives in its own file so Unity can serialize it in scenes.</summary>
    public sealed class Npc : MonoBehaviour
    {
        public string displayName = "Nell";
        public float talkRadius = 2.2f;
        public bool canTalk = true;
    }
}
