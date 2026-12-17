using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Threading;
using System.Web;
using System.Web.UI.WebControls;
using N2_QUANLYHOCVIENTRUNGTAMTINHOC.DAL;

namespace N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.CaiDat
{
    public partial class CaiDatHeThong : System.Web.UI.Page
    {
        private static readonly object _lockBackupRestore = new object();

        private bool LaAdmin => MasterPage.ChuanHoaQuyen(Session["Quyen"]) == "Admin";

        private bool XemCaTuan
        {
            get { return ViewState["XemCaTuan"] != null && (bool)ViewState["XemCaTuan"]; }
            set { ViewState["XemCaTuan"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!LaAdmin)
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
                XemCaTuan = false;
                txtThuMucBackup.Text = LayThuMucBackupHopLe();
                TaiDanhSachFileBak();
                DonDepNhatKyCu();
                TaiNhatKy();
            }
        }

        private string LayChuoiKetNoiMaster(out string dbName)
        {
            var builder = new SqlConnectionStringBuilder(kncsdl.ChuoiKetNoi);
            dbName = (builder.InitialCatalog ?? "").Trim();
            builder.InitialCatalog = "master";
            builder.Pooling = false; // Tránh giữ kết nối pool khi chuyển SINGLE_USER / RESTORE
            return builder.ConnectionString;
        }

        private static string EscapeSqlIdentifier(string name)
        {
            return (name ?? "").Replace("]", "]]");
        }

        private string LayThuMucBackupHopLe()
        {
            string webBackupFolder = Server.MapPath("~/App_Data/Backup");
            string lowerPath = webBackupFolder.ToLowerInvariant();

            if (!lowerPath.Contains("\\users\\") && !lowerPath.Contains("\\desktop\\") && !lowerPath.Contains("\\onedrive\\"))
            {
                if (!Directory.Exists(webBackupFolder)) Directory.CreateDirectory(webBackupFolder);
                return webBackupFolder;
            }

            try
            {
                string rootDrive = Path.GetPathRoot(webBackupFolder);
                string sharedFolder = Path.Combine(rootDrive, "QuanLyDaoTao_Backup");
                if (!Directory.Exists(sharedFolder)) Directory.CreateDirectory(sharedFolder);
                return sharedFolder;
            }
            catch { }

            try
            {
                object sqlBackupDir = kncsdl.LayGiaTriDon("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))");
                string dir = sqlBackupDir?.ToString().Trim() ?? "";
                if (!string.IsNullOrEmpty(dir)) return dir;
            }
            catch { }

            return webBackupFolder;
        }

