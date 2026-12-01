using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PTS.Infrastructure.Persistence.DatabaseMigrations
{
    /// <inheritdoc />
    public partial class AddRetailKyc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BusinessProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameNp = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PrimaryWardId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessProfiles", x => x.Id);
                    table.UniqueConstraint("AK_BusinessProfiles_Id_OwnerId", x => new { x.Id, x.OwnerId });
                    table.ForeignKey(
                        name: "FK_BusinessProfiles_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BusinessProfiles_Wards_PrimaryWardId",
                        column: x => x.PrimaryWardId,
                        principalTable: "Wards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KycSubmissions",
                columns: table => new
                {
                    Reference = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BusinessProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewMunicipalityId = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KycSubmissions", x => x.Reference);
                    table.ForeignKey(
                        name: "FK_KycSubmissions_BusinessProfiles_BusinessProfileId_Applicant~",
                        columns: x => new { x.BusinessProfileId, x.ApplicantId },
                        principalTable: "BusinessProfiles",
                        principalColumns: new[] { "Id", "OwnerId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KycSubmissions_Municipalities_ReviewMunicipalityId",
                        column: x => x.ReviewMunicipalityId,
                        principalTable: "Municipalities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KycApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionReference = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameNp = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WardId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    BirthDateBs = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    BirthDateAd = table.Column<DateOnly>(type: "date", nullable: true),
                    CitizenshipIssueDateBs = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CitizenshipIssueDateAd = table.Column<DateOnly>(type: "date", nullable: true),
                    CitizenshipIssuingDistrictId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KycApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KycApplications_Districts_CitizenshipIssuingDistrictId",
                        column: x => x.CitizenshipIssuingDistrictId,
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KycApplications_KycSubmissions_SubmissionReference",
                        column: x => x.SubmissionReference,
                        principalTable: "KycSubmissions",
                        principalColumn: "Reference",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KycApplications_Wards_WardId",
                        column: x => x.WardId,
                        principalTable: "Wards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KycDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Number = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KycDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KycDocuments_KycApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "KycApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KycDocumentPages",
                columns: table => new
                {
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PageNumber = table.Column<int>(type: "integer", nullable: false),
                    Label = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    StorageKey = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KycDocumentPages", x => new { x.DocumentId, x.PageNumber });
                    table.ForeignKey(
                        name: "FK_KycDocumentPages_KycDocuments_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "KycDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessProfiles_OwnerId",
                table: "BusinessProfiles",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessProfiles_PrimaryWardId",
                table: "BusinessProfiles",
                column: "PrimaryWardId");

            migrationBuilder.CreateIndex(
                name: "IX_KycApplications_CitizenshipIssuingDistrictId",
                table: "KycApplications",
                column: "CitizenshipIssuingDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_KycApplications_SubmissionReference_Kind",
                table: "KycApplications",
                columns: new[] { "SubmissionReference", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KycApplications_WardId",
                table: "KycApplications",
                column: "WardId");

            migrationBuilder.CreateIndex(
                name: "IX_KycDocuments_ApplicationId_Category",
                table: "KycDocuments",
                columns: new[] { "ApplicationId", "Category" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KycSubmissions_ApplicantId_RequestId",
                table: "KycSubmissions",
                columns: new[] { "ApplicantId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KycSubmissions_BusinessProfileId",
                table: "KycSubmissions",
                column: "BusinessProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KycSubmissions_BusinessProfileId_ApplicantId",
                table: "KycSubmissions",
                columns: new[] { "BusinessProfileId", "ApplicantId" });

            migrationBuilder.CreateIndex(
                name: "IX_KycSubmissions_ReviewMunicipalityId",
                table: "KycSubmissions",
                column: "ReviewMunicipalityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KycDocumentPages");

            migrationBuilder.DropTable(
                name: "KycDocuments");

            migrationBuilder.DropTable(
                name: "KycApplications");

            migrationBuilder.DropTable(
                name: "KycSubmissions");

            migrationBuilder.DropTable(
                name: "BusinessProfiles");
        }
    }
}
