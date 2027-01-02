using System;
using System.IO;
using UnityEngine;

namespace Flyboyz.Presentation.Characters.Editor
{
    /// <summary>The parts of Art/Characters/export/Kid.json that the import needs. Other fields are ignored.</summary>
    [Serializable]
    public sealed class CharacterManifest
    {
        public string[] loops;
        public MaterialEntry[] materials;
        public string[] bones;
        public float[] hover_body_size_w_d_h;

        /// <summary>Soles below PlayerRoot when he stands.</summary>
        public float floor;

        /// <summary>Looping clips that keep a boot on the floor throughout.</summary>
        public string[] on_floor;

        [Serializable]
        public sealed class MaterialEntry
        {
            public string name;
            public float[] rgba;
            public float roughness;
        }

        public static CharacterManifest Load(string character)
        {
            string path = Path.Combine(Application.dataPath, "../../Art/Characters/export", character + ".json");
            return JsonUtility.FromJson<CharacterManifest>(File.ReadAllText(path));
        }
    }
}
