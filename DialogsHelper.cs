using File_Manager;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace File_Manager
{
    public static class DialogsHelper
    {
        public static string ShowInputBox(Form owner, string prompt, string title, string defaultValue)
        {
            using (Form dlg = new Form())
            {
                dlg.Width = 390;
                dlg.Height = 165;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.Text = title;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                Label lbl = new Label { Left = 16, Top = 16, Width = 340, Text = prompt };
                TextBox txt = new TextBox { Left = 16, Top = 42, Width = 340, Text = defaultValue };
                Button btnOk = new Button { Text = "OK", Left = 196, Top = 80, Width = 75, DialogResult = DialogResult.OK };
                Button btnCancel = new Button { Text = "Cancel", Left = 281, Top = 80, Width = 75, DialogResult = DialogResult.Cancel };

                dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                return dlg.ShowDialog(owner) == DialogResult.OK ? txt.Text : null;
            }
        }

        public static string ShowTextEditor(Form owner, string title, string initialText, bool readOnly)
        {
            using (Form dlg = new Form())
            {
                dlg.Width = 520;
                dlg.Height = 360;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.Text = title;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                TextBox txtEditor = new TextBox
                {
                    Left = 16,
                    Top = 16,
                    Width = 472,
                    Height = 250,
                    Multiline = true,
                    ScrollBars = ScrollBars.Both,
                    Font = new Font("Consolas", 10F),
                    ReadOnly = readOnly,
                    Text = initialText
                };

                Button btnPrimary = new Button
                {
                    Text = readOnly ? "Close" : "Save & Write",
                    Left = readOnly ? 398 : 300,
                    Top = 278,
                    Width = 90,
                    Height = 30,
                    DialogResult = DialogResult.OK
                };
                dlg.Controls.Add(txtEditor);
                dlg.Controls.Add(btnPrimary);

                if (!readOnly)
                {
                    Button btnCancel = new Button
                    {
                        Text = "Cancel",
                        Left = 398,
                        Top = 278,
                        Width = 90,
                        Height = 30,
                        DialogResult = DialogResult.Cancel
                    };
                    dlg.Controls.Add(btnCancel);
                    dlg.CancelButton = btnCancel;
                }

                return dlg.ShowDialog(owner) == DialogResult.OK ? txtEditor.Text : null;
            }
        }

        public static void ShowDriveInfoWindow(Form owner)
        {
            List<DriveInfo> readyDrives = new List<DriveInfo>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                if (d.IsReady) readyDrives.Add(d);
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "System Drives Information";
                dlg.Size = new Size(540, 400);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(238, 242, 247);

                PictureBox chartBox = new PictureBox
                {
                    Location = new Point(16, 16),
                    Size = new Size(492, 160),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };
                chartBox.Paint += (s, pe) => CustomGraphicsRenderer.DrawDrivesChart(pe.Graphics, readyDrives);

                ListView lvDrives = new ListView
                {
                    Location = new Point(16, 188),
                    Size = new Size(492, 125),
                    View = View.Details,
                    FullRowSelect = true,
                    GridLines = true
                };
                lvDrives.Columns.Add("Drive", 90);
                lvDrives.Columns.Add("Label", 110);
                lvDrives.Columns.Add("Format", 70);
                lvDrives.Columns.Add("Total Size", 105);
                lvDrives.Columns.Add("Free Space", 105);

                foreach (DriveInfo d in readyDrives)
                {
                    double total = d.TotalSize / (1024.0 * 1024 * 1024);
                    double free = d.TotalFreeSpace / (1024.0 * 1024 * 1024);
                    lvDrives.Items.Add(new ListViewItem(new string[]
                    {
                        d.Name,
                        string.IsNullOrEmpty(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel,
                        d.DriveFormat,
                        $"{total:F1} GB",
                        $"{free:F1} GB"
                    }));
                }

                Button btnClose = new Button
                {
                    Text = "Close",
                    Location = new Point(418, 322),
                    Size = new Size(90, 30),
                    DialogResult = DialogResult.OK
                };

                dlg.Controls.AddRange(new Control[] { chartBox, lvDrives, btnClose });
                dlg.ShowDialog(owner);
            }
        }
    }
}