using Microsoft.EntityFrameworkCore.Migrations;

namespace RopeParison.Migrations;

public partial class ComputedRopeMeasurements : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM dbo.Ropes WHERE NOT ([Diameter] > 0 AND [MassPerUnitLength] > 0 AND ([SheathPercentage] IS NULL OR ([SheathPercentage] > 0 AND [SheathPercentage] < 100))))
                THROW 51011, 'Invalid source measurements. Review the affected ropes first.', 1;
            """);
        migrationBuilder.AddCheckConstraint("CK_Ropes_Measurements", "Ropes",
            "[Diameter] > 0 AND [MassPerUnitLength] > 0 AND ([SheathPercentage] IS NULL OR ([SheathPercentage] > 0 AND [SheathPercentage] < 100))");

        // Every expression references only source measurements. No stored derivatives.
        migrationBuilder.AddColumn<double>("Area", "Ropes", type: "float", nullable: true,
            computedColumnSql: "PI() * POWER([Diameter] / 2.0, 2)", stored: false);
        migrationBuilder.AddColumn<double>("CoreArea", "Ropes", type: "float", nullable: true,
            computedColumnSql: "PI() * POWER([Diameter] / 2.0, 2) * (1.0 - [SheathPercentage] / 100.0)", stored: false);
        migrationBuilder.AddColumn<double>("CoreDiameter", "Ropes", type: "float", nullable: true,
            computedColumnSql: "[Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)", stored: false);
        migrationBuilder.AddColumn<double>("Density", "Ropes", type: "float", nullable: true,
            computedColumnSql: "[MassPerUnitLength] / NULLIF(PI() * POWER([Diameter] / 2.0, 2) * 1000.0, 0)", stored: false);
        migrationBuilder.AddColumn<double>("SheathArea", "Ropes", type: "float", nullable: true,
            computedColumnSql: "PI() * POWER([Diameter] / 2.0, 2) * [SheathPercentage] / 100.0", stored: false);
        migrationBuilder.AddColumn<double>("SheathThickness", "Ropes", type: "float", nullable: true,
            computedColumnSql: "([Diameter] - [Diameter] * SQRT(1.0 - [SheathPercentage] / 100.0)) / 2.0", stored: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // A legacy reader needs values for ropes created or changed since the switch.
        migrationBuilder.Sql("""
            UPDATE c
            SET Area = r.Area, Density = r.Density, CoreArea = r.CoreArea,
                CoreDiameter = r.CoreDiameter, SheathArea = r.SheathArea, SheathThickness = r.SheathThickness
            FROM dbo.RopeCalculatedParameterSets AS c
            JOIN dbo.Ropes AS r ON r.RopeId = c.RopeId;

            INSERT dbo.RopeCalculatedParameterSets
                (RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness)
            SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness
            FROM dbo.Ropes AS r
            WHERE NOT EXISTS (SELECT 1 FROM dbo.RopeCalculatedParameterSets AS c WHERE c.RopeId = r.RopeId);

            IF EXISTS (
                SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness FROM dbo.Ropes
                EXCEPT
                SELECT RopeId, Area, Density, CoreArea, CoreDiameter, SheathArea, SheathThickness FROM dbo.RopeCalculatedParameterSets
            )
                THROW 51012, 'Legacy measurements did not reconcile.', 1;
            """);
        migrationBuilder.DropColumn("Area", "Ropes");
        migrationBuilder.DropColumn("CoreArea", "Ropes");
        migrationBuilder.DropColumn("CoreDiameter", "Ropes");
        migrationBuilder.DropColumn("Density", "Ropes");
        migrationBuilder.DropColumn("SheathArea", "Ropes");
        migrationBuilder.DropColumn("SheathThickness", "Ropes");
        migrationBuilder.DropCheckConstraint("CK_Ropes_Measurements", "Ropes");
    }
}
