using System.ComponentModel;

namespace MarufMallForShop.Models.ModelsForClients.Request
{
    public class ShopsPaination
    {
        [DefaultValue(1)]
        public int Page { get; set; } = 1;

        [DefaultValue(20)]
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public string? SearchAddress { get; set; }
    }
}
