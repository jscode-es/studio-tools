namespace Studio.Editor.Core
{
    /// <summary>
    /// Single source of truth for the Studio menu layout. <c>[MenuItem]</c> only accepts constants,
    /// so modules build their item path as <c>StudioMenuPaths.Assets + "Tool name"</c>.
    /// </summary>
    /// <remarks>
    /// Unity menus do not support "&amp;" or "/" inside a label, so "Lighting &amp; Rendering" is shown as
    /// "Lighting and Rendering" and "UI/UX" as "UI and UX". Display names elsewhere keep the original form.
    /// </remarks>
    public static class StudioMenuPaths
    {
        public const string Root = "Studio";

        public const string Dashboard = Root + "/Dashboard";

        public const string Project = Root + "/Project/";
        public const string Assets = Root + "/Assets/";
        public const string WorldBuilding = Root + "/World Building/";
        public const string LevelDesign = Root + "/Level Design/";
        public const string Characters = Root + "/Characters/";
        public const string Animation = Root + "/Animation/";
        public const string Gameplay = Root + "/Gameplay/";
        public const string AI = Root + "/AI/";
        public const string Physics = Root + "/Physics/";
        public const string UIUX = Root + "/UI and UX/";
        public const string Audio = Root + "/Audio/";
        public const string LightingRendering = Root + "/Lighting and Rendering/";
        public const string Localization = Root + "/Localization/";
        public const string Optimization = Root + "/Optimization/";
        public const string QADebug = Root + "/QA and Debug/";
        public const string BuildDeploy = Root + "/Build and Deploy/";
        public const string Settings = Root + "/Settings/";
        public const string Help = Root + "/Help/";
    }

    /// <summary>
    /// Menu priorities. Unity draws a separator between items whose priorities differ by more than 10,
    /// which yields three blocks: Dashboard, the tool categories, and Settings/Help.
    /// </summary>
    public static class StudioMenuPriority
    {
        public const int Dashboard = 1;

        public const int Project = 20;
        public const int Assets = 21;
        public const int WorldBuilding = 22;
        public const int LevelDesign = 23;
        public const int Characters = 24;
        public const int Animation = 25;
        public const int Gameplay = 26;
        public const int AI = 27;
        public const int Physics = 28;
        public const int UIUX = 29;
        public const int Audio = 30;
        public const int LightingRendering = 31;
        public const int Localization = 32;
        public const int Optimization = 33;
        public const int QADebug = 34;
        public const int BuildDeploy = 35;

        public const int Settings = 50;
        public const int Help = 51;
    }
}
