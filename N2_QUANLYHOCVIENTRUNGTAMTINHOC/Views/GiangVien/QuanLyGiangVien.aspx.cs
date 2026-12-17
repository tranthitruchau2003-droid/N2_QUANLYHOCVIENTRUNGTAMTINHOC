using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.GiangVien
{
    public partial class QuanLyGiangVien : System.Web.UI.Page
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
            get { return ViewState["TuKhoaTimGV"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTimGV"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            txtEmail.Attributes.Add("readonly", "readonly");
            txtEmail.Attributes.Add("onfocus", "this.removeAttribute('readonly');");

            if (IsPostBack)
            {
                pnlTB.Visible = false;
            }
            else
            {
                TuKhoaHienTai = "";
                txtTim.Text = "";
                TaiGV();
                TaiGoiYTimKiem();
                SinhMaGVMoiHienThi();
                btnThem.Visible = true;
                btnSua.Visible = false;
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void SinhMaGVMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(magiangvien, 3, 10) AS INT)), 0) FROM GIANGVIEN WHERE magiangvien LIKE 'GV[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maGV = "GV" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM GIANGVIEN WHERE magiangvien=@ma", new[] { new SqlParameter("@ma", maGV) })) > 0)
            {
                maGV = "GV" + (++soLuong).ToString("D2");
            }
            txtMaGV.Text = maGV;
        }

        private string SinhMaGVTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(magiangvien, 3, 10) AS INT)), 0) FROM GIANGVIEN WITH (UPDLOCK, HOLDLOCK) WHERE magiangvien LIKE 'GV[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maGV = "GV" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM GIANGVIEN WHERE magiangvien=@ma", conn, tran))
            {
                cmdDup.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maGV;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maGV = "GV" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@ma"].Value = maGV;
                }
            }
            return maGV;
        }

        private void TaiGV()
        {
            string kw = TuKhoaHienTai;
            string kwParam = string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%";
            string sql = @"SELECT gv.*,
                                  (SELECT COUNT(*) FROM LOPHOC l WHERE l.magiangvien = gv.magiangvien AND ISNULL(l.dahuy, 0) = 0) AS SoLop,
                                  ISNULL(STUFF((
                                      SELECT '<br/>' + N'• <b>' + l.malop + N' - ' + l.tenlop + N'</b> (' + kh.tenkhoahoc
                                             + ISNULL(N', KG: ' + FORMAT(l.ngaykhaigiang, 'dd/MM/yyyy'), N'')
                                             + ISNULL((SELECT TOP 1 N', ' + lh.cahoc + N' ' + lh.thu + N' - P.' + lh.phonghoc FROM LICHHOC lh WHERE lh.malop = l.malop), N'')
                                             + N')'
                                      FROM LOPHOC l
                                      JOIN KHOAHOC kh ON l.makhoahoc = kh.makhoahoc
                                      WHERE l.magiangvien = gv.magiangvien AND ISNULL(l.dahuy, 0) = 0
                                      ORDER BY l.ngaykhaigiang DESC
                                      FOR XML PATH(''), TYPE
                                  ).value('.', 'NVARCHAR(MAX)'), 1, 5, N''), N'Chưa phụ trách lớp nào') AS ChiTietLop
                           FROM GIANGVIEN gv
                           WHERE (@kw = '' OR gv.magiangvien COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR gv.hoten COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR gv.dienthoai COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR ISNULL(gv.chuyenmon, N'') COLLATE Latin1_General_CI_AI LIKE @kw)
                           ORDER BY TRY_CAST(SUBSTRING(gv.magiangvien, 3, 10) AS INT) DESC, gv.magiangvien DESC";
            gvGV.DataSource = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kw", kwParam) });
            gvGV.DataBind();
        }


        private void TaiGoiYTimKiem()
        {
            DataTable dt = kncsdl.DocDuLieu(
                "SELECT TOP 50 magiangvien, hoten, dienthoai FROM GIANGVIEN ORDER BY TRY_CAST(SUBSTRING(magiangvien, 3, 10) AS INT) DESC, magiangvien DESC");
            StringBuilder sb = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string ma = Convert.ToString(r["magiangvien"])?.Trim() ?? "";
                string ten = Convert.ToString(r["hoten"])?.Trim() ?? "";
                string sdt = Convert.ToString(r["dienthoai"])?.Trim() ?? "";
                sb.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} ({3})</button>",
                    HttpUtility.HtmlAttributeEncode(ma),
                    HttpUtility.HtmlEncode(ma),
                    HttpUtility.HtmlEncode(ten),
                    HttpUtility.HtmlEncode(sdt));
            }
            litGoiYGV.Text = sb.ToString();
        }

        private void HienThongBao(string msg, bool laLoi = false)
        {
            pnlTB.Visible = true;
            pnlTB.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litTB.Text = HttpUtility.HtmlEncode(msg);
        }

        private bool KiemTraDuLieuCoBan(out string hoTen, out string sdt, out string email, out string chuyenMon, out string hocVi)
        {
            hoTen = txtHoTen.Text.Trim();
            sdt = txtSDT.Text.Trim();
            email = txtEmail.Text.Trim();
            chuyenMon = txtChuyenMon.Text.Trim();
            hocVi = txtHocVi.Text.Trim();

            if (string.IsNullOrWhiteSpace(hoTen) || hoTen.Length > 100)
            {
                HienThongBao("Vui lòng nhập Họ tên giảng viên hợp lệ (tối đa 100 ký tự)!", true);
                txtHoTen.Focus();
                return false;
            }
            if (hoTen.IndexOfAny(new[] { '<', '>' }) >= 0)
            {
                HienThongBao("Họ tên không được chứa ký tự đặc biệt (< hoặc >)!", true);
                txtHoTen.Focus();
                return false;
            }
            if (string.IsNullOrEmpty(sdt) || !Regex.IsMatch(sdt, @"^0\d{9}$"))
            {
                HienThongBao("Số điện thoại không hợp lệ (phải gồm 10 chữ số và bắt đầu bằng số 0)!", true);
                txtSDT.Focus();
                return false;
            }
            if (!string.IsNullOrEmpty(email) && (email.Length > 100 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")))
            {
                HienThongBao("Email không hợp lệ hoặc vượt quá 100 ký tự (ví dụ: giangvien@gmail.com)!", true);
                txtEmail.Focus();
                return false;
            }
            if (chuyenMon.Length > 100)
            {
                HienThongBao("Chuyên môn không được vượt quá 100 ký tự!", true);
                txtChuyenMon.Focus();
                return false;
            }
            if (hocVi.Length > 50)
            {
                HienThongBao("Học vị không được vượt quá 50 ký tự!", true);
                txtHocVi.Focus();
                return false;
            }

            return true;
        }

        private bool KiemTraTrungTrongGiaoDich(string sdt, string email, string boQuaMaGV, SqlConnection conn, SqlTransaction tran, out string loi)
        {
            loi = "";

            using (SqlCommand cmdSDT = new SqlCommand(
                "SELECT COUNT(*) FROM GIANGVIEN WITH (UPDLOCK, HOLDLOCK) WHERE LTRIM(RTRIM(dienthoai))=@dt AND (@ma = '' OR magiangvien <> @ma)",
                conn, tran))
            {
                cmdSDT.Parameters.AddWithValue("@dt", sdt);
                cmdSDT.Parameters.AddWithValue("@ma", boQuaMaGV ?? "");
                if (Convert.ToInt32(cmdSDT.ExecuteScalar()) > 0)
                {
                    loi = "Số điện thoại này đã thuộc về giảng viên khác!";
                    return true;
                }
            }

            if (!string.IsNullOrEmpty(email))
            {
                using (SqlCommand cmdEm = new SqlCommand(
                    "SELECT COUNT(*) FROM GIANGVIEN WITH (UPDLOCK, HOLDLOCK) WHERE LOWER(LTRIM(RTRIM(ISNULL(email,'')))) = LOWER(@em) AND (@ma = '' OR magiangvien <> @ma)",
                    conn, tran))
                {
                    cmdEm.Parameters.AddWithValue("@em", email);
                    cmdEm.Parameters.AddWithValue("@ma", boQuaMaGV ?? "");
                    if (Convert.ToInt32(cmdEm.ExecuteScalar()) > 0)
                    {
                        loi = "Email này đã thuộc về giảng viên khác!";
                        return true;
                    }
                }
            }

            return false;
        }

        private void LamMoiForm()
        {
            txtHoTen.Text = txtSDT.Text = txtEmail.Text = txtChuyenMon.Text = txtHocVi.Text = "";
            SinhMaGVMoiHienThi();
            btnThem.Visible = true;
            btnSua.Visible = false;
        }

        protected void btnThem_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền thêm giảng viên!", true);
                return;
            }

            string hoTen, sdt, email, chuyenMon, hocVi;
            if (!KiemTraDuLieuCoBan(out hoTen, out sdt, out email, out chuyenMon, out hocVi)) return;

            string maGVMoi = "";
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

                        maGVMoi = SinhMaGVTrongGiaoDich(conn, tran);

                        string sql = "INSERT INTO GIANGVIEN(magiangvien, hoten, dienthoai, email, chuyenmon, hocvi) VALUES(@ma, @ten, @dt, @em, @cm, @hv)";
                        using (SqlCommand cmdIns = new SqlCommand(sql, conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maGVMoi);
                            cmdIns.Parameters.AddWithValue("@ten", hoTen);
                            cmdIns.Parameters.AddWithValue("@dt", sdt);
                            cmdIns.Parameters.AddWithValue("@em", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                            cmdIns.Parameters.AddWithValue("@cm", chuyenMon);
                            cmdIns.Parameters.AddWithValue("@hv", hocVi);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi thêm giảng viên", ex.GetType().Name);
                        HienThongBao("Không thể thêm giảng viên lúc này. Vui lòng thử lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Thêm giảng viên", $"Mã GV: {maGVMoi} - {hoTen}");
            HienThongBao($"Thêm giảng viên {maGVMoi} thành công!");
            gvGV.PageIndex = 0;
            TaiGV();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnSua_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền cập nhật giảng viên!", true);
                return;
            }

            string maGV = txtMaGV.Text.Trim();
            if (string.IsNullOrEmpty(maGV))
            {
                HienThongBao("Vui lòng chọn giảng viên cần sửa!", true);
                return;
            }

            string hoTen, sdt, email, chuyenMon, hocVi;
            if (!KiemTraDuLieuCoBan(out hoTen, out sdt, out email, out chuyenMon, out hocVi)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdCheck = new SqlCommand("SELECT COUNT(*) FROM GIANGVIEN WITH (UPDLOCK, HOLDLOCK) WHERE magiangvien=@ma", conn, tran))
                        {
                            cmdCheck.Parameters.AddWithValue("@ma", maGV);
                            if (Convert.ToInt32(cmdCheck.ExecuteScalar()) == 0)
                            {
                                tran.Rollback();
                                HienThongBao("Giảng viên này chưa có trong danh sách. Hãy bấm Thêm!", true);
                                return;
                            }
                        }

                        string loiTrung;
                        if (KiemTraTrungTrongGiaoDich(sdt, email, maGV, conn, tran, out loiTrung))
                        {
                            tran.Rollback();
                            HienThongBao(loiTrung, true);
                            return;
                        }

                        string sql = "UPDATE GIANGVIEN SET hoten=@ten, dienthoai=@dt, email=@em, chuyenmon=@cm, hocvi=@hv WHERE magiangvien=@ma";
                        using (SqlCommand cmdUpd = new SqlCommand(sql, conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@ma", maGV);
                            cmdUpd.Parameters.AddWithValue("@ten", hoTen);
                            cmdUpd.Parameters.AddWithValue("@dt", sdt);
                            cmdUpd.Parameters.AddWithValue("@em", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                            cmdUpd.Parameters.AddWithValue("@cm", chuyenMon);
                            cmdUpd.Parameters.AddWithValue("@hv", hocVi);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sửa giảng viên", $"{maGV}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật giảng viên lúc này. Vui lòng thử lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Sửa giảng viên", $"Mã GV: {maGV} - {hoTen}");
            HienThongBao("Cập nhật giảng viên thành công!");
            TaiGV();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnLamMoi_Click(object sender, EventArgs e)
        {
            LamMoiForm();
            TuKhoaHienTai = "";
            txtTim.Text = "";
            gvGV.PageIndex = 0;
            TaiGV();
            TaiGoiYTimKiem();
            pnlTB.Visible = false;
        }

        protected void gvGV_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Chon")
            {
                if (!LaQuanTriHoacNV) return;

                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM GIANGVIEN WHERE magiangvien=@ma", new[] { new SqlParameter("@ma", e.CommandArgument.ToString()) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    txtMaGV.Text = Convert.ToString(r["magiangvien"]) ?? "";
                    txtHoTen.Text = Convert.ToString(r["hoten"]) ?? "";
                    txtSDT.Text = Convert.ToString(r["dienthoai"]) ?? "";
                    txtEmail.Text = r["email"] != DBNull.Value ? Convert.ToString(r["email"]) : "";
                    txtChuyenMon.Text = Convert.ToString(r["chuyenmon"]) ?? "";
                    txtHocVi.Text = Convert.ToString(r["hocvi"]) ?? "";
                    btnThem.Visible = false;
                    btnSua.Visible = true;
                    pnlTB.Visible = false;
                }
            }
        }

        protected void btnXoaChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền xóa giảng viên!", true);
                return;
            }

            string ma = (hfMaGVXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdLop = new SqlCommand("SELECT COUNT(*) FROM LOPHOC WITH (UPDLOCK, HOLDLOCK) WHERE magiangvien=@ma", conn, tran))
                        {
                            cmdLop.Parameters.AddWithValue("@ma", ma);
                            if (Convert.ToInt32(cmdLop.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Không thể xóa giảng viên này vì đang phụ trách lớp học!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM GIANGVIEN WHERE magiangvien=@ma", conn, tran))
                        {
                            cmdDel.Parameters.AddWithValue("@ma", ma);
                            int kq = cmdDel.ExecuteNonQuery();
                            if (kq == 0)
                            {
                                tran.Rollback();
                                HienThongBao("Giảng viên không tồn tại hoặc đã bị xóa trước đó!", true);
                                return;
                            }
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi xóa giảng viên", $"{ma}: {ex.GetType().Name}");
                        HienThongBao("Không thể xóa giảng viên này do đang ràng buộc dữ liệu!", true);
                        return;
                    }
                }
            }

            hfMaGVXoa.Value = "";
            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xóa giảng viên", $"Mã GV: {ma}");
            HienThongBao("Đã xóa giảng viên thành công!");

            if (gvGV.Rows.Count == 1 && gvGV.PageIndex > 0)
                gvGV.PageIndex--;
            TaiGV();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnTim_Click(object sender, EventArgs e)
        {
            TuKhoaHienTai = txtTim.Text.Trim();
            gvGV.PageIndex = 0;
            TaiGV();
            pnlTB.Visible = false;
        }

        protected void gvGV_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvGV.PageIndex = e.NewPageIndex;
            TaiGV();
            pnlTB.Visible = false;
        }
    }
}
