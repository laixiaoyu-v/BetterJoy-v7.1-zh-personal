using System;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BetterJoyForCemu
{
    internal static class GyroStickSensitivityProfiles
    {
        internal const string SectionName = "gyroStickSensitivityProfiles";
        internal const string ActiveKey = "activeProfile";
        internal const string XKey = "GyroStickSensitivityX";
        internal const string YKey = "GyroStickSensitivityY";
        internal const string FirstName = "手柄一";
        internal const string SecondName = "手柄二";

        private static readonly string[] Keys = { XKey, YKey };
        private static readonly string[] Names = { FirstName, SecondName };
        private static bool suppressing;

        internal static int ReadActive(Configuration configuration)
        {
            var section = configuration.GetSection(SectionName) as AppSettingsSection;
            var value = section?.Settings[ActiveKey]?.Value;
            int index;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out index) && index == 1 ? 1 : 0;
        }

        internal static Control CreateEditor(string caption)
        {
            var editor = new FlowLayoutPanel
            {
                Name = "gyroStickSensitivityProfiles",
                AccessibleName = caption,
                AutoSize = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(3, 3, 3, 3)
            };
            for (int index = 0; index < Names.Length; index++)
            {
                var choice = new RadioButton
                {
                    Name = "stickProfile" + (index + 1),
                    Text = Names[index],
                    AutoSize = true,
                    Margin = new Padding(0, 0, 6, 0),
                    Tag = index
                };
                choice.CheckedChanged += SelectProfile;
                editor.Controls.Add(choice);
            }
            return editor;
        }

        internal static void Initialize(Configuration configuration, string x, string y)
        {
            var section = GetOrAddSection(configuration);
            for (int index = 0; index < Names.Length; index++)
            {
                if (section.Settings[Prefix(index) + XKey] == null || section.Settings[Prefix(index) + YKey] == null)
                    SaveProfile(configuration, section, index, x, y);
            }
            if (section.Settings[ActiveKey] == null)
                SetValue(section.Settings, ActiveKey, "0");
        }

        internal static string[] Read(Configuration configuration, int index)
        {
            var section = GetOrAddSection(configuration);
            index = Normalize(index);
            return Keys.Select(key => section.Settings[Prefix(index) + key]?.Value).ToArray();
        }

        internal static int StoreCurrent(Configuration configuration, Control editor, string x, string y)
        {
            int index = FindSelected(editor);
            var section = GetOrAddSection(configuration);
            SaveProfile(configuration, section, index, x, y);
            SetValue(section.Settings, ActiveKey, index.ToString(CultureInfo.InvariantCulture));
            return index;
        }

        internal static void Select(Control editor, int index)
        {
            index = Normalize(index);
            suppressing = true;
            try {
                for (int i = 0; i < editor.Controls.Count; i++)
                {
                    var radio = editor.Controls[i] as RadioButton;
                    if (radio != null)
                        radio.Checked = i == index;
                }
            } finally { suppressing = false; }
        }

        internal static int FindSelected(Control editor)
        {
            for (int i = 0; i < editor.Controls.Count; i++)
            {
                var radio = editor.Controls[i] as RadioButton;
                if (radio != null && radio.Checked)
                    return Normalize((int)radio.Tag);
            }
            return 0;
        }

        internal static string NameOf(int index)
        {
            return Names[Normalize(index)];
        }

        private static void SelectProfile(object sender, EventArgs args)
        {
            var radio = (RadioButton)sender;
            if (!radio.Checked || suppressing)
                return;

            var editor = radio.Parent;
            var form = radio.FindForm() as MainForm;
            if (form == null)
                return;

            int next = Normalize((int)radio.Tag);
            try
            {
                var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var section = GetOrAddSection(configuration);
                int current = ReadActive(configuration);
                string x = form.StickSensitivityX;
                string y = form.StickSensitivityY;
                SaveProfile(configuration, section, current, x, y);
                SetValue(section.Settings, ActiveKey, next.ToString(CultureInfo.InvariantCulture));
                configuration.Save(ConfigurationSaveMode.Modified);

                var values = Read(configuration, next);
                SetValue(configuration.AppSettings.Settings, XKey, values[0]);
                SetValue(configuration.AppSettings.Settings, YKey, values[1]);
                configuration.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
                ConfigurationManager.RefreshSection(SectionName);

                form.SetStickSensitivity(values[0], values[1], false);
                float xValue, yValue;
                if (float.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out xValue) &&
                    float.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out yValue)) {
                    foreach (var controller in Program.mgr.j)
                        controller.SetStickSensitivity(xValue, yValue);
                }
                form.AppendTextBox("已切换到" + NameOf(next) + "摇杆灵敏度配置。\r\n");
            }
            catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException)
            {
                int restored = 0;
                try { restored = ReadActive(ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None)); } catch { }
                Select(editor, restored);
                form.AppendTextBox("无法切换摇杆灵敏度配置。\r\n");
            }
        }

        private static AppSettingsSection GetOrAddSection(Configuration configuration)
        {
            var section = configuration.GetSection(SectionName) as AppSettingsSection;
            if (section != null)
                return section;
            section = new AppSettingsSection();
            configuration.Sections.Add(SectionName, section);
            return section;
        }

        private static void SaveProfile(Configuration configuration, AppSettingsSection section, int index, string x, string y)
        {
            SetValue(section.Settings, Prefix(index) + XKey, x);
            SetValue(section.Settings, Prefix(index) + YKey, y);
        }

        private static void SetValue(KeyValueConfigurationCollection settings, string key, string value)
        {
            var setting = settings[key];
            if (setting == null)
                settings.Add(key, value);
            else
                setting.Value = value;
        }

        private static string Prefix(int index)
        {
            return "profile" + Normalize(index) + ".";
        }

        private static int Normalize(int index)
        {
            return index == 1 ? 1 : 0;
        }
    }
}
