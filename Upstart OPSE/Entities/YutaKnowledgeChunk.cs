using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>
    /// One retrievable passage of the Yuta knowledge index (profile, product, service offering or help article).
    /// Content must only contain public, allow-listed fields: never CNIC, emails, phones, document URLs,
    /// bank/payment data or private message bodies.
    /// </summary>
    [Table("YUTA_KNOWLEDGE_CHUNKS")]
    public class YutaKnowledgeChunk
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        /// <summary>Profile | Product | Service | Help (see YutaSourceTypes).</summary>
        [Column("SOURCE_TYPE")]
        [MaxLength(30)]
        public string SourceType { get; set; } = string.Empty;

        /// <summary>User id, product id, offering id or help key.</summary>
        [Column("SOURCE_ID")]
        [MaxLength(450)]
        public string SourceId { get; set; } = string.Empty;

        [Column("CHUNK_INDEX")]
        public int ChunkIndex { get; set; }

        /// <summary>Platform role the source belongs to (Mentor, Vendor, …). Null for help articles.</summary>
        [Column("ROLE")]
        [MaxLength(50)]
        public string? Role { get; set; }

        /// <summary>When set, only users with this role (or admins) may retrieve the chunk.</summary>
        [Column("VISIBILITY_ROLE")]
        [MaxLength(50)]
        public string? VisibilityRole { get; set; }

        [Column("TITLE")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Column("CONTENT")]
        [MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        /// <summary>SHA-256 of Title + Content; embeddings are only recomputed when it changes.</summary>
        [Column("CONTENT_HASH")]
        [MaxLength(64)]
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>Embedding vector serialized as a JSON float array. Null until embedded.</summary>
        [Column("EMBEDDING_JSON")]
        public string? EmbeddingJson { get; set; }

        [Column("EMBEDDING_MODEL")]
        [MaxLength(100)]
        public string? EmbeddingModel { get; set; }

        [Column("IS_PUBLIC")]
        public bool IsPublic { get; set; } = true;

        [Column("UPDATED_AT")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
