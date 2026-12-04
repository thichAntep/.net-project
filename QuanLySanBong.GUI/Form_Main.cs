using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using QuanLySanBong.DTO;

namespace QuanLySanBong.GUI
{
    public partial class Form_Main : Form
    {
        // Mỗi nút menu -> cách tạo màn hình. Màn hình chỉ được tạo khi mở lần đầu rồi giữ lại dùng tiếp.
        private readonly Dictionary<Button, Func<UserControl>> cachTao;
        private readonly Dictionary<Button, UserControl> daTao = new Dictionary<Button, UserControl>();
        private Button? nutDangChon;
        private readonly Button btnDangXuat = new Button();

        /// <summary>true nếu form đóng do bấm Đăng xuất (FormDangNhap sẽ hiện lại).</summary>
        public bool DaDangXuat { get; private set; }

        public Form_Main()
        {
            InitializeComponent();

            cachTao = new Dictionary<Button, Func<UserControl>>
            {
                [btnTrangChu] = () => new ucTrangChu(),
                [btnDatSan] = () => new ucDatSan(),
                [btnDichVu] = () => new ucDichVu(),
                [btnHoaDon] = () => new ucHoaDon(),
                [btnBaoCao] = () => new ucBaoCao()
            };

            ChinhGiaoDien();
            Load += Form_Main_Load;
            FormClosed +=(s, e) => { foreach (var uc in daTao.Values) uc.Dispose(); };
        }

        private void Form_Main_Load(object? sender, EventArgs e)
        {
            MoManHinh(btnTrangChu);
        }

        // ================== GIAO DIỆN SIDEBAR ==================

        private void ChinhGiaoDien()
        {
            Text = "Quản Lý Sân Bóng  —  " + PhienDangNhap.HoTen;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = GiaoDien.Nen;

            pnlMenu.BackColor = GiaoDien.Sidebar;
            pnlMenu.Width = LogicalToDeviceUnits(210);
            tlnMenu.BackColor = GiaoDien.Sidebar;

            // Logo + tên phần mềm
            label1.Visible = false;
            panel1.Dock = DockStyle.Top;
            panel1.Height = LogicalToDeviceUnits(80);
            label2.AutoSize = false;
            label2.Dock = DockStyle.Fill;
            label2.Image = null;
            label2.Text = "⚽  Quản Lý Sân Bóng";
            label2.ForeColor = Color.White;
            label2.Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold);
            label2.TextAlign = ContentAlignment.MiddleCenter;

            // Người đang đăng nhập
            var lblNguoiDung = new Label
            {
                Dock = DockStyle.Top,
                Height = LogicalToDeviceUnits(52),
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = GiaoDien.SidebarHover,
                Font = new Font("Segoe UI", 9.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(LogicalToDeviceUnits(16), 0, LogicalToDeviceUnits(6), 0),
                Text = "👤  " + PhienDangNhap.HoTen + "\n" + (PhienDangNhap.LaAdmin ? "Quản trị viên" : "Nhân viên")
            };

            // Thứ tự menu theo luồng làm việc
            var thuTu = new[] { btnTrangChu, btnDatSan, btnDichVu, btnHoaDon, btnBaoCao, btnThemSan };
            var tieuDe = new[] { "🏠   Trang chủ", "📅   Đặt sân", "🥤   Dịch vụ", "🧾   Hóa đơn", "📊   Báo cáo", "⚙   Quản lý sân" };
            tlnMenu.Dock = DockStyle.Fill;
            tlnMenu.ColumnStyles.Clear();                                   // Designer để cột rộng cố định 20px
            tlnMenu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tlnMenu.Padding = new Padding(LogicalToDeviceUnits(10), LogicalToDeviceUnits(12), LogicalToDeviceUnits(10), 0);
            tlnMenu.RowStyles.Clear();
            for (int i = 0; i < thuTu.Length; i++)
            {
                tlnMenu.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(54)));
                tlnMenu.SetRow(thuTu[i], i);
                thuTu[i].Text = tieuDe[i];
                KieuNutMenu(thuTu[i]);
            }
            // Hàng trống cuối cùng nhận phần chiều cao còn dư (nếu không, nút cuối sẽ bị kéo giãn)
            tlnMenu.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            tlnMenu.RowCount = thuTu.Length + 1;

