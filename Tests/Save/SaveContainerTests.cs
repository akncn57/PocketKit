using NUnit.Framework;
using PocketKit.Save;
using PocketKit.Save.DI;
using VContainer;

namespace PocketKit.Tests
{
    public sealed class SaveContainerTests
    {
        [Test]
        public void RegisterSaves_ResolvesOneSharedStore()
        {
            var builder = new ContainerBuilder();
            builder.RegisterSaves();

            using var container = builder.Build();

            Assert.That(container.Resolve<ISaveStore>(), Is.InstanceOf<SaveStore>());
            Assert.That(container.Resolve<ISaveStore>(), Is.SameAs(container.Resolve<ISaveStore>()));
        }
    }
}
