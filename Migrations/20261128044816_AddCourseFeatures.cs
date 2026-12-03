using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ASPProject.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CatalogCategories_Name",
                table: "CatalogCategories");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "CatalogCourses",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "CatalogCourses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CatalogCourses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "CatalogCourses",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Beginner");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CatalogCourses",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "CatalogCourses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "CatalogCourses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "CatalogCategories",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CatalogCategories",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CatalogActivities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Item = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogActivities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CatalogSaved",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    SavedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogSaved", x => new { x.UserId, x.CourseId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogCategories_Name",
                table: "CatalogCategories",
                column: "Name",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogActivities_At",
                table: "CatalogActivities",
                column: "At");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogActivities");

            migrationBuilder.DropTable(
                name: "CatalogSaved");

            migrationBuilder.DropIndex(
                name: "IX_CatalogCategories_Name",
                table: "CatalogCategories");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "CatalogCourses");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "CatalogCategories");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "CatalogCategories");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogCategories_Name",
                table: "CatalogCategories",
                column: "Name",
                unique: true);
        }
    }
}
