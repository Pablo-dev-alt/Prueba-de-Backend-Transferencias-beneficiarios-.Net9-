using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System.Data;

namespace BankApp.api.Infrastructure.Persistence
{
    public class DbConnectionFactory
    {
        private readonly IConfiguration _configuration;

        public DbConnectionFactory(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IDbConnection CreateConnection()
        {
            var cs = _configuration.GetConnectionString("DefaultConnection");
            return new MySqlConnection(cs);
        }
    }
}
