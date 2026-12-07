using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Notices.Data.Migrations;

/// <inheritdoc />
public partial class _20261207124941_AddUpUsagePerDay : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "counted",
            schema: "notices",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_counted", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "usage_days",
            schema: "notices",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                day = table.Column<DateOnly>(type: "date", nullable: false),
                kept_by = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                figures_cache_read_tokens = table.Column<long>(type: "bigint", nullable: false),
                figures_cache_written_tokens = table.Column<long>(type: "bigint", nullable: false),
                figures_cost = table.Column<decimal>(type: "numeric", nullable: false),
                figures_duration_ms = table.Column<long>(type: "bigint", nullable: false),
                figures_input_tokens = table.Column<long>(type: "bigint", nullable: false),
                figures_output_tokens = table.Column<long>(type: "bigint", nullable: false),
                figures_previews_opened = table.Column<int>(type: "integer", nullable: false),
                figures_runs = table.Column<int>(type: "integer", nullable: false),
                figures_runs_without_figures = table.Column<int>(type: "integer", nullable: false),
                figures_screenshots = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_usage_days", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_usage_days_workspace_id_kept_by_day",
            schema: "notices",
            table: "usage_days",
            columns: new[] { "workspace_id", "kept_by", "day" });

        migrationBuilder.CreateIndex(
            name: "ix_usage_days_workspace_id_kept_by_subject_id_day",
            schema: "notices",
            table: "usage_days",
            columns: new[] { "workspace_id", "kept_by", "subject_id", "day" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "counted",
            schema: "notices");

        migrationBuilder.DropTable(
            name: "usage_days",
            schema: "notices");
    }
}
