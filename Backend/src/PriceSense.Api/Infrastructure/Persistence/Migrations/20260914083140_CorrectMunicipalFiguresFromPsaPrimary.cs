using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PriceSense.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorrectMunicipalFiguresFromPsaPrimary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 5943, 330.65m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 8092, 169.84m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 4270, 122.79m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 2723, 291.44m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 3372, 292.27m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 5801, 265.80m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 8115, 240.10m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 3984, 141.20m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 2693, 160.01m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "households", "land_area_sq_km" },
                values: new object[] { 3173, 290.60m });
        }
    }
}
