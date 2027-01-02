using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class CutawaySurvey
    {
        [MenuItem("Flyboyz/P3/Generate enemy cutaway")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("CutawayStudy", "Cutaway", "study_ranks");
        }
    }
}
