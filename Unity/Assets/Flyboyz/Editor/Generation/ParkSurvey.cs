using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class ParkSurvey
    {
        [MenuItem("Flyboyz/P3/Generate Surface")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("Park", "Surface", "park", "park_lids");
        }
    }
}
