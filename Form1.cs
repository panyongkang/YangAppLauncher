using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.Json;
#nullable disable

namespace YangAppLauncher
{
    public class AppInfo
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string IconStr { get; set; } = "📌";
        public string LocalIconPath { get; set; } = "";
        public bool IsDefault { get; set; } = false;
    }

    public partial class Form1 : Form
    {
        private readonly string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "apps_config.json");
        private readonly string iconDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons");

        private List<AppInfo> apps = new List<AppInfo>();
        private readonly List<CheckBox> checkBoxes = new List<CheckBox>();

        private FlowLayoutPanel flowContainer;
        private FlowLayoutPanel bottomFlowPanel;
        private Panel header;

        // 配色方案
        private readonly Color primaryColor = Color.FromArgb(74, 107, 255);
        private readonly Color headerColor = Color.FromArgb(52, 73, 94);
        private readonly Color bgColor = Color.FromArgb(245, 247, 250);

        public Form1()
        {
            InitializeComponent();
            this.Controls.Clear();

            // 动态获取当前程序集的主版本和次版本（例如 1.1）
            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            this.Text = $"🌞 向阳应用启动面板 v{version.Major}.{version.Minor}";
            this.Size = new Size(1020, 720);
            this.MinimumSize = new Size(920, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = bgColor;

            LoadAllApps();
            InitializeUI();

            this.ResumeLayout(true);
            this.PerformLayout();
        }

        #region 📂 数据层

        private void LoadAllApps()
        {
            var baseApps = GetDefaultApps();
            var appMap = baseApps.ToDictionary(x => x.Name, x => x, StringComparer.OrdinalIgnoreCase);

            if (File.Exists(configPath))
            {
                try
                {
                    string json = File.ReadAllText(configPath);
                    var localApps = JsonSerializer.Deserialize<List<AppInfo>>(json) ?? new List<AppInfo>();

                    foreach (var local in localApps)
                    {
                        if (string.IsNullOrWhiteSpace(local.Name)) continue;

                        if (appMap.ContainsKey(local.Name))
                        {
                            if (!string.IsNullOrEmpty(local.Path))
                                appMap[local.Name].Path = local.Path;
                            appMap[local.Name].IconStr = local.IconStr ?? appMap[local.Name].IconStr;
                            appMap[local.Name].LocalIconPath = local.LocalIconPath ?? appMap[local.Name].LocalIconPath;
                            appMap[local.Name].IsDefault = local.IsDefault;
                        }
                        else
                        {
                            appMap[local.Name] = local;
                        }
                    }
                }
                catch { }
            }

            apps = appMap.Values.ToList();
        }

        private List<AppInfo> GetDefaultApps()
        {
            return new List<AppInfo>
      {
        new AppInfo { Name = "记事本", Path = "notepad.exe", IconStr = "📄", IsDefault = true },
        new AppInfo { Name = "计算器", Path = "calc.exe", IconStr = "🔢", IsDefault = false },
        new AppInfo { Name = "画图", Path = "mspaint.exe", IconStr = "🎨", IsDefault = false },
        new AppInfo { Name = "CMD", Path = "cmd.exe", IconStr = "⚙️", IsDefault = false },
        new AppInfo { Name = "PowerShell", Path = "powershell.exe", IconStr = "⚙️", IsDefault = false }
      };
        }

        private void SaveConfig()
        {
            try
            {
                var defaultAppsList = GetDefaultApps();
                var customOrModifiedApps = new List<AppInfo>();

                foreach (var app in apps)
                {
                    var matchedDefault = defaultAppsList.FirstOrDefault(d => string.Equals(d.Name, app.Name, StringComparison.OrdinalIgnoreCase));

                    if (matchedDefault == null)
                    {
                        customOrModifiedApps.Add(app);
                    }
                    else
                    {
                        if (app.IsDefault != matchedDefault.IsDefault || app.Path != matchedDefault.Path)
                        {
                            customOrModifiedApps.Add(app);
                        }
                    }
                }

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string json = JsonSerializer.Serialize(customOrModifiedApps, options);
                File.WriteAllText(configPath, json);
            }
            catch { }
        }

        #endregion

        #region 🎨 UI层

        private void InitializeUI()
        {
            this.Controls.Clear();

            // ========== 创建 Header ==========
            header = new Panel { Dock = DockStyle.Top, Height = 64 };
            header.BackColor = headerColor;

            Label title = new Label
            {
                Text = "🌞 向阳应用批量启动面板",
                Font = new Font("微软雅黑", 16, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            header.Controls.Add(title);

            // ========== 创建中间卡片容器 ==========
            flowContainer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20, 20, 20, 20),
                BackColor = bgColor
            };

            flowContainer.AllowDrop = true;
            flowContainer.DragEnter += (s, e) => {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            flowContainer.DragDrop += FlowContainer_DragDrop;

            // ========== 创建底部按钮栏 ==========
            bottomFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 72,
                Padding = new Padding(15, 15, 15, 15),
                BackColor = Color.White,
                WrapContents = false
            };

            // ★★★★★ 核心修复：Dock 控件添加顺序 ★★★★★
            // WinForms 的 Dock 按 Z-order 反向处理（最后添加的先 Dock）
            // Fill 控件必须【最先添加】→ 它在 Z-order 最底层 → 最后 Dock → 占据剩余空间
            // Top/Bottom 控件【后添加】→ 它们在 Z-order 顶层 → 先 Dock → 占据边缘
            //
            // 原代码顺序错误：header(Top) → flowContainer(Fill) → bottomFlowPanel(Bottom)
            // 导致 Fill 在 Top 之前 Dock，吞掉全部空间，header 被覆盖！
            this.Controls.Add(flowContainer);    // 1. Fill 先添加（最重要！）
            this.Controls.Add(bottomFlowPanel);  // 2. Bottom 后添加
            this.Controls.Add(header);           // 3. Top 后添加

            // ========== 创建按钮 ==========
            Button btnAll = CreateStyledButton("☑️ 全选", 88, Color.FromArgb(238, 240, 245));
            btnAll.Click += (s, e) => checkBoxes.ForEach(c => c.Checked = true);

            Button btnInvert = CreateStyledButton("🔲 反选", 88, Color.FromArgb(238, 240, 245));
            btnInvert.Click += (s, e) => checkBoxes.ForEach(c => c.Checked = !c.Checked);

            Button btnSave = CreateStyledButton("💾 保存默认", 108, Color.FromArgb(76, 175, 80));
            btnSave.Click += SaveDefaults_Click;

            Button btnReset = CreateStyledButton("🌱 恢复默认", 108, Color.FromArgb(33, 150, 243));
            btnReset.Click += (s, e) => checkBoxes.ForEach(cb => { if (cb.Tag is AppInfo app) cb.Checked = app.IsDefault; });

            Button btnAdd = CreateStyledButton("➕ 新增应用", 108, Color.FromArgb(238, 240, 245));
            btnAdd.Click += BtnAddApp_Click;

            Button btnDelete = CreateStyledButton("❌ 删除应用", 108, Color.FromArgb(244, 67, 54));
            btnDelete.Click += BtnDelete_Click;

            Button btnRefresh = CreateStyledButton("🔄 刷新面板", 108, Color.FromArgb(255, 193, 7));
            btnRefresh.Click += (s, e) => { LoadAllApps(); RenderAppCards(); };

            Button btnLaunch = CreateStyledButton("🚀 启动选中程序", 160, primaryColor, isPrimary: true);
            btnLaunch.Click += Launch_Click;

            bottomFlowPanel.Controls.AddRange(new Control[] {
        btnAll, btnInvert, btnSave, btnReset,
        btnAdd, btnDelete, btnRefresh, btnLaunch
      });

            RenderAppCards();
        }

        /// <summary>
        /// 统一创建美化按钮：FlatStyle + 悬停效果 + 圆角边框
        /// </summary>
        private Button CreateStyledButton(string text, int width, Color backColor, bool isPrimary = false)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 42),
                BackColor = backColor,
                ForeColor = isPrimary ? Color.White : Color.FromArgb(55, 60, 70),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("微软雅黑", isPrimary ? 10f : 9f, isPrimary ? FontStyle.Bold : FontStyle.Regular),
                Margin = new Padding(5, 0, 5, 0),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(backColor, 0.15f);
            btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(backColor, 0.1f);
            return btn;
        }

        private void RenderAppCards()
        {
            flowContainer.Controls.Clear();
            checkBoxes.Clear();

            string[] randomEmojis = { "🚀", "💻", "🛠️", "🎯", "🔥", "✨", "🌟", "⚡", "🔮" };
            Random rand = new Random();

            foreach (var app in apps)
            {
                string cleanPath = app.Path?.Replace("\\\\", "\\").Trim() ?? "";
                bool exists = !cleanPath.Contains("\\") || File.Exists(cleanPath);

                Color normalColor = exists ? Color.White : Color.FromArgb(255, 245, 245);
                Color hoverColor = exists ? Color.FromArgb(250, 250, 252) : Color.FromArgb(255, 248, 248);

                Panel card = new Panel
                {
                    Size = new Size(290, 68),
                    Margin = new Padding(10),
                    BackColor = normalColor
                };

                // 绘制圆角边框
                card.Paint += (s, e) =>
                {
                    var p = s as Panel;
                    if (p == null) return;
                    Color borderColor = exists ? Color.FromArgb(225, 228, 235) : Color.FromArgb(255, 200, 200);
                    using (Pen pen = new Pen(borderColor, 1))
                    using (var path = GetRoundedRectPath(new Rectangle(0, 0, p.Width - 1, p.Height - 1), 8))
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        e.Graphics.DrawPath(pen, path);
                    }
                };

                // 悬停高亮效果
                card.MouseEnter += (s, e) => card.BackColor = hoverColor;
                card.MouseLeave += (s, e) => card.BackColor = normalColor;

                // 图标 / Emoji
                PictureBox picIcon = new PictureBox
                {
                    Size = new Size(28, 28),
                    Location = new Point(16, 20),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    BackColor = Color.Transparent
                };
                Label lblEmoji = new Label
                {
                    AutoSize = true,
                    Location = new Point(16, 18),
                    Font = new Font("Segoe UI Emoji", 14f),
                    BackColor = Color.Transparent
                };

                if (exists && !string.IsNullOrEmpty(app.LocalIconPath) && File.Exists(app.LocalIconPath))
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(app.LocalIconPath);
                        using (MemoryStream ms = new MemoryStream(bytes))
                        {
                            picIcon.Image = Image.FromStream(ms);
                        }
                        card.Controls.Add(picIcon);
                    }
                    catch
                    {
                        lblEmoji.Text = string.IsNullOrEmpty(app.IconStr) ? randomEmojis[rand.Next(randomEmojis.Length)] : app.IconStr;
                        card.Controls.Add(lblEmoji);
                    }
                }
                else
                {
                    lblEmoji.Text = string.IsNullOrEmpty(app.IconStr) ? randomEmojis[rand.Next(randomEmojis.Length)] : app.IconStr;
                    card.Controls.Add(lblEmoji);
                }

                CheckBox cb = new CheckBox
                {
                    Text = app.Name,
                    Checked = app.IsDefault,
                    Tag = app,
                    Location = new Point(64, 22),
                    Width = 220,
                    Height = 26,
                    Font = new Font("微软雅黑", 10f),
                    BackColor = Color.Transparent
                };
                if (!exists) cb.ForeColor = Color.DarkGray;

                card.Controls.Add(cb);
                flowContainer.Controls.Add(card);
                checkBoxes.Add(cb);
            }
        }

        /// <summary>
        /// 生成圆角矩形路径
        /// </summary>
        private GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }

        #endregion

        #region ⚡ 业务层

        private void FlowContainer_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null || files.Length == 0) return;

            if (!Directory.Exists(iconDir)) Directory.CreateDirectory(iconDir);
            int addCount = 0;

            foreach (string file in files)
            {
                string realPath = file;
                if (file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    realPath = GetShortcutTargetSafe(file);
                }

                string name = Path.GetFileNameWithoutExtension(file);
                if (apps.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;

                var newApp = new AppInfo { Name = name, Path = realPath, IsDefault = true };

                try
                {
                    if (File.Exists(realPath))
                    {
                        using (Icon icon = Icon.ExtractAssociatedIcon(realPath))
                        {
                            if (icon != null)
                            {
                                string savePath = Path.Combine(iconDir, $"{name}.png");
                                icon.ToBitmap().Save(savePath, System.Drawing.Imaging.ImageFormat.Png);
                                newApp.LocalIconPath = savePath;
                            }
                        }
                    }
                }
                catch { newApp.IconStr = "📌"; }

                apps.Add(newApp);
                addCount++;
            }

            if (addCount > 0)
            {
                SaveConfig();
                RenderAppCards();
                MessageBox.Show($"🎉 成功智能提取并追加了 {addCount} 个全新应用！", "提示");
            }
        }

        private void BtnAddApp_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "请选择要加入面板的应用程序";
                ofd.Filter = "可执行程序 (*.exe;*.lnk)|*.exe;*.lnk|所有文件 (*.*)|*.*";
                ofd.Multiselect = true;

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    if (!Directory.Exists(iconDir)) Directory.CreateDirectory(iconDir);
                    int addCount = 0;

                    foreach (string file in ofd.FileNames)
                    {
                        string realPath = file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? GetShortcutTargetSafe(file) : file;
                        string name = Path.GetFileNameWithoutExtension(file);

                        if (apps.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;

                        var newApp = new AppInfo { Name = name, Path = realPath, IsDefault = true };
                        try
                        {
                            if (File.Exists(realPath))
                            {
                                using (Icon icon = Icon.ExtractAssociatedIcon(realPath))
                                {
                                    if (icon != null)
                                    {
                                        string savePath = Path.Combine(iconDir, $"{name}.png");
                                        icon.ToBitmap().Save(savePath, System.Drawing.Imaging.ImageFormat.Png);
                                        newApp.LocalIconPath = savePath;
                                    }
                                }
                            }
                        }
                        catch { newApp.IconStr = "📌"; }

                        apps.Add(newApp);
                        addCount++;
                    }

                    if (addCount > 0)
                    {
                        SaveConfig();
                        RenderAppCards();
                    }
                }
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var checkedApps = checkBoxes.Where(cb => cb.Checked).Select(cb => cb.Tag as AppInfo).ToList();
            if (checkedApps.Count == 0)
            {
                MessageBox.Show("请先勾选需要从面板移除的应用！", "提示");
                return;
            }

            if (MessageBox.Show($"确定要从当前面板移除这 {checkedApps.Count} 个应用吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                var defaultNames = GetDefaultApps().Select(x => x.Name).ToList();

                foreach (var app in checkedApps)
                {
                    if (app == null) continue;
                    if (defaultNames.Contains(app.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        MessageBox.Show($"系统内置底座应用【{app.Name}】受到核心保护，不予移除！", "保护提示");
                        continue;
                    }

                    // 1. 从内存列表移除
                    apps.Remove(app);

                    // 2. 顺手物理删除 icons 文件夹下的对应图片文件
                    string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", $"{app.Name}.png");
                    if (File.Exists(iconPath))
                    {
                        try
                        {
                            File.Delete(iconPath);
                        }
                        catch (Exception ex)
                        {
                            // 打印日志，防止因为极个别情况下的系统延迟锁死导致程序崩溃
                            System.Diagnostics.Debug.WriteLine($"图片删除失败: {ex.Message}");
                        }
                    }
                }

                // 3. 固化配置并重新渲染界面
                SaveConfig();
                RenderAppCards();
            }
        }

        private void SaveDefaults_Click(object sender, EventArgs e)
        {
            foreach (var cb in checkBoxes)
            {
                if (cb.Tag is AppInfo app)
                    app.IsDefault = cb.Checked;
            }
            SaveConfig();
            MessageBox.Show("✅ 默认勾选配置已成功锁定存盘！", "成功");
        }

        private void Launch_Click(object sender, EventArgs e)
        {
            int success = 0;
            List<string> errors = new List<string>();

            foreach (var cb in checkBoxes)
            {
                if (!cb.Checked) continue;

                if (cb.Tag is AppInfo app)
                {
                    string path = app.Path?.Replace("\\\\", "\\").Trim() ?? "";
                    if (!string.IsNullOrEmpty(path))
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                            success++;
                        }
                        catch { errors.Add(app.Name); }
                    }
                }
            }

            if (success == 0 && errors.Count == 0)
            {
                MessageBox.Show("请至少勾选一个你想批量启动的程序！", "提示");
            }
            else if (errors.Count > 0)
            {
                MessageBox.Show($"成功拉起 {success} 个应用。\n失败：{string.Join("\n", errors)}", "启动提示");
            }
            else
            {
                MessageBox.Show($"🎉 成功批量并发启动 {success} 个程序！", "启动成功");
            }
        }

        #endregion

        #region 🦾 快捷方式穿透解析器

        private string GetShortcutTargetSafe(string lnkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("Wscript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(lnkPath);
                string target = shortcut.TargetPath;

                Marshal.ReleaseComObject(shortcut);
                Marshal.ReleaseComObject(shell);

                return string.IsNullOrEmpty(target) ? lnkPath : target;
            }
            catch { return lnkPath; }
        }

        #endregion
    }
}