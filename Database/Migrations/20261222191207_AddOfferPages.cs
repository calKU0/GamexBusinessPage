using GamexBusinessPage.Models.Catalog;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GamexBusinessPage.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MetaDescription",
                table: "Transport",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PageHeading",
                table: "Transport",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PageText",
                table: "Transport",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaDescription",
                table: "Services",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PageHeading",
                table: "Services",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PageText",
                table: "Services",
                type: "nvarchar(max)",
                nullable: true);

            WriteTexts(migrationBuilder, "Services", "Name", InitialPageTexts.Services);
            WriteTexts(migrationBuilder, "Transport", "Vehicle", InitialPageTexts.Transport);
            ReplaceCardTexts(migrationBuilder, card => (card.Previous, card.Text));

            AddPhotos(migrationBuilder, "Machines", "MachineImages", "MachineId", "CONCAT([Brand], N' ', [Model])", SamplePhotos.Machines);
            AddPhotos(migrationBuilder, "Services", "ServiceImages", "ServiceId", "[Name]", SamplePhotos.Services);
            AddPhotos(migrationBuilder, "Transport", "TransportImages", "TransportId", "[Vehicle]", SamplePhotos.Transport);
        }

        // For a database that already holds the catalog. A new one is still empty at
        // this point and gets the same texts from Data/*.json, with the first import.
        private static void WriteTexts(MigrationBuilder migrationBuilder, string table, string nameColumn, InitialPageTexts.Page[] pages)
        {
            foreach (var page in pages)
            {
                migrationBuilder.Sql($"""
                    UPDATE [{table}]
                    SET [PageHeading] = {Quote(page.Heading)}, [MetaDescription] = {Quote(page.MetaDescription)}, [PageText] = {Quote(page.Text)}
                    WHERE [{nameColumn}] = {Quote(page.Name)};
                    """);
            }
        }

        // The names of services and vehicles do not repeat between the two tables.
        private static void ReplaceCardTexts(MigrationBuilder migrationBuilder, Func<InitialPageTexts.Card, (string From, string To)> change)
        {
            foreach (var card in InitialPageTexts.Cards)
            {
                var (from, to) = change(card);
                foreach (var (table, nameColumn) in new[] { ("Services", "Name"), ("Transport", "Vehicle") })
                {
                    migrationBuilder.Sql($"""
                        UPDATE [{table}] SET [Description] = {Quote(to)}
                        WHERE [{nameColumn}] = {Quote(card.Name)} AND [Description] = {Quote(from)};
                        """);
                }
            }
        }

        // Only where there is no photo yet: one added in the admin panel is better.
        private static void AddPhotos(MigrationBuilder migrationBuilder, string table, string imageTable, string ownerColumn, string nameSql, IEnumerable<SamplePhoto> photos)
        {
            foreach (var photo in photos)
            {
                migrationBuilder.Sql($"""
                    INSERT INTO [{imageTable}] ([{ownerColumn}], [Path], [IsMain], [SortOrder])
                    SELECT [Id], {Quote(photo.Path)}, 1, 0 FROM [{table}]
                    WHERE {nameSql} = {Quote(photo.Owner)}
                        AND NOT EXISTS (SELECT 1 FROM [{imageTable}] WHERE [{ownerColumn}] = [{table}].[Id]);
                    """);
            }
        }

        private static string Quote(string text) => "N'" + text.ReplaceLineEndings("\n").Replace("'", "''") + "'";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "MachineImages", "ServiceImages", "TransportImages" })
            {
                migrationBuilder.Sql($"DELETE FROM [{table}] WHERE [Path] LIKE N'/images/samples/%';");
            }

            ReplaceCardTexts(migrationBuilder, card => (card.Text, card.Previous));

            migrationBuilder.DropColumn(
                name: "MetaDescription",
                table: "Transport");

            migrationBuilder.DropColumn(
                name: "PageHeading",
                table: "Transport");

            migrationBuilder.DropColumn(
                name: "PageText",
                table: "Transport");

            migrationBuilder.DropColumn(
                name: "MetaDescription",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "PageHeading",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "PageText",
                table: "Services");
        }
    }
}
