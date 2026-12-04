using System;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace QuanLySanBong.GUI
{
    /// <summary>
    /// Giao diện dùng chung cho mọi Form / UserControl: bảng màu, kiểu nút, kiểu DataGridView,
    /// thẻ số liệu và hiệu ứng "Đang tải..." khi truy vấn DB.
    /// Cách dùng: gọi GiaoDien.ApDung(this) ở cuối constructor (sau InitializeComponent).
    /// </summary>
    internal static class GiaoDien
    {
        // ===== Bảng màu =====
        public static readonly Color Chinh = Color.FromArgb(37, 99, 235);        // xanh dương chủ đạo
        public static readonly Color ChinhDam = Color.FromArgb(29, 78, 216);
        public static readonly Color ChinhNhat = Color.FromArgb(219, 234, 254);
        public static readonly Color Sidebar = Color.FromArgb(15, 35, 75);
        public static readonly Color SidebarHover = Color.FromArgb(30, 58, 110);
        public static readonly Color Nen = Color.FromArgb(243, 246, 250);
        public static readonly Color The = Color.White;
        public static readonly Color Vien = Color.FromArgb(226, 232, 240);
        public static readonly Color TieuDeLuoi = Color.FromArgb(241, 245, 249);
        public static readonly Color DongXen = Color.FromArgb(248, 250, 252);
        public static readonly Color Chu = Color.FromArgb(30, 41, 59);
        public static readonly Color ChuPhu = Color.FromArgb(100, 116, 139);
        public static readonly Color XanhLa = Color.FromArgb(22, 163, 74);
        public static readonly Color Cam = Color.FromArgb(217, 119, 6);
        public static readonly Color Do = Color.FromArgb(220, 38, 38);

        // Màu trạng thái ô sân (dùng chung cho Trang Chủ và Đặt Sân)
        public static readonly Color OTrong = Color.FromArgb(220, 252, 231);
        public static readonly Color ODaDat = Color.FromArgb(254, 243, 199);
        public static readonly Color ODangDa = Color.FromArgb(59, 130, 246);
        public static readonly Color OBaoTri = Color.FromArgb(203, 213, 225);
        public static readonly Color ODaQua = Color.FromArgb(241, 245, 249);

        private static readonly Font fontTheTieuDe = new Font("Segoe UI", 10f);
        private static readonly Font fontTheGiaTri = new Font("Segoe UI Semibold", 20f, FontStyle.Bold);
        private static readonly Font fontThePhu = new Font("Segoe UI", 9f);

        private enum LoaiNut { Chinh, Phu, Nguy }

        // ================== ÁP DỤNG CHO CẢ MÀN HÌNH ==================

        /// <summary>Tô màu nền, nút, lưới, ô nhập cho toàn bộ control con.</summary>
        public static void ApDung(Control goc)
        {
            goc.BackColor = Nen;
            ApDungDeQuy(goc);
        }

        private static void ApDungDeQuy(Control cha)
        {
            foreach (Control c in cha.Controls)
            {
                switch (c)
                {
                    case DataGridView dgv:
                        KieuLuoi(dgv);
                        continue;                       // không đi vào bên trong lưới
                    case Button btn:
                        KieuNut(btn, DoanLoaiNut(btn.Name));
                        continue;
                    case GroupBox grp:
                        grp.ForeColor = Chu;
                        break;
                    case TextBox txt:
                        txt.BorderStyle = BorderStyle.FixedSingle;
                        break;
                    case Label lbl when lbl.ForeColor == SystemColors.ControlText:
                        lbl.ForeColor = Chu;
                        break;
                }
                ApDungDeQuy(c);
            }
        }

        private static LoaiNut DoanLoaiNut(string ten)
        {
            if (ten.Contains("XacNhanXoa") || ten.Contains("HuyPhieu"))
                return LoaiNut.Nguy;
            if (ten.Contains("Huy") || ten.Contains("LamMoi") || ten.Contains("QuayLai") || ten.Contains("Thoat")
                || ten.Contains("HomNay") || ten.Contains("ThangNay") || ten.Contains("XoaSan") || ten.Contains("InHoaDon"))
                return LoaiNut.Phu;
            return LoaiNut.Chinh;
        }

        // ================== NÚT ==================

        public static void NutChinh(Button b) => KieuNut(b, LoaiNut.Chinh);
        public static void NutPhu(Button b) => KieuNut(b, LoaiNut.Phu);
        public static void NutNguy(Button b) => KieuNut(b, LoaiNut.Nguy);

        private static void KieuNut(Button b, LoaiNut loai)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.Font = new Font(b.Font, FontStyle.Bold);

            switch (loai)
            {
                case LoaiNut.Chinh:
                    b.BackColor = Chinh;
                    b.ForeColor = Color.White;
                    b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.MouseOverBackColor = ChinhDam;
                    b.FlatAppearance.MouseDownBackColor = ChinhDam;
                    break;
                case LoaiNut.Nguy:
                    b.BackColor = Do;
                    b.ForeColor = Color.White;
                    b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
                    b.FlatAppearance.MouseDownBackColor = Color.FromArgb(185, 28, 28);
                    break;
                default:
                    b.BackColor = Color.White;
                    b.ForeColor = Chu;
                    b.FlatAppearance.BorderSize = 1;
                    b.FlatAppearance.BorderColor = Vien;
                    b.FlatAppearance.MouseOverBackColor = TieuDeLuoi;
                    b.FlatAppearance.MouseDownBackColor = Vien;
                    break;
            }
        }

        // ================== DATAGRIDVIEW ==================

        public static void KieuLuoi(DataGridView dgv)
        {
            dgv.BorderStyle = BorderStyle.None;
            dgv.BackgroundColor = The;
            dgv.GridColor = Vien;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.RowHeadersVisible = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;

            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = dgv.LogicalToDeviceUnits(40);
            var h = dgv.ColumnHeadersDefaultCellStyle;
            h.BackColor = TieuDeLuoi;
            h.ForeColor = Chu;
            h.SelectionBackColor = TieuDeLuoi;
            h.SelectionForeColor = Chu;
            h.Font = new Font(dgv.Font, FontStyle.Bold);
            h.Padding = new Padding(dgv.LogicalToDeviceUnits(6), 0, 0, 0);

            var c = dgv.DefaultCellStyle;
            c.BackColor = The;
            c.ForeColor = Chu;
            c.SelectionBackColor = ChinhNhat;
            c.SelectionForeColor = Chu;
            c.Padding = new Padding(dgv.LogicalToDeviceUnits(6), 0, 0, 0);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = DongXen;

            dgv.RowTemplate.Height = Math.Max(dgv.RowTemplate.Height, dgv.LogicalToDeviceUnits(34));

            // Bật double buffering để cuộn / vẽ lại mượt khi có nhiều dòng
            typeof(DataGridView)
                .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?
                .SetValue(dgv, true);
        }

        // ================== THẺ SỐ LIỆU ==================

        private class ThongTinThe
        {
            public string TieuDe = "";
            public string GiaTri = "—";
            public string Phu = "";
            public Color Mau;
        }

        /// <summary>Biến 1 Label thành thẻ số liệu (tiêu đề nhỏ + con số lớn + dòng phụ).</summary>
        public static void TaoThe(Label lbl, string tieuDe, Color mauNhan)
        {
            lbl.FlatStyle = FlatStyle.Standard;   // FlatStyle.System sẽ bỏ qua sự kiện Paint
            lbl.AutoSize = false;
            lbl.Dock = DockStyle.Fill;
            lbl.Text = "";
            lbl.BackColor = The;
            lbl.Margin = new Padding(lbl.LogicalToDeviceUnits(10));
            lbl.Tag = new ThongTinThe { TieuDe = tieuDe, Mau = mauNhan };
            lbl.Paint -= VeThe;
            lbl.Paint += VeThe;
        }

        public static void DatGiaTriThe(Label lbl, string giaTri, string phu = "")
        {
            if (lbl.Tag is ThongTinThe t)
            {
                t.GiaTri = giaTri;
                t.Phu = phu;
                lbl.Invalidate();
            }
        }

        private static void VeThe(object? sender, PaintEventArgs e)
        {
            if (sender is not Label lbl || lbl.Tag is not ThongTinThe t) return;

            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle r = lbl.ClientRectangle;
            int pad = lbl.LogicalToDeviceUnits(16);
            int thanh = lbl.LogicalToDeviceUnits(5);

            using (var vien = new Pen(Vien))
                g.DrawRectangle(vien, 0, 0, r.Width - 1, r.Height - 1);
            using (var mau = new SolidBrush(t.Mau))
                g.FillRectangle(mau, 0, 0, thanh, r.Height);

            int x = thanh + pad;
            int y = pad - lbl.LogicalToDeviceUnits(4);
            TextRenderer.DrawText(g, t.TieuDe.ToUpper(), fontTheTieuDe, new Point(x, y), ChuPhu);
            y += fontTheTieuDe.Height + lbl.LogicalToDeviceUnits(4);
            TextRenderer.DrawText(g, t.GiaTri, fontTheGiaTri, new Point(x, y), Chu);
            y += fontTheGiaTri.Height;
            if (t.Phu.Length > 0)
                TextRenderer.DrawText(g, t.Phu, fontThePhu, new Point(x, y), ChuPhu);
        }

        // ================== CHÚ THÍCH MÀU ==================

        /// <summary>Thêm 1 mục chú thích (ô màu + chữ) vào FlowLayoutPanel.</summary>
        public static void ThemChuThich(FlowLayoutPanel fpl, Color mau, string text)
        {
            int c = fpl.LogicalToDeviceUnits(14);
            int lech = fpl.LogicalToDeviceUnits(4);
            fpl.Controls.Add(new Panel
            {
                BackColor = mau,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(c, c),
                Margin = new Padding(lech * 3, lech * 3, lech, 0)
            });
            fpl.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = ChuPhu,
                Margin = new Padding(0, lech * 2, lech, 0)
            });
        }

        // ================== ĐANG TẢI ==================

        /// <summary>
        /// Chạy truy vấn DB ở luồng nền để giao diện không bị đơ. Nếu chạy lâu hơn 200ms thì
        /// hiện nhãn "Đang tải..." giữa vùng chỉ định. Lỗi được ném lại cho nơi gọi xử lý.
        /// </summary>
        public static async Task<T> TaiAsync<T>(Control vung, Func<T> truyVan)
        {
            Task<T> viec = Task.Run(truyVan);
            Label? nhan = null;

            if (await Task.WhenAny(viec, Task.Delay(200)) != viec)
                nhan = HienDangTai(vung);

            try
            {
                return await viec;
            }
            finally
            {
                if (nhan != null)
                {
                    vung.UseWaitCursor = false;
                    vung.Controls.Remove(nhan);
                    nhan.Dispose();
                }
            }
        }

        public static Task TaiAsync(Control vung, Action viec) =>
            TaiAsync(vung, () => { viec(); return true; });

        private static Label HienDangTai(Control vung)
        {
            var nhan = new Label
            {
                Text = "⏳  Đang tải dữ liệu...",
                AutoSize = true,
                BackColor = Sidebar,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 11f),
                Padding = new Padding(vung.LogicalToDeviceUnits(18), vung.LogicalToDeviceUnits(10),
                                      vung.LogicalToDeviceUnits(18), vung.LogicalToDeviceUnits(10)),
                Anchor = AnchorStyles.None
            };
            vung.Controls.Add(nhan);
            nhan.Location = new Point(Math.Max(0, (vung.ClientSize.Width - nhan.PreferredWidth) / 2),
                                      Math.Max(0, (vung.ClientSize.Height - nhan.PreferredHeight) / 2));
            nhan.BringToFront();
            vung.UseWaitCursor = true;
            return nhan;
        }
    }

    /// <summary>Hộp thông báo thống nhất cho toàn chương trình.</summary>
    internal static class ThongBao
    {
        public static void ThanhCong(string noiDung) =>
            MessageBox.Show(noiDung, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void CanhBao(string noiDung) =>
            MessageBox.Show(noiDung, "Chú ý", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Loi(Exception ex, string viecDangLam = "") =>
            MessageBox.Show((viecDangLam.Length > 0 ? viecDangLam + "\n\n" : "") + MoTaLoi(ex),
                            "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool XacNhan(string noiDung, string tieuDe = "Xác nhận") =>
            MessageBox.Show(noiDung, tieuDe, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>Đổi lỗi kỹ thuật thành câu dễ hiểu cho người dùng.</summary>
        public static string MoTaLoi(Exception ex)
        {
            if (ex is AggregateException ag && ag.InnerException != null)
                ex = ag.InnerException;

            if (ex is SqlException sql)
            {
                switch (sql.Number)
                {
                    case -2:
                        return "Máy chủ cơ sở dữ liệu phản hồi quá lâu. Vui lòng thử lại.";
                    case 547:
                        return "Dữ liệu này đang được dùng ở nơi khác (hóa đơn, phiếu đặt...) nên không thể thay đổi.";
                    case 2627:
                    case 2601:
                        return "Dữ liệu bị trùng với một bản ghi đã có.";
                    case 40613:
                    case 4060:
                    case 53:
                    case 0:
                        return "Không kết nối được tới cơ sở dữ liệu. Kiểm tra kết nối Internet rồi thử lại.\n(" + sql.Message + ")";
                }
                return "Lỗi cơ sở dữ liệu: " + sql.Message;
            }
            return ex.Message;
        }
    }
}
