using File_Manager;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace File_Manager
{
    public partial class Form1 : Form
    {
        private readonly SyncLogger _logger;
        private readonly FileOperationsManager _fileManager;
        private readonly ThreadedTasksManager _threadManager;

        private string _currentDirectory = "";
        private string _selectedBadge = "DIR";
        private bool _selectedIsFolder = true;
        private int _diskUsedPercent = 68;

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        public Form1()
        {
            InitializeComponent();

            _logger = new SyncLogger();
            _fileManager = new FileOperationsManager();
            _threadManager = new ThreadedTasksManager(_logger);

            _logger.OnStatsUpdated += summary => SafeUI(() => lblStatsSummary.Text = summary);
            _logger.OnNewLogAdded += (timeAndThread, msg, color) => SafeUI(() =>
            {
                ListViewItem item = new ListViewItem(new string[] { timeAndThread, msg }) { ForeColor = color };
                lvOperationsLog.Items.Insert(0, item);
            });

            _threadManager.OnProgressChanged += (title, percent, threadName, isRunning) => SafeUI(() =>
            {
                lblOpTitle.Text = title;
                prgOperation.Value = Math.Max(0, Math.Min(100, percent));
                lblOpPercent.Text = $"{prgOperation.Value}%";
                lblOpTimer.Text = $"🔄  Running in: {threadName}";
                btnCancelOp.Enabled = isRunning;
                lblStatusText.Text = isRunning ? title : "Ready...";
            });
        }

        private void SafeUI(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired) BeginInvoke(action);
            else action();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            cmbOperations.SelectedIndex = 0;
            string docsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            cmbPath.Items.AddRange(new object[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                docsPath,
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                "C:\\"
            });

            LoadDirectory(docsPath);
        }

        private void LoadDirectory(string path)
        {
            if (path == "This PC")
            {
                _currentDirectory = "This PC";
                cmbPath.Text = "This PC";
                lblFolderHeader.Text = "🏠  This PC (Drives)";
                PopulateListView(_fileManager.GetDrives());
                return;
            }

            if (!Directory.Exists(path))
            {
                MessageBox.Show($"Directory not found:\n{path}", "Path Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _currentDirectory = path;
                cmbPath.Text = path;
                string title = Path.GetFileName(path.TrimEnd('\\'));
                lblFolderHeader.Text = $"📁  {(string.IsNullOrEmpty(title) ? path : title)}";

                PopulateListView(_fileManager.GetDirectoryItems(path));

                _diskUsedPercent = _fileManager.GetDriveUsedPercent(path, out string diskSummary);
                lblDiskText.Text = diskSummary;
                picDiskGraphic.Invalidate();
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied to this folder.", "Permission Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PopulateListView(List<FileItemModel> items)
        {
            lvFiles.BeginUpdate();
            lvFiles.Items.Clear();
            foreach (var item in items)
            {
                ListViewItem lvi = new ListViewItem(new string[]
                {
                    item.DisplayName, item.Type, item.SizeText, item.ModifiedDate
                })
                { Tag = item.FullPath };
                lvFiles.Items.Add(lvi);
            }
            lvFiles.EndUpdate();
        }

        private string GetSelectedPath() => lvFiles.SelectedItems.Count > 0 ? lvFiles.SelectedItems[0].Tag as string : null;

        private void cmbOperations_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbOperations.SelectedIndex <= 0) return;
            string op = cmbOperations.SelectedItem.ToString();
            cmbOperations.SelectedIndex = 0;

            switch (op)
            {
                case "Create File": HandleCreateFile(); break;
                case "Create Folder": HandleCreateFolder(); break;
                case "Delete": HandleDelete(); break;
                case "Read File": HandleReadFile(); break;
                case "Write File": HandleWriteFile(); break;
                case "Copy/Move": HandleCopyOrMove(); break;
                case "Open": HandleOpen(); break;
                case "Search Files": HandleSearch(); break;
                case "Get Drive Info":
                    _logger.Log("Displayed System Drive Information");
                    DialogsHelper.ShowDriveInfoWindow(this);
                    break;
            }
        }

        private void HandleCreateFile()
        {
            if (!Directory.Exists(_currentDirectory)) return;
            string name = DialogsHelper.ShowInputBox(this, "Enter new file name:", "Create File", "NewFile.txt");
            if (string.IsNullOrWhiteSpace(name)) return;

            try
            {
                _fileManager.CreateFile(_currentDirectory, name);
                LoadDirectory(_currentDirectory);
                _logger.Log($"Created file: {name}", "CREATED");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void HandleCreateFolder()
        {
            if (!Directory.Exists(_currentDirectory)) return;
            string name = DialogsHelper.ShowInputBox(this, "Enter new folder name:", "Create Folder", "NewFolder");
            if (string.IsNullOrWhiteSpace(name)) return;

            try
            {
                _fileManager.CreateFolder(_currentDirectory, name);
                LoadDirectory(_currentDirectory);
                _logger.Log($"Created folder: {name}", "CREATED");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void HandleDelete()
        {
            string path = GetSelectedPath();
            if (string.IsNullOrEmpty(path)) return;

            string name = Path.GetFileName(path);
            if (MessageBox.Show($"Delete '{name}' permanently?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                _fileManager.DeleteItem(path);
                LoadDirectory(_currentDirectory);
                _logger.Log($"Deleted: {name}", "DELETED");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void HandleReadFile()
        {
            string path = GetSelectedPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            _threadManager.ReadFileAsync(path,
                content => SafeUI(() => DialogsHelper.ShowTextEditor(this, $"Read — {Path.GetFileName(path)}", content, true)),
                err => SafeUI(() => MessageBox.Show(err, "Read Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
        }

        private void HandleWriteFile()
        {
            string path = GetSelectedPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            string currentText = "";
            try { currentText = File.ReadAllText(path); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Read Error", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }

            string updatedText = DialogsHelper.ShowTextEditor(this, $"Write — {Path.GetFileName(path)}", currentText, false);
            if (updatedText == null) return;

            _threadManager.WriteFileAsync(path, updatedText,
                () => SafeUI(() => LoadDirectory(_currentDirectory)),
                err => SafeUI(() => MessageBox.Show(err, "Write Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
        }

        private void HandleCopyOrMove()
        {
            string path = GetSelectedPath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            DialogResult choice = MessageBox.Show("Yes = COPY file\nNo = MOVE file", "Copy / Move", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (choice == DialogResult.Cancel) return;

            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() != DialogResult.OK) return;

                _threadManager.CopyOrMoveAsync(path, fbd.SelectedPath, choice == DialogResult.No,
                    () => SafeUI(() => LoadDirectory(_currentDirectory)),
                    err => SafeUI(() => MessageBox.Show(err, "Transfer Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
            }
        }

        private void HandleOpen()
        {
            string path = GetSelectedPath();
            if (string.IsNullOrEmpty(path)) return;

            string name = Path.GetFileName(path.TrimEnd('\\'));
            if (Directory.Exists(path))
            {
                LoadDirectory(path);
                _logger.Log($"Opened folder: {(string.IsNullOrEmpty(name) ? path : name)}", "OPENED");
            }
            else if (File.Exists(path))
            {
                _fileManager.OpenFileWithDefaultApp(path);
                _logger.Log($"Opened file: {name}", "OPENED");
            }
        }

        private void HandleSearch(string preset = null)
        {
            string query = preset ?? DialogsHelper.ShowInputBox(this, "Search keyword:", "Search Files", "");
            if (string.IsNullOrWhiteSpace(query) || !Directory.Exists(_currentDirectory)) return;

            _threadManager.SearchFilesAsync(_currentDirectory, query,
                results => SafeUI(() =>
                {
                    lblFolderHeader.Text = $"🔍  Search Results: \"{query}\" ({results.Count})";
                    PopulateListView(results);
                }),
                err => SafeUI(() => MessageBox.Show(err, "Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
        }

        private void lvFiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            string path = GetSelectedPath();
            var details = _fileManager.GetItemDetails(path);
            if (details == null) return;

            _selectedIsFolder = details.IsFolder;
            _selectedBadge = details.ExtensionBadge;

            lblDetailName.Text = details.Name;
            lblDetailType.Text = details.Type;
            lblSizeValue.Text = details.SizeText;
            lblLocValue.Text = details.FullPath;
            lblModValue.Text = details.ModifiedDate;
            lblCreatedValue.Text = details.CreatedDate;
            lblAttrValue.Text = details.Attributes;
            picDetailIcon.Invalidate();
        }

        private void lvFiles_DoubleClick(object sender, EventArgs e) => HandleOpen();

        private void SidebarButton_Click(object sender, EventArgs e)
        {
            Button clicked = sender as Button;
            if (clicked == null) return;

            Button[] navButtons = { btnThisPC, btnDesktop, btnDocuments, btnPictures, btnMusic, btnVideos, btnLocalDisk, btnRecycleBin };
            foreach (Button b in navButtons)
            {
                b.BackColor = Color.FromArgb(35, 48, 68);
                b.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            }

            clicked.BackColor = Color.FromArgb(43, 84, 142);
            clicked.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            pnlActiveNav.Top = clicked.Top;

            string target = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (clicked == btnThisPC) target = "This PC";
            else if (clicked == btnDesktop) target = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            else if (clicked == btnPictures) target = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            else if (clicked == btnMusic) target = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            else if (clicked == btnVideos) target = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            else if (clicked == btnLocalDisk) target = "C:\\";
            else if (clicked == btnRecycleBin) target = Path.GetTempPath();

            LoadDirectory(target);
            _logger.Log($"Navigated to: {clicked.Text.Substring(clicked.Text.IndexOf(' ') + 1).Trim()}", "OPENED");
        }

        private void picBrandLogo_Paint(object sender, PaintEventArgs e) =>
            CustomGraphicsRenderer.DrawBrandLogo(e.Graphics, picBrandLogo.Width, picBrandLogo.Height);

        private void picDetailIcon_Paint(object sender, PaintEventArgs e) =>
            CustomGraphicsRenderer.DrawFileDetailIcon(e.Graphics, _selectedIsFolder, _selectedBadge);

        private void picDiskGraphic_Paint(object sender, PaintEventArgs e) =>
            CustomGraphicsRenderer.DrawDiskUsageBar(e.Graphics, picDiskGraphic.Width, picDiskGraphic.Height, _diskUsedPercent);

        private void picDiskGraphic_Click(object sender, EventArgs e) => DialogsHelper.ShowDriveInfoWindow(this);

        private void btnBackUp_Click(object sender, EventArgs e)
        {
            if (_currentDirectory == "This PC") return;
            DirectoryInfo parent = Directory.GetParent(_currentDirectory);
            LoadDirectory(parent != null ? parent.FullName : "This PC");
        }

        private void cmbPath_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadDirectory(cmbPath.Text.Trim()); }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                if (fbd.ShowDialog() == DialogResult.OK) LoadDirectory(fbd.SelectedPath);
        }

        private void txtSearch_Enter(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search files...") { txtSearch.Text = ""; txtSearch.ForeColor = Color.FromArgb(15, 23, 42); }
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Search files..."; txtSearch.ForeColor = Color.FromArgb(100, 116, 139); }
        }

        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnSearch_Click(sender, e); }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search files..." || string.IsNullOrWhiteSpace(txtSearch.Text)) LoadDirectory(_currentDirectory);
            else HandleSearch(txtSearch.Text);
        }

        private void btnGridView_Click(object sender, EventArgs e)
        {
            lvFiles.View = View.Tile;
            btnGridView.BackColor = Color.FromArgb(37, 99, 235); btnGridView.ForeColor = Color.White;
            btnListView.BackColor = Color.White; btnListView.ForeColor = Color.FromArgb(51, 65, 85);
        }

        private void btnListView_Click(object sender, EventArgs e)
        {
            lvFiles.View = View.Details;
            btnListView.BackColor = Color.FromArgb(37, 99, 235); btnListView.ForeColor = Color.White;
            btnGridView.BackColor = Color.White; btnGridView.ForeColor = Color.FromArgb(51, 65, 85);
        }

        private void btnClearLog_Click(object sender, EventArgs e) =>
            _logger.ClearSafely(() => { lvOperationsLog.Items.Clear(); lblStatusText.Text = "Operations log cleared"; });

        private void btnCancelOp_Click(object sender, EventArgs e)
        {
            _threadManager.CancelCurrentTask();
            btnCancelOp.Enabled = false;
        }

        private void pnlTitleBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }
        }

        private void btnMinimize_Click(object sender, EventArgs e) => WindowState = FormWindowState.Minimized;
        private void btnMaximize_Click(object sender, EventArgs e) => WindowState = (WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized;
        private void btnClose_Click(object sender, EventArgs e) => Application.Exit();
    }
}