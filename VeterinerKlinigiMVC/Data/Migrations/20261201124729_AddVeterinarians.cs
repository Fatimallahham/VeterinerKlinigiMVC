using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigiMVC.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarians : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VeterinarianId",
                table: "Services",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Veterinarians",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Specialty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veterinarians", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Services_VeterinarianId",
                table: "Services",
                column: "VeterinarianId");

            migrationBuilder.AddForeignKey(
                name: "FK_Services_Veterinarians_VeterinarianId",
                table: "Services",
                column: "VeterinarianId",
                principalTable: "Veterinarians",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Services_Veterinarians_VeterinarianId",
                table: "Services");

            migrationBuilder.DropTable(
                name: "Veterinarians");

            migrationBuilder.DropIndex(
                name: "IX_Services_VeterinarianId",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "VeterinarianId",
                table: "Services");
        }
    }
}
