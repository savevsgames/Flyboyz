using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class WardSurvey
    {
        [MenuItem("Flyboyz/P3/Generate ward study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("WardStudy", "Ward", "study_ward");
        }
    }
}
