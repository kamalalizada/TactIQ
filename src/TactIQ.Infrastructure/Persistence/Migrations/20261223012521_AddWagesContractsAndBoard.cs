using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Wages and club income, contract lengths, and the board's goal and faith
    /// in the manager (decisions.md, Q6). A transfer also records the year of
    /// the save it was made in, so one summer's signings are not counted in
    /// the next.
    /// </summary>
    public partial class AddWagesContractsAndBoard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "Transfers",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ExpectedFinish",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "WeeklyIncome",
                table: "Teams",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "BoardConfidence",
                table: "Seasons",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<int>(
                name: "BoardGoal",
                table: "Seasons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BoardTargetRank",
                table: "Seasons",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SackedBy",
                table: "Seasons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ContractYears",
                table: "Players",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<decimal>(
                name: "Wage",
                table: "Players",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            // Saves made before this migration: the same rules the game applies
            // to a new one (Finances/Wages.cs, Finances/Contracts.cs,
            // Careers/Board.cs), written in SQL. A wage follows level and league,
            // a contract's length follows age, income covers the wage bill with
            // a tenth over, and a manager's board sets its goal from where his
            // club's eleven ranks in its league.
            migrationBuilder.Sql("""
                UPDATE "Players" p
                SET "Wage" = GREATEST(1000, ROUND(
                    (CASE t."Country"
                        WHEN 'England' THEN 1.0 WHEN 'Spain' THEN 0.75
                        WHEN 'Germany' THEN 0.7 WHEN 'Italy' THEN 0.7
                        WHEN 'France' THEN 0.6 WHEN 'Turkey' THEN 0.5
                        WHEN 'Portugal' THEN 0.35 WHEN 'Netherlands' THEN 0.35
                        WHEN 'Belgium' THEN 0.3 WHEN 'Scotland' THEN 0.25
                        WHEN 'Austria' THEN 0.25 WHEN 'Switzerland' THEN 0.25
                        WHEN 'Denmark' THEN 0.2 ELSE 0.3 END)
                    * 4000000 * EXP((p."Overall" - 75) / 7.0)
                    * (CASE WHEN p."Age" <= 21 THEN 0.6 ELSE 1.0 END)
                    / 52 / 500) * 500)
                FROM "Teams" t
                WHERE t."Id" = p."TeamId";

                UPDATE "Players"
                SET "ContractYears" = CASE
                    WHEN "Age" <= 23 THEN 3 + abs(hashtext("Name")) % 3
                    WHEN "Age" <= 29 THEN 2 + abs(hashtext("Name")) % 3
                    WHEN "Age" <= 32 THEN 1 + abs(hashtext("Name")) % 2
                    ELSE 1 END;

                UPDATE "Teams" t
                SET "WeeklyIncome" = ROUND(COALESCE(
                    (SELECT SUM(p."Wage") FROM "Players" p WHERE p."TeamId" = t."Id"), 0) * 1.10 / 1000) * 1000;

                UPDATE "Teams" t
                SET "ExpectedFinish" = r.rank
                FROM (
                    SELECT e."TeamId",
                           ROW_NUMBER() OVER (PARTITION BY e."CompetitionId"
                                              ORDER BY COALESCE(s.avg, 0) DESC, tm."Name") AS rank
                    FROM "CompetitionEntries" e
                    JOIN "Competitions" c ON c."Id" = e."CompetitionId" AND c."Kind" = 0
                    JOIN "Teams" tm ON tm."Id" = e."TeamId"
                    LEFT JOIN (SELECT "TeamId", AVG("Overall") AS avg
                               FROM "Players" WHERE "IsStarter" GROUP BY "TeamId") s
                           ON s."TeamId" = e."TeamId"
                ) r
                WHERE r."TeamId" = t."Id";

                UPDATE "Seasons" s
                SET "BoardGoal" = g.goal, "BoardTargetRank" = g.target
                FROM (
                    SELECT s2."Id",
                           CASE WHEN t."ExpectedFinish" <= 1 THEN 1
                                WHEN t."ExpectedFinish" <= 4 THEN 2
                                WHEN t."ExpectedFinish" <= c."TeamCount" / 2 THEN 3
                                ELSE 4 END AS goal,
                           CASE WHEN t."ExpectedFinish" <= 1 THEN 1
                                WHEN t."ExpectedFinish" <= 4 THEN 4
                                WHEN t."ExpectedFinish" <= c."TeamCount" / 2 THEN c."TeamCount" / 2
                                ELSE GREATEST(1, c."TeamCount" - 3) END AS target
                    FROM "Seasons" s2
                    JOIN "Teams" t ON t."Id" = s2."UserTeamId"
                    JOIN "CompetitionEntries" e ON e."TeamId" = t."Id"
                    JOIN "Competitions" c ON c."Id" = e."CompetitionId" AND c."Kind" = 0
                    WHERE s2."GameMode" = 1
                ) g
                WHERE g."Id" = s."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Year",
                table: "Transfers");

            migrationBuilder.DropColumn(
                name: "ExpectedFinish",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "WeeklyIncome",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "BoardConfidence",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "BoardGoal",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "BoardTargetRank",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "SackedBy",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "ContractYears",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "Wage",
                table: "Players");
        }
    }
}
