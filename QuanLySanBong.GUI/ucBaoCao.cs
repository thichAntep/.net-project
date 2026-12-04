using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanBong.BUS;
using QuanLySanBong.DTO;

namespace QuanLySanBong.GUI
{
    public partial class ucBaoCao : UserControl
    {
        private readonly CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
        private bool dangTai;

        public ucBaoCao()
        {
            InitializeComponent();
            GiaoDien.ApDung(this);
            ChinhGiaoDien();

            // Designer mới gắn sẵn btnThangNay; gắn các sự kiện còn thiếu
            Load += ucBaoCao_Load;
            btnThongKe.Click += btnThongKe_Click;
            btnHomNay.Click += btnHomNay_Click;
            btnXuatExcel.Click += btnXuatExcel_Click;
        }

        /// <summary>Đổi 4 thẻ tổng kết sang kiểu thẻ dùng chung với Trang Chủ.</summary>
        private void ChinhGiaoDien()
        {
            var bang = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
            for (int i = 0; i < 4; i++)
                bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            bang.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var the = new[] { lblTongDoanhThu, lblTienSan, lblTienDichVu, lblTongHoaDon };
            var tieuDe = new[] { "Tổng doanh thu", "Tiền sân", "Tiền dịch vụ", "Số hóa đơn" };
            var mau = new[] { GiaoDien.Chinh, GiaoDien.XanhLa, GiaoDien.Cam, System.Drawing.Color.FromArgb(14, 165, 233) };
            for (int i = 0; i < 4; i++)
            {
                the[i].Parent!.Controls.Remove(the[i]);
                GiaoDien.TaoThe(the[i], tieuDe[i], mau[i]);
                bang.Controls.Add(the[i], i, 0);
            }

            pnlCards.Controls.Clear();     // bỏ các panel thẻ cũ (đặt vị trí cố định, dễ lệch)
            pnlCards.Controls.Add(bang);
            pnlCards.Height = LogicalToDeviceUnits(130);
            pnlCards.Padding = new Padding(LogicalToDeviceUnits(10), LogicalToDeviceUnits(10), LogicalToDeviceUnits(10), LogicalToDeviceUnits(6));

            dgvBaoCao.ReadOnly = true;
            dgvBaoCao.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvBaoCao.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            cboSanBong.DropDownStyle = ComboBoxStyle.DropDownList;

            XepBoLoc();
        }

        /// <summary>Xếp lại bộ lọc thành 1 hàng ngang (Designer đặt vị trí cố định nên bị chồng nhau).</summary>
        private void XepBoLoc()
        {
            int d(int v) => LogicalToDeviceUnits(v);
            foreach (var dtp in new[] { dtpTuNgay, dtpDenNgay })
            {
                dtp.Format = DateTimePickerFormat.Custom;
                dtp.CustomFormat = "dd/MM/yyyy";
                dtp.Width = d(130);
            }
            cboSanBong.Width = d(190);

            var hang = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(d(6), d(4), 0, 0) };
            Control[] thuTu = { lblTuNgay, dtpTuNgay, lblDenNgay, dtpDenNgay, lblSan, cboSanBong, btnHomNay, btnThangNay, btnThongKe, btnXuatExcel };
            foreach (Control c in thuTu)
            {
                groupBox1.Controls.Remove(c);
                c.Dock = DockStyle.None;
                c.Anchor = AnchorStyles.Left;
                if (c is Label l) { l.AutoSize = true; c.Margin = new Padding(d(8), d(10), d(2), 0); }
                else if (c is Button b) { b.AutoSize = false; b.Size = new Size(d(110), d(34)); c.Margin = new Padding(d(6), d(3), 0, 0); }
                else c.Margin = new Padding(0, d(6), d(6), 0);
                hang.Controls.Add(c);
            }
            btnXuatExcel.Text = "Xuất Excel";
            groupBox1.Controls.Add(hang);
            groupBox1.Height = d(80);
        }

        private async void ucBaoCao_Load(object? sender, EventArgs e)
        {
            if (DesignMode) return;
            SetMacDinhNgayThang();
            await LoadDanhSachSanBong();
            await LoadBaoCao();
        }

        // Đổ danh sách sân vào ComboBox
        private async Task LoadDanhSachSanBong()
        {
            try
            {
                DataTable dt = await GiaoDien.TaiAsync(this, () => BaoCaoBUS.Instance.GetDanhSachSanBong());
                DataRow topRow = dt.NewRow();
                topRow["MaSan"] = 0;
                topRow["TenSan"] = "-- Tất cả các sân --";
                dt.Rows.InsertAt(topRow, 0);

                cboSanBong.DisplayMember = "TenSan";
                cboSanBong.ValueMember = "MaSan";
                cboSanBong.DataSource = dt;
                cboSanBong.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không tải được danh sách sân.");
            }
        }

