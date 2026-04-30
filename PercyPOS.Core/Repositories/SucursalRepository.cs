using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;

namespace PercyPOS.Core.Repositories
{
    public class SucursalRepository
    {
        private readonly DatabaseConnection _db;

        public SucursalRepository(DatabaseConnection db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Sucursal>> ObtenerSucursalesActivasAsync()
        {
            string sql = "SELECT id, nombre, direccion, activo, created_at AS CreatedAt FROM sucursales WHERE activo = true;";

            using (var conexion = _db.CreateConnection())
            {
                return await conexion.QueryAsync<Sucursal>(sql);
            }
        }

        public async Task<bool> CrearSucursalAsync(Sucursal sucursal)
        {
            string sql = @"
                INSERT INTO sucursales (id, nombre, direccion, activo) 
                VALUES (@Id, @Nombre, @Direccion, @Activo);";

            using (var conexion = _db.CreateConnection())
            {
                int filasAfectadas = await conexion.ExecuteAsync(sql, sucursal);
                return filasAfectadas > 0;
            }
        }

        public async Task<bool> ActualizarSucursalAsync(Sucursal sucursal)
        {
            string sql = @"
                UPDATE sucursales 
                SET nombre = @Nombre, direccion = @Direccion, activo = @Activo 
                WHERE id = @Id;";

            using (var conexion = _db.CreateConnection())
            {
                int filasAfectadas = await conexion.ExecuteAsync(sql, sucursal);
                return filasAfectadas > 0;
            }
        }

        public async Task<bool> EliminarSucursalAsync(Guid id)
        {
            using (var conexion = _db.CreateConnection())
            {
                // Validaciones de integridad estrictas (historial)
                var usuariosAsignados = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM usuarios WHERE sucursal_id = @Id;", new { Id = id });
                if (usuariosAsignados > 0) throw new System.InvalidOperationException("No se puede eliminar la sucursal porque tiene usuarios registrados en su historial.");

                var productosAsignados = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM productos WHERE sucursal_id = @Id;", new { Id = id });
                if (productosAsignados > 0) throw new System.InvalidOperationException("No se puede eliminar la sucursal porque tiene productos registrados en su catálogo.");

                var ordenes = await conexion.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ordenes WHERE sucursal_id = @Id;", new { Id = id });
                if (ordenes > 0) throw new System.InvalidOperationException("No se puede eliminar la sucursal porque tiene ventas procesadas en el sistema.");

                // Borrado lógico
                string sql = "UPDATE sucursales SET activo = false WHERE id = @Id;";
                int filasAfectadas = await conexion.ExecuteAsync(sql, new { Id = id });
                return filasAfectadas > 0;
            }
        }
    }
}