using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PTS.Infrastructure.Persistence.DatabaseMigrations
{
    /// <inheritdoc />
    public partial class AddPersonalKycReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DecidedAt",
                table: "KycApplications",
                type: "timestamp with time zone",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "KycApplications",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedById",
                table: "KycApplications",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_KycApplications_ReviewedById",
                table: "KycApplications",
                column: "ReviewedById"
            );

            migrationBuilder.AddForeignKey(
                name: "FK_KycApplications_Users_ReviewedById",
                table: "KycApplications",
                column: "ReviewedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );

            // Existing installations do not run the development permission seeders.
            migrationBuilder.Sql(
                """
                INSERT INTO "Permission" ("Id", "Name")
                VALUES ('aa5ccc1c-9926-4e37-9d00-e2d2748c31b6', 'kyc.review')
                ON CONFLICT ("Name") DO NOTHING;

                INSERT INTO "RolePermission" ("RoleId", "PermissionId")
                SELECT role."Id", permission."Id"
                FROM "Roles" AS role
                CROSS JOIN "Permission" AS permission
                WHERE role."NameEn" = 'LocalAdmin' AND permission."Name" = 'kyc.review'
                ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                LOCK TABLE "KycApplications" IN ACCESS EXCLUSIVE MODE;
                DO $personal_kyc_review$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "KycApplications" WHERE "ReviewedById" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back Personal KYC review after decisions have been recorded.';
                    END IF;
                END
                $personal_kyc_review$;

                DELETE FROM "Permission"
                WHERE "Id" = 'aa5ccc1c-9926-4e37-9d00-e2d2748c31b6' AND "Name" = 'kyc.review';
                """
            );

            migrationBuilder.DropForeignKey(
                name: "FK_KycApplications_Users_ReviewedById",
                table: "KycApplications"
            );

            migrationBuilder.DropIndex(
                name: "IX_KycApplications_ReviewedById",
                table: "KycApplications"
            );

            migrationBuilder.DropColumn(name: "DecidedAt", table: "KycApplications");

            migrationBuilder.DropColumn(name: "RejectionReason", table: "KycApplications");

            migrationBuilder.DropColumn(name: "ReviewedById", table: "KycApplications");
        }
    }
}
