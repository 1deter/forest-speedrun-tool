using ForestOverlay.Core;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0471: Race builds the Core kind only; Practice builds every kind.
    public class ModuleProfileTests
    {
        [Fact]
        public void Race_ConstructsCoreOnly()
        {
            Assert.True(ModuleProfiles.Constructs(ModuleProfile.Race, ModuleKind.Core));
            Assert.False(ModuleProfiles.Constructs(ModuleProfile.Race, ModuleKind.Practice));
            Assert.False(ModuleProfiles.Constructs(ModuleProfile.Race, ModuleKind.Dev));
        }

        [Fact]
        public void Practice_ConstructsEveryKind()
        {
            Assert.True(ModuleProfiles.Constructs(ModuleProfile.Practice, ModuleKind.Core));
            Assert.True(ModuleProfiles.Constructs(ModuleProfile.Practice, ModuleKind.Practice));
            Assert.True(ModuleProfiles.Constructs(ModuleProfile.Practice, ModuleKind.Dev));
        }

        [Fact]
        public void Practice_IsTheDefault()
        {
            Assert.Equal(ModuleProfile.Practice, default(ModuleProfile));
        }

        [Fact]
        public void StartupLine_NamesProfileCountsAndPatches()
        {
            Assert.Equal("Profile: Race, 13 modules built, 16 skipped (Practice and Dev kinds), 70 patched methods.",
                         ModuleProfiles.StartupLine(ModuleProfile.Race, 13, 16, 70));
            Assert.Equal("Profile: Practice, 29 modules built, 0 skipped (none), patched methods unknown.",
                         ModuleProfiles.StartupLine(ModuleProfile.Practice, 29, 0, -1));
        }
    }
}
