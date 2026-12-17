using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC
{
    public partial class Login : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                pnlLoi.Visible = false;
                pnlLoiDK.Visible = false;
            }
            else if (Session["TenDangNhap"] != null)
            {
                ChuyenHuongTheoQuyen(Session["Quyen"]?.ToString(), dungServerRedirect: true);
            }
        }

        private string LayDuongDanTheoQuyen(string rawQuyen)
        {
            string q = MasterPage.ChuanHoaQuyen(rawQuyen);
            if (q == "GiangVien") return "~/Views/LopHoc/QuanLyLopHoc.aspx";
            if (q == "HocVien") return "~/Views/DangKy/QuanLyDangKy.aspx";
            return "~/Dashboard.aspx";
        }

        private void ChuyenHuongTheoQuyen(string rawQuyen, bool dungServerRedirect = false)
        {
            string url = LayDuongDanTheoQuyen(rawQuyen);
            if (dungServerRedirect)
            {
                Response.Redirect(url, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ScriptManager.RegisterStartupScript(this, GetType(), "redirect",
                $"window.location.href = '{HttpUtility.JavaScriptStringEncode(ResolveUrl(url))}';", true);
        }

        protected void btnDangNhap_Click(object sender, EventArgs e)
        {
            string u = txtTaiKhoan.Text.Trim();
            string p = txtMatKhau.Text.Trim();
            if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
            {
                HienLoi("Nhập đầy đủ Tên đăng nhập và Mật khẩu!");
                return;
            }
            if (u.Length > 100 || p.Length > 100)
            {
                HienLoi("Tên đăng nhập hoặc mật khẩu không chính xác!");
                return;
            }


            string ip = Request.UserHostAddress ?? "unknown";
            string cacheKey = "LoginFail_" + u.ToLowerInvariant() + "_" + ip;
            string ipKey = "LoginFailIP_" + ip;

            int soLanSai = HttpRuntime.Cache[cacheKey] != null ? (int)HttpRuntime.Cache[cacheKey] : 0;
            int soLanSaiIP = HttpRuntime.Cache[ipKey] != null ? (int)HttpRuntime.Cache[ipKey] : 0;

            if (soLanSai >= 5)
            {
                HienLoi("Tài khoản tạm khóa 5 phút do nhập sai mật khẩu quá 5 lần!");
                return;
            }
            if (soLanSaiIP >= 20)
            {
                HienLoi("Thiết bị tạm khóa đăng nhập 5 phút do thử sai quá nhiều lần!");
                return;
            }

            try
            {
                // 1. Kiểm tra Admin / Nhân viên (Phân biệt chính xác chữ HOA / thường)
                DataTable dtAdmin = kncsdl.DocDuLieu(
                    "SELECT * FROM TAIKHOAN WHERE tendangnhap=@u AND trangthai=1",
                    new[] { new SqlParameter("@u", u) });

                foreach (DataRow rAdmin in dtAdmin.Rows)
                {
                    string userDB = rAdmin["tendangnhap"]?.ToString().Trim() ?? "";
                    if (!string.Equals(userDB, u, StringComparison.Ordinal)) continue;

                    string mkDB = rAdmin["matkhau"]?.ToString() ?? "";
                    if (MasterPage.KiemTraMatKhau(p, mkDB))
                    {
                        HttpRuntime.Cache.Remove(cacheKey);
                        string quyen = MasterPage.ChuanHoaQuyen(rAdmin["quyen"]);
                        if (string.IsNullOrEmpty(quyen)) quyen = "NhanVien";

                        Session.Clear();
                        Session["TenDangNhap"] = userDB;
                        Session["HoTen"] = rAdmin["hoten"]?.ToString() ?? "";
                        Session["Quyen"] = quyen;
                        kncsdl.GhiNhatKy(userDB, "Đăng nhập hệ thống", $"Đăng nhập quyền {quyen} từ IP {ip}");
                        ChuyenHuongTheoQuyen(quyen);
                        return;
                    }
                }

                // 2. Kiểm tra Giảng viên
                DataTable dtGV = kncsdl.DocDuLieu(
                    "SELECT * FROM GIANGVIEN WHERE LTRIM(RTRIM(dienthoai))=@u",
                    new[] { new SqlParameter("@u", u) });

                foreach (DataRow rGV in dtGV.Rows)
                {
                    string sdtGV = rGV["dienthoai"]?.ToString().Trim() ?? "";
                    string mkDB = rGV["matkhau"] != DBNull.Value ? rGV["matkhau"].ToString().Trim() : "";
                    string mkHieuLuc = string.IsNullOrEmpty(mkDB) ? sdtGV : mkDB;

                    if (!string.IsNullOrEmpty(mkHieuLuc) && MasterPage.KiemTraMatKhau(p, mkHieuLuc))
                    {
                        HttpRuntime.Cache.Remove(cacheKey);
                        string maGV = rGV["magiangvien"].ToString();
                        bool canDoiMKLanDau = string.IsNullOrEmpty(mkDB) || MasterPage.KiemTraMatKhau(sdtGV, mkDB);

                        Session.Clear();
                        Session["TenDangNhap"] = maGV;
                        Session["HoTen"] = rGV["hoten"]?.ToString() ?? "";
                        Session["Quyen"] = "GiangVien";
                        if (canDoiMKLanDau) Session["BatBuocDoiMK"] = true;

                        kncsdl.GhiNhatKy(maGV, "Đăng nhập hệ thống", $"Giảng viên đăng nhập từ IP {ip}");
                        ChuyenHuongTheoQuyen("GiangVien");
                        return;
                    }
                }

                // 3. Kiểm tra Học viên (duyệt toàn bộ bản ghi khớp thay vì chỉ Rows[0])
                DataTable dtHV = kncsdl.DocDuLieu(
                    "SELECT * FROM HOCVIEN WHERE mahocvien=@u OR LTRIM(RTRIM(dienthoai))=@u OR (@u <> '' AND LOWER(LTRIM(RTRIM(ISNULL(email,''))))=LOWER(@u))",
                    new[] { new SqlParameter("@u", u) });

                foreach (DataRow rHV in dtHV.Rows)
                {
                    string maHVDB = rHV["mahocvien"]?.ToString().Trim() ?? "";
                    string sdtHV = rHV["dienthoai"]?.ToString().Trim() ?? "";
                    string emailHV = rHV["email"]?.ToString().Trim() ?? "";

                    bool khopTaiKhoanHV = string.Equals(maHVDB, u, StringComparison.Ordinal)
                                       || string.Equals(sdtHV, u, StringComparison.Ordinal)
                                       || (!string.IsNullOrEmpty(emailHV) && string.Equals(emailHV, u, StringComparison.OrdinalIgnoreCase));

                    if (!khopTaiKhoanHV) continue;

                    string mkDB = rHV["matkhau"] != DBNull.Value ? rHV["matkhau"].ToString().Trim() : "";
                    string mkHieuLuc = string.IsNullOrEmpty(mkDB) ? sdtHV : mkDB;

                    if (!string.IsNullOrEmpty(mkHieuLuc) && MasterPage.KiemTraMatKhau(p, mkHieuLuc))
                    {
                        HttpRuntime.Cache.Remove(cacheKey);
                        bool canDoiMKLanDau = string.IsNullOrEmpty(mkDB) || (!string.IsNullOrEmpty(sdtHV) && MasterPage.KiemTraMatKhau(sdtHV, mkDB));

                        Session.Clear();
                        Session["TenDangNhap"] = maHVDB;
                        Session["HoTen"] = rHV["hoten"]?.ToString() ?? "";
                        Session["Quyen"] = "HocVien";
                        if (canDoiMKLanDau) Session["BatBuocDoiMK"] = true;

                        kncsdl.GhiNhatKy(maHVDB, "Đăng nhập hệ thống", $"Học viên đăng nhập từ IP {ip}");
                        ChuyenHuongTheoQuyen("HocVien");
                        return;
                    }
                }

                HttpRuntime.Cache.Insert(cacheKey, soLanSai + 1, null, DateTime.Now.AddMinutes(5), Cache.NoSlidingExpiration);
                HttpRuntime.Cache.Insert(ipKey, soLanSaiIP + 1, null, DateTime.Now.AddMinutes(5), Cache.NoSlidingExpiration);
                HienLoi("Tên đăng nhập hoặc mật khẩu không chính xác!");
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy("System", "Lỗi đăng nhập", $"IP {ip}: {ex.GetType().Name}");
                HienLoi("Không thể kết nối cơ sở dữ liệu. Vui lòng thử lại sau!");
            }
        }

        protected void btnDangKyTK_Click(object sender, EventArgs e)
        {
            string ip = Request.UserHostAddress ?? "unknown";
            string regIpKey = "RegisterIP_" + ip;
            int soLanDK = HttpRuntime.Cache[regIpKey] != null ? (int)HttpRuntime.Cache[regIpKey] : 0;
            if (soLanDK >= 10)
            {
                HienLoiDKModal("Bạn thao tác đăng ký quá nhiều lần. Vui lòng thử lại sau 10 phút!");
                return;
            }

            string hoTen = txtDKHoTen.Text.Trim();
            string sdt = txtDKDienThoai.Text.Trim();
            string email = txtDKEmail.Text.Trim();
            string diaChi = txtDKDiaChi.Text.Trim();
            string matKhau = txtDKMatKhau.Text.Trim();
            string matKhauXN = txtDKMatKhauXN.Text.Trim();
            string gioiTinh = ddlDKGioiTinh.SelectedValue == "Nữ" ? "Nữ" : "Nam";

            if (string.IsNullOrEmpty(hoTen) || hoTen.Length > 100)
            {
                HienLoiDKModal("Vui lòng nhập Họ và tên hợp lệ (tối đa 100 ký tự)!");
                return;
            }
            if (string.IsNullOrEmpty(sdt) || !Regex.IsMatch(sdt, @"^0\d{9}$"))
            {
                HienLoiDKModal("Số điện thoại không hợp lệ (phải gồm 10 chữ số và bắt đầu bằng số 0)!");
                return;
            }
            if (string.IsNullOrEmpty(matKhau) || matKhau.Contains(" ") || matKhau.Length < 6 || matKhau.Length > 50)
            {
                HienLoiDKModal("Mật khẩu phải từ 6 đến 50 ký tự và không chứa khoảng trắng!");
                return;
            }
            if (matKhau == sdt)
            {
                HienLoiDKModal("Mật khẩu đăng ký không được trùng với Số điện thoại!");
                return;
            }
            if (matKhau != matKhauXN)
            {
                HienLoiDKModal("Xác nhận mật khẩu không khớp!");
                return;
            }
            if (!string.IsNullOrEmpty(email) && (email.Length > 100 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")))
            {
                HienLoiDKModal("Email không hợp lệ hoặc vượt quá 100 ký tự!");
                return;
            }
            if (diaChi.Length > 255)
            {
                HienLoiDKModal("Địa chỉ không được vượt quá 255 ký tự!");
                return;
            }
            if (hoTen.IndexOfAny(new[] { '<', '>' }) >= 0 || diaChi.IndexOfAny(new[] { '<', '>' }) >= 0)
            {
                HienLoiDKModal("Họ tên và Địa chỉ không được chứa ký tự đặc biệt (< hoặc >)!");
                return;
            }

            object ngaySinhParam = DBNull.Value;
            if (!string.IsNullOrEmpty(txtDKNgaySinh.Text))
            {
                DateTime ns;
                if (!DateTime.TryParse(txtDKNgaySinh.Text, out ns) || ns > DateTime.Today.AddYears(-5) || ns.Year < 1940)
                {
                    HienLoiDKModal("Ngày sinh không hợp lệ (học viên phải từ 5 tuổi trở lên)!");
                    return;
                }
                ngaySinhParam = ns;
            }

            try
            {
                string maHV;
                using (SqlConnection conn = new SqlConnection(kncsdl.ChuoiKetNoi))
                {
                    conn.Open();
                    using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            using (SqlCommand cmdCheck = new SqlCommand(
                                "SELECT COUNT(*) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE dienthoai=@dt OR (@em <> '' AND LOWER(LTRIM(RTRIM(ISNULL(email,'')))) = LOWER(@em))",
                                conn, tran))
                            {
                                cmdCheck.Parameters.AddWithValue("@dt", sdt);
                                cmdCheck.Parameters.AddWithValue("@em", email);
                                if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                                {
                                    tran.Rollback();
                                    HienLoiDKModal("Số điện thoại hoặc Email này đã được đăng ký trong hệ thống!");
                                    return;
                                }
                            }

                            int soLuong;
                            using (SqlCommand cmdMax = new SqlCommand(
                                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(mahocvien, 3, 10) AS INT)), 0) FROM HOCVIEN WITH (UPDLOCK, HOLDLOCK) WHERE mahocvien LIKE 'HV[0-9]%'",
                                conn, tran))
                            {
                                soLuong = Convert.ToInt32(cmdMax.ExecuteScalar()) + 1;
                            }

                            maHV = "HV" + soLuong.ToString("D2");
                            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM HOCVIEN WHERE mahocvien=@ma", conn, tran))
                            {
                                cmdDup.Parameters.Add("@ma", SqlDbType.VarChar, 20).Value = maHV;
                                while (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                                {
                                    maHV = "HV" + (++soLuong).ToString("D2");
                                    cmdDup.Parameters["@ma"].Value = maHV;
                                }
                            }

                            string sql = "INSERT INTO HOCVIEN(mahocvien, hoten, ngaysinh, gioitinh, dienthoai, email, diachi, matkhau) VALUES(@ma, @ten, @ns, @gt, @dt, @em, @dc, @mk)";
                            using (SqlCommand cmdIns = new SqlCommand(sql, conn, tran))
                            {
                                cmdIns.Parameters.AddWithValue("@ma", maHV);
                                cmdIns.Parameters.AddWithValue("@ten", hoTen);
                                cmdIns.Parameters.AddWithValue("@ns", ngaySinhParam);
                                cmdIns.Parameters.AddWithValue("@gt", gioiTinh);
                                cmdIns.Parameters.AddWithValue("@dt", sdt);
                                cmdIns.Parameters.AddWithValue("@em", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                                cmdIns.Parameters.AddWithValue("@dc", diaChi);
                                cmdIns.Parameters.AddWithValue("@mk", MasterPage.BamMatKhau(matKhau));
                                cmdIns.ExecuteNonQuery();
                            }

                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }

                HttpRuntime.Cache.Insert(regIpKey, soLanDK + 1, null, DateTime.Now.AddMinutes(10), Cache.NoSlidingExpiration);

                Session.Clear();
                Session["TenDangNhap"] = maHV;
                Session["HoTen"] = hoTen;
                Session["Quyen"] = "HocVien";
                kncsdl.GhiNhatKy(maHV, "Tự đăng ký tài khoản", $"Học viên {hoTen} tự tạo tài khoản từ IP {ip}");

                ChuyenHuongTheoQuyen("HocVien");
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy("System", "Lỗi tự đăng ký", $"IP {ip}: {ex.GetType().Name}");
                HienLoiDKModal("Không thể tạo tài khoản lúc này. Vui lòng kiểm tra lại thông tin!");
            }
        }

        private void HienLoiDKModal(string msg)
        {
            pnlLoiDK.Visible = true;
            litLoiDK.Text = HttpUtility.HtmlEncode(msg);
            string script = @"
                var modalEl = document.getElementById('modalDangKy');
                if (modalEl && window.bootstrap) {
                    window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
                }
            ";
            ScriptManager.RegisterStartupScript(this, GetType(), "reopen_dk", script, true);
        }

        private void HienLoi(string msg)
        {
            pnlLoi.Visible = true;
            litLoi.Text = HttpUtility.HtmlEncode(msg);
        }
    }
}
