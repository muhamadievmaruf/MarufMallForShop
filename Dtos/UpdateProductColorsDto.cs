namespace MarufMallForShop.Dtos
{
    public class UpdateProductColorsDto
    {
        public int ProductId { get; set; }
        public List<int> ExistingColorsIds { get; set; }
        public List<string> Colors { get; set; }
    }
}
