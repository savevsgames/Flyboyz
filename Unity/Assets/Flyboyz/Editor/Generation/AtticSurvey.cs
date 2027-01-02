using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class AtticSurvey
    {
        [MenuItem("Flyboyz/P3/Generate family attic")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("AtticStudy", "Attic", "study_attic");
        }
    }
}
