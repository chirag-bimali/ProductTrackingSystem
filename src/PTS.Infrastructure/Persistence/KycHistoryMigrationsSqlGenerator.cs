using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Migrations;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence;

// Install the guard whenever EF creates this table, including from a fresh local migration.
#pragma warning disable EF1001 // The Npgsql generator constructor requires provider options.
internal sealed class KycHistoryMigrationsSqlGenerator(
    MigrationsSqlGeneratorDependencies dependencies, INpgsqlSingletonOptions options
) : NpgsqlMigrationsSqlGenerator(dependencies, options)
#pragma warning restore EF1001
{
    protected override void Generate(CreateTableOperation operation, IModel? model,
        MigrationCommandListBuilder builder, bool terminate = true)
    {
        base.Generate(operation, model, builder, terminate);
        if (operation.Name != nameof(KycReviewHistory))
            return;

        builder.AppendLine("""
            CREATE FUNCTION prevent_kyc_history_change() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'KYC review history is append-only' USING ERRCODE = '55000';
            END;
            $$;
            CREATE TRIGGER kyc_history_append_only
            BEFORE UPDATE OR DELETE OR TRUNCATE ON "KycReviewHistory"
            FOR EACH STATEMENT EXECUTE FUNCTION prevent_kyc_history_change();
            """).EndCommand();
    }

    protected override void Generate(DropTableOperation operation, IModel? model,
        MigrationCommandListBuilder builder, bool terminate = true)
    {
        base.Generate(operation, model, builder, terminate);
        if (operation.Name == nameof(KycReviewHistory))
            builder.AppendLine("DROP FUNCTION prevent_kyc_history_change();").EndCommand();
    }
}
