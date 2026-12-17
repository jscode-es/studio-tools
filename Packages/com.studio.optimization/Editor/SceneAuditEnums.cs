namespace Studio.Editor.Modules.SceneAuditor
{
    public enum SceneMetricId
    {
        Triangles,
        DrawCalls,
        Materials,
        TextureMemory,
        MeshMemory,
        RealtimeLights,
        ShadowLights,
    }

    public enum SceneMetricUnit
    {
        Count,
        Bytes,
    }

    /// <summary>Where a metric stands against its budget: green, yellow or red in the window.</summary>
    public enum BudgetStatus
    {
        /// <summary>The platform has no limit for this metric.</summary>
        NotSet,
        Ok,
        Warning,
        Over,
    }

    public enum SceneFindingSeverity
    {
        Info,
        Warning,
    }

    /// <summary>What the "most expensive objects" list is ordered by.</summary>
    public enum SceneObjectSort
    {
        Triangles,
        DrawCalls,
        Memory,
    }
}
