namespace MarufMallForShop.Dtos.DtosForClients.CategoryDtos
{
    public class ClientGetCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int ParentId { get; set; }
        public string ImageUrl { get; set; }

        public List<ClientGetCategoryDto> Children { get; set; } = new();
    }
}
