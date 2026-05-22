namespace MarufMallForShop.Dtos.Catedory
{
    public class GetAllCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int? ParentId { get; set; }
        public string ImageUrl { get; set; }

        public List<GetAllCategoryDto> Children { get; set; } = new();
    }
}
