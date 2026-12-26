using System;
using PocketKit.Localization.Labels;
using VContainer;

namespace PocketKit.Localization.DI
{
    public static class LocalizationContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="ILocalization"/> and gives it to the labels and <see cref="LocalizedText"/>.
        /// Put it in the scope that lives longest (the app scope).
        /// </summary>
        /// <param name="saved">The language the player chose; null or empty uses the phone's.</param>
        public static void RegisterLocalization(
            this IContainerBuilder builder, ILanguageSource source, Func<IObjectResolver, string> saved = null)
        {
            builder.Register<ILocalization>(resolver =>
            {
                var code = saved?.Invoke(resolver);
                return new LocalizationService(source, string.IsNullOrEmpty(code) ? DeviceLanguage.Code : code);
            }, Lifetime.Singleton);

            builder.RegisterBuildCallback(resolver =>
            {
                var localization = resolver.Resolve<ILocalization>();
                LocalizedText.Use(localization);
                LocalizedLabels.Use(localization);
            });
        }
    }
}
