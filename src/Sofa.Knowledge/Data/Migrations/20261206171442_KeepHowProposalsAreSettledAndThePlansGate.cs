using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Knowledge.Data.Migrations;

/// <inheritdoc />
public partial class _20261206171442_KeepHowProposalsAreSettledAndThePlansGate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "decided_at",
            schema: "knowledge",
            table: "proposals",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "decided_by_user_id",
            schema: "knowledge",
            table: "proposals",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "edited",
            schema: "knowledge",
            table: "proposals",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "in_the_inbox_since",
            schema: "knowledge",
            table: "proposals",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "waits_at_the_gate",
            schema: "knowledge",
            table: "proposals",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "plans_gates",
            schema: "knowledge",
            columns: table => new
            {
                work_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                plans_heard = table.Column<int>(type: "integer", nullable: false),
                left_by_run_id = table.Column<Guid>(type: "uuid", nullable: true),
                outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                held_back = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                left_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_plans_gates", x => x.work_item_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_proposals_workspace_id_work_item_id_waits_at_the_gate",
            schema: "knowledge",
            table: "proposals",
            columns: new[] { "workspace_id", "work_item_id", "waits_at_the_gate" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "plans_gates",
            schema: "knowledge");

        migrationBuilder.DropIndex(
            name: "ix_proposals_workspace_id_work_item_id_waits_at_the_gate",
            schema: "knowledge",
            table: "proposals");

        migrationBuilder.DropColumn(
            name: "decided_at",
            schema: "knowledge",
            table: "proposals");

        migrationBuilder.DropColumn(
            name: "decided_by_user_id",
            schema: "knowledge",
            table: "proposals");

        migrationBuilder.DropColumn(
            name: "edited",
            schema: "knowledge",
            table: "proposals");

        migrationBuilder.DropColumn(
            name: "in_the_inbox_since",
            schema: "knowledge",
            table: "proposals");

        migrationBuilder.DropColumn(
            name: "waits_at_the_gate",
            schema: "knowledge",
            table: "proposals");
    }
}
