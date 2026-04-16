using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManagerTAG.Migrations
{
    /// <inheritdoc />
    [Migration("20260415120000_AddDepartmentDescriptionColumn")]
    public class AddDepartmentDescriptionColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "departments",
                type: "varchar(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "description",
                table: "departments");
        }
    }
}
