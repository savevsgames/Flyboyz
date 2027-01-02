using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class MillSurvey
    {
        [MenuItem("Flyboyz/P3/Generate mill study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("MillStudy", "Mill", "study_mill");
        }
    }
}
