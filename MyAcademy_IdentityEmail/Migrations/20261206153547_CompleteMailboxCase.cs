using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyAcademy_IdentityEmail.Migrations
{
    /// <inheritdoc />
    public partial class CompleteMailboxCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eski kategorileri koru; yeni mesajlar ortak bir kategoriye ihtiyaç duymaz.
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryID",
                table: "Messages");

            migrationBuilder.AlterColumn<int>(
                name: "CategoryID",
                table: "Messages",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<byte[]>(
                name: "ProfilePhoto",
                table: "AspNetUsers",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfilePhotoType",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MailboxStates",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MessageId = table.Column<int>(type: "int", nullable: false),
                    IsStarred = table.Column<bool>(type: "bit", nullable: false),
                    IsTrashed = table.Column<bool>(type: "bit", nullable: false),
                    IsRemoved = table.Column<bool>(type: "bit", nullable: false),
                    Label = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MailboxStates", x => new { x.UserId, x.MessageId });
                    table.ForeignKey(
                        name: "FK_MailboxStates_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MailboxStates_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "MessageID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MessageDrafts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ReceiverEmail = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MessageDetail = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MessageDrafts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MailboxStates_MessageId",
                table: "MailboxStates",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_MessageDrafts_UserId",
                table: "MessageDrafts",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryID",
                table: "Messages",
                column: "CategoryID",
                principalTable: "Categories",
                principalColumn: "CategoryID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryID",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "MailboxStates");

            migrationBuilder.DropTable(
                name: "MessageDrafts");

            migrationBuilder.DropColumn(
                name: "ProfilePhoto",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ProfilePhotoType",
                table: "AspNetUsers");

            // Eski şema bir kategori istiyor. Geri dönüşte yeni mesajları geçerli bir kategoriye bağla.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Messages] WHERE [CategoryID] IS NULL)
                BEGIN
                    DECLARE @categoryId int =
                        (SELECT TOP (1) [CategoryID] FROM [Categories] WHERE [CategoryName] = N'Diğer' ORDER BY [CategoryID]);
                    IF @categoryId IS NULL
                    BEGIN
                        INSERT INTO [Categories] ([CategoryName]) VALUES (N'Diğer');
                        SET @categoryId = CONVERT(int, SCOPE_IDENTITY());
                    END;
                    UPDATE [Messages] SET [CategoryID] = @categoryId WHERE [CategoryID] IS NULL;
                END;
                """);
            migrationBuilder.AlterColumn<int>(
                name: "CategoryID",
                table: "Messages",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryID",
                table: "Messages",
                column: "CategoryID",
                principalTable: "Categories",
                principalColumn: "CategoryID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
