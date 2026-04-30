using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class RolRepository
    {
        private readonly DatabaseConnection _db;

        public RolRepository(DatabaseConnection db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Rol>> ObtenerRolesAsync()
        {
            string sql = "SELECT id, nombre FROM roles;";

            using (var conexion = _db.CreateConnection())
            {
                return await conexion.QueryAsync<Rol>(sql);
            }
        }
    }
}
