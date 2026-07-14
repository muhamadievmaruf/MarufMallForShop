namespace MarufMallForShop.Dtos.DtosForClients.CategoryDtos
{
    public class ClientGetByParentIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public List<ClientGetParentIdDto> Children { get; set; } = new();
    }

    public class ClientGetParentIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
    }
}
