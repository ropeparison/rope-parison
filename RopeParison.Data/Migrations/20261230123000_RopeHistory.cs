using Microsoft.EntityFrameworkCore.Migrations;

namespace RopeParison.Migrations;

public partial class RopeHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateTable("RopeHistory", table => new
        {
            RopeHistoryEntryId = table.Column<long>(type: "bigint", nullable: false)
                .Annotation("SqlServer:Identity", "1, 1"),
            OccurredAtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
            Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
            RopeId = table.Column<int>(type: "int", nullable: false),
            RopeName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
            SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
            Changes = table.Column<string>(type: "nvarchar(max)", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_RopeHistory", x => x.RopeHistoryEntryId));

    // Development use only: lets tests start from earlier versions. Releases are fixed forward.
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("RopeHistory");
}
