namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>What an animation clip is for. Found from the clip's name, so the studio's naming convention matters.</summary>
    public enum ClipRole
    {
        Other,
        Idle,
        Walk,
        Run,
        CrouchIdle,
        CrouchWalk,
        Jump,
        Fall,
        Land,
        Attack,
        Hit,
        Death,
        Interact,
    }
}
