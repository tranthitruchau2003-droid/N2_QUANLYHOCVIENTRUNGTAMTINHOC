using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.PhieuThu
{
    public partial class QuanLyPhieuThu : System.Web.UI.Page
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
            get { return ViewState["TuKhoaTimPT"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTimPT"] = value; }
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
                TaiDropdownDangKy();
                TaiDanhSachPhieuThu();
                TaiGoiYTimKiem();
                SinhMaPTMoiHienThi();
                btnLapPhieu.Visible = true;
                btnSua.Visible = false;

                string maDK = Request.QueryString["madk"]?.Trim();
                if (!string.IsNullOrEmpty(maDK))
                {
                    TaiDropdownDangKy(maDK);
                    if (ddlDangKy.Items.FindByValue(maDK) != null)
                        ddlDangKy.SelectedValue = maDK;
                }
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void SinhMaPTMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(maphieuthu, 3, 10) AS INT)), 0) FROM PHIEUTHU WHERE maphieuthu LIKE 'PT[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maPT = "PT" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM PHIEUTHU WHERE maphieuthu=@ma", new[] { new SqlParameter("@ma", maPT) })) > 0)
            {
                maPT = "PT" + (++soLuong).ToString("D2");
            }
            txtMaPT.Text = maPT;
        }

        private string SinhMaPTTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(maphieuthu, 3, 10) AS INT)), 0) FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK) WHERE maphieuthu LIKE 'PT[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maPT = "PT" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM PHIEUTHU WHERE maphieuthu=@ma", conn, tran))
            {
                cmdDup.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maPT;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maPT = "PT" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@ma"].Value = maPT;
                }
            }
            return maPT;
        }

        private bool KiemTraHoSoDaHuyHoacHoanTien(string maDK, SqlConnection conn, SqlTransaction tran)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ISNULL(trangthailop, N'') AS ttl, ISNULL(trangthaithanhtoan, N'') AS tttt FROM DANGKY WITH (UPDLOCK, HOLDLOCK) WHERE madangky=@dk",
                conn, tran))
            {
                cmd.Parameters.AddWithValue("@dk", maDK);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return true;
                    string ttl = rd["ttl"].ToString();
                    string tttt = rd["tttt"].ToString();
                    return ttl.Contains("Hủy lớp") || ttl.Contains("Chờ hoàn") || ttl.Contains("Đã hoàn tiền")
                        || tttt == "Chờ hoàn tiền" || tttt == "Đã hoàn tiền";
                }
            }
        }

        private decimal LayCongNoTrongGiaoDich(string maDK, string boQuaMaPT, SqlConnection conn, SqlTransaction tran)
        {
            string sql = @"SELECT (kh.hocphi - ISNULL((SELECT SUM(sotienthu) FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK)
                                                       WHERE madangky=@dk AND (@pt = '' OR maphieuthu <> @pt)
                                                         AND ISNULL(noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0))
                           FROM DANGKY dk JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                           WHERE dk.madangky=@dk";
            using (SqlCommand cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@dk", maDK);
                cmd.Parameters.AddWithValue("@pt", boQuaMaPT ?? "");
                object obj = cmd.ExecuteScalar();
                return (obj != null && obj != DBNull.Value) ? Convert.ToDecimal(obj) : 0;
            }
        }

        private void TaiDropdownDangKy(string giuMaDK = "")
        {
            string sqlDK = @"SELECT dk.madangky, 
                                    dk.madangky + N' - ' + hv.hoten + N' (Còn nợ: ' + FORMAT(
                                        CASE WHEN (kh.hocphi - ISNULL(SUM(CASE WHEN ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) < 0 THEN 0
                                             ELSE (kh.hocphi - ISNULL(SUM(CASE WHEN ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) END, 'N0') + N'đ)' AS HienThi
                             FROM DANGKY dk 
                             JOIN HOCVIEN hv ON dk.mahocvien = hv.mahocvien 
                             JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                             LEFT JOIN PHIEUTHU pt ON dk.madangky = pt.madangky
                             WHERE (ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền'))
                                OR dk.madangky = @giu
                             GROUP BY dk.madangky, hv.hoten, kh.hocphi, dk.trangthailop, dk.trangthaithanhtoan
                             HAVING ((ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền'))
                                     AND (kh.hocphi - ISNULL(SUM(CASE WHEN ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) > 0)
                                 OR dk.madangky = @giu
                             ORDER BY dk.madangky DESC";
            ddlDangKy.DataSource = kncsdl.DocDuLieu(sqlDK, new[] { new SqlParameter("@giu", giuMaDK ?? "") });
            ddlDangKy.DataTextField = "HienThi";
            ddlDangKy.DataValueField = "madangky";
            ddlDangKy.DataBind();
        }

        private void TaiDanhSachPhieuThu()
        {
            string kw = TuKhoaHienTai;
            string kwParam = string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%";
            string sqlPT = @"SELECT pt.*, hv.hoten FROM PHIEUTHU pt 
                             JOIN DANGKY dk ON pt.madangky=dk.madangky 
                             JOIN HOCVIEN hv ON dk.mahocvien=hv.mahocvien
                             WHERE (@kw = '' OR pt.maphieuthu COLLATE Latin1_General_CI_AI LIKE @kw 
                                             OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw 
                                             OR pt.noidungthu COLLATE Latin1_General_CI_AI LIKE @kw 
                                             OR dk.madangky COLLATE Latin1_General_CI_AI LIKE @kw)
                             ORDER BY CASE WHEN ISNULL(pt.noidungthu, N'') LIKE N'Chờ xác nhận%' THEN 0 ELSE 1 END, pt.ngaythu DESC, pt.maphieuthu DESC";
            gvPhieuThu.DataSource = kncsdl.DocDuLieu(sqlPT, new[] { new SqlParameter("@kw", kwParam) });
            gvPhieuThu.DataBind();
        }

        private void TaiGoiYTimKiem()
        {
            DataTable dt = kncsdl.DocDuLieu(@"SELECT TOP 50 pt.maphieuthu, hv.hoten FROM PHIEUTHU pt 
                                              JOIN DANGKY dk ON pt.madangky=dk.madangky 
                                              JOIN HOCVIEN hv ON dk.mahocvien=hv.mahocvien 
                                              ORDER BY pt.maphieuthu DESC");
            StringBuilder sb = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string maPT = Convert.ToString(r["maphieuthu"])?.Trim() ?? "";
                string hoTen = Convert.ToString(r["hoten"])?.Trim() ?? "";
                sb.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2}</button>",
                    HttpUtility.HtmlAttributeEncode(maPT),
                    HttpUtility.HtmlEncode(maPT),
                    HttpUtility.HtmlEncode(hoTen));
            }
            litGoiYPT.Text = sb.ToString();
        }

        private void DongBoCongNoDangKy(string maDK, SqlConnection conn, SqlTransaction tran)
        {
            string sql = @"UPDATE DANGKY 
                           SET sotiendong = CASE 
                                   WHEN ISNULL(trangthaithanhtoan, N'') = N'Đã hoàn tiền' OR ISNULL(trangthailop, N'') LIKE N'%Đã hoàn tiền%' THEN 0
                                   ELSE ISNULL((SELECT SUM(sotienthu) FROM PHIEUTHU WHERE madangky = @dk AND ISNULL(noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0)
                               END,
                               trangthaithanhtoan = CASE 
                                   WHEN ISNULL(trangthaithanhtoan, N'') IN (N'Chờ hoàn tiền', N'Đã hoàn tiền') OR ISNULL(trangthailop, N'') LIKE N'%Chờ hoàn%' OR ISNULL(trangthailop, N'') LIKE N'%Đã hoàn tiền%' THEN trangthaithanhtoan
                                   WHEN EXISTS (SELECT 1 FROM PHIEUTHU WHERE madangky = @dk AND ISNULL(noidungthu, N'') LIKE N'Chờ xác nhận%') THEN N'Chờ xác nhận'
                                   WHEN ISNULL((SELECT SUM(sotienthu) FROM PHIEUTHU WHERE madangky = @dk AND ISNULL(noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) <= 0 THEN N'Chưa thanh toán'
                                   WHEN ISNULL((SELECT SUM(sotienthu) FROM PHIEUTHU WHERE madangky = @dk AND ISNULL(noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) >= (SELECT hocphi FROM KHOAHOC WHERE makhoahoc = DANGKY.makhoahoc) THEN N'Đã hoàn tất'
                                   ELSE N'Đóng một phần'
                               END
                           WHERE madangky = @dk";
            using (SqlCommand cmd = new SqlCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@dk", maDK);
                cmd.ExecuteNonQuery();
            }
        }

        private void HienThongBao(string msg, bool laLoi = false)
        {
            pnlTB.Visible = true;
            pnlTB.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litTB.Text = HttpUtility.HtmlEncode(msg);
        }

        private bool LaySoTienHopLe(out decimal soTien)
        {
            soTien = 0;
            string raw = txtSoTien.Text.Replace(",", "").Replace(".", "").Trim();
            if (string.IsNullOrEmpty(raw) || !decimal.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out soTien) || soTien <= 0 || soTien > 1000000000m)
            {
                HienThongBao("Vui lòng nhập Số tiền thu hợp lệ (từ 1 đ đến 1.000.000.000 đ)!", true);
                txtSoTien.Focus();
                return false;
            }
            return true;
        }

        private void LamMoiForm()
        {
            txtSoTien.Text = "";
            txtNoiDung.Text = "";
            TaiDropdownDangKy();
            SinhMaPTMoiHienThi();
            btnLapPhieu.Visible = true;
            btnSua.Visible = false;
        }

        protected void btnLapPhieu_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            if (string.IsNullOrEmpty(ddlDangKy.SelectedValue))
            {
                HienThongBao("Không có hồ sơ đăng ký nào đang nợ học phí!", true);
                return;
            }

            decimal soTien;
            if (!LaySoTienHopLe(out soTien)) return;

            string noiDung = string.IsNullOrWhiteSpace(txtNoiDung.Text) ? "Thu học phí trực tiếp" : txtNoiDung.Text.Trim();
            if (noiDung.Length > 255)
            {
                HienThongBao("Nội dung thu không được vượt quá 255 ký tự!", true);
                return;
            }
            if (noiDung.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
            {
                HienThongBao("Nội dung phiếu thu trực tiếp không được bắt đầu bằng 'Chờ xác nhận'!", true);
                return;
            }

            string maDK = ddlDangKy.SelectedValue;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (KiemTraHoSoDaHuyHoacHoanTien(maDK, conn, tran))
                        {
                            tran.Rollback();
                            HienThongBao("Hồ sơ này không tồn tại hoặc thuộc lớp đã hủy/hoàn tiền, không thể lập phiếu thu!", true);
                            return;
                        }

                        decimal conNo = LayCongNoTrongGiaoDich(maDK, "", conn, tran);
                        if (conNo <= 0)
                        {
                            tran.Rollback();
                            HienThongBao("Hồ sơ này đã đóng đủ học phí!", true);
                            return;
                        }
                        if (soTien > conNo)
                        {
                            tran.Rollback();
                            HienThongBao($"Số tiền thu ({soTien:N0} đ) không được vượt quá số còn nợ ({conNo:N0} đ)!", true);
                            return;
                        }

                        string maPT = SinhMaPTTrongGiaoDich(conn, tran);

                        using (SqlCommand cmdPT = new SqlCommand(@"INSERT INTO PHIEUTHU(maphieuthu, ngaythu, sotienthu, nguoithu, phuongthucthanhtoan, noidungthu, madangky)
                                                                   VALUES(@ma, GETDATE(), @tien, @nguoi, @pt, @nd, @dk)", conn, tran))
                        {
                            cmdPT.Parameters.AddWithValue("@ma", maPT);
                            cmdPT.Parameters.AddWithValue("@tien", soTien);
                            cmdPT.Parameters.AddWithValue("@nguoi", Session["HoTen"]?.ToString() ?? "Nhân viên");
                            cmdPT.Parameters.AddWithValue("@pt", "Tiền mặt");
                            cmdPT.Parameters.AddWithValue("@nd", noiDung);
                            cmdPT.Parameters.AddWithValue("@dk", maDK);
                            cmdPT.ExecuteNonQuery();
                        }

                        DongBoCongNoDangKy(maDK, conn, tran);
                        tran.Commit();

                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lập phiếu thu", $"Mã PT: {maPT} - Hồ sơ: {maDK} - Số tiền: {soTien:N0}đ");
                        HienThongBao($"Lập phiếu thu {maPT} và cập nhật công nợ thành công!");
                        gvPhieuThu.PageIndex = 0;
                        TaiDanhSachPhieuThu();
                        TaiGoiYTimKiem();
                        LamMoiForm();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi lập phiếu thu", ex.GetType().Name);
                        HienThongBao("Lỗi khi lập phiếu thu. Vui lòng thử lại!", true);
                    }
                }
            }
        }

        protected void btnSua_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maPT = txtMaPT.Text.Trim();
            string maDKMoi = ddlDangKy.SelectedValue;
            if (string.IsNullOrEmpty(maPT) || string.IsNullOrEmpty(maDKMoi))
            {
                HienThongBao("Vui lòng chọn phiếu thu và hồ sơ đăng ký hợp lệ!", true);
                return;
            }

            decimal soTienMoi;
            if (!LaySoTienHopLe(out soTienMoi)) return;

            string noiDungMoi = txtNoiDung.Text.Trim();
            if (noiDungMoi.Length > 255)
            {
                HienThongBao("Nội dung thu không được vượt quá 255 ký tự!", true);
                return;
            }
            if (noiDungMoi.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
            {
                HienThongBao("Nội dung phiếu thu đã duyệt không được bắt đầu bằng 'Chờ xác nhận'!", true);
                return;
            }

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        decimal soTienCu;
                        string maDKCu, phuongThucCu, noiDungCu;

                        using (SqlCommand cmdCu = new SqlCommand(
                            "SELECT sotienthu, madangky, ISNULL(phuongthucthanhtoan, N'') AS pt, ISNULL(noidungthu, N'') AS nd FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK) WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmdCu.Parameters.AddWithValue("@ma", maPT);
                            using (SqlDataReader rd = cmdCu.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    HienThongBao("Phiếu thu này chưa có trong danh sách. Hãy bấm Lập phiếu!", true);
                                    return;
                                }
                                soTienCu = Convert.ToDecimal(rd["sotienthu"]);
                                maDKCu = rd["madangky"].ToString();
                                phuongThucCu = rd["pt"].ToString();
                                noiDungCu = rd["nd"].ToString();
                            }
                        }

                        if (soTienCu < 0 || phuongThucCu == "Hoàn tiền học phí")
                        {
                            tran.Rollback();
                            HienThongBao("Không được phép sửa phiếu chi hoàn tiền học phí!", true);
                            return;
                        }
                        if (noiDungCu.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
                        {
                            tran.Rollback();
                            HienThongBao("Phiếu thu QR đang chờ duyệt ảnh! Hãy dùng nút 'Duyệt ảnh' thay vì sửa trực tiếp.", true);
                            return;
                        }
                        if (KiemTraHoSoDaHuyHoacHoanTien(maDKCu, conn, tran) || (maDKMoi != maDKCu && KiemTraHoSoDaHuyHoacHoanTien(maDKMoi, conn, tran)))
                        {
                            tran.Rollback();
                            HienThongBao("Không thể sửa phiếu thu liên quan đến hồ sơ thuộc lớp đã hủy hoặc đã hoàn tiền!", true);
                            return;
                        }

                        decimal conNoToiDa = LayCongNoTrongGiaoDich(maDKMoi, maPT, conn, tran);
                        if (soTienMoi > conNoToiDa)
                        {
                            tran.Rollback();
                            HienThongBao($"Số tiền sửa ({soTienMoi:N0} đ) không được vượt quá công nợ tối đa ({conNoToiDa:N0} đ)!", true);
                            return;
                        }

                        using (SqlCommand cmdPT = new SqlCommand(
                            "UPDATE PHIEUTHU SET sotienthu=@tien, noidungthu=@nd, madangky=@dk WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmdPT.Parameters.AddWithValue("@ma", maPT);
                            cmdPT.Parameters.AddWithValue("@tien", soTienMoi);
                            cmdPT.Parameters.AddWithValue("@nd", string.IsNullOrEmpty(noiDungMoi) ? "Thu học phí trực tiếp" : noiDungMoi);
                            cmdPT.Parameters.AddWithValue("@dk", maDKMoi);
                            cmdPT.ExecuteNonQuery();
                        }

                        DongBoCongNoDangKy(maDKCu, conn, tran);
                        if (maDKMoi != maDKCu)
                            DongBoCongNoDangKy(maDKMoi, conn, tran);

                        tran.Commit();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Sửa phiếu thu", $"Mã PT: {maPT} - Số tiền mới: {soTienMoi:N0}đ");
                        HienThongBao("Cập nhật phiếu thu thành công!");
                        TaiDanhSachPhieuThu();
                        TaiGoiYTimKiem();
                        LamMoiForm();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sửa phiếu thu", $"{maPT}: {ex.GetType().Name}");
                        HienThongBao("Lỗi khi cập nhật phiếu thu!", true);
                    }
                }
            }
        }

        protected void btnLamMoi_Click(object sender, EventArgs e)
        {
            LamMoiForm();
            TuKhoaHienTai = "";
            txtTim.Text = "";
            gvPhieuThu.PageIndex = 0;
            TaiDanhSachPhieuThu();
            TaiGoiYTimKiem();
            pnlTB.Visible = false;
        }

        protected void gvPhieuThu_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "Chon")
            {
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM PHIEUTHU WHERE maphieuthu=@ma", new[] { new SqlParameter("@ma", e.CommandArgument.ToString()) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    decimal soTien = r["sotienthu"] != DBNull.Value ? Convert.ToDecimal(r["sotienthu"]) : 0;
                    string pt = Convert.ToString(r["phuongthucthanhtoan"]) ?? "";
                    string nd = Convert.ToString(r["noidungthu"]) ?? "";

                    if (soTien < 0 || pt == "Hoàn tiền học phí")
                    {
                        HienThongBao("Không được phép chỉnh sửa phiếu chi hoàn tiền học phí!", true);
                        return;
                    }
                    if (nd.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
                    {
                        HienThongBao("Phiếu đang chờ duyệt biên lai QR! Vui lòng bấm nút 'Duyệt ảnh' để xử lý.", true);
                        return;
                    }

                    string maDK = r["madangky"].ToString();
                    TaiDropdownDangKy(maDK);

                    txtMaPT.Text = r["maphieuthu"].ToString();
                    if (ddlDangKy.Items.FindByValue(maDK) != null)
                        ddlDangKy.SelectedValue = maDK;
                    txtSoTien.Text = soTien.ToString("#,##0", CultureInfo.InvariantCulture);
                    txtNoiDung.Text = nd;
                    btnLapPhieu.Visible = false;
                    btnSua.Visible = true;
                    pnlTB.Visible = false;
                }
            }
            else if (e.CommandName == "XemAnhDuyet")
            {
                string maPT = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu(@"SELECT pt.*, hv.hoten 
                                                  FROM PHIEUTHU pt 
                                                  JOIN DANGKY dk ON pt.madangky = dk.madangky 
                                                  JOIN HOCVIEN hv ON dk.mahocvien = hv.mahocvien 
                                                  WHERE pt.maphieuthu = @ma", new[] { new SqlParameter("@ma", maPT) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    string nd = Convert.ToString(r["noidungthu"]) ?? "";
                    bool dangCho = nd.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase);

                    hfMaPTDuyet.Value = maPT;
                    litDuyetMaPT.Text = HttpUtility.HtmlEncode(maPT);
                    litDuyetMaDK.Text = HttpUtility.HtmlEncode(r["madangky"].ToString());
                    litDuyetHocVien.Text = HttpUtility.HtmlEncode(r["hoten"].ToString());
                    litDuyetSoTien.Text = Convert.ToDecimal(r["sotienthu"]).ToString("N0") + " VNĐ";
                    litDuyetTrangThai.Text = dangCho
                        ? "<span class='badge bg-warning text-dark'>Chờ xác nhận ảnh</span>"
                        : "<span class='badge bg-success'>Đã đóng học phí</span>";

                    var match = Regex.Match(nd, @"Ảnh:\s*([^\)]+)");
                    string safeFileName = match.Success ? Path.GetFileName(match.Groups[1].Value.Trim()) : "";
                    string imgUrl = !string.IsNullOrEmpty(safeFileName) ? ResolveUrl("~/Uploads/BienLai/" + safeFileName) : "";
                    imgBienLaiDuyet.ImageUrl = imgUrl;
                    lnkXemAnhGoc.NavigateUrl = imgUrl;

                    btnXacNhanDaDong.Visible = dangCho;
                    btnTuChoiBienLai.Visible = dangCho;

                    pnlTB.Visible = false;
                    ScriptManager.RegisterStartupScript(this, GetType(), "modal_duyet", "moModalDuyetBienLai();", true);
                }
            }
        }

        protected void btnXacNhanDaDong_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maPT = (hfMaPTDuyet.Value ?? "").Trim();
            if (string.IsNullOrEmpty(maPT)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string maDK, ndCu;
                        decimal soTien;

                        using (SqlCommand cmd = new SqlCommand(
                            "SELECT madangky, sotienthu, ISNULL(noidungthu, N'') AS nd FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK) WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@ma", maPT);
                            using (SqlDataReader rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    HienThongBao("Không tìm thấy phiếu thu cần duyệt!", true);
                                    return;
                                }
                                maDK = rd["madangky"].ToString();
                                soTien = Convert.ToDecimal(rd["sotienthu"]);
                                ndCu = rd["nd"].ToString();
                            }
                        }

                        if (!ndCu.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
                        {
                            tran.Rollback();
                            HienThongBao("Phiếu thu này đã được xử lý từ trước!", true);
                            return;
                        }

                        if (KiemTraHoSoDaHuyHoacHoanTien(maDK, conn, tran))
                        {
                            tran.Rollback();
                            HienThongBao("Hồ sơ này thuộc lớp đã hủy/hoàn tiền, không thể duyệt thu học phí!", true);
                            return;
                        }

                        decimal conNoToiDa = LayCongNoTrongGiaoDich(maDK, maPT, conn, tran);
                        if (soTien > conNoToiDa)
                        {
                            tran.Rollback();
                            HienThongBao($"Duyệt phiếu sẽ làm tổng số tiền thu vượt quá học phí khóa học (Còn nợ: {conNoToiDa:N0} đ). Vui lòng từ chối biên lai!", true);
                            return;
                        }

                        string ndMoi = ndCu.Replace("Chờ xác nhận CK QR", "Đã xác nhận CK QR");
                        if (ndMoi == ndCu) ndMoi = "Đã xác nhận thanh toán - " + ndCu;
                        if (ndMoi.Length > 255) ndMoi = ndMoi.Substring(0, 255);

                        using (SqlCommand cmdPT = new SqlCommand(
                            "UPDATE PHIEUTHU SET noidungthu=@nd, nguoithu=@nguoi, ngaythu=GETDATE() WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmdPT.Parameters.AddWithValue("@nd", ndMoi);
                            cmdPT.Parameters.AddWithValue("@nguoi", Session["HoTen"]?.ToString() ?? "Nhân viên");
                            cmdPT.Parameters.AddWithValue("@ma", maPT);
                            cmdPT.ExecuteNonQuery();
                        }

                        DongBoCongNoDangKy(maDK, conn, tran);
                        tran.Commit();

                        hfMaPTDuyet.Value = "";
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xác nhận biên lai QR", $"Duyệt phiếu {maPT} ({soTien:N0}đ) cho hồ sơ {maDK}");
                        HienThongBao($"Đã xác nhận ảnh biên lai! Phiếu {maPT} ({soTien:N0} đ) đã chuyển sang trạng thái ĐÃ ĐÓNG.");
                        TaiDropdownDangKy();
                        TaiDanhSachPhieuThu();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi duyệt biên lai QR", $"{maPT}: {ex.GetType().Name}");
                        HienThongBao("Có lỗi khi xác nhận thanh toán!", true);
                    }
                }
            }
        }

        protected void btnTuChoiBienLai_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maPT = (hfMaPTDuyet.Value ?? "").Trim();
            if (string.IsNullOrEmpty(maPT)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string maDK, ndCu;
                        using (SqlCommand cmd = new SqlCommand(
                            "SELECT madangky, ISNULL(noidungthu, N'') AS nd FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK) WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@ma", maPT);
                            using (SqlDataReader rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    HienThongBao("Phiếu thu không tồn tại hoặc đã được xử lý!", true);
                                    return;
                                }
                                maDK = rd["madangky"].ToString();
                                ndCu = rd["nd"].ToString();
                            }
                        }

                        if (!ndCu.StartsWith("Chờ xác nhận", StringComparison.OrdinalIgnoreCase))
                        {
                            tran.Rollback();
                            HienThongBao("Phiếu thu này đã được xác nhận trước đó nên không thể từ chối!", true);
                            return;
                        }

                        using (SqlCommand cmdXoa = new SqlCommand("DELETE FROM PHIEUTHU WHERE maphieuthu=@ma", conn, tran))
                        {
                            cmdXoa.Parameters.AddWithValue("@ma", maPT);
                            cmdXoa.ExecuteNonQuery();
                        }

                        DongBoCongNoDangKy(maDK, conn, tran);
                        tran.Commit();

                        hfMaPTDuyet.Value = "";
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Từ chối biên lai QR", $"Từ chối phiếu chờ {maPT} của hồ sơ {maDK}");
                        HienThongBao($"Đã từ chối biên lai {maPT}. Học viên có thể gửi lại ảnh chuyển khoản khác.", true);
                        TaiDropdownDangKy();
                        TaiDanhSachPhieuThu();
                        TaiGoiYTimKiem();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi từ chối biên lai QR", $"{maPT}: {ex.GetType().Name}");
                        HienThongBao("Có lỗi khi từ chối biên lai!", true);
                    }
                }
            }
        }

        protected void btnXoaChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maPT = (hfMaPTXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(maPT)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        decimal soTien;
                        string maDK, phuongThuc;
                        using (SqlCommand cmd = new SqlCommand(
                            "SELECT sotienthu, madangky, ISNULL(phuongthucthanhtoan, N'') AS pt FROM PHIEUTHU WITH (UPDLOCK, HOLDLOCK) WHERE maphieuthu=@ma",
                            conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@ma", maPT);
                            using (SqlDataReader rd = cmd.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    HienThongBao("Phiếu thu không tồn tại hoặc đã bị xóa trước đó!", true);
                                    return;
                                }
                                soTien = Convert.ToDecimal(rd["sotienthu"]);
                                maDK = rd["madangky"].ToString();
                                phuongThuc = rd["pt"].ToString();
                            }
                        }

                        if (soTien < 0 || phuongThuc == "Hoàn tiền học phí")
                        {
                            tran.Rollback();
                            HienThongBao("Không được phép xóa phiếu chi hoàn tiền học phí!", true);
                            return;
                        }

                        if (KiemTraHoSoDaHuyHoacHoanTien(maDK, conn, tran))
                        {
                            tran.Rollback();
                            HienThongBao("Không thể xóa phiếu thu của hồ sơ thuộc lớp đã hủy/đã hoàn tiền để tránh lệch sổ quỹ!", true);
                            return;
                        }

                        using (SqlCommand cmdXoa = new SqlCommand("DELETE FROM PHIEUTHU WHERE maphieuthu=@ma", conn, tran))
                        {
                            cmdXoa.Parameters.AddWithValue("@ma", maPT);
                            cmdXoa.ExecuteNonQuery();
                        }

                        DongBoCongNoDangKy(maDK, conn, tran);
                        tran.Commit();

                        hfMaPTXoa.Value = "";
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Xóa phiếu thu", $"Xóa phiếu {maPT} của hồ sơ {maDK}");
                        HienThongBao("Đã xóa phiếu thu và cập nhật lại công nợ!");
                        if (gvPhieuThu.Rows.Count == 1 && gvPhieuThu.PageIndex > 0)
                            gvPhieuThu.PageIndex--;
                        TaiDropdownDangKy();
                        TaiDanhSachPhieuThu();
                        TaiGoiYTimKiem();
                        LamMoiForm();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi xóa phiếu thu", $"{maPT}: {ex.GetType().Name}");
                        HienThongBao("Lỗi khi xóa phiếu thu!", true);
                    }
                }
            }
        }

        protected void btnTim_Click(object sender, EventArgs e)
        {
            TuKhoaHienTai = txtTim.Text.Trim();
            gvPhieuThu.PageIndex = 0;
            TaiDanhSachPhieuThu();
            pnlTB.Visible = false;
        }

        protected void gvPhieuThu_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvPhieuThu.PageIndex = e.NewPageIndex;
            TaiDanhSachPhieuThu();
            pnlTB.Visible = false;
        }
    }
}
