namespace MarufMallForShop.Dtos
{
    public class GetAllProductsDto
    {
        public int Page { get; set; } = 1;    // какая страница
        public int PageSize { get; set; } = 20; // сколько на странице
    }
}
