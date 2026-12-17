using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.KhoaHoc
{
    public partial class QuanLyKhoaHoc : System.Web.UI.Page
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
            get { return ViewState["TuKhoaTim"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTim"] = value; }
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
                pnlTB.Visible = false;
            }
            else
            {
                TuKhoaHienTai = "";
                txtTim.Text = "";
                TaiDuLieu();
                TaiGoiYTimKiem();
                SinhMaKHMoiHienThi();
                btnThem.Visible = true;
                btnSua.Visible = false;
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private bool ChuanHoaThoiGianHoc(out string thoiGianChuan)
        {
            thoiGianChuan = "";
            string rawThoiGian = txtThoiGian.Text.Replace(",", ".").Trim();
            string donVi = ddlDonViThoiGian.SelectedValue;

            if (donVi == "buoi")
            {
                int soBuoi;
                if (!int.TryParse(rawThoiGian, NumberStyles.Integer, CultureInfo.InvariantCulture, out soBuoi) || soBuoi <= 0 || soBuoi > 720)
                {
                    HienThongBao("Số buổi học không hợp lệ! Vui lòng nhập số nguyên từ 1 đến 720 (VD: 24).", true);
                    txtThoiGian.Focus();
                    return false;
                }
                decimal soThang = Math.Round(soBuoi / 12m, 1, MidpointRounding.AwayFromZero);
                if (soThang < 0.5m) soThang = 0.5m;
                thoiGianChuan = soThang.ToString("0.#", CultureInfo.InvariantCulture) + " tháng";
                return true;
            }
            else
            {
                decimal soThang;
                if (!decimal.TryParse(rawThoiGian, NumberStyles.Number, CultureInfo.InvariantCulture, out soThang) || soThang < 0.5m || soThang > 60m)
                {
                    HienThongBao("Thời gian học không hợp lệ! Vui lòng nhập số tháng từ 0.5 đến 60 (VD: 3 hoặc 2.5).", true);
                    txtThoiGian.Focus();
                    return false;
                }
                thoiGianChuan = soThang.ToString("0.#", CultureInfo.InvariantCulture) + " tháng";
                return true;
            }
        }

        private void SinhMaKHMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(makhoahoc, 3, 10) AS INT)), 0) FROM KHOAHOC WHERE makhoahoc LIKE 'KH[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maKH = "KH" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM KHOAHOC WHERE makhoahoc=@ma", new[] { new SqlParameter("@ma", maKH) })) > 0)
            {
                maKH = "KH" + (++soLuong).ToString("D2");
            }
            txtMaKH.Text = maKH;
        }

        private string SinhMaKHTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(makhoahoc, 3, 10) AS INT)), 0) FROM KHOAHOC WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc LIKE 'KH[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maKH = "KH" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM KHOAHOC WHERE makhoahoc=@ma", conn, tran))
            {
                cmdDup.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maKH;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maKH = "KH" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@ma"].Value = maKH;
                }
            }
            return maKH;
        }

        private void TaiDuLieu()
        {
            string kw = TuKhoaHienTai;
            string kwParam = string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%";
            string sql = @"SELECT * FROM KHOAHOC 
                           WHERE (@kw = '' 
                               OR tenkhoahoc COLLATE Vietnamese_CI_AI LIKE @kw COLLATE Vietnamese_CI_AI 
                               OR makhoahoc COLLATE Vietnamese_CI_AI LIKE @kw COLLATE Vietnamese_CI_AI) 
                           ORDER BY TRY_CAST(SUBSTRING(makhoahoc, 3, 10) AS INT) DESC, makhoahoc DESC";
            gvKhoaHoc.DataSource = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kw", kwParam) });
            gvKhoaHoc.DataBind();
        }

        private void TaiGoiYTimKiem()
        {
            DataTable dt = kncsdl.DocDuLieu(
                "SELECT TOP 50 makhoahoc, tenkhoahoc FROM KHOAHOC ORDER BY TRY_CAST(SUBSTRING(makhoahoc, 3, 10) AS INT) DESC, makhoahoc DESC");
            StringBuilder sbTim = new StringBuilder();
            StringBuilder sbTen = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string ma = Convert.ToString(r["makhoahoc"])?.Trim() ?? "";
                string ten = Convert.ToString(r["tenkhoahoc"])?.Trim() ?? "";
                sbTim.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2}</button>",
                    HttpUtility.HtmlAttributeEncode(ma),
                    HttpUtility.HtmlEncode(ma),
                    HttpUtility.HtmlEncode(ten));
                sbTen.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\">{1}</button>",
                    HttpUtility.HtmlAttributeEncode(ten),
                    HttpUtility.HtmlEncode(ten));
            }
            litGoiYKH.Text = sbTim.ToString();
            litGoiYTenKH.Text = sbTen.ToString();
        }

        private void HienThongBao(string msg, bool laLoi = false)
        {
            pnlTB.Visible = true;
            pnlTB.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litTB.Text = HttpUtility.HtmlEncode(msg);
        }

        private bool KiemTraDuLieu(out decimal hocPhiVal, out string thoiGianHoc, out string trangThaiHopLe)
        {
            hocPhiVal = 0;
            thoiGianHoc = "";
            trangThaiHopLe = ddlTrangThai.SelectedValue == "Tạm ngưng" ? "Tạm ngưng" : "Đang mở";

            string tenKH = txtTenKH.Text.Trim();
            if (string.IsNullOrWhiteSpace(tenKH) || tenKH.Length > 150)
            {
                HienThongBao("Vui lòng nhập Tên khóa học hợp lệ (tối đa 150 ký tự)!", true);
                txtTenKH.Focus();
                return false;
            }

            string hocPhiStr = txtHocPhi.Text.Replace(",", "").Replace(".", "").Replace(" ", "").Trim();
            if (string.IsNullOrEmpty(hocPhiStr) || !decimal.TryParse(hocPhiStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out hocPhiVal) || hocPhiVal <= 0 || hocPhiVal > 1000000000m)
            {
                HienThongBao("Học phí không hợp lệ! Vui lòng nhập số tiền từ 1 đ đến 1.000.000.000 đ (VD: 1500000).", true);
                txtHocPhi.Focus();
                return false;
            }

            if (txtMoTa.Text.Trim().Length > 2000)
            {
                HienThongBao("Mô tả khóa học không được vượt quá 2000 ký tự!", true);
                txtMoTa.Focus();
                return false;
            }

            if (!ChuanHoaThoiGianHoc(out thoiGianHoc))
                return false;

            return true;
        }

        private void LamMoiForm()
        {
            txtTenKH.Text = txtHocPhi.Text = txtThoiGian.Text = txtMoTa.Text = "";
            ddlDonViThoiGian.SelectedValue = "thang";
            ddlTrangThai.SelectedIndex = 0;
            SinhMaKHMoiHienThi();
            btnThem.Visible = true;
            btnSua.Visible = false;
        }

        protected void btnThem_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            decimal hocPhiVal;
            string thoiGianHoc, trangThai;
            if (!KiemTraDuLieu(out hocPhiVal, out thoiGianHoc, out trangThai)) return;

            string tenKH = txtTenKH.Text.Trim();
            string moTa = txtMoTa.Text.Trim();
            string maKHMoi = "";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdTrung = new SqlCommand(
                            "SELECT COUNT(*) FROM KHOAHOC WITH (UPDLOCK, HOLDLOCK) WHERE LOWER(LTRIM(RTRIM(tenkhoahoc))) = LOWER(@ten)",
                            conn, tran))
                        {
                            cmdTrung.Parameters.AddWithValue("@ten", tenKH);
                            if (Convert.ToInt32(cmdTrung.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Tên khóa học này đã tồn tại, vui lòng nhập tên khác!", true);
                                txtTenKH.Focus();
                                return;
                            }
                        }

                        maKHMoi = SinhMaKHTrongGiaoDich(conn, tran);

                        using (SqlCommand cmdIns = new SqlCommand(
                            "INSERT INTO KHOAHOC(makhoahoc, tenkhoahoc, hocphi, thoigianhoc, mota, trangthaikhoahoc) VALUES(@ma, @ten, @hp, @tg, @mt, @tt)",
                            conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maKHMoi);
                            cmdIns.Parameters.AddWithValue("@ten", tenKH);
                            cmdIns.Parameters.AddWithValue("@hp", hocPhiVal);
                            cmdIns.Parameters.AddWithValue("@tg", thoiGianHoc);
                            cmdIns.Parameters.AddWithValue("@mt", moTa);
                            cmdIns.Parameters.AddWithValue("@tt", trangThai);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi thêm khóa học", ex.GetType().Name);
                        HienThongBao("Không thể thêm khóa học lúc này. Vui lòng thử lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Thêm khóa học", $"Mã KH: {maKHMoi} - {tenKH} ({hocPhiVal:N0}đ - {thoiGianHoc})");
            HienThongBao($"Đã thêm khóa học {maKHMoi} thành công (Thời lượng: {thoiGianHoc})!");
            gvKhoaHoc.PageIndex = 0;
            TaiDuLieu();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnSua_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maKH = txtMaKH.Text.Trim();
            if (string.IsNullOrEmpty(maKH))
            {
                HienThongBao("Vui lòng chọn khóa học cần sửa!", true);
                return;
            }

            decimal hocPhiVal;
            string thoiGianHoc, trangThai;
            if (!KiemTraDuLieu(out hocPhiVal, out thoiGianHoc, out trangThai)) return;

            string tenKH = txtTenKH.Text.Trim();
            string moTa = txtMoTa.Text.Trim();

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        decimal hocPhiCu;
                        using (SqlCommand cmdCu = new SqlCommand(
                            "SELECT hocphi FROM KHOAHOC WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc=@ma",
                            conn, tran))
                        {
                            cmdCu.Parameters.AddWithValue("@ma", maKH);
                            object hpObj = cmdCu.ExecuteScalar();
                            if (hpObj == null || hpObj == DBNull.Value)
                            {
                                tran.Rollback();
                                HienThongBao("Khóa học này chưa có trong danh sách. Hãy bấm Thêm!", true);
                                return;
                            }
                            hocPhiCu = Convert.ToDecimal(hpObj);
                        }

                        using (SqlCommand cmdTrung = new SqlCommand(
                            "SELECT COUNT(*) FROM KHOAHOC WHERE LOWER(LTRIM(RTRIM(tenkhoahoc))) = LOWER(@ten) AND makhoahoc <> @ma",
                            conn, tran))
                        {
                            cmdTrung.Parameters.AddWithValue("@ten", tenKH);
                            cmdTrung.Parameters.AddWithValue("@ma", maKH);
                            if (Convert.ToInt32(cmdTrung.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Tên khóa học này đã tồn tại, vui lòng nhập tên khác!", true);
                                txtTenKH.Focus();
                                return;
                            }
                        }

                        // Bảo vệ công nợ: không cho đổi học phí nếu khóa học đã có học viên đăng ký hợp lệ
                        if (hocPhiVal != hocPhiCu)
                        {
                            using (SqlCommand cmdDK = new SqlCommand(
                                "SELECT COUNT(*) FROM DANGKY WHERE makhoahoc=@ma AND ISNULL(trangthailop, N'') NOT LIKE N'%Hủy lớp%'",
                                conn, tran))
                            {
                                cmdDK.Parameters.AddWithValue("@ma", maKH);
                                if (Convert.ToInt32(cmdDK.ExecuteScalar()) > 0)
                                {
                                    tran.Rollback();
                                    HienThongBao($"Không thể đổi học phí (hiện tại: {hocPhiCu:N0} đ) vì khóa học này đã có học viên đăng ký!", true);
                                    txtHocPhi.Text = hocPhiCu.ToString("#,##0", CultureInfo.InvariantCulture);
                                    return;
                                }
                            }
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            "UPDATE KHOAHOC SET tenkhoahoc=@ten, hocphi=@hp, thoigianhoc=@tg, mota=@mt, trangthaikhoahoc=@tt WHERE makhoahoc=@ma",
                            conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@ma", maKH);
                            cmdUpd.Parameters.AddWithValue("@ten", tenKH);
                            cmdUpd.Parameters.AddWithValue("@hp", hocPhiVal);
                            cmdUpd.Parameters.AddWithValue("@tg", thoiGianHoc);
                            cmdUpd.Parameters.AddWithValue("@mt", moTa);
                            cmdUpd.Parameters.AddWithValue("@tt", trangThai);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sửa khóa học", $"{maKH}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật khóa học lúc này. Vui lòng thử lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Sửa khóa học", $"Mã KH: {maKH} - {tenKH} ({hocPhiVal:N0}đ - {thoiGianHoc})");
            HienThongBao($"Cập nhật khóa học thành công (Thời lượng: {thoiGianHoc})!");
            TaiDuLieu();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnLamMoi_Click(object sender, EventArgs e)
        {
            LamMoiForm();
            TuKhoaHienTai = "";
            txtTim.Text = "";
            gvKhoaHoc.PageIndex = 0;
            TaiDuLieu();
            TaiGoiYTimKiem();
            pnlTB.Visible = false;
        }

        protected void gvKhoaHoc_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Chon")
            {
                if (!LaQuanTriHoacNV) return;

                string ma = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM KHOAHOC WHERE makhoahoc=@ma", new[] { new SqlParameter("@ma", ma) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    txtMaKH.Text = r["makhoahoc"].ToString();
                    txtTenKH.Text = r["tenkhoahoc"].ToString();
                    txtHocPhi.Text = r["hocphi"] != DBNull.Value
                        ? Convert.ToDecimal(r["hocphi"]).ToString("#,##0", CultureInfo.InvariantCulture)
                        : "0";

                    string tgDb = Convert.ToString(r["thoigianhoc"]) ?? "";
                    var m = Regex.Match(tgDb, @"\d+(?:[\.,]\d+)?");
                    txtThoiGian.Text = m.Success ? m.Value.Replace(",", ".") : "";
                    ddlDonViThoiGian.SelectedValue = tgDb.IndexOf("buổi", StringComparison.OrdinalIgnoreCase) >= 0 ? "buoi" : "thang";

                    txtMoTa.Text = Convert.ToString(r["mota"]) ?? "";
                    string tt = Convert.ToString(r["trangthaikhoahoc"]) ?? "Đang mở";
                    if (ddlTrangThai.Items.FindByValue(tt) != null)
                        ddlTrangThai.SelectedValue = tt;

                    btnThem.Visible = false;
                    btnSua.Visible = true;
                    pnlTB.Visible = false;
                }
            }
        }

        protected void btnXoaChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string ma = (hfMaKHXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdRef = new SqlCommand(
                            @"SELECT (SELECT COUNT(*) FROM LOPHOC WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc=@ma)
                                   + (SELECT COUNT(*) FROM DANGKY WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc=@ma)
                                   + (SELECT COUNT(*) FROM KYTHI WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc=@ma)", conn, tran))
                        {
                            cmdRef.Parameters.AddWithValue("@ma", ma);
                            if (Convert.ToInt32(cmdRef.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Không thể xóa khóa học đã có Lớp học, Học viên đăng ký hoặc Kỳ thi!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM KHOAHOC WHERE makhoahoc=@ma", conn, tran))
                        {
                            cmdDel.Parameters.AddWithValue("@ma", ma);
                            int kq = cmdDel.ExecuteNonQuery();
                            if (kq == 0)
                            {
                                tran.Rollback();
                                HienThongBao("Khóa học không tồn tại hoặc đã bị xóa trước đó!", true);
                                return;
                            }
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi xóa khóa học", $"{ma}: {ex.GetType().Name}");
                        HienThongBao("Không thể xóa khóa học này do đang ràng buộc dữ liệu!", true);
                        return;
                    }
                }
            }

            hfMaKHXoa.Value = "";
            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xóa khóa học", $"Mã KH: {ma}");
            HienThongBao("Xóa khóa học thành công!");

            if (gvKhoaHoc.Rows.Count == 1 && gvKhoaHoc.PageIndex > 0)
            {
                gvKhoaHoc.PageIndex--;
            }
            TaiDuLieu();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnTim_Click(object sender, EventArgs e)
        {
            TuKhoaHienTai = txtTim.Text.Trim();
            gvKhoaHoc.PageIndex = 0;
            TaiDuLieu();
            pnlTB.Visible = false;
        }

        protected void gvKhoaHoc_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvKhoaHoc.PageIndex = e.NewPageIndex;
            TaiDuLieu();
            pnlTB.Visible = false;
        }
    }
}