        private void SetMacDinhNgayThang()
        {
            DateTime now = DateTime.Today;
            dtpTuNgay.Value = new DateTime(now.Year, now.Month, 1);
            dtpDenNgay.Value = now;
        }

        // Lấy dữ liệu và hiển thị lên lưới + thẻ tổng kết
        private async Task LoadBaoCao()
        {
            if (dangTai) return;
            dangTai = true;
            btnThongKe.Enabled = false;
            try
            {
                DateTime tuNgay = dtpTuNgay.Value, denNgay = dtpDenNgay.Value;
                int maSan = cboSanBong.SelectedValue != null && int.TryParse(cboSanBong.SelectedValue.ToString(), out int v) ? v : 0;

                List<BaoCaoHoaDonDTO> list = await GiaoDien.TaiAsync(dgvBaoCao,
                    () => BaoCaoBUS.Instance.GetDanhSachHoaDon(tuNgay, denNgay, maSan));

                dgvBaoCao.DataSource = null;
                dgvBaoCao.DataSource = list;
                FormatDataGridView();

                // Doanh thu chỉ tính hóa đơn đã thanh toán
                var daThu = list.Where(x => x.TrangThai == HangSo.HD_DA_THANH_TOAN).ToList();
                int chuaThu = list.Count - daThu.Count;
                GiaoDien.DatGiaTriThe(lblTongDoanhThu, daThu.Sum(x => x.TongTien).ToString("N0", vi) + " đ", "hóa đơn đã thanh toán");
                GiaoDien.DatGiaTriThe(lblTienSan, daThu.Sum(x => x.TienSan).ToString("N0", vi) + " đ");
                GiaoDien.DatGiaTriThe(lblTienDichVu, daThu.Sum(x => x.TienDichVu).ToString("N0", vi) + " đ");
                GiaoDien.DatGiaTriThe(lblTongHoaDon, list.Count.ToString(),
                    chuaThu > 0 ? $"{daThu.Count} đã thu • {chuaThu} chưa thu" : "tất cả đã thanh toán");
            }
            catch (ArgumentException ex)
            {
                ThongBao.CanhBao(ex.Message);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không lấy được dữ liệu báo cáo.");
            }
            finally
            {
                dangTai = false;
                btnThongKe.Enabled = true;
            }
        }

        private void FormatDataGridView()
        {
            void Cot(string ten, string tieuDe, string? dinhDang = null)
            {
                var c = dgvBaoCao.Columns[ten];
                if (c == null) return;
                c.HeaderText = tieuDe;
                if (dinhDang != null)
                {
                    c.DefaultCellStyle.Format = dinhDang;
                    if (dinhDang == "N0") c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }

            Cot("MaHD", "Mã HĐ");
            Cot("TenSan", "Tên sân");
            Cot("TenKH", "Khách hàng");
            Cot("NhanVienLap", "NV lập");
            Cot("GioVao", "Giờ vào", "dd/MM/yyyy HH:mm");
            Cot("GioRa", "Giờ ra", "dd/MM/yyyy HH:mm");
            Cot("TienSan", "Tiền sân", "N0");
            Cot("TienDichVu", "Tiền dịch vụ", "N0");
            Cot("TongTien", "Tổng tiền", "N0");
            Cot("TrangThai", "Trạng thái");
        }

        private async void btnThongKe_Click(object? sender, EventArgs e) => await LoadBaoCao();

        private async void btnHomNay_Click(object? sender, EventArgs e)
        {
            dtpTuNgay.Value = DateTime.Today;
            dtpDenNgay.Value = DateTime.Today;
            await LoadBaoCao();
        }

        private async void btnThangNay_Click(object sender, EventArgs e)
        {
            SetMacDinhNgayThang();
            DateTime now = DateTime.Today;
            dtpDenNgay.Value = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
            await LoadBaoCao();
        }

        // Xuất CSV (UTF-8 có BOM để Excel đọc đúng tiếng Việt), không cần thư viện ngoài
        private void btnXuatExcel_Click(object? sender, EventArgs e)
        {
            if (dgvBaoCao.Rows.Count == 0)
            {
                ThongBao.CanhBao("Không có dữ liệu để xuất!");
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "CSV mở bằng Excel (*.csv)|*.csv",
                FileName = $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                var cot = dgvBaoCao.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
                static string Bao(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

                var sb = new StringBuilder();
                sb.AppendLine(string.Join(",", cot.Select(c => Bao(c.HeaderText))));
                foreach (DataGridViewRow row in dgvBaoCao.Rows)
                    sb.AppendLine(string.Join(",", cot.Select(c => Bao(row.Cells[c.Index].FormattedValue?.ToString()))));

                File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                ThongBao.ThanhCong("Xuất báo cáo thành công!\n" + sfd.FileName);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không xuất được file.");
            }
        }
    }
}
