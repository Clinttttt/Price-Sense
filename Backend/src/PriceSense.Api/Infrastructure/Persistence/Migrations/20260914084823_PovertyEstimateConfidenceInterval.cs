using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PriceSense.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PovertyEstimateConfidenceInterval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "poverty_incidence_lower90",
                table: "municipalities",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "poverty_incidence_upper90",
                table: "municipalities",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "poverty_incidence_lower90", "poverty_incidence_upper90" },
                values: new object[] { 7.40m, 13.95m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "poverty_incidence_lower90", "poverty_incidence_upper90" },
                values: new object[] { 10.28m, 14.34m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "poverty_incidence_lower90", "poverty_incidence_upper90" },
                values: new object[] { 9.62m, 14.58m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "poverty_incidence_lower90", "poverty_incidence_upper90" },
                values: new object[] { 12.95m, 23.71m });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "poverty_incidence_lower90", "poverty_incidence_upper90" },
                values: new object[] { 13.82m, 21.28m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "poverty_incidence_lower90",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "poverty_incidence_upper90",
                table: "municipalities");
        }
    }
}
