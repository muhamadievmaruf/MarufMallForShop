using Dapper;
using MarufMallForShop.Dtos.Catedory;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

namespace MarufMallForShop.Repositories
{
    public class CategoryRepository
    {
        private readonly IDbConnectionFactory _db;
        public CategoryRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreatedCategoryAsync(CategoriModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO categories
                                (
                                    name, parent_id, image_url, is_active
                                )
                                VALUES
                                (
                                    @Name, @ParentId, @ImageUrl, true
                                )
                                RETURNING id;";

            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, model, cancellationToken: token));
        }
        public async Task<List<GetAllCategoryDto>> GetAllAsync(CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT 
                                    id AS Id,
                                    name AS Name,
                                    parent_id AS ParentId,
                                    image_url AS ImageUrl
                                FROM public.categories;
            ";
            return (await conn.QueryAsync<GetAllCategoryDto>(
                new CommandDefinition(sql, cancellationToken: token)
            )).ToList();
        }
        public async Task<List<GetParentIdCategoriesDto>> GetParentIdAsync(CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT
                                     id AS Id,
                                     name AS Name
                                 FROM categories
                                    WHERE parent_id = 0;
            ";
            return (await conn.QueryAsync<GetParentIdCategoriesDto>(
             new CommandDefinition(sql, cancellationToken: token)
            )).ToList();
        }
        public async Task<List<GetByParentIdDto>> GetByParentIdAsync(int parentId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT
                                    id AS Id,
                                    parent_id AS ParentId,
                                    name AS Name,
                                    image_url AS ImageUrl
                                FROM categories
                                    WHERE parent_id = @Parentid                                    
            ";
            return (await conn.QueryAsync<GetByParentIdDto>(
            new CommandDefinition(sql,new { Parentid = parentId }, cancellationToken: token)
           )).ToList();

        }
        public async Task<string?> GetNameById(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT
                                    name AS Name 
                                 FROM categories
                                 WHERE id = @Id";
            return await conn.QueryFirstOrDefaultAsync<string>(
               new CommandDefinition(sql, new { Id = id }, cancellationToken: token));
        }
        public async Task<GetByIdCategoryDto?> GetById(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT 
                                    id AS Id,
                                    parent_id AS ParentId,
                                    name AS Name
                                FROM categories
                                    WHERE id = @Id AND is_active = true";
            return await conn.QueryFirstOrDefaultAsync<GetByIdCategoryDto>(
               new CommandDefinition(sql, new { Id = id }, cancellationToken: token));
        }
    }
}
