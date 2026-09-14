using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PriceSense.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandedReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "barangays",
                table: "municipalities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "coastal_waters",
                table: "municipalities",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "economic_profile",
                table: "municipalities",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "households",
                table: "municipalities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "income_class",
                table: "municipalities",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "land_area_sq_km",
                table: "municipalities",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "population",
                table: "municipalities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "poverty_incidence_percent",
                table: "municipalities",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "psgc_code",
                table: "municipalities",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "category",
                table: "commodities",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<int>(
                name: "display_order",
                table: "commodities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "local_name",
                table: "commodities",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "commodities",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tier",
                table: "commodities",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "barangays", "coastal_waters", "economic_profile", "households", "income_class", "land_area_sq_km", "population", "poverty_incidence_percent", "psgc_code" },
                values: new object[] { 14, "Philippine Sea", "Nickel mining is the dominant formal industry.", 5801, "1st", 265.80m, 25672, 10.68m, "1606807000" });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "barangays", "coastal_waters", "economic_profile", "households", "income_class", "land_area_sq_km", "population", "poverty_incidence_percent", "psgc_code" },
                values: new object[] { 17, "Philippine Sea", "Agriculture (rice, coconut), animal breeding and coastal fishing. Largest population of the five and the cluster's commercial and higher-education centre.", 8115, "1st", 240.10m, 34233, 12.31m, "1606805000" });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "barangays", "coastal_waters", "economic_profile", "households", "income_class", "land_area_sq_km", "population", "poverty_incidence_percent", "psgc_code" },
                values: new object[] { 14, "Philippine Sea", "Rice on San Manuel silt loam. The Carac-an River irrigates Madrid and Cantilan; fish cage and pen operate at Daan Union.", 3984, "3rd", 141.20m, 16872, 12.10m, "1606813000" });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "barangays", "coastal_waters", "economic_profile", "households", "income_class", "land_area_sq_km", "population", "poverty_incidence_percent", "psgc_code" },
                values: new object[] { 8, "Lanuza Bay", null, 2693, "4th", 160.01m, 11859, 18.33m, "1606806000" });

            migrationBuilder.UpdateData(
                table: "municipalities",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "barangays", "coastal_waters", "economic_profile", "households", "income_class", "land_area_sq_km", "population", "poverty_incidence_percent", "psgc_code" },
                values: new object[] { 13, "Lanuza Bay", "Agriculture, fishing and eco-tourism. Lanuza Bay is the cluster's fishing ground; the Lanuza Surfing Site is a Department of Tourism listed destination.", 3173, "3rd", 290.60m, 13750, 17.55m, "1606810000" });

            migrationBuilder.CreateIndex(
                name: "ix_municipalities_psgc_code",
                table: "municipalities",
                column: "psgc_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_commodities_category_display_order",
                table: "commodities",
                columns: new[] { "category", "display_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_municipalities_psgc_code",
                table: "municipalities");

            migrationBuilder.DropIndex(
                name: "ix_commodities_category_display_order",
                table: "commodities");

            migrationBuilder.DropColumn(
                name: "barangays",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "coastal_waters",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "economic_profile",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "households",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "income_class",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "land_area_sq_km",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "population",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "poverty_incidence_percent",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "psgc_code",
                table: "municipalities");

            migrationBuilder.DropColumn(
                name: "display_order",
                table: "commodities");

            migrationBuilder.DropColumn(
                name: "local_name",
                table: "commodities");

            migrationBuilder.DropColumn(
                name: "note",
                table: "commodities");

            migrationBuilder.DropColumn(
                name: "tier",
                table: "commodities");

            migrationBuilder.AlterColumn<string>(
                name: "category",
                table: "commodities",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(24)",
                oldMaxLength: 24);
        }
    }
}
