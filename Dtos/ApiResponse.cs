using Sprache;
using MarufMallForShop.Models.Enums;

namespace MarufMallForShop.Dtos
{
    public class ApiResponse
    {
        public ApiErrorCodes Code { get; set; }
        public string Comment { get; set; }
        public List<Param> Params { get; set; } = new();
    }
    public class Param
    {
        public string Name { get; set; }
        public string Value { get; set; }
    }
}
