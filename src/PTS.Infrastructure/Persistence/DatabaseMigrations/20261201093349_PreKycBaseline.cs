using Microsoft.EntityFrameworkCore.Migrations;

namespace PTS.Infrastructure.Persistence.DatabaseMigrations;

public partial class PreKycBaseline : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // This is the original pre-KYC schema. Adopt an existing installation without running DDL on its tables.
        migrationBuilder.Sql(
            """
            DO $pre_kyc_baseline$
            DECLARE
                expected_tables CONSTANT text[] := ARRAY[
                    'MaterialCategories', 'Permission', 'Products', 'Provinces', 'Roles', 'UnitCategories',
                    'Materials', 'Districts', 'RolePermission', 'Users', 'Units', 'Municipalities',
                    'UserRole', 'MaterialUnits', 'LocalAdmins', 'Wards', 'Locations', 'Factories'
                ];
                existing_tables integer;
            BEGIN
                SELECT count(*) INTO existing_tables
                FROM pg_catalog.unnest(expected_tables) AS expected(name)
                JOIN pg_catalog.pg_class AS existing ON existing.oid = pg_catalog.to_regclass(pg_catalog.quote_ident(expected.name))
                WHERE existing.relkind IN ('r', 'p');

                IF existing_tables = cardinality(expected_tables) THEN
                    RETURN;
                ELSIF existing_tables <> 0 THEN
                    RAISE EXCEPTION 'Incomplete pre-KYC schema: found % of % expected tables', existing_tables, cardinality(expected_tables);
                END IF;

                CREATE TABLE "MaterialCategories" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    "Code" character varying(50),
                    "Description" character varying(500),
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "ParentCategoryId" uuid,
                    CONSTRAINT "PK_MaterialCategories" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_MaterialCategories_MaterialCategories_ParentCategoryId" FOREIGN KEY ("ParentCategoryId") REFERENCES "MaterialCategories" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "Permission" (
                    "Id" uuid NOT NULL,
                    "Name" character varying(100) NOT NULL,
                    CONSTRAINT "PK_Permission" PRIMARY KEY ("Id")
                );

                CREATE TABLE "Products" (
                    "Id" uuid NOT NULL,
                    "Name" text NOT NULL,
                    "Price" numeric NOT NULL,
                    CONSTRAINT "PK_Products" PRIMARY KEY ("Id")
                );

                CREATE TABLE "Provinces" (
                    "Id" integer NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    "AreaSqKm" text,
                    "Website" text,
                    "HeadquarterEn" text,
                    "HeadquarterNe" text,
                    CONSTRAINT "PK_Provinces" PRIMARY KEY ("Id")
                );

                CREATE TABLE "Roles" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    CONSTRAINT "PK_Roles" PRIMARY KEY ("Id")
                );

                CREATE TABLE "UnitCategories" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    "Description" character varying(500),
                    "CreatedAt" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_UnitCategories" PRIMARY KEY ("Id")
                );

                CREATE TABLE "Materials" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(200) NOT NULL,
                    "NameNp" character varying(200) NOT NULL,
                    "Description" character varying(1000),
                    "IsBatchTracked" boolean NOT NULL,
                    "IsSerialTracked" boolean NOT NULL,
                    "MinimumStockLevel" numeric(18,6) NOT NULL,
                    "ReorderLevel" numeric(18,6) NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "MaterialCategoryId" uuid NOT NULL,
                    CONSTRAINT "PK_Materials" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Materials_MaterialCategories_MaterialCategoryId" FOREIGN KEY ("MaterialCategoryId") REFERENCES "MaterialCategories" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "Districts" (
                    "Id" integer NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    "AreaSqKm" text,
                    "Website" text,
                    "HeadquarterEn" text,
                    "HeadquarterNe" text,
                    "ProvinceId" integer NOT NULL,
                    CONSTRAINT "PK_Districts" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Districts_Provinces_ProvinceId" FOREIGN KEY ("ProvinceId") REFERENCES "Provinces" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "RolePermission" (
                    "RoleId" uuid NOT NULL,
                    "PermissionId" uuid NOT NULL,
                    CONSTRAINT "PK_RolePermission" PRIMARY KEY ("RoleId", "PermissionId"),
                    CONSTRAINT "FK_RolePermission_Permission_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permission" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_RolePermission_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE
                );

                CREATE TABLE "Users" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(200) NOT NULL,
                    "NameNp" character varying(200) NOT NULL,
                    "Contact" character varying(20) NOT NULL,
                    "Email" character varying(256) NOT NULL,
                    "ImageUrl" character varying(500),
                    "PasswordHash" text NOT NULL,
                    "VerificationStatus" boolean NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "RoleId" uuid,
                    CONSTRAINT "PK_Users" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Users_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id")
                );

                CREATE TABLE "Units" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(100) NOT NULL,
                    "NameNp" character varying(100) NOT NULL,
                    "Abbreviation" character varying(20) NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UnitCategoryId" uuid NOT NULL,
                    CONSTRAINT "PK_Units" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Units_UnitCategories_UnitCategoryId" FOREIGN KEY ("UnitCategoryId") REFERENCES "UnitCategories" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "Municipalities" (
                    "Id" integer NOT NULL,
                    "NameEn" character varying(150) NOT NULL,
                    "NameNp" character varying(150) NOT NULL,
                    "CategoryId" integer NOT NULL,
                    "AreaSqKm" text,
                    "Website" text,
                    "DistrictId" integer NOT NULL,
                    CONSTRAINT "PK_Municipalities" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Municipalities_Districts_DistrictId" FOREIGN KEY ("DistrictId") REFERENCES "Districts" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "UserRole" (
                    "UserId" uuid NOT NULL,
                    "RoleId" uuid NOT NULL,
                    CONSTRAINT "PK_UserRole" PRIMARY KEY ("UserId", "RoleId"),
                    CONSTRAINT "FK_UserRole_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_UserRole_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
                );

                CREATE TABLE "MaterialUnits" (
                    "MaterialId" uuid NOT NULL,
                    "UnitId" uuid NOT NULL,
                    "ConversionFactorToBaseUnit" numeric(24,12) NOT NULL,
                    "IsBaseUnit" boolean NOT NULL,
                    CONSTRAINT "PK_MaterialUnits" PRIMARY KEY ("MaterialId", "UnitId"),
                    CONSTRAINT "CK_MaterialUnits_BaseFactor" CHECK (NOT "IsBaseUnit" OR "ConversionFactorToBaseUnit" = 1),
                    CONSTRAINT "CK_MaterialUnits_ConversionFactor_Positive" CHECK ("ConversionFactorToBaseUnit" > 0),
                    CONSTRAINT "FK_MaterialUnits_Materials_MaterialId" FOREIGN KEY ("MaterialId") REFERENCES "Materials" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_MaterialUnits_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "LocalAdmins" (
                    "UserId" uuid NOT NULL,
                    "MunicipalityId" integer NOT NULL,
                    CONSTRAINT "PK_LocalAdmins" PRIMARY KEY ("UserId"),
                    CONSTRAINT "FK_LocalAdmins_Municipalities_MunicipalityId" FOREIGN KEY ("MunicipalityId") REFERENCES "Municipalities" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_LocalAdmins_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
                );

                CREATE TABLE "Wards" (
                    "Id" integer NOT NULL,
                    "Number" integer NOT NULL,
                    "MunicipalityId" integer NOT NULL,
                    CONSTRAINT "PK_Wards" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Wards_Municipalities_MunicipalityId" FOREIGN KEY ("MunicipalityId") REFERENCES "Municipalities" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "Locations" (
                    "Id" uuid NOT NULL,
                    "MunicipalityId" integer NOT NULL,
                    "WardId" integer NOT NULL,
                    "AddressLine" character varying(300),
                    "GpsCoordinates" character varying(100),
                    "CreatedAt" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_Locations" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Locations_Municipalities_MunicipalityId" FOREIGN KEY ("MunicipalityId") REFERENCES "Municipalities" ("Id") ON DELETE CASCADE,
                    CONSTRAINT "FK_Locations_Wards_WardId" FOREIGN KEY ("WardId") REFERENCES "Wards" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE "Factories" (
                    "Id" uuid NOT NULL,
                    "NameEn" character varying(200) NOT NULL,
                    "NameNp" character varying(200) NOT NULL,
                    "PanNumber" character varying(50) NOT NULL,
                    "EstablishedDate" timestamp with time zone NOT NULL,
                    "Email" character varying(256) NOT NULL,
                    "ContactNum" character varying(20) NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "LocationId" uuid NOT NULL,
                    "FactoryAdminId" uuid NOT NULL,
                    CONSTRAINT "PK_Factories" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_Factories_Locations_LocationId" FOREIGN KEY ("LocationId") REFERENCES "Locations" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_Factories_Users_FactoryAdminId" FOREIGN KEY ("FactoryAdminId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
                );

                CREATE INDEX "IX_Districts_ProvinceId" ON "Districts" ("ProvinceId");
                CREATE INDEX "IX_Factories_FactoryAdminId" ON "Factories" ("FactoryAdminId");
                CREATE INDEX "IX_Factories_LocationId" ON "Factories" ("LocationId");
                CREATE UNIQUE INDEX "IX_Factories_PanNumber" ON "Factories" ("PanNumber");
                CREATE INDEX "IX_LocalAdmins_MunicipalityId" ON "LocalAdmins" ("MunicipalityId");
                CREATE INDEX "IX_Locations_MunicipalityId" ON "Locations" ("MunicipalityId");
                CREATE INDEX "IX_Locations_WardId" ON "Locations" ("WardId");
                CREATE UNIQUE INDEX "IX_MaterialCategories_Code" ON "MaterialCategories" ("Code");
                CREATE UNIQUE INDEX "IX_MaterialCategories_NameEn" ON "MaterialCategories" ("NameEn");
                CREATE INDEX "IX_MaterialCategories_ParentCategoryId" ON "MaterialCategories" ("ParentCategoryId");
                CREATE INDEX "IX_Materials_MaterialCategoryId" ON "Materials" ("MaterialCategoryId");
                CREATE UNIQUE INDEX "IX_Materials_NameEn" ON "Materials" ("NameEn");
                CREATE UNIQUE INDEX "IX_MaterialUnits_MaterialId" ON "MaterialUnits" ("MaterialId") WHERE "IsBaseUnit" = TRUE;
                CREATE INDEX "IX_MaterialUnits_UnitId" ON "MaterialUnits" ("UnitId");
                CREATE INDEX "IX_Municipalities_DistrictId" ON "Municipalities" ("DistrictId");
                CREATE UNIQUE INDEX "IX_Permission_Name" ON "Permission" ("Name");
                CREATE INDEX "IX_RolePermission_PermissionId" ON "RolePermission" ("PermissionId");
                CREATE UNIQUE INDEX "IX_Roles_NameEn" ON "Roles" ("NameEn");
                CREATE UNIQUE INDEX "IX_Roles_NameNp" ON "Roles" ("NameNp");
                CREATE UNIQUE INDEX "IX_UnitCategories_NameEn" ON "UnitCategories" ("NameEn");
                CREATE UNIQUE INDEX "IX_UnitCategories_NameNp" ON "UnitCategories" ("NameNp");
                CREATE UNIQUE INDEX "IX_Units_UnitCategoryId_Abbreviation" ON "Units" ("UnitCategoryId", "Abbreviation");
                CREATE UNIQUE INDEX "IX_Units_UnitCategoryId_NameEn" ON "Units" ("UnitCategoryId", "NameEn");
                CREATE INDEX "IX_UserRole_RoleId" ON "UserRole" ("RoleId");
                CREATE UNIQUE INDEX "IX_Users_Contact" ON "Users" ("Contact");
                CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
                CREATE INDEX "IX_Users_RoleId" ON "Users" ("RoleId");
                CREATE UNIQUE INDEX "IX_Wards_MunicipalityId_Number" ON "Wards" ("MunicipalityId", "Number");
            END;
            $pre_kyc_baseline$;
            """
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException(
            "The pre-KYC baseline may contain pre-existing data and cannot be reverted."
        );
}
