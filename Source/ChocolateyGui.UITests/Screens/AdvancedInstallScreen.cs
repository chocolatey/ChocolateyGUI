using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;

namespace ChocolateyGui.UITests.Screens
{
    public class AdvancedInstallScreen : ChocolateyGuiBaseScreen
    {
        public AdvancedInstallScreen(FrameworkAutomationElementBase frameworkAutomationElement)
            : base(frameworkAutomationElement)
        {
        }

        public Button InstallButton => FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.ADVANCED_INSTALL_BUTTON)).AsButton();

        public Button CancelButton => FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.ADVANCED_CANCEL_BUTTON)).AsButton();

        /// <summary>The message under the version box, or null while it is hidden.</summary>
        public AutomationElement VersionValidationMessage => FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.ADVANCED_VERSION_VALIDATION_TEXT));

        /// <summary>
        ///     Replaces the text in the version box by typing into it, as a user would, rather than picking an
        ///     item from the list.
        /// </summary>
        public void TypeVersion(string version)
        {
            var textBox = FindFirstDescendant(cf => cf.ByAutomationId(AutomationIds.ADVANCED_VERSION_COMBO_BOX))
                .FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit));

            textBox.Click();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            Keyboard.Type(version);
        }
    }
}
