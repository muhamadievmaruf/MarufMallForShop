using Dapper;
using MarufMallForShop.Dtos.DtosForClients.CategoryDtos;
using MarufMallForShop.Interface;
using MarufMallForClients.Models;

namespace MarufMallForShop.Repositories.RepositoriesForClients
{
    public class CategoriesRepository
    {
        private IDbConnectionFactory _db;
        public CategoriesRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<List<ClientGetCategoryDto>> GetAllCategoryAsync(CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT id, name, image_url AS ImageUrl, parent_id AS ParentId
                         FROM categories
                         WHERE is_active = true
                         ORDER BY parent_id, id";
            var all = await conn.QueryAsync<ClientGetCategoryDto>(
                new CommandDefinition(sql, cancellationToken: token));

            var list = all.ToList();
            var parents = list.Where(x => x.ParentId == 0).ToList();
            foreach (var parent in parents)
                parent.Children = list.Where(x => x.ParentId == parent.Id).ToList();

            return parents;
        }
        public async Task<ClientGetByParentIdDto?> GetByParentIdAsync(int parentId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string parentSql = @"SELECT id, name, image_url AS ImageUrl 
                                FROM categories 
                                WHERE id = @ParentId AND is_active = true";

            const string childrenSql = @"SELECT id, name, image_url AS ImageUrl 
                                  FROM categories 
                                  WHERE parent_id = @ParentId AND is_active = true";

            var parent = await conn.QueryFirstOrDefaultAsync<ClientGetByParentIdDto>(
                new CommandDefinition(parentSql, new { ParentId = parentId }, cancellationToken: token));

            if (parent == null) return null;

            var children = await conn.QueryAsync<ClientGetParentIdDto>(
                new CommandDefinition(childrenSql, new { ParentId = parentId }, cancellationToken: token));

            parent.Children = children.ToList();
            return parent;
        }
    }
}
