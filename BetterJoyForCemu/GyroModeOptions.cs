using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WindowsInput.Events;
using WindowsInput.Events.Sources;

namespace BetterJoyForCemu
{
    internal static class GyroModeOptions
    {
        internal const string SettingKey = "GyroToJoyOrMouse";
        internal const string LeftStick = "joy_left";
        internal const string RightStick = "joy_right";
        internal const string Mouse = "mouse";
        private const string Off = "none";
        private const string ProfileSection = "gyroMappings";
        private static readonly string[] BindingNames = {
            "capture", "home", "sl_l", "sl_r", "sr_l", "sr_r", "shake", "reset_mouse", "active_gyro"
        };
        private static readonly object profileLock = new object();
        private static Dictionary<string, string> originalBindings;
        private static volatile GyroModeProfile currentProfile;

        internal static void InitializeProfiles(Dictionary<string, string> legacySettings)
        {
            originalBindings = new Dictionary<string, string>();
            foreach (string action in BindingNames)
                originalBindings.Add(action, legacySettings[action]);
            var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            currentProfile = LoadProfile(configuration, ReadMode(configuration.AppSettings.Settings[SettingKey]?.Value), null);
        }

        private static string CurrentMode()
        {
            var profile = CurrentProfile();
            return profile != null ? profile.Mode : ReadMode(ConfigurationManager.AppSettings[SettingKey]);
        }

        internal static GyroModeProfile CurrentProfile()
        {
            return currentProfile;
        }

        private static string ReadMode(string value)
        {
            string mode = (value ?? "").Trim().ToLowerInvariant();
            if (mode.StartsWith("joy", StringComparison.Ordinal))
                return mode == LeftStick ? LeftStick : RightStick;
            return mode == Mouse ? Mouse : Off;
        }

        private static GyroModeProfile LoadProfile(Configuration configuration, string mode, GyroActivation previousActivation)
        {
            var section = (AppSettingsSection)configuration.GetSection(ProfileSection);
            var bindings = new Dictionary<string, string>(originalBindings);
            if (section != null)
            {
                foreach (string action in BindingNames)
                {
                    var value = section.Settings[mode + "." + action];
                    if (value != null)
                        bindings[action] = value.Value;
                }
            }
            return new GyroModeProfile(mode, bindings, previousActivation);
        }

        private static void SaveProfile(Configuration configuration, GyroModeProfile profile)
        {
            var section = (AppSettingsSection)configuration.GetSection(ProfileSection);
            if (section == null)
            {
                section = new AppSettingsSection();
                configuration.Sections.Add(ProfileSection, section);
            }
            foreach (string action in BindingNames)
                SaveValue(section.Settings, profile.Mode + "." + action, profile.GetBinding(action));
        }

        private static void SaveValue(KeyValueConfigurationCollection settings, string key, string value)
        {
            var setting = settings[key];
            if (setting == null)
                settings.Add(key, value);
            else
                setting.Value = value;
        }

        internal static string CurrentBinding(string action)
        {
            return CurrentProfile().GetBinding(action);
        }

        internal static void SetBinding(string action, string value)
        {
            lock (profileLock)
            {
                currentProfile = CurrentProfile().WithBinding(action, value);
            }
        }

        internal static GyroModeProfile BeginReport(Joycon controller, GyroModeProfile previous,
            Dictionary<string, string> heldBindings, Dictionary<int, bool> toggledMouse, bool holdGyro)
        {
            var profile = CurrentProfile();
            if (previous != null && previous.Mode != profile.Mode)
                ReleaseHeldBindings(heldBindings, toggledMouse);

            var activation = profile.Activation;
            if (!activation.Binding.StartsWith("joy_", StringComparison.Ordinal))
            {
                controller.active_gyro = activation.ExternalButtonDown;
            }
            else if (previous == null || activation != previous.Activation)
            {
                var button = (Joycon.Button)Int32.Parse(activation.Binding.Substring(4));
                controller.active_gyro = holdGyro && (controller.GetButton(button) ||
                    (controller.other != null && controller.other.GetButton(button)));
            }
            return profile;
        }

        // A release belongs to the binding that was actually pressed, including edits made while holding it.
        internal static string HeldBinding(string action, GyroModeProfile profile,
            Dictionary<string, string> heldBindings, bool released)
        {
            string binding;
            if (released)
            {
                if (!heldBindings.TryGetValue(action, out binding))
                    return "0";
                heldBindings.Remove(action);
                return binding;
            }
            binding = profile.GetBinding(action);
            heldBindings[action] = binding;
            return binding;
        }

        private static void ReleaseHeldBindings(Dictionary<string, string> heldBindings, Dictionary<int, bool> toggledMouse)
        {
            foreach (string binding in heldBindings.Values)
            {
                if (binding.StartsWith("key_", StringComparison.Ordinal))
                    WindowsInput.Simulate.Events().Release((KeyCode)Int32.Parse(binding.Substring(4))).Invoke();
                else if (binding.StartsWith("mse_", StringComparison.Ordinal))
                {
                    int button = Int32.Parse(binding.Substring(4));
                    if (!toggledMouse.ContainsKey(button))
                        WindowsInput.Simulate.Events().Release((ButtonCode)button).Invoke();
                }
            }
            heldBindings.Clear();
            foreach (var button in toggledMouse)
            {
                if (button.Value)
                    WindowsInput.Simulate.Events().Release((ButtonCode)button.Key).Invoke();
            }
            toggledMouse.Clear();
        }

