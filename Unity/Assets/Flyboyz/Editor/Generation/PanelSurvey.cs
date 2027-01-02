using UnityEditor;

namespace Flyboyz.Editor.Generation
{
    public static class PanelSurvey
    {
        [MenuItem("Flyboyz/P3/Generate JoinedOpening")]
        public static void Generate()
        {
            SurveyRoomGenerator.GenerateInspection("JoinedOpeningRooms", "JoinedOpening", "hangar", "atrium", "barracks",
                "training", "engineering", "i8_command", "serum_lab");
        }

        [MenuItem("Flyboyz/P3/Generate JoinedSettled")]
        public static void GenerateReturn()
        {
            SurveyRoomGenerator.GenerateInspection("JoinedSettledRooms", "JoinedSettled",
                "serum_lab", "engineering", "atrium", "i8_command", "training", "barracks", "hangar");
        }
    }
}
