using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261206115112_KeepTheKnowledgeBinding : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "knowledge_connection_id",
            schema: "flow",
            table: "projects",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "knowledge_decisions_folder",
            schema: "flow",
            table: "projects",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "knowledge_glossary_file",
            schema: "flow",
            table: "projects",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "knowledge_repository",
            schema: "flow",
            table: "projects",
            type: "character varying(140)",
            maxLength: 140,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "knowledge_connection_id",
            schema: "flow",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "knowledge_decisions_folder",
            schema: "flow",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "knowledge_glossary_file",
            schema: "flow",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "knowledge_repository",
            schema: "flow",
            table: "projects");
    }
}