        private void TaiDanhSachFileBak()
        {
            ddlFileBak.Items.Clear();
            string folder = LayThuMucBackupHopLe();
            txtThuMucBackup.Text = folder;

            var dsTenFile = new List<string>();
            bool daDocTrucTiep = false;

            try
            {
                if (Directory.Exists(folder))
                {
                    foreach (string f in Directory.GetFiles(folder, "*.bak"))
                    {
                        string name = Path.GetFileName(f);
                        if (!string.IsNullOrEmpty(name)) dsTenFile.Add(name);
                    }
                    daDocTrucTiep = true;
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Nếu Windows chặn Web đọc trực tiếp thư mục, nhờ SQL Server liệt kê giúp
            }

            if (!daDocTrucTiep)
            {
                try
                {
                    DataTable dtFiles = kncsdl.DocDuLieu("EXEC master.dbo.xp_dirtree @dir, 1, 1",
                        new[] { new SqlParameter("@dir", folder) });
                    foreach (DataRow r in dtFiles.Rows)
                    {
                        string name = Path.GetFileName(r["subdirectory"]?.ToString() ?? "");
                        if (!string.IsNullOrEmpty(name) && name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                            dsTenFile.Add(name);
                    }
                }
                catch { }
            }

            // Sắp xếp giảm dần để bản sao lưu mới nhất (yyyyMMdd_HHmmss) luôn đứng đầu
            dsTenFile.Sort((a, b) => string.Compare(b, a, StringComparison.OrdinalIgnoreCase));
            foreach (string name in dsTenFile)
            {
                ddlFileBak.Items.Add(new ListItem(name, name));
            }
        }

        private void DonDepNhatKyCu()
        {
            try
            {
                kncsdl.ThucThiLenh("DELETE FROM NHATKY_HETHONG WHERE thoigian < DATEADD(DAY, -30, GETDATE())");
            }
            catch { }
        }

        private void TaiNhatKy()
        {
            if (XemCaTuan)
            {
                DataTable dtTuan = kncsdl.DocDuLieu(@"SELECT * FROM NHATKY_HETHONG 
                                                      WHERE thoigian >= DATEADD(DAY, -7, GETDATE()) 
                                                      ORDER BY thoigian DESC, manhatky DESC");
                gvNhatKy.DataSource = dtTuan;
                gvNhatKy.DataBind();
                btnXemThemNhatKy.Text = "Thu gọn (8 dòng mới nhất)";
            }
            else
            {
                DataTable dtGanDay = kncsdl.DocDuLieu("SELECT TOP 8 * FROM NHATKY_HETHONG ORDER BY thoigian DESC, manhatky DESC");
                gvNhatKy.DataSource = dtGanDay;
                gvNhatKy.DataBind();
                btnXemThemNhatKy.Text = "Xem thêm (Cả tuần)";
            }
        }

        protected void btnXemThemNhatKy_Click(object sender, EventArgs e)
        {
            if (!LaAdmin) return;
            XemCaTuan = !XemCaTuan;
            TaiNhatKy();
        }

        protected void btnBackup_Click(object sender, EventArgs e)
        {
            if (!LaAdmin) return;

            if (!Monitor.TryEnter(_lockBackupRestore))
            {
                HienTB("Hệ thống đang thực hiện sao lưu/phục hồi khác. Vui lòng đợi hoàn tất!", true);
                return;
            }

            try
            {
                string folder = LayThuMucBackupHopLe();
                txtThuMucBackup.Text = folder;

                string dbName;
                string masterConnStr = LayChuoiKetNoiMaster(out dbName);
                if (string.IsNullOrEmpty(dbName))
                {
                    HienTB("Không xác định được tên cơ sở dữ liệu trong cấu hình!", true);
                    return;
                }

                string safeDbName = EscapeSqlIdentifier(dbName);
                string fileName = $"{dbName}_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                string filePath = Path.Combine(folder, fileName);

                using (SqlConnection conn = new SqlConnection(masterConnStr))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand($"BACKUP DATABASE [{safeDbName}] TO DISK = @path WITH FORMAT, INIT", conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@path", filePath);
                        cmd.ExecuteNonQuery();
                    }
                }

                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Sao lưu CSDL", fileName);
                HienTB("Sao lưu cơ sở dữ liệu thành công: " + fileName);
                TaiDanhSachFileBak();
                TaiNhatKy();
            }
            catch (Exception ex)
            {
                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi sao lưu CSDL", ex.GetType().Name);
                HienTB("Không thể sao lưu cơ sở dữ liệu. Vui lòng kiểm tra quyền ghi của SQL Server tại thư mục sao lưu!", true);
            }
            finally
            {
                Monitor.Exit(_lockBackupRestore);
            }
        }

        protected void btnRestore_Click(object sender, EventArgs e)
        {
            if (!LaAdmin) return;

            if (ddlFileBak.Items.Count == 0 || string.IsNullOrWhiteSpace(ddlFileBak.SelectedValue))
            {
                HienTB("Vui lòng chọn file sao lưu (.bak)!", true);
                return;
            }

            string folder = LayThuMucBackupHopLe();
            string safeFileName = Path.GetFileName(ddlFileBak.SelectedValue.Trim());
            if (string.IsNullOrEmpty(safeFileName) || !safeFileName.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
            {
                HienTB("Tên tệp sao lưu không hợp lệ (chỉ chấp nhận tệp .bak)!", true);
                return;
            }

            string filePath = Path.Combine(folder, safeFileName);
            try
            {
                if (Directory.Exists(folder) && !File.Exists(filePath))
                {
                    HienTB("Không tìm thấy tệp sao lưu đã chọn trên máy chủ!", true);
                    TaiDanhSachFileBak();
                    return;
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Bỏ qua nếu Web không có quyền đọc trực tiếp; SQL Server sẽ kiểm tra khi RESTORE
            }

            if (!Monitor.TryEnter(_lockBackupRestore))
            {
                HienTB("Hệ thống đang thực hiện sao lưu/phục hồi khác. Vui lòng đợi hoàn tất!", true);
                return;
            }

            string dbName;
            string masterConnStr = LayChuoiKetNoiMaster(out dbName);
            if (string.IsNullOrEmpty(dbName))
            {
                Monitor.Exit(_lockBackupRestore);
                HienTB("Không xác định được tên cơ sở dữ liệu trong cấu hình!", true);
                return;
            }

            string safeDbName = EscapeSqlIdentifier(dbName);
            bool restoreThanhCong = false;
            string loiType = "";

            try
            {
                // Đóng toàn bộ kết nối pool tới QuanLyDaoTao trước khi chuyển SINGLE_USER
                SqlConnection.ClearAllPools();

                using (SqlConnection conn = new SqlConnection(masterConnStr))
                {
                    conn.Open();
                    string sql = $@"ALTER DATABASE [{safeDbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                                    RESTORE DATABASE [{safeDbName}] FROM DISK = @path WITH REPLACE;
                                    ALTER DATABASE [{safeDbName}] SET MULTI_USER;";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@path", filePath);
                        cmd.ExecuteNonQuery();
                    }
                }

                restoreThanhCong = true;
            }
            catch (Exception ex)
            {
                loiType = ex.GetType().Name;
            }
            finally
            {
                // Luôn đảm bảo CSDL trở về MULTI_USER qua kết nối trực tiếp tới master nếu RESTORE lỗi giữa chừng
                try
                {
                    using (SqlConnection connMaster = new SqlConnection(masterConnStr))
                    {
                        connMaster.Open();
                        using (SqlCommand cmdMulti = new SqlCommand($"ALTER DATABASE [{safeDbName}] SET MULTI_USER;", connMaster))
                        {
                            cmdMulti.CommandTimeout = 60;
                            cmdMulti.ExecuteNonQuery();
                        }
                    }
                }
                catch { }

                SqlConnection.ClearAllPools();
                Monitor.Exit(_lockBackupRestore);
            }

            if (restoreThanhCong)
            {
                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Phục hồi CSDL", safeFileName);
                HienTB("Phục hồi dữ liệu thành công từ bản sao lưu: " + safeFileName);
                TaiDanhSachFileBak();
                TaiNhatKy();
            }
            else
            {
                kncsdl.GhiNhatKy(Session["TenDangNhap"]?.ToString(), "Lỗi phục hồi CSDL", $"{safeFileName}: {loiType}");
                HienTB("Lỗi khi phục hồi CSDL. Vui lòng kiểm tra file sao lưu và thử lại!", true);
            }
        }

        private void HienTB(string msg, bool laLoi = false)
        {
            pnlTB.Visible = true;
            pnlTB.CssClass = laLoi
                ? "alert alert-danger text-danger fw-semibold alert-dismissible fade show shadow"
                : "alert alert-success text-success fw-semibold alert-dismissible fade show shadow";
            litTB.Text = HttpUtility.HtmlEncode(msg);
        }
    }
}
