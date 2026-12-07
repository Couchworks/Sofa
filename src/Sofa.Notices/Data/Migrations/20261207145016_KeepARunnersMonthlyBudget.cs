using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Notices.Data.Migrations;

/// <inheritdoc />
public partial class _20261207145016_KeepARunnersMonthlyBudget : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "runner_budgets",
            schema: "notices",
            columns: table => new
            {
                runner_id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                runner_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                monthly_budget = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                warned_in_month = table.Column<DateOnly>(type: "date", nullable: true),
                warned_at_percent = table.Column<int>(type: "integer", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_runner_budgets", x => x.runner_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_runner_budgets_workspace_id",
            schema: "notices",
            table: "runner_budgets",
            column: "workspace_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "runner_budgets",
            schema: "notices");
    }
}
