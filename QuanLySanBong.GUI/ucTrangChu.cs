using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanBong.BUS;
using QuanLySanBong.DTO;
using Timer = System.Windows.Forms.Timer;

namespace QuanLySanBong.GUI
{
    public partial class ucTrangChu : UserControl
    {
        private const int SO_KHUNG_HIEN = 5;   // hôm nay: chỉ hiện tối đa 5 khung giờ sắp tới

        private readonly LichSanBUS lichBus = new LichSanBUS();
        private readonly Timer timerLamMoi = new Timer { Interval = 60000 };
        private readonly CultureInfo vi = new CultureInfo("vi-VN");
        private Font? fontDam;
        private bool daTaiLanDau;
        private bool dangTai;

        public ucTrangChu()
        {
            InitializeComponent();
            ChinhGiaoDien();
            CauHinhLuoi();

            Load += async (s, e) => { if (!DesignMode) await TaiDuLieu(false); };
            dtpNgay.ValueChanged += async (s, e) => await TaiDuLieu(false);
            timerLamMoi.Tick += async (s, e) => await TaiDuLieu(true);

            // Chỉ tự làm mới khi màn hình đang hiển thị; quay lại màn hình thì tải số liệu mới
            ParentChanged += async (s, e) =>
            {
                timerLamMoi.Enabled = Parent != null;
                if (Parent != null && daTaiLanDau) await TaiDuLieu(false);
            };
            Disposed += (s, e) => { timerLamMoi.Dispose(); fontDam?.Dispose(); };
        }

        // ================== GIAO DIỆN ==================

        private void ChinhGiaoDien()
        {
            GiaoDien.ApDung(this);
            int d(int v) => LogicalToDeviceUnits(v);

            // 4 thẻ số liệu
            pnlHeader.BackColor = GiaoDien.Nen;
            pnlHeader.Height = d(130);
            pnlHeader.Padding = new Padding(d(10), d(10), d(10), 0);
            tableLayoutPanel2.Dock = DockStyle.Fill;
            GiaoDien.TaoThe(lblSanDaDat, "Lượt đặt hôm nay", GiaoDien.Chinh);
            GiaoDien.TaoThe(lblDoanhThu, "Doanh thu hôm nay", GiaoDien.XanhLa);
            GiaoDien.TaoThe(lblKhachMoi, "Lượt sắp tới hôm nay", GiaoDien.Cam);
            GiaoDien.TaoThe(lblSanTrong, "Sân trống lúc này", Color.FromArgb(14, 165, 233));

            // Thanh công cụ: tiêu đề + chọn ngày + chú thích | nút Quản lý sân
            var thanhCongCu = new Panel { Dock = DockStyle.Top, Height = d(54) };
            var trai = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            trai.Controls.Add(new Label
            {
                Text = "Lịch sân",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold),
                ForeColor = GiaoDien.Chu,
                Margin = new Padding(0, d(10), d(12), 0)
            });
            dtpNgay.Dock = DockStyle.None;
            dtpNgay.Format = DateTimePickerFormat.Custom;
            dtpNgay.CustomFormat = "dddd, dd/MM/yyyy";
            dtpNgay.Width = d(230);
            dtpNgay.Margin = new Padding(0, d(12), d(12), 0);
            trai.Controls.Add(dtpNgay);
            GiaoDien.ThemChuThich(trai, GiaoDien.OTrong, "Trống");
            GiaoDien.ThemChuThich(trai, GiaoDien.ODaDat, "Đã đặt");
            GiaoDien.ThemChuThich(trai, GiaoDien.ODangDa, "Đang sử dụng");
            GiaoDien.ThemChuThich(trai, GiaoDien.ODaQua, "Đã qua");
            GiaoDien.ThemChuThich(trai, GiaoDien.OBaoTri, "Bảo trì");

