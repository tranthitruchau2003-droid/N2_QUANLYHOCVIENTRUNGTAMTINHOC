using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.ChungChi
{
    public partial class QuanLyChungChi : System.Web.UI.Page
    {
        private string QuyenHienTai => MasterPage.ChuanHoaQuyen(Session["Quyen"]);
        private bool LaHocVien => QuyenHienTai == "HocVien";
        private bool LaQuanTriHoacNV => QuyenHienTai == "Admin" || QuyenHienTai == "NhanVien";

        private string TuKhoaHienTai
        {
            get { return ViewState["TuKhoaTimCC"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTimCC"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV && !LaHocVien)
            {
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (LaHocVien)
            {
                divFormCapCC.Visible = false;
                pnlTimKiemCC.Visible = false;
                divDanhSachCC.Attributes["class"] = "col-12";
                litTieuDeCC.Text = "Chứng chỉ cá nhân của tôi";
            }

            if (IsPostBack)
            {
                pnlTB.Visible = false;
            }
            else
            {
                TuKhoaHienTai = "";
                txtTimCC.Text = "";
                txtNgayCap.Text = DateTime.Now.ToString("yyyy-MM-dd");
                if (LaQuanTriHoacNV)
                {
                    TaiBoLocForm();
                    TaiHocVienDat();
                    SinhMaVaSoHieuMoiHienThi();
                    CapNhatXepLoaiTuDong();
                    TaiGoiYTimKiem();
                    btnCapCC.Visible = true;
                    btnCapNhatCC.Visible = false;
                }
                TaiDanhSach();
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private static string ChuanHoaXepLoai(string raw)
        {
            if (raw == "Xuất sắc" || raw == "Giỏi" || raw == "Khá" || raw == "Trung bình")
                return raw;
            return "Trung bình";
        }

        private void TaiBoLocForm()
        {
            ddlLocKhoaHoc.DataSource = kncsdl.DocDuLieu("SELECT makhoahoc, tenkhoahoc FROM KHOAHOC ORDER BY tenkhoahoc");
            ddlLocKhoaHoc.DataTextField = "tenkhoahoc";
            ddlLocKhoaHoc.DataValueField = "makhoahoc";
            ddlLocKhoaHoc.DataBind();
            ddlLocKhoaHoc.Items.Insert(0, new ListItem("-- Tất cả khóa --", ""));

            ddlLocNam.DataSource = kncsdl.DocDuLieu(
                "SELECT DISTINCT RIGHT(LTRIM(RTRIM(nienkhoa)), 4) AS Nam FROM KYTHI WHERE TRY_CAST(RIGHT(LTRIM(RTRIM(nienkhoa)), 4) AS INT) IS NOT NULL ORDER BY Nam DESC");
            ddlLocNam.DataTextField = "Nam";
            ddlLocNam.DataValueField = "Nam";
            ddlLocNam.DataBind();
            ddlLocNam.Items.Insert(0, new ListItem("-- Tất cả --", ""));
        }

        private void SinhMaVaSoHieuMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(machungchi, 3, 10) AS INT)), 0) FROM CHUNGCHI WHERE machungchi LIKE 'CC[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maCC = "CC" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM CHUNGCHI WHERE machungchi=@ma", new[] { new SqlParameter("@ma", maCC) })) > 0)
            {
                maCC = "CC" + (++soLuong).ToString("D2");
            }
            txtMaCC.Text = maCC;

            int nam = DateTime.Now.Year;
            int sttSH = soLuong;
            string soHieu = $"TTTH-{nam}-{sttSH:D4}";
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM CHUNGCHI WHERE sohieuchungchi=@sh", new[] { new SqlParameter("@sh", soHieu) })) > 0)
            {
                soHieu = $"TTTH-{nam}-{++sttSH:D4}";
            }
            txtSoHieu.Text = soHieu;
        }

        private void SinhMaVaSoHieuTrongGiaoDich(SqlConnection conn, SqlTransaction tran, out string maCC, out string soHieu)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(machungchi, 3, 10) AS INT)), 0) FROM CHUNGCHI WITH (UPDLOCK, HOLDLOCK) WHERE machungchi LIKE 'CC[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            maCC = "CC" + soLuong.ToString("D2");
            using (SqlCommand cmdDupCC = new SqlCommand("SELECT COUNT(*) FROM CHUNGCHI WHERE machungchi=@ma", conn, tran))
            {
                cmdDupCC.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maCC;
                while (Convert.ToInt32(cmdDupCC.ExecuteScalar()) > 0)
                {
                    maCC = "CC" + (++soLuong).ToString("D2");
                    cmdDupCC.Parameters["@ma"].Value = maCC;
                }
            }

            int nam = DateTime.Now.Year;
            int sttSH = soLuong;
            soHieu = $"TTTH-{nam}-{sttSH:D4}";
            using (SqlCommand cmdDupSH = new SqlCommand("SELECT COUNT(*) FROM CHUNGCHI WHERE sohieuchungchi=@sh", conn, tran))
            {
                cmdDupSH.Parameters.Add("@sh", SqlDbType.VarChar, 50).Value = soHieu;
                while (Convert.ToInt32(cmdDupSH.ExecuteScalar()) > 0)
                {
                    soHieu = $"TTTH-{nam}-{++sttSH:D4}";
                    cmdDupSH.Parameters["@sh"].Value = soHieu;
                }
            }
        }

        private bool KiemTraDuDieuKienCapChungChi(string maTG, SqlConnection conn, SqlTransaction tran)
        {
            string sql = @"SELECT COUNT(*)
                           FROM THAM_GIA tg
                           JOIN KYTHI kt ON tg.makythi = kt.makythi
                           JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                           WHERE tg.matg = @tg
                             AND tg.ketqua = N'Đạt'
                             AND EXISTS (
                                 SELECT 1 FROM DANGKY dk
                                 WHERE dk.mahocvien = tg.mahocvien AND dk.makhoahoc = kt.makhoahoc
                                   AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                   AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền')
                                   AND ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt WHERE pt.madangky = dk.madangky AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) >= kh.hocphi
                             )";
            using (SqlCommand cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@tg", maTG);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private void CapNhatXepLoaiTuDong()
        {
            if (string.IsNullOrEmpty(ddlThamGia.SelectedValue)) return;
            object val = kncsdl.LayGiaTriDon("SELECT diem FROM THAM_GIA WHERE matg=@tg", new[] { new SqlParameter("@tg", ddlThamGia.SelectedValue) });
            if (val != null && val != DBNull.Value)
            {
                decimal diem = Convert.ToDecimal(val);
                string xl = diem >= 9.0m ? "Xuất sắc"
                          : diem >= 8.0m ? "Giỏi"
                          : diem >= 6.5m ? "Khá"
                          : "Trung bình";
                if (ddlXepLoai.Items.FindByValue(xl) != null)
                    ddlXepLoai.SelectedValue = xl;
            }
        }

        protected void ddlLocForm_SelectedIndexChanged(object sender, EventArgs e)
        {
            TaiHocVienDat();
            CapNhatXepLoaiTuDong();
        }

        protected void ddlThamGia_SelectedIndexChanged(object sender, EventArgs e)
        {
            CapNhatXepLoaiTuDong();
        }

        private void TaiHocVienDat(string giuMaTG = "")
        {
            string maKH = ddlLocKhoaHoc.SelectedValue;
            string nam = ddlLocNam.SelectedValue;

            // Chỉ liệt kê học viên Đạt, đóng đủ học phí và CHƯA được cấp chứng chỉ (trừ bản ghi đang sửa @giuMaTG)
            string sql = @"SELECT tg.matg, 
                                  hv.hoten + N' - ' + kh.tenkhoahoc + N' (' + kt.nienkhoa + N' - Điểm: ' + CAST(tg.diem AS NVARCHAR(10)) + N')' AS HienThi
                           FROM THAM_GIA tg
                           JOIN HOCVIEN hv ON tg.mahocvien = hv.mahocvien
                           JOIN KYTHI kt ON tg.makythi = kt.makythi
                           JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                           WHERE ((tg.ketqua = N'Đạt'
                                   AND NOT EXISTS (SELECT 1 FROM CHUNGCHI cc WHERE cc.matg = tg.matg)
                                   AND EXISTS (
                                       SELECT 1 FROM DANGKY dk
                                       WHERE dk.mahocvien = tg.mahocvien AND dk.makhoahoc = kt.makhoahoc
                                         AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                         AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền')
                                         AND ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt WHERE pt.madangky = dk.madangky AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) >= kh.hocphi
                                   ))
                                  OR tg.matg = @giuMaTG)
                             AND (@maKH = '' OR kt.makhoahoc = @maKH)
                             AND (@nam = '' OR kt.nienkhoa LIKE @namLike)
                           ORDER BY hv.hoten";
            SqlParameter[] p = {
                new SqlParameter("@giuMaTG", giuMaTG ?? ""),
                new SqlParameter("@maKH", maKH ?? ""),
                new SqlParameter("@nam", nam ?? ""),
                new SqlParameter("@namLike", string.IsNullOrEmpty(nam) ? "" : "%" + ThoatKyTuLike(nam) + "%")
            };
            ddlThamGia.DataSource = kncsdl.DocDuLieu(sql, p);
            ddlThamGia.DataTextField = "HienThi";
            ddlThamGia.DataValueField = "matg";
            ddlThamGia.DataBind();
        }

        private void TaiDanhSach()
        {
            string tuKhoa = TuKhoaHienTai;
            string kwParam = string.IsNullOrEmpty(tuKhoa) ? "" : "%" + ThoatKyTuLike(tuKhoa) + "%";
            string xepLoai = ddlLocXepLoai.SelectedValue;
            string user = Session["TenDangNhap"]?.ToString() ?? "";

            string sql = @"SELECT cc.*, hv.hoten, tg.diem, kh.tenkhoahoc, kt.nienkhoa
                           FROM CHUNGCHI cc
                           JOIN THAM_GIA tg ON cc.matg = tg.matg
                           JOIN HOCVIEN hv ON tg.mahocvien = hv.mahocvien
                           JOIN KYTHI kt ON tg.makythi = kt.makythi
                           JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                           WHERE (@kw = '' OR cc.sohieuchungchi COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR kh.tenkhoahoc COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR cc.machungchi COLLATE Latin1_General_CI_AI LIKE @kw)
                             AND (@xl = '' OR cc.xeploai = @xl)
                             AND (@isHV = 0 OR tg.mahocvien = @user)
                           ORDER BY cc.ngaycap DESC, TRY_CAST(SUBSTRING(cc.machungchi, 3, 10) AS INT) DESC, cc.machungchi DESC";
            SqlParameter[] p = {
                new SqlParameter("@kw", kwParam),
                new SqlParameter("@xl", xepLoai ?? ""),
                new SqlParameter("@isHV", LaHocVien ? 1 : 0),
                new SqlParameter("@user", user)
            };
            gvChungChi.DataSource = kncsdl.DocDuLieu(sql, p);
            gvChungChi.DataBind();
        }

        private void TaiGoiYTimKiem()
        {
            string sql = @"SELECT TOP 50 cc.sohieuchungchi, hv.hoten, kh.tenkhoahoc
                           FROM CHUNGCHI cc
                           JOIN THAM_GIA tg ON cc.matg = tg.matg
                           JOIN HOCVIEN hv ON tg.mahocvien = hv.mahocvien
                           JOIN KYTHI kt ON tg.makythi = kt.makythi
                           JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                           ORDER BY cc.ngaycap DESC, TRY_CAST(SUBSTRING(cc.machungchi, 3, 10) AS INT) DESC";
            DataTable dt = kncsdl.DocDuLieu(sql);
            StringBuilder sb = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string sh = Convert.ToString(r["sohieuchungchi"])?.Trim() ?? "";
                string ten = Convert.ToString(r["hoten"])?.Trim() ?? "";
                string kh = Convert.ToString(r["tenkhoahoc"])?.Trim() ?? "";
                sb.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} ({3})</button>",
                    HttpUtility.HtmlAttributeEncode(sh),
                    HttpUtility.HtmlEncode(sh),
                    HttpUtility.HtmlEncode(ten),
                    HttpUtility.HtmlEncode(kh));
            }
            litGoiYCC.Text = sb.ToString();
        }

        private void HienThongBao(string msg, bool laLoi = false)
        {
            pnlTB.Visible = true;
            pnlTB.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litTB.Text = HttpUtility.HtmlEncode(msg);
        }

        private void LamMoiForm()
        {
            txtNgayCap.Text = DateTime.Now.ToString("yyyy-MM-dd");
            ddlLocKhoaHoc.SelectedIndex = 0;
            ddlLocNam.SelectedIndex = 0;
            TaiHocVienDat();
            if (ddlThamGia.Items.Count > 0) ddlThamGia.SelectedIndex = 0;
            SinhMaVaSoHieuMoiHienThi();
            CapNhatXepLoaiTuDong();
            btnCapCC.Visible = true;
            btnCapNhatCC.Visible = false;
        }

        protected void btnCapCC_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền cấp chứng chỉ!", true);
                return;
            }

            string maTG = ddlThamGia.SelectedValue;
            if (string.IsNullOrEmpty(maTG))
            {
                HienThongBao("Vui lòng chọn Học viên đủ điều kiện!", true);
                return;
            }

            DateTime ngayCap = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(txtNgayCap.Text) && !DateTime.TryParse(txtNgayCap.Text, out ngayCap))
            {
                HienThongBao("Ngày cấp chứng chỉ không hợp lệ!", true);
                return;
            }
            ngayCap = ngayCap.Date;

            string xepLoai = ChuanHoaXepLoai(ddlXepLoai.SelectedValue);
            string maCCMoi = "";
            string soHieuMoi = "";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdCheckTG = new SqlCommand(
                            "SELECT COUNT(*) FROM CHUNGCHI WITH (UPDLOCK, HOLDLOCK) WHERE matg=@tg", conn, tran))
                        {
                            cmdCheckTG.Parameters.AddWithValue("@tg", maTG);
                            if (Convert.ToInt32(cmdCheckTG.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Học viên ở kỳ thi này đã được cấp chứng chỉ rồi!", true);
                                return;
                            }
                        }

                        if (!KiemTraDuDieuKienCapChungChi(maTG, conn, tran))
                        {
                            tran.Rollback();
                            HienThongBao("Học viên chưa đạt yêu cầu (chưa Đạt kỳ thi hoặc còn nợ học phí/đã hủy lớp) nên không thể cấp chứng chỉ!", true);
                            return;
                        }

                        SinhMaVaSoHieuTrongGiaoDich(conn, tran, out maCCMoi, out soHieuMoi);

                        using (SqlCommand cmdIns = new SqlCommand(
                            "INSERT INTO CHUNGCHI(machungchi, ngaycap, sohieuchungchi, xeploai, matg) VALUES(@ma, @nc, @sh, @xl, @tg)",
                            conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maCCMoi);
                            cmdIns.Parameters.AddWithValue("@nc", ngayCap);
                            cmdIns.Parameters.AddWithValue("@sh", soHieuMoi);
                            cmdIns.Parameters.AddWithValue("@xl", xepLoai);
                            cmdIns.Parameters.AddWithValue("@tg", maTG);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi cấp chứng chỉ", $"{maTG}: {ex.GetType().Name}");
                        HienThongBao("Không thể cấp chứng chỉ lúc này. Vui lòng kiểm tra lại dữ liệu!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Cấp chứng chỉ", $"Mã CC: {maCCMoi} - Số hiệu: {soHieuMoi}");
            HienThongBao($"Cấp chứng chỉ {soHieuMoi} thành công!");
            gvChungChi.PageIndex = 0;
            TaiDanhSach();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnCapNhatCC_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền cập nhật chứng chỉ!", true);
                return;
            }

            string maCC = txtMaCC.Text.Trim();
            string soHieu = txtSoHieu.Text.Trim();
            if (string.IsNullOrWhiteSpace(maCC) || string.IsNullOrWhiteSpace(soHieu))
            {
                HienThongBao("Vui lòng chọn chứng chỉ cần sửa và nhập đầy đủ Số hiệu!", true);
                return;
            }
            if (soHieu.Length > 50)
            {
                HienThongBao("Số hiệu chứng chỉ không được vượt quá 50 ký tự!", true);
                return;
            }

            DateTime ngayCap = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(txtNgayCap.Text) && !DateTime.TryParse(txtNgayCap.Text, out ngayCap))
            {
                HienThongBao("Ngày cấp chứng chỉ không hợp lệ!", true);
                return;
            }
            ngayCap = ngayCap.Date;
            string xepLoai = ChuanHoaXepLoai(ddlXepLoai.SelectedValue);

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string maTGGoc;
                        using (SqlCommand cmdGoc = new SqlCommand(
                            "SELECT matg FROM CHUNGCHI WITH (UPDLOCK, HOLDLOCK) WHERE machungchi=@ma", conn, tran))
                        {
                            cmdGoc.Parameters.AddWithValue("@ma", maCC);
                            object obj = cmdGoc.ExecuteScalar();
                            if (obj == null || obj == DBNull.Value)
                            {
                                tran.Rollback();
                                HienThongBao("Chứng chỉ này chưa có trong danh sách. Hãy bấm Cấp Chứng chỉ!", true);
                                return;
                            }
                            maTGGoc = obj.ToString();
                        }

                        using (SqlCommand cmdTrungSH = new SqlCommand(
                            "SELECT COUNT(*) FROM CHUNGCHI WHERE sohieuchungchi=@sh AND machungchi<>@ma", conn, tran))
                        {
                            cmdTrungSH.Parameters.AddWithValue("@sh", soHieu);
                            cmdTrungSH.Parameters.AddWithValue("@ma", maCC);
                            if (Convert.ToInt32(cmdTrungSH.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao($"Số hiệu chứng chỉ '{soHieu}' đã tồn tại ở bản ghi khác!", true);
                                return;
                            }
                        }

                        string maTGMoi = !string.IsNullOrEmpty(ddlThamGia.SelectedValue) ? ddlThamGia.SelectedValue : maTGGoc;
                        if (maTGMoi != maTGGoc)
                        {
                            using (SqlCommand cmdTrungTG = new SqlCommand(
                                "SELECT COUNT(*) FROM CHUNGCHI WHERE matg=@tg AND machungchi<>@ma", conn, tran))
                            {
                                cmdTrungTG.Parameters.AddWithValue("@tg", maTGMoi);
                                cmdTrungTG.Parameters.AddWithValue("@ma", maCC);
                                if (Convert.ToInt32(cmdTrungTG.ExecuteScalar()) > 0)
                                {
                                    tran.Rollback();
                                    HienThongBao("Học viên được chọn đã có chứng chỉ khác rồi!", true);
                                    return;
                                }
                            }

                            if (!KiemTraDuDieuKienCapChungChi(maTGMoi, conn, tran))
                            {
                                tran.Rollback();
                                HienThongBao("Học viên được chọn chưa đủ điều kiện cấp chứng chỉ!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            "UPDATE CHUNGCHI SET ngaycap=@nc, sohieuchungchi=@sh, xeploai=@xl, matg=@tg WHERE machungchi=@ma",
                            conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@ma", maCC);
                            cmdUpd.Parameters.AddWithValue("@nc", ngayCap);
                            cmdUpd.Parameters.AddWithValue("@sh", soHieu);
                            cmdUpd.Parameters.AddWithValue("@xl", xepLoai);
                            cmdUpd.Parameters.AddWithValue("@tg", maTGMoi);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sửa chứng chỉ", $"{maCC}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật chứng chỉ lúc này!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Cập nhật chứng chỉ", $"Mã CC: {maCC} - Số hiệu: {soHieu}");
            HienThongBao("Cập nhật chứng chỉ thành công!");
            gvChungChi.PageIndex = 0;
            TaiDanhSach();
            TaiGoiYTimKiem();
            LamMoiForm();
        }

        protected void btnLamMoiCC_Click(object sender, EventArgs e)
        {
            LamMoiForm();
            TuKhoaHienTai = "";
            txtTimCC.Text = "";
            ddlLocXepLoai.SelectedIndex = 0;
            gvChungChi.PageIndex = 0;
            TaiDanhSach();
            TaiGoiYTimKiem();
            pnlTB.Visible = false;
        }

        protected void gvChungChi_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ChonCC")
            {
                if (!LaQuanTriHoacNV) return;

                string ma = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM CHUNGCHI WHERE machungchi=@ma", new[] { new SqlParameter("@ma", ma) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    string maTG = r["matg"].ToString();
                    ddlLocKhoaHoc.SelectedIndex = 0;
                    ddlLocNam.SelectedIndex = 0;
                    TaiHocVienDat(maTG);

                    txtMaCC.Text = r["machungchi"].ToString();
                    txtSoHieu.Text = r["sohieuchungchi"].ToString();
                    string xl = Convert.ToString(r["xeploai"]) ?? "Trung bình";
                    if (ddlXepLoai.Items.FindByValue(xl) != null)
                        ddlXepLoai.SelectedValue = xl;
                    if (ddlThamGia.Items.FindByValue(maTG) != null)
                        ddlThamGia.SelectedValue = maTG;
                    if (r["ngaycap"] != DBNull.Value)
                        txtNgayCap.Text = Convert.ToDateTime(r["ngaycap"]).ToString("yyyy-MM-dd");
                    btnCapCC.Visible = false;
                    btnCapNhatCC.Visible = true;
                    pnlTB.Visible = false;
                }
            }
        }

        protected void btnXoaCCChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền xóa chứng chỉ!", true);
                return;
            }

            string ma = (hfMaCCXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            try
            {
                int kq = kncsdl.ThucThiLenh("DELETE FROM CHUNGCHI WHERE machungchi=@ma", new[] { new SqlParameter("@ma", ma) });
                if (kq == 0)
                {
                    HienThongBao("Chứng chỉ không tồn tại hoặc đã bị xóa trước đó!", true);
                    return;
                }

                hfMaCCXoa.Value = "";
                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xóa chứng chỉ", $"Mã CC: {ma}");
                HienThongBao("Đã xóa chứng chỉ thành công.");
                if (gvChungChi.Rows.Count == 1 && gvChungChi.PageIndex > 0)
                    gvChungChi.PageIndex--;
                TaiDanhSach();
                TaiGoiYTimKiem();
                LamMoiForm();
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi xóa chứng chỉ", $"{ma}: {ex.GetType().Name}");
                HienThongBao("Không thể xóa chứng chỉ này!", true);
            }
        }

        protected void btnTimCC_Click(object sender, EventArgs e)
        {
            TuKhoaHienTai = txtTimCC.Text.Trim();
            gvChungChi.PageIndex = 0;
            TaiDanhSach();
            pnlTB.Visible = false;
        }

        protected void gvChungChi_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvChungChi.PageIndex = e.NewPageIndex;
            TaiDanhSach();
            pnlTB.Visible = false;
        }
    }
}
