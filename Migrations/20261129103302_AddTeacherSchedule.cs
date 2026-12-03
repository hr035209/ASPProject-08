using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ASPProject.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CatalogClassSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    Day = table.Column<int>(type: "integer", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    End = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Room = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogClassSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogClassSlots_CatalogTeachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "CatalogTeachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatalogTeacherLeaves",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    SubstituteTeacherId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    DecidedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogTeacherLeaves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogTeacherLeaves_CatalogTeachers_SubstituteTeacherId",
                        column: x => x.SubstituteTeacherId,
                        principalTable: "CatalogTeachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CatalogTeacherLeaves_CatalogTeachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "CatalogTeachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogClassSlots_CourseId",
                table: "CatalogClassSlots",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogClassSlots_TeacherId_Day",
                table: "CatalogClassSlots",
                columns: new[] { "TeacherId", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogTeacherLeaves_SubstituteTeacherId",
                table: "CatalogTeacherLeaves",
                column: "SubstituteTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogTeacherLeaves_TeacherId",
                table: "CatalogTeacherLeaves",
                column: "TeacherId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogClassSlots");

            migrationBuilder.DropTable(
                name: "CatalogTeacherLeaves");
        }
    }
}
