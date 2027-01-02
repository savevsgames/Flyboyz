using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class FarmSurvey
    {
        [MenuItem("Flyboyz/P3/Generate farm study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("FarmStudy", "Farm", "study_farm");
        }
    }
}