            // Chỉ Admin được thêm / xóa sân
            btnThemSan.Visible = PhienDangNhap.LaAdmin;

            btnDangXuat.Text = "⎋   Đăng xuất";
            btnDangXuat.Dock = DockStyle.Bottom;
            btnDangXuat.Height = LogicalToDeviceUnits(54);
            KieuNutMenu(btnDangXuat);
            btnDangXuat.Click += btnDangXuat_Click;

            // Thêm lại theo thứ tự để Dock xếp đúng: logo trên cùng, tên người dùng, menu, đăng xuất dưới cùng
            pnlMenu.Controls.Clear();
            pnlMenu.Controls.Add(tlnMenu);
            pnlMenu.Controls.Add(btnDangXuat);
            pnlMenu.Controls.Add(lblNguoiDung);
            pnlMenu.Controls.Add(panel1);

            pnlContent.Dock = DockStyle.Fill;
            pnlContent.BackColor = GiaoDien.Nen;
            pnlContent.BringToFront();
        }

        private static void KieuNutMenu(Button b)
        {
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(0, b.LogicalToDeviceUnits(3), 0, b.LogicalToDeviceUnits(3));
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = GiaoDien.SidebarHover;
            b.FlatAppearance.MouseDownBackColor = GiaoDien.SidebarHover;
            b.UseVisualStyleBackColor = false;
            b.BackColor = GiaoDien.Sidebar;
            b.ForeColor = Color.FromArgb(226, 232, 240);
            b.Font = new Font("Segoe UI Semibold", 10.5f);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Padding = new Padding(b.LogicalToDeviceUnits(14), 0, 0, 0);
            b.Cursor = Cursors.Hand;
            b.TabStop = false;     // không vẽ khung focus lên nút menu
        }

        // ================== ĐIỀU HƯỚNG ==================

        private void MoManHinh(Button nut)
        {
            if (!daTao.TryGetValue(nut, out UserControl? manHinh))
            {
                manHinh = cachTao[nut]();
                manHinh.Dock = DockStyle.Fill;
                daTao[nut] = manHinh;
            }

            pnlContent.SuspendLayout();
            pnlContent.Controls.Clear();
            pnlContent.Controls.Add(manHinh);
            pnlContent.ResumeLayout();

            if (nutDangChon != null)
            {
                nutDangChon.BackColor = GiaoDien.Sidebar;
                nutDangChon.ForeColor = Color.FromArgb(226, 232, 240);
                nutDangChon.FlatAppearance.MouseOverBackColor = GiaoDien.SidebarHover;
            }
            nut.BackColor = GiaoDien.Chinh;
            nut.ForeColor = Color.White;
            nut.FlatAppearance.MouseOverBackColor = GiaoDien.Chinh;
            nutDangChon = nut;
        }

        private void btnTrangChu_Click(object sender, EventArgs e) => MoManHinh(btnTrangChu);
        private void btnDatSan_Click(object sender, EventArgs e) => MoManHinh(btnDatSan);
        private void btnDichuVu_Click(object sender, EventArgs e) => MoManHinh(btnDichVu);
        private void btnHoaDon_Click(object sender, EventArgs e) => MoManHinh(btnHoaDon);
        private void btnBaoCao_Click(object sender, EventArgs e) => MoManHinh(btnBaoCao);

        private void btnThemSan_Click(object sender, EventArgs e)
        {
            using (FormThemSan f = new FormThemSan())
                f.ShowDialog(this);

            // Danh sách sân có thể đã đổi: bỏ các màn hình đã tạo để lần mở sau tải lại dữ liệu mới
            Button? dangMo = nutDangChon;
            pnlContent.Controls.Clear();
            foreach (var uc in daTao.Values) uc.Dispose();
            daTao.Clear();
            MoManHinh(dangMo ?? btnTrangChu);
        }

        private void btnDangXuat_Click(object? sender, EventArgs e)
        {
            if (!ThongBao.XacNhan("Bạn muốn đăng xuất?", "Đăng xuất")) return;
            DaDangXuat = true;
            PhienDangNhap.DangXuat();
            Close();
        }
    }
}
