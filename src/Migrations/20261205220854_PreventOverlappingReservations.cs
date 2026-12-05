using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenCharge.API.Migrations
{
    /// <inheritdoc />
    public partial class PreventOverlappingReservations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                ADD CONSTRAINT "EX_Reservations_NoOverlap"
                EXCLUDE USING gist ("ChargerId" WITH =, tstzrange("StartsAt", "EndsAt", '[)') WITH &&);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Reservations" DROP CONSTRAINT "EX_Reservations_NoOverlap";""");
        }
    }
}
