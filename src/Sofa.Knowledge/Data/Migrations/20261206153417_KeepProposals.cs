using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Knowledge.Data.Migrations;

/// <inheritdoc />
public partial class _20261206153417_KeepProposals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "proposals",
            schema: "knowledge",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                work_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                work_item_key = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: true),
                run_id = table.Column<Guid>(type: "uuid", nullable: false),
                phase = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                place = table.Column<int>(type: "integer", nullable: false),
                decision = table.Column<string>(type: "jsonb", nullable: true),
                term = table.Column<string>(type: "jsonb", nullable: true),
                state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                reason = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                pull_request_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                proposed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_proposals", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_proposals_project_id",
            schema: "knowledge",
            table: "proposals",
            column: "project_id");

        migrationBuilder.CreateIndex(
            name: "ix_proposals_workspace_id_run_id",
            schema: "knowledge",
            table: "proposals",
            columns: new[] { "workspace_id", "run_id" });

        migrationBuilder.CreateIndex(
            name: "ix_proposals_workspace_id_work_item_id",
            schema: "knowledge",
            table: "proposals",
            columns: new[] { "workspace_id", "work_item_id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "proposals",
            schema: "knowledge");
    }
}
