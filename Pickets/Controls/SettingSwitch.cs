using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace Pickets.Controls
{
    /// <summary>
    /// A switch (a CheckBox styled as a toggle) that acts the same however it is used. WPF's own
    /// automation peer flips a CheckBox without raising Click, so a screen reader or voice control
    /// would change the switch on screen while its Click handler (which applies and saves the
    /// setting) never runs. Here toggling through UI Automation performs a real click (A11Y-035).
    /// </summary>
    public class SettingSwitch : System.Windows.Controls.CheckBox
    {
        /// <summary>Flip the switch and raise Click, exactly as a mouse click does.</summary>
        internal void PerformClick() => OnClick();

        protected override AutomationPeer OnCreateAutomationPeer() => new SettingSwitchAutomationPeer(this);

        private sealed class SettingSwitchAutomationPeer : CheckBoxAutomationPeer, IToggleProvider
        {
            public SettingSwitchAutomationPeer(SettingSwitch owner) : base(owner) { }

            void IToggleProvider.Toggle()
            {
                if (!IsEnabled()) throw new ElementNotEnabledException();
                ((SettingSwitch)Owner).PerformClick();
            }
        }
    }
}
