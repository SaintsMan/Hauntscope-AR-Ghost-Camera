namespace Hauntscope.Gameplay.Hunt
{
    // What opened the pause menu the player left the hunt from, as hunt_end reports it (quit_reason): the [II] button,
    // the Android Back gesture, or a return from the background (also a hunt the game never came back to).
    public enum QuitReason
    {
        None,
        Pause,
        Back,
        Background
    }
}
