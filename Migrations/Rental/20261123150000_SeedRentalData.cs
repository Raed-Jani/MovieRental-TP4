using CinemaApp.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CinemaApp.Migrations.Rental;

[DbContext(typeof(RentalDbContext))]
[Migration("20261123150000_SeedRentalData")]
public partial class SeedRentalData : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            SET IDENTITY_INSERT [rental].[MembershipTypes] ON;
            IF NOT EXISTS (SELECT 1 FROM [rental].[MembershipTypes] WHERE [Id] = 1)
                INSERT INTO [rental].[MembershipTypes] ([Id], [DiscountPercent], [Name]) VALUES (1, 0, N'Standard');
            IF NOT EXISTS (SELECT 1 FROM [rental].[MembershipTypes] WHERE [Id] = 2)
                INSERT INTO [rental].[MembershipTypes] ([Id], [DiscountPercent], [Name]) VALUES (2, 10, N'Premium');
            IF NOT EXISTS (SELECT 1 FROM [rental].[MembershipTypes] WHERE [Id] = 3)
                INSERT INTO [rental].[MembershipTypes] ([Id], [DiscountPercent], [Name]) VALUES (3, 20, N'Gold');
            SET IDENTITY_INSERT [rental].[MembershipTypes] OFF;
            """);

        migrationBuilder.Sql("""
            SET IDENTITY_INSERT [rental].[Customers] ON;
            IF NOT EXISTS (SELECT 1 FROM [rental].[Customers] WHERE [Id] = 1)
                INSERT INTO [rental].[Customers] ([Id], [Email], [MembershipTypeId], [Name]) VALUES (1, N'amal@example.com', 2, N'Amal Ben Salah');
            IF NOT EXISTS (SELECT 1 FROM [rental].[Customers] WHERE [Id] = 2)
                INSERT INTO [rental].[Customers] ([Id], [Email], [MembershipTypeId], [Name]) VALUES (2, N'youssef@example.com', 1, N'Youssef Trabelsi');
            SET IDENTITY_INSERT [rental].[Customers] OFF;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM [rental].[Customers] WHERE [Id] IN (1, 2);");
        migrationBuilder.Sql("DELETE FROM [rental].[MembershipTypes] WHERE [Id] IN (1, 2, 3);");
    }
}
