using System;
using System.Data;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanBong.BUS;
using QuanLySanBong.DTO;

namespace QuanLySanBong.GUI
{
    public partial class ucHoaDon : UserControl
    {
        private readonly HoaDonBUS bus = new HoaDonBUS();
        private readonly CultureInfo vi = new CultureInfo("vi-VN");
        private int maHDDangChon = -1;
        private int lanChonCuoi;   // bỏ kết quả cũ nếu người dùng đã chọn sang dòng khác
        private bool dangTai;

        public ucHoaDon()
        {
            InitializeComponent();
            GiaoDien.ApDung(this);
            ChinhGiaoDien();
            Load += ucHoaDon_Load;
            // Quay lại màn hình thì tải lại danh sách (có thể vừa thanh toán / gọi món ở màn Dịch Vụ)
            ParentChanged += async (s, e) => { if (Parent != null && cboTrangThai.Items.Count > 0) await LoadHoaDon(); };
            btnTim.Click += async (s, e) => await LoadHoaDon();
            btnLamMoi.Click += async (s, e) => { txtTim.Clear(); cboTrangThai.SelectedIndex = 0; await LoadHoaDon(); };
            btnThanhToan.Click += btnThanhToan_Click;
            dgvHoaDon.SelectionChanged += async (s, e) => await HienDongDangChon();
            txtTim.KeyDown += async (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                await LoadHoaDon();
            };
        }

        /// <summary>
        /// Xếp lại bộ lọc và khung chi tiết bên phải (Designer đặt vị trí cố định nên chữ bị đè nhau).
        /// </summary>
        private void ChinhGiaoDien()
        {
            int d(int v) => LogicalToDeviceUnits(v);

            // Bộ lọc: các ô co giãn theo cột
            foreach (var dtp in new[] { dtpTuNgay, dtpDenNgay })
            {
                dtp.Format = DateTimePickerFormat.Custom;
                dtp.CustomFormat = "'Từ' dd/MM/yyyy";
            }
            dtpDenNgay.CustomFormat = "'Đến' dd/MM/yyyy";
            foreach (Control c in new Control[] { dtpTuNgay, dtpDenNgay, cboTrangThai, txtTim })
            {
                c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                c.Margin = new Padding(d(6), 0, d(6), 0);
            }
            btnTim.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnTim.Height = d(36);
            btnTim.Text = "🔍  Tìm kiếm";

            // Khung chi tiết: xếp dọc từ trên xuống
            var bang = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                Padding = new Padding(d(14), d(8), d(14), d(10)),
                BackColor = GiaoDien.The
            };
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            var nut = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
            foreach (var b in new[] { btnThanhToan, btnLamMoi })
            {
                pnlChiTiet.Controls.Remove(b);
                b.Size = new System.Drawing.Size(d(140), d(38));
                b.Margin = new Padding(0, d(6), d(10), 0);
                nut.Controls.Add(b);
            }
            btnThanhToan.Text = "💳  Thanh toán";
            btnLamMoi.Text = "Làm mới";

            Control[] thuTu = { lblMaHD, lblSan, lblKhach, lblGioVao, lblGioRa, dgvChiTiet, lblTienSan, lblTienDV, lblTongTien, nut };
            foreach (Control c in thuTu)
            {
                pnlChiTiet.Controls.Remove(c);
                c.Dock = DockStyle.Fill;
                if (c is Label l) { l.AutoSize = true; l.Margin = new Padding(0, d(3), 0, d(3)); }
                bang.RowStyles.Add(c == dgvChiTiet ? new RowStyle(SizeType.Percent, 100f) : new RowStyle(SizeType.AutoSize));
                bang.Controls.Add(c, 0, bang.RowStyles.Count - 1);
            }
            bang.RowCount = bang.RowStyles.Count;
            dgvChiTiet.Margin = new Padding(0, d(8), 0, d(8));
            lblMaHD.Font = new System.Drawing.Font("Segoe UI Semibold", 13f, System.Drawing.FontStyle.Bold);
            lblTongTien.Font = new System.Drawing.Font("Segoe UI Semibold", 13f, System.Drawing.FontStyle.Bold);

            pnlChiTiet.Controls.Add(bang);
            pnlChiTiet.Padding = new Padding(d(10), 0, 0, 0);
        }

        private async void ucHoaDon_Load(object? sender, EventArgs e)
        {
            if (DesignMode) return;

            dtpTuNgay.Value = DateTime.Today.AddDays(-30);
            dtpDenNgay.Value = DateTime.Today;
            cboTrangThai.Items.AddRange(new object[] { "Tất cả", HoaDonBUS.CHUA_THANH_TOAN, HoaDonBUS.DA_THANH_TOAN });
            cboTrangThai.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTrangThai.SelectedIndex = 0;
            txtTim.PlaceholderText = "Mã HĐ, tên sân, tên khách... (Enter để tìm)";

            dgvHoaDon.ReadOnly = true;
            dgvHoaDon.MultiSelect = false;
            dgvHoaDon.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHoaDon.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvChiTiet.ReadOnly = true;
            dgvChiTiet.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            lblTongTien.ForeColor = GiaoDien.Chinh;

            XoaChiTiet();
            await LoadHoaDon();
        }

        private async Task LoadHoaDon()
        {
            if (dangTai) return;
            dangTai = true;
            try
            {
                string tt = cboTrangThai.SelectedIndex <= 0 ? "" : cboTrangThai.Text;
                DateTime tu = dtpTuNgay.Value, den = dtpDenNgay.Value;
                string tuKhoa = txtTim.Text.Trim();

                DataTable dt = await GiaoDien.TaiAsync(dgvHoaDon, () => bus.TimHoaDon(tu, den, tt, tuKhoa));
                dgvHoaDon.DataSource = dt;
                DinhDangLuoiHoaDon();
                if (dt.Rows.Count == 0) XoaChiTiet();
            }
            catch (ArgumentException ex)
            {
                ThongBao.CanhBao(ex.Message);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không tải được danh sách hóa đơn.");
            }
            finally
            {
                dangTai = false;
            }
        }

