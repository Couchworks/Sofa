using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Knowledge.Data.Migrations;

/// <inheritdoc />
public partial class _20261206183220_KeepPublishesOfAcceptedProposals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "publish_id",
            schema: "knowledge",
            table: "proposals",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "publishes",
            schema: "knowledge",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                work_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                work_item_key = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: true),
                proposal_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                title = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                from_head = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                pull_request_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                why_refused = table.Column<string>(type: "text", nullable: true),
                refused_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                replaces = table.Column<Guid>(type: "uuid", nullable: true),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                concluded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                paths = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_publishes", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_publishes_workspace_id_work_item_id",
            schema: "knowledge",
            table: "publishes",
            columns: new[] { "workspace_id", "work_item_id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "publishes",
            schema: "knowledge");

        migrationBuilder.DropColumn(
            name: "publish_id",
            schema: "knowledge",
            table: "proposals");
    }
}
