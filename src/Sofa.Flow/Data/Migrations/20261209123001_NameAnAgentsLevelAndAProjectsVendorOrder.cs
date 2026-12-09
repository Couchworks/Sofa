using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261209123001_NameAnAgentsLevelAndAProjectsVendorOrder : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "level",
            schema: "flow",
            table: "agents",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Medium");

        migrationBuilder.Sql("""
            update flow.agents
            set level = case
                when lower(model) like '%haiku%' then 'Easy'
                when lower(model) like '%opus%' then 'Hard'
                else 'Medium'
            end;
            """);

        migrationBuilder.AddColumn<string>(
            name: "pinned_vendor",
            schema: "flow",
            table: "agents",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.DropColumn(
            name: "model",
            schema: "flow",
            table: "agents");

        migrationBuilder.DropColumn(
            name: "vendor",
            schema: "flow",
            table: "agents");

        migrationBuilder.AddColumn<string[]>(
            name: "vendor_order",
            schema: "flow",
            table: "projects",
            type: "text[]",
            nullable: false,
            defaultValue: new string[0]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "vendor_order",
            schema: "flow",
            table: "projects");

        migrationBuilder.AddColumn<string>(
            name: "vendor",
            schema: "flow",
            table: "agents",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Anthropic");

        migrationBuilder.AddColumn<string>(
            name: "model",
            schema: "flow",
            table: "agents",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "sonnet");

        migrationBuilder.Sql("""
            update flow.agents
            set model = case level when 'Easy' then 'haiku' when 'Hard' then 'opus' else 'sonnet' end;
            """);

        migrationBuilder.DropColumn(
            name: "pinned_vendor",
            schema: "flow",
            table: "agents");

        migrationBuilder.DropColumn(
            name: "level",
            schema: "flow",
            table: "agents");
    }
}
