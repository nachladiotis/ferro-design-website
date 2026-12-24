using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FerroDesign.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261224090112_CreateCatalog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Slug = table.Column<string>(type: "text", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Intro_El = table.Column<string>(type: "text", nullable: false),
                Intro_En = table.Column<string>(type: "text", nullable: false),
                Name_El = table.Column<string>(type: "text", nullable: false),
                Name_En = table.Column<string>(type: "text", nullable: false),
                PhotoNote_El = table.Column<string>(type: "text", nullable: false),
                PhotoNote_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "OptionGroups",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Position = table.Column<int>(type: "integer", nullable: false),
                Name_El = table.Column<string>(type: "text", nullable: false),
                Name_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OptionGroups", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SeedRecords",
            columns: table => new
            {
                Name = table.Column<string>(type: "text", nullable: false),
                AppliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SeedRecords", x => x.Name);
            });

        migrationBuilder.CreateTable(
            name: "CategoryTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CategoryId = table.Column<int>(type: "integer", nullable: false),
                Key = table.Column<string>(type: "text", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Name_El = table.Column<string>(type: "text", nullable: false),
                Name_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CategoryTypes", x => x.Id);
                table.ForeignKey(
                    name: "FK_CategoryTypes_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Materials",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OptionGroupId = table.Column<int>(type: "integer", nullable: false),
                Colour = table.Column<string>(type: "text", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Name_El = table.Column<string>(type: "text", nullable: false),
                Name_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Materials", x => x.Id);
                table.ForeignKey(
                    name: "FK_Materials_OptionGroups_OptionGroupId",
                    column: x => x.OptionGroupId,
                    principalTable: "OptionGroups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CategoryId = table.Column<int>(type: "integer", nullable: false),
                CategoryTypeId = table.Column<int>(type: "integer", nullable: false),
                Slug = table.Column<string>(type: "text", nullable: false),
                Code = table.Column<string>(type: "text", nullable: false),
                Price = table.Column<decimal>(type: "numeric(10,0)", precision: 10, scale: 0, nullable: false),
                PriceMax = table.Column<decimal>(type: "numeric(10,0)", precision: 10, scale: 0, nullable: true),
                Position = table.Column<int>(type: "integer", nullable: false),
                AddedOn = table.Column<DateOnly>(type: "date", nullable: false),
                Description_El = table.Column<string>(type: "text", nullable: false),
                Description_En = table.Column<string>(type: "text", nullable: false),
                Name_El = table.Column<string>(type: "text", nullable: false),
                Name_En = table.Column<string>(type: "text", nullable: false),
                Summary_El = table.Column<string>(type: "text", nullable: false),
                Summary_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
                table.ForeignKey(
                    name: "FK_Products_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_CategoryTypes_CategoryTypeId",
                    column: x => x.CategoryTypeId,
                    principalTable: "CategoryTypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductMaterials",
            columns: table => new
            {
                ProductId = table.Column<int>(type: "integer", nullable: false),
                MaterialId = table.Column<int>(type: "integer", nullable: false),
                IsSelected = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductMaterials", x => new { x.ProductId, x.MaterialId });
                table.ForeignKey(
                    name: "FK_ProductMaterials_Materials_MaterialId",
                    column: x => x.MaterialId,
                    principalTable: "Materials",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProductMaterials_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProductPhotos",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Path = table.Column<string>(type: "text", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductPhotos", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductPhotos_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProductSizes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Label = table.Column<string>(type: "text", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                IsSelected = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductSizes", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductSizes_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Specifications",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                Position = table.Column<int>(type: "integer", nullable: false),
                Label_El = table.Column<string>(type: "text", nullable: false),
                Label_En = table.Column<string>(type: "text", nullable: false),
                Value_El = table.Column<string>(type: "text", nullable: false),
                Value_En = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Specifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Specifications_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Slug",
            table: "Categories",
            column: "Slug",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CategoryTypes_CategoryId_Key",
            table: "CategoryTypes",
            columns: new[] { "CategoryId", "Key" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Materials_OptionGroupId",
            table: "Materials",
            column: "OptionGroupId");

        migrationBuilder.CreateIndex(
            name: "IX_ProductMaterials_MaterialId",
            table: "ProductMaterials",
            column: "MaterialId");

        migrationBuilder.CreateIndex(
            name: "IX_ProductPhotos_ProductId",
            table: "ProductPhotos",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CategoryId",
            table: "Products",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CategoryTypeId",
            table: "Products",
            column: "CategoryTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_Code",
            table: "Products",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Products_Slug",
            table: "Products",
            column: "Slug",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProductSizes_ProductId",
            table: "ProductSizes",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_Specifications_ProductId",
            table: "Specifications",
            column: "ProductId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProductMaterials");

        migrationBuilder.DropTable(
            name: "ProductPhotos");

        migrationBuilder.DropTable(
            name: "ProductSizes");

        migrationBuilder.DropTable(
            name: "SeedRecords");

        migrationBuilder.DropTable(
            name: "Specifications");

        migrationBuilder.DropTable(
            name: "Materials");

        migrationBuilder.DropTable(
            name: "Products");

        migrationBuilder.DropTable(
            name: "OptionGroups");

        migrationBuilder.DropTable(
            name: "CategoryTypes");

        migrationBuilder.DropTable(
            name: "Categories");
    }
}
