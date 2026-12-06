using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Knowledge.Data.Migrations;

/// <inheritdoc />
public partial class _20261206115321_KeepBindingsAndWhatWasReadAtTheHead : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "knowledge");

        migrationBuilder.CreateTable(
            name: "bindings",
            schema: "knowledge",
            columns: table => new
            {
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_key = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                keeps = table.Column<bool>(type: "boolean", nullable: false),
                connection_id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                decisions_folder = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                glossary_file = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                version = table.Column<long>(type: "bigint", nullable: false),
                pushes_seen = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_bindings", x => x.project_id);
            });

        migrationBuilder.CreateTable(
            name: "reads",
            schema: "knowledge",
            columns: table => new
            {
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                decisions_folder = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                glossary_file = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                commit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                glossary = table.Column<string>(type: "text", nullable: true),
                read_at_push = table.Column<long>(type: "bigint", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                decisions = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_reads", x => x.project_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_bindings_workspace_id_connection_id",
            schema: "knowledge",
            table: "bindings",
            columns: new[] { "workspace_id", "connection_id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "bindings",
            schema: "knowledge");

        migrationBuilder.DropTable(
            name: "reads",
            schema: "knowledge");
    }
}
