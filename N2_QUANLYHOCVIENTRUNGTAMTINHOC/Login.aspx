<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="N2_QUANLYHOCVIENTRUNGTAMTINHOC.Login" %>

<!DOCTYPE html>
<html lang="vi">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Đăng nhập &amp; Tra cứu Chứng chỉ - Trung tâm Tin học Ngôi Sao Việt</title>
    <link href="/Content/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" rel="stylesheet" />
    <link href="https://fonts.googleapis.com/css2?family=Be+Vietnam+Pro:wght@400;500;600;700&display=swap" rel="stylesheet" />
    <style>
        :root {
            --bg-light: #FAF8F5;
            --ink-main: #0F172A;
            --ink-sub: #475569;
            --indigo-1: #4F46E5;
            --indigo-2: #6366F1;
            --orange-1: #F97316;
            --orange-2: #EA580C;
            --border-soft: #E5E7EB;
        }

        * { box-sizing: border-box; }

        body {
            font-family: 'Be Vietnam Pro', -apple-system, BlinkMacSystemFont, sans-serif;
            font-size: 14px;
            background:
                radial-gradient(circle at 12% 18%, rgba(99, 102, 241, 0.16) 0%, transparent 46%),
                radial-gradient(circle at 88% 82%, rgba(249, 115, 22, 0.13) 0%, transparent 46%),
                radial-gradient(circle at 80% 15%, rgba(56, 189, 248, 0.14) 0%, transparent 42%),
                var(--bg-light);
            color: var(--ink-main);
            min-height: 100vh;
            margin: 0;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 16px;
            overflow-x: hidden;
        }

        #light-particles {
            position: fixed;
            inset: 0;
            width: 100%;
            height: 100%;
            z-index: 0;
            pointer-events: none;
        }

        /* Không đặt z-index trên #form1 để #modalDangKy không bị kẹt dưới lớp nền mờ Bootstrap */
        #form1 {
            width: 100%;
            display: flex;
            justify-content: center;
        }

        .login-card {
            position: relative;
            z-index: 2;
            width: 100%;
            max-width: 410px;
            background: rgba(255, 255, 255, 0.88);
            backdrop-filter: blur(20px);
            -webkit-backdrop-filter: blur(20px);
            border: 1px solid rgba(255, 255, 255, 0.96);
            border-radius: 22px;
            box-shadow: 0 20px 55px rgba(15, 23, 42, 0.08), 0 2px 10px rgba(15, 23, 42, 0.04);
            overflow: hidden;
        }

        .login-header {
            padding: 28px 22px 18px;
            text-align: center;
            border-bottom: 1px solid #F1F5F9;
        }

        .brand-badge {
            width: 52px;
            height: 52px;
            margin: 0 auto 12px;
            border-radius: 15px;
            background: #EEF2FF;
            border: 1px solid #C7D2FE;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        .brand-badge i {
            font-size: 25px;
            color: var(--indigo-1);
        }

        .login-header h4 {
            font-family: 'Be Vietnam Pro', -apple-system, BlinkMacSystemFont, sans-serif;
            font-size: 20px;
            font-weight: 700;
            letter-spacing: -0.01em;
            color: var(--ink-main);
            margin-bottom: 4px;
        }

        .login-header small {
            color: var(--ink-sub);
            font-size: 13px;
            font-weight: 500;
        }

        .login-body {
            padding: 22px 20px 26px;
        }

        .field-label {
            display: block;
            font-size: 13px;
            font-weight: 600;
            color: #334155;
            margin-bottom: 6px;
        }

        .clean-input-group .input-group-text {
            background: #F8FAFC;
            border: 1px solid var(--border-soft);
            border-right: none;
            color: #64748B;
            border-radius: 12px 0 0 12px;
            padding-left: 14px;
        }

        .clean-input-group .form-control {
            background: #FFFFFF;
            border: 1px solid var(--border-soft);
            color: var(--ink-main);
            min-height: 44px;
            font-size: 14px;
            border-radius: 0 12px 12px 0;
            transition: all 0.2s ease;
        }

        .clean-input-group .form-control.has-eye-btn {
            border-right: none;
            border-radius: 0;
        }

        .clean-input-group .btn-eye-toggle {
            background: #FFFFFF;
            border: 1px solid var(--border-soft);
            border-left: none;
            color: #64748B;
            border-radius: 0 12px 12px 0;
            padding: 0 14px;
            display: flex;
            align-items: center;
            justify-content: center;
            transition: color 0.2s ease, background-color 0.2s ease;
        }

        .clean-input-group .btn-eye-toggle:hover {
            color: var(--indigo-1);
            background: #F8FAFC;
        }

        .clean-input-group .form-control:focus {
            border-color: var(--indigo-1);
            box-shadow: none;
        }

        .clean-input-group:focus-within {
            border-radius: 12px;
            box-shadow: 0 0 0 3px rgba(79, 70, 229, 0.14);
        }

        .clean-input-group:focus-within .input-group-text,
        .clean-input-group:focus-within .form-control,
        .clean-input-group:focus-within .btn-eye-toggle {
            border-color: var(--indigo-1);
        }

        .btn-login-primary {
            background: linear-gradient(135deg, var(--indigo-1), var(--indigo-2));
            border: none;
            color: #FFFFFF;
            border-radius: 9999px;
            min-height: 46px;
            font-weight: 600;
            font-size: 14px;
            letter-spacing: 0.03em;
            box-shadow: 0 8px 22px rgba(79, 70, 229, 0.28);
            transition: transform 0.2s ease, box-shadow 0.2s ease;
        }

        .btn-login-primary:hover {
            transform: translateY(-1px);
            box-shadow: 0 12px 26px rgba(79, 70, 229, 0.36);
            color: #FFFFFF;
        }

        .btn-orange-register {
            background: linear-gradient(135deg, var(--orange-1), var(--orange-2));
            border: none;
            color: #FFFFFF;
            border-radius: 9999px;
            min-height: 44px;
            font-weight: 600;
            font-size: 13.5px;
            box-shadow: 0 8px 20px rgba(249, 115, 22, 0.28);
            transition: transform 0.2s ease, box-shadow 0.2s ease;
        }

        .btn-orange-register:hover {
            transform: translateY(-1px);
            box-shadow: 0 12px 26px rgba(234, 88, 12, 0.38);
            color: #FFFFFF;
        }

        .divider-line {
            border-color: #E2E8F0;
            margin: 18px 0;
        }

        #modalDangKy {
            z-index: 1055;
        }

        #modalDangKy .modal-content {
            border-radius: 20px;
            border: none;
            overflow: hidden;
        }

        #modalDangKy .modal-header {
            background: linear-gradient(135deg, var(--orange-1), var(--orange-2));
            padding: 15px 20px;
        }

        #modalDangKy .form-control,
        #modalDangKy .form-select {
            min-height: 40px;
            font-size: 13.5px;
            border-radius: 10px;
            border: 1px solid #CBD5E1;
        }

        @media (min-width: 576px) {
            .login-header { padding: 32px 30px 20px; }
            .login-header h4 { font-size: 21px; }
            .login-body { padding: 24px 30px 30px; }
        }

        input::-ms-reveal, input::-ms-clear { display: none !important; }
    </style>
