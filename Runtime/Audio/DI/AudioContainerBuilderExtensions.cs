using VContainer;

namespace PocketKit.Audio.DI
{
    public static class AudioContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="SoundPlayer"/>. Put it in the scope that lives longest (the app scope), so music
        /// plays on across scenes. Something in the open scene has to call <see cref="SoundPlayer.Tick"/> every frame.
        /// </summary>
        /// <param name="voices">Sounds heard at once, without the music. Unity plays 32 in all by default.</param>
        public static void RegisterAudio(this IContainerBuilder builder, int voices = SoundPlayer.DefaultVoices)
        {
            builder.Register(_ => new SoundPlayer(new UnitySoundOutput(), voices), Lifetime.Singleton)
                .As<ISoundPlayer>().AsSelf();
        }
    }
}
