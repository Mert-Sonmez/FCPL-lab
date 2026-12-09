using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Capstone.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Position);
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", nullable: false),
                    Credits = table.Column<int>(type: "INTEGER", nullable: false),
                    AssessmentType = table.Column<int>(type: "INTEGER", nullable: false),
                    SlotDay = table.Column<int>(type: "INTEGER", nullable: false),
                    SlotStart = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    SlotEnd = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    SlotRoom = table.Column<string>(type: "TEXT", nullable: true),
                    SemesterYear = table.Column<int>(type: "INTEGER", nullable: false),
                    SemesterTerm = table.Column<int>(type: "INTEGER", nullable: false),
                    SemesterTargetCredits = table.Column<int>(type: "INTEGER", nullable: false),
                    PrerequisitesJson = table.Column<string>(type: "TEXT", nullable: false),
                    Room = table.Column<string>(type: "TEXT", nullable: true),
                    Capacity = table.Column<int>(type: "INTEGER", nullable: true),
                    DepartmentPosition = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.Position);
                    table.ForeignKey(
                        name: "FK_Courses_Departments_DepartmentPosition",
                        column: x => x.DepartmentPosition,
                        principalTable: "Departments",
                        principalColumn: "Position",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_DepartmentPosition",
                table: "Courses",
                column: "DepartmentPosition");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Id",
                table: "Courses",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Name",
                table: "Departments",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Courses");

            migrationBuilder.DropTable(
                name: "Departments");
        }
    }
}
