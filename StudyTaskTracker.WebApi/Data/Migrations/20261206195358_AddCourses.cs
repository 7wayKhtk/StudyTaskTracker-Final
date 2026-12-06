using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudyTaskTracker.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    OwnerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => new { x.OwnerId, x.Name });
                    table.ForeignKey(
                        name: "FK_Courses_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO "Courses" ("OwnerId", "Name")
                SELECT DISTINCT "OwnerId", "Course" FROM "StudyTasks";
                """);

            RebuildStudyTasks(migrationBuilder, includeCourseForeignKey: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            RebuildStudyTasks(migrationBuilder, includeCourseForeignKey: false);
            migrationBuilder.DropTable(
                name: "Courses");
        }

        private static void RebuildStudyTasks(MigrationBuilder migrationBuilder, bool includeCourseForeignKey)
        {
            migrationBuilder.CreateTable(
                name: "StudyTasksNew",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OwnerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Course = table.Column<string>(type: "TEXT", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    IsCompleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyTasks_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);

                    if (includeCourseForeignKey)
                    {
                        table.ForeignKey(
                            name: "FK_StudyTasks_Courses_OwnerId_Course",
                            columns: x => new { x.OwnerId, x.Course },
                            principalTable: "Courses",
                            principalColumns: new[] { "OwnerId", "Name" },
                            onDelete: ReferentialAction.Restrict);
                    }
                });

            // Preserve the last issued ID, including any IDs of tasks that were deleted.
            migrationBuilder.Sql("""
                INSERT INTO "StudyTasksNew" ("Id", "OwnerId", "Title", "Course", "DueDate", "IsCompleted")
                SELECT "Id", "OwnerId", "Title", "Course", "DueDate", "IsCompleted" FROM "StudyTasks";

                DELETE FROM "sqlite_sequence" WHERE "name" = 'StudyTasksNew';
                INSERT INTO "sqlite_sequence" ("name", "seq")
                SELECT 'StudyTasksNew', "seq" FROM "sqlite_sequence" WHERE "name" = 'StudyTasks';
                """);

            migrationBuilder.DropTable(name: "StudyTasks");
            migrationBuilder.RenameTable(name: "StudyTasksNew", newName: "StudyTasks");
            migrationBuilder.CreateIndex(
                name: "IX_StudyTasks_OwnerId_DueDate",
                table: "StudyTasks",
                columns: new[] { "OwnerId", "DueDate" });

            if (includeCourseForeignKey)
            {
                migrationBuilder.CreateIndex(
                    name: "IX_StudyTasks_OwnerId_Course",
                    table: "StudyTasks",
                    columns: new[] { "OwnerId", "Course" });
            }
        }
    }
}
