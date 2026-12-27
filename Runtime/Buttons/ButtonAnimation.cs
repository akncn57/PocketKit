namespace PocketKit.Buttons
{
    /// <summary>How a button answers a finger.</summary>
    public enum ButtonAnimation
    {
        None,

        /// <summary>Shrinks while it is held and goes straight back.</summary>
        Scale,

        /// <summary>Shrinks while it is held and swings back past its size.</summary>
        Bounce,

        /// <summary>Stays still while it is held and shakes when it is clicked.</summary>
        Punch,
    }
}
