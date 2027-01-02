using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class AtriumSigns
    {
        [MenuItem("Flyboyz/P3/Generate Beacons")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("Beacons", "Beacons", "atrium_signs");
        }
    }
}
