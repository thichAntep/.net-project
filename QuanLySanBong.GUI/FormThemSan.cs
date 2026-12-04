using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanBong.BUS;
using QuanLySanBong.DTO;

namespace QuanLySanBong.GUI
{
    /// <summary>Quản lý sân (chỉ Admin): thêm sân kèm khung giờ, xóa khung giờ của sân.</summary>
    public partial class FormThemSan : Form
    {
        private readonly SanBongBUS sanBongBus = new SanBongBUS();
        private readonly LoaiSanBUS loaiSanBus = new LoaiSanBUS();
        private readonly KhungGioBUS khungGioBus = new KhungGioBUS();
        private bool dangTaiDuLieu;

        public FormThemSan()
        {
            InitializeComponent();
            Text = "Quản lý sân";
            StartPosition = FormStartPosition.CenterParent;
            btnXoaSan.Text = "Xóa khung giờ";
            GiaoDien.ApDung(this);
            foreach (var b in new[] { btnThemSan, btnXoaSan })
            {
                b.AutoSize = true;
                b.Padding = new Padding(LogicalToDeviceUnits(8), 0, LogicalToDeviceUnits(8), 0);
            }

            btnThemSan.Click += btnThemSan_Click;
            btnXoaSan.Click += btnXoaSan_Click;
            btnLuuThem.Click += btnLuuThem_Click;
            btnHuy.Click += (s, e) => grpThemSan.Visible = false;
            btnXacNhanXoar.Click += btnXacNhanXoar_Click;
            btnHuyXoa.Click += (s, e) => grpXoaSan.Visible = false;
            cboLoaiSan.SelectedIndexChanged += cboLoaiSan_SelectedIndexChanged;
            cboXoaSan.SelectedIndexChanged += async (s, e) => await TaiKhungGioCuaSan();
            cboXoaKhungGio.SelectedIndexChanged += cboXoaKhungGio_SelectedIndexChanged;

            cboLoaiSan.DropDownStyle = ComboBoxStyle.DropDownList;
            cboXoaSan.DropDownStyle = ComboBoxStyle.DropDownList;
            cboXoaKhungGio.DropDownStyle = ComboBoxStyle.DropDownList;
            nudGiaTien.ThousandsSeparator = true;
            nudGiaTien.Increment = 10000;

            grpThemSan.Visible = false;
            grpXoaSan.Visible = false;
            Load += async (s, e) => await TaiDuLieu();
        }

        // ================== TẢI DỮ LIỆU ==================

        private async Task TaiDuLieu()
        {
            try
            {
                var (dsSan, dsLoai, dsKhung) = await GiaoDien.TaiAsync(this, () =>
                    (sanBongBus.LayDanhSachSanKemKhungGio(), loaiSanBus.LayDanhSach(), khungGioBus.LayDanhSach()));

                dangTaiDuLieu = true;
                HienDanhSachSan(dsSan);

                cboLoaiSan.DisplayMember = nameof(LoaiSanDTO.TenLoai);
                cboLoaiSan.ValueMember = nameof(LoaiSanDTO.MaLoai);
                cboLoaiSan.DataSource = dsLoai;

                clbKhungGio.Items.Clear();
                foreach (var kg in dsKhung)
                    clbKhungGio.Items.Add(kg);      // KhungGioDTO.ToString() = "06:00 - 07:30"
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không tải được dữ liệu sân.");
            }
            finally
            {
                dangTaiDuLieu = false;
            }
        }

        private void HienDanhSachSan(DataTable data)
        {
            dgvDanhSachSan.DataSource = data;
            dgvDanhSachXoa.DataSource = data.Copy();
            CauHinhDataGridView(dgvDanhSachSan);
            CauHinhDataGridView(dgvDanhSachXoa);
        }

