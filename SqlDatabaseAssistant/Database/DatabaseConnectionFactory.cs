using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySql.Data.MySqlClient;
using Npgsql;

namespace SqlDatabaseAssistant.Database;

public class DatabaseConnectionFactory
{
    private readonly DatabaseProvider _provider;
    private readonly string _connectionString;

    public DatabaseConnectionFactory(DatabaseProvider provider, string connectionString)
    {
        _provider = provider;
        _connectionString = connectionString;
    }

    public DbConnection CreateConnection()
    {
        return _provider switch
        {
            DatabaseProvider.SqlServer => new SqlConnection(_connectionString),
            DatabaseProvider.PostgreSQL => new NpgsqlConnection(_connectionString),
            DatabaseProvider.MySQL => new MySqlConnection(_connectionString),
            DatabaseProvider.SQLite => new SqliteConnection(_connectionString),
            _ => throw new NotSupportedException($"Database provider {_provider} is not supported")
        };
    }

    public DatabaseProvider Provider => _provider;

    // Helper method to get provider-specific SQL for listing tables
    public string GetListTablesQuery()
    {
        return _provider switch
        {
            DatabaseProvider.SqlServer =>
                "SELECT TABLE_NAME, TABLE_TYPE FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' ORDER BY TABLE_NAME",
            DatabaseProvider.PostgreSQL =>
                "SELECT table_name, table_type FROM information_schema.tables WHERE table_schema = 'public' ORDER BY table_name",
            DatabaseProvider.MySQL =>
                "SELECT TABLE_NAME, TABLE_TYPE FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() ORDER BY TABLE_NAME",
            DatabaseProvider.SQLite =>
                "SELECT name as TABLE_NAME, type as TABLE_TYPE FROM sqlite_master WHERE type IN ('table', 'view') AND name NOT LIKE 'sqlite_%' ORDER BY name",
            _ => throw new NotSupportedException($"Database provider {_provider} is not supported")
        };
    }

    // Helper method to get provider-specific SQL for table schema
    public string GetTableSchemaQuery(string tableName)
    {
        return _provider switch
        {
            DatabaseProvider.SqlServer =>
                $@"SELECT
                    c.COLUMN_NAME,
                    c.DATA_TYPE,
                    c.IS_NULLABLE,
                    CASE WHEN pk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_PRIMARY_KEY,
                    CASE WHEN fk.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IS_FOREIGN_KEY,
                    fk.REFERENCED_TABLE_NAME AS FOREIGN_KEY_TABLE
                FROM INFORMATION_SCHEMA.COLUMNS c
                LEFT JOIN (
                    SELECT ku.COLUMN_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                    WHERE tc.TABLE_NAME = '{tableName}' AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
                ) pk ON c.COLUMN_NAME = pk.COLUMN_NAME
                LEFT JOIN (
                    SELECT
                        ku.COLUMN_NAME,
                        ccu.TABLE_NAME AS REFERENCED_TABLE_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ku ON tc.CONSTRAINT_NAME = ku.CONSTRAINT_NAME
                    JOIN INFORMATION_SCHEMA.CONSTRAINT_COLUMN_USAGE ccu ON tc.CONSTRAINT_NAME = ccu.CONSTRAINT_NAME
                    WHERE tc.TABLE_NAME = '{tableName}' AND tc.CONSTRAINT_TYPE = 'FOREIGN KEY'
                ) fk ON c.COLUMN_NAME = fk.COLUMN_NAME
                WHERE c.TABLE_NAME = '{tableName}'
                ORDER BY c.ORDINAL_POSITION",

            DatabaseProvider.PostgreSQL =>
                $@"SELECT
                    c.column_name,
                    c.data_type,
                    c.is_nullable,
                    CASE WHEN pk.column_name IS NOT NULL THEN true ELSE false END AS is_primary_key,
                    CASE WHEN fk.column_name IS NOT NULL THEN true ELSE false END AS is_foreign_key,
                    fk.foreign_table_name
                FROM information_schema.columns c
                LEFT JOIN (
                    SELECT kcu.column_name
                    FROM information_schema.table_constraints tc
                    JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
                    WHERE tc.table_name = '{tableName}' AND tc.constraint_type = 'PRIMARY KEY'
                ) pk ON c.column_name = pk.column_name
                LEFT JOIN (
                    SELECT
                        kcu.column_name,
                        ccu.table_name AS foreign_table_name
                    FROM information_schema.table_constraints tc
                    JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
                    JOIN information_schema.constraint_column_usage ccu ON tc.constraint_name = ccu.constraint_name
                    WHERE tc.table_name = '{tableName}' AND tc.constraint_type = 'FOREIGN KEY'
                ) fk ON c.column_name = fk.column_name
                WHERE c.table_name = '{tableName}'
                ORDER BY c.ordinal_position",

            DatabaseProvider.MySQL =>
                $@"SELECT
                    COLUMN_NAME,
                    DATA_TYPE,
                    IS_NULLABLE,
                    COLUMN_KEY = 'PRI' AS IS_PRIMARY_KEY,
                    COLUMN_KEY = 'MUL' AS IS_FOREIGN_KEY,
                    REFERENCED_TABLE_NAME AS FOREIGN_KEY_TABLE
                FROM INFORMATION_SCHEMA.COLUMNS
                LEFT JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE ON
                    COLUMNS.TABLE_NAME = KEY_COLUMN_USAGE.TABLE_NAME
                    AND COLUMNS.COLUMN_NAME = KEY_COLUMN_USAGE.COLUMN_NAME
                WHERE COLUMNS.TABLE_NAME = '{tableName}' AND COLUMNS.TABLE_SCHEMA = DATABASE()
                ORDER BY ORDINAL_POSITION",

            DatabaseProvider.SQLite =>
                $"PRAGMA table_info({tableName})",

            _ => throw new NotSupportedException($"Database provider {_provider} is not supported")
        };
    }

