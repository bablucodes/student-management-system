using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddMarksIntegrityConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Marks_StudentId_CourseId",
                table: "Marks");

            migrationBuilder.CreateIndex(
                name: "IX_Marks_StudentId_CourseId",
                table: "Marks",
                columns: new[] { "StudentId", "CourseId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Marks_ValidScores",
                table: "Marks",
                sql: "[InternalMarks] >= 0 AND [ExaminationMarks] >= 0 AND [MaximumMarks] > 0 AND [InternalMarks] <= [MaximumMarks] AND [ExaminationMarks] <= [MaximumMarks] AND [InternalMarks] + [ExaminationMarks] <= [MaximumMarks] AND [MaximumMarks] <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Marks_StudentId_CourseId",
                table: "Marks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Marks_ValidScores",
                table: "Marks");

            migrationBuilder.CreateIndex(
                name: "IX_Marks_StudentId_CourseId",
                table: "Marks",
                columns: new[] { "StudentId", "CourseId" });
        }
    }
}