        internal static void KeyboardEvent(EventSourceEventArgs<KeyboardEvent> args)
        {
            var profile = CurrentProfile();
            var data = args.Data;
            if (data.KeyDown != null)
                UpdateExternalInput(profile, "key_", (int)data.KeyDown.Key, true);
            if (data.KeyUp != null)
                UpdateExternalInput(profile, "key_", (int)data.KeyUp.Key, false);
        }

        internal static void MouseEvent(EventSourceEventArgs<MouseEvent> args)
        {
            var profile = CurrentProfile();
            var data = args.Data;
            if (data.ButtonDown != null)
                UpdateExternalInput(profile, "mse_", (int)data.ButtonDown.Button, true);
            if (data.ButtonUp != null)
                UpdateExternalInput(profile, "mse_", (int)data.ButtonUp.Button, false);
        }

        private static void UpdateExternalInput(GyroModeProfile profile, string prefix, int code, bool down)
        {
            if (down && profile.Mode == Mouse && MatchesInput(profile.GetBinding("reset_mouse"), prefix, code))
                WindowsInput.Simulate.Events().MoveTo(Screen.PrimaryScreen.Bounds.Width / 2, Screen.PrimaryScreen.Bounds.Height / 2).Invoke();
            if (MatchesInput(profile.Activation.Binding, prefix, code))
                profile.Activation.ExternalButtonDown = down;
        }

        private static bool MatchesInput(string binding, string prefix, int code)
        {
            int number;
            return binding.StartsWith(prefix, StringComparison.Ordinal) && Int32.TryParse(binding.Substring(4), out number) && number == code;
        }

        internal static Control CreateEditor(string caption)
        {
            var root = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            root.Controls.Add(new Label {
                Text = caption, AutoSize = true, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var choices = new TableLayoutPanel
            {
                Name = "gyroModeOptions",
                AccessibleName = caption,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2
            };
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            AddChoice(choices, LeftStick, 0, 0);
            AddChoice(choices, RightStick, 1, 0);
            AddChoice(choices, Mouse, 0, 1);
            AddChoice(choices, Off, 1, 1);
            root.Controls.Add(choices, 1, 0);

            root.Controls.Add(new Label
            {
                AutoSize = true,
                Text = "每种模式独立保存按键映射；在「按键映射」中编辑当前模式。",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(3, 3, 3, 3)
            }, 0, 1);
            root.SetColumnSpan(root.Controls[2], 2);

            return root;
        }

        private static void AddChoice(TableLayoutPanel editor, string mode, int column, int row)
        {
            var choice = new RadioButton
            {
                Name = mode,
                Text = ModeName(mode),
                AutoSize = true,
                Checked = CurrentMode() == mode
            };
            editor.Controls.Add(choice, column, row);
            choice.CheckedChanged += SelectMode;
        }

        private static void SelectMode(object sender, EventArgs args)
        {
            var choice = (RadioButton)sender;
            if (!choice.Checked || choice.Name == CurrentMode())
                return;

            try
            {
                lock (profileLock)
                {
                    var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                    var previous = CurrentProfile();
                    var next = LoadProfile(configuration, choice.Name, previous.Activation);
                    SaveProfile(configuration, previous);
                    SaveProfile(configuration, next);
                    SaveValue(configuration.AppSettings.Settings, SettingKey, next.Mode);
                    configuration.Save(ConfigurationSaveMode.Modified);
                    currentProfile = next;
                }
            }
            catch (Exception error) when (IsSaveError(error))
            {
                ((RadioButton)choice.Parent.Controls[CurrentMode()]).Checked = true;
                ShowSaveError(choice.FindForm(), error);
                return;
            }

            ConfigurationManager.RefreshSection("appSettings");
        }

        internal static bool SaveMappings(Form dialog)
        {
            try
            {
                lock (profileLock)
                {
                    var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                    SaveProfile(configuration, CurrentProfile());
                    configuration.Save(ConfigurationSaveMode.Modified);
                }
                return true;
            }
            catch (Exception error) when (IsSaveError(error))
            {
                ShowSaveError(dialog, error);
                return false;
            }
        }

        internal static void StoreCurrentMappings(Configuration configuration)
        {
            SaveProfile(configuration, CurrentProfile());
        }

        private static bool IsSaveError(Exception error)
        {
            return error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException;
        }

        private static void ShowSaveError(Form owner, Exception error)
        {
            MessageBox.Show(owner, "无法保存陀螺仪模式的按键映射。\r\n" + error.GetBaseException().Message,
                "BetterJoy", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static string ModeName(string mode)
        {
            switch (mode)
            {
                case LeftStick: return "左摇杆";
                case RightStick: return "右摇杆";
                case Mouse: return "鼠标";
                default: return "关闭";
            }
        }

        internal static void ExplainReassign(Form dialog)
        {
            dialog.Text += " - " + ModeName(CurrentMode());
        }
    }
}
