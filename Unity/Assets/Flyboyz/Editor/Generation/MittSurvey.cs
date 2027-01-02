using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class MittSurvey
    {
        [MenuItem("Flyboyz/P3/Generate mitt study")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("MittStudy", "Mitt", "proposal_mitt");
        }
    }
}
