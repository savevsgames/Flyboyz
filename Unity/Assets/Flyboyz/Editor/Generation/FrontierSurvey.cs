using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class FrontierSurvey
    {
        [MenuItem("Flyboyz/P3/Generate Proposals")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("Frontiers", "Proposals", "proposal_home", "proposal_club", "proposal_mitt");
        }
    }
}
