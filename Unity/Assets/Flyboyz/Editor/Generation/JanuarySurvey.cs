using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class JanuarySurvey
    {
        [MenuItem("Flyboyz/P3/Generate January")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("JanuarySites", "January", "study_bench", "study_floor", "study_duel", "study_ranks", "study_fields", "study_mill");
        }
    }
}
