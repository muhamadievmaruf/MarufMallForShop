using MarufMallForShop.Dtos.ProductCategoryDto;
using MarufMallForShop.Models;

namespace MarufMallForShop.Dtos
{
    public class CreateProductDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }  

        public List<IFormFile> Photos { get; set; }
        public List<string> Sizes { get; set; }
        public List<string> Colors { get; set; }
        public List<int> CategoryId { get; set; }
    }
}
