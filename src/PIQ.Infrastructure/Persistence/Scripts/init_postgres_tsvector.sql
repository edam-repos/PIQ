-- ============================================================================
--  PIQ · Search & Metadata Engine (PostgreSQL 17)
--  Canonical source: PIQ 02 (Technical Architecture) · PIQ 05 Domain 13/16
--  Runtime contract:  docs/project-specifications.md §4.2 and §8.2
--
--  Purpose
--    Store the searchable projection of news, SEC filings and earnings
--    transcripts with native `tsvector` full-text search, semi-structured event
--    metadata as `JSONB`, and the Digital Investment Memory records that have no
--    home in the relational system of record (WAVE-1.5, WI-0033). SQL Server
--    remains the system of record (see PIQ-05-Canonical-Data-Model.md); this
--    database holds derived, re-buildable search data and the memory records
--    themselves, so it is never the authority for a canonical fact.
--
--  Idempotent: safe to run repeatedly (`CREATE ... IF NOT EXISTS`).
--  Usage:
--    psql -h localhost -U postgres -d piq_digital_memory \
--         -f src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql
--
--  Prerequisite: the database `piq_digital_memory` must already exist
--  (the piq-postgres container creates it from POSTGRES_DB).
-- ============================================================================

BEGIN;

-- ---------------------------------------------------------------------------
-- 1. Full-text knowledge documents (news, filings, transcripts)
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS knowledge_search (
    "Id"            uuid             PRIMARY KEY,
    "OpportunityId" uuid             NULL,
    "SourceType"    varchar(32)      NOT NULL,
    "Symbol"        varchar(32)      NULL,
    "Title"         text             NOT NULL DEFAULT '',
    "Body"          text             NOT NULL DEFAULT '',
    "Provider"      varchar(128)     NOT NULL DEFAULT '',
    "SourceUri"     text             NULL,
    "PublishedAt"   timestamptz      NOT NULL,
    "Metadata"      jsonb            NOT NULL DEFAULT '{}'::jsonb,
    "CreatedAt"     timestamptz      NOT NULL DEFAULT now(),

    -- Derived, always-correct search vector. Title is weighted above body so a
    -- headline match outranks the same term buried in a transcript.
    -- NOTE: the expression must stay IMMUTABLE (explicit 'english' regconfig),
    -- otherwise PostgreSQL rejects the generated column.
    "SearchVector"  tsvector         GENERATED ALWAYS AS (
        setweight(to_tsvector('english', coalesce("Title", '')), 'A') ||
        setweight(to_tsvector('english', coalesce("Body", '')),  'B')
    ) STORED,

    CONSTRAINT ck_knowledge_search_source_type
        CHECK ("SourceType" IN ('News', 'Filing', 'Transcript')),
    CONSTRAINT ck_knowledge_search_published_at
        CHECK ("PublishedAt" > '1900-01-01'),
    CONSTRAINT ck_knowledge_search_metadata_is_object
        CHECK (jsonb_typeof("Metadata") = 'object')
);

COMMENT ON TABLE knowledge_search IS
    'Searchable projection of news, SEC filings and earnings transcripts (PIQ 05 Domains 13 and 16).';
COMMENT ON COLUMN knowledge_search."SearchVector" IS
    'Generated tsvector: title weight A, body weight B. GIN-indexed for phrase and ranked search.';
COMMENT ON COLUMN knowledge_search."Metadata" IS
    'Provider-specific attributes; queried with JSONB containment operators.';

-- GIN index over the search vector: the primary access path for text search.
CREATE INDEX IF NOT EXISTS ix_knowledge_search_vector
    ON knowledge_search USING gin ("SearchVector");

-- GIN index over JSON attributes: containment (@>) and existence (?) queries.
CREATE INDEX IF NOT EXISTS ix_knowledge_search_metadata
    ON knowledge_search USING gin ("Metadata" jsonb_path_ops);

