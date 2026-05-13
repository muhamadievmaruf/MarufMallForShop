using MarufMallForShop.Interface;
using Npgsql;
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
            var conn = new NpgsqlConnection(_sqlConnString);
            await conn.OpenAsync();
            return conn;
        }
    }
}
