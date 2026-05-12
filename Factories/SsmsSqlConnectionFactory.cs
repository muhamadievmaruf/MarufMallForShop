using MarufMallForShop.Interface;
using Microsoft.Data.SqlClient;
using System.Data;

namespace MarufMallForShop.Factories
{
    public class SsmsSqlConnectionFactory : IDbConnectionFactory
    {
        private readonly string _sqlConnString;

        public SsmsSqlConnectionFactory(string sqlConnString)
        {
            _sqlConnString = sqlConnString;
        }

        public async Task<IDbConnection> CreateConnectionAsync(CancellationToken token = default)
        {
            var conn = new SqlConnection(_sqlConnString);
            await conn.OpenAsync();
            return conn;
        }
    }
}
