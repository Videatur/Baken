-- Gives the managed identity of the API access to the database. Safe to run again.
-- Variables: IdentityName and IdentityClientId.
--
-- The user is made from the client id instead of with FROM EXTERNAL PROVIDER, because
-- then the SQL server would need permission to read the directory.
IF DATABASE_PRINCIPAL_ID('$(IdentityName)') IS NULL
BEGIN
    DECLARE @sid varchar(100) = CONVERT(varchar(100), CAST(CAST('$(IdentityClientId)' AS uniqueidentifier) AS varbinary(16)), 1);
    EXEC ('CREATE USER [$(IdentityName)] WITH SID = ' + @sid + ', TYPE = E;');
END;

ALTER ROLE baken_api ADD MEMBER [$(IdentityName)];
