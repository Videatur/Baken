-- What the API may do in the database. It can't change the schema, switch off
-- the row-level security or touch the audit ledger other than adding rows.
-- Safe to run again.
IF DATABASE_PRINCIPAL_ID('baken_api') IS NULL
    CREATE ROLE baken_api;

GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO baken_api;
DENY UPDATE, DELETE ON dbo.AuditTrail TO baken_api;

-- For the daily digest and for "Check integrity".
GRANT VIEW LEDGER CONTENT TO baken_api;
