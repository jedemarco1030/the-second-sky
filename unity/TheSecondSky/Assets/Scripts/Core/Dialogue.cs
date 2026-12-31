using System.Collections.Generic;

namespace SecondSky.Core
{
    public readonly struct Line
    {
        public readonly string Speaker;
        public readonly string Text;

        public Line(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }
    }

    public sealed class Conversation
    {
        private readonly IReadOnlyList<Line> _lines;
        private int _index = -1;

        public Conversation(IReadOnlyList<Line> lines) => _lines = lines;

        public bool IsFinished => _index >= _lines.Count;
        public Line Current => _lines[_index];

        /// <summary>Moves to the next line; returns false once the conversation has ended.</summary>
        public bool Advance()
        {
            if (_index < _lines.Count) _index++;
            return !IsFinished;
        }
    }

    /// <summary>Port Calloway story state, carried over verbatim from scripts/harbor.gd.</summary>
    public sealed class HarborStory
    {
        public const string ObjectiveStart = "Take the stairs down to the waterfront.";
        public const string ObjectiveFindNell = "Find Nell by the pier. Her radio is crackling.";
        public const string ObjectiveSeawall = "Find Tovan at the west seawall.";

        public static readonly Line[] FirstTalk =
        {
            new("Nell", "Mira! Mind the cable. I finally got the harbor band to stop hissing."),
            new("Radio", "...this is Gull Point Light... lamp is failing... the water is rising where it shouldn't..."),
            new("Mira", "Gull Point? That lighthouse has been dark since the moon cracked."),
            new("Nell", "That's what I thought. But the signal isn't coming from the point. It's coming from under the tide line."),
            new("Nell", "Something out there just came back up. Get Tovan. At first light, we go and look."),
        };

        public static readonly Line[] RepeatTalk =
        {
            new("Nell", "Still repeating. Same three words, over and over: lamp, failing, rising."),
            new("Nell", "Tovan knows the old seawall better than anyone. Tell him the light is calling."),
        };

        public bool ReachedWaterfront { get; private set; }
        public bool TalkedToNell { get; private set; }

        public string Objective =>
            TalkedToNell ? ObjectiveSeawall : ReachedWaterfront ? ObjectiveFindNell : ObjectiveStart;

        public void MarkWaterfront() => ReachedWaterfront = true;

        public Conversation BeginNellTalk() => new(TalkedToNell ? RepeatTalk : FirstTalk);

        public void FinishNellTalk()
        {
            ReachedWaterfront = true;
            TalkedToNell = true;
        }
    }
}
