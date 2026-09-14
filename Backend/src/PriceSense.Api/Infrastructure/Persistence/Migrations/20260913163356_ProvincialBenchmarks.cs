using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PriceSense.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProvincialBenchmarks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "psa_label",
                table: "commodities",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "psa_table_id",
                table: "commodities",
                type: "character varying(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "benchmark_observations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    commodity_id = table.Column<int>(type: "integer", nullable: false),
                    period = table.Column<DateOnly>(type: "date", nullable: false),
                    price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    geography = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    dataset_import_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_benchmark_observations", x => x.id);
                    table.ForeignKey(
                        name: "fk_benchmark_observations_commodities_commodity_id",
                        column: x => x.commodity_id,
                        principalTable: "commodities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_benchmark_observations_dataset_imports_dataset_import_id",
                        column: x => x.dataset_import_id,
                        principalTable: "dataset_imports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_benchmark_observations_dataset_import_id",
                table: "benchmark_observations",
                column: "dataset_import_id");

            migrationBuilder.CreateIndex(
                name: "ux_benchmark_observations_commodity_period_geography",
                table: "benchmark_observations",
                columns: new[] { "commodity_id", "period", "geography" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "benchmark_observations");

            migrationBuilder.DropColumn(
                name: "psa_label",
                table: "commodities");

            migrationBuilder.DropColumn(
                name: "psa_table_id",
                table: "commodities");
        }
    }
}
