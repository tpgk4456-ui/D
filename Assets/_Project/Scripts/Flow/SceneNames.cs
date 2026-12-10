namespace EyesOnTheLight.Flow
{
    public static class SceneNames
    {
        public const string S0_Lakeshore = "S0_Lakeshore";
        public const string S1_Boat = "S1_Boat";
        public const string S2_WalkOnWater = "S2_WalkOnWater";
        public const string S3_ReachJesus = "S3_ReachJesus";

        public static bool IsValid(string scene) => scene == S0_Lakeshore || scene == S1_Boat
            || scene == S2_WalkOnWater || scene == S3_ReachJesus;
    }
}
