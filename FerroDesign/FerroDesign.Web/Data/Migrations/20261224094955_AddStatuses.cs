using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FerroDesign.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261224094955_AddStatuses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PhotoNote_El",
            table: "Categories");

        migrationBuilder.DropColumn(
            name: "PhotoNote_En",
            table: "Categories");

        migrationBuilder.AlterColumn<string>(
            name: "Slug",
            table: "Products",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<decimal>(
            name: "Price",
            table: "Products",
            type: "numeric(10,0)",
            precision: 10,
            scale: 0,
            nullable: true,
            oldClrType: typeof(decimal),
            oldType: "numeric(10,0)",
            oldPrecision: 10);

        migrationBuilder.AlterColumn<int>(
            name: "CategoryTypeId",
            table: "Products",
            type: "integer",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AlterColumn<DateOnly>(
            name: "AddedOn",
            table: "Products",
            type: "date",
            nullable: true,
            oldClrType: typeof(DateOnly),
            oldType: "date");

        migrationBuilder.AddColumn<int>(
            name: "Status",
            table: "Products",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AlterColumn<string>(
            name: "Slug",
            table: "Categories",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddColumn<bool>(
            name: "IsVisible",
            table: "Categories",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "PhotoPath",
            table: "Categories",
            type: "text",
            nullable: true);

        // Visitors only see finished products, so those without a photo are hidden and get their date when
        // they are first shown. Addresses are kept.
        migrationBuilder.Sql("""
            UPDATE "Products" SET "Status" = 1
            WHERE EXISTS (SELECT 1 FROM "ProductPhotos" WHERE "ProductPhotos"."ProductId" = "Products"."Id");
            UPDATE "Products" SET "AddedOn" = NULL WHERE "Status" = 0;
            UPDATE "Categories" SET "IsVisible" = TRUE;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Status",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "IsVisible",
            table: "Categories");

        migrationBuilder.DropColumn(
            name: "PhotoPath",
            table: "Categories");

        migrationBuilder.AlterColumn<string>(
            name: "Slug",
            table: "Products",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<decimal>(
            name: "Price",
            table: "Products",
            type: "numeric(10,0)",
            precision: 10,
            nullable: false,
            defaultValue: 0m,
            oldClrType: typeof(decimal),
            oldType: "numeric(10,0)",
            oldPrecision: 10,
            oldScale: 0,
            oldNullable: true);

        migrationBuilder.AlterColumn<int>(
            name: "CategoryTypeId",
            table: "Products",
            type: "integer",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);

        migrationBuilder.AlterColumn<DateOnly>(
            name: "AddedOn",
            table: "Products",
            type: "date",
            nullable: false,
            defaultValue: new DateOnly(1, 1, 1),
            oldClrType: typeof(DateOnly),
            oldType: "date",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Slug",
            table: "Categories",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PhotoNote_El",
            table: "Categories",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PhotoNote_En",
            table: "Categories",
            type: "text",
            nullable: false,
            defaultValue: "");
    }
}
