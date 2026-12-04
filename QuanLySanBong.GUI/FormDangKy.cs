using System;
using System.Windows.Forms;
using QuanLySanBong.BUS;

namespace QuanLySanBong.GUI
{
    public partial class FormDangKy : Form
    {
        private readonly TaiKhoanBUS taiKhoanBUS = new TaiKhoanBUS();

        public FormDangKy()
        {
            InitializeComponent();
            Text = "Đăng ký tài khoản nhân viên";
            StartPosition = FormStartPosition.CenterParent;
            txtMatKhau.UseSystemPasswordChar = true;
            txtNhapLaiMatKhau.UseSystemPasswordChar = true;
            AcceptButton = btnDangKy;
            CancelButton = btnQuaylai;
            GiaoDien.ApDung(this);
        }

        private async void btnDangKy_Click(object sender, EventArgs e)
        {
            string tenDangNhap = txtTenDangNhap.Text;
            string matKhau = txtMatKhau.Text;
            string nhapLai = txtNhapLaiMatKhau.Text;
            string hoTen = txtHoTen.Text;

            btnDangKy.Enabled = false;
            try
            {
                await GiaoDien.TaiAsync(this, () => taiKhoanBUS.DangKy(tenDangNhap, matKhau, nhapLai, hoTen));
                ThongBao.ThanhCong("Đăng ký thành công! Bạn có thể đăng nhập bằng tài khoản vừa tạo.");
                Close();
            }
            catch (ArgumentException ex)
            {
                ThongBao.CanhBao(ex.Message);
            }
            catch (Exception ex)
            {
                ThongBao.Loi(ex, "Không đăng ký được.");
            }
            finally
            {
                if (!IsDisposed) btnDangKy.Enabled = true;
            }
        }

        private void btnQuayLai_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