            btnThemSan.Text = "⚙  Quản lý sân";
            btnThemSan.Dock = DockStyle.Right;
            btnThemSan.Width = d(150);
            btnThemSan.Visible = PhienDangNhap.LaAdmin;

            thanhCongCu.Controls.Add(trai);
            thanhCongCu.Controls.Add(btnThemSan);

            panel1.Padding = new Padding(d(20), d(6), d(20), d(16));
            panel1.Controls.Clear();
            dgvLich.Dock = DockStyle.Fill;
            panel1.Controls.Add(dgvLich);
            panel1.Controls.Add(thanhCongCu);
        }

        private void CauHinhLuoi()
        {
            dgvLich.ReadOnly = true;
            dgvLich.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvLich.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvLich.RowTemplate.Height = LogicalToDeviceUnits(64);
            dgvLich.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvLich.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvLich.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvLich.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            fontDam = new Font(dgvLich.Font, FontStyle.Bold);
        }

        // ================== TẢI DỮ LIỆU ==================

        /// <param name="tuDong">true khi do timer gọi: lỗi thì tắt timer, không làm phiền liên tục.</param>
        private async Task TaiDuLieu(bool tuDong)
        {
            if (dangTai) return;
            dangTai = true;
            try
            {
                DateTime ngay = dtpNgay.Value.Date;
                var (thongKe, lich) = await GiaoDien.TaiAsync(this, () =>
                    (BaoCaoBUS.Instance.LayThongKeHomNay(), lichBus.GetLichTheoNgay(ngay)));

                HienThongKe(thongKe);
                VeLich(lich, ngay);
                daTaiLanDau = true;
            }
            catch (Exception ex)
            {
                timerLamMoi.Enabled = false;
                ThongBao.Loi(ex, tuDong ? "Tự động làm mới trang chủ thất bại." : "Không tải được dữ liệu trang chủ.");
            }
            finally
            {
                dangTai = false;
            }
        }

        private void HienThongKe(ThongKeHomNayDTO tk)
        {
            GiaoDien.DatGiaTriThe(lblSanDaDat, tk.LuotDatHomNay.ToString(), "phiếu đặt (không tính phiếu hủy)");
            GiaoDien.DatGiaTriThe(lblDoanhThu, tk.DoanhThuHomNay.ToString("N0", vi) + " đ", "hóa đơn đã thanh toán");
            GiaoDien.DatGiaTriThe(lblKhachMoi, tk.LuotSapToi.ToString(), "phiếu chưa tới giờ đá");
            GiaoDien.DatGiaTriThe(lblSanTrong, $"{tk.SanTrongLucNay} / {tk.TongSoSan}", "sân sẵn sàng nhận khách");
        }