    // Helper method to get provider-specific SQL for foreign key relationships
    public string GetRelationshipsQuery()
    {
        return _provider switch
        {
            DatabaseProvider.SqlServer =>
                @"SELECT
                    fk.name AS FK_NAME,
                    tp.name AS FROM_TABLE,
                    cp.name AS FROM_COLUMN,
                    tr.name AS TO_TABLE,
                    cr.name AS TO_COLUMN
                FROM sys.foreign_keys fk
                INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
                INNER JOIN sys.tables tp ON fkc.parent_object_id = tp.object_id
                INNER JOIN sys.columns cp ON fkc.parent_object_id = cp.object_id AND fkc.parent_column_id = cp.column_id
                INNER JOIN sys.tables tr ON fkc.referenced_object_id = tr.object_id
                INNER JOIN sys.columns cr ON fkc.referenced_object_id = cr.object_id AND fkc.referenced_column_id = cr.column_id",

            DatabaseProvider.PostgreSQL =>
                @"SELECT
                    tc.constraint_name AS FK_NAME,
                    tc.table_name AS FROM_TABLE,
                    kcu.column_name AS FROM_COLUMN,
                    ccu.table_name AS TO_TABLE,
                    ccu.column_name AS TO_COLUMN
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name
                JOIN information_schema.constraint_column_usage ccu ON tc.constraint_name = ccu.constraint_name
                WHERE tc.constraint_type = 'FOREIGN KEY' AND tc.table_schema = 'public'",

            DatabaseProvider.MySQL =>
                @"SELECT
                    CONSTRAINT_NAME AS FK_NAME,
                    TABLE_NAME AS FROM_TABLE,
                    COLUMN_NAME AS FROM_COLUMN,
                    REFERENCED_TABLE_NAME AS TO_TABLE,
                    REFERENCED_COLUMN_NAME AS TO_COLUMN
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                WHERE REFERENCED_TABLE_NAME IS NOT NULL AND TABLE_SCHEMA = DATABASE()",

            DatabaseProvider.SQLite =>
                // SQLite requires iterating through each table to get FK info
                "SELECT name as TABLE_NAME FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'",

            _ => throw new NotSupportedException($"Database provider {_provider} is not supported")
        };
    }
}
