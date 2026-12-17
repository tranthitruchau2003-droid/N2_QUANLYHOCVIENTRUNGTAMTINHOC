using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC
{
    public partial class MasterPage : System.Web.UI.MasterPage
    {
        private const int PBKDF2_ITERATIONS = 100000;
        private const int SALT_SIZE = 16;
        private const int HASH_SIZE = 32;

        public static string ChuanHoaQuyen(object rawQuyen)
        {
            string q = rawQuyen?.ToString().Trim() ?? "";
            if (q.Equals("Admin", StringComparison.OrdinalIgnoreCase) || q.Equals("Quản trị viên", StringComparison.OrdinalIgnoreCase))
                return "Admin";
            if (q.Equals("NhanVien", StringComparison.OrdinalIgnoreCase) || q.Equals("Nhân viên", StringComparison.OrdinalIgnoreCase) || q.Equals("GiaoVu", StringComparison.OrdinalIgnoreCase))
                return "NhanVien";
            if (q.Equals("GiangVien", StringComparison.OrdinalIgnoreCase) || q.Equals("Giảng viên", StringComparison.OrdinalIgnoreCase))
                return "GiangVien";
            if (q.Equals("HocVien", StringComparison.OrdinalIgnoreCase) || q.Equals("Học viên", StringComparison.OrdinalIgnoreCase) || q.Equals("SinhVien", StringComparison.OrdinalIgnoreCase))
                return "HocVien";
            return "";
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            if (Session["TenDangNhap"] == null)
            {
                Response.Redirect("~/Login.aspx", true);
                return;
            }

            string quyen = ChuanHoaQuyen(Session["Quyen"]);
            if (string.IsNullOrEmpty(quyen))
            {
                Session.Clear();
                Response.Redirect("~/Login.aspx", true);
                return;
            }

            Session["Quyen"] = quyen;
            PhanQuyenMenu(quyen);
        }

        private void PhanQuyenMenu(string quyen)
        {
            bool isCapLaiMKMenu = (quyen == "Admin");
            bool isDashboard = (quyen == "Admin" || quyen == "NhanVien");
            bool isHocVienMenu = (quyen == "Admin" || quyen == "NhanVien");
            bool isKhoaHocMenu = (quyen == "Admin" || quyen == "NhanVien");
            bool isGiangVienMenu = (quyen == "Admin" || quyen == "NhanVien");
            bool isLopHocMenu = (quyen == "Admin" || quyen == "NhanVien" || quyen == "GiangVien" || quyen == "HocVien");
            bool isDangKyMenu = (quyen == "Admin" || quyen == "NhanVien" || quyen == "HocVien");
            bool isPhieuThuMenu = (quyen == "Admin" || quyen == "NhanVien");
            bool isKyThiMenu = (quyen == "Admin" || quyen == "NhanVien" || quyen == "GiangVien" || quyen == "HocVien");
            bool isChungChiMenu = (quyen == "Admin" || quyen == "NhanVien" || quyen == "HocVien");
            bool isBaoCaoMenu = (quyen == "Admin" || quyen == "NhanVien");
            bool isCaiDatMenu = (quyen == "Admin");

            if (liDashboard != null) liDashboard.Visible = isDashboard;
            if (liHocVien != null) liHocVien.Visible = isHocVienMenu;
            if (liKhoaHoc != null) liKhoaHoc.Visible = isKhoaHocMenu;
            if (liGiangVien != null) liGiangVien.Visible = isGiangVienMenu;
            if (liLopHoc != null) liLopHoc.Visible = isLopHocMenu;
            if (liDangKy != null) liDangKy.Visible = isDangKyMenu;
            if (liPhieuThu != null) liPhieuThu.Visible = isPhieuThuMenu;
            if (liKyThi != null) liKyThi.Visible = isKyThiMenu;
            if (liChungChi != null) liChungChi.Visible = isChungChiMenu;
            if (liBaoCao != null) liBaoCao.Visible = isBaoCaoMenu;
            if (liCaiDat != null) liCaiDat.Visible = isCaiDatMenu;
            if (liCapLaiMK != null) liCapLaiMK.Visible = isCapLaiMKMenu;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["TenDangNhap"] == null) return;

            string quyen = ChuanHoaQuyen(Session["Quyen"]);

            if (!IsPostBack)
            {
                pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2 d-none";
                litTenTrungTam.Text = HttpUtility.HtmlEncode(ConfigurationManager.AppSettings["TenTrungTam"] ?? "TRUNG TÂM TIN HỌC NGÔI SAO VIỆT");
                string hoTenAnToan = HttpUtility.HtmlEncode(Session["HoTen"]?.ToString() ?? "");
                string quyenAnToan = HttpUtility.HtmlEncode(quyen);
                litNguoiDung.Text = string.Format("{0} ({1})", hoTenAnToan, quyenAnToan);

                if (Session["TB_ThanhCong"] != null)
                {
                    string msg = Session["TB_ThanhCong"].ToString();
                    Session.Remove("TB_ThanhCong");
                    ThongBaoPopup(msg, false);
                }

                TaiThongBaoChuongKyThi(quyen);
            }

            if (!LaAsyncPostBack() && Session["BatBuocDoiMK"] != null && (bool)Session["BatBuocDoiMK"])
            {
                ScriptManager.RegisterStartupScript(this.Page, this.Page.GetType(), "force_change_pw",
                    "moModalDoiMKBatBuoc();", true);
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            // Đảm bảo các nút Xuất Excel và Tải ảnh lên luôn chạy Full PostBack nếu MainContent nằm trong UpdatePanel
            ScriptManager sm = ScriptManager.GetCurrent(this.Page);
            if (sm != null && MainContent != null)
            {
                DangKyNutFullPostBack(MainContent, sm);
            }
        }

        private void DangKyNutFullPostBack(Control parent, ScriptManager sm)
        {
            foreach (Control c in parent.Controls)
            {
                if (!string.IsNullOrEmpty(c.ID) &&
                    (c.ID.StartsWith("btnXuat", StringComparison.OrdinalIgnoreCase) ||
                     c.ID.Equals("btnXacNhanCK", StringComparison.OrdinalIgnoreCase) ||
                     c.ID.Equals("btnXacNhanHoanTienAdmin", StringComparison.OrdinalIgnoreCase)))
                {
                    sm.RegisterPostBackControl(c);
                }
                if (c.HasControls())
                {
                    DangKyNutFullPostBack(c, sm);
                }
            }
        }

        private bool LaAsyncPostBack()
        {
            ScriptManager sm = ScriptManager.GetCurrent(this.Page);
            return sm != null && sm.IsInAsyncPostBack;
        }

        private void ChuyenTrang(string url)
        {
            if (LaAsyncPostBack())
            {
                ScriptManager.RegisterStartupScript(this.Page, this.Page.GetType(), "mk_redirect",
                    $"window.location.href = '{HttpUtility.JavaScriptStringEncode(url)}';", true);
            }
            else
            {
                Response.Redirect(url, false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        protected void btnDangXuat_Click(object sender, EventArgs e)
        {
            string user = Session["TenDangNhap"]?.ToString();
            if (!string.IsNullOrEmpty(user))
                kncsdl.GhiNhatKy(user, "Đăng xuất", "Người dùng đăng xuất khỏi hệ thống");

            Session.Clear();
            Session.Abandon();
            if (Request.Cookies["ASP.NET_SessionId"] != null)
            {
                HttpCookie myCookie = new HttpCookie("ASP.NET_SessionId", "");
                myCookie.Expires = DateTime.Now.AddDays(-1);
                myCookie.HttpOnly = true;
                Response.Cookies.Add(myCookie);
            }
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private bool LayMatKhauHienTai(string quyen, string user, out string mkDangLuu, out string sdtMacDinh)
        {
            mkDangLuu = "";
            sdtMacDinh = "";
            DataTable dt;

            if (quyen == "GiangVien")
            {
                dt = kncsdl.DocDuLieu(
                    "SELECT ISNULL(NULLIF(matkhau, ''), dienthoai) AS mk, dienthoai FROM GIANGVIEN WHERE magiangvien=@u",
                    new[] { new SqlParameter("@u", user) });
            }
            else if (quyen == "HocVien")
            {
                dt = kncsdl.DocDuLieu(
                    "SELECT ISNULL(NULLIF(matkhau, ''), dienthoai) AS mk, dienthoai FROM HOCVIEN WHERE mahocvien=@u",
                    new[] { new SqlParameter("@u", user) });
            }
            else
            {
                dt = kncsdl.DocDuLieu(
                    "SELECT matkhau AS mk FROM TAIKHOAN WHERE tendangnhap=@u AND trangthai=1",
                    new[] { new SqlParameter("@u", user) });
            }

            if (dt == null || dt.Rows.Count == 0) return false;

            mkDangLuu = Convert.ToString(dt.Rows[0]["mk"])?.Trim() ?? "";
            if (dt.Columns.Contains("dienthoai"))
                sdtMacDinh = Convert.ToString(dt.Rows[0]["dienthoai"])?.Trim() ?? "";
            return true;
        }

        private string LayKeyGioiHanDoiMK(string user)
        {
            string ip = Request.UserHostAddress ?? "unknown";
            return "PwCheckFail_" + (user ?? "").ToLowerInvariant() + "_" + ip;
        }

        private bool DaVuotGioiHanThuMKCu(string user, out int soLanSai)
        {
            string key = LayKeyGioiHanDoiMK(user);
            soLanSai = HttpRuntime.Cache[key] != null ? (int)HttpRuntime.Cache[key] : 0;
            return soLanSai >= 10;
        }

        private void TangSoLanSaiMKCu(string user, int soLanSaiHienTai)
        {
            string key = LayKeyGioiHanDoiMK(user);
            HttpRuntime.Cache.Insert(key, soLanSaiHienTai + 1, null, DateTime.Now.AddMinutes(5), Cache.NoSlidingExpiration);
        }

        protected void btnKiemTraMKCu_Click(object sender, EventArgs e)
        {
            string user = Session["TenDangNhap"]?.ToString();
            string quyen = ChuanHoaQuyen(Session["Quyen"]);
            string mkCu = txtMKCu.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(quyen) || string.IsNullOrEmpty(mkCu))
            {
                pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2 d-none";
                upLoiDoiMK.Update();
                return;
            }

            int soLanSai;
            if (DaVuotGioiHanThuMKCu(user, out soLanSai))
            {
                pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2";
                litLoiDoiMK.Text = HttpUtility.HtmlEncode("Bạn nhập sai mật khẩu hiện tại quá nhiều lần. Vui lòng thử lại sau 5 phút!");
                upLoiDoiMK.Update();
                return;
            }

            try
            {
                string mkDangLuu, sdtMacDinh;
                if (!LayMatKhauHienTai(quyen, user, out mkDangLuu, out sdtMacDinh) || !MasterPage.KiemTraMatKhau(mkCu, mkDangLuu))
                {
                    TangSoLanSaiMKCu(user, soLanSai);
                    pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2";
                    litLoiDoiMK.Text = HttpUtility.HtmlEncode("Mật khẩu hiện tại không chính xác!");
                    upLoiDoiMK.Update();
                    return;
                }

                HttpRuntime.Cache.Remove(LayKeyGioiHanDoiMK(user));
                pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2 d-none";
                litLoiDoiMK.Text = "";
                upLoiDoiMK.Update();
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy(user, "Lỗi kiểm tra MK cũ", ex.GetType().Name);
            }
        }

        protected void btnLuuMatKhau_Click(object sender, EventArgs e)
        {
            string user = Session["TenDangNhap"]?.ToString();
            string quyen = ChuanHoaQuyen(Session["Quyen"]);
            string mkCu = txtMKCu.Text.Trim();
            string mkMoi = txtMKMoi.Text.Trim();
            string mkXN = txtMKXacNhan.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(quyen))
            {
                ChuyenTrang(ResolveUrl("~/Login.aspx"));
                return;
            }

            int soLanSai;
            if (DaVuotGioiHanThuMKCu(user, out soLanSai))
            {
                ThongBaoPopup("Bạn nhập sai mật khẩu hiện tại quá nhiều lần. Vui lòng thử lại sau 5 phút!", true, "txtMKCu");
                return;
            }

            // 1. Kiểm tra dữ liệu nhập
            if (string.IsNullOrEmpty(mkCu)) { ThongBaoPopup("Vui lòng nhập Mật khẩu hiện tại!", true, "txtMKCu"); return; }
            if (string.IsNullOrEmpty(mkMoi)) { ThongBaoPopup("Vui lòng nhập Mật khẩu mới!", true, "txtMKMoi"); return; }
            if (mkMoi.Contains(" ")) { ThongBaoPopup("Mật khẩu mới không được chứa khoảng trắng!", true, "txtMKMoi"); return; }
            if (mkMoi.Length < 6 || mkMoi.Length > 50) { ThongBaoPopup("Mật khẩu mới phải từ 6 đến 50 ký tự!", true, "txtMKMoi"); return; }
            if (string.Equals(mkMoi, mkCu, StringComparison.Ordinal)) { ThongBaoPopup("Mật khẩu mới không được trùng với mật khẩu hiện tại!", true, "txtMKMoi"); return; }
            if (string.IsNullOrEmpty(mkXN)) { ThongBaoPopup("Vui lòng nhập Xác nhận mật khẩu mới!", true, "txtMKXacNhan"); return; }
            if (!string.Equals(mkMoi, mkXN, StringComparison.Ordinal)) { ThongBaoPopup("Xác nhận mật khẩu mới không khớp!", true, "txtMKXacNhan"); return; }

            try
            {
                // 2. Kiểm tra mật khẩu cũ với CSDL
                string mkDangLuu, sdtMacDinh;
                if (!LayMatKhauHienTai(quyen, user, out mkDangLuu, out sdtMacDinh))
                {
                    ThongBaoPopup("Không tìm thấy tài khoản hoặc tài khoản đã bị khóa!", true);
                    return;
                }

                if (!MasterPage.KiemTraMatKhau(mkCu, mkDangLuu))
                {
                    TangSoLanSaiMKCu(user, soLanSai);
                    ThongBaoPopup("Mật khẩu hiện tại không chính xác!", true, "txtMKCu");
                    return;
                }

                if ((quyen == "GiangVien" || quyen == "HocVien")
                    && !string.IsNullOrEmpty(sdtMacDinh)
                    && string.Equals(mkMoi, sdtMacDinh, StringComparison.Ordinal))
                {
                    ThongBaoPopup("Mật khẩu mới không được trùng với Số điện thoại mặc định!", true, "txtMKMoi");
                    return;
                }

                // 3. Cập nhật mật khẩu mới (PBKDF2 có salt ngẫu nhiên)
                string mkMaHoa = BamMatKhau(mkMoi);
                int kq;
                if (quyen == "GiangVien")
                {
                    kq = kncsdl.ThucThiLenh("UPDATE GIANGVIEN SET matkhau=@mkm WHERE magiangvien=@u",
                        new[] { new SqlParameter("@mkm", mkMaHoa), new SqlParameter("@u", user) });
                }
                else if (quyen == "HocVien")
                {
                    kq = kncsdl.ThucThiLenh("UPDATE HOCVIEN SET matkhau=@mkm WHERE mahocvien=@u",
                        new[] { new SqlParameter("@mkm", mkMaHoa), new SqlParameter("@u", user) });
                }
                else
                {
                    kq = kncsdl.ThucThiLenh("UPDATE TAIKHOAN SET matkhau=@mkm WHERE tendangnhap=@u",
                        new[] { new SqlParameter("@mkm", mkMaHoa), new SqlParameter("@u", user) });
                }

                if (kq > 0)
                {
                    HttpRuntime.Cache.Remove(LayKeyGioiHanDoiMK(user));
                    pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2 d-none";
                    Session.Remove("BatBuocDoiMK");
                    kncsdl.GhiNhatKy(user, "Đổi mật khẩu", "Người dùng cập nhật mật khẩu mới");
                    Session["TB_ThanhCong"] = "Đổi mật khẩu thành công! Bạn đã có thể sử dụng hệ thống.";

                    ChuyenTrang(Request.RawUrl);
                    return;
                }
                else
                {
                    ThongBaoPopup("Không thể cập nhật mật khẩu lúc này. Vui lòng thử lại!", true);
                }
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy(user, "Lỗi đổi mật khẩu", ex.GetType().Name);
                ThongBaoPopup("Có lỗi xảy ra khi cập nhật mật khẩu. Vui lòng thử lại!", true);
            }
        }

        private void ThongBaoPopup(string msg, bool laLoiTrongModalDoiMK = false, string focusId = null)
        {
            if (laLoiTrongModalDoiMK)
            {
                pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2";
                litLoiDoiMK.Text = HttpUtility.HtmlEncode(msg);
                upLoiDoiMK.Update();

                if (LaAsyncPostBack())
                {
                    if (!string.IsNullOrEmpty(focusId))
                    {
                        string fid = HttpUtility.JavaScriptStringEncode(focusId);
                        ScriptManager.RegisterStartupScript(this.Page, this.Page.GetType(), "mk_focus_" + Guid.NewGuid().ToString("N"),
                            $"(function(){{ var e = (typeof layInputModalDoiMK === 'function') ? layInputModalDoiMK('{fid}') : document.getElementById('{fid}'); if (e) {{ e.focus(); if (e.select) e.select(); }} }})();", true);
                    }
                    return;
                }

                string boolBatBuocLoi = (Session["BatBuocDoiMK"] != null && (bool)Session["BatBuocDoiMK"]) ? "true" : "false";
                ScriptManager.RegisterStartupScript(this.Page, this.Page.GetType(), "mk_msg_" + Guid.NewGuid().ToString("N"),
                    $"hienThiThongBaoMaster('{HttpUtility.JavaScriptStringEncode(msg)}', true, {boolBatBuocLoi});", true);
                return;
            }

            pnlLoiDoiMK.CssClass = "alert alert-danger py-2 small fw-semibold mb-2 d-none";
            string safeMsg = HttpUtility.JavaScriptStringEncode(msg);
            string boolBatBuoc = (Session["BatBuocDoiMK"] != null && (bool)Session["BatBuocDoiMK"]) ? "true" : "false";
            string script = $"hienThiThongBaoMaster('{safeMsg}', false, {boolBatBuoc});";
            ScriptManager.RegisterStartupScript(this.Page, this.Page.GetType(), "mk_msg_" + Guid.NewGuid().ToString("N"), script, true);
        }

        /// <summary>Băm mật khẩu bằng PBKDF2-HMAC-SHA256 kèm salt ngẫu nhiên 16 byte.</summary>
        public static string BamMatKhau(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            byte[] salt = new byte[SALT_SIZE];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            using (var pbkdf2 = new Rfc2898DeriveBytes(plainText, salt, PBKDF2_ITERATIONS, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(HASH_SIZE);
                return $"PBKDF2${PBKDF2_ITERATIONS}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
            }
        }

        private static string BamSHA256Cu(string plainText)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("TTTH_NSV_2026_" + plainText));
                return "SHA256$" + BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        private static bool SoSanhMangAnToan(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static bool SoSanhChuoiAnToan(string a, string b)
        {
            if (a == null || b == null) return false;
            return SoSanhMangAnToan(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
        }

        /// <summary>Xác thực mật khẩu, hỗ trợ cả chuẩn mới PBKDF2$ và tương thích ngược SHA256$ / mật khẩu cũ.</summary>
        public static bool KiemTraMatKhau(string plainText, string storedPassword)
        {
            if (string.IsNullOrEmpty(plainText) || string.IsNullOrEmpty(storedPassword)) return false;

            if (storedPassword.StartsWith("PBKDF2$", StringComparison.Ordinal))
            {
                string[] parts = storedPassword.Split('$');
                if (parts.Length != 4) return false;
                if (!int.TryParse(parts[1], out int iterations) || iterations < 10000) return false;
                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expectedHash = Convert.FromBase64String(parts[3]);
                    using (var pbkdf2 = new Rfc2898DeriveBytes(plainText, salt, iterations, HashAlgorithmName.SHA256))
                    {
                        byte[] actualHash = pbkdf2.GetBytes(expectedHash.Length);
                        return SoSanhMangAnToan(actualHash, expectedHash);
                    }
                }
                catch { return false; }
            }

            if (storedPassword.StartsWith("SHA256$", StringComparison.Ordinal))
                return SoSanhChuoiAnToan(BamSHA256Cu(plainText), storedPassword);

            return SoSanhChuoiAnToan(plainText, storedPassword);
        }

        private DateTime TinhNgayKetThucLopMaster(DateTime ngayBatDau, string thoiGianHoc, string thuHoc)
        {
            int soBuoiTuan = string.IsNullOrWhiteSpace(thuHoc) ? 3 : Math.Max(1, thuHoc.Split(',').Length);
            DateTime ngayKT = ngayBatDau.AddMonths(2);

            if (!string.IsNullOrWhiteSpace(thoiGianHoc))
            {
                var mBuoi = Regex.Match(thoiGianHoc, @"(\d+)\s*buổi", RegexOptions.IgnoreCase);
                var mThang = Regex.Match(thoiGianHoc, @"(\d+(?:[\.,]\d+)?)\s*tháng", RegexOptions.IgnoreCase);
                var mTuan = Regex.Match(thoiGianHoc, @"(\d+(?:[\.,]\d+)?)\s*tuần", RegexOptions.IgnoreCase);

                if (mBuoi.Success && int.TryParse(mBuoi.Groups[1].Value, out int buoi) && buoi > 0)
                    ngayKT = ngayBatDau.AddDays((int)Math.Ceiling((double)buoi / soBuoiTuan) * 7);
                else if (mThang.Success && decimal.TryParse(mThang.Groups[1].Value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal thang) && thang > 0)
                    ngayKT = ngayBatDau.AddMonths((int)Math.Floor(thang)).AddDays((int)Math.Round((thang - Math.Floor(thang)) * 30m));
                else if (mTuan.Success && decimal.TryParse(mTuan.Groups[1].Value.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tuan) && tuan > 0)
                    ngayKT = ngayBatDau.AddDays((int)Math.Round(tuan * 7m));
            }
            return ngayKT;
        }

        private void TaiThongBaoChuongKyThi(string quyen)
        {
            if (divChuongKyThi == null) return;

            bool laQuanTriHoacNV = (quyen == "Admin" || quyen == "NhanVien");
            divChuongKyThi.Visible = laQuanTriHoacNV;
            if (!laQuanTriHoacNV) return;

            try
            {
                var sb = new StringBuilder();
                int tongTB = 0;
                string urlKyThi = ResolveUrl("~/Views/KyThi/QuanLyKyThi.aspx");

                // 1. Gộp kiểm tra đã tạo kỳ thi ngay trong 1 truy vấn SQL (xóa lỗi N+1 query)
                string sqlLop = @"SELECT l.malop, l.tenlop, l.makhoahoc, kh.tenkhoahoc, kh.thoigianhoc, l.ngaykhaigiang,
                                         ISNULL((SELECT TOP 1 lh.thu FROM LICHHOC lh WHERE lh.malop = l.malop), N'Thứ 2, 4, 6') AS thuhoc,
                                         (SELECT COUNT(*) FROM DANGKY dk WHERE dk.malop = l.malop) AS siso,
                                         CASE WHEN EXISTS (SELECT 1 FROM KYTHI kt WHERE kt.makhoahoc = l.makhoahoc AND kt.ngaythi >= l.ngaykhaigiang) THEN 1 ELSE 0 END AS daCoKyThi
                                  FROM LOPHOC l
                                  JOIN KHOAHOC kh ON l.makhoahoc = kh.makhoahoc
                                  WHERE ISNULL(l.dahuy, 0) = 0 AND l.ngaykhaigiang IS NOT NULL";
                DataTable dtLop = kncsdl.DocDuLieu(sqlLop);

                foreach (DataRow r in dtLop.Rows)
                {
                    if (Convert.ToInt32(r["siso"]) == 0 || Convert.ToInt32(r["daCoKyThi"]) == 1) continue;
                    DateTime ngayKG = Convert.ToDateTime(r["ngaykhaigiang"]).Date;
                    DateTime ngayKT = TinhNgayKetThucLopMaster(ngayKG, r["thoigianhoc"]?.ToString() ?? "", r["thuhoc"]?.ToString() ?? "");
                    int conLai = (ngayKT - DateTime.Today).Days;

                    if (conLai <= 14 && conLai >= -7)
                    {
                        tongTB++;
                        string hanText = conLai > 0 ? $"Còn {conLai} ngày" : (conLai == 0 ? "Kết thúc hôm nay" : "Đã kết thúc");
                        sb.AppendFormat(@"
                            <li>
                                <a class='dropdown-item py-2 border-bottom text-wrap' href='{0}'>
                                    <div class='d-flex justify-content-between align-items-center mb-1'>
                                        <span class='badge bg-danger'>Chưa tạo kỳ thi</span>
                                        <small class='text-danger fw-semibold'>{1}</small>
                                    </div>
                                    <div class='fw-semibold small'>{2} ({3})</div>
                                    <small class='text-muted'>Khóa: {4} | KT: {5:dd/MM/yyyy}</small>
                                </a>
                            </li>",
                            urlKyThi, hanText,
                            HttpUtility.HtmlEncode(r["tenlop"]?.ToString() ?? ""),
                            HttpUtility.HtmlEncode(r["malop"]?.ToString() ?? ""),
                            HttpUtility.HtmlEncode(r["tenkhoahoc"]?.ToString() ?? ""),
                            ngayKT);
                    }
                }

                // 2. Kỳ thi đã tạo sắp diễn ra trong 7 ngày tới
                string sqlKT = @"SELECT kt.makythi, kh.tenkhoahoc, kt.ngaythi
                                 FROM KYTHI kt
                                 JOIN KHOAHOC kh ON kt.makhoahoc = kh.makhoahoc
                                 WHERE kt.ngaythi >= CAST(GETDATE() AS DATE)
                                   AND kt.ngaythi <= DATEADD(DAY, 7, CAST(GETDATE() AS DATE))
                                 ORDER BY kt.ngaythi ASC";
                DataTable dtKT = kncsdl.DocDuLieu(sqlKT);

                foreach (DataRow r in dtKT.Rows)
                {
                    tongTB++;
                    DateTime ngayThi = Convert.ToDateTime(r["ngaythi"]).Date;
                    int conLai = (ngayThi - DateTime.Today).Days;
                    string hanText = conLai == 0 ? "Thi hôm nay" : $"Còn {conLai} ngày";
                    sb.AppendFormat(@"
                        <li>
                            <a class='dropdown-item py-2 border-bottom text-wrap' href='{0}'>
                                <div class='d-flex justify-content-between align-items-center mb-1'>
                                    <span class='badge bg-warning text-dark'>Sắp diễn ra thi</span>
                                    <small class='text-primary fw-semibold'>{1}</small>
                                </div>
                                <div class='fw-semibold small'>{2} - {3}</div>
                                <small class='text-muted'>Ngày thi: {4:dd/MM/yyyy}</small>
                            </a>
                        </li>",
                        urlKyThi, hanText,
                        HttpUtility.HtmlEncode(r["makythi"]?.ToString() ?? ""),
                        HttpUtility.HtmlEncode(r["tenkhoahoc"]?.ToString() ?? ""),
                        ngayThi);
                }

                if (tongTB == 0)
                {
                    lblSoThongBao.Visible = false;
                    litDanhSachThongBao.Text = "<li class='dropdown-item text-muted small text-center py-3'>Không có lớp nào sắp đến kỳ thi.</li>";
                }
                else
                {
                    lblSoThongBao.Text = tongTB > 99 ? "99+" : tongTB.ToString();
                    lblSoThongBao.Visible = true;
                    litDanhSachThongBao.Text = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy("System", "Lỗi tải chuông kỳ thi", ex.GetType().Name);
                lblSoThongBao.Visible = false;
                litDanhSachThongBao.Text = "<li class='dropdown-item text-danger small text-center py-2'>Không tải được thông báo.</li>";
            }
        }
    }
}
