namespace MarufMallForShop.Dtos.Catedory
{
    public class CreatedCategoryDto
    {
        public string Name { get; set; }
        public int? ParentId { get; set; }
        public IFormFile ImageUrl { get; set; }
    }
}
