using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class LiftSurvey
    {
        [MenuItem("Flyboyz/P3/Generate lift study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("LiftStudy", "Lift", "study_lift");
        }
    }
}
