using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManagement.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221124730_LinkProjectMembersToUsers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_ProjectMembers_UserId",
            table: "ProjectMembers",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_ProjectMembers_AspNetUsers_UserId",
            table: "ProjectMembers",
            column: "UserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ProjectMembers_AspNetUsers_UserId",
            table: "ProjectMembers");

        migrationBuilder.DropIndex(
            name: "IX_ProjectMembers_UserId",
            table: "ProjectMembers");
    }
}
