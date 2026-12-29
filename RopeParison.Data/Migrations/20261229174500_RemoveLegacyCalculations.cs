using Microsoft.EntityFrameworkCore.Migrations;

namespace RopeParison.Migrations;

public partial class RemoveLegacyCalculations : Migration
{
    // Ropes computes these values. Nothing reads the stored copies.
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("RopeCalculatedParameterSets");

    // Development use only: restores the empty structure that earlier downgrades expect.
    // Releases are fixed forward.
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("RopeCalculatedParameterSets", table => new
        {
            RopeCalculatedParameterSetId = table.Column<int>(type: "int", nullable: false)
                .Annotation("SqlServer:Identity", "1, 1"),
            Area = table.Column<double>(type: "float", nullable: true),
            SheathArea = table.Column<double>(type: "float", nullable: true),
            SheathThickness = table.Column<double>(type: "float", nullable: true),
            CoreArea = table.Column<double>(type: "float", nullable: true),
            CoreDiameter = table.Column<double>(type: "float", nullable: true),
            Density = table.Column<double>(type: "float", nullable: true),
            RopeId = table.Column<int>(type: "int", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_RopeCalculatedParameterSets", x => x.RopeCalculatedParameterSetId);
            table.ForeignKey("FK_RopeCalculatedParameterSets_Ropes_RopeId", x => x.RopeId, "Ropes", "RopeId", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex("IX_RopeCalculatedParameterSets_RopeId", "RopeCalculatedParameterSets", "RopeId", unique: true);
    }
}
