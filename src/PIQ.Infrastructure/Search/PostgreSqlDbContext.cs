using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using PIQ.Domain.Models;
using PIQ.Domain.Search;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// PostgreSQL context for the search and metadata engine (docs/project-specifications.md §4.2). It holds
/// only the derived, re-buildable search projection — the canonical system of record lives in
/// <see cref="Persistence.SqlServerDbContext"/>.
/// Schema source: <c>Persistence/Scripts/init_postgres_tsvector.sql</c> (DDL, not EF migrations, because
/// the generated <c>tsvector</c> column and GIN indexes are PostgreSQL-specific DDL).
/// </summary>
public class PostgreSqlDbContext : DbContext
{
    /// <summary>Creates the context.</summary>
    /// <param name="options">Context options carrying the PostgreSQL connection.</param>
    public PostgreSqlDbContext(DbContextOptions<PostgreSqlDbContext> options)
        : base(options)
    {
    }

    /// <summary>Searchable news, filings and transcripts.</summary>
    public DbSet<KnowledgeSearchDocument> KnowledgeSearch => Set<KnowledgeSearchDocument>();

    /// <summary>Semi-structured event payloads.</summary>
    public DbSet<EventMetadataEntry> EventMetadata => Set<EventMetadataEntry>();

    /// <summary>Digital Investment Memory records: post-mortems, lessons learned and outcome narratives (WI-0033).</summary>
    public DbSet<MemoryRecord> MemoryRecords => Set<MemoryRecord>();

