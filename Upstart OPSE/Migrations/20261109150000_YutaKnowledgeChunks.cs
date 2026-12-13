using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <summary>
    /// Yuta RAG knowledge index table. Mirrors Scripts/16_Yuta_Knowledge_Chunks.sql (idempotent).
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261109150000_YutaKnowledgeChunks")]
    public partial class YutaKnowledgeChunks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.YUTA_KNOWLEDGE_CHUNKS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.YUTA_KNOWLEDGE_CHUNKS
    (
        ID               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_YUTA_KNOWLEDGE_CHUNKS PRIMARY KEY,
        SOURCE_TYPE      NVARCHAR(30)   NOT NULL,
        SOURCE_ID        NVARCHAR(450)  NOT NULL,
        CHUNK_INDEX      INT            NOT NULL,
        ROLE             NVARCHAR(50)   NULL,
        VISIBILITY_ROLE  NVARCHAR(50)   NULL,
        TITLE            NVARCHAR(200)  NOT NULL,
        CONTENT          NVARCHAR(2000) NOT NULL,
        CONTENT_HASH     NVARCHAR(64)   NOT NULL,
        EMBEDDING_JSON   NVARCHAR(MAX)  NULL,
        EMBEDDING_MODEL  NVARCHAR(100)  NULL,
        IS_PUBLIC        BIT            NOT NULL CONSTRAINT DF_YUTA_KNOWLEDGE_CHUNKS_IS_PUBLIC DEFAULT (1),
        UPDATED_AT       DATETIME2      NOT NULL CONSTRAINT DF_YUTA_KNOWLEDGE_CHUNKS_UPDATED_AT DEFAULT (SYSUTCDATETIME())
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_YUTA_KNOWLEDGE_CHUNKS_Source' AND object_id = OBJECT_ID(N'dbo.YUTA_KNOWLEDGE_CHUNKS'))
    CREATE UNIQUE INDEX UX_YUTA_KNOWLEDGE_CHUNKS_Source
        ON dbo.YUTA_KNOWLEDGE_CHUNKS (SOURCE_TYPE, SOURCE_ID, CHUNK_INDEX);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_YUTA_KNOWLEDGE_CHUNKS_Public_Role' AND object_id = OBJECT_ID(N'dbo.YUTA_KNOWLEDGE_CHUNKS'))
    CREATE INDEX IX_YUTA_KNOWLEDGE_CHUNKS_Public_Role
        ON dbo.YUTA_KNOWLEDGE_CHUNKS (IS_PUBLIC, ROLE);
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.YUTA_KNOWLEDGE_CHUNKS', N'U') IS NOT NULL DROP TABLE dbo.YUTA_KNOWLEDGE_CHUNKS;
");
        }
    }
}
