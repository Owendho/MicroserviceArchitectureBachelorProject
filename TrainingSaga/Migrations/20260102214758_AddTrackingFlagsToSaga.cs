using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainingSaga.Migrations
{
    /// <inheritdoc />
    public partial class AddTrackingFlagsToSaga : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "StatisticsUpdated",
                table: "TrainingSagaState",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "UserHealthUpdated",
                table: "TrainingSagaState",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
