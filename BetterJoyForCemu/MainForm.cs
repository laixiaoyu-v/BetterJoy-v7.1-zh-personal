using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace BetterJoyForCemu {
    public partial class MainForm : Form {
        public bool allowCalibration = Boolean.Parse(ConfigurationManager.AppSettings["AllowCalibration"]);
        public List<Button> con, loc;
        public bool calibrate;
        public List<KeyValuePair<string, float[]>> caliData;
        private Timer countDown;
        private int count;
        private readonly MainWindowLayout windowLayout;
        private Control stickProfileEditor;
        private TextBox stickSensitivityXBox;
        private TextBox stickSensitivityYBox;
        public List<int> xG, yG, zG, xA, yA, zA;
        public bool shakeInputEnabled = Boolean.Parse(ConfigurationManager.AppSettings["EnableShakeInput"]);
        public float shakeSesitivity = float.Parse(ConfigurationManager.AppSettings["ShakeInputSensitivity"]);
        public float shakeDelay = float.Parse(ConfigurationManager.AppSettings["ShakeInputDelay"]);

        public enum NonOriginalController : int {
            Disabled = 0,
            DefaultCalibration = 1,
            ControllerCalibration = 2,
        }

        public MainForm() {
            xG = new List<int>(); yG = new List<int>(); zG = new List<int>();
            xA = new List<int>(); yA = new List<int>(); zA = new List<int>();
            caliData = new List<KeyValuePair<string, float[]>> {
                new KeyValuePair<string, float[]>("0", new float[6] {0,0,0,-710,0,0})
            };

            InitializeComponent();

            if (!allowCalibration)
                AutoCalibrate.Hide();

            con = new List<Button> { con1, con2, con3, con4 };
            loc = new List<Button> { loc1, loc2, loc3, loc4 };

            BuildSettingsTable();
            InitializeStickSensitivityProfiles();
            windowLayout = new MainWindowLayout(this);
        }

        internal string StickSensitivityX {
            get { return stickSensitivityXBox?.Text ?? ConfigurationManager.AppSettings["GyroStickSensitivityX"]; }
        }

        internal string StickSensitivityY {
            get { return stickSensitivityYBox?.Text ?? ConfigurationManager.AppSettings["GyroStickSensitivityY"]; }
        }

        internal void SetStickSensitivity(string x, string y, bool saveProfile) {
            if (stickSensitivityXBox != null)
                stickSensitivityXBox.Text = x;
            if (stickSensitivityYBox != null)
                stickSensitivityYBox.Text = y;
            if (!saveProfile)
                return;
            try {
                var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                GyroStickSensitivityProfiles.StoreCurrent(configuration, stickProfileEditor, x, y);
                configuration.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection(GyroStickSensitivityProfiles.SectionName);
            } catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException) {
                AppendTextBox("无法保存摇杆灵敏度配置。\r\n");
                Trace.WriteLine(error);
            }
        }

        private void InitializeStickSensitivityProfiles() {
            try {
                var configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                string x = ConfigurationManager.AppSettings[GyroStickSensitivityProfiles.XKey];
                string y = ConfigurationManager.AppSettings[GyroStickSensitivityProfiles.YKey];
                GyroStickSensitivityProfiles.Initialize(configuration, x, y);
                configuration.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection(GyroStickSensitivityProfiles.SectionName);

                int active = GyroStickSensitivityProfiles.ReadActive(configuration);
                GyroStickSensitivityProfiles.Select(stickProfileEditor, active);
                var values = GyroStickSensitivityProfiles.Read(configuration, active);
                if (values[0] != null && values[1] != null) {
                    stickSensitivityXBox.Text = values[0];
                    stickSensitivityYBox.Text = values[1];
                    if (values[0] != x || values[1] != y) {
                        ConfigurationManager.AppSettings[GyroStickSensitivityProfiles.XKey] = values[0];
                        ConfigurationManager.AppSettings[GyroStickSensitivityProfiles.YKey] = values[1];
                    }
                }
            } catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException) {
                AppendTextBox("无法读取摇杆灵敏度配置。\r\n");
                Trace.WriteLine(error);
            }
        }

        private static readonly Dictionary<string, string> SettingNames = new Dictionary<string, string> {
            { "GyroToJoyOrMouse", "陀螺仪输出模式" },
            { "IP", "体感服务器地址" },
            { "Port", "体感服务器端口" },
            { "MotionServer", "启用体感服务器" },
            { "LowFreqRumble", "低频震动频率" },
            { "HighFreqRumble", "高频震动频率" },
            { "EnableRumble", "启用震动" },
            { "EnableShakeInput", "启用摇晃输入" },
            { "ShakeInputSensitivity", "摇晃灵敏度" },
            { "ShakeInputDelay", "摇晃触发间隔" },
            { "SwapAB", "交换 A / B" },
            { "SwapXY", "交换 X / Y" },
            { "AllowCalibration", "显示自动校准按钮" },
            { "acc_sensiti", "加速度计灵敏度" },
            { "gyr_sensiti", "陀螺仪灵敏度" },
            { "stick_cal", "左摇杆校准值" },
            { "deadzone", "左摇杆死区" },
            { "stick2_cal", "右摇杆校准值" },
            { "deadzone2", "右摇杆死区" },
            { "GyroAnalogSliders", "倾斜控制模拟扳机" },
            { "GyroAnalogSensitivity", "体感扳机灵敏度" },
            { "PurgeAffectedDevices", "退出时清空隐藏设备" },
            { "PurgeWhitelist", "启动时清空白名单" },
            { "UseHIDG", "启用 HidGuardian" },
            { "HomeLEDOn", "HOME 键指示灯常亮" },
            { "UseIncrementalLights", "累加显示玩家指示灯" },
            { "UseFilteredIMU", "使用滤波后的 IMU 数据" },
            { "AHRS_beta", "AHRS 滤波系数" },
            { "GyroMouseSensitivityX", "体感鼠标横向灵敏度" },
            { "GyroMouseSensitivityY", "体感鼠标纵向灵敏度" },
            { "GyroStickSensitivityX", "体感摇杆横向灵敏度" },
            { "GyroStickSensitivityY", "体感摇杆纵向灵敏度" },
            { "GyroStickReduction", "体感摇杆范围缩减" },
            { "GyroHoldToggle", "按住手柄键启用体感" },
            { "GyroMouseLeftHanded", "使用左 Joy-Con 控制鼠标" },
            { "DragToggle", "按一下切换鼠标拖动" },
            { "ShowAsXInput", "输出为 Xbox 360 手柄" },
            { "ShowAsDS4", "输出为 DualShock 4 手柄" },
            { "AutoPowerOff", "退出时关闭手柄" },
            { "PowerOffInactivity", "闲置关机时间（分钟）" },
            { "HomeLongPowerOff", "允许长按 HOME 键关机" },
            { "ChangeOrientationDoubleClick", "双击摇杆切换方向" },
            { "DoNotRejoinJoycons", "拆分后不重新合并" },
            { "DebugType", "调试日志类别" },
        };

        private void BuildSettingsTable() {
            var settings = ConfigurationManager.AppSettings;
            var keys = settings.AllKeys.OrderBy(key =>
                key == GyroModeOptions.SettingKey ? 0 :
                key == GyroStickSensitivityProfiles.XKey ? 1 :
                key == GyroStickSensitivityProfiles.YKey ? 2 : 3).ToArray();
            settingsTable.SuspendLayout();
            settingsTable.RowCount = keys.Length + 1;
            int row = 0;
            foreach (string key in keys) {
                if (key == GyroStickSensitivityProfiles.XKey) {
                    settingsTable.Controls.Add(new Label {
                        Text = "摇杆灵敏度配置", AutoSize = true, Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(3, 3, 3, 3)
                    }, 0, row);
                    stickProfileEditor = GyroStickSensitivityProfiles.CreateEditor("摇杆灵敏度配置");
                    stickProfileEditor.Tag = GyroStickSensitivityProfiles.SectionName;
                    settingsTable.Controls.Add(stickProfileEditor, 1, row);
                    row++;
                }

                string caption = SettingNames.TryGetValue(key, out string name) ? name : key;
                Control editor;
                if (key == GyroModeOptions.SettingKey) {
                    editor = GyroModeOptions.CreateEditor(caption);
                    editor.Tag = key;
                    settingsTable.Controls.Add(editor, 0, row);
                    settingsTable.SetColumnSpan(editor, 2);
                    row++;
                    continue;
                }

                settingsTable.Controls.Add(new Label {
                    Text = caption, Tag = key, AutoSize = true, Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                }, 0, row);

                {
                    string value = settings[key];
                    if (Boolean.TryParse(value, out bool checkedValue)) {
                        editor = new CheckBox { Checked = checkedValue, AutoSize = true, MinimumSize = new Size(0, Font.Height + 10) };
                    } else {
                        var text = new TextBox {
                            Text = value, Width = 120,
                            Anchor = AnchorStyles.Top | AnchorStyles.Left,
                            Margin = new Padding(3, 3, 3, 3)
                        };
                        if (key == GyroStickSensitivityProfiles.XKey)
                            stickSensitivityXBox = text;
                        else if (key == GyroStickSensitivityProfiles.YKey)
                            stickSensitivityYBox = text;
                        editor = text;
                    }
                    editor.Tag = key;
                    editor.AccessibleName = caption;
                    editor.MouseClick += cbBox_Changed;
                }
                settingsTable.Controls.Add(editor, 1, row);
                row++;
            }
            settingsTable.ResumeLayout(true);
        }

        private void HideToTray() {
            this.WindowState = FormWindowState.Minimized;
            notifyIcon.Visible = true;
            notifyIcon.ShowBalloonTip(0);
            this.ShowInTaskbar = false;
            this.Hide();
        }

        private void ShowFromTray() {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            this.Icon = Properties.Resources.betterjoyforcemu_icon;
            notifyIcon.Visible = false;
        }

        private void MainForm_Resize(object sender, EventArgs e) {
            if (this.WindowState == FormWindowState.Minimized) {
                HideToTray();
            }
        }

        private void notifyIcon_MouseDoubleClick(object sender, MouseEventArgs e) {
            ShowFromTray();
        }

        private void MainForm_Load(object sender, EventArgs e) {
            Config.Init(caliData);

            Program.Start();

            passiveScanBox.Checked = Config.IntValue("ProgressiveScan") == 1;
            startInTrayBox.Checked = Config.IntValue("StartInTray") == 1;

            if (Config.IntValue("StartInTray") == 1) {
                HideToTray();
            } else {
                ShowFromTray();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e) {
            try {
                windowLayout?.SaveWindowSize();
                Program.Stop();
                Environment.Exit(0);
            } catch { }
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e) { // this does not work, for some reason. Fix before release
            try {
                Program.Stop();
                Close();
                Environment.Exit(0);
            } catch { }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            donationLink.LinkVisited = true;
            System.Diagnostics.Process.Start("http://paypal.me/DavidKhachaturov/5");
        }

        private void passiveScanBox_CheckedChanged(object sender, EventArgs e) {
            Config.SetValue("ProgressiveScan", passiveScanBox.Checked ? "1" : "0");
            Config.Save();
        }

        public void AppendTextBox(string value) { // https://stackoverflow.com/questions/519233/writing-to-a-textbox-from-another-thread
            if (InvokeRequired) {
                this.Invoke(new Action<string>(AppendTextBox), new object[] { value });
                return;
            }
            console.AppendText(value);
        }

        bool toRumble = Boolean.Parse(ConfigurationManager.AppSettings["EnableRumble"]);
        bool showAsXInput = Boolean.Parse(ConfigurationManager.AppSettings["ShowAsXInput"]);
        bool showAsDS4 = Boolean.Parse(ConfigurationManager.AppSettings["ShowAsDS4"]);

        public async void locBtnClickAsync(object sender, EventArgs e) {
            Button bb = sender as Button;

            if (bb.Tag.GetType() == typeof(Button)) {
                Button button = bb.Tag as Button;

                if (button.Tag.GetType() == typeof(Joycon)) {
                    Joycon v = (Joycon)button.Tag;
                    v.SetRumble(160.0f, 320.0f, 1.0f);
                    await Task.Delay(300);
                    v.SetRumble(160.0f, 320.0f, 0);
                }
            }
        }

        bool doNotRejoin = Boolean.Parse(ConfigurationManager.AppSettings["DoNotRejoinJoycons"]);

        public void conBtnClick(object sender, EventArgs e) {
            Button button = sender as Button;

            if (button.Tag.GetType() == typeof(Joycon)) {
                Joycon v = (Joycon)button.Tag;

                if (v.other == null && !v.isPro) { // needs connecting to other joycon (so messy omg)
                    bool succ = false;

                    if (Program.mgr.j.Count == 1 || doNotRejoin) { // when want to have a single joycon in vertical mode
                        v.other = v; // hacky; implement check in Joycon.cs to account for this
                        succ = true;
                    } else {
                        foreach (Joycon jc in Program.mgr.j) {
                            if (!jc.isPro && jc.isLeft != v.isLeft && jc != v && jc.other == null) {
                                v.other = jc;
                                jc.other = v;

                                if (v.out_xbox != null) {
                                    v.out_xbox.Disconnect();
                                    v.out_xbox = null;
                                }

                                if (v.out_ds4 != null) {
                                    v.out_ds4.Disconnect();
                                    v.out_ds4 = null;
                                }

                                // setting the other joycon's button image
                                foreach (Button b in con)
                                    if (b.Tag == jc)
                                        b.BackgroundImage = jc.isLeft ? Properties.Resources.jc_left : Properties.Resources.jc_right;

                                succ = true;
                                break;
                            }
                        }
                    }

                    if (succ)
                        foreach (Button b in con)
                            if (b.Tag == v)
                                b.BackgroundImage = v.isLeft ? Properties.Resources.jc_left : Properties.Resources.jc_right;
                } else if (v.other != null && !v.isPro) { // needs disconnecting from other joycon
                    ReenableViGEm(v);
                    ReenableViGEm(v.other);

                    button.BackgroundImage = v.isLeft ? Properties.Resources.jc_left_s : Properties.Resources.jc_right_s;

                    foreach (Button b in con)
                        if (b.Tag == v.other)
                            b.BackgroundImage = v.other.isLeft ? Properties.Resources.jc_left_s : Properties.Resources.jc_right_s;

                    v.other.other = null;
                    v.other = null;
                }
            }
        }

        private void startInTrayBox_CheckedChanged(object sender, EventArgs e) {
            Config.SetValue("StartInTray", startInTrayBox.Checked ? "1" : "0");
            Config.Save();
        }

        private void btn_open3rdP_Click(object sender, EventArgs e) {
            _3rdPartyControllers partyForm = new _3rdPartyControllers();
            partyForm.ShowDialog();
        }

        private void settingsApply_Click(object sender, EventArgs e) {
            try {
                var configFile = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var settings = configFile.AppSettings.Settings;
                for (int row = 0; row < settingsTable.RowCount; row++) {
                    var editor = settingsTable.GetControlFromPosition(1, row);
                    if (editor.Tag is string key)
                        StoreAppSetting(settings[key], editor);
                }
                GyroStickSensitivityProfiles.StoreCurrent(configFile, stickProfileEditor, stickSensitivityXBox.Text, stickSensitivityYBox.Text);
                GyroModeOptions.StoreCurrentMappings(configFile);
                configFile.Save(ConfigurationSaveMode.Modified);
            } catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException) {
                AppendTextBox("无法保存应用设置。\r\n");
                return;
            }

            ConfigurationManager.AppSettings["AutoPowerOff"] = "false";  // Prevent joycons poweroff when applying settings
            Application.Restart();
            Environment.Exit(0);
        }

        void ReenableViGEm(Joycon v) {
            if (showAsXInput && v.out_xbox == null) {
                v.out_xbox = new Controller.OutputControllerXbox360();

                if (toRumble)
                    v.out_xbox.FeedbackReceived += v.ReceiveRumble;
                v.out_xbox.Connect();
            }

            if (showAsDS4 && v.out_ds4 == null) {
                v.out_ds4 = new Controller.OutputControllerDualShock4();

                if (toRumble)
                    v.out_ds4.FeedbackReceived += v.Ds4_FeedbackReceived;
                v.out_ds4.Connect();
            }
        }

        private void foldLbl_Click(object sender, EventArgs e) {
            windowLayout.ToggleSettings();
        }

        private void cbBox_Changed(object sender, EventArgs e) {
            var editor = (Control)sender;
            var key = (string)editor.Tag;
            try {
                var configFile = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var setting = configFile.AppSettings.Settings[key];
                if (setting == null)
                    return;

                StoreAppSetting(setting, editor);
                configFile.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
                if (key == "HomeLEDOn") {
                    bool on = Boolean.Parse(setting.Value);
                    foreach (Joycon j in Program.mgr.j)
                        j.SetHomeLight(on);
                }
            } catch (Exception error) when (error is ConfigurationErrorsException || error is IOException || error is UnauthorizedAccessException) {
                AppendTextBox("无法保存应用设置。\r\n");
                Trace.WriteLine(error);
            }
        }

        private static void StoreAppSetting(KeyValueConfigurationElement setting, Control editor) {
            if (setting == null)
                return;
            if (editor is CheckBox box)
                setting.Value = box.Checked ? "true" : "false";
            else if (editor is TextBox text)
                setting.Value = text.Text.ToLowerInvariant();
        }

        private void StartCalibrate(object sender, EventArgs e) {
            if (Program.mgr.j.Count == 0) {
                this.console.Text = "请先连接一个 Pro 手柄。";
                return;
            }
            if (Program.mgr.j.Count > 1) {
                this.console.Text = "每次只能校准一个手柄，请断开其他手柄。";
                return;
            }
            this.AutoCalibrate.Enabled = false;
            countDown = new Timer();
            this.count = 4;
            this.CountDown(null, null);
            countDown.Tick += new EventHandler(CountDown);
            countDown.Interval = 1000;
            countDown.Enabled = true;
        }

        private void StartGetData() {
            this.xG.Clear(); this.yG.Clear(); this.zG.Clear();
            this.xA.Clear(); this.yA.Clear(); this.zA.Clear();
            countDown = new Timer();
            this.count = 3;
            this.calibrate = true;
            countDown.Tick += new EventHandler(CalcData);
            countDown.Interval = 1000;
            countDown.Enabled = true;
        }

        private void btn_reassign_open_Click(object sender, EventArgs e) {
            using (var mapForm = new Reassign())
                mapForm.ShowDialog(this);
        }

        private void CountDown(object sender, EventArgs e) {
            if (this.count == 0) {
                this.console.Text = "正在校准……";
                countDown.Stop();
                this.StartGetData();
            } else {
                this.console.Text = "请把手柄平放并保持静止。\r\n";
                this.console.Text += "将在 " + this.count + " 秒后开始校准。";
                this.count--;
            }
        }
        private void CalcData(object sender, EventArgs e) {
            if (this.count == 0) {
                countDown.Stop();
                this.calibrate = false;
                string serNum = Program.mgr.j.First().serial_number;
                int serIndex = this.findSer(serNum);
                float[] Arr = new float[6] { 0, 0, 0, 0, 0, 0 };
                if (serIndex == -1) {
                    this.caliData.Add(new KeyValuePair<string, float[]>(
                         serNum,
                         Arr
                    ));
                } else {
                    Arr = this.caliData[serIndex].Value;
                }
                Random rnd = new Random();
                Arr[0] = (float)quickselect_median(this.xG, rnd.Next);
                Arr[1] = (float)quickselect_median(this.yG, rnd.Next);
                Arr[2] = (float)quickselect_median(this.zG, rnd.Next);
                Arr[3] = (float)quickselect_median(this.xA, rnd.Next);
                Arr[4] = (float)quickselect_median(this.yA, rnd.Next);
                Arr[5] = (float)quickselect_median(this.zA, rnd.Next) - 4010; //Joycon.cs acc_sen 16384
                this.console.Text += "校准已完成。\r\n";
                Config.SaveCaliData(this.caliData);
                Program.mgr.j.First().getActiveData();
                this.AutoCalibrate.Enabled = true;
            } else {
                this.count--;
            }

        }
        private double quickselect_median(List<int> l, Func<int, int> pivot_fn) {
            int ll = l.Count;
            if (ll % 2 == 1) {
                return this.quickselect(l, ll / 2, pivot_fn);
            } else {
                return 0.5 * (quickselect(l, ll / 2 - 1, pivot_fn) + quickselect(l, ll / 2, pivot_fn));
            }
        }

        private int quickselect(List<int> l, int k, Func<int, int> pivot_fn) {
            if (l.Count == 1 && k == 0) {
                return l[0];
            }
            int pivot = l[pivot_fn(l.Count)];
            List<int> lows = l.Where(x => x < pivot).ToList();
            List<int> highs = l.Where(x => x > pivot).ToList();
            List<int> pivots = l.Where(x => x == pivot).ToList();
            if (k < lows.Count) {
                return quickselect(lows, k, pivot_fn);
            } else if (k < (lows.Count + pivots.Count)) {
                return pivots[0];
            } else {
                return quickselect(highs, k - lows.Count - pivots.Count, pivot_fn);
            }
        }

        public float[] activeCaliData(string serNum) {
            for (int i = 0; i < this.caliData.Count; i++) {
                if (this.caliData[i].Key == serNum) {
                    return this.caliData[i].Value;
                }
            }
            return this.caliData[0].Value;
        }

        private int findSer(string serNum) {
            for (int i = 0; i < this.caliData.Count; i++) {
                if (this.caliData[i].Key == serNum) {
                    return i;
                }
            }
            return -1;
        }
    }
}
