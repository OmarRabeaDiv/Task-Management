using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManagement.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224234816_LinkTaskAssigneeToUsers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Tasks_AssignedToUserId",
            table: "Tasks",
            column: "AssignedToUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Tasks_AspNetUsers_AssignedToUserId",
            table: "Tasks",
            column: "AssignedToUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Tasks_AspNetUsers_AssignedToUserId",
            table: "Tasks");

        migrationBuilder.DropIndex(
            name: "IX_Tasks_AssignedToUserId",
            table: "Tasks");
    }
}
