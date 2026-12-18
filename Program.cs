using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DataCompareTool
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }

    internal sealed class FlatTextBox : TextBox
    {
        public FlatTextBox()
        {
            BorderStyle = BorderStyle.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F) // WM_PAINT
            {
                using (var g = CreateGraphics())
                using (var pen = new Pen(Color.FromArgb(201, 203, 202)))
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private static readonly Font UiFont = new Font("SimSun", 9f, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Color WindowBg = Color.FromArgb(245, 247, 246);
        private static readonly Color GroupBorder = Color.FromArgb(208, 210, 209);
        private static readonly Color GrayText = Color.FromArgb(138, 138, 138);
        private static readonly byte[] PopCount = BuildPopCountTable();

        private static readonly Rectangle StdFolderRect = new Rectangle(726, 55, 28, 26);
        private static readonly Rectangle CmpFolderRect = new Rectangle(726, 86, 28, 26);
        private static readonly Rectangle CompareBtnRect = new Rectangle(295, 276, 92, 30);
        private static readonly Rectangle StopBtnRect = new Rectangle(394, 276, 87, 30);
        private static readonly Rectangle CloseBtnRect = new Rectangle(744, 6, 24, 22);
        private static readonly Rectangle ProgressRect = new Rectangle(12, 235, 754, 22);

        private readonly FlatTextBox _tbStd;
        private readonly FlatTextBox _tbCmp;
        private readonly FlatTextBox _tbFrameLen;
        private readonly FlatTextBox _tbStart;
        private readonly FlatTextBox _tbLength;
        private readonly FlatTextBox _tbErrCount;
        private readonly FlatTextBox _tbBer;
        private readonly Image _folderIcon;

        private bool _dragging;
        private Point _dragOffset;
        private bool _closeHover;
        private volatile bool _cancel;
        private volatile bool _running;
        private int _progress = 100;

        public MainForm()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DataCompareTool.folder_icon.png"))
                _folderIcon = Image.FromStream(stream);

            Text = "数据比对工具 V1.0";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(779, 317);
            BackColor = WindowBg;
            DoubleBuffered = true;
            ShowInTaskbar = true;

            _tbStd = AddTextBox("G:/XD_TEST_Data/temp16QAM.dat", 92, 58, 628, 21, false);
            _tbCmp = AddTextBox("G:/XD_TEST_Data/test.dat_CH1.dat", 92, 89, 628, 21, false);
            _tbFrameLen = AddTextBox("1024", 93, 119, 145, 21, false);
            _tbStart = AddTextBox("0", 363, 119, 145, 21, false);
            _tbLength = AddTextBox("1024", 607, 119, 145, 21, false);
            _tbErrCount = AddTextBox("2566", 108, 192, 198, 21, true);
            _tbBer = AddTextBox("1.581989E-07", 554, 192, 198, 21, true);
        }

        private FlatTextBox AddTextBox(string text, int x, int y, int w, int h, bool gray)
        {
            var box = new FlatTextBox
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = UiFont,
                BackColor = gray ? Color.FromArgb(247, 247, 247) : Color.White,
                ForeColor = gray ? GrayText : Color.FromArgb(32, 32, 32),
                ReadOnly = false,
                Enabled = true,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            Controls.Add(box);
            return box;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var pen = new Pen(Color.FromArgb(110, 110, 110)))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            DrawTitleBar(g);
            DrawGroup(g, new Rectangle(12, 40, 753, 113));
            DrawGroup(g, new Rectangle(12, 177, 753, 51));

            DrawText(g, "标准文件", 26, 61);
            DrawText(g, "比较文件", 26, 92);
            DrawText(g, "帧长(Byte)", 26, 121);
            DrawText(g, "比较起始位置(Byte)", 245, 121);
            DrawText(g, "比较长度(Byte)", 515, 121);
            DrawFolderIcon(g, 728, 57);
            DrawFolderIcon(g, 728, 88);

            DrawText(g, "误码个数(bit)", 26, 193);
            DrawText(g, "误码率", 508, 193);

            DrawProgress(g, ProgressRect, _progress);
            DrawButton(g, CompareBtnRect, "比较", Color.FromArgb(46, 155, 214), Color.White);
            DrawButton(g, StopBtnRect, "停止", Color.FromArgb(223, 223, 223), Color.FromArgb(48, 48, 48));
        }

        private void DrawTitleBar(Graphics g)
        {
            using (var brush = new LinearGradientBrush(new Rectangle(0, 0, Width, 31),
                       Color.FromArgb(230, 230, 230), Color.FromArgb(233, 233, 233), LinearGradientMode.Vertical))
                g.FillRectangle(brush, 0, 0, Width, 31);

            DrawText(g, "数据比对工具 V1.0", 12, 11);

            using (var pen = new Pen(_closeHover ? Color.FromArgb(255, 60, 60) : Color.FromArgb(0, 120, 215), 2f))
            {
                g.DrawLine(pen, 747, 8, 764, 25);
                g.DrawLine(pen, 764, 8, 747, 25);
            }
        }

        private static void DrawGroup(Graphics g, Rectangle rect)
        {
            g.FillRectangle(Brushes.White, rect);
            using (var pen = new Pen(GroupBorder))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
        }

        private static void DrawText(Graphics g, string text, int x, int y)
        {
            g.DrawString(text, UiFont, new SolidBrush(Color.FromArgb(32, 32, 32)), x, y);
        }

        private void DrawFolderIcon(Graphics g, int x, int y)
        {
            g.DrawImage(_folderIcon, x, y, _folderIcon.Width, _folderIcon.Height);
        }

        private static void DrawProgress(Graphics g, Rectangle rect, int percent)
        {
            g.FillRectangle(Brushes.White, rect);
            int width = rect.Width * Math.Max(0, Math.Min(100, percent)) / 100;
            if (width > 0)
            {
                using (var brush = new LinearGradientBrush(rect,
                           Color.White, Color.White, LinearGradientMode.Vertical))
                {
                    brush.InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, 0.45f, 1f },
                        Colors = new[]
                        {
                            Color.FromArgb(194, 240, 141),
                            Color.FromArgb(112, 210, 107),
                            Color.FromArgb(45, 163, 89)
                        }
                    };
                    g.FillRectangle(brush, new Rectangle(rect.X, rect.Y, width, rect.Height));
                }
            }
            using (var pen = new Pen(Color.FromArgb(140, 180, 220)))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
        }

        private static void DrawButton(Graphics g, Rectangle rect, string text, Color fill, Color textColor)
        {
            using (var path = RoundedRect(rect, 6))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Color.FromArgb(140, 140, 140)))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var brush = new SolidBrush(textColor))
                g.DrawString(text, UiFont, brush, rect, format);
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, radius * 2, radius * 2, 180, 90);
            path.AddArc(r.Right - radius * 2, r.Y, radius * 2, radius * 2, 270, 90);
            path.AddArc(r.Right - radius * 2, r.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddArc(r.X, r.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
            path.CloseFigure();
            return path;
        }

        // ---------- 文件选择 ----------

        private void OpenFile(FlatTextBox target)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "选择文件",
                Filter = "数据文件|*.dat;*.bin;*.txt|所有文件|*.*",
                RestoreDirectory = true
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    target.Text = dlg.FileName;
            }
        }

        // ---------- 比对逻辑 ----------

        private void StartCompare()
        {
            if (_running) return;

            if (!int.TryParse(_tbFrameLen.Text.Trim(), out int frameLen) || frameLen <= 0)
            {
                ShowMsg("帧长必须为正整数。"); return;
            }
            if (!int.TryParse(_tbStart.Text.Trim(), out int start) || start < 0)
            {
                ShowMsg("比较起始位置必须为非负整数。"); return;
            }
            if (!int.TryParse(_tbLength.Text.Trim(), out int length) || length <= 0)
            {
                ShowMsg("比较长度必须为正整数。"); return;
            }
            if (start + length > frameLen)
            {
                ShowMsg("比较起始位置 + 比较长度 不能超过帧长。"); return;
            }

            string stdPath = _tbStd.Text.Trim();
            string cmpPath = _tbCmp.Text.Trim();
            if (!File.Exists(stdPath)) { ShowMsg("标准文件不存在：\n" + stdPath); return; }
            if (!File.Exists(cmpPath)) { ShowMsg("比较文件不存在：\n" + cmpPath); return; }

            _cancel = false;
            _running = true;
            _progress = 0;
            Invalidate(ProgressRect);

            Task.Run(() => CompareWorker(stdPath, cmpPath, frameLen, start, length));
        }

        private void CompareWorker(string stdPath, string cmpPath, int frameLen, int start, int length)
        {
            long errors = 0;
            long totalBits = 0;
            int lastPercent = -1;

            try
            {
                var stdFrame = new byte[frameLen];
                using (var fs = new FileStream(stdPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (!ReadExactly(fs, stdFrame, frameLen))
                    {
                        UiError("标准文件不足一帧。"); return;
                    }
                }

                long totalFrames = new FileInfo(cmpPath).Length / frameLen;
                if (totalFrames == 0)
                {
                    UiError("比较文件不足一帧。"); return;
                }

                var cmpFrame = new byte[frameLen];
                using (var fs = new FileStream(cmpPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    for (long f = 0; f < totalFrames; f++)
                    {
                        if (_cancel) break;
                        if (!ReadExactly(fs, cmpFrame, frameLen)) break;

                        for (int i = start; i < start + length; i++)
                            errors += PopCount[stdFrame[i] ^ cmpFrame[i]];
                        totalBits += (long)length * 8;

                        int percent = (int)((f + 1) * 100 / totalFrames);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            UiProgress(percent);
                        }
                    }
                }

                UiResult(errors, totalBits);
            }
            catch (Exception ex)
            {
                UiError(ex.Message);
            }
        }

        private static bool ReadExactly(FileStream fs, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int n = fs.Read(buffer, offset, count - offset);
                if (n == 0) return false;
                offset += n;
            }
            return true;
        }

        private static byte[] BuildPopCountTable()
        {
            var table = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                int v = i, c = 0;
                while (v != 0) { c += v & 1; v >>= 1; }
                table[i] = (byte)c;
            }
            return table;
        }

        private void StopCompare()
        {
            if (_running) _cancel = true;
        }

        // ---------- UI 线程更新 ----------

        private void UiProgress(int percent)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _progress = percent;
                    Invalidate(ProgressRect);
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void UiResult(long errors, long totalBits)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _tbErrCount.Text = errors.ToString();
                    double ber = totalBits == 0 ? 0.0 : (double)errors / totalBits;
                    _tbBer.Text = ber.ToString("E6");
                    _running = false;
                    if (!_cancel) { _progress = 100; Invalidate(ProgressRect); }
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void UiError(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _running = false;
                    MessageBox.Show(this, message, "数据比对工具", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }));
            }
            catch (InvalidOperationException) { }
        }

        private void ShowMsg(string message)
        {
            MessageBox.Show(this, message, "数据比对工具", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---------- 鼠标交互 ----------

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            foreach (Control c in Controls)
                if (c is TextBox tb) tb.SelectionLength = 0;
            ActiveControl = null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (e.Y <= 30)
            {
                if (CloseBtnRect.Contains(e.Location)) { Close(); return; }
                _dragging = true;
                _dragOffset = new Point(e.X, e.Y);
                return;
            }

            if (StdFolderRect.Contains(e.Location)) { OpenFile(_tbStd); return; }
            if (CmpFolderRect.Contains(e.Location)) { OpenFile(_tbCmp); return; }
            if (CompareBtnRect.Contains(e.Location)) { StartCompare(); return; }
            if (StopBtnRect.Contains(e.Location)) { StopCompare(); return; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hover = CloseBtnRect.Contains(e.Location);
            if (hover != _closeHover)
            {
                _closeHover = hover;
                Invalidate(new Rectangle(740, 4, 32, 28));
            }

            bool clickable = hover || StdFolderRect.Contains(e.Location) || CmpFolderRect.Contains(e.Location)
                             || CompareBtnRect.Contains(e.Location) || StopBtnRect.Contains(e.Location);
            Cursor = clickable ? Cursors.Hand : Cursors.Default;

            if (_dragging)
                Location = new Point(Location.X + e.X - _dragOffset.X, Location.Y + e.Y - _dragOffset.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _dragging = false;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cancel = true;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _folderIcon?.Dispose();
            base.Dispose(disposing);
        }
    }
}
