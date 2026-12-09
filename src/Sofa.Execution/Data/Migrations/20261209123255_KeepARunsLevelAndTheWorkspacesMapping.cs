using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261209123255_KeepARunsLevelAndTheWorkspacesMapping : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "vendor",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(20)",
            oldMaxLength: 20);

        migrationBuilder.AlterColumn<string>(
            name: "model",
            schema: "execution",
            table: "runs",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100);

        migrationBuilder.AddColumn<string>(
            name: "level",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Medium");

        migrationBuilder.Sql("""
            update execution.runs
            set level = case
                when lower(model) like '%haiku%' then 'Easy'
                when lower(model) like '%opus%' then 'Hard'
                else 'Medium'
            end;
            """);

        migrationBuilder.AddColumn<string>(
            name: "pinned_vendor",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "reasoning_effort",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string[]>(
            name: "vendor_order",
            schema: "execution",
            table: "runs",
            type: "text[]",
            nullable: false,
            defaultValue: new string[0]);

        migrationBuilder.Sql("""
            update execution.runs set vendor_order = array['Anthropic', 'OpenAI'];
            update execution.runs set vendor = null, model = null where state = 'Waiting';
            """);

        migrationBuilder.CreateTable(
            name: "mapped_levels",
            schema: "execution",
            columns: table => new
            {
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                vendor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                reasoning_effort = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_mapped_levels", x => new { x.workspace_id, x.vendor, x.level });
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            update execution.runs
            set vendor = coalesce(vendor, 'Anthropic'),
                model = coalesce(model, case level when 'Easy' then 'haiku' when 'Hard' then 'opus' else 'sonnet' end);
            """);

        migrationBuilder.DropTable(
            name: "mapped_levels",
            schema: "execution");

        migrationBuilder.DropColumn(
            name: "level",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "pinned_vendor",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "reasoning_effort",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "vendor_order",
            schema: "execution",
            table: "runs");

        migrationBuilder.AlterColumn<string>(
            name: "vendor",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(20)",
            oldMaxLength: 20,
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "model",
            schema: "execution",
            table: "runs",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(100)",
            oldMaxLength: 100,
            oldNullable: true);
    }
}