    /// <summary>The durable agent-turn history (WAVE-6.2, WI-0033).</summary>
    public DbSet<AgentTurnEntry> AgentTurns => Set<AgentTurnEntry>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);

        // WAVE-6.2 (WI-0033): the durable agent-turn history. Typed columns, not JSONB: a turn is read by correlation and ordered
        // by its instant, so it is a row the platform queries, not a semi-structured payload.
        modelBuilder.Entity<AgentTurnEntry>(entity =>
        {
            entity.ToTable("agent_turns");
            entity.HasKey(turn => turn.TurnId);
            entity.Property(turn => turn.TurnId).HasColumnName("TurnId").ValueGeneratedNever();
            entity.Property(turn => turn.CorrelationId).HasColumnName("CorrelationId");
            entity.Property(turn => turn.Role).HasColumnName("Role").HasMaxLength(32);
            entity.Property(turn => turn.Sender).HasColumnName("Sender").HasMaxLength(32);
            entity.Property(turn => turn.ModelId).HasColumnName("ModelId").HasMaxLength(128);
            entity.Property(turn => turn.Outcome).HasColumnName("Outcome").HasMaxLength(32);
            entity.Property(turn => turn.Detail).HasColumnName("Detail");
            entity.Property(turn => turn.AnswerText).HasColumnName("AnswerText");
            entity.Property(turn => turn.RequestFingerprint).HasColumnName("RequestFingerprint").HasMaxLength(64);
            entity.Property(turn => turn.ResponseFingerprint).HasColumnName("ResponseFingerprint").HasMaxLength(64);
            entity.Property(turn => turn.EvidenceFingerprint).HasColumnName("EvidenceFingerprint").HasMaxLength(64);
            entity.Property(turn => turn.OpportunityId).HasColumnName("OpportunityId");
            entity.Property(turn => turn.StartedAtUtc).HasColumnName("StartedAtUtc");
            entity.Property(turn => turn.DurationMilliseconds).HasColumnName("DurationMilliseconds");
            entity.HasIndex(turn => turn.CorrelationId).HasDatabaseName("ix_agent_turns_correlation");
            entity.HasIndex(turn => turn.StartedAtUtc).HasDatabaseName("ix_agent_turns_started");
        });

        modelBuilder.Entity<KnowledgeSearchDocument>(entity =>
        {
            entity.ToTable("knowledge_search");
            entity.HasKey(document => document.Id);
            entity.Property(document => document.Id)
                .HasColumnName("Id")
                .ValueGeneratedNever();

            entity.Property(document => document.OpportunityId).HasColumnName("OpportunityId");
            entity.Property(document => document.SourceType)
                .HasColumnName("SourceType")
                .HasConversion<string>()
                .HasMaxLength(32);
            entity.Property(document => document.Symbol).HasColumnName("Symbol").HasMaxLength(32);
            entity.Property(document => document.Title).HasColumnName("Title");
            entity.Property(document => document.Body).HasColumnName("Body");
            entity.Property(document => document.Provider).HasColumnName("Provider").HasMaxLength(128);
            entity.Property(document => document.SourceUri).HasColumnName("SourceUri");
            entity.Property(document => document.PublishedAt).HasColumnName("PublishedAt");
            entity.Property(document => document.MetadataJson)
                .HasColumnName("Metadata")
                .HasColumnType("jsonb")
                .HasDefaultValue("{}");
            entity.Property(document => document.CreatedAt)
                .HasColumnName("CreatedAt")
                .HasDefaultValueSql("now()");

            // Generated by the database from Title and Body; never written by EF.
            entity.Property<NpgsqlTsVector>("SearchVector")
                .HasColumnName("SearchVector")
                .ValueGeneratedOnAddOrUpdate();

            entity.HasIndex(document => new { document.OpportunityId, document.PublishedAt });
            entity.HasIndex(document => new { document.SourceType, document.PublishedAt });
        });

        modelBuilder.Entity<EventMetadataEntry>(entity =>
        {
            entity.ToTable("event_metadata");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Id)
                .HasColumnName("Id")
                .ValueGeneratedNever();

            entity.Property(entry => entry.OpportunityId).HasColumnName("OpportunityId");
            entity.Property(entry => entry.EventType)
                .HasColumnName("EventType")
                .HasMaxLength(128);
            entity.Property(entry => entry.EventTimestamp).HasColumnName("EventTimestamp");
            entity.Property(entry => entry.Source).HasColumnName("Source").HasMaxLength(128);
            entity.Property(entry => entry.PayloadJson)
                .HasColumnName("Payload")
                .HasColumnType("jsonb")
                .HasDefaultValue("{}");
            entity.Property(entry => entry.CreatedAt)
                .HasColumnName("CreatedAt")
                .HasDefaultValueSql("now()");

            entity.HasIndex(entry => new { entry.OpportunityId, entry.EventTimestamp });
            entity.HasIndex(entry => new { entry.EventType, entry.EventTimestamp });
        });

        modelBuilder.Entity<MemoryRecord>(entity =>
        {
            entity.ToTable("memory_records");
            entity.HasKey(record => record.MemoryRecordId);
            entity.Property(record => record.MemoryRecordId)
                .HasColumnName("Id")
                .ValueGeneratedNever();

            entity.Property(record => record.Kind)
                .HasColumnName("Kind")
                .HasConversion<string>()
                .HasMaxLength(32);
            entity.Property(record => record.OpportunityId).HasColumnName("OpportunityId");
            entity.Property(record => record.Symbol).HasColumnName("Symbol").HasMaxLength(32);
            entity.Property(record => record.Title).HasColumnName("Title");
            entity.Property(record => record.Narrative).HasColumnName("Narrative");
            entity.Property(record => record.EvidenceFingerprintsJson)
                .HasColumnName("EvidenceFingerprints")
                .HasColumnType("jsonb")
                .HasDefaultValue("[]");
            entity.Property(record => record.Author).HasColumnName("Author").HasMaxLength(128);
            entity.Property(record => record.OccurredAt).HasColumnName("OccurredAt");
            entity.Property(record => record.RecordedAt).HasColumnName("RecordedAt");

            // Generated by the database from Title and Narrative; never written by EF.
            entity.Property<NpgsqlTsVector>("SearchVector")
                .HasColumnName("SearchVector")
                .ValueGeneratedOnAddOrUpdate();

            entity.HasIndex(record => new { record.OpportunityId, record.OccurredAt });
            entity.HasIndex(record => new { record.Kind, record.OccurredAt });
        });
    }
}

