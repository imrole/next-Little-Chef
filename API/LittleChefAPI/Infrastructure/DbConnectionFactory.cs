// ============================================================
// Infrastructure Layer - DbConnectionFactory
// ============================================================
using Microsoft.Data.SqlClient;
using System.Data;

namespace LittleChefAPI.Infrastructure
{
    /// <summary>
    /// Dapper 数据库连接工厂（单例）。
    /// 通过 IDbConnectionFactory 接口注入，支持替换为其他数据库。
    /// </summary>
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }

    public class SqlServerConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;

        public SqlServerConnectionFactory(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing DefaultConnection");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