-- Deterministic ordering and opportunity-scoped retrieval.
CREATE INDEX IF NOT EXISTS ix_knowledge_search_opportunity_published
    ON knowledge_search ("OpportunityId", "PublishedAt" DESC);

CREATE INDEX IF NOT EXISTS ix_knowledge_search_source_type_published
    ON knowledge_search ("SourceType", "PublishedAt" DESC);

-- ---------------------------------------------------------------------------
-- 2. Semi-structured event metadata
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS event_metadata (
    "Id"             uuid         PRIMARY KEY,
    "OpportunityId"  uuid         NULL,
    "EventType"      varchar(128) NOT NULL,
    "EventTimestamp" timestamptz  NOT NULL,
    "Source"         varchar(128) NOT NULL DEFAULT '',
    "Payload"        jsonb        NOT NULL DEFAULT '{}'::jsonb,
    "CreatedAt"      timestamptz  NOT NULL DEFAULT now(),

    CONSTRAINT ck_event_metadata_payload_is_object
        CHECK (jsonb_typeof("Payload") = 'object')
);

COMMENT ON TABLE event_metadata IS
    'Schema-less event payloads (guidance changes, insider filings, macro prints) kept as JSONB (PIQ 02).';

CREATE INDEX IF NOT EXISTS ix_event_metadata_payload
    ON event_metadata USING gin ("Payload" jsonb_path_ops);

CREATE INDEX IF NOT EXISTS ix_event_metadata_opportunity_timestamp
    ON event_metadata ("OpportunityId", "EventTimestamp" DESC);

CREATE INDEX IF NOT EXISTS ix_event_metadata_event_type_timestamp
    ON event_metadata ("EventType", "EventTimestamp" DESC);

-- ---------------------------------------------------------------------------
-- 3. Ranked search with keyword highlighting
--    Used by the WAVE-1.1 search repositories (WI-0008) and any psql session.
-- ---------------------------------------------------------------------------
-- Drop the superseded 3-argument signature so re-running the script upgrades in place instead of
-- creating an overload (a no-op on a fresh database).
DROP FUNCTION IF EXISTS piq_search_documents(text, integer, varchar);

CREATE OR REPLACE FUNCTION piq_search_documents(
    p_query text,
    p_limit integer DEFAULT 20,
    p_source_type varchar DEFAULT NULL,
    p_opportunity_id uuid DEFAULT NULL)
RETURNS TABLE (
    "Id"            uuid,
    "OpportunityId" uuid,
    "SourceType"    varchar,
    "Title"         text,
    "PublishedAt"   timestamptz,
    "Rank"          real,
    "Headline"      text)
LANGUAGE sql
STABLE
AS $$
    SELECT documents."Id",
           documents."OpportunityId",
           documents."SourceType",
           documents."Title",
           documents."PublishedAt",
           ts_rank(documents."SearchVector", parsed.query) AS "Rank",
           ts_headline(
               'english',
               documents."Body",
               parsed.query,
               'StartSel=<mark>, StopSel=</mark>, MaxWords=36, MinWords=10, ShortWord=3, MaxFragments=2'
           ) AS "Headline"
    FROM knowledge_search AS documents
    CROSS JOIN LATERAL (SELECT websearch_to_tsquery('english', p_query) AS query) AS parsed
    WHERE documents."SearchVector" @@ parsed.query
      AND (p_source_type IS NULL OR documents."SourceType" = p_source_type)
      AND (p_opportunity_id IS NULL OR documents."OpportunityId" = p_opportunity_id)
    ORDER BY "Rank" DESC, documents."PublishedAt" DESC
    LIMIT LEAST(coalesce(p_limit, 20), 200);
$$;

COMMENT ON FUNCTION piq_search_documents(text, integer, varchar, uuid) IS
    'Ranked full-text search over knowledge_search with <mark>-highlighted body fragments.';

