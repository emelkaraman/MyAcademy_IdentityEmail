using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyAcademy_IdentityEmail.Migrations
{
    public partial class MessagesUpdate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Messages",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "MessageID",
                table: "Messages");

            migrationBuilder.AddColumn<int>(
                name: "MessageID",
                table: "Messages",
                type: "int",
                nullable: false)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Messages",
                table: "Messages",
                column: "MessageID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Messages",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "MessageID",
                table: "Messages");

            migrationBuilder.AddColumn<string>(
                name: "MessageID",
                table: "Messages",
                type: "nvarchar(450)",
                nullable: false,
                defaultValueSql: "CONVERT(nvarchar(450), NEWID())");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Messages",
                table: "Messages",
                column: "MessageID");

            migrationBuilder.Sql(
                """
                DECLARE @constraintName sysname;

                SELECT @constraintName = dc.name
                FROM sys.default_constraints AS dc
                INNER JOIN sys.columns AS c
                    ON c.object_id = dc.parent_object_id
                    AND c.column_id = dc.parent_column_id
                WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Messages')
                    AND c.name = N'MessageID';

                IF @constraintName IS NOT NULL
                    EXEC(N'ALTER TABLE [dbo].[Messages] DROP CONSTRAINT '
                        + QUOTENAME(@constraintName));
                """);
        }
    }
}