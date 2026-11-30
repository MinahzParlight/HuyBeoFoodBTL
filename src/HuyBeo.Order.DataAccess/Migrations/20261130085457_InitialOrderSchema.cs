using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HuyBeo.Order.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrderSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CHI_NHANH",
                columns: table => new
                {
                    BranchId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenChiNhanh = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHI_NHANH", x => x.BranchId);
                });

            migrationBuilder.CreateTable(
                name: "MON_AN",
                columns: table => new
                {
                    MonAnId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    TenDanhMuc = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TenMon = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DonGia = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HinhAnhUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ConHang = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MON_AN", x => x.MonAnId);
                    table.ForeignKey(
                        name: "FK_MON_AN_CHI_NHANH_BranchId",
                        column: x => x.BranchId,
                        principalTable: "CHI_NHANH",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PHIEN_ORDER",
                columns: table => new
                {
                    PhienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    MaToken = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ThoiGianTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianHetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEN_ORDER", x => x.PhienId);
                    table.ForeignKey(
                        name: "FK_PHIEN_ORDER_CHI_NHANH_BranchId",
                        column: x => x.BranchId,
                        principalTable: "CHI_NHANH",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DON_HANG",
                columns: table => new
                {
                    OrderId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    PhienId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SoThuTu = table.Column<int>(type: "int", nullable: false),
                    LoaiDon = table.Column<byte>(type: "tinyint", nullable: false),
                    TrangThaiDon = table.Column<byte>(type: "tinyint", nullable: false),
                    TongTienTamTinh = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChuChung = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NguoiXacNhanId = table.Column<int>(type: "int", nullable: true),
                    ThoiGianTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DON_HANG", x => x.OrderId);
                    table.ForeignKey(
                        name: "FK_DON_HANG_CHI_NHANH_BranchId",
                        column: x => x.BranchId,
                        principalTable: "CHI_NHANH",
                        principalColumn: "BranchId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DON_HANG_PHIEN_ORDER_PhienId",
                        column: x => x.PhienId,
                        principalTable: "PHIEN_ORDER",
                        principalColumn: "PhienId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CHI_TIET_DON_HANG",
                columns: table => new
                {
                    OrderDetailId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<long>(type: "bigint", nullable: false),
                    MonAnId = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    DonGiaTaiThoiDiem = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChuMon = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TrangThaiCheBien = table.Column<byte>(type: "tinyint", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHI_TIET_DON_HANG", x => x.OrderDetailId);
                    table.CheckConstraint("CK_ChiTietDonHang_SoLuong", "[SoLuong] > 0");
                    table.ForeignKey(
                        name: "FK_CHI_TIET_DON_HANG_DON_HANG_OrderId",
                        column: x => x.OrderId,
                        principalTable: "DON_HANG",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CHI_TIET_DON_HANG_MON_AN_MonAnId",
                        column: x => x.MonAnId,
                        principalTable: "MON_AN",
                        principalColumn: "MonAnId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CHI_NHANH",
                columns: new[] { "BranchId", "DangHoatDong", "DiaChi", "TenChiNhanh" },
                values: new object[] { 1, true, "123 Nguyễn Trãi, Thanh Xuân, Hà Nội", "Huy Béo Food - Chi nhánh 1" });

            migrationBuilder.InsertData(
                table: "MON_AN",
                columns: new[] { "MonAnId", "BranchId", "ConHang", "DonGia", "HinhAnhUrl", "MoTa", "TenDanhMuc", "TenMon" },
                values: new object[,]
                {
                    { 1, 1, true, 50000m, "/images/menu/pho-bo.jpg", "Nước dùng ninh xương 12 giờ, thịt bò tươi mềm", "Món chính", "Phở bò tái chín" },
                    { 2, 1, true, 45000m, "/images/menu/bun-cha.jpg", "Chả nướng than hoa, nước chấm đu đủ xanh", "Món chính", "Bún chả Hà Nội" },
                    { 3, 1, true, 55000m, "/images/menu/com-tam.jpg", "Sườn nướng mật ong, bì thính, chả trứng hấp", "Món chính", "Cơm tấm sườn bì chả" },
                    { 4, 1, true, 55000m, "/images/menu/bun-bo-hue.jpg", "Giò heo, chả cua, nạm bò chuẩn vị Huế", "Món chính", "Bún bò Huế đặc biệt" },
                    { 5, 1, true, 25000m, "/images/menu/nem-ran.jpg", "Nhân thịt, mộc nhĩ, miến dong chiên vàng giòn", "Món phụ", "Nem rán giòn (3 chiếc)" }
                });

            migrationBuilder.InsertData(
                table: "MON_AN",
                columns: new[] { "MonAnId", "BranchId", "ConHang", "DonGia", "HinhAnhUrl", "MoTa", "TenDanhMuc", "TenMon" },
                values: new object[] { 6, 1, false, 10000m, "/images/menu/quay-nong.jpg", "Ăn kèm phở hoặc bún", "Món phụ", "Quẩy nóng giòn" });

            migrationBuilder.InsertData(
                table: "MON_AN",
                columns: new[] { "MonAnId", "BranchId", "ConHang", "DonGia", "HinhAnhUrl", "MoTa", "TenDanhMuc", "TenMon" },
                values: new object[,]
                {
                    { 7, 1, true, 5000m, "/images/menu/tra-da.jpg", "Trà mạn ướp hoa nhài mát lạnh", "Đồ uống", "Trà đá" },
                    { 8, 1, true, 20000m, "/images/menu/tra-chanh.jpg", "Chanh tươi, mật ong nguyên chất", "Đồ uống", "Trà chanh mật ong" }
                });

            migrationBuilder.InsertData(
                table: "PHIEN_ORDER",
                columns: new[] { "PhienId", "BranchId", "MaToken", "ThoiGianHetHan", "ThoiGianTao", "TrangThai" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), 1, "QR-HUYBEO-CN1-TEST2026", new DateTime(2027, 12, 31, 23, 59, 59, 0, DateTimeKind.Utc), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), (byte)1 });

            migrationBuilder.CreateIndex(
                name: "IX_CHI_TIET_DON_HANG_MonAnId",
                table: "CHI_TIET_DON_HANG",
                column: "MonAnId");

            migrationBuilder.CreateIndex(
                name: "IX_CHI_TIET_DON_HANG_OrderId",
                table: "CHI_TIET_DON_HANG",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DON_HANG_PhienId",
                table: "DON_HANG",
                column: "PhienId");

            migrationBuilder.CreateIndex(
                name: "IX_DonHang_Branch_Date_Status",
                table: "DON_HANG",
                columns: new[] { "BranchId", "ThoiGianTao", "TrangThaiDon" },
                descending: new[] { false, true, false });

            migrationBuilder.CreateIndex(
                name: "IX_MON_AN_BranchId",
                table: "MON_AN",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEN_ORDER_BranchId",
                table: "PHIEN_ORDER",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PhienOrder_MaToken",
                table: "PHIEN_ORDER",
                column: "MaToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CHI_TIET_DON_HANG");

            migrationBuilder.DropTable(
                name: "DON_HANG");

            migrationBuilder.DropTable(
                name: "MON_AN");

            migrationBuilder.DropTable(
                name: "PHIEN_ORDER");

            migrationBuilder.DropTable(
                name: "CHI_NHANH");
        }
    }
}
