// <copyright file="AdvancedInstallVersionTests.cs" company="Chocolatey">
// Copyright 2017 - Present Chocolatey Software, LLC
// Copyright 2014 - 2017 Rob Reynolds, the maintainers of Chocolatey, and RealDimensions Software, LLC
// </copyright>

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using ChocolateyGui.UITests.Screens;
using ChocolateyGui.UITests.Support;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.TestUtilities;
using NUnit.Framework;

namespace ChocolateyGui.UITests
{
    // Regression coverage for issue #953 ("Advanced Install doesn't install manually entered version"): a version
    // typed into the Install Advanced dialog was dropped, so the latest version was installed instead. The source
    // is a local folder of stub packages, which carry no automation scripts, so installing one runs nothing.
    [TestFixture]
    public class AdvancedInstallVersionTests : ChocolateyGuiTestBase
    {
        private const string SOURCE_NAME = "advancedinstall";
        private const string PACKAGE_UNDER_TEST = "advancedinstallpackage";
        private const string OLDER_VERSION = "1.0.0";
        private const string LATEST_VERSION = "2.0.0";

        private MainScreen MainScreen;

        protected override ApplicationStartMode ApplicationStartMode => ApplicationStartMode.OncePerFixture;

        protected override Application StartApplication()
        {
            IsolatedChocolateyEnvironment.RemoveInstalledPackage(PACKAGE_UNDER_TEST);
            IsolatedChocolateyEnvironment.EnsureStubPackage(PACKAGE_UNDER_TEST, OLDER_VERSION);
            IsolatedChocolateyEnvironment.EnsureStubPackage(PACKAGE_UNDER_TEST, LATEST_VERSION);
            IsolatedChocolateyEnvironment.AddSource(SOURCE_NAME, IsolatedChocolateyEnvironment.StubPackagesDirectory);
            return base.StartApplication();
        }

        // The tests share one application, so a dialog left open by a failed test would block the next one.
        [TearDown]
        public void CloseDialog()
        {
            var cancelButton = MainScreen?.FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.ADVANCED_CANCEL_BUTTON));
            cancelButton?.AsButton().Click();
        }

        [OneTimeTearDown]
        public void CleanUp()
        {
            IsolatedChocolateyEnvironment.RemoveInstalledPackage(PACKAGE_UNDER_TEST);
            IsolatedChocolateyEnvironment.RemoveSource(SOURCE_NAME);
        }

        [Test]
        [Order(1)]
        public void TextThatIsNotAVersionDisablesInstallAndSaysWhy()
        {
            var advancedInstall = OpenAdvancedInstall();
            Assert.That(advancedInstall.InstallButton.IsEnabled, Is.True, "Install should be enabled when the dialog opens.");
            Assert.That(advancedInstall.VersionValidationMessage, Is.Null, "No version message should show when the dialog opens.");

            advancedInstall.TypeVersion("abc");
            Retry.WhileTrue(() => advancedInstall.InstallButton.IsEnabled, timeout: TimeSpan.FromSeconds(5));

            Assert.That(
                advancedInstall.InstallButton.IsEnabled,
                Is.False,
                "Install stayed enabled, so the typed text did not reach the dialog - issue #953 regression.");
            Assert.That(advancedInstall.VersionValidationMessage, Is.Not.Null, "Nothing explains why Install is disabled.");

            advancedInstall.TypeVersion(OLDER_VERSION);
            Retry.WhileFalse(() => advancedInstall.InstallButton.IsEnabled, timeout: TimeSpan.FromSeconds(5));

            Assert.That(advancedInstall.InstallButton.IsEnabled, Is.True, "Install should be enabled once the version is valid.");
            Assert.That(advancedInstall.VersionValidationMessage, Is.Null, "The version message should go once the version is valid.");
        }

        // Runs last, because it leaves the package installed.
        [Test]
        [Order(2)]
        public void TypedVersionIsTheOneInstalled()
        {
            var advancedInstall = OpenAdvancedInstall();

            advancedInstall.TypeVersion(OLDER_VERSION);
            advancedInstall.InstallButton.Click();
            MainScreen.WaitForDialog();

            var nuspecPath = Path.Combine(
                IsolatedChocolateyEnvironment.GuiInstallLocation, "lib", PACKAGE_UNDER_TEST, PACKAGE_UNDER_TEST + ".nuspec");
            Assert.That(File.Exists(nuspecPath), Is.True, "The package was not installed.");

            var installedVersion = XDocument.Load(nuspecPath)
                .Descendants()
                .First(element => element.Name.LocalName == "version")
                .Value;
            Assert.That(installedVersion, Is.EqualTo(OLDER_VERSION), "A different version was installed - issue #953 regression.");

            var displayedVersion = MainScreen.FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.VERSION_TEXT));
            Assert.That(displayedVersion.Name, Is.EqualTo(OLDER_VERSION), "The package details do not show the installed version.");
        }

        private AdvancedInstallScreen OpenAdvancedInstall()
        {
            MainScreen = Application.GetMainWindow(Automation).As<MainScreen>();

            // Wait for the sources list, going back to it if an earlier test left the package details open.
            MainScreen.ReturnToSourcesList();

            var remoteSourceScreen = MainScreen.OpenAndGetRemoteSourceScreen(SOURCE_NAME);

            remoteSourceScreen.FocusAndClearSearch();
            Keyboard.Type(PACKAGE_UNDER_TEST);
            Thread.Sleep(500); // Sometimes this fails without a minor sleep when debugging...
            Keyboard.Press(VirtualKeyShort.ENTER);
            MainScreen.WaitForDialog();

            var packageList = remoteSourceScreen.GetPackageList();
            Assert.That(packageList, Has.Length.EqualTo(1));

            var targetPackage = packageList[0];
            targetPackage.Click();
            Thread.Sleep(100); // Without waiting, sometimes this fails...
            targetPackage.DoubleClick();

            return MainScreen.OpenAndGetAdvancedInstallScreen();
        }
    }
}
