using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace PackageInstaller.Editor.Tests
{
    public class PackageStateResolverTests
    {
        private static PackageRecord R(string id, params string[] deps) =>
            new PackageRecord() { PackageId = id, PackageName = id, Dependencies = deps };

        // core <- ui <- hud ; core <- other ; ext <- core (core depends on ext)
        private static readonly PackageRecord[] Records =
        {
            R("com.fixer33.extenject-fork"),
            R("com.fixer33.core", "com.fixer33.extenject-fork"),
            R("ui", "com.fixer33.core"),
            R("hud", "ui"),
            R("other", "com.fixer33.core"),
            R("lonely")
        };

        [Test]
        public void ResolveBaseState_NotInstalled()
        {
            Assert.AreEqual(PackageState.NotInstalled, PackageStateResolver.ResolveBaseState(false, null, "1.0.0"));
        }

        [Test]
        public void ResolveBaseState_SameVersion_IsInstalled()
        {
            Assert.AreEqual(PackageState.Installed, PackageStateResolver.ResolveBaseState(true, "1.2.0", "1.2.0"));
        }

        [Test]
        public void ResolveBaseState_NewerListed_IsUpdateAvailable()
        {
            Assert.AreEqual(PackageState.UpdateAvailable, PackageStateResolver.ResolveBaseState(true, "1.2.0", "1.10.0"));
        }

        [Test]
        public void ResolveBaseState_OlderListed_IsInstalled()
        {
            Assert.AreEqual(PackageState.Installed, PackageStateResolver.ResolveBaseState(true, "2.0.0", "1.9.0"));
        }

        [Test]
        public void ResolveBaseState_NoListedVersion_IsInstalled()
        {
            Assert.AreEqual(PackageState.Installed, PackageStateResolver.ResolveBaseState(true, "1.0.0", null));
            Assert.AreEqual(PackageState.Installed, PackageStateResolver.ResolveBaseState(true, "1.0.0", ""));
        }

        [Test]
        public void CompareVersions_IgnoresPrereleaseAndPrefix()
        {
            Assert.AreEqual(0, PackageStateResolver.CompareVersions("v1.0.0-alpha", "1.0.0"));
            Assert.Greater(PackageStateResolver.CompareVersions("1.1", "1.0.9"), 0);
            Assert.AreEqual(0, PackageStateResolver.CompareVersions("garbage", "1.0.0"));
        }

        [Test]
        public void ApplySelection_MapsToPendingStates()
        {
            Assert.AreEqual(PackageState.ToBeInstalled, PackageStateResolver.ApplySelection(PackageState.NotInstalled, true));
            Assert.AreEqual(PackageState.ToBeUpdated, PackageStateResolver.ApplySelection(PackageState.UpdateAvailable, true));
            Assert.AreEqual(PackageState.ToBeRemoved, PackageStateResolver.ApplySelection(PackageState.Installed, true));
            Assert.AreEqual(PackageState.Installed, PackageStateResolver.ApplySelection(PackageState.Installed, false));
        }

        [Test]
        public void GetDependents_IsTransitiveAndOnlyInstalled()
        {
            var installed = new[] { "com.fixer33.core", "ui", "hud" };
            var result = PackageStateResolver.GetDependents(Records, installed, new[] { "com.fixer33.core" });
            CollectionAssert.AreEquivalent(new[] { "ui", "hud" }, result);
        }

        [Test]
        public void PlanRemoval_NoDependents_RemovesSelection()
        {
            var plan = PackageStateResolver.PlanRemoval(Records, new[] { "lonely", "other" }, new[] { "lonely" }, false);
            CollectionAssert.AreEqual(new[] { "lonely" }, plan.Remove);
            Assert.IsEmpty(plan.Kept);
        }

        [Test]
        public void PlanRemoval_LockedPackageIsNeverRemoved()
        {
            var plan = PackageStateResolver.PlanRemoval(Records, new[] { "com.fixer33.core" }, new[] { "com.fixer33.core" }, true);
            Assert.IsEmpty(plan.Remove);
            CollectionAssert.AreEqual(new[] { "com.fixer33.core" }, plan.Kept);
        }

        [Test]
        public void PlanRemoval_RequiredPackageIsKeptWithoutDependents()
        {
            var installed = new[] { "ui", "hud" };
            var plan = PackageStateResolver.PlanRemoval(Records, installed, new[] { "ui" }, false);
            Assert.IsEmpty(plan.Remove);
            CollectionAssert.AreEqual(new[] { "ui" }, plan.Kept);
        }

        [Test]
        public void PlanRemoval_AlsoRemoveDependents_AddsThem()
        {
            var installed = new[] { "ui", "hud", "lonely" };
            var plan = PackageStateResolver.PlanRemoval(Records, installed, new[] { "ui" }, true);
            CollectionAssert.AreEquivalent(new[] { "ui", "hud" }, plan.Remove);
            Assert.IsEmpty(plan.Kept);
        }

        [Test]
        public void PlanRemoval_SelectingBothDependencyAndDependent_RemovesBoth()
        {
            var installed = new[] { "ui", "hud" };
            var plan = PackageStateResolver.PlanRemoval(Records, installed, new[] { "ui", "hud" }, false);
            CollectionAssert.AreEquivalent(new[] { "ui", "hud" }, plan.Remove);
        }

        [Test]
        public void PlanRemoval_DependencyOfLockedPackage_IsKeptEvenWithDependents()
        {
            var installed = new[] { "com.fixer33.extenject-fork", "com.fixer33.core", "ui" };
            var plan = PackageStateResolver.PlanRemoval(Records, installed, new[] { "com.fixer33.extenject-fork" }, true);
            Assert.IsEmpty(plan.Remove);
            CollectionAssert.AreEqual(new[] { "com.fixer33.extenject-fork" }, plan.Kept);
        }
    }
}