        private void DinhDangLuoiHoaDon()
        {
            var c = dgvHoaDon.Columns;
            c["MaHD"]!.HeaderText = "Mã HĐ";
            c["MaHD"]!.FillWeight = 50;
            c["TenSan"]!.HeaderText = "Sân";
            c["TenKH"]!.HeaderText = "Khách hàng";
            c["GioVao"]!.HeaderText = "Giờ vào";
            c["GioRa"]!.HeaderText = "Giờ ra";
            c["TongTien"]!.HeaderText = "Tổng tiền";
            c["TrangThai"]!.HeaderText = "Trạng thái";
            c["GioVao"]!.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
            c["GioRa"]!.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
            c["TongTien"]!.DefaultCellStyle.Format = "N0";
            c["TongTien"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private async Task HienDongDangChon()
        {
            if (dgvHoaDon.CurrentRow == null || dgvHoaDon.CurrentRow.Cells["MaHD"].Value is not int maHD)
                return;
            maHDDangChon = maHD;
            int lan = ++lanChonCuoi;

            try
            {
                var (hd, chiTiet) = await GiaoDien.TaiAsync(dgvChiTiet, () => (bus.GetById(maHD), bus.GetChiTietDichVu(maHD)));
                if (lan != lanChonCuoi) return;      // đã chọn sang dòng khác trong lúc chờ
                if (hd == null) { XoaChiTiet(); return; }
                HienChiTiet(hd, chiTiet);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không tải được chi tiết hóa đơn.");
            }
        }

        private void HienChiTiet(HoaDonDTO hd, DataTable chiTiet)
        {
            lblMaHD.Text = "Hóa đơn #" + hd.MaHD;
            lblSan.Text = "Sân: " + hd.TenSan;
            lblKhach.Text = "Khách: " + hd.TenKH;
            lblGioVao.Text = "Giờ vào: " + hd.GioVao.ToString("dd/MM/yyyy HH:mm");
            lblGioRa.Text = "Giờ ra: " + (hd.GioRa.HasValue ? hd.GioRa.Value.ToString("dd/MM/yyyy HH:mm") : "--");
            lblTienSan.Text = "Tiền sân: " + hd.TienSan.ToString("N0", vi) + " đ";
            lblTienDV.Text = "Tiền dịch vụ: " + hd.TienDichVu.ToString("N0", vi) + " đ";
            lblTongTien.Text = "TỔNG: " + hd.TongTien.ToString("N0", vi) + " đ";

            dgvChiTiet.DataSource = chiTiet;
            var c = dgvChiTiet.Columns;
            c["TenDV"]!.HeaderText = "Dịch vụ";
            c["DVT"]!.HeaderText = "ĐVT";
            c["SoLuong"]!.HeaderText = "SL";
            c["DonGia"]!.HeaderText = "Đơn giá";
            c["ThanhTien"]!.HeaderText = "Thành tiền";
            c["DonGia"]!.DefaultCellStyle.Format = "N0";
            c["ThanhTien"]!.DefaultCellStyle.Format = "N0";

            btnThanhToan.Enabled = hd.TrangThai != HoaDonBUS.DA_THANH_TOAN;
        }

        private void XoaChiTiet()
        {
            maHDDangChon = -1;
            lblMaHD.Text = "Chưa chọn hóa đơn";
            lblSan.Text = lblKhach.Text = lblGioVao.Text = lblGioRa.Text = "";
            lblTienSan.Text = lblTienDV.Text = lblTongTien.Text = "";
            dgvChiTiet.DataSource = null;
            btnThanhToan.Enabled = false;
        }

        private async void btnThanhToan_Click(object? sender, EventArgs e)
        {
            if (maHDDangChon < 0) return;
            int maHD = maHDDangChon;

            btnThanhToan.Enabled = false;
            try
            {
                // Tính tiền trước, cho người dùng xem lại rồi mới chốt
                HoaDonDTO hd = await GiaoDien.TaiAsync(this, () => bus.TinhTien(maHD));
                string canhBao = HoaDonBUS.CanhBao(hd);
                if (!ThongBao.XacNhan(InHoaDon.MoTaTien(hd) + (canhBao.Length > 0 ? "\n\n" + canhBao : "") +
                                      "\n\nXác nhận thanh toán?", "Thanh toán"))
                {
                    btnThanhToan.Enabled = true;
                    return;
                }

                hd = await GiaoDien.TaiAsync(this, () => bus.ThanhToan(hd));
                ThongBao.ThanhCong($"Thanh toán thành công hóa đơn #{hd.MaHD}!\nCòn phải thu: {hd.ConPhaiThu.ToString("N0", vi)} đ");

                // Chỉ cập nhật dòng vừa thanh toán thay vì tải lại toàn bộ danh sách
                if (dgvHoaDon.CurrentRow?.DataBoundItem is DataRowView dong && Convert.ToInt32(dong["MaHD"]) == maHD)
                {
                    dong["GioRa"] = (object?)hd.GioRa ?? DBNull.Value;
                    dong["TongTien"] = hd.TongTien;
                    dong["TrangThai"] = hd.TrangThai;
                }
                await HienDongDangChon();
            }
            catch (InvalidOperationException ex)
            {
                ThongBao.CanhBao(ex.Message);
                await LoadHoaDon();
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không thanh toán được.");
                btnThanhToan.Enabled = true;
            }
        }
    }
}
