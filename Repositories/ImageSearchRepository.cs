using Dapper;
using MarufMallForShop.Dtos.ImageSearch;
using MarufMallForShop.Interface;

namespace MarufMallForShop.Repositories
{
    public class ImageSearchRepository
    {
        private readonly IDbConnectionFactory _db;
        private static bool _tableChecked;
        private static readonly SemaphoreSlim TableLock = new(1, 1);

        public ImageSearchRepository(IDbConnectionFactory db)
        {
            _db = db;
        }

        public async Task EnsureFeatureTableAsync(CancellationToken token = default)
        {
            if (_tableChecked)
                return;

            await TableLock.WaitAsync(token);
            try
            {
                if (_tableChecked)
                    return;

                using var conn = await _db.CreateConnectionAsync(token);
                const string sql = @"
                    CREATE TABLE IF NOT EXISTS image_search_features
                    (
                        product_photo_id integer PRIMARY KEY REFERENCES product_photos(id) ON DELETE CASCADE,
                        photo_url text NOT NULL,
                        signature double precision[] NOT NULL,
                        updated_at timestamptz NOT NULL DEFAULT now()
                    );

                    CREATE INDEX IF NOT EXISTS idx_image_search_features_updated_at
                        ON image_search_features(updated_at);";

                // NOTE for future scaling: once the catalog grows into the thousands,
                // consider migrating the `signature` column to pgvector's `vector` type
                // and adding an ivfflat/hnsw index, then computing similarity with the
                // `<=>` operator directly in SQL instead of pulling every signature into
                // application memory on each search (see GetIndexedImagesAsync below).
                await conn.ExecuteAsync(new CommandDefinition(sql, cancellationToken: token));
                _tableChecked = true;
            }
            finally
            {
                TableLock.Release();
            }
        }

        public async Task<List<SearchableImageDto>> GetIndexedImagesAsync(
            int signatureLength,
            CancellationToken token = default)
        {
            await EnsureFeatureTableAsync(token);
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
                SELECT
                    ph.id AS ProductPhotoId,
                    p.id AS ProductId,
                    p.name AS ProductName,
                    p.price AS Price,
                    ph.photo_url AS PhotoUrl,
                    pc.category_id AS CategoryId,
                    c.parent_id AS ParentCategoryId,
                    f.signature AS Signature
                FROM products p
                INNER JOIN product_photos ph ON ph.product_id = p.id
                INNER JOIN image_search_features f ON f.product_photo_id = ph.id
                LEFT JOIN products_category pc ON pc.product_id = p.id
                LEFT JOIN categories c ON c.id = pc.category_id
                WHERE p.is_active = true
                  AND ph.photo_url IS NOT NULL
                  AND ph.photo_url <> ''
                  AND f.photo_url = ph.photo_url
                  AND array_length(f.signature, 1) = @SignatureLength
                ORDER BY ph.is_main DESC, p.created_at DESC";

            var result = await conn.QueryAsync<SearchableImageDto>(
                new CommandDefinition(
                    sql,
                    new { SignatureLength = signatureLength },
                    cancellationToken: token));

            return result.ToList();
        }

        public async Task<List<SearchableImageDto>> GetImagesWithoutFeaturesAsync(int signatureLength, CancellationToken token = default)
        {
            await EnsureFeatureTableAsync(token);
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
                SELECT
                    ph.id AS ProductPhotoId,
                    p.id AS ProductId,
                    p.name AS ProductName,
                    p.price AS Price,
                    ph.photo_url AS PhotoUrl
                FROM products p
                INNER JOIN product_photos ph ON ph.product_id = p.id
                LEFT JOIN image_search_features f ON f.product_photo_id = ph.id
                WHERE p.is_active = true
                  AND ph.photo_url IS NOT NULL
                  AND ph.photo_url <> ''
                  AND (
                      f.product_photo_id IS NULL
                      OR f.photo_url <> ph.photo_url
                      OR array_length(f.signature, 1) <> @SignatureLength
                  )
                ORDER BY ph.is_main DESC, p.created_at DESC";

            var result = await conn.QueryAsync<SearchableImageDto>(
                new CommandDefinition(sql, new { SignatureLength = signatureLength }, cancellationToken: token));

            return result.ToList();
        }

        public async Task UpsertFeatureAsync(int productPhotoId, string photoUrl, double[] signature, CancellationToken token = default)
        {
            await EnsureFeatureTableAsync(token);
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
                INSERT INTO image_search_features
                    (product_photo_id, photo_url, signature, updated_at)
                VALUES
                    (@ProductPhotoId, @PhotoUrl, @Signature, now())
                ON CONFLICT (product_photo_id)
                DO UPDATE SET
                    photo_url = EXCLUDED.photo_url,
                    signature = EXCLUDED.signature,
                    updated_at = now();";

            await conn.ExecuteAsync(new CommandDefinition(
                sql,
                new { ProductPhotoId = productPhotoId, PhotoUrl = photoUrl, Signature = signature },
                cancellationToken: token));
        }
    }
}