-- ---------------------------------------------------------------------------
-- 4. Digital Investment Memory records (WAVE-1.5, WI-0033)
--    What has no home in the system of record: post-mortems, lessons learned and
--    outcome narratives. The facts they are about are indexed, never copied, so
--    this table holds the interpretation and only the identifiers and
--    fingerprints of the facts (DEC-045). "OpportunityId" is deliberately
--    nullable: a lesson outlives the position that taught it.
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS memory_records (
    "Id"                   uuid         PRIMARY KEY,
    "Kind"                 varchar(32)  NOT NULL,
    "OpportunityId"        uuid         NULL,
    "Symbol"               varchar(32)  NOT NULL DEFAULT '',
    "Title"                text         NOT NULL DEFAULT '',
    "Narrative"            text         NOT NULL DEFAULT '',
    "EvidenceFingerprints" jsonb        NOT NULL DEFAULT '[]'::jsonb,
    "Author"               varchar(128) NOT NULL DEFAULT '',
    "OccurredAt"           timestamptz  NOT NULL DEFAULT now(),
    "RecordedAt"           timestamptz  NOT NULL DEFAULT now(),

    -- Derived, always-correct search vector. Title is weighted above the narrative
    -- for the same reason a headline outranks a paragraph. The expression stays
    -- IMMUTABLE through the explicit 'english' regconfig.
    "SearchVector"         tsvector     GENERATED ALWAYS AS (
        setweight(to_tsvector('english', coalesce("Title", '')),     'A') ||
        setweight(to_tsvector('english', coalesce("Narrative", '')), 'B')
    ) STORED,

    CONSTRAINT ck_memory_records_kind
        CHECK ("Kind" IN ('PostMortem', 'Lesson', 'OutcomeNarrative')),
    CONSTRAINT ck_memory_records_citations_is_array
        CHECK (jsonb_typeof("EvidenceFingerprints") = 'array'),
    CONSTRAINT ck_memory_records_occurred_at
        CHECK ("OccurredAt" > '1900-01-01')
);

COMMENT ON TABLE memory_records IS
    'Digital Investment Memory: post-mortems, lessons learned and outcome narratives indexed by tsvector (WI-0033).';
COMMENT ON COLUMN memory_records."EvidenceFingerprints" IS
    'Fingerprints of the recorded facts the narrative explains, so a lesson points at the number it is about (DEC-036).';
COMMENT ON COLUMN memory_records."SearchVector" IS
    'Generated tsvector: title weight A, narrative weight B. GIN-indexed.';

CREATE INDEX IF NOT EXISTS ix_memory_records_vector
    ON memory_records USING gin ("SearchVector");

CREATE INDEX IF NOT EXISTS ix_memory_records_opportunity_occurred
    ON memory_records ("OpportunityId", "OccurredAt" DESC);

CREATE INDEX IF NOT EXISTS ix_memory_records_kind_occurred
    ON memory_records ("Kind", "OccurredAt" DESC);

-- Ranked memory search over what the platform stores and what it indexes. One query answers "have we
-- seen something like this before": the lessons the platform wrote down and the facts it recorded,
-- ranked together, each hit carrying the identifier of the row that owns it (DEC-045).
DROP FUNCTION IF EXISTS piq_search_memory(text, integer, uuid, varchar);

CREATE OR REPLACE FUNCTION piq_search_memory(
    p_query text,
    p_limit integer DEFAULT 20,
    p_opportunity_id uuid DEFAULT '00000000-0000-0000-0000-000000000000',
    p_kind varchar DEFAULT '')
RETURNS TABLE (
    "Id"            uuid,
    "Source"        varchar,
    "Title"         text,
    "Snippet"       text,
    "Rank"          real,
    "OpportunityId" uuid,
    "OccurredAt"    timestamptz)
