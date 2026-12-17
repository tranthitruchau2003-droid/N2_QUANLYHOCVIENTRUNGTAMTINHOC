<%@ Page Title="Báo cáo & Thống kê" Language="C#" MasterPageFile="~/MasterPage.master" AutoEventWireup="true" CodeBehind="BaoCaoThongKe.aspx.cs" Inherits="N2_QUANLYHOCVIENTRUNGTAMTINHOC.Views.BaoCao.BaoCaoThongKe" %>

<asp:Content ID="Content1" ContentPlaceHolderID="TitleContent" runat="server">Báo cáo &amp; Thống kê</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="HeadContent" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        .stat-card {
            background: #fff;
            border-radius: 14px;
            padding: 16px 20px;
            box-shadow: 0 2px 10px rgba(0, 0, 0, 0.05);
            border: 1px solid #eef2f7;
            border-top: 4px solid #1677D2;
            height: 100%;
        }
        .stat-card.purple { border-top-color: #6f42c1; }
        .stat-card.blue { border-top-color: #0d6efd; }
        .stat-card.green { border-top-color: #198754; }
        .stat-card.red { border-top-color: #dc3545; }
        .stat-label { font-size: 0.85rem; color: #5c6b7a; font-weight: 600; margin-bottom: 6px; }
        .stat-value { font-size: 1.55rem; font-weight: 800; line-height: 1.2; }

        .pagination-ys { padding: 10px 15px; }
        .pagination-ys table > tbody > tr > td { display: inline-block; margin: 0 3px; }
        .pagination-ys table > tbody > tr > td > a,
        .pagination-ys table > tbody > tr > td > span {
            display: inline-flex; align-items: center; justify-content: center; min-width: 34px; height: 34px;
            padding: 0 10px; font-size: 0.9rem; font-weight: 600; text-decoration: none; border-radius: 6px;
            border: 1px solid #dee2e6; color: #1677D2; background-color: #ffffff; transition: all 0.2s;
        }
        .pagination-ys table > tbody > tr > td > span { background-color: #1677D2; color: #ffffff; border-color: #1677D2; }
        .pagination-ys table > tbody > tr > td > a:hover { background-color: #EAF4FF; border-color: #1677D2; }
    </style>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">

    <!-- 4 Ô TỔNG KẾT -->
    <div class="row g-3 mb-4">
        <div class="col-12 col-sm-6 col-xl-3">
            <div class="stat-card purple">
                <div class="stat-label"><i class="bi bi-calendar-range me-1"></i>Kỳ thống kê đang xem</div>
                <div class="stat-value" style="color: #6f42c1;">
                    <asp:Literal ID="litKyDangXem" runat="server" Text="Tất cả năm" />
                </div>
            </div>
        </div>
        <div class="col-12 col-sm-6 col-xl-3">
            <div class="stat-card blue">
                <div class="stat-label"><i class="bi bi-people-fill me-1"></i>Tổng lượt Đăng ký</div>
                <div class="stat-value text-primary">
                    <asp:Literal ID="litTongDK" runat="server" Text="0 lượt" />
                </div>
            </div>
        </div>
        <div class="col-12 col-sm-6 col-xl-3">
            <div class="stat-card green">
                <div class="stat-label"><i class="bi bi-cash-stack me-1"></i>Tổng Thực thu</div>
                <div class="stat-value text-success">
                    <asp:Literal ID="litTongThu" runat="server" Text="0 đ" />
                </div>
            </div>
        </div>
        <div class="col-12 col-sm-6 col-xl-3">
            <div class="stat-card red">
                <div class="stat-label"><i class="bi bi-exclamation-circle me-1"></i>Học phí Còn nợ</div>
                <div class="stat-value text-danger">
                    <asp:Literal ID="litTongNo" runat="server" Text="0 đ" />
                </div>
            </div>
        </div>
    </div>

    <!-- MỤC 1: DANH SÁCH HỌC VIÊN THEO KHÓA, LỚP & HỌC PHÍ -->
    <div class="card card-custom mb-4">
        <div class="card-header bg-white py-3 d-flex justify-content-between align-items-center flex-wrap gap-2">
            <h6 class="fw-bold mb-0 text-dark">
                <i class="bi bi-people-fill text-primary me-2"></i>1. Danh sách Học viên theo Khóa học, Lớp học &amp; Tình trạng Học phí
            </h6>
            <div class="d-flex gap-2 flex-wrap">
                <asp:Button ID="btnXuatThongKeSoLopHV" runat="server" Text="Xuất Excel Số lớp / HV"
                    CssClass="btn btn-sm btn-outline-success fw-semibold" OnClick="btnXuatThongKeSoLopHV_Click" />
                <asp:Button ID="btnXuatDSHocVien" runat="server" Text="Xuất Excel Danh sách Học viên"
                    CssClass="btn btn-sm btn-success fw-semibold" OnClick="btnXuatDSHocVien_Click" />
            </div>
        </div>
        <div class="card-body">
            <!-- BỘ LỌC (MẶC ĐỊNH SẮP XẾP TÊN A -> Z) -->
            <div class="row g-2 align-items-end mb-3">
                <div class="col-12 col-md-6 col-xl-2">
                    <label class="form-label small fw-bold mb-1">Lọc theo Khóa học</label>
                    <asp:DropDownList ID="ddlLocKhoaHoc" runat="server" CssClass="form-select form-select-sm"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlLocKhoaHoc_SelectedIndexChanged" />
                </div>
                <div class="col-12 col-md-6 col-xl-2">
                    <label class="form-label small fw-bold mb-1">Lọc theo Lớp học</label>
                    <asp:DropDownList ID="ddlLocLopHoc" runat="server" CssClass="form-select form-select-sm"
                        AutoPostBack="true" OnSelectedIndexChanged="BoLocHocVien_Changed" />
                </div>
                <div class="col-12 col-md-6 col-xl-2">
                    <label class="form-label small fw-bold mb-1">Tháng / Năm ĐK</label>
                    <asp:DropDownList ID="ddlLocThangNamHV" runat="server" CssClass="form-select form-select-sm"
                        AutoPostBack="true" OnSelectedIndexChanged="BoLocHocVien_Changed" />
                </div>
                <div class="col-12 col-md-6 col-xl-3">
                    <label class="form-label small fw-bold mb-1">Trạng thái Học phí</label>
                    <asp:DropDownList ID="ddlLocTrangThaiHP" runat="server" CssClass="form-select form-select-sm"
                        AutoPostBack="true" OnSelectedIndexChanged="BoLocHocVien_Changed">
                        <asp:ListItem Value="">-- Tất cả trạng thái --</asp:ListItem>
                        <asp:ListItem Value="DaDongDu">Đã đóng đủ</asp:ListItem>
                        <asp:ListItem Value="ConNoMotPhan">Còn nợ một phần</asp:ListItem>
                        <asp:ListItem Value="ChuaDong">Chưa đóng</asp:ListItem>
                        <asp:ListItem Value="ChoHoanTien">Chưa hoàn tiền (Chờ duyệt)</asp:ListItem>
                        <asp:ListItem Value="ChuaHoanTien">Chưa hoàn tiền</asp:ListItem>
                        <asp:ListItem Value="DaHoanTien">Đã hoàn tiền</asp:ListItem>
                        <asp:ListItem Value="DaHuyLop">Đã hủy lớp (0 đ)</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="col-12 col-xl-3">
                    <label class="form-label small fw-bold mb-1">Tìm nhanh học viên</label>
                    <div class="d-flex gap-1">
                        <div class="position-relative flex-grow-1">
                            <asp:TextBox ID="txtTimHVLoc" runat="server" ClientIDMode="Static" TextMode="Search"
                                CssClass="form-control form-control-sm" placeholder="Mã HV, Họ tên, SĐT..."
                                autocomplete="off" onfocus="this.select();" />
                            <div id="goiYHVLoc" class="list-group shadow position-absolute w-100"
                                style="top: 100%; left: 0; z-index: 1050; max-height: 200px; overflow-y: auto; display: none;">
                                <asp:Literal ID="litGoiY" runat="server" />
                            </div>
                        </div>
                        <asp:Button ID="btnLocHV" runat="server" ClientIDMode="Static" Text="Lọc"
                            CssClass="btn btn-sm btn-primary-gradient px-3" OnClick="BoLocHocVien_Changed" />
                    </div>
                </div>
            </div>

            <!-- BẢNG DANH SÁCH HỌC VIÊN -->
            <div class="table-responsive">
                <asp:GridView ID="gvDSHocVienLoc" runat="server" CssClass="table table-hover table-custom align-middle mb-0"
                    AutoGenerateColumns="false" AllowPaging="true" PageSize="10"
                    OnPageIndexChanging="gvDSHocVienLoc_PageIndexChanging"
                    EmptyDataText="Không có học viên nào khớp với bộ lọc hiện tại.">
                    <PagerSettings Mode="NumericFirstLast" FirstPageText="&laquo;" LastPageText="&raquo;" PreviousPageText="&lsaquo;" NextPageText="&rsaquo;" PageButtonCount="5" />
                    <PagerStyle CssClass="pagination-ys" HorizontalAlign="Center" />
                    <Columns>
                        <asp:BoundField DataField="madangky" HeaderText="Mã ĐK" ItemStyle-CssClass="text-nowrap" />
                        <asp:BoundField DataField="ngaydangky" HeaderText="Ngày ĐK" DataFormatString="{0:dd/MM/yyyy}" ItemStyle-CssClass="text-nowrap text-muted small" />
                        <asp:BoundField DataField="mahocvien" HeaderText="Mã HV" ItemStyle-CssClass="text-nowrap" />
                        <asp:TemplateField HeaderText="Họ tên Học viên">
                            <ItemTemplate>
                                <a href='<%# ResolveUrl("~/Views/PhieuThu/QuanLyPhieuThu.aspx?madk=" + HttpUtility.UrlEncode(Convert.ToString(Eval("madangky")))) %>'
                                   class="fw-bold text-primary text-decoration-none" title="Bấm để mở Phiếu thu của hồ sơ này">
                                    <%# HttpUtility.HtmlEncode(Convert.ToString(Eval("hoten"))) %> <i class="bi bi-box-arrow-up-right small"></i>
                                </a>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="dienthoai" HeaderText="Điện thoại" ItemStyle-CssClass="text-nowrap" />
                        <asp:BoundField DataField="tenkhoahoc" HeaderText="Khóa học" />
                        <asp:BoundField DataField="tenlop" HeaderText="Lớp học" />
                        <asp:BoundField DataField="hocphi" HeaderText="Học phí" DataFormatString="{0:N0} đ" ItemStyle-CssClass="text-nowrap text-end" />
                        <asp:BoundField DataField="dadong" HeaderText="Đã đóng" DataFormatString="{0:N0} đ" ItemStyle-CssClass="text-nowrap text-end fw-bold" />
                        <asp:BoundField DataField="conno" HeaderText="Còn nợ" DataFormatString="{0:N0} đ" ItemStyle-CssClass="text-nowrap text-end fw-bold" />
                        <asp:BoundField DataField="trangthaihp" HeaderText="Trạng thái" ItemStyle-CssClass="text-nowrap text-center fw-semibold" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>

    <!-- MỤC 2: TỔNG KẾT SỐ LƯỢNG HỌC VIÊN & DOANH THU THEO THÁNG / QUÝ / NĂM -->
    <div class="card card-custom mb-4">
        <div class="card-header bg-white py-3">
            <h6 class="fw-bold mb-3 text-dark">
                <i class="bi bi-bar-chart-fill text-primary me-2"></i>2. Tổng kết Số lượng Học viên &amp; Doanh thu theo Tháng / Quý / Năm
            </h6>
            <div class="d-flex flex-wrap gap-2 align-items-center">
                <asp:DropDownList ID="ddlNamThongKe" runat="server" CssClass="form-select form-select-sm" style="width: 165px;"
                    AutoPostBack="true" OnSelectedIndexChanged="BoLocThongKe_Changed" />
                <asp:DropDownList ID="ddlKyThongKe" runat="server" CssClass="form-select form-select-sm" style="width: 165px;"
                    AutoPostBack="true" OnSelectedIndexChanged="BoLocThongKe_Changed">
                    <asp:ListItem Value="">-- Cả năm --</asp:ListItem>
                    <asp:ListItem Value="Q1">Quý 1 (T1 - T3)</asp:ListItem>
                    <asp:ListItem Value="Q2">Quý 2 (T4 - T6)</asp:ListItem>
                    <asp:ListItem Value="Q3">Quý 3 (T7 - T9)</asp:ListItem>
                    <asp:ListItem Value="Q4">Quý 4 (T10 - T12)</asp:ListItem>
                    <asp:ListItem Value="M1">Tháng 1</asp:ListItem>
                    <asp:ListItem Value="M2">Tháng 2</asp:ListItem>
                    <asp:ListItem Value="M3">Tháng 3</asp:ListItem>
                    <asp:ListItem Value="M4">Tháng 4</asp:ListItem>
                    <asp:ListItem Value="M5">Tháng 5</asp:ListItem>
                    <asp:ListItem Value="M6">Tháng 6</asp:ListItem>
                    <asp:ListItem Value="M7">Tháng 7</asp:ListItem>
                    <asp:ListItem Value="M8">Tháng 8</asp:ListItem>
                    <asp:ListItem Value="M9">Tháng 9</asp:ListItem>
                    <asp:ListItem Value="M10">Tháng 10</asp:ListItem>
                    <asp:ListItem Value="M11">Tháng 11</asp:ListItem>
                    <asp:ListItem Value="M12">Tháng 12</asp:ListItem>
                </asp:DropDownList>
                <asp:DropDownList ID="ddlKhoaThongKe" runat="server" CssClass="form-select form-select-sm" style="width: 240px;"
                    AutoPostBack="true" OnSelectedIndexChanged="BoLocThongKe_Changed" />
                <asp:Button ID="btnXuatExcel" runat="server" Text="Xuất Excel Thống kê"
                    CssClass="btn btn-sm btn-success fw-semibold" OnClick="btnXuatExcel_Click" />
            </div>
        </div>
        <div class="card-body p-0">
            <div class="table-responsive">
                <asp:GridView ID="gvThongKeKH" runat="server" CssClass="table table-hover table-custom align-middle mb-0"
                    AutoGenerateColumns="false" ShowFooter="true"
                    EmptyDataText="Chưa có dữ liệu thống kê cho kỳ đã chọn.">
                    <Columns>
                        <asp:BoundField DataField="makhoahoc" HeaderText="Mã KH" ItemStyle-CssClass="fw-semibold text-nowrap" />
                        <asp:BoundField DataField="tenkhoahoc" HeaderText="Tên khóa học" />
                        <asp:BoundField DataField="soluongdk" HeaderText="Số lượng ĐK" DataFormatString="{0:N0}" ItemStyle-CssClass="fw-semibold text-primary text-center" HeaderStyle-CssClass="text-center" FooterStyle-CssClass="text-center" />
                        <asp:BoundField DataField="tongthucthu" HeaderText="Tổng thực thu" DataFormatString="{0:N0} đ" ItemStyle-CssClass="fw-bold text-success text-end text-nowrap" HeaderStyle-CssClass="text-end" FooterStyle-CssClass="text-end text-nowrap" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>

    <!-- MỤC 3: BIỂU ĐỒ TRỰC QUAN -->
    <div class="row g-3">
        <div class="col-12 col-lg-6">
            <div class="card card-custom h-100">
                <div class="card-header bg-white py-3">
                    <h6 class="fw-bold mb-0 text-dark">
                        <i class="bi bi-pie-chart-fill text-primary me-2"></i>Số lượng Đăng ký &amp; Doanh thu theo Khóa học
                    </h6>
                </div>
                <div class="card-body">
                    <canvas id="chartKhoaHoc" height="160"></canvas>
                </div>
            </div>
        </div>
        <div class="col-12 col-lg-6">
            <div class="card card-custom h-100">
                <div class="card-header bg-white py-3 d-flex justify-content-between align-items-center flex-wrap gap-2">
                    <h6 class="fw-bold mb-0 text-dark">
                        <i class="bi bi-graph-up-arrow text-success me-2"></i>Biểu đồ Doanh thu theo Thời gian
                    </h6>
                    <div class="d-flex gap-2">
                        <asp:DropDownList ID="ddlCheDoBieuDo" runat="server" CssClass="form-select form-select-sm" style="width: 130px;"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlNam_SelectedIndexChanged">
                            <asp:ListItem Value="Thang" Selected="True">Theo Tháng</asp:ListItem>
                            <asp:ListItem Value="Quy">Theo Quý</asp:ListItem>
                            <asp:ListItem Value="Nam">Theo Năm</asp:ListItem>
                        </asp:DropDownList>
                        <asp:DropDownList ID="ddlNam" runat="server" CssClass="form-select form-select-sm" style="width: 100px;"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlNam_SelectedIndexChanged" />
                    </div>
                </div>
                <div class="card-body">
                    <canvas id="chartThangNam" height="160"></canvas>
                </div>
            </div>
        </div>
    </div>

    <script>
        // @ts-nocheck
        function boDauTiengViet(str) {
            return (str || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
        }

        function thietLapGoiYHVLoc() {
            var input = document.getElementById('txtTimHVLoc');
            var list = document.getElementById('goiYHVLoc');
            var btn = document.getElementById('btnLocHV');
            if (!input || !list || !btn || input.dataset.bound === '1') return;
            input.dataset.bound = '1';

            var items = list.querySelectorAll('.goi-y-item');

            function locGoiY() {
                var kw = boDauTiengViet(input.value.trim());
                var coKQ = false;
                items.forEach(function (item) {
                    var txt = boDauTiengViet(item.innerText);
                    if (kw !== '' && txt.indexOf(kw) !== -1) {
                        item.style.display = 'block';
                        coKQ = true;
                    } else {
                        item.style.display = 'none';
                    }
                });
                list.style.display = coKQ ? 'block' : 'none';
            }

            input.addEventListener('input', function () {
                if (this.value.trim() === '') {
                    list.style.display = 'none';
                    btn.click();
                } else {
                    locGoiY();
                }
            });

            input.addEventListener('keydown', function (e) {
                if (e.key === 'Enter') {
                    e.preventDefault();
                    list.style.display = 'none';
                    btn.click();
                }
            });

            input.addEventListener('focus', function () {
                if (this.value.trim() !== '') locGoiY();
            });

            items.forEach(function (item) {
                item.addEventListener('mousedown', function (e) {
                    e.preventDefault();
                    input.value = this.getAttribute('data-value');
                    list.style.display = 'none';
                    btn.click();
                });
            });

            document.addEventListener('click', function (e) {
                if (!input.contains(e.target) && !list.contains(e.target)) {
                    list.style.display = 'none';
                }
            });
        }

        var _chartKH = null;
        var _chartTN = null;

        function veBieuDoBaoCao() {
            if (typeof Chart === 'undefined') return;

            var khLabels = JSON.parse('<%= JsonKHLabels %>');
            var khSoLuong = JSON.parse('<%= JsonKHSoLuong %>');
            var khDoanhThu = JSON.parse('<%= JsonKHDoanhThu %>');
            var tnLabels = JSON.parse('<%= JsonTNLabels %>');
            var tnDoanhThu = JSON.parse('<%= JsonTNDoanhThu %>');

            var ctxKH = document.getElementById('chartKhoaHoc');
            if (ctxKH) {
                if (_chartKH) _chartKH.destroy();
                _chartKH = new Chart(ctxKH, {
                    type: 'bar',
                    data: {
                        labels: khLabels,
                        datasets: [
                            {
                                label: 'Số lượng ĐK',
                                data: khSoLuong,
                                backgroundColor: 'rgba(22, 119, 210, 0.75)',
                                yAxisID: 'y'
                            },
                            {
                                label: 'Doanh thu (VNĐ)',
                                data: khDoanhThu,
                                type: 'line',
                                borderColor: '#198754',
                                backgroundColor: 'rgba(25, 135, 84, 0.15)',
                                tension: 0.3,
                                yAxisID: 'y1'
                            }
                        ]
                    },
                    options: {
                        responsive: true,
                        scales: {
                            y: { beginAtZero: true, position: 'left', title: { display: true, text: 'Lượt ĐK' } },
                            y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false }, title: { display: true, text: 'VNĐ' } }
                        }
                    }
                });
            }

            var ctxTN = document.getElementById('chartThangNam');
            if (ctxTN) {
                if (_chartTN) _chartTN.destroy();
                _chartTN = new Chart(ctxTN, {
                    type: 'bar',
                    data: {
                        labels: tnLabels,
                        datasets: [{
                            label: 'Doanh thu thực thu (VNĐ)',
                            data: tnDoanhThu,
                            backgroundColor: 'rgba(25, 135, 84, 0.75)',
                            borderRadius: 6
                        }]
                    },
                    options: {
                        responsive: true,
                        scales: {
                            y: { beginAtZero: true }
                        }
                    }
                });
            }
        }

        window.addEventListener('DOMContentLoaded', function () {
            thietLapGoiYHVLoc();
            veBieuDoBaoCao();
            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                    thietLapGoiYHVLoc();
                    veBieuDoBaoCao();
                });
            }
        });
    </script>
</asp:Content>
