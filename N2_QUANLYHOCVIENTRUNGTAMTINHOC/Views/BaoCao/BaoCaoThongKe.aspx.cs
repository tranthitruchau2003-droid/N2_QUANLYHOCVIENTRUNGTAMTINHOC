using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.BaoCao
{
    public partial class BaoCaoThongKe : System.Web.UI.Page
    {
        public string JsonKHLabels = "[]";
        public string JsonKHSoLuong = "[]";
        public string JsonKHDoanhThu = "[]";
        public string JsonTNLabels = "[]";
        public string JsonTNDoanhThu = "[]";

        private bool LaQuanTriHoacNV
        {
            get
            {
                string q = MasterPage.ChuanHoaQuyen(Session["Quyen"]);
                return q == "Admin" || q == "NhanVien";
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV)
            {
                Response.Redirect("~/Dashboard.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                txtTimHVLoc.Text = "";
                TaiBoLocKhoaVaLop();
                TaiThangNamCoDangKy("");
                TaiNam();
                TaiGoiYTimKiem();
                TaiTatCaDuLieu();
            }
        }

        private void TaiTatCaDuLieu()
        {
            TaiDSHocVienTheoBoLoc();
            TaiThongKeKhoaHoc();
            TaiBieuDoThangNam();
        }

        private static string ThoatKyTuLike(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private static string SerializeJsonAnToan(object data)
        {
            var js = new JavaScriptSerializer();
            return js.Serialize(data)
                .Replace("'", "\\u0027")
                .Replace("<", "\\u003c")
                .Replace(">", "\\u003e");
        }

        private static string LocCongThucExcel(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            char first = value[0];
            if (first == '=' || first == '+' || first == '-' || first == '@' || first == '\t' || first == '\r')
                return "'" + value;
            return value;
        }

        private void LayKhoangThang(string ky, out int thangTu, out int thangDen, out string tenKy)
        {
            thangTu = 0;
            thangDen = 0;
            tenKy = "";
            if (string.IsNullOrEmpty(ky)) return;

            if (ky == "Q1") { thangTu = 1; thangDen = 3; tenKy = "Quý 1"; }
            else if (ky == "Q2") { thangTu = 4; thangDen = 6; tenKy = "Quý 2"; }
            else if (ky == "Q3") { thangTu = 7; thangDen = 9; tenKy = "Quý 3"; }
            else if (ky == "Q4") { thangTu = 10; thangDen = 12; tenKy = "Quý 4"; }
            else if (ky.StartsWith("M"))
            {
                int m;
                if (int.TryParse(ky.Substring(1), out m) && m >= 1 && m <= 12)
                {
                    thangTu = m;
                    thangDen = m;
                    tenKy = "Tháng " + m;
                }
            }
        }

        private void TaiBoLocKhoaVaLop()
        {
            DataTable dtKH = kncsdl.DocDuLieu("SELECT makhoahoc, tenkhoahoc FROM KHOAHOC ORDER BY tenkhoahoc");

            ddlLocKhoaHoc.DataSource = dtKH;
            ddlLocKhoaHoc.DataTextField = "tenkhoahoc";
            ddlLocKhoaHoc.DataValueField = "makhoahoc";
            ddlLocKhoaHoc.DataBind();
            ddlLocKhoaHoc.Items.Insert(0, new ListItem("-- Tất cả Khóa học --", ""));

            ddlKhoaThongKe.DataSource = dtKH;
            ddlKhoaThongKe.DataTextField = "tenkhoahoc";
            ddlKhoaThongKe.DataValueField = "makhoahoc";
            ddlKhoaThongKe.DataBind();
            ddlKhoaThongKe.Items.Insert(0, new ListItem("-- Tất cả Khóa học --", ""));

            TaiDanhSachLopTheoKhoa("");
        }

        private void TaiDanhSachLopTheoKhoa(string maKH)
        {
            string sql = "SELECT malop, tenlop FROM LOPHOC WHERE (@kh = '' OR makhoahoc = @kh) ORDER BY tenlop";
            DataTable dtLop = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kh", maKH ?? "") });
            ddlLocLopHoc.DataSource = dtLop;
            ddlLocLopHoc.DataTextField = "tenlop";
            ddlLocLopHoc.DataValueField = "malop";
            ddlLocLopHoc.DataBind();
            ddlLocLopHoc.Items.Insert(0, new ListItem("-- Tất cả Lớp học --", ""));
        }

        private void TaiThangNamCoDangKy(string maKH)
        {
            string prevVal = ddlLocThangNamHV.SelectedValue;
            string sql = @"SELECT DISTINCT YEAR(dk.ngaydangky) AS Nam, MONTH(dk.ngaydangky) AS Thang
                           FROM DANGKY dk
                           WHERE dk.ngaydangky IS NOT NULL
                             AND (@kh = '' OR dk.makhoahoc = @kh)
                           ORDER BY Nam DESC, Thang DESC";
            DataTable dt = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@kh", maKH ?? "") });
            ddlLocThangNamHV.Items.Clear();
            ddlLocThangNamHV.Items.Add(new ListItem("-- Tất cả Tháng/Năm --", ""));
            foreach (DataRow r in dt.Rows)
            {
                int nam = Convert.ToInt32(r["Nam"]);
                int thang = Convert.ToInt32(r["Thang"]);
                string val = $"{nam}-{thang:D2}";
                string text = $"Tháng {thang:D2}/{nam}";
                ddlLocThangNamHV.Items.Add(new ListItem(text, val));
            }
            if (!string.IsNullOrEmpty(prevVal) && ddlLocThangNamHV.Items.FindByValue(prevVal) != null)
                ddlLocThangNamHV.SelectedValue = prevVal;
        }

        private DataTable LayDuLieuHocVienLoc()
        {
            int namLoc = 0, thangLoc = 0;
            string tnVal = ddlLocThangNamHV.SelectedValue ?? "";
            if (tnVal.Contains("-"))
            {
                string[] parts = tnVal.Split('-');
                if (parts.Length == 2)
                {
                    int.TryParse(parts[0], out namLoc);
                    int.TryParse(parts[1], out thangLoc);
                }
            }

            // Mặc định sắp xếp theo Tên học viên A -> Z (tách từ cuối của hoten)
            string sql = @"SELECT dk.madangky, dk.ngaydangky, hv.mahocvien, hv.hoten, hv.ngaysinh, hv.gioitinh, hv.dienthoai, hv.email,
                                  kh.makhoahoc, kh.tenkhoahoc,
                                  ISNULL(l.tenlop, N'Chưa xếp lớp') AS tenlop,
                                  kh.hocphi,
                                  CASE 
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Đã hoàn tiền%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Đã hoàn tiền' THEN 0
                                      ELSE ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)
                                  END AS dadong,
                                  CASE 
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Hủy lớp%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Đã hoàn tiền' THEN 0
                                      WHEN (kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) < 0 THEN 0
                                      ELSE (kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0))
                                  END AS conno,
                                  CASE 
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Đã hoàn tiền%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Đã hoàn tiền' THEN N'Đã hoàn tiền'
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Chờ hoàn%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Chờ hoàn tiền' THEN N'Chưa hoàn tiền (Chờ duyệt)'
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Hủy lớp%' AND ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) > 0 THEN N'Chưa hoàn tiền'
                                      WHEN ISNULL(dk.trangthailop, N'') LIKE N'%Hủy lớp%' THEN N'Đã hủy lớp (0 đ)'
                                      WHEN (kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) <= 0 THEN N'Đã đóng đủ'
                                      WHEN ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) = 0 THEN N'Chưa đóng'
                                      ELSE N'Còn nợ một phần'
                                  END AS trangthaihp
                           FROM DANGKY dk
                           JOIN HOCVIEN hv ON dk.mahocvien = hv.mahocvien
                           JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                           LEFT JOIN LOPHOC l ON dk.malop = l.malop
                           LEFT JOIN PHIEUTHU pt ON dk.madangky = pt.madangky
                           WHERE (@makh = '' OR kh.makhoahoc = @makh)
                             AND (@malop = '' OR dk.malop = @malop)
                             AND (@nam = 0 OR YEAR(dk.ngaydangky) = @nam)
                             AND (@thang = 0 OR MONTH(dk.ngaydangky) = @thang)
                             AND (@kw = '' OR hv.mahocvien COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR hv.dienthoai COLLATE Latin1_General_CI_AI LIKE @kw 
                                           OR dk.madangky COLLATE Latin1_General_CI_AI LIKE @kw)
                           GROUP BY dk.madangky, dk.ngaydangky, hv.mahocvien, hv.hoten, hv.ngaysinh, hv.gioitinh, hv.dienthoai, hv.email, kh.makhoahoc, kh.tenkhoahoc, l.tenlop, kh.hocphi, dk.trangthailop, dk.trangthaithanhtoan
                           HAVING (@tt = '' 
                               OR (@tt = 'DaHoanTien' AND (ISNULL(dk.trangthailop, N'') LIKE N'%Đã hoàn tiền%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Đã hoàn tiền'))
                               OR (@tt = 'ChoHoanTien' AND (ISNULL(dk.trangthailop, N'') LIKE N'%Chờ hoàn%' OR ISNULL(dk.trangthaithanhtoan, N'') = N'Chờ hoàn tiền'))
                               OR (@tt = 'ChuaHoanTien' AND ISNULL(dk.trangthailop, N'') LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Đã hoàn tiền%' AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền' AND ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) > 0)
                               OR (@tt = 'DaHuyLop' AND ISNULL(dk.trangthailop, N'') LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Đã hoàn tiền%' AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền' AND ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) = 0)
                               OR (@tt = 'DaDongDu' AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền' AND (kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) <= 0)
                               OR (@tt = 'ConNoMotPhan' AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền' AND ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) > 0 AND (kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0)) > 0)
                               OR (@tt = 'ChuaDong' AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền' AND ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) = 0))
                           ORDER BY RIGHT(RTRIM(hv.hoten), CHARINDEX(' ', REVERSE(RTRIM(hv.hoten)) + ' ') - 1) COLLATE Vietnamese_CI_AI ASC,
                                    hv.hoten COLLATE Vietnamese_CI_AI ASC,
                                    dk.ngaydangky DESC";

            string kw = txtTimHVLoc.Text.Trim();
            SqlParameter[] p = {
                new SqlParameter("@makh", ddlLocKhoaHoc.SelectedValue ?? ""),
                new SqlParameter("@malop", ddlLocLopHoc.SelectedValue ?? ""),
                new SqlParameter("@nam", namLoc),
                new SqlParameter("@thang", thangLoc),
                new SqlParameter("@tt", ddlLocTrangThaiHP.SelectedValue ?? ""),
                new SqlParameter("@kw", string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%")
            };
            return kncsdl.DocDuLieu(sql, p);
        }

        private DataTable LayDuLieuThongKeSoLopHocVien()
        {
            string sql = @"SELECT hv.mahocvien, hv.hoten, hv.ngaysinh, hv.dienthoai, hv.email,
                                  COUNT(dk.madangky) AS solopdangky,
                                  MAX(dk.ngaydangky) AS ngaydkgannhat,
                                  ISNULL(STUFF((
                                      SELECT '; ' + ISNULL(l2.tenlop, kh2.tenkhoahoc)
                                      FROM DANGKY dk2
                                      JOIN KHOAHOC kh2 ON dk2.makhoahoc = kh2.makhoahoc
                                      LEFT JOIN LOPHOC l2 ON dk2.malop = l2.malop
                                      WHERE dk2.mahocvien = hv.mahocvien
                                        AND ISNULL(dk2.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                        AND ISNULL(dk2.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                      ORDER BY dk2.ngaydangky DESC
                                      FOR XML PATH(''), TYPE
                                  ).value('.', 'NVARCHAR(MAX)'), 1, 2, N''), N'Chưa đăng ký') AS danhsachlop,
                                  ISNULL((
                                      SELECT SUM(pt.sotienthu)
                                      FROM PHIEUTHU pt
                                      JOIN DANGKY dk3 ON pt.madangky = dk3.madangky
                                      WHERE dk3.mahocvien = hv.mahocvien
                                        AND ISNULL(dk3.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                        AND ISNULL(dk3.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                        AND pt.sotienthu > 0
                                        AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'
                                  ), 0) AS tongdadong
                           FROM HOCVIEN hv
                           LEFT JOIN DANGKY dk ON hv.mahocvien = dk.mahocvien
                                              AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                              AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                           WHERE (@kw = '' OR hv.mahocvien COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR hv.hoten COLLATE Latin1_General_CI_AI LIKE @kw
                                           OR hv.dienthoai COLLATE Latin1_General_CI_AI LIKE @kw)
                           GROUP BY hv.mahocvien, hv.hoten, hv.ngaysinh, hv.dienthoai, hv.email
                           ORDER BY RIGHT(RTRIM(hv.hoten), CHARINDEX(' ', REVERSE(RTRIM(hv.hoten)) + ' ') - 1) COLLATE Vietnamese_CI_AI ASC,
                                    hv.hoten COLLATE Vietnamese_CI_AI ASC";

            string kw = txtTimHVLoc.Text.Trim();
            return kncsdl.DocDuLieu(sql, new[] {
                new SqlParameter("@kw", string.IsNullOrEmpty(kw) ? "" : "%" + ThoatKyTuLike(kw) + "%")
            });
        }

        private void TaiDSHocVienTheoBoLoc()
        {
            gvDSHocVienLoc.DataSource = LayDuLieuHocVienLoc();
            gvDSHocVienLoc.DataBind();
        }

        protected void ddlLocKhoaHoc_SelectedIndexChanged(object sender, EventArgs e)
        {
            TaiDanhSachLopTheoKhoa(ddlLocKhoaHoc.SelectedValue);
            TaiThangNamCoDangKy(ddlLocKhoaHoc.SelectedValue);
            gvDSHocVienLoc.PageIndex = 0;
            TaiTatCaDuLieu();
        }

        protected void BoLocHocVien_Changed(object sender, EventArgs e)
        {
            gvDSHocVienLoc.PageIndex = 0;
            TaiTatCaDuLieu();
        }

        protected void gvDSHocVienLoc_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvDSHocVienLoc.PageIndex = e.NewPageIndex;
            TaiTatCaDuLieu();
        }

        private void TaiNam()
        {
            DataTable dt = kncsdl.DocDuLieu(@"SELECT DISTINCT YEAR(ngaythu) AS Nam FROM PHIEUTHU WHERE ngaythu IS NOT NULL
                                              UNION
                                              SELECT DISTINCT YEAR(ngaydangky) AS Nam FROM DANGKY WHERE ngaydangky IS NOT NULL
                                              ORDER BY Nam DESC");
            ddlNam.Items.Clear();
            ddlNamThongKe.Items.Clear();
            ddlNamThongKe.Items.Add(new ListItem("-- Tất cả Năm --", "0"));

            if (dt.Rows.Count == 0)
            {
                string namHT = DateTime.Now.Year.ToString();
                ddlNam.Items.Add(namHT);
                ddlNamThongKe.Items.Add(new ListItem("Năm " + namHT, namHT));
            }
            else
            {
                foreach (DataRow r in dt.Rows)
                {
                    if (r["Nam"] != DBNull.Value)
                    {
                        string nam = r["Nam"].ToString();
                        ddlNam.Items.Add(nam);
                        ddlNamThongKe.Items.Add(new ListItem("Năm " + nam, nam));
                    }
                }
            }
        }

        private void TaiGoiYTimKiem()
        {
            DataTable dt = kncsdl.DocDuLieu("SELECT TOP 50 mahocvien, hoten, dienthoai FROM HOCVIEN ORDER BY mahocvien DESC");
            StringBuilder sb = new StringBuilder();
            foreach (DataRow r in dt.Rows)
            {
                string ma = Convert.ToString(r["mahocvien"])?.Trim() ?? "";
                string ten = Convert.ToString(r["hoten"])?.Trim() ?? "";
                string sdt = Convert.ToString(r["dienthoai"])?.Trim() ?? "";
                sb.AppendFormat(
                    "<button type=\"button\" class=\"list-group-item list-group-item-action py-2 px-2 small goi-y-item text-start\" data-value=\"{0}\"><strong>{1}</strong> - {2} ({3})</button>",
                    HttpUtility.HtmlAttributeEncode(ma),
                    HttpUtility.HtmlEncode(ma),
                    HttpUtility.HtmlEncode(ten),
                    HttpUtility.HtmlEncode(sdt));
            }
            litGoiY.Text = sb.ToString();
        }

        private DataTable LayDuLieuThongKeKhoaHoc()
        {
            int nam;
            if (!int.TryParse(ddlNamThongKe.SelectedValue, out nam) || nam < 0) nam = 0;
            string maKH = ddlKhoaThongKe.SelectedValue ?? "";

            int thangTu, thangDen;
            string tenKy;
            LayKhoangThang(ddlKyThongKe.SelectedValue, out thangTu, out thangDen, out tenKy);

            string sql = @"SELECT kh.makhoahoc, kh.tenkhoahoc,
                                  (SELECT COUNT(*) FROM DANGKY dk 
                                   WHERE dk.makhoahoc = kh.makhoahoc 
                                     AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%' 
                                     AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                     AND (@nam = 0 OR YEAR(dk.ngaydangky) = @nam)
                                     AND (@thangTu = 0 OR (MONTH(dk.ngaydangky) BETWEEN @thangTu AND @thangDen))) AS soluongdk,
                                  ISNULL((SELECT SUM(pt.sotienthu) FROM PHIEUTHU pt 
                                          JOIN DANGKY dk2 ON pt.madangky = dk2.madangky 
                                          WHERE dk2.makhoahoc = kh.makhoahoc 
                                            AND ISNULL(dk2.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                            AND ISNULL(dk2.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                            AND (@nam = 0 OR YEAR(pt.ngaythu) = @nam)
                                            AND (@thangTu = 0 OR (MONTH(pt.ngaythu) BETWEEN @thangTu AND @thangDen))
                                            AND pt.sotienthu > 0
                                            AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'
                                            AND ISNULL(pt.phuongthucthanhtoan, N'') <> N'Hoàn tiền học phí'), 0) AS tongthucthu
                           FROM KHOAHOC kh
                           WHERE (@makh = '' OR kh.makhoahoc = @makh)
                           ORDER BY kh.makhoahoc";

            SqlParameter[] p = {
                new SqlParameter("@nam", nam),
                new SqlParameter("@thangTu", thangTu),
                new SqlParameter("@thangDen", thangDen),
                new SqlParameter("@makh", maKH)
            };
            return kncsdl.DocDuLieu(sql, p);
        }

        private decimal LayTongCongNoTheoKy(int nam, int thangTu, int thangDen, string maKH)
        {
            string sql = @"SELECT ISNULL(SUM(CASE WHEN t.conno > 0 THEN t.conno ELSE 0 END), 0) AS TongNo
                           FROM (
                               SELECT kh.hocphi - ISNULL(SUM(CASE WHEN pt.sotienthu > 0 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%' THEN pt.sotienthu ELSE 0 END), 0) AS conno
                               FROM DANGKY dk
                               JOIN KHOAHOC kh ON dk.makhoahoc = kh.makhoahoc
                               LEFT JOIN PHIEUTHU pt ON dk.madangky = pt.madangky
                               WHERE ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                 AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                 AND (@makh = '' OR kh.makhoahoc = @makh)
                                 AND (@nam = 0 OR YEAR(dk.ngaydangky) = @nam)
                                 AND (@thangTu = 0 OR (MONTH(dk.ngaydangky) BETWEEN @thangTu AND @thangDen))
                               GROUP BY dk.madangky, kh.hocphi
                           ) t";

            DataTable dt = kncsdl.DocDuLieu(sql, new[] {
                new SqlParameter("@nam", nam),
                new SqlParameter("@thangTu", thangTu),
                new SqlParameter("@thangDen", thangDen),
                new SqlParameter("@makh", maKH ?? "")
            });
            return (dt.Rows.Count > 0 && dt.Rows[0]["TongNo"] != DBNull.Value) ? Convert.ToDecimal(dt.Rows[0]["TongNo"]) : 0;
        }

        private void TaiThongKeKhoaHoc()
        {
            int nam;
            if (!int.TryParse(ddlNamThongKe.SelectedValue, out nam) || nam < 0) nam = 0;
            int thangTu, thangDen;
            string tenKy;
            LayKhoangThang(ddlKyThongKe.SelectedValue, out thangTu, out thangDen, out tenKy);

            DataTable dt = LayDuLieuThongKeKhoaHoc();
            gvThongKeKH.DataSource = dt;
            gvThongKeKH.DataBind();

            int tongDK = 0;
            decimal tongThu = 0;
            foreach (DataRow r in dt.Rows)
            {
                tongDK += Convert.ToInt32(r["soluongdk"]);
                tongThu += Convert.ToDecimal(r["tongthucthu"]);
            }

            // Giữ đúng căn giữa (text-center) và căn phải (text-end) để thẳng hàng với cột trên
            if (dt.Rows.Count > 0 && gvThongKeKH.FooterRow != null)
            {
                gvThongKeKH.FooterRow.CssClass = "table-light fw-bold";
                gvThongKeKH.FooterRow.Cells[1].Text = "TỔNG CỘNG:";
                gvThongKeKH.FooterRow.Cells[2].Text = tongDK.ToString("N0");
                gvThongKeKH.FooterRow.Cells[2].CssClass = "fw-bold text-primary text-center";
                gvThongKeKH.FooterRow.Cells[3].Text = tongThu.ToString("N0") + " đ";
                gvThongKeKH.FooterRow.Cells[3].CssClass = "fw-bold text-success text-end text-nowrap";
            }

            string nhanNam = nam == 0 ? "Tất cả năm" : "Năm " + nam;
            litKyDangXem.Text = string.IsNullOrEmpty(tenKy) ? nhanNam : (tenKy + " - " + nhanNam);
            litTongDK.Text = tongDK.ToString("N0") + " lượt";
            litTongThu.Text = tongThu.ToString("N0") + " đ";
            decimal tongNo = LayTongCongNoTheoKy(nam, thangTu, thangDen, ddlKhoaThongKe.SelectedValue);
            litTongNo.Text = tongNo.ToString("N0") + " đ";

            var labels = new List<string>();
            var soLuong = new List<int>();
            var doanhThu = new List<decimal>();

            foreach (DataRow r in dt.Rows)
            {
                labels.Add(r["makhoahoc"].ToString());
                soLuong.Add(Convert.ToInt32(r["soluongdk"]));
                doanhThu.Add(Convert.ToDecimal(r["tongthucthu"]));
            }

            JsonKHLabels = SerializeJsonAnToan(labels);
            JsonKHSoLuong = SerializeJsonAnToan(soLuong);
            JsonKHDoanhThu = SerializeJsonAnToan(doanhThu);
        }

        protected void BoLocThongKe_Changed(object sender, EventArgs e)
        {
            TaiTatCaDuLieu();
        }

        private void TaiBieuDoThangNam()
        {
            string cheDo = ddlCheDoBieuDo.SelectedValue ?? "Thang";
            ddlNam.Visible = (cheDo != "Nam");

            int nam;
            if (!int.TryParse(ddlNam.SelectedValue, out nam) || nam <= 0)
                nam = DateTime.Now.Year;

            var labels = new List<string>();
            var doanhThu = new List<decimal>();

            if (cheDo == "Nam")
            {
                string sql = @"SELECT YEAR(pt.ngaythu) AS Nam, ISNULL(SUM(pt.sotienthu), 0) AS TongTien
                               FROM PHIEUTHU pt
                               JOIN DANGKY dk ON pt.madangky = dk.madangky
                               WHERE pt.ngaythu IS NOT NULL
                                 AND pt.sotienthu > 0
                                 AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                 AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'
                                 AND ISNULL(pt.phuongthucthanhtoan, N'') <> N'Hoàn tiền học phí'
                               GROUP BY YEAR(pt.ngaythu)
                               ORDER BY Nam";
                DataTable dt = kncsdl.DocDuLieu(sql);
                foreach (DataRow r in dt.Rows)
                {
                    labels.Add("Năm " + r["Nam"]);
                    doanhThu.Add(Convert.ToDecimal(r["TongTien"]));
                }
            }
            else if (cheDo == "Quy")
            {
                string sql = @"SELECT DATEPART(QUARTER, pt.ngaythu) AS Quy, ISNULL(SUM(pt.sotienthu), 0) AS TongTien
                               FROM PHIEUTHU pt
                               JOIN DANGKY dk ON pt.madangky = dk.madangky
                               WHERE YEAR(pt.ngaythu) = @nam
                                 AND pt.sotienthu > 0
                                 AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                 AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'
                                 AND ISNULL(pt.phuongthucthanhtoan, N'') <> N'Hoàn tiền học phí'
                               GROUP BY DATEPART(QUARTER, pt.ngaythu)
                               ORDER BY Quy";
                DataTable dt = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@nam", nam) });
                decimal[] tienTheoQuy = new decimal[5];
                foreach (DataRow r in dt.Rows)
                {
                    int q = Convert.ToInt32(r["Quy"]);
                    if (q >= 1 && q <= 4) tienTheoQuy[q] = Convert.ToDecimal(r["TongTien"]);
                }
                for (int q = 1; q <= 4; q++)
                {
                    labels.Add("Quý " + q + "/" + nam);
                    doanhThu.Add(tienTheoQuy[q]);
                }
            }
            else
            {
                string sql = @"SELECT MONTH(pt.ngaythu) AS Thang, ISNULL(SUM(pt.sotienthu), 0) AS TongTien
                               FROM PHIEUTHU pt
                               JOIN DANGKY dk ON pt.madangky = dk.madangky
                               WHERE YEAR(pt.ngaythu) = @nam
                                 AND pt.sotienthu > 0
                                 AND ISNULL(dk.trangthailop, N'') NOT LIKE N'%Hủy lớp%'
                                 AND ISNULL(dk.trangthaithanhtoan, N'') <> N'Đã hoàn tiền'
                                 AND ISNULL(pt.noidungthu, N'') NOT LIKE N'Chờ xác nhận%'
                                 AND ISNULL(pt.phuongthucthanhtoan, N'') <> N'Hoàn tiền học phí'
                               GROUP BY MONTH(pt.ngaythu)
                               ORDER BY Thang";
                DataTable dt = kncsdl.DocDuLieu(sql, new[] { new SqlParameter("@nam", nam) });
                decimal[] tienTheoThang = new decimal[13];
                foreach (DataRow r in dt.Rows)
                {
                    int t = Convert.ToInt32(r["Thang"]);
                    if (t >= 1 && t <= 12) tienTheoThang[t] = Convert.ToDecimal(r["TongTien"]);
                }
                for (int m = 1; m <= 12; m++)
                {
                    labels.Add("T" + m + "/" + nam);
                    doanhThu.Add(tienTheoThang[m]);
                }
            }

            JsonTNLabels = SerializeJsonAnToan(labels);
            JsonTNDoanhThu = SerializeJsonAnToan(doanhThu);
        }

        protected void ddlNam_SelectedIndexChanged(object sender, EventArgs e)
        {
            TaiTatCaDuLieu();
        }

        protected void btnXuatDSHocVien_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;
            DataTable dt = LayDuLieuHocVienLoc();

            string tenLopChon = !string.IsNullOrEmpty(ddlLocLopHoc.SelectedValue)
                ? " - LỚP " + ddlLocLopHoc.SelectedItem.Text.ToUpper()
                : "";
            string tenFile = !string.IsNullOrEmpty(ddlLocLopHoc.SelectedValue)
                ? $"DanhSach_HocVien_{ddlLocLopHoc.SelectedValue}_{DateTime.Now:yyyyMMdd_HHmm}"
                : $"DanhSach_HocVien_HocPhi_{DateTime.Now:yyyyMMdd_HHmm}";

            XuatFileExcel(dt, tenFile,
                $"DANH SÁCH HỌC VIÊN THEO KHÓA, LỚP & TÌNH TRẠNG HỌC PHÍ{tenLopChon}",
                new[] { "Mã ĐK", "Ngày ĐK", "Mã HV", "Họ và tên", "Ngày sinh", "Giới tính", "Điện thoại", "Khóa học", "Lớp học", "Tổng học phí", "Đã đóng", "Còn nợ", "Trạng thái" },
                new[] { "madangky", "ngaydangky", "mahocvien", "hoten", "ngaysinh", "gioitinh", "dienthoai", "tenkhoahoc", "tenlop", "hocphi", "dadong", "conno", "trangthaihp" });
        }

        protected void btnXuatThongKeSoLopHV_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;
            DataTable dt = LayDuLieuThongKeSoLopHocVien();

            XuatFileExcel(dt, $"ThongKe_SoLop_HocVien_{DateTime.Now:yyyyMMdd_HHmm}",
                "THỐNG KÊ SỐ LỚP ĐÃ ĐĂNG KÝ CỦA TỪNG HỌC VIÊN",
                new[] { "Mã HV", "Họ và tên", "Ngày sinh", "Điện thoại", "Email", "Số lớp đã ĐK", "Ngày ĐK gần nhất", "Danh sách lớp đã đăng ký", "Tổng thực đóng (VNĐ)" },
                new[] { "mahocvien", "hoten", "ngaysinh", "dienthoai", "email", "solopdangky", "ngaydkgannhat", "danhsachlop", "tongdadong" });
        }

        protected void btnXuatExcel_Click(object sender, EventArgs e)
        {
            if (!LaQuanTriHoacNV) return;
            DataTable dt = LayDuLieuThongKeKhoaHoc();
            int thangTu, thangDen;
            string tenKy;
            LayKhoangThang(ddlKyThongKe.SelectedValue, out thangTu, out thangDen, out tenKy);

            string namText = ddlNamThongKe.SelectedValue == "0" ? "TatCaNam" : "Nam" + ddlNamThongKe.SelectedValue;
            string kyText = string.IsNullOrEmpty(ddlKyThongKe.SelectedValue) ? "CaNam" : ddlKyThongKe.SelectedValue;
            string moTaKy = string.IsNullOrEmpty(tenKy) ? "" : (tenKy.ToUpper() + " - ");
            string moTaNam = ddlNamThongKe.SelectedValue == "0" ? "TẤT CẢ CÁC NĂM" : ("NĂM " + ddlNamThongKe.SelectedValue);

            XuatFileExcel(dt, $"ThongKe_KhoaHoc_{kyText}_{namText}_{DateTime.Now:yyyyMMdd}",
                $"THỐNG KÊ SỐ LƯỢNG HỌC VIÊN & DOANH THU ({moTaKy}{moTaNam})",
                new[] { "Mã KH", "Tên khóa học", "Số lượng ĐK", "Tổng thực thu (VNĐ)" },
                new[] { "makhoahoc", "tenkhoahoc", "soluongdk", "tongthucthu" });
        }

        private void XuatFileExcel(DataTable dt, string fileName, string tieuDe, string[] headers, string[] columns)
        {
            if (dt == null) return;
            string safeFileName = Regex.Replace(fileName ?? "BaoCao", @"[^a-zA-Z0-9_\-]", "");
            if (string.IsNullOrEmpty(safeFileName)) safeFileName = "BaoCao";

            Response.Clear();
            Response.Buffer = true;
            Response.AddHeader("content-disposition", "attachment;filename=" + safeFileName + ".xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.ms-excel";
            Response.ContentEncoding = Encoding.UTF8;
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());

            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'></head><body>");
            sb.AppendFormat("<h3 style='color:#0755A6;font-family:Arial;'>{0}</h3>", HttpUtility.HtmlEncode(tieuDe));
            sb.AppendFormat("<p style='font-family:Arial;font-size:12px;'>Ngày xuất báo cáo: {0:dd/MM/yyyy HH:mm} | Tổng số dòng: {1}</p>", DateTime.Now, dt.Rows.Count);
            sb.Append("<table border='1' style='border-collapse:collapse;font-family:Arial;font-size:13px;'>");
            sb.Append("<tr style='background-color:#1677D2;color:white;font-weight:bold;'>");
            foreach (string h in headers)
                sb.AppendFormat("<th style='padding:6px 10px;'>{0}</th>", HttpUtility.HtmlEncode(h));
            sb.Append("</tr>");

            foreach (DataRow r in dt.Rows)
            {
                sb.Append("<tr>");
                foreach (string col in columns)
                {
                    object val = r[col];
                    if (val == null || val == DBNull.Value)
                    {
                        sb.Append("<td style='padding:5px 8px;'></td>");
                    }
                    else if (val is DateTime dtVal)
                    {
                        sb.AppendFormat("<td style='padding:5px 8px;text-align:center;mso-number-format:\"\\@\";'>{0:dd/MM/yyyy}</td>", dtVal);
                    }
                    else if (val is decimal || val is double || val is int || val is long)
                    {
                        sb.AppendFormat("<td style='padding:5px 8px;text-align:right;'>{0:N0}</td>", val);
                    }
                    else
                    {
                        sb.AppendFormat("<td style='padding:5px 8px;mso-number-format:\"\\@\";'>{0}</td>",
                            HttpUtility.HtmlEncode(LocCongThucExcel(val.ToString())));
                    }
                }
                sb.Append("</tr>");
            }
            sb.Append("</table></body></html>");

            Response.Output.Write(sb.ToString());
            Response.Flush();
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
