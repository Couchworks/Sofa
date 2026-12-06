using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261206183218_KeepPublishesAndTheHeadTheyWereWrittenFrom : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "main_branch_at",
            schema: "code",
            table: "merge_queue",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "publish_id",
            schema: "code",
            table: "merge_queue",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "publishes",
            schema: "code",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                connection_id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                work_item_key = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: false),
                branch = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                from_head = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                commit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                title = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                body = table.Column<string>(type: "text", nullable: false),
                state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                number = table.Column<long>(type: "bigint", nullable: true),
                url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                committed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_publishes", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_publishes_repository_number",
            schema: "code",
            table: "publishes",
            columns: new[] { "repository", "number" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "publishes",
            schema: "code");

        migrationBuilder.DropColumn(
            name: "main_branch_at",
            schema: "code",
            table: "merge_queue");

        migrationBuilder.DropColumn(
            name: "publish_id",
            schema: "code",
            table: "merge_queue");
    }
}
