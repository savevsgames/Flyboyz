using UnityEngine;

namespace Flyboyz.Runtime
{
    /// <summary>The character that shows the Mantis fight. Presentation supplies it, and the fight never depends on it.</summary>
    public interface IMantisBody
    {
        /// <summary>His right eye, which the fight colors as a cue and turns dark at the end.</summary>
        Renderer RightEye { get; }

        void Show(MantisEncounter encounter);
    }
}