        private static void CauHinhDataGridView(DataGridView dgv)
        {
            dgv.ReadOnly = true;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            foreach (string an in new[] { "MaSan", "MaLoai", "MaKhungGio" })
                if (dgv.Columns.Contains(an)) dgv.Columns[an]!.Visible = false;
            if (dgv.Columns.Contains("Giá tiền"))
            {
                dgv.Columns["Giá tiền"]!.DefaultCellStyle.Format = "N0";
                dgv.Columns["Giá tiền"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        // ================== THÊM SÂN ==================

        private void btnThemSan_Click(object? sender, EventArgs e)
        {
            grpThemSan.Visible = true;
            grpXoaSan.Visible = false;
            txtTenSan.Clear();
            for (int i = 0; i < clbKhungGio.Items.Count; i++)
                clbKhungGio.SetItemChecked(i, false);
            if (cboLoaiSan.Items.Count > 0)
            {
                cboLoaiSan.SelectedIndex = 0;
                cboLoaiSan_SelectedIndexChanged(null, EventArgs.Empty);
            }
            txtTenSan.Focus();
        }

        // Chọn loại sân -> điền giá mặc định theo đơn giá giờ của loại (đã có sẵn, không cần gọi DB)
        private void cboLoaiSan_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (dangTaiDuLieu || cboLoaiSan.SelectedItem is not LoaiSanDTO loai) return;
            nudGiaTien.Value = Math.Min(nudGiaTien.Maximum, Math.Max(nudGiaTien.Minimum, loai.DonGiaGio));
        }

        private async void btnLuuThem_Click(object? sender, EventArgs e)
        {
            string tenSan = txtTenSan.Text.Trim();
            int maLoai = cboLoaiSan.SelectedValue is int v ? v : 0;
            List<int> dsKhungGio = clbKhungGio.CheckedItems.OfType<KhungGioDTO>().Select(k => k.MaKhungGio).ToList();
            decimal giaTien = nudGiaTien.Value;

            if (tenSan.Length > 0 && dsKhungGio.Count > 0 &&
                !ThongBao.XacNhan($"Thêm sân \"{tenSan}\" với {dsKhungGio.Count} khung giờ, giá {giaTien:N0} đ?", "Xác nhận thêm sân"))
                return;

            btnLuuThem.Enabled = false;
            try
            {
                int maSan = await GiaoDien.TaiAsync(this, () => sanBongBus.ThemSan(tenSan, maLoai, dsKhungGio, giaTien));
                ThongBao.ThanhCong($"Thêm sân thành công!\nMã sân: {maSan}\nSố khung giờ: {dsKhungGio.Count}");
                grpThemSan.Visible = false;
                await TaiDuLieu();
            }
            catch (ArgumentException ex)
            {
                ThongBao.CanhBao(ex.Message);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không thể thêm sân.");
            }
            finally
            {
                btnLuuThem.Enabled = true;
            }
        }

        // ================== XÓA KHUNG GIỜ ==================

        private async void btnXoaSan_Click(object? sender, EventArgs e)
        {
            grpXoaSan.Visible = true;
            grpThemSan.Visible = false;
            lblLoaiSanXoa.Text = "Chưa chọn";
            lblGiaTienXoa.Text = "Chưa chọn";
            await TaiComboXoaSan();
        }

        private async Task TaiComboXoaSan()
        {
            try
            {
                DataTable data = await GiaoDien.TaiAsync(this, () => sanBongBus.LayDanhSachSan());
                dangTaiDuLieu = true;
                cboXoaKhungGio.DataSource = null;
                cboXoaSan.DisplayMember = "TenSan";
                cboXoaSan.ValueMember = "MaSan";
                cboXoaSan.DataSource = data;
                dangTaiDuLieu = false;
                await TaiKhungGioCuaSan();
            }
            catch (Exception ex)
            {
                dangTaiDuLieu = false;
                ThongBao.Loi(ex, "Không tải được danh sách sân.");
            }
        }

        private async Task TaiKhungGioCuaSan()
        {
            if (dangTaiDuLieu || cboXoaSan.SelectedValue is not int maSan) return;
            try
            {
                DataTable data = await GiaoDien.TaiAsync(this, () => sanBongBus.LayKhungGioCuaSan(maSan));
                cboXoaKhungGio.DataSource = null;
                cboXoaKhungGio.DisplayMember = "TenKhungGio";
                cboXoaKhungGio.ValueMember = "MaID";     // MaID là khóa của SanBong_KhungGio (KHÔNG phải MaKhungGio)
                cboXoaKhungGio.DataSource = data;
                if (data.Rows.Count == 0)
                {
                    lblLoaiSanXoa.Text = "Sân chưa có khung giờ";
                    lblGiaTienXoa.Text = "--";
                }
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không tải được khung giờ của sân.");
            }
        }

        private void cboXoaKhungGio_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cboXoaKhungGio.SelectedItem is not DataRowView row) return;
            lblLoaiSanXoa.Text = row["TenLoai"].ToString();
            lblGiaTienXoa.Text = Convert.ToDecimal(row["GiaTien"]).ToString("N0") + " đ";
        }

        private async void btnXacNhanXoar_Click(object? sender, EventArgs e)
        {
            if (cboXoaKhungGio.SelectedValue is not int maID)
            {
                ThongBao.CanhBao("Bạn chưa chọn khung giờ cần xóa.");
                return;
            }
            string tenSan = cboXoaSan.Text;
            if (!ThongBao.XacNhan($"Xóa khung giờ {cboXoaKhungGio.Text} của {tenSan}?\n\n" +
                                  "Nếu đây là khung giờ cuối cùng và sân chưa từng có lịch đặt/hóa đơn, sân sẽ bị xóa.",
                                  "Xác nhận xóa"))
                return;

            btnXacNhanXoar.Enabled = false;
            try
            {
                string ketQua = await GiaoDien.TaiAsync(this, () => sanBongBus.XoaKhungGio(maID, tenSan));
                ThongBao.ThanhCong(ketQua);
                await TaiDuLieu();
                await TaiComboXoaSan();
            }
            catch (InvalidOperationException ex)
            {
                ThongBao.CanhBao(ex.Message);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không thể xóa khung giờ.");
            }
            finally
            {
                btnXacNhanXoar.Enabled = true;
            }
        }
    }
}
