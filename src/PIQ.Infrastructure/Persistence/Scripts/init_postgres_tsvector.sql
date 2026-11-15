-- ============================================================================
--  PIQ · Search & Metadata Engine (PostgreSQL 17)
--  Canonical source: PIQ 02 (Technical Architecture) · PIQ 05 Domain 13/16
--  Runtime contract:  docs/project-specifications.md §4.2 and §8.2
--
--  Purpose
--    Store the searchable projection of news, SEC filings and earnings
--    transcripts with native `tsvector` full-text search, and semi-structured
--    event metadata as `JSONB`. SQL Server remains the system of record (see
--    PIQ-05-Canonical-Data-Model.md); this database only holds derived,
--    re-buildable search data, so it is never the authority for a fact.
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

COMMIT;