LANGUAGE sql
STABLE
AS $$
    WITH parsed AS (
        SELECT websearch_to_tsquery('english', p_query) AS query
    ),
    hits AS (
        SELECT records."Id",
               'MemoryRecord'::varchar AS "Source",
               records."Title",
               ts_headline(
                   'english',
                   records."Narrative",
                   parsed.query,
                   'StartSel=<mark>, StopSel=</mark>, MaxWords=36, MinWords=10, ShortWord=3, MaxFragments=2'
               ) AS "Snippet",
               ts_rank(records."SearchVector", parsed.query) AS "Rank",
               records."OpportunityId",
               records."OccurredAt"
        FROM memory_records AS records
        CROSS JOIN parsed
        WHERE records."SearchVector" @@ parsed.query
          AND (p_kind = '' OR records."Kind" = p_kind)
          AND (p_opportunity_id = '00000000-0000-0000-0000-000000000000'::uuid OR records."OpportunityId" = p_opportunity_id)

        UNION ALL

        SELECT documents."Id",
               'IndexedDocument'::varchar AS "Source",
               documents."Title",
               ts_headline(
                   'english',
                   documents."Body",
                   parsed.query,
                   'StartSel=<mark>, StopSel=</mark>, MaxWords=36, MinWords=10, ShortWord=3, MaxFragments=2'
               ) AS "Snippet",
               ts_rank(documents."SearchVector", parsed.query) AS "Rank",
               documents."OpportunityId",
               documents."PublishedAt" AS "OccurredAt"
        FROM knowledge_search AS documents
        CROSS JOIN parsed
        WHERE documents."SearchVector" @@ parsed.query
          -- A document is not a kind of memory record: asking for a kind excludes the other store.
          AND p_kind = ''
          AND (p_opportunity_id = '00000000-0000-0000-0000-000000000000'::uuid OR documents."OpportunityId" = p_opportunity_id)
    )
    SELECT hits."Id",
           hits."Source",
           hits."Title",
           hits."Snippet",
           hits."Rank",
           hits."OpportunityId",
           hits."OccurredAt"
    FROM hits
    ORDER BY hits."Rank" DESC, hits."OccurredAt" DESC, hits."Id"
    LIMIT LEAST(coalesce(p_limit, 20), 200);
$$;

COMMENT ON FUNCTION piq_search_memory(text, integer, uuid, varchar) IS
    'Ranked Digital Investment Memory search over memory_records and knowledge_search (WI-0033).';

COMMIT;

-- ---------------------------------------------------------------------------
-- 6. Agent turns (WAVE-6.2, WI-0033, DEC-045)
--    The durable history of the agent turn loop. Typed columns rather than a
--    JSONB blob: a turn is read back by its correlation and ordered by the
--    instant it started, so it is a row the platform queries.
-- ---------------------------------------------------------------------------
BEGIN;

CREATE TABLE IF NOT EXISTS agent_turns (
    "TurnId"               uuid                PRIMARY KEY,
    "CorrelationId"        uuid                NOT NULL,
    "Role"                 varchar(32)         NOT NULL,
    "Sender"               varchar(32)         NOT NULL,
    "ModelId"              varchar(128)        NOT NULL DEFAULT '',
    "Outcome"              varchar(32)         NOT NULL,
    "Detail"               text                NOT NULL DEFAULT '',
    "AnswerText"           text                NOT NULL DEFAULT '',
    "RequestFingerprint"   varchar(64)         NOT NULL DEFAULT '',
    "ResponseFingerprint"  varchar(64)         NOT NULL DEFAULT '',
    "EvidenceFingerprint"  varchar(64)         NOT NULL DEFAULT '',
    "OpportunityId"        uuid                NULL,
    "StartedAtUtc"         timestamptz         NOT NULL,
    "DurationMilliseconds" double precision    NOT NULL DEFAULT 0,

    CONSTRAINT ck_agent_turns_outcome
        CHECK ("Outcome" IN ('Completed', 'Failed', 'Refused', 'Cancelled'))
);

CREATE INDEX IF NOT EXISTS ix_agent_turns_correlation
    ON agent_turns ("CorrelationId");

CREATE INDEX IF NOT EXISTS ix_agent_turns_started
    ON agent_turns ("StartedAtUtc" DESC);

COMMENT ON TABLE agent_turns IS
    'Durable agent-turn history: what each role ran, what it answered and which evidence it explained (WAVE-6.2).';

COMMIT;
