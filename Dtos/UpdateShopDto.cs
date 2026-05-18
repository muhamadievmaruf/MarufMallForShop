namespace MarufMallForShop.Dtos
{
    public class UpdateShopDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Address { get; set; }
        public IFormFile Photo { get; set; }
    }
}
