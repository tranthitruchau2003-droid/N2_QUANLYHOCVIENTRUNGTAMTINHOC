using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.HocVien
{
    public partial class QuanLyHocVien : System.Web.UI.Page
    {
        private bool LaQuanTriHoacNV
        {
            get
            {
                string q = MasterPage.ChuanHoaQuyen(Session["Quyen"]);
                return q == "Admin" || q == "NhanVien";
            }
        }

        private string TuKhoaHienTai
        {
            get { return ViewState["TuKhoaTimHV"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTimHV"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (IsPostBack)
            {
                pnlThongBao.Visible = false;
            }
            else
            {
                TuKhoaHienTai = "";
                txtTimKiem.Text = "";
                TaiDanhSach();
                TaiGoiYTimKiem();
                SinhMaHVMoiHienThi();
                btnThem.Visible = true;
                btnCapNhat.Visible = false;
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void SinhMaHVMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(mahocvien, 3, 10) AS INT)), 0) FROM HOCVIEN WHERE mahocvien LIKE 'HV[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maHV = "HV" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM HOCVIEN WHERE mahocvien=@ma", new[] { new SqlParameter("@ma", maHV) })) > 0)
            {
                maHV = "HV" + (++soLuong).ToString("D2");
            }
            txtMaHV.Text = maHV;
        }

        private string SinhMaHVTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(mahocvien, 3, 10) AS INT)), 0) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien LIKE 'HV[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maHV = "HV" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM HOCVIEN WHERE mahocvien=@ma", conn, tran))
            {
                cmdDup.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maHV;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maHV = "HV" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@ma"].Value = maHV;
                }
            }
            return maHV;
        }

        private void TaiDanhSach(string tuKhoa = null)
        {
            string kw = (tuKhoa ?? TuKhoaHienTai).Trim();
            string kwParam = string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%";
            string sql = @"SELECT hv.*,
                                  (SELECT COUNT(*) FROM DANGKY dk
                                   WHERE dk.mahocvien = hv.mahocvien
                                     AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                     AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền') AS SoLopHoc,
                                  ISNULL(STUFF((
                                      SELECT '<br/>' + N'• <b>' + ISNULL(l.malop + N' - ' + l.tenlop, kh.tenkhoahoc) + N'</b> (' + kh.tenkhoahoc
                                             + ISNULL(N', KG: ' + FORMAT(l.ngaykhaigiang, 'dd/MM/yyyy'), N'')
                                             + N' - ' + ISNULL(dk.trangthaithanhtoan, N'Chưa thanh toán') + N')'
                                      FROM DANGKY dk
                                      JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                                      LEFT JOIN LOPHOC l ON dk.malop = l.malop
                                      WHERE dk.mahocvien = hv.mahocvien
                                        AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                        AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                      ORDER BY dk.ngaydangky DESC
                                      FOR XML PATH(''), TYPE
                                  ).value('.', 'NVARCHAR(MAX)'), 1, 5, N''), N'Chưa đăng ký lớp nào') AS ChiTietLop
                           FROM HOCVIEN hv
                           WHERE (@kw = '' OR hv.mahocvien COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR hv.dienthoai COLLATE Latin1_General_CI_AI LIKE @kw)
                           ORDER BY TRY_CAST(SUBSTRING(hv.mahocvien, 3, 10) AS INT) DESC, hv.mahocvien DESC";
            gvHocVien.DataSource = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kw", kwParam) });
            gvHocVien.DataBind();
        }


        private void TaiGoiYTimKiem()
        {
            DataTable dt = kncsdl.DocDuLieu(
                "SELECT TOP 50 mahocvien, hoten, dienthoai FROM HOCVIEN ORDER BY TRY_CAST(SUBSTRING(mahocvien, 3, 10) AS INT) DESC, mahocvien DESC");
            StringBuilder sb = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string ma = Convert.ToString(r["mahocvien"])?.Trim() ?? "";
                string ten = Convert.ToString(r["hoten"])?.Trim() ?? "";
                string sdt = Convert.ToString(r["dienthoai"])?.Trim() ?? "";
                sb.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} - {3}</button>",
                    HttpUtility.HtmlAttributeEncode(ma),
                    HttpUtility.HtmlEncode(ma),
                    HttpUtility.HtmlEncode(ten),
                    HttpUtility.HtmlEncode(sdt));
            }
            litGoiY.Text = sb.ToString();
        }

        private void HienThongBao(string msg, bool laLoi = false)
        {
            pnlThongBao.Visible = true;
            pnlThongBao.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litThongBao.Text = HttpUtility.HtmlEncode(msg);
        }

        private bool KiemTraDuLieu(out string hoTen, out object ngaySinhParam, out string gioiTinh, out string sdt, out string email, out string diaChi)
        {
            hoTen = txtHoTen.Text.Trim();
            ngaySinhParam = DBNull.Value;
            gioiTinh = ddlGioiTinh.SelectedValue == "Nữ" ? "Nữ" : "Nam";
            sdt = txtDienThoai.Text.Trim();
            email = txtEmail.Text.Trim();
            diaChi = txtDiaChi.Text.Trim();

            if (string.IsNullOrWhiteSpace(hoTen) || hoTen.Length > 100)
            {
                HienThongBao("Vui lòng nhập Họ tên học viên hợp lệ (tối đa 100 ký tự)!", true);
                txtHoTen.Focus();
                return false;
            }
            if (!Regex.IsMatch(hoTen, @"^[\p{L}\s'.-]+$"))
            {
                HienThongBao("Họ tên học viên chỉ được chứa chữ cái và khoảng trắng, không chứa số hoặc ký tự đặc biệt!", true);
                txtHoTen.Focus();
                return false;
            }

            if (!string.IsNullOrWhiteSpace(txtNgaySinh.Text))
            {
                DateTime ns;
                if (!DateTime.TryParse(txtNgaySinh.Text, out ns) || ns.Date > DateTime.Today.AddYears(-5) || ns.Year < 1940)
                {
                    HienThongBao("Ngày sinh không hợp lệ (học viên phải từ 5 tuổi trở lên và từ năm 1940 trở đi)!", true);
                    txtNgaySinh.Focus();
                    return false;
                }
                ngaySinhParam = ns.Date;
            }

            if (string.IsNullOrEmpty(sdt) || !Regex.IsMatch(sdt, @"^0\d{9}$"))
            {
                HienThongBao("Số điện thoại không hợp lệ (phải gồm 10 chữ số và bắt đầu bằng số 0)!", true);
                txtDienThoai.Focus();
                return false;
            }

            if (!string.IsNullOrEmpty(email) && (email.Length > 100 || !Regex.IsMatch(email, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$")))
            {
                HienThongBao("Email không đúng định dạng hoặc vượt quá 100 ký tự (ví dụ: ten@gmail.com)!", true);
                txtEmail.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(diaChi) || diaChi.Length > 255)
            {
                HienThongBao("Vui lòng nhập Địa chỉ học viên hợp lệ (tối đa 255 ký tự)!", true);
                txtDiaChi.Focus();
                return false;
            }
            if (!Regex.IsMatch(diaChi, @"^[\p{L}\d\s,./-]+$") || !Regex.IsMatch(diaChi, @"[\p{L}]"))
            {
                HienThongBao("Địa chỉ không hợp lệ (phải có chữ cái và không được chứa ký tự đặc biệt như |, <, >)!", true);
                txtDiaChi.Focus();
                return false;
            }

            return true;
        }

        private bool KiemTraTrungTrongGiaoDich(string sdt, string email, string boQuaMaHV, SqlConnection conn, SqlTransaction tran, out string loi)
        {
            loi = "";

            using (SqlCommand cmdSDT = new SqlCommand(
                "SELECT COUNT(*) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE LTRIM(RTRIM(dienthoai))=@dt AND (@ma = '' OR mahocvien <> @ma)",
                conn, tran))
            {
                cmdSDT.Parameters.AddWithValue("@dt", sdt);
                cmdSDT.Parameters.AddWithValue("@ma", boQuaMaHV ?? "");
                if (Convert.ToInt32(cmdSDT.ExecuteScalar()) > 0)
                {
                    loi = "Số điện thoại này đã thuộc về học viên khác!";
                    return true;
                }
            }

            if (!string.IsNullOrEmpty(email))
            {
                using (SqlCommand cmdEm = new SqlCommand(
                    "SELECT COUNT(*) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE LOWER(LTRIM(RTRIM(ISNULL(email,''))))=LOWER(@em) AND (@ma = '' OR mahocvien <> @ma)",
                    conn, tran))
                {
                    cmdEm.Parameters.AddWithValue("@em", email);
                    cmdEm.Parameters.AddWithValue("@ma", boQuaMaHV ?? "");
                    if (Convert.ToInt32(cmdEm.ExecuteScalar()) > 0)
                    {
                        loi = "Email này đã được sử dụng cho học viên khác!";
                        return true;
                    }
                }
            }

            return false;
        }

        protected void btnThem_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string hoTen, gioiTinh, sdt, email, diaChi;
            object ngaySinhParam;
            if (!KiemTraDuLieu(out hoTen, out ngaySinhParam, out gioiTinh, out sdt, out email, out diaChi)) return;

            string maHVMoi = "";
            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string loiTrung;
                        if (KiemTraTrungTrongGiaoDich(sdt, email, "", conn, tran, out loiTrung))
                        {
                            tran.Rollback();
                            HienThongBao(loiTrung, true);
                            return;
                        }

                        maHVMoi = SinhMaHVTrongGiaoDich(conn, tran);

                        string sql = @"INSERT INTO HOCVIEN(mahocvien, hoten, ngaysinh, gioitinh, dienthoai, email, diachi)
                                       VALUES(@ma, @ten, @ns, @gt, @dt, @em, @dc)";
                        using (SqlCommand cmdIns = new SqlCommand(sql, conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maHVMoi);
                            cmdIns.Parameters.AddWithValue("@ten", hoTen);
                            cmdIns.Parameters.AddWithValue("@ns", ngaySinhParam);
                            cmdIns.Parameters.AddWithValue("@gt", gioiTinh);
                            cmdIns.Parameters.AddWithValue("@dt", sdt);
                            cmdIns.Parameters.AddWithValue("@em", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                            cmdIns.Parameters.AddWithValue("@dc", diaChi);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi thêm học viên", ex.GetType().Name);
                        HienThongBao("Không thể thêm học viên lúc này. Vui lòng kiểm tra lại thông tin!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Thêm học viên", $"Mã HV: {maHVMoi} - {hoTen}");
            HienThongBao($"Thêm học viên mới ({maHVMoi}) thành công!", false);

            gvHocVien.PageIndex = 0;
            TaiDanhSach();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnCapNhat_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maHV = txtMaHV.Text.Trim();
            if (string.IsNullOrEmpty(maHV))
            {
                HienThongBao("Vui lòng chọn học viên cần cập nhật!", true);
                return;
            }

            string hoTen, gioiTinh, sdt, email, diaChi;
            object ngaySinhParam;
            if (!KiemTraDuLieu(out hoTen, out ngaySinhParam, out gioiTinh, out sdt, out email, out diaChi)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdExist = new SqlCommand("SELECT COUNT(*) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@ma", conn, tran))
                        {
                            cmdExist.Parameters.AddWithValue("@ma", maHV);
                            if (Convert.ToInt32(cmdExist.ExecuteScalar()) == 0)
                            {
                                tran.Rollback();
                                HienThongBao("Học viên này chưa có trong danh sách. Hãy bấm Thêm mới!", true);
                                return;
                            }
                        }

                        string loiTrung;
                        if (KiemTraTrungTrongGiaoDich(sdt, email, maHV, conn, tran, out loiTrung))
                        {
                            tran.Rollback();
                            HienThongBao(loiTrung, true);
                            return;
                        }

                        string sql = @"UPDATE HOCVIEN SET hoten=@ten, ngaysinh=@ns, gioitinh=@gt, dienthoai=@dt, email=@em, diachi=@dc
                                       WHERE mahocvien=@ma";
                        using (SqlCommand cmdUpd = new SqlCommand(sql, conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@ma", maHV);
                            cmdUpd.Parameters.AddWithValue("@ten", hoTen);
                            cmdUpd.Parameters.AddWithValue("@ns", ngaySinhParam);
                            cmdUpd.Parameters.AddWithValue("@gt", gioiTinh);
                            cmdUpd.Parameters.AddWithValue("@dt", sdt);
                            cmdUpd.Parameters.AddWithValue("@em", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                            cmdUpd.Parameters.AddWithValue("@dc", diaChi);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sửa học viên", $"{maHV}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật thông tin học viên!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Sửa học viên", $"Mã HV: {maHV} - {hoTen}");
            HienThongBao("Cập nhật thông tin học viên thành công!", false);
            TaiDanhSach();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void gvHocVien_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Chon")
            {
                if (!LaQuanTriHoacNV) return;

                string ma = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM HOCVIEN WHERE mahocvien=@ma", new[] { new SqlParameter("@ma", ma) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    txtMaHV.Text = Convert.ToString(r["mahocvien"]) ?? "";
                    txtHoTen.Text = Convert.ToString(r["hoten"]) ?? "";
                    txtNgaySinh.Text = r["ngaysinh"] != DBNull.Value
                        ? Convert.ToDateTime(r["ngaysinh"]).ToString("yyyy-MM-dd")
                        : "";

                    string gt = Convert.ToString(r["gioitinh"]) ?? "";
                    if (ddlGioiTinh.Items.FindByValue(gt) != null)
                        ddlGioiTinh.SelectedValue = gt;
                    else if (ddlGioiTinh.Items.Count > 0)
                        ddlGioiTinh.SelectedIndex = 0;

                    txtDienThoai.Text = Convert.ToString(r["dienthoai"]) ?? "";
                    txtEmail.Text = r["email"] != DBNull.Value ? Convert.ToString(r["email"]) : "";
                    txtDiaChi.Text = Convert.ToString(r["diachi"]) ?? "";
                    btnThem.Visible = false;
                    btnCapNhat.Visible = true;
                    pnlThongBao.Visible = false;
                }
            }
        }

        protected void btnXoaChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string ma = (hfMaHocVienXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdRef = new SqlCommand(
                            @"SELECT (SELECT COUNT(*) FROM DANGKY WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@ma)
                                   + (SELECT COUNT(*) FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@ma)
                                   + (SELECT COUNT(*) FROM DIEMDANH WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@ma)",
                            conn, tran))
                        {
                            cmdRef.Parameters.AddWithValue("@ma", ma);
                            if (Convert.ToInt32(cmdRef.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Không thể xóa học viên này vì đã có dữ liệu Đăng ký khóa học, Điểm danh hoặc Kỳ thi!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM HOCVIEN WHERE mahocvien=@ma", conn, tran))
                        {
                            cmdDel.Parameters.AddWithValue("@ma", ma);
                            int kq = cmdDel.ExecuteNonQuery();
                            if (kq == 0)
                            {
                                tran.Rollback();
                                HienThongBao("Học viên không tồn tại hoặc đã bị xóa trước đó!", true);
                                return;
                            }
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi xóa học viên", $"{ma}: {ex.GetType().Name}");
                        HienThongBao("Không thể xóa học viên này do đang ràng buộc dữ liệu!", true);
                        return;
                    }
                }
            }

            hfMaHocVienXoa.Value = "";
            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xóa học viên", "Mã HV: " + ma);
            HienThongBao("Đã xóa học viên thành công.", false);

            if (gvHocVien.Rows.Count == 1 && gvHocVien.PageIndex > 0)
                gvHocVien.PageIndex--;
            TaiDanhSach();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        private void LamMoiForm()
        {
            txtHoTen.Text = txtNgaySinh.Text = txtDienThoai.Text = txtEmail.Text = txtDiaChi.Text = "";
            if (ddlGioiTinh.Items.Count > 0) ddlGioiTinh.SelectedIndex = 0;
            SinhMaHVMoiHienThi();
            btnThem.Visible = true;
            btnCapNhat.Visible = false;
        }

        protected void btnLamMoi_Click(object sender, EventArgs e)
        {
            LamMoiForm();
            TuKhoaHienTai = "";
            txtTimKiem.Text = "";
            gvHocVien.PageIndex = 0;
            TaiDanhSach();
            TaiGoiYTimKiem();
            pnlThongBao.Visible = false;
        }

        protected void btnTim_Click(object sender, EventArgs e)
        {
            TuKhoaHienTai = txtTimKiem.Text.Trim();
            gvHocVien.PageIndex = 0;
            TaiDanhSach();
            pnlThongBao.Visible = false;
        }

        protected void gvHocVien_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvHocVien.PageIndex = e.NewPageIndex;
            TaiDanhSach();
            pnlThongBao.Visible = false;
        }
    }
}
