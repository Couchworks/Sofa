using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Notices.Data.Migrations;

/// <inheritdoc />
public partial class _20261209185012_KeepUsageByVendorAndModel : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_usage_days_workspace_id_kept_by_subject_id_day",
            schema: "notices",
            table: "usage_days");

        migrationBuilder.AddColumn<int>(
            name: "figures_runs_without_price",
            schema: "notices",
            table: "usage_days",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "subject_name",
            schema: "notices",
            table: "usage_days",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<bool>(
            name: "by_vendor_and_model",
            schema: "notices",
            table: "counted",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "ix_usage_days_workspace_id_kept_by_subject_id_subject_name_day",
            schema: "notices",
            table: "usage_days",
            columns: new[] { "workspace_id", "kept_by", "subject_id", "subject_name", "day" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_usage_days_workspace_id_kept_by_subject_id_subject_name_day",
            schema: "notices",
            table: "usage_days");

        migrationBuilder.DropColumn(
            name: "figures_runs_without_price",
            schema: "notices",
            table: "usage_days");

        migrationBuilder.DropColumn(
            name: "subject_name",
            schema: "notices",
            table: "usage_days");

        migrationBuilder.DropColumn(
            name: "by_vendor_and_model",
            schema: "notices",
            table: "counted");

        migrationBuilder.CreateIndex(
            name: "ix_usage_days_workspace_id_kept_by_subject_id_day",
            schema: "notices",
            table: "usage_days",
            columns: new[] { "workspace_id", "kept_by", "subject_id", "day" },
            unique: true);
    }
}
