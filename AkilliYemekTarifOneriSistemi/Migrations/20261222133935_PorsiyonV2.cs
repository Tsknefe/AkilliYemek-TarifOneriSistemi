using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AkilliYemekTarifOneriSistemi.Migrations
{
    /// <inheritdoc />
    public partial class PorsiyonV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Persons",
                table: "WeeklyPlans",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "Portions",
                table: "WeeklyPlanItems",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<int>(
                name: "AllergenGroups",
                table: "UserProfiles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HouseholdSize",
                table: "UserProfiles",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ThreadId",
                table: "SupportMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Instructions",
                table: "Recipes",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Coverage",
                table: "NutritionFacts",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Aisle",
                table: "Ingredients",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Allergens",
                table: "Ingredients",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "Carbs",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Fat",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Fiber",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsClassified",
                table: "Ingredients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsReviewed",
                table: "Ingredients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "Kcal",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PieceGrams",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Protein",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Source",
                table: "Ingredients",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "Sugar",
                table: "Ingredients",
                type: "float",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecipeRatings",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RecipeId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeRatings", x => new { x.UserId, x.RecipeId });
                    table.ForeignKey(
                        name: "FK_RecipeRatings_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupportThreads",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastMessageAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UnreadByAdminCount = table.Column<int>(type: "int", nullable: false),
                    UnreadByUserCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportThreads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserDislikes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IngredientId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserDislikes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserDislikes_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(@"
INSERT INTO SupportThreads (UserId, Subject, IsClosed, CreatedAt, LastMessageAt, UnreadByAdminCount, UnreadByUserCount)
SELECT UserId, LEFT(MAX(UserEmail), 200), 0, MIN(CreatedAt), MAX(CreatedAt), 0, 0 FROM SupportMessages GROUP BY UserId;");
            migrationBuilder.Sql(@"
EXEC(N'UPDATE m SET ThreadId = t.Id FROM SupportMessages m INNER JOIN SupportThreads t ON t.UserId = m.UserId;');");
            migrationBuilder.Sql(@"
UPDATE RecipeIngredients SET Amount = TRY_CONVERT(decimal(10, 2), REPLACE(Quantity, ',', '.'))
WHERE Amount = 0 AND TRY_CONVERT(decimal(10, 2), REPLACE(Quantity, ',', '.')) IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "ThreadKey",
                table: "SupportMessages");

            migrationBuilder.CreateIndex(
                name: "IX_SupportMessages_ThreadId",
                table: "SupportMessages",
                column: "ThreadId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeRatings_RecipeId",
                table: "RecipeRatings",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDislikes_IngredientId",
                table: "UserDislikes",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDislikes_UserId_IngredientId",
                table: "UserDislikes",
                columns: new[] { "UserId", "IngredientId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportMessages_SupportThreads_ThreadId",
                table: "SupportMessages",
                column: "ThreadId",
                principalTable: "SupportThreads",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupportMessages_SupportThreads_ThreadId",
                table: "SupportMessages");

            migrationBuilder.DropTable(
                name: "RecipeRatings");

            migrationBuilder.DropTable(
                name: "SupportThreads");

            migrationBuilder.DropTable(
                name: "UserDislikes");

            migrationBuilder.DropIndex(
                name: "IX_SupportMessages_ThreadId",
                table: "SupportMessages");

            migrationBuilder.DropColumn(
                name: "Persons",
                table: "WeeklyPlans");

            migrationBuilder.DropColumn(
                name: "Portions",
                table: "WeeklyPlanItems");

            migrationBuilder.DropColumn(
                name: "AllergenGroups",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "HouseholdSize",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ThreadId",
                table: "SupportMessages");

            migrationBuilder.DropColumn(
                name: "Coverage",
                table: "NutritionFacts");

            migrationBuilder.DropColumn(
                name: "Aisle",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Allergens",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Carbs",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Fat",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Fiber",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "IsClassified",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "IsReviewed",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Kcal",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "PieceGrams",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Protein",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Sugar",
                table: "Ingredients");

            migrationBuilder.AddColumn<string>(
                name: "ThreadKey",
                table: "SupportMessages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Instructions",
                table: "Recipes",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);
        }
    }
}
