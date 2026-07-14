using MarufMallForShop.Dtos.DtosForClients.CategoryDtos;
using MarufMallForShop.Repositories.RepositoriesForClients;

namespace MarufMallForShop.Services.ServicesForClients
{
    public class CategoriesServise
    {
        private CategoriesRepository _categoryRepository;
        public CategoriesServise(CategoriesRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }
        public async Task<List<ClientGetCategoryDto>> GetAllCategoryAsync(CancellationToken token = default)
        {
            var result = await _categoryRepository.GetAllCategoryAsync(token);
            if (!result.Any())
                throw new Exception("Категории не найдены");
            return result;
        }
        public async Task<ClientGetByParentIdDto> GetByParentIdAsync(int parentId, CancellationToken token = default)
        {
            var result = await _categoryRepository.GetByParentIdAsync(parentId, token);
            if (result == null)
                throw new Exception("Категория не найдена");
            return result;
        }
    }
}
