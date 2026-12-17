namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Source of player input. The default one reads the Input System, but a replay, an AI or a test can provide
    /// its own without the controller knowing.
    /// </summary>
    public interface IPlayerInput
    {
        PlayerInputState Read();
    }
}
