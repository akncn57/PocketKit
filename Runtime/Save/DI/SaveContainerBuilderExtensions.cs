using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VContainer;

namespace PocketKit.Save.DI
{
    public static class SaveContainerBuilderExtensions
    {
        /// <summary>
        /// Registers the one <see cref="ISaveStore"/>, which keeps its files in the "saves" folder of
        /// <see cref="Application.persistentDataPath"/>. Put it in the scope that lives longest (the app scope).
        /// </summary>
        /// <param name="version">The format this build writes. Raise it when old saves need changing.</param>
        /// <param name="upgrades">How to turn a save of the given version into the next one.</param>
        public static void RegisterSaves(this IContainerBuilder builder, int version = 1,
            IReadOnlyDictionary<int, Func<string, string>> upgrades = null)
        {
            builder.Register<ISaveStore>(_ =>
            {
                var files = new FolderSaveFiles(Path.Combine(Application.persistentDataPath, "saves"));
                return new SaveStore(files, version, upgrades, Debug.LogWarning);
            }, Lifetime.Singleton);
        }
    }
}
