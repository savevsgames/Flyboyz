using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class VeteranSurvey
    {
        [MenuItem("Flyboyz/P3/Generate veteran exit")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("VeteranRooms", "Veteran", "serum_lab", "hangar");
        }
    }
}
