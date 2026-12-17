using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.KyThi
{
    public partial class QuanLyKyThi : System.Web.UI.Page
    {
        private string QuyenHienTai => MasterPage.ChuanHoaQuyen(Session["Quyen"]);
        private bool LaGiangVien => QuyenHienTai == "GiangVien";
        private bool LaHocVien => QuyenHienTai == "HocVien";
        private bool LaQuanTriHoacNV => QuyenHienTai == "Admin" || QuyenHienTai == "NhanVien";
        private string MaNguoiDung => Session["TenDangNhap"]?.ToString() ?? "";

        private string TuKhoaKT
        {
            get { return ViewState["TuKhoaKT"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaKT"] = value; }
        }

        private string TuKhoaTG
        {
            get { return ViewState["TuKhoaTG"]?.ToString() ?? ""; }
            set { ViewState["TuKhoaTG"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(QuyenHienTai))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (IsPostBack)
            {
                pnlTB.Visible = false;
            }
            else
            {
                TuKhoaKT = "";
                TuKhoaTG = "";
                txtTimKT.Text = "";
                txtTimTG.Text = "";

                TaiKhoaHocGanKyThi();
                btnTaoKyThi.Visible = true;
                btnCapNhatKT.Visible = false;
                btnThemTG.Visible = true;
                btnCapNhatTG.Visible = false;

                if (LaHocVien)
                {
                    divFormKyThi.Visible = false;
                    pnlKhuVucNhapDiem.Visible = false;
                    btnMoNhapHangLoat.Visible = false;
                    divFormNhapDiem.Attributes["class"] = "col-12";
                    litTieuDeDiem.Text = "Bảng Điểm & Lịch Thi Các Môn Đã Đăng Ký Của Tôi";
                    gvThamGia.Columns[0].Visible = false;
                    gvThamGia.Columns[1].Visible = false;
                    gvThamGia.Columns[gvThamGia.Columns.Count - 1].Visible = false;
                }
                else if (LaGiangVien)
                {
                    divFormKyThi.Visible = false;
                    divFormNhapDiem.Attributes["class"] = "col-12";
                    litTieuDeDiem.Text = "Nhập Điểm thi & Tính ĐTB (Dành cho Lớp Giảng viên phụ trách)";
                }

                KhoiTaoNamThi();
                SinhMaKTMoiHienThi();
                SinhMaTGMoiHienThi();
                TaiDuLieu();
                if (LaQuanTriHoacNV)
                {
                    KiemTraNhacTaoKyThiTruoc2Tuan();
                }
                TaiHocVienTheoKyThi();
                TinhDiemChuyenCanTuDiemDanh();
            }
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private static bool DocDiemHopLe(string rawText, out double diemThi)
        {
            diemThi = 0;
            if (string.IsNullOrWhiteSpace(rawText)) return false;
            string clean = rawText.Trim().Replace(",", ".");
            return double.TryParse(clean, NumberStyles.Float, CultureInfo.InvariantCulture, out diemThi)
                && !double.IsNaN(diemThi)
                && !double.IsInfinity(diemThi)
                && diemThi >= 0
                && diemThi <= 10;
        }

        private void TaiKhoaHocGanKyThi()
        {
            ddlKhoaHoc.Items.Clear();

            // Gộp kiểm tra đã có kỳ thi bằng EXISTS để tránh N+1 query
            string sql = @"SELECT l.malop, l.tenlop, l.makhoahoc, kh.tenkhoahoc, kh.thoigianhoc, l.ngaykhaigiang,
                                  ISNULL((SELECT TOP 1 lh.thu FROM LICHHOC lh WHERE lh.malop = l.malop), N'Thứ 2, 4, 6') AS thuhoc,
                                  (SELECT COUNT(*) FROM DANGKY dk WHERE dk.malop = l.malop) AS siso,
                                  CASE WHEN EXISTS (SELECT 1 FROM KYTHI kt WHERE kt.makhoahoc = l.makhoahoc AND kt.ngaythi >= l.ngaykhaigiang) THEN 1 ELSE 0 END AS daCoKyThi
                           FROM LOPHOC l
                           JOIN KHOAHOC kh ON l.makhoahoc = kh.makhoahoc
                           WHERE ISNULL(l.dahuy, 0) = 0
                             AND l.ngaykhaigiang IS NOT NULL
                           ORDER BY l.ngaykhaigiang ASC";

            DataTable dtLop = kncsdl.DocDuLieu(sql);
            var maKhoaDaThem = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow r in dtLop.Rows)
            {
                if (Convert.ToInt32(r["siso"]) == 0 || Convert.ToInt32(r["daCoKyThi"]) == 1) continue;

                DateTime ngayKG = Convert.ToDateTime(r["ngaykhaigiang"]).Date;
                DateTime ngayKT = TinhNgayKetThucLop(ngayKG, r["thoigianhoc"]?.ToString() ?? "", r["thuhoc"]?.ToString() ?? "");
                int soNgayConLai = (ngayKT - DateTime.Today).Days;

                if (soNgayConLai <= 14 && soNgayConLai >= -7)
                {
                    string maKH = r["makhoahoc"].ToString();
                    if (maKhoaDaThem.Add(maKH))
                    {
                        string trangThai = soNgayConLai > 0 ? $"còn {soNgayConLai} ngày" : (soNgayConLai == 0 ? "kết thúc hôm nay" : "đã kết thúc");
                        string hienThi = $"{r["tenkhoahoc"]} — Lớp {r["tenlop"]} (KT: {ngayKT:dd/MM/yyyy}, {trangThai})";
                        ddlKhoaHoc.Items.Add(new ListItem(hienThi, maKH));
                    }
                }
            }

            if (ddlKhoaHoc.Items.Count == 0)
            {
                ddlKhoaHoc.Items.Add(new ListItem("-- Chưa có lớp nào gần kỳ thi (trong 14 ngày tới) --", ""));
                btnTaoKyThi.Enabled = false;
            }
            else
            {
                ddlKhoaHoc.Items.Insert(0, new ListItem("-- Chọn lớp sắp đến kỳ thi --", ""));
                btnTaoKyThi.Enabled = true;
            }
        }

        private DateTime TinhNgayKetThucLop(DateTime ngayBatDau, string thoiGianHoc, string thuHoc = "Thứ 2, 4, 6")
        {
            int soBuoiTuan = string.IsNullOrWhiteSpace(thuHoc) ? 3 : Math.Max(1, thuHoc.Split(',').Length);
            DateTime ngayKetThucThuc = ngayBatDau.AddMonths(2);

            if (!string.IsNullOrWhiteSpace(thoiGianHoc))
            {
                var mBuoi = Regex.Match(thoiGianHoc, @"(\d+)\s*buổi", RegexOptions.IgnoreCase);
                var mThang = Regex.Match(thoiGianHoc, @"(\d+(?:[\.,]\d+)?)\s*tháng", RegexOptions.IgnoreCase);
                var mTuan = Regex.Match(thoiGianHoc, @"(\d+(?:[\.,]\d+)?)\s*tuần", RegexOptions.IgnoreCase);

                if (mBuoi.Success && int.TryParse(mBuoi.Groups[1].Value, out int buoi) && buoi > 0)
                {
                    ngayKetThucThuc = ngayBatDau.AddDays((int)Math.Ceiling((double)buoi / soBuoiTuan) * 7);
                }
                else if (mThang.Success && decimal.TryParse(mThang.Groups[1].Value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal thang) && thang > 0)
                {
                    int thangNguyen = (int)Math.Floor(thang);
                    int ngayLe = (int)Math.Round((thang - thangNguyen) * 30m);
                    ngayKetThucThuc = ngayBatDau.AddMonths(thangNguyen).AddDays(ngayLe);
                }
                else if (mTuan.Success && decimal.TryParse(mTuan.Groups[1].Value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tuan) && tuan > 0)
                {
                    ngayKetThucThuc = ngayBatDau.AddDays((int)Math.Round(tuan * 7m));
                }
            }
            return ngayKetThucThuc;
        }

        private void KiemTraNhacTaoKyThiTruoc2Tuan()
        {
            if (!LaQuanTriHoacNV)
            {
                pnlNhacTaoKyThi.Visible = false;
                return;
            }

            string sql = @"SELECT l.malop, l.tenlop, l.makhoahoc, kh.tenkhoahoc, kh.thoigianhoc, l.ngaykhaigiang,
                                  ISNULL((SELECT TOP 1 lh.thu FROM LICHHOC lh WHERE lh.malop = l.malop), N'Thứ 2, 4, 6') AS thuhoc,
                                  (SELECT COUNT(*) FROM DANGKY dk WHERE dk.malop = l.malop) AS siso,
                                  CASE WHEN EXISTS (SELECT 1 FROM KYTHI kt WHERE kt.makhoahoc = l.makhoahoc AND kt.ngaythi >= l.ngaykhaigiang) THEN 1 ELSE 0 END AS daCoKyThi
                           FROM LOPHOC l
                           JOIN KHOAHOC kh ON l.makhoahoc = kh.makhoahoc
                           WHERE ISNULL(l.dahuy, 0) = 0
                             AND l.ngaykhaigiang IS NOT NULL";
            DataTable dtLop = kncsdl.DocDuLieu(sql);

            StringBuilder sbNhac = new StringBuilder();
            int dem = 0;

            foreach (DataRow r in dtLop.Rows)
            {
                int siSo = Convert.ToInt32(r["siso"]);
                if (siSo == 0 || Convert.ToInt32(r["daCoKyThi"]) == 1) continue;

                DateTime ngayKG = Convert.ToDateTime(r["ngaykhaigiang"]).Date;
                DateTime ngayKT = TinhNgayKetThucLop(ngayKG, r["thoigianhoc"]?.ToString() ?? "", r["thuhoc"]?.ToString() ?? "");
                int soNgayConLai = (ngayKT - DateTime.Today).Days;

                if (soNgayConLai <= 14 && soNgayConLai >= -7)
                {
                    dem++;
                    string trangThaiHan = soNgayConLai > 0
                        ? $"còn <strong>{soNgayConLai} ngày</strong> nữa kết thúc (dự kiến {ngayKT:dd/MM/yyyy})"
                        : (soNgayConLai == 0 ? $"kết thúc <strong>hôm nay ({ngayKT:dd/MM/yyyy})</strong>" : $"đã kết thúc ngày {ngayKT:dd/MM/yyyy}");

                    sbNhac.AppendFormat(
                        "<div>&bull; Lớp <strong>{0} ({1})</strong> - Khóa <strong>{2}</strong> ({3} HV) {4} nhưng <strong>chưa tạo Kỳ thi</strong>.</div>",
                        HttpUtility.HtmlEncode(r["tenlop"].ToString()),
                        HttpUtility.HtmlEncode(r["malop"].ToString()),
                        HttpUtility.HtmlEncode(r["tenkhoahoc"].ToString()),
                        siSo,
                        trangThaiHan);
                }
            }

            pnlNhacTaoKyThi.Visible = dem > 0;
            if (dem > 0) litNhacTaoKyThi.Text = sbNhac.ToString();
        }

        private void KhoiTaoNamThi()
        {
            int namHienTai = DateTime.Now.Year;
            ddlNamThi.Items.Clear();
            for (int y = namHienTai - 1; y <= namHienTai + 1; y++)
            {
                ddlNamThi.Items.Add(new ListItem(y.ToString(), y.ToString()));
            }
            ddlNamThi.SelectedValue = namHienTai.ToString();
        }

        private void SinhMaKTMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(makythi, 3, 10) AS INT)), 0) FROM KYTHI WHERE makythi LIKE 'KT[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maKT = "KT" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM KYTHI WHERE makythi=@m", new[] { new SqlParameter("@m", maKT) })) > 0)
                maKT = "KT" + (++soLuong).ToString("D2");
            txtMaKT.Text = maKT;
        }

        private void SinhMaTGMoiHienThi()
        {
            object maxObj = kncsdl.LayGiaTriDon(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(matg, 3, 10) AS INT)), 0) FROM THAM_GIA WHERE matg LIKE 'TG[0-9]%'");
            int soLuong = Convert.ToInt32(maxObj) + 1;
            string maTG = "TG" + soLuong.ToString("D2");
            while (Convert.ToInt32(kncsdl.LayGiaTriDon("SELECT COUNT(*) FROM THAM_GIA WHERE matg=@m", new[] { new SqlParameter("@m", maTG) })) > 0)
                maTG = "TG" + (++soLuong).ToString("D2");
            txtMaTG.Text = maTG;
        }

        private string SinhMaKTTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(makythi, 3, 10) AS INT)), 0) FROM KYTHI WITH (UPDLOCK, HOLDLOCK) WHERE makythi LIKE 'KT[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maKT = "KT" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM KYTHI WHERE makythi=@m", conn, tran))
            {
                cmdDup.Parameters.Add("@m", SqlDbType.VarChar, 20).Value = maKT;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maKT = "KT" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@m"].Value = maKT;
                }
            }
            return maKT;
        }

        private string SinhMaTGTrongGiaoDich(SqlConnection conn, SqlTransaction tran)
        {
            int soLuong;
            using (SqlCommand cmdMax = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(matg, 3, 10) AS INT)), 0) FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE matg LIKE 'TG[0-9]%'",
                conn, tran))
            {
                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
            }

            string maTG = "TG" + soLuong.ToString("D2");
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM THAM_GIA WHERE matg=@m", conn, tran))
            {
                cmdDup.Parameters.Add("@m", SqlDbType.VarChar, 20).Value = maTG;
                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    maTG = "TG" + (++soLuong).ToString("D2");
                    cmdDup.Parameters["@m"].Value = maTG;
                }
            }
            return maTG;
        }

        private void TaiHocVienTheoKyThi()
        {
            string maKT = ddlKyThi.SelectedValue;
            if (string.IsNullOrEmpty(maKT))
            {
                ddlHocVien.Items.Clear();
                return;
            }

            string sql = @"SELECT DISTINCT hv.mahocvien, hv.mahocvien + ' - ' + hv.hoten AS HienThi
                           FROM HOCVIEN hv
                           JOIN DANGKY dk ON hv.mahocvien = dk.mahocvien
                           JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                           JOIN KYTHI kt ON dk.makhoahoc = kt.makhoahoc
                           LEFT JOIN LOPHOC l ON dk.malop = l.malop
                           WHERE kt.makythi = @kt
                             AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                             AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền')
                             AND ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt WHERE pt.madangky = dk.madangky AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) >= kh.hocphi
                             AND (SELECT COUNT(*) FROM DIEMDANH dd WHERE dd.mahocvien = hv.mahocvien AND dd.malop = dk.malop AND dd.trangthai IN (N'Vắng phép', N'Vắng không phép')) < 3
                             AND (@isGV = 0 OR LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@user)))
                           ORDER BY HienThi";
            SqlParameter[] p = {
                new SqlParameter("@kt", maKT),
                new SqlParameter("@isGV", LaGiangVien ? 1 : 0),
                new SqlParameter("@user", MaNguoiDung)
            };
            DataTable dt = kncsdl.DocDuLieu(sql, p);
            ddlHocVien.DataSource = dt;
            ddlHocVien.DataTextField = "HienThi";
            ddlHocVien.DataValueField = "mahocvien";
            ddlHocVien.DataBind();
        }

        private bool KiemTraDuDieuKienDuThi(string maHV, string maKT, out string lyDo)
        {
            lyDo = "";
            // Ưu tiên hồ sơ chưa hủy lớp và sắp xếp theo ngày đăng ký + số mã đăng ký (tránh lỗi chuỗi DK9 > DK10)
            DataTable dt = kncsdl.DocDuLieu(@"SELECT TOP 1 dk.madangky, dk.malop, dk.trangthailop, dk.trangthaithanhtoan, kh.hocphi,
                                                     ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt WHERE pt.madangky = dk.madangky AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) AS dadong
                                              FROM DANGKY dk
                                              JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                                              JOIN KYTHI kt ON dk.makhoahoc = kt.makhoahoc
                                              WHERE dk.mahocvien = @hv AND kt.makythi = @kt
                                              ORDER BY CASE WHEN ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' THEN 0 ELSE 1 END ASC,
                                                       dk.ngaydangky DESC,
                                                       TRY_CAST(SUBSTRING(dk.madangky, 3, 10) AS INT) DESC",
                new[] { new SqlParameter("@hv", maHV), new SqlParameter("@kt", maKT) });

            if (dt.Rows.Count == 0)
            {
                lyDo = "Học viên chưa đăng ký khóa học của kỳ thi này!";
                return false;
            }

            DataRow r = dt.Rows[0];
            string ttLop = r["trangthailop"]?.ToString() ?? "";
            string ttTT = r["trangthaithanhtoan"]?.ToString() ?? "";
            if (ttLop.Contains("Hủy lớp") || ttTT == "Chờ hoàn tiền" || ttTT == "Đã hoàn tiền")
            {
                lyDo = "Học viên thuộc lớp đã hủy hoặc đã hoàn tiền học phí, không đủ điều kiện dự thi!";
                return false;
            }

            decimal hocPhi = Convert.ToDecimal(r["hocphi"]);
            decimal daDong = Convert.ToDecimal(r["dadong"]);
            if (daDong < hocPhi)
            {
                lyDo = $"Học viên chưa đóng đủ học phí ({daDong:N0}/{hocPhi:N0} đ), không đủ điều kiện dự thi!";
                return false;
            }

            string maLop = r["malop"]?.ToString() ?? "";
            if (!string.IsNullOrEmpty(maLop))
            {
                int soVang = Convert.ToInt32(kncsdl.LayGiaTriDon(
                    "SELECT COUNT(*) FROM DIEMDANH WHERE mahocvien=@hv AND malop=@l AND trangthai IN (N'Vắng phép', N'Vắng không phép')",
                    new[] { new SqlParameter("@hv", maHV), new SqlParameter("@l", maLop) }));
                if (soVang >= 3)
                {
                    lyDo = $"Học viên đã nghỉ {soVang} buổi (>= 3 buổi), bị CẤM THI!";
                    return false;
                }
            }
            return true;
        }

        private double TinhDiemCC(string maHV, string maKT)
        {
            if (string.IsNullOrEmpty(maHV) || string.IsNullOrEmpty(maKT)) return 10;

            // Chỉ tính chuyên cần trên lớp đăng ký hợp lệ (chưa hủy) của học viên cho khóa học thuộc kỳ thi này
            string sql = @"SELECT 
                            SUM(CASE WHEN dd.trangthai = N'Vắng không phép' THEN 1 ELSE 0 END) AS VangKP,
                            SUM(CASE WHEN dd.trangthai = N'Vắng phép' THEN 1 ELSE 0 END) AS VangP
                           FROM DIEMDANH dd
                           JOIN (
                               SELECT TOP 1 dk.malop
                               FROM DANGKY dk
                               JOIN KYTHI kt ON dk.makhoahoc = kt.makhoahoc
                               JOIN LOPHOC l ON dk.malop = l.malop
                               WHERE dk.mahocvien = @hv AND kt.makythi = @kt
                                 AND ISNULL(l.dahuy, 0) = 0
                                 AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                               ORDER BY dk.ngaydangky DESC, TRY_CAST(SUBSTRING(dk.madangky, 3, 10) AS INT) DESC
                           ) lopHT ON dd.malop = lopHT.malop
                           WHERE dd.mahocvien = @hv";
            SqlParameter[] p = {
                new SqlParameter("@hv", maHV),
                new SqlParameter("@kt", maKT)
            };
            DataTable dt = kncsdl.DocDuLieu(sql, p);
            double diemCC = 10;
            if (dt.Rows.Count > 0)
            {
                int kp = dt.Rows[0]["VangKP"] != DBNull.Value ? Convert.ToInt32(dt.Rows[0]["VangKP"]) : 0;
                int vp = dt.Rows[0]["VangP"] != DBNull.Value ? Convert.ToInt32(dt.Rows[0]["VangP"]) : 0;
                diemCC = Math.Max(0, 10 - kp * 2 - vp * 1);
            }
            return diemCC;
        }

        private bool KiemTraQuyenGiangVienTrenBanGhi(string maHV, string maKT)
        {
            if (LaQuanTriHoacNV) return true;
            if (!LaGiangVien) return false;

            string sql = @"SELECT COUNT(*) FROM DANGKY dk
                           JOIN LOPHOC l ON dk.malop = l.malop
                           JOIN KYTHI kt ON l.makhoahoc = kt.makhoahoc
                           WHERE dk.mahocvien = @hv AND kt.makythi = @kt
                             AND LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@gv))";
            int c = Convert.ToInt32(kncsdl.LayGiaTriDon(sql, new[] {
                new SqlParameter("@hv", maHV),
                new SqlParameter("@kt", maKT),
                new SqlParameter("@gv", MaNguoiDung)
            }));
            return c > 0;
        }

        private double LayDiemThiGoc(object valDiemThiGoc, object valDiemTB, double diemCC)
        {
            if (valDiemThiGoc != null && valDiemThiGoc != DBNull.Value)
                return Convert.ToDouble(valDiemThiGoc);

            if (valDiemTB != null && valDiemTB != DBNull.Value)
            {
                double dtb = Convert.ToDouble(valDiemTB);
                double suyNguoc = Math.Round((dtb - diemCC * 0.2) / 0.8, 1, MidpointRounding.AwayFromZero);
                return Math.Max(0, Math.Min(10, suyNguoc));
            }
            return 0;
        }

        private double TinhDiemTrungBinh(double diemCC, double diemThi)
        {
            return Math.Round(diemCC * 0.2 + diemThi * 0.8, 1, MidpointRounding.AwayFromZero);
        }

        private void TinhDiemChuyenCanTuDiemDanh()
        {
            double diemCC = TinhDiemCC(ddlHocVien.SelectedValue, ddlKyThi.SelectedValue);
            txtDiemCC.Text = diemCC.ToString("0.##", CultureInfo.InvariantCulture);
        }

        protected void ddlKyThi_SelectedIndexChanged(object sender, EventArgs e)
        {
            TaiHocVienTheoKyThi();
            TinhDiemChuyenCanTuDiemDanh();
        }

        protected void ddlDiemDanh_SelectedIndexChanged(object sender, EventArgs e)
        {
            TinhDiemChuyenCanTuDiemDanh();
        }

        private void TaiDuLieu()
        {
            if (LaQuanTriHoacNV)
            {
                TaiDanhSachKyThi();
            }

            string prevKT = ddlKyThi.SelectedValue;
            string sqlKT = @"SELECT kt.makythi, kt.makythi + N' - ' + kh.tenkhoahoc + N' (' + kt.nienkhoa + N')' AS HienThi 
                             FROM KYTHI kt 
                             JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc 
                             WHERE (@isGV = 0 OR EXISTS (SELECT 1 FROM LOPHOC l WHERE l.makhoahoc = kt.makhoahoc AND LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@user))))
                             ORDER BY kt.makythi DESC";
            SqlParameter[] pKT = {
                new SqlParameter("@isGV", LaGiangVien ? 1 : 0),
                new SqlParameter("@user", MaNguoiDung)
            };
            ddlKyThi.DataSource = kncsdl.DocDuLieu(sqlKT, pKT);
            ddlKyThi.DataTextField = "HienThi"; ddlKyThi.DataValueField = "makythi"; ddlKyThi.DataBind();
            if (!string.IsNullOrEmpty(prevKT) && ddlKyThi.Items.FindByValue(prevKT) != null)
                ddlKyThi.SelectedValue = prevKT;

            TaiDanhSachThamGia();
            TaiGoiYTimKiem();
        }

        private void TaiDanhSachKyThi()
        {
            string tuKhoa = TuKhoaKT;
            string kwParam = string.IsNullOrEmpty(tuKhoa) ? "" : "%" + ThoatKyTuLike(tuKhoa) + "%";
            string sql = @"SELECT kt.*, kh.tenkhoahoc 
                           FROM KYTHI kt 
                           JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                           WHERE (@kw = '' OR kt.makythi COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR kh.tenkhoahoc COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR kt.nienkhoa COLLATE Latin1_General_CI_AI LIKE @kw)
                           ORDER BY kt.makythi DESC";
            gvKyThi.DataSource = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kw", kwParam) });
            gvKyThi.DataBind();
        }

        private void TaiDanhSachThamGia()
        {
            string tuKhoa = TuKhoaTG;
            string kwParam = string.IsNullOrEmpty(tuKhoa) ? "" : "%" + ThoatKyTuLike(tuKhoa) + "%";
            string ketQua = ddlLocKetQua.SelectedValue;

            if (LaHocVien)
            {
                string sqlHV = @"SELECT ISNULL(tg.matg, '') AS matg,
                                        hv.hoten,
                                        kh.tenkhoahoc,
                                        ISNULL(kt.makythi, N'Chưa xếp lịch thi') AS makythi,
                                        kt.ngaythi,
                                        CASE WHEN tg.diem IS NULL THEN '' ELSE CAST(tg.diem AS NVARCHAR(20)) END AS diem,
                                        ISNULL(tg.ketqua, '') AS ketqua
                                 FROM DANGKY dk
                                 JOIN HOCVIEN hv ON dk.mahocvien = hv.mahocvien
                                 JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                                 LEFT JOIN KYTHI kt ON kh.makhoahoc = kt.makhoahoc
                                      AND (kt.ngaythi >= CAST(dk.ngaydangky AS DATE)
                                           OR EXISTS (SELECT 1 FROM THAM_GIA tg2 WHERE tg2.mahocvien = dk.mahocvien AND tg2.makythi = kt.makythi))
                                 LEFT JOIN THAM_GIA tg ON tg.mahocvien = dk.mahocvien AND tg.makythi = kt.makythi
                                 WHERE dk.mahocvien = @user
                                   AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                 ORDER BY dk.ngaydangky DESC";
                gvThamGia.DataSource = kncsdl.DocDuLieu(sqlHV, new[] { new SqlParameter("@user", MaNguoiDung) });
                gvThamGia.DataBind();
            }
            else
            {
                string sql = @"SELECT tg.matg, hv.hoten, kh.tenkhoahoc, tg.makythi, kt.ngaythi, tg.diem, tg.ketqua
                               FROM THAM_GIA tg 
                               JOIN HOCVIEN hv ON tg.mahocvien = hv.mahocvien
                               JOIN KYTHI kt ON tg.makythi = kt.makythi
                               JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                               WHERE (@kw = '' OR tg.matg COLLATE Latin1_General_CI_AI LIKE @kw 
                                               OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw 
                                               OR tg.makythi COLLATE Latin1_General_CI_AI LIKE @kw 
                                               OR kh.tenkhoahoc COLLATE Latin1_General_CI_AI LIKE @kw)
                                 AND (@kq = '' OR tg.ketqua = @kq)
                                 AND (@isGV = 0 OR EXISTS (
                                     SELECT 1 FROM DANGKY dk 
                                     JOIN LOPHOC l ON dk.malop = l.malop 
                                     WHERE dk.mahocvien = tg.mahocvien AND l.makhoahoc = kt.makhoahoc
                                       AND LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@user))
                                 ))
                               ORDER BY tg.matg DESC";
                SqlParameter[] p = {
                    new SqlParameter("@kw", kwParam),
                    new SqlParameter("@kq", ketQua ?? ""),
                    new SqlParameter("@isGV", LaGiangVien ? 1 : 0),
                    new SqlParameter("@user", MaNguoiDung)
                };
                gvThamGia.DataSource = kncsdl.DocDuLieu(sql, p);
                gvThamGia.DataBind();
            }
        }

        private void TaiGoiYTimKiem()
        {
            if (LaQuanTriHoacNV)
            {
                DataTable dtKT = kncsdl.DocDuLieu(
                    "SELECT TOP 50 kt.makythi, kt.nienkhoa, kh.tenkhoahoc FROM KYTHI kt JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc ORDER BY kt.makythi DESC");
                StringBuilder sbKT = new StringBuilder();
                foreach (DataRow r in dtKT.Rows)
                {
                    string ma = Convert.ToString(r["makythi"])?.Trim() ?? "";
                    string ten = Convert.ToString(r["tenkhoahoc"])?.Trim() ?? "";
                    string nk = Convert.ToString(r["nienkhoa"])?.Trim() ?? "";
                    sbKT.AppendFormat(
                        "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} ({3})</button>",
                        HttpUtility.HtmlAttributeEncode(ma),
                        HttpUtility.HtmlEncode(ma),
                        HttpUtility.HtmlEncode(ten),
                        HttpUtility.HtmlEncode(nk));
                }
                litGoiYKT.Text = sbKT.ToString();
            }

            if (!LaHocVien)
            {
                string sqlTG = @"SELECT TOP 50 tg.matg, tg.makythi, hv.hoten 
                                 FROM THAM_GIA tg 
                                 JOIN HOCVIEN hv ON tg.mahocvien = hv.mahocvien
                                 JOIN KYTHI kt ON tg.makythi = kt.makythi
                                 WHERE (@isGV = 0 OR EXISTS (
                                     SELECT 1 FROM DANGKY dk 
                                     JOIN LOPHOC l ON dk.malop = l.malop 
                                     WHERE dk.mahocvien = tg.mahocvien AND l.makhoahoc = kt.makhoahoc
                                       AND LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@user))
                                 ))
                                 ORDER BY tg.matg DESC";
                DataTable dtTG = kncsdl.DocDuLieu(sqlTG, new[] {
                    new SqlParameter("@isGV", LaGiangVien ? 1 : 0),
                    new SqlParameter("@user", MaNguoiDung)
                });
                StringBuilder sbTG = new StringBuilder();
                foreach (DataRow r in dtTG.Rows)
                {
                    string maTG = Convert.ToString(r["matg"])?.Trim() ?? "";
                    string hoTen = Convert.ToString(r["hoten"])?.Trim() ?? "";
                    string maKT = Convert.ToString(r["makythi"])?.Trim() ?? "";
                    sbTG.AppendFormat(
                        "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} ({3})</button>",
                        HttpUtility.HtmlAttributeEncode(hoTen),
                        HttpUtility.HtmlEncode(maTG),
                        HttpUtility.HtmlEncode(hoTen),
                        HttpUtility.HtmlEncode(maKT));
                }
                litGoiYTG.Text = sbTG.ToString();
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

        private void LamMoiFormKT()
        {
            TaiKhoaHocGanKyThi();
            ddlDotThi.SelectedIndex = 0;
            if (ddlNamThi.Items.FindByValue(DateTime.Now.Year.ToString()) != null)
                ddlNamThi.SelectedValue = DateTime.Now.Year.ToString();
            txtNgayThi.Text = "";
            SinhMaKTMoiHienThi();
            KiemTraNhacTaoKyThiTruoc2Tuan();
            btnTaoKyThi.Visible = true;
            btnCapNhatKT.Visible = false;
        }

        private void LamMoiFormTG()
        {
            txtDiem.Text = "";
            SinhMaTGMoiHienThi();
            TinhDiemChuyenCanTuDiemDanh();
            btnThemTG.Visible = true;
            btnCapNhatTG.Visible = false;
        }

        protected void btnTaoKyThi_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                HienThongBao("Bạn không có quyền tạo kỳ thi!", true);
                return;
            }

            if (string.IsNullOrEmpty(ddlKhoaHoc.SelectedValue))
            {
                HienThongBao("Vui lòng chọn lớp sắp đến kỳ thi hợp lệ (trong vòng 14 ngày)!", true);
                return;
            }

            if (!DateTime.TryParse(txtNgayThi.Text, out DateTime ngayThi))
            {
                HienThongBao("Vui lòng chọn Ngày thi hợp lệ!", true);
                return;
            }
            ngayThi = ngayThi.Date;

            string nienKhoa = $"{ddlDotThi.SelectedValue} - {ddlNamThi.SelectedValue}";
            string maMoi = "";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdTrung = new SqlCommand(
                            "SELECT COUNT(*) FROM KYTHI WITH (UPDLOCK, HOLDLOCK) WHERE makhoahoc=@kh AND nienkhoa=@nk",
                            conn, tran))
                        {
                            cmdTrung.Parameters.AddWithValue("@kh", ddlKhoaHoc.SelectedValue);
                            cmdTrung.Parameters.AddWithValue("@nk", nienKhoa);
                            if (Convert.ToInt32(cmdTrung.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao($"Khóa học này đã có kỳ thi cho {nienKhoa}!", true);
                                return;
                            }
                        }

                        maMoi = SinhMaKTTrongGiaoDich(conn, tran);
                        using (SqlCommand cmdIns = new SqlCommand(
                            "INSERT INTO KYTHI(makythi, nienkhoa, ngaythi, makhoahoc) VALUES(@ma, @nk, @ngay, @kh)",
                            conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maMoi);
                            cmdIns.Parameters.AddWithValue("@nk", nienKhoa);
                            cmdIns.Parameters.AddWithValue("@ngay", ngayThi);
                            cmdIns.Parameters.AddWithValue("@kh", ddlKhoaHoc.SelectedValue);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi tạo kỳ thi", ex.GetType().Name);
                        HienThongBao("Không thể tạo kỳ thi lúc này. Vui lòng kiểm tra lại dữ liệu!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(MaNguoiDung, "Tạo kỳ thi", $"Mã KT: {maMoi} ({nienKhoa})");
            HienThongBao("Đã tạo kỳ thi mới thành công!");
            gvKyThi.PageIndex = 0;
            TaiDuLieu();
            if (ddlKyThi.Items.FindByValue(maMoi) != null) ddlKyThi.SelectedValue = maMoi;
            TaiHocVienTheoKyThi();
            LamMoiFormKT();
        }

        protected void btnCapNhatKT_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string maKT = txtMaKT.Text.Trim();
            if (string.IsNullOrWhiteSpace(maKT) || string.IsNullOrEmpty(ddlKhoaHoc.SelectedValue) || !DateTime.TryParse(txtNgayThi.Text, out DateTime ngayThi))
            {
                HienThongBao("Vui lòng chọn kỳ thi cần sửa và nhập đầy đủ Khóa học, Ngày thi hợp lệ!", true);
                return;
            }
            ngayThi = ngayThi.Date;
            string nienKhoa = $"{ddlDotThi.SelectedValue} - {ddlNamThi.SelectedValue}";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string khCu;
                        using (SqlCommand cmdCu = new SqlCommand("SELECT makhoahoc FROM KYTHI WITH (UPDLOCK, HOLDLOCK) WHERE makythi=@ma", conn, tran))
                        {
                            cmdCu.Parameters.AddWithValue("@ma", maKT);
                            object obj = cmdCu.ExecuteScalar();
                            if (obj == null || obj == DBNull.Value)
                            {
                                tran.Rollback();
                                HienThongBao("Kỳ thi này chưa có trong danh sách. Hãy bấm 'Tạo Kỳ thi'!", true);
                                return;
                            }
                            khCu = obj.ToString();
                        }

                        if (khCu != ddlKhoaHoc.SelectedValue)
                        {
                            using (SqlCommand cmdDiem = new SqlCommand("SELECT COUNT(*) FROM THAM_GIA WHERE makythi=@ma", conn, tran))
                            {
                                cmdDiem.Parameters.AddWithValue("@ma", maKT);
                                if (Convert.ToInt32(cmdDiem.ExecuteScalar()) > 0)
                                {
                                    tran.Rollback();
                                    HienThongBao("Không thể đổi khóa học vì kỳ thi này đã có học viên được chấm điểm!", true);
                                    return;
                                }
                            }
                        }

                        using (SqlCommand cmdTrung = new SqlCommand(
                            "SELECT COUNT(*) FROM KYTHI WHERE makhoahoc=@kh AND nienkhoa=@nk AND makythi<>@ma",
                            conn, tran))
                        {
                            cmdTrung.Parameters.AddWithValue("@kh", ddlKhoaHoc.SelectedValue);
                            cmdTrung.Parameters.AddWithValue("@nk", nienKhoa);
                            cmdTrung.Parameters.AddWithValue("@ma", maKT);
                            if (Convert.ToInt32(cmdTrung.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao($"Khóa học này đã có kỳ thi khác cho {nienKhoa}!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            "UPDATE KYTHI SET nienkhoa=@nk, ngaythi=@ngay, makhoahoc=@kh WHERE makythi=@ma",
                            conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@ma", maKT);
                            cmdUpd.Parameters.AddWithValue("@nk", nienKhoa);
                            cmdUpd.Parameters.AddWithValue("@ngay", ngayThi);
                            cmdUpd.Parameters.AddWithValue("@kh", ddlKhoaHoc.SelectedValue);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi cập nhật kỳ thi", $"{maKT}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật kỳ thi. Vui lòng kiểm tra lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(MaNguoiDung, "Cập nhật kỳ thi", $"Mã KT: {maKT}");
            HienThongBao("Cập nhật kỳ thi thành công!");
            TaiDuLieu();
            TaiHocVienTheoKyThi();
            LamMoiFormKT();
        }

        protected void btnLamMoiKT_Click(object sender, EventArgs e)
        {
            LamMoiFormKT();
            TuKhoaKT = "";
            txtTimKT.Text = "";
            gvKyThi.PageIndex = 0;
            TaiDanhSachKyThi();
            pnlTB.Visible = false;
        }

        protected void gvKyThi_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ChonKT")
            {
                if (!LaQuanTriHoacNV) return;

                string ma = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM KYTHI WHERE makythi=@ma", new[] { new SqlParameter("@ma", ma) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    txtMaKT.Text = r["makythi"].ToString();
                    string maKHChon = r["makhoahoc"].ToString();
                    if (ddlKhoaHoc.Items.FindByValue(maKHChon) == null)
                    {
                        object tenKH = kncsdl.LayGiaTriDon("SELECT tenkhoahoc FROM KHOAHOC WHERE makhoahoc=@kh",
                            new[] { new SqlParameter("@kh", maKHChon) });
                        ddlKhoaHoc.Items.Add(new ListItem((tenKH?.ToString() ?? maKHChon) + " (Ngoài khung 14 ngày)", maKHChon));
                    }
                    ddlKhoaHoc.SelectedValue = maKHChon;

                    string nk = r["nienkhoa"].ToString();
                    ddlDotThi.SelectedValue = nk.Contains("Đợt 2") ? "Đợt 2" : "Đợt 1";
                    var mNam = Regex.Match(nk, @"\b(20\d{2})\b");
                    if (mNam.Success)
                    {
                        string nam = mNam.Groups[1].Value;
                        if (ddlNamThi.Items.FindByValue(nam) == null)
                            ddlNamThi.Items.Add(new ListItem(nam, nam));
                        ddlNamThi.SelectedValue = nam;
                    }

                    if (r["ngaythi"] != DBNull.Value)
                        txtNgayThi.Text = Convert.ToDateTime(r["ngaythi"]).ToString("yyyy-MM-dd");
                    btnTaoKyThi.Visible = false;
                    btnCapNhatKT.Visible = true;
                    pnlTB.Visible = false;
                }
            }
        }

        protected void btnXoaKTChinhThuc_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;

            string ma = (hfMaKTXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdTG = new SqlCommand("SELECT COUNT(*) FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE makythi=@ma", conn, tran))
                        {
                            cmdTG.Parameters.AddWithValue("@ma", ma);
                            if (Convert.ToInt32(cmdTG.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Không thể xóa kỳ thi này vì đã có học viên tham gia thi!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM KYTHI WHERE makythi=@ma", conn, tran))
                        {
                            cmdDel.Parameters.AddWithValue("@ma", ma);
                            cmdDel.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi xóa kỳ thi", $"{ma}: {ex.GetType().Name}");
                        HienThongBao("Không thể xóa kỳ thi này!", true);
                        return;
                    }
                }
            }

            hfMaKTXoa.Value = "";
            kncsdl.GhiNhatKy(MaNguoiDung, "Xóa kỳ thi", $"Mã KT: {ma}");
            HienThongBao("Đã xóa kỳ thi thành công.");
            if (gvKyThi.Rows.Count == 1 && gvKyThi.PageIndex > 0) gvKyThi.PageIndex--;
            TaiDuLieu();
            TaiHocVienTheoKyThi();
            LamMoiFormKT();
        }

        protected void btnTimKT_Click(object sender, EventArgs e)
        {
            TuKhoaKT = txtTimKT.Text.Trim();
            gvKyThi.PageIndex = 0;
            TaiDanhSachKyThi();
        }

        protected void gvKyThi_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvKyThi.PageIndex = e.NewPageIndex;
            TaiDanhSachKyThi();
        }

        protected void btnTimTG_Click(object sender, EventArgs e)
        {
            TuKhoaTG = txtTimTG.Text.Trim();
            gvThamGia.PageIndex = 0;
            TaiDanhSachThamGia();
        }

        protected void gvThamGia_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvThamGia.PageIndex = e.NewPageIndex;
            TaiDanhSachThamGia();
        }

        protected void btnThemTG_Click(object sender, EventArgs e)
        {
            if (LaHocVien) return;

            string maHV = ddlHocVien.SelectedValue;
            string maKT = ddlKyThi.SelectedValue;
            if (string.IsNullOrEmpty(maHV) || string.IsNullOrEmpty(maKT))
            {
                HienThongBao("Vui lòng chọn Kỳ thi và Học viên!", true);
                return;
            }

            if (!KiemTraQuyenGiangVienTrenBanGhi(maHV, maKT))
            {
                HienThongBao("Bạn chỉ được phép nhập điểm cho học viên thuộc lớp mình phụ trách!", true);
                return;
            }

            string lyDoKhongDuDK;
            if (!KiemTraDuDieuKienDuThi(maHV, maKT, out lyDoKhongDuDK))
            {
                HienThongBao(lyDoKhongDuDK, true);
                return;
            }

            double diemThi;
            if (!DocDiemHopLe(txtDiem.Text, out diemThi))
            {
                HienThongBao("Điểm thi phải là số từ 0 đến 10!", true);
                txtDiem.Focus();
                return;
            }

            double diemCC = TinhDiemCC(maHV, maKT);
            txtDiemCC.Text = diemCC.ToString("0.##", CultureInfo.InvariantCulture);
            double diemTB = TinhDiemTrungBinh(diemCC, diemThi);
            string ketQua = diemTB >= 5.0 ? "Đạt" : "Không đạt";
            string maTGMoi = "";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (SqlCommand cmdCheck = new SqlCommand(
                            "SELECT COUNT(*) FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@hv AND makythi=@kt",
                            conn, tran))
                        {
                            cmdCheck.Parameters.AddWithValue("@hv", maHV);
                            cmdCheck.Parameters.AddWithValue("@kt", maKT);
                            if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Học viên này đã có điểm trong kỳ thi đang chọn! Vui lòng bấm Sửa ở bảng dưới.", true);
                                return;
                            }
                        }

                        maTGMoi = SinhMaTGTrongGiaoDich(conn, tran);
                        using (SqlCommand cmdIns = new SqlCommand(
                            @"INSERT INTO THAM_GIA(matg, mahocvien, makythi, diemchuyencan, diemquatrinh, diem, ketqua) 
                              VALUES(@ma, @hv, @kt, @cc, @thi, @diem, @kq)", conn, tran))
                        {
                            cmdIns.Parameters.AddWithValue("@ma", maTGMoi);
                            cmdIns.Parameters.AddWithValue("@hv", maHV);
                            cmdIns.Parameters.AddWithValue("@kt", maKT);
                            cmdIns.Parameters.AddWithValue("@cc", diemCC);
                            cmdIns.Parameters.AddWithValue("@thi", diemThi);
                            cmdIns.Parameters.AddWithValue("@diem", diemTB);
                            cmdIns.Parameters.AddWithValue("@kq", ketQua);
                            cmdIns.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi nhập điểm thi", $"{maHV}-{maKT}: {ex.GetType().Name}");
                        HienThongBao("Không thể thêm điểm lúc này. Vui lòng kiểm tra lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(MaNguoiDung, "Nhập điểm thi", $"Mã TG: {maTGMoi} - HV {maHV} - ĐTB: {diemTB:0.0} ({ketQua})");
            HienThongBao($"Thêm điểm thành công (CC: {diemCC:0.##} | Thi: {diemThi:0.##} -> ĐTB: {diemTB:0.0} - {ketQua})!");
            gvThamGia.PageIndex = 0;
            TaiDuLieu();
            LamMoiFormTG();
        }

        protected void btnCapNhatTG_Click(object sender, EventArgs e)
        {
            if (LaHocVien) return;

            double diemThi;
            string maTG = txtMaTG.Text.Trim();
            if (string.IsNullOrWhiteSpace(maTG) || !DocDiemHopLe(txtDiem.Text, out diemThi))
            {
                HienThongBao("Vui lòng chọn bản ghi cần sửa và nhập Điểm thi từ 0 đến 10!", true);
                return;
            }

            double diemCC = 10, diemTB = 0;
            string ketQua = "";

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string maHV, maKT;
                        using (SqlCommand cmdGoc = new SqlCommand(
                            "SELECT mahocvien, makythi FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE matg=@ma",
                            conn, tran))
                        {
                            cmdGoc.Parameters.AddWithValue("@ma", maTG);
                            using (SqlDataReader rd = cmdGoc.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    HienThongBao("Mã tham gia này chưa có trong danh sách. Hãy bấm Thêm mới!", true);
                                    return;
                                }
                                maHV = rd["mahocvien"].ToString();
                                maKT = rd["makythi"].ToString();
                            }
                        }

                        if (!KiemTraQuyenGiangVienTrenBanGhi(maHV, maKT))
                        {
                            tran.Rollback();
                            HienThongBao("Bạn không có quyền sửa điểm của học viên ngoài lớp mình phụ trách!", true);
                            return;
                        }

                        diemCC = TinhDiemCC(maHV, maKT);
                        txtDiemCC.Text = diemCC.ToString("0.##", CultureInfo.InvariantCulture);
                        diemTB = TinhDiemTrungBinh(diemCC, diemThi);
                        ketQua = diemTB >= 5.0 ? "Đạt" : "Không đạt";

                        using (SqlCommand cmdCC = new SqlCommand("SELECT COUNT(*) FROM CHUNGCHI WHERE matg=@ma", conn, tran))
                        {
                            cmdCC.Parameters.AddWithValue("@ma", maTG);
                            if (Convert.ToInt32(cmdCC.ExecuteScalar()) > 0 && ketQua == "Không đạt")
                            {
                                tran.Rollback();
                                HienThongBao("Không thể sửa điểm xuống 'Không đạt' vì học viên này đã được cấp chứng chỉ!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            "UPDATE THAM_GIA SET diemchuyencan=@cc, diemquatrinh=@thi, diem=@diem, ketqua=@kq WHERE matg=@ma",
                            conn, tran))
                        {
                            cmdUpd.Parameters.AddWithValue("@cc", diemCC);
                            cmdUpd.Parameters.AddWithValue("@thi", diemThi);
                            cmdUpd.Parameters.AddWithValue("@diem", diemTB);
                            cmdUpd.Parameters.AddWithValue("@kq", ketQua);
                            cmdUpd.Parameters.AddWithValue("@ma", maTG);
                            cmdUpd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi sửa điểm thi", $"{maTG}: {ex.GetType().Name}");
                        HienThongBao("Không thể cập nhật điểm lúc này!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(MaNguoiDung, "Sửa điểm thi", $"Mã TG: {maTG} - ĐTB mới: {diemTB:0.0} ({ketQua})");
            HienThongBao($"Cập nhật điểm thành công (CC: {diemCC:0.##} | Thi: {diemThi:0.##} -> ĐTB: {diemTB:0.0} - {ketQua})!");
            TaiDuLieu();
            LamMoiFormTG();
        }

        protected void btnLamMoiTG_Click(object sender, EventArgs e)
        {
            LamMoiFormTG();
            TuKhoaTG = "";
            txtTimTG.Text = "";
            ddlLocKetQua.SelectedIndex = 0;
            gvThamGia.PageIndex = 0;
            TaiDanhSachThamGia();
            pnlTB.Visible = false;
        }

        protected void gvThamGia_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ChonTG")
            {
                if (LaHocVien) return;

                string ma = e.CommandArgument.ToString();
                DataTable dt = kncsdl.DocDuLieu("SELECT * FROM THAM_GIA WHERE matg=@ma", new[] { new SqlParameter("@ma", ma) });
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    string maHV = r["mahocvien"].ToString();
                    string maKT = r["makythi"].ToString();

                    if (!KiemTraQuyenGiangVienTrenBanGhi(maHV, maKT))
                    {
                        HienThongBao("Bạn không có quyền chỉnh sửa bản ghi này!", true);
                        return;
                    }

                    txtMaTG.Text = r["matg"].ToString();
                    if (ddlKyThi.Items.FindByValue(maKT) != null)
                        ddlKyThi.SelectedValue = maKT;
                    TaiHocVienTheoKyThi();

                    if (ddlHocVien.Items.FindByValue(maHV) != null)
                        ddlHocVien.SelectedValue = maHV;

                    double diemCC = TinhDiemCC(maHV, maKT);
                    txtDiemCC.Text = diemCC.ToString("0.##", CultureInfo.InvariantCulture);

                    double diemThiGoc = LayDiemThiGoc(r["diemquatrinh"], r["diem"], diemCC);
                    txtDiem.Text = diemThiGoc.ToString("0.##", CultureInfo.InvariantCulture);
                    btnThemTG.Visible = false;
                    btnCapNhatTG.Visible = true;
                    pnlTB.Visible = false;
                }
            }
        }

        protected void btnXoaTGChinhThuc_Click(object sender, EventArgs e)
        {
            if (LaHocVien) return;

            string ma = (hfMaTGXoa.Value ?? "").Trim();
            if (string.IsNullOrEmpty(ma)) return;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string maHV, maKT;
                        using (SqlCommand cmdGoc = new SqlCommand(
                            "SELECT mahocvien, makythi FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE matg=@ma",
                            conn, tran))
                        {
                            cmdGoc.Parameters.AddWithValue("@ma", ma);
                            using (SqlDataReader rd = cmdGoc.ExecuteReader())
                            {
                                if (!rd.Read())
                                {
                                    tran.Rollback();
                                    return;
                                }
                                maHV = rd["mahocvien"].ToString();
                                maKT = rd["makythi"].ToString();
                            }
                        }

                        if (!KiemTraQuyenGiangVienTrenBanGhi(maHV, maKT))
                        {
                            tran.Rollback();
                            HienThongBao("Bạn không có quyền xóa điểm của học viên ngoài lớp mình phụ trách!", true);
                            return;
                        }

                        using (SqlCommand cmdCC = new SqlCommand("SELECT COUNT(*) FROM CHUNGCHI WHERE matg=@ma", conn, tran))
                        {
                            cmdCC.Parameters.AddWithValue("@ma", ma);
                            if (Convert.ToInt32(cmdCC.ExecuteScalar()) > 0)
                            {
                                tran.Rollback();
                                HienThongBao("Không thể xóa điểm này vì học viên đã được cấp chứng chỉ!", true);
                                return;
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM THAM_GIA WHERE matg=@ma", conn, tran))
                        {
                            cmdDel.Parameters.AddWithValue("@ma", ma);
                            cmdDel.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi xóa điểm thi", $"{ma}: {ex.GetType().Name}");
                        HienThongBao("Không thể xóa bản ghi điểm thi này!", true);
                        return;
                    }
                }
            }

            hfMaTGXoa.Value = "";
            kncsdl.GhiNhatKy(MaNguoiDung, "Xóa điểm thi", $"Mã TG: {ma}");
            HienThongBao("Đã xóa bản ghi điểm thi thành công.");
            if (gvThamGia.Rows.Count == 1 && gvThamGia.PageIndex > 0) gvThamGia.PageIndex--;
            TaiDuLieu();
            LamMoiFormTG();
        }

        protected void btnMoNhapHangLoat_Click(object sender, EventArgs e)
        {
            if (LaHocVien) return;

            string maKT = ddlKyThi.SelectedValue;
            if (string.IsNullOrEmpty(maKT))
            {
                HienThongBao("Vui lòng chọn Kỳ thi trước!", true);
                return;
            }

            litTenKyThiHL.Text = HttpUtility.HtmlEncode(ddlKyThi.SelectedItem.Text);

            string sql = @"SELECT DISTINCT hv.mahocvien, hv.hoten, tg.diem AS DiemTBCSDL, tg.diemquatrinh AS DiemThiGocCSDL
                           FROM HOCVIEN hv
                           JOIN DANGKY dk ON hv.mahocvien = dk.mahocvien
                           JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                           JOIN KYTHI kt ON dk.makhoahoc = kt.makhoahoc
                           LEFT JOIN LOPHOC l ON dk.malop = l.malop
                           LEFT JOIN THAM_GIA tg ON tg.mahocvien = hv.mahocvien AND tg.makythi = kt.makythi
                           WHERE kt.makythi = @kt
                             AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                             AND ISNULL(dk.trangthaithanhtoan, N'') NOT IN (N'Chờ hoàn tiền', N'Đã hoàn tiền')
                             AND ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt WHERE pt.madangky = dk.madangky AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'), 0) >= kh.hocphi
                             AND (SELECT COUNT(*) FROM DIEMDANH dd WHERE dd.mahocvien = hv.mahocvien AND dd.malop = dk.malop AND dd.trangthai IN (N'Vắng phép', N'Vắng không phép')) < 3
                             AND (@isGV = 0 OR LTRIM(RTRIM(l.magiangvien)) = LTRIM(RTRIM(@user)))
                           ORDER BY hv.hoten";
            SqlParameter[] p = {
                new SqlParameter("@kt", maKT),
                new SqlParameter("@isGV", LaGiangVien ? 1 : 0),
                new SqlParameter("@user", MaNguoiDung)
            };
            DataTable dt = kncsdl.DocDuLieu(sql, p);
            dt.Columns.Add("DiemCC", typeof(string));
            dt.Columns.Add("DiemHienTai", typeof(string));

            foreach (DataRow r in dt.Rows)
            {
                string maHV = r["mahocvien"].ToString();
                double diemCC = TinhDiemCC(maHV, maKT);
                r["DiemCC"] = diemCC.ToString("0.##", CultureInfo.InvariantCulture);

                if (r["DiemTBCSDL"] != DBNull.Value || r["DiemThiGocCSDL"] != DBNull.Value)
                {
                    double diemThiGoc = LayDiemThiGoc(r["DiemThiGocCSDL"], r["DiemTBCSDL"], diemCC);
                    r["DiemHienTai"] = diemThiGoc.ToString("0.##", CultureInfo.InvariantCulture);
                }
                else
                {
                    r["DiemHienTai"] = "";
                }
            }

            gvNhapHangLoat.DataSource = dt;
            gvNhapHangLoat.DataBind();

            ScriptManager.RegisterStartupScript(this, GetType(), "showHL", "showModalNhapHangLoat();", true);
        }

        protected void btnLuuHangLoat_Click(object sender, EventArgs e)
        {
            if (LaHocVien) return;

            string maKT = ddlKyThi.SelectedValue;
            if (string.IsNullOrEmpty(maKT)) return;

            int daLuu = 0;
            int soLoi = 0;

            using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        foreach (GridViewRow row in gvNhapHangLoat.Rows)
                        {
                            string maHV = gvNhapHangLoat.DataKeys[row.RowIndex].Value.ToString();
                            if (!KiemTraQuyenGiangVienTrenBanGhi(maHV, maKT)) continue;

                            TextBox txtThi = (TextBox)row.FindControl("txtDiemThiHL");
                            if (txtThi == null) continue;
                            string rawVal = txtThi.Text.Trim();
                            if (string.IsNullOrEmpty(rawVal)) continue;

                            string lyDo;
                            if (!KiemTraDuDieuKienDuThi(maHV, maKT, out lyDo))
                            {
                                soLoi++;
                                continue;
                            }

                            double diemThi;
                            if (!DocDiemHopLe(rawVal, out diemThi))
                            {
                                soLoi++;
                                continue;
                            }

                            double diemCC = TinhDiemCC(maHV, maKT);
                            double diemTB = TinhDiemTrungBinh(diemCC, diemThi);
                            string ketQua = diemTB >= 5.0 ? "Đạt" : "Không đạt";

                            object existingMaTG;
                            using (SqlCommand cmdEx = new SqlCommand(
                                "SELECT matg FROM THAM_GIA WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien=@hv AND makythi=@kt",
                                conn, tran))
                            {
                                cmdEx.Parameters.AddWithValue("@hv", maHV);
                                cmdEx.Parameters.AddWithValue("@kt", maKT);
                                existingMaTG = cmdEx.ExecuteScalar();
                            }

                            if (existingMaTG != null && existingMaTG != DBNull.Value)
                            {
                                string maTG = existingMaTG.ToString();
                                using (SqlCommand cmdCC = new SqlCommand("SELECT COUNT(*) FROM CHUNGCHI WHERE matg=@ma", conn, tran))
                                {
                                    cmdCC.Parameters.AddWithValue("@ma", maTG);
                                    if (Convert.ToInt32(cmdCC.ExecuteScalar()) > 0 && ketQua == "Không đạt")
                                    {
                                        soLoi++;
                                        continue;
                                    }
                                }

                                using (SqlCommand cmdUpd = new SqlCommand(
                                    "UPDATE THAM_GIA SET diemchuyencan=@cc, diemquatrinh=@thi, diem=@diem, ketqua=@kq WHERE matg=@ma",
                                    conn, tran))
                                {
                                    cmdUpd.Parameters.AddWithValue("@cc", diemCC);
                                    cmdUpd.Parameters.AddWithValue("@thi", diemThi);
                                    cmdUpd.Parameters.AddWithValue("@diem", diemTB);
                                    cmdUpd.Parameters.AddWithValue("@kq", ketQua);
                                    cmdUpd.Parameters.AddWithValue("@ma", maTG);
                                    cmdUpd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                string maTGMoi = SinhMaTGTrongGiaoDich(conn, tran);
                                using (SqlCommand cmdIns = new SqlCommand(
                                    "INSERT INTO THAM_GIA(matg, mahocvien, makythi, diemchuyencan, diemquatrinh, diem, ketqua) VALUES(@ma, @hv, @kt, @cc, @thi, @diem, @kq)",
                                    conn, tran))
                                {
                                    cmdIns.Parameters.AddWithValue("@ma", maTGMoi);
                                    cmdIns.Parameters.AddWithValue("@hv", maHV);
                                    cmdIns.Parameters.AddWithValue("@kt", maKT);
                                    cmdIns.Parameters.AddWithValue("@cc", diemCC);
                                    cmdIns.Parameters.AddWithValue("@thi", diemThi);
                                    cmdIns.Parameters.AddWithValue("@diem", diemTB);
                                    cmdIns.Parameters.AddWithValue("@kq", ketQua);
                                    cmdIns.ExecuteNonQuery();
                                }
                            }
                            daLuu++;
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        kncsdl.GhiNhatKy(MaNguoiDung, "Lỗi nhập điểm hàng loạt", $"{maKT}: {ex.GetType().Name}");
                        HienThongBao("Có lỗi xảy ra khi lưu điểm hàng loạt. Vui lòng thử lại!", true);
                        return;
                    }
                }
            }

            kncsdl.GhiNhatKy(MaNguoiDung, "Nhập điểm hàng loạt", $"Kỳ thi {maKT}: Đã lưu {daLuu} học viên");

            if (soLoi > 0)
                HienThongBao($"Đã lưu {daLuu} học viên; bỏ qua {soLoi} dòng do không đủ điều kiện thi hoặc điểm không hợp lệ!", true);
            else
                HienThongBao($"Đã lưu điểm hàng loạt chính xác cho {daLuu} học viên!");

            TaiDuLieu();
            LamMoiFormTG();
        }
    }
}