        /// <summary>Vẽ lưới lịch: mỗi hàng 1 sân, mỗi cột 1 khung giờ.</summary>
        private void VeLich(DataTable dt, DateTime ngay)
        {
            bool laHomNay = ngay == DateTime.Today;
            TimeSpan now = DateTime.Now.TimeOfDay;

            var khungGio = dt.AsEnumerable()
                .Select(r => new
                {
                    Ma = r.Field<int>("MaKhungGio"),
                    Bd = r.Field<TimeSpan>("GioBatDau"),
                    Kt = r.Field<TimeSpan>("GioKetThuc")
                })
                .Distinct()
                .OrderBy(x => x.Bd)
                .ToList();

            // hôm nay: bỏ khung đã qua, chỉ lấy vài khung gần nhất
            if (laHomNay)
                khungGio = khungGio.Where(x => x.Kt > now).Take(SO_KHUNG_HIEN).ToList();

            // tra nhanh theo (MaSan, MaKhungGio); nếu lỡ có 2 phiếu trùng thì lấy dòng đầu
            var tra = dt.AsEnumerable()
                .GroupBy(r => (r.Field<int>("MaSan"), r.Field<int>("MaKhungGio")))
                .ToDictionary(g => g.Key, g => g.First());

            dgvLich.SuspendLayout();
            dgvLich.Rows.Clear();
            dgvLich.Columns.Clear();
            dgvLich.Columns.Add("colSan", "Sân");
            dgvLich.Columns[0].FillWeight = 70;

            foreach (var kg in khungGio)
            {
                int i = dgvLich.Columns.Add("kg" + kg.Ma, kg.Bd.ToString(@"hh\:mm") + " - " + kg.Kt.ToString(@"hh\:mm"));
                dgvLich.Columns[i].Tag = kg.Ma;
                dgvLich.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            // khung giờ gần nhất hôm nay -> tô tiêu đề cột
            if (laHomNay && khungGio.Count > 0)
            {
                dgvLich.Columns[1].HeaderCell.Style.BackColor = GiaoDien.Chinh;
                dgvLich.Columns[1].HeaderCell.Style.ForeColor = Color.White;
            }

            foreach (var san in dt.AsEnumerable().GroupBy(r => r.Field<int>("MaSan")).OrderBy(g => g.Key))
            {
                DataRow dau = san.First();
                bool baoTri = string.Equals(dau["TrangThaiSan"] as string, HangSo.SAN_BAO_TRI, StringComparison.OrdinalIgnoreCase);

                var row = dgvLich.Rows[dgvLich.Rows.Add()];
                row.Cells[0].Value = dau.Field<string>("TenSan");
                row.Cells[0].Style.Font = fontDam;

                for (int c = 1; c < dgvLich.Columns.Count; c++)
                    ToO(row.Cells[c], san.Key, (int)dgvLich.Columns[c].Tag!, tra, baoTri, laHomNay, ngay, now);
            }
            dgvLich.ResumeLayout();
            dgvLich.ClearSelection();
        }

        private static void ToO(DataGridViewCell cell, int maSan, int maKG,
                                System.Collections.Generic.Dictionary<(int, int), DataRow> tra,
                                bool baoTri, bool laHomNay, DateTime ngay, TimeSpan now)
        {
            cell.Style.ForeColor = GiaoDien.Chu;

            if (!tra.TryGetValue((maSan, maKG), out DataRow? r))
            {
                cell.Value = "—";                     // sân này không có khung giờ đó
                cell.Style.BackColor = GiaoDien.ODaQua;
                return;
            }
            if (baoTri)
            {
                cell.Value = "Bảo trì";
                cell.Style.BackColor = GiaoDien.OBaoTri;
                return;
            }

            TimeSpan bd = r.Field<TimeSpan>("GioBatDau");
            TimeSpan kt = r.Field<TimeSpan>("GioKetThuc");
            bool coPhieu = !r.IsNull("TrangThai");
            bool dangDienRa = laHomNay && now >= bd && now < kt;
            bool daQua = (laHomNay && now >= kt) || ngay < DateTime.Today;

            if (!coPhieu)
            {
                cell.Value = daQua ? "—" : "Trống";
                cell.Style.BackColor = daQua ? GiaoDien.ODaQua : GiaoDien.OTrong;
                return;
            }

            string khach = $"{r.Field<string>("TenKH")}\n{r.Field<string>("SoDienThoai")}";
            if (daQua)
            {
                cell.Value = khach + "\nĐã kết thúc";
                cell.Style.BackColor = GiaoDien.ODaQua;
            }
            else if (dangDienRa)
            {
                cell.Value = khach + "\nĐang sử dụng";
                cell.Style.BackColor = GiaoDien.ODangDa;
                cell.Style.ForeColor = Color.White;
            }
            else
            {
                cell.Value = khach + "\nĐã đặt";
                cell.Style.BackColor = GiaoDien.ODaDat;
            }
        }

        private async void btnThemSan_Click(object sender, EventArgs e)
        {
            using (FormThemSan f = new FormThemSan())
                f.ShowDialog(this);
            await TaiDuLieu(false);
        }
    }
}
