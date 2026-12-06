using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace BetterJoyForCemu
{
    internal sealed class MainWindowLayout
    {
        private readonly Form form;
        private readonly Control toggle;
        private readonly Panel settingsPanel;
        private readonly Rectangle fullSettingsBounds;
        private readonly Size compactClientSize;
        private readonly Size fullClientSize;
        private readonly Size frameSize;
        private readonly int settingsWidth;
        private readonly float scale;
        private const string WindowWidthKey = "WindowWidth";
        private const string WindowHeightKey = "WindowHeight";
        private const string SettingsOpenKey = "WindowSettingsOpen";
        private readonly Dictionary<Control, Tuple<Rectangle, Rectangle>> mainBounds =
            new Dictionary<Control, Tuple<Rectangle, Rectangle>>();
        private bool settingsOpen;

        internal MainWindowLayout(Form form)
        {
            this.form = form;
            scale = form.CurrentAutoScaleDimensions.Width / 96f;
            compactClientSize = new Size(Scale(274), Scale(231));
            fullClientSize = new Size(Scale(428), Scale(437));
            toggle = form.Controls["foldLbl"];
            settingsPanel = (Panel)form.Controls["rightPanel"];
            fullSettingsBounds = settingsPanel.Bounds;
            settingsWidth = fullSettingsBounds.Right - fullClientSize.Width + settingsPanel.Margin.Right;

            bool savedSettingsOpen;
            if (bool.TryParse(ConfigurationManager.AppSettings[SettingsOpenKey], out savedSettingsOpen))
            {
                settingsOpen = savedSettingsOpen;
                settingsPanel.Visible = settingsOpen;
                toggle.Text = settingsOpen ? "<" : ">";
            }

            var controllers = form.Controls["conCntrls"];
            AddBounds(controllers, 8, 7, 258, 93);
            for (int slot = 1; slot <= 4; slot++)
            {
                int x = 6 + (slot - 1) * 63;
                AddBounds(controllers.Controls["con" + slot], x, 18, 57, 47);
                AddBounds(controllers.Controls["loc" + slot], x, 67, 57, 23);
            }

            AddBounds(form.Controls["btn_reassign_open"], 8, 104, 72, 25);
            AddBounds(form.Controls["btn_open3rdP"], 86, 104, 72, 25);
            AddBounds(form.Controls["AutoCalibrate"], 164, 104, 72, 25);
            AddBounds(toggle, 242, 104, 24, 25);
            AddBounds(form.Controls["console"], 8, 133, 258, 72);
            AddBounds(form.Controls["passiveScanBox"], 8, 207, 0, 0);
            AddBounds(form.Controls["startInTrayBox"], 91, 207, 0, 0);
            AddBounds(form.Controls["donationLink"], 193, 209, 0, 0);
            AddBounds(form.Controls["version_lbl"], 235, 209, 0, 0);

            frameSize = form.Size - form.ClientSize;
            SetWindowLimits();
            RestoreWindowSize();
            form.ClientSizeChanged += Resize;
            form.ResizeEnd += ResizeEnd;
            Arrange();
        }

        internal void ToggleSettings()
        {
            var mainSize = new Size(MainWidth, form.ClientSize.Height);
            settingsOpen = !settingsOpen;
            if (!settingsOpen)
                settingsPanel.Hide();

            SetWindowLimits();
            form.ClientSize = new Size(mainSize.Width + (settingsOpen ? settingsWidth : 0), mainSize.Height);
            Arrange();
            settingsPanel.Visible = settingsOpen;
            toggle.Text = settingsOpen ? "<" : ">";
        }

        private int MainWidth
        {
            get { return form.ClientSize.Width - (settingsOpen ? settingsWidth : 0); }
        }

        private void SetWindowLimits()
        {
            // Keep the settings column wide enough for the calibration values and mode descriptions.
            var sidebar = new Size(settingsOpen ? settingsWidth : 0, 0);
            form.MinimumSize = Size.Empty;
            form.MaximumSize = fullClientSize + sidebar + frameSize;
            form.MinimumSize = compactClientSize + sidebar + frameSize;
        }

        private void Resize(object sender, EventArgs e)
        {
            if (form.WindowState == FormWindowState.Normal)
                Arrange();
        }

        private void ResizeEnd(object sender, EventArgs e)
        {
            SaveWindowSize();
        }

        internal void SaveWindowSize()
        {
            if (form.WindowState != FormWindowState.Normal)
                return;

            try
            {
                var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                SetSetting(configuration, WindowWidthKey, form.ClientSize.Width.ToString(CultureInfo.InvariantCulture));
                SetSetting(configuration, WindowHeightKey, form.ClientSize.Height.ToString(CultureInfo.InvariantCulture));
                SetSetting(configuration, SettingsOpenKey, settingsOpen.ToString(CultureInfo.InvariantCulture));
                configuration.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException)
            {
                System.Diagnostics.Trace.WriteLine("无法保存窗口大小：" + error);
            }
        }

        private void RestoreWindowSize()
        {
            int width, height;
            if (!int.TryParse(ConfigurationManager.AppSettings[WindowWidthKey], NumberStyles.Integer, CultureInfo.InvariantCulture, out width) ||
                !int.TryParse(ConfigurationManager.AppSettings[WindowHeightKey], NumberStyles.Integer, CultureInfo.InvariantCulture, out height))
                return;

            int minWidth = compactClientSize.Width + (settingsOpen ? settingsWidth : 0);
            int minHeight = compactClientSize.Height;
            int maxWidth = fullClientSize.Width + (settingsOpen ? settingsWidth : 0);
            int maxHeight = fullClientSize.Height;
            form.ClientSize = new Size(Math.Max(minWidth, Math.Min(maxWidth, width)),
                Math.Max(minHeight, Math.Min(maxHeight, height)));
        }

        private static void SetSetting(Configuration configuration, string key, string value)
        {
            var setting = configuration.AppSettings.Settings[key];
            if (setting == null)
                configuration.AppSettings.Settings.Add(key, value);
            else
                setting.Value = value;
        }

        private void Arrange()
        {
            int mainWidth = MainWidth;
            int height = form.ClientSize.Height;
            float x = Fraction(mainWidth, compactClientSize.Width, fullClientSize.Width);
            float y = Fraction(height, compactClientSize.Height, fullClientSize.Height);

            form.SuspendLayout();
            try
            {
                foreach (var item in mainBounds)
                {
                    Control control = item.Key;
                    Rectangle compact = item.Value.Item1;
                    Rectangle full = item.Value.Item2;
                    int left = Blend(compact.Left, full.Left, x);
                    int top = Blend(compact.Top, full.Top, y);
                    if (control.AutoSize)
                        control.Location = new Point(left, top);
                    else
                        control.SetBounds(left, top, Blend(compact.Right, full.Right, x) - left,
                            Blend(compact.Bottom, full.Bottom, y) - top);
                }

                if (settingsOpen)
                {
                    var bounds = fullSettingsBounds;
                    bounds.X += mainWidth - fullClientSize.Width;
                    bounds.Height += height - fullClientSize.Height;
                    settingsPanel.Bounds = bounds;
                }
            }
            finally
            {
                form.ResumeLayout();
            }
        }

        private void AddBounds(Control control, int x, int y, int width, int height)
        {
            var compact = Rectangle.FromLTRB(Scale(x), Scale(y), Scale(x + width), Scale(y + height));
            mainBounds.Add(control, Tuple.Create(compact, control.Bounds));
        }

        private int Scale(int pixels)
        {
            return (int)Math.Round(pixels * scale);
        }

        private static float Fraction(int value, int min, int max)
        {
            return (float)(Math.Min(max, Math.Max(min, value)) - min) / (max - min);
        }

        private static int Blend(int compact, int full, float fraction)
        {
            return compact + (int)Math.Round((full - compact) * fraction);
        }
    }
}