</head>
<body>
    <canvas id="light-particles"></canvas>

    <form id="form1" runat="server">
        <asp:ScriptManager runat="server" />

        <div class="login-card">
            <div class="login-header">
                <div class="brand-badge">
                    <i class="bi bi-mortarboard-fill"></i>
                </div>
                <h4>HỆ THỐNG QUẢN LÝ</h4>
                <small>Trung tâm Tin học Ngôi Sao Việt</small>
            </div>

            <div class="login-body">
                <asp:Panel ID="pnlLoi" runat="server" Visible="false" CssClass="alert alert-danger py-2 small fw-semibold text-center rounded-3">
                    <asp:Literal ID="litLoi" runat="server" />
                </asp:Panel>

                <div class="mb-3">
                    <label class="field-label">Tên đăng nhập / Mã tài khoản</label>
                    <div class="input-group clean-input-group">
                        <span class="input-group-text"><i class="bi bi-person"></i></span>
                        <asp:TextBox ID="txtTaiKhoan" runat="server" CssClass="form-control" placeholder="Nhập mã, email hoặc SĐT..." />
                    </div>
                </div>

                <div class="mb-4">
                    <label class="field-label">Mật khẩu</label>
                    <div class="input-group clean-input-group">
                        <span class="input-group-text"><i class="bi bi-lock"></i></span>
                        <asp:TextBox ID="txtMatKhau" runat="server" CssClass="form-control has-eye-btn" TextMode="Password" placeholder="Nhập mật khẩu..." />
                        <button type="button" class="btn btn-eye-toggle" tabindex="-1" onclick="toggleHienMatKhauLogin('<%= txtMatKhau.ClientID %>', this)" title="Hiện/Ẩn mật khẩu">
                            <i class="bi bi-eye"></i>
                        </button>
                    </div>
                </div>

                <asp:Button ID="btnDangNhap" runat="server" Text="ĐĂNG NHẬP" CssClass="btn btn-login-primary w-100" OnClick="btnDangNhap_Click" />

                <hr class="divider-line" />

                <div class="d-grid">
                    <button type="button" class="btn btn-orange-register" data-bs-toggle="modal" data-bs-target="#modalDangKy">
                        <i class="bi bi-person-plus-fill me-1"></i> Học viên Tự Đăng ký Tài khoản
                    </button>
                </div>
            </div>
        </div>

        <!-- POPUP HỌC VIÊN TỰ ĐĂNG KÝ (NỀN CAM) -->
        <div class="modal fade" id="modalDangKy" tabindex="-1" aria-hidden="true">
            <div class="modal-dialog modal-dialog-centered modal-dialog-scrollable">
                <div class="modal-content shadow-lg">
                    <asp:UpdatePanel ID="upDangKy" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <div class="modal-header text-white">
                                <h5 class="modal-title fw-bold"><i class="bi bi-person-badge me-2"></i>Đăng ký Tài khoản Học viên</h5>
                                <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal" aria-label="Close"></button>
                            </div>
                            <div class="modal-body p-3 p-sm-4">
                                <div id="divLoiDK" class="alert alert-danger py-2 small fw-semibold mb-3 d-none">
                                    <i class="bi bi-exclamation-circle-fill me-1"></i>
                                    <span id="txtLoiDK"></span>
                                </div>
                                <asp:Panel ID="pnlLoiDK" runat="server" Visible="false" CssClass="alert alert-danger py-2 small fw-semibold mb-3">
                                    <i class="bi bi-exclamation-circle-fill me-1"></i>
                                    <asp:Literal ID="litLoiDK" runat="server" />
                                </asp:Panel>

                                <div class="row g-3">
                                    <div class="col-12">
                                        <label class="field-label">Họ và tên (*)</label>
                                        <asp:TextBox ID="txtDKHoTen" runat="server" ClientIDMode="Static" CssClass="form-control" oninput="anLoiDK();" />
                                    </div>
                                    <div class="col-12 col-sm-6">
                                        <label class="field-label">Ngày sinh</label>
                                        <asp:TextBox ID="txtDKNgaySinh" runat="server" ClientIDMode="Static" TextMode="Date" CssClass="form-control" />
                                    </div>
                                    <div class="col-12 col-sm-6">
                                        <label class="field-label">Giới tính</label>
                                        <asp:DropDownList ID="ddlDKGioiTinh" runat="server" ClientIDMode="Static" CssClass="form-select">
                                            <asp:ListItem Text="Nam" Value="Nam" />
                                            <asp:ListItem Text="Nữ" Value="Nữ" />
                                        </asp:DropDownList>
                                    </div>
                                    <div class="col-12 col-sm-6">
                                        <label class="field-label">Điện thoại (*)</label>
                                        <asp:TextBox ID="txtDKDienThoai" runat="server" ClientIDMode="Static" CssClass="form-control" oninput="anLoiDK();" placeholder="0xxxxxxxxx" />
                                    </div>
                                    <div class="col-12 col-sm-6">
                                        <label class="field-label">Email</label>
                                        <asp:TextBox ID="txtDKEmail" runat="server" ClientIDMode="Static" CssClass="form-control" oninput="anLoiDK();" />
                                    </div>
                                    <div class="col-12">
                                        <label class="field-label">Địa chỉ</label>
                                        <asp:TextBox ID="txtDKDiaChi" runat="server" ClientIDMode="Static" CssClass="form-control" />
                                    </div>
                                    <div class="col-12">
                                        <label class="field-label">Mật khẩu đăng nhập (*)</label>
                                        <div class="input-group">
                                            <asp:TextBox ID="txtDKMatKhau" runat="server" ClientIDMode="Static" TextMode="Password"
                                                CssClass="form-control" autocomplete="new-password" oninput="anLoiDK();" placeholder="Tối thiểu 6 ký tự..." />
                                            <button type="button" class="btn btn-outline-secondary" tabindex="-1" onclick="toggleHienMatKhauLogin('txtDKMatKhau', this)" title="Hiện/Ẩn mật khẩu">
                                                <i class="bi bi-eye"></i>
                                            </button>
                                        </div>
                                    </div>
                                    <div class="col-12">
                                        <label class="field-label">Xác nhận mật khẩu (*)</label>
                                        <div class="input-group">
                                            <asp:TextBox ID="txtDKMatKhauXN" runat="server" ClientIDMode="Static" TextMode="Password"
                                                CssClass="form-control" autocomplete="new-password" oninput="anLoiDK();" placeholder="Nhập lại mật khẩu..." />
                                            <button type="button" class="btn btn-outline-secondary" tabindex="-1" onclick="toggleHienMatKhauLogin('txtDKMatKhauXN', this)" title="Hiện/Ẩn mật khẩu">
                                                <i class="bi bi-eye"></i>
                                            </button>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            <div class="modal-footer justify-content-between bg-light">
                                <small class="text-danger fw-medium">(*) Bắt buộc nhập</small>
                                <div class="d-flex gap-2">
                                    <button type="button" class="btn btn-outline-secondary rounded-pill px-3" data-bs-dismiss="modal">Hủy</button>
                                    <asp:Button ID="btnDangKyTK" runat="server" Text="Đăng ký & Đăng nhập ngay" CssClass="btn btn-orange-register px-4"
                                        style="min-height: 38px; font-size: 13px;"
                                        OnClientClick="return kiemTraFormDangKy();" OnClick="btnDangKyTK_Click" />
                                </div>
                            </div>
                        </ContentTemplate>
                        <Triggers>
                            <asp:AsyncPostBackTrigger ControlID="btnDangKyTK" EventName="Click" />
                        </Triggers>
                    </asp:UpdatePanel>
                </div>
            </div>
        </div>
    </form>

    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/js/bootstrap.bundle.min.js"></script>
    <script>
        // @ts-nocheck
        (function () {
            const canvas = document.getElementById('light-particles');
            const ctx = canvas.getContext('2d');
            let w, h, particles = [];
            const mouse = { x: null, y: null, radius: 165 };
            const colors = ['#4F46E5', '#6366F1', '#F97316', '#0EA5E9', '#8B5CF6'];

            function resize() {
                w = canvas.width = window.innerWidth;
                h = canvas.height = window.innerHeight;
            }
            window.addEventListener('resize', resize);
            window.addEventListener('mousemove', e => { mouse.x = e.clientX; mouse.y = e.clientY; });
            window.addEventListener('mouseout', () => { mouse.x = null; mouse.y = null; });
            resize();

            const COUNT = window.innerWidth < 768 ? 65 : 135;
            for (let i = 0; i < COUNT; i++) {
                particles.push({
                    x: Math.random() * w,
                    y: Math.random() * h,
                    vx: (Math.random() - 0.5) * 0.55,
                    vy: (Math.random() - 0.5) * 0.55,
                    r: Math.random() * 2.2 + 1,
                    color: colors[Math.floor(Math.random() * colors.length)],
                    alpha: Math.random() * 0.45 + 0.25
                });
            }

            function animate() {
                ctx.clearRect(0, 0, w, h);
                for (let i = 0; i < particles.length; i++) {
                    const p = particles[i];
                    p.x += p.vx;
                    p.y += p.vy;
                    if (p.x < 0 || p.x > w) p.vx *= -1;
                    if (p.y < 0 || p.y > h) p.vy *= -1;

                    if (mouse.x !== null) {
                        const dx = mouse.x - p.x;
                        const dy = mouse.y - p.y;
                        const dist = Math.hypot(dx, dy);
                        if (dist < mouse.radius) {
                            p.x += dx * 0.018;
                            p.y += dy * 0.018;
                            ctx.beginPath();
                            ctx.strokeStyle = `rgba(79, 70, 229, ${(1 - dist / mouse.radius) * 0.35})`;
                            ctx.lineWidth = 1;
                            ctx.moveTo(p.x, p.y);
                            ctx.lineTo(mouse.x, mouse.y);
                            ctx.stroke();
                        }
                    }

                    ctx.beginPath();
                    ctx.globalAlpha = p.alpha;
                    ctx.fillStyle = p.color;
                    ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2);
                    ctx.fill();
                    ctx.globalAlpha = 1;

                    for (let j = i + 1; j < particles.length; j++) {
                        const p2 = particles[j];
                        const d = Math.hypot(p.x - p2.x, p.y - p2.y);
                        if (d < 105) {
                            ctx.beginPath();
                            ctx.strokeStyle = `rgba(99, 102, 241, ${(1 - d / 105) * 0.16})`;
                            ctx.lineWidth = 0.7;
                            ctx.moveTo(p.x, p.y);
                            ctx.lineTo(p2.x, p2.y);
                            ctx.stroke();
                        }
                    }
                }
                requestAnimationFrame(animate);
            }
            animate();
        })();

        function toggleHienMatKhauLogin(inputId, btn) {
            var inp = document.getElementById(inputId);
            if (!inp) return;
            var icon = btn.querySelector('i');
            if (inp.type === 'password') {
                inp.type = 'text';
                if (icon) { icon.classList.remove('bi-eye'); icon.classList.add('bi-eye-slash'); }
            } else {
                inp.type = 'password';
                if (icon) { icon.classList.remove('bi-eye-slash'); icon.classList.add('bi-eye'); }
            }
        }

        function anLoiDK() {
            var div = document.getElementById('divLoiDK');
            if (div && !div.classList.contains('d-none')) div.classList.add('d-none');
        }

        function hienLoiDKClient(msg) {
            var div = document.getElementById('divLoiDK');
            var span = document.getElementById('txtLoiDK');
            if (div && span) {
                span.innerText = msg;
                div.classList.remove('d-none');
            }
        }

        function kiemTraFormDangKy() {
            anLoiDK();
            var hoTen = (document.getElementById('txtDKHoTen')?.value || '').trim();
            var sdt = (document.getElementById('txtDKDienThoai')?.value || '').trim();
            var mk = (document.getElementById('txtDKMatKhau')?.value || '').trim();
            var mkXN = (document.getElementById('txtDKMatKhauXN')?.value || '').trim();

            if (!hoTen) { hienLoiDKClient('Vui lòng nhập Họ và tên!'); document.getElementById('txtDKHoTen')?.focus(); return false; }
            if (!sdt || !/^0\d{9}$/.test(sdt)) { hienLoiDKClient('Số điện thoại không hợp lệ (phải gồm 10 chữ số và bắt đầu bằng số 0)!'); document.getElementById('txtDKDienThoai')?.focus(); return false; }
            if (!mk) { hienLoiDKClient('Vui lòng nhập Mật khẩu đăng nhập!'); document.getElementById('txtDKMatKhau')?.focus(); return false; }
            if (mk.indexOf(' ') !== -1) { hienLoiDKClient('Mật khẩu không được chứa khoảng trắng!'); document.getElementById('txtDKMatKhau')?.focus(); return false; }
            if (mk.length < 6 || mk.length > 50) { hienLoiDKClient('Mật khẩu phải từ 6 đến 50 ký tự!'); document.getElementById('txtDKMatKhau')?.focus(); return false; }
            if (mk === sdt) { hienLoiDKClient('Mật khẩu không được trùng với Số điện thoại!'); document.getElementById('txtDKMatKhau')?.focus(); return false; }
            if (!mkXN) { hienLoiDKClient('Vui lòng nhập Xác nhận mật khẩu!'); document.getElementById('txtDKMatKhauXN')?.focus(); return false; }
            if (mk !== mkXN) { hienLoiDKClient('Xác nhận mật khẩu mới không khớp!'); document.getElementById('txtDKMatKhauXN')?.focus(); return false; }
            return true;
        }
    </script>
</body>
</html>
