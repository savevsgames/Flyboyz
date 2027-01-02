using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class StallSurvey
    {
        [MenuItem("Flyboyz/P3/Generate stall study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("StallStudy", "Stall", "study_stall");
        }
    }
}
