using System;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace QuanLySanBong.GUI
{
    /// <summary>
    /// Bảng màu dùng chung + vài hàm hỗ trợ lúc chạy (đang tải, double buffer).
    /// Toàn bộ bố cục, màu, kiểu nút, kiểu lưới của các màn hình nằm trong file *.Designer.cs
    /// (mở bằng VS Designer để kéo thả / chỉnh thuộc tính). Bảng màu bên dưới chỉ để
    /// các ô vẽ lúc chạy (ô sân, thẻ dịch vụ, ô lịch) dùng cùng một tông với Designer.
    /// </summary>
    internal static class GiaoDien
    {
        // ===== Bảng màu (khớp với giá trị đang dùng trong các Designer) =====
        public static readonly Color Chinh = Color.FromArgb(37, 99, 235);        // xanh dương chủ đạo
        public static readonly Color ChinhDam = Color.FromArgb(29, 78, 216);
        public static readonly Color ChinhNhat = Color.FromArgb(219, 234, 254);
        public static readonly Color Sidebar = Color.FromArgb(15, 35, 75);
        public static readonly Color SidebarHover = Color.FromArgb(30, 58, 110);
        public static readonly Color Nen = Color.FromArgb(243, 246, 250);
        public static readonly Color The = Color.White;
        public static readonly Color Vien = Color.FromArgb(226, 232, 240);
        public static readonly Color TieuDeLuoi = Color.FromArgb(241, 245, 249);
        public static readonly Color Chu = Color.FromArgb(30, 41, 59);
        public static readonly Color ChuPhu = Color.FromArgb(100, 116, 139);

        // Màu trạng thái ô sân (dùng chung cho Trang Chủ và Đặt Sân)
        public static readonly Color OTrong = Color.FromArgb(220, 252, 231);
        public static readonly Color ODaDat = Color.FromArgb(254, 243, 199);
        public static readonly Color ODangDa = Color.FromArgb(59, 130, 246);
        public static readonly Color OBaoTri = Color.FromArgb(203, 213, 225);
        public static readonly Color ODaQua = Color.FromArgb(241, 245, 249);

        /// <summary>Bật double buffering cho DataGridView để cuộn / vẽ lại mượt (không có trong Designer).</summary>
        public static void BatDoubleBuffer(DataGridView dgv)
        {
            typeof(DataGridView)
                .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?
                .SetValue(dgv, true);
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
