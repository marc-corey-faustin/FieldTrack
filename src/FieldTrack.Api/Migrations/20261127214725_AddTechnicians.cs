using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FieldTrack.Api.Migrations;

/// <inheritdoc />
public partial class _20261127214725_AddTechnicians : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Old jobs only had a typed name, which is about to be dropped. Active jobs would be
        // left with no technician, so move them back to Open to be assigned again.
        migrationBuilder.Sql("UPDATE WorkOrders SET Status = 'Open' WHERE Status IN ('Assigned', 'InProgress');");

        migrationBuilder.DropColumn(
            name: "AssignedTo",
            table: "WorkOrders");

        migrationBuilder.AddColumn<int>(
            name: "TechnicianId",
            table: "WorkOrders",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Technicians",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Technicians", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WorkOrders_TechnicianId",
            table: "WorkOrders",
            column: "TechnicianId");

        migrationBuilder.AddForeignKey(
            name: "FK_WorkOrders_Technicians_TechnicianId",
            table: "WorkOrders",
            column: "TechnicianId",
            principalTable: "Technicians",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_WorkOrders_Technicians_TechnicianId",
            table: "WorkOrders");

        migrationBuilder.DropTable(
            name: "Technicians");

        migrationBuilder.DropIndex(
            name: "IX_WorkOrders_TechnicianId",
            table: "WorkOrders");

        migrationBuilder.DropColumn(
            name: "TechnicianId",
            table: "WorkOrders");

        migrationBuilder.AddColumn<string>(
            name: "AssignedTo",
            table: "WorkOrders",
            type: "TEXT",
            maxLength: 100,
            nullable: true);
    }
}